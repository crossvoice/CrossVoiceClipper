using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>A word of a phrase (S5): its times in milliseconds of the audio copy, its text and the
/// transcription's probability.</summary>
internal sealed record PhraseWord(long StartMs, long EndMs, string Text, double Probability);

/// <summary>A file's special-sound windows (S5, D96): AST's scores per window of
/// <see cref="WindowSeconds"/> moved by <see cref="HopSeconds"/>, from <see cref="OffsetMs"/> of the
/// audio copy (the prepared range's start). Columns are the four sound groups, speech, music and effects.</summary>
internal sealed record SoundWindowsRecord(Guid ItemId, double WindowSeconds, double HopSeconds, long OffsetMs,
    IReadOnlyList<string> Columns, IReadOnlyList<float[]> Rows)
{
    public int Column(string name)
    {
        for (var i = 0; i < Columns.Count; i++)
            if (Columns[i] == name) return i;
        return -1;
    }
}

/// <summary>A file's extraction (S5): what it depended on and how it ended.</summary>
internal sealed record ExtractionRecord(Guid ItemId, string Identity, ExtractionStage Stage, string? ErrorCode, int Published, int Pending,
    DateTimeOffset ExtractedUtc);

/// <summary>A clip (S5): its span in the audio copy, what it says or what sound it is, whose and which
/// category, whether it published by itself and why not, and its master.</summary>
internal sealed record ClipRecord(
    string Id,
    Guid ItemId,
    ClipKind Kind,
    long StartMs,
    long EndMs,
    string Text,
    string? Translation,
    string? TranslationLanguage,
    Guid? VoiceId,
    bool VoiceProposed,
    string? CategoryId,
    string? SoundGroup,
    ClipState State,
    IReadOnlyList<string> Reasons,
    string Model,
    bool Cleaned,
    string MasterFile,
    string Sha256,
    IReadOnlyList<string> PhraseIds,
    DateTimeOffset CreatedUtc,
    // S7: approved, edited or rejected by the user (D112 point 9).
    bool Reviewed = false,
    // S7: the hash of its category's text when it was classified (D70, D83); null for sounds and S5's clips.
    string? CategoryHash = null,
    // D241: the language model's reason for the category, and its check's reason; null when none was kept.
    string? ModelReason = null,
    string? CheckReason = null)
{
    public long DurationMs => EndMs - StartMs;
}

internal static partial class ProjectStore
{
    const int ClipsVersion = 6;
    const int EditsVersion = 7;
    const int ModelReasonsVersion = 12;

    const string ClipColumns = "id, item_id, kind, start_ms, end_ms, text, translation, translation_language, voice_id, voice_proposed, " +
        "category_id, sound_group, state, reasons, model, cleaned, master_file, sha256, phrase_ids, created_utc, reviewed, category_hash, model_reason, check_reason";

    static readonly JsonSerializerOptions WordsJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>The words of every phrase of a file, by phrase id; empty for a file prepared before S5.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>> ReadPhraseWords(string projectFolder, Guid itemId) => SqliteStore.Guard("phrase words read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>>)new Dictionary<string, IReadOnlyList<PhraseWord>>();
        var result = new Dictionary<string, IReadOnlyList<PhraseWord>>();
        foreach (var (id, json) in Query(connection, $"SELECT id, words FROM phrases WHERE item_id = '{Id(itemId)}' AND words IS NOT NULL;",
                     r => (r.GetString(0), r.GetString(1))))
        {
            try { result[id] = JsonSerializer.Deserialize<List<PhraseWord>>(json, WordsJson) ?? []; }
            catch (JsonException ex) { throw new ClipperException(ErrorCodes.ProjectUnreadable, $"words of {id}: {ex.Message}", inner: ex); }
        }
        return result;
    });

    /// <summary>M2: a file's phrases' words as stored, by phrase, read without decoding them: an inventory decodes only its character's
    /// phrases (<see cref="ParseWords"/>), a tenth of a file's in a project like Futurama.</summary>
    public static IReadOnlyDictionary<string, string> ReadPhraseWordsText(string projectFolder, Guid itemId) => SqliteStore.Guard("phrase words read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyDictionary<string, string>)new Dictionary<string, string>();
        return Query(connection, $"SELECT id, words FROM phrases WHERE item_id = '{Id(itemId)}' AND words IS NOT NULL;", r => (r.GetString(0), r.GetString(1)))
            .ToDictionary(x => x.Item1, x => x.Item2, StringComparer.Ordinal);
    });

    /// <summary>M2: the words of the phrases given, as stored, by phrase, without decoding them; a phrase without words is left out.</summary>
    public static IReadOnlyDictionary<string, string> ReadPhraseWordsText(string projectFolder, IReadOnlyList<string> phraseIds) => SqliteStore.Guard("phrase words read", () =>
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyDictionary<string, string>)result;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT words FROM phrases WHERE id = $id AND words IS NOT NULL;";
        var id = command.Parameters.Add("$id", SqliteType.Text);
        foreach (var phrase in phraseIds)
        {
            id.Value = phrase;
            if (command.ExecuteScalar() is string words) result[phrase] = words;
        }
        return result;
    });

    /// <summary>One phrase's words, from what <see cref="ReadPhraseWordsText"/> read.</summary>
    public static IReadOnlyList<PhraseWord> ParseWords(string id, string json)
    {
        try { return JsonSerializer.Deserialize<List<PhraseWord>>(json, WordsJson) ?? []; }
        catch (JsonException ex) { throw new ClipperException(ErrorCodes.ProjectUnreadable, $"words of {id}: {ex.Message}", inner: ex); }
    }

    public static SoundWindowsRecord? ReadSoundWindows(string projectFolder, Guid itemId) => SqliteStore.Guard("sound windows read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return null;
        return SoundWindowsOf(connection, itemId);
    });

    /// <summary>M2: one connection for many reads of a project (the inventories' parts: each file's words and sound windows), so a
    /// project of 1,580 files is not opened twice per file.</summary>
    internal sealed class Reader : IDisposable
    {
        readonly SqliteConnection _connection;
        readonly bool _current;
        SqliteCommand? _words;

        public Reader(string projectFolder)
        {
            _connection = SqliteStore.OpenForReading(DatabasePath(projectFolder));
            _current = SqliteStore.CurrentVersion(_connection) >= ClipsVersion;
        }

        /// <summary>The words of the phrases given, as stored, by phrase; a phrase without words is left out.</summary>
        public IReadOnlyDictionary<string, string> Words(IEnumerable<string> phraseIds) => SqliteStore.Guard("phrase words read", () =>
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!_current) return (IReadOnlyDictionary<string, string>)result;
            if (_words is null)
            {
                _words = _connection.CreateCommand();
                _words.CommandText = "SELECT words FROM phrases WHERE id = $id AND words IS NOT NULL;";
                _words.Parameters.Add("$id", SqliteType.Text);
            }
            foreach (var phrase in phraseIds)
            {
                _words.Parameters[0].Value = phrase;
                if (_words.ExecuteScalar() is string words) result[phrase] = words;
            }
            return result;
        });

        public SoundWindowsRecord? SoundWindows(Guid itemId) => SqliteStore.Guard("sound windows read", () => _current ? SoundWindowsOf(_connection, itemId) : null);

        public void Dispose()
        {
            _words?.Dispose();
            _connection.Dispose();
        }
    }

    static SoundWindowsRecord? SoundWindowsOf(SqliteConnection connection, Guid itemId)
    {
        var rows = Query(connection, $"SELECT window_s, hop_s, offset_ms, columns, data FROM sound_windows WHERE item_id = '{Id(itemId)}';",
            r => (Window: r.GetDouble(0), Hop: r.GetDouble(1), Offset: r.GetInt64(2), Columns: r.GetString(3), Data: (byte[])r.GetValue(4)));
        if (rows.Count == 0) return null;
        var row = rows[0];
        var columns = row.Columns.Split(',');
        var floats = new float[row.Data.Length / 4];
        Buffer.BlockCopy(row.Data, 0, floats, 0, floats.Length * 4);
        var list = new List<float[]>();
        for (var i = 0; i + columns.Length <= floats.Length; i += columns.Length) list.Add(floats[i..(i + columns.Length)]);
        return new SoundWindowsRecord(itemId, row.Window, row.Hop, row.Offset, columns, list);
    }

    static void WritePreparationExtras(SqliteConnection connection, SqliteTransaction transaction, Guid itemId,
        IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>>? words, SoundWindowsRecord? sounds)
    {
        if (words is not null)
            foreach (var (phraseId, list) in words)
                Run(connection, transaction, "UPDATE phrases SET words = $words WHERE id = $id;",
                    ("$id", phraseId), ("$words", JsonSerializer.Serialize(list, WordsJson)));
        Run(connection, transaction, "DELETE FROM sound_windows WHERE item_id = $id;", ("$id", Id(itemId)));
        if (sounds is null) return;
        var flat = sounds.Rows.SelectMany(r => r).ToArray();
        var bytes = new byte[flat.Length * 4];
        Buffer.BlockCopy(flat, 0, bytes, 0, bytes.Length);
        Run(connection, transaction, """
            INSERT INTO sound_windows (item_id, window_s, hop_s, offset_ms, columns, data) VALUES ($id, $window, $hop, $offset, $columns, $data);
            """, ("$id", Id(itemId)), ("$window", sounds.WindowSeconds), ("$hop", sounds.HopSeconds), ("$offset", sounds.OffsetMs),
            ("$columns", string.Join(',', sounds.Columns)), ("$data", bytes));
    }

    // ------------------------------------------------------------------ extractions and clips

    public static IReadOnlyList<ExtractionRecord> ReadExtractions(string projectFolder) => SqliteStore.Guard("extractions read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyList<ExtractionRecord>)[];
        return Query(connection, "SELECT item_id, identity, stage, error_code, published, pending, extracted_utc FROM extractions;",
            r => new ExtractionRecord(Guid.Parse(r.GetString(0)), r.GetString(1), Enum.Parse<ExtractionStage>(r.GetString(2)), NullableString(r, 3),
                r.GetInt32(4), r.GetInt32(5), Utc(r.GetString(6))));
    });

    /// <summary>How many clips a project has and how many are pending (the Projects page).</summary>
    public static (int Total, int Pending) CountClips(string projectFolder) => SqliteStore.Guard("clips count", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (0, 0);
        var row = Query(connection, "SELECT COALESCE(SUM(CASE WHEN state <> 'Rejected' THEN 1 ELSE 0 END), 0), COALESCE(SUM(CASE WHEN state = 'Pending' THEN 1 ELSE 0 END), 0) FROM clips;",
            r => (r.GetInt32(0), r.GetInt32(1)));
        return row.Count == 0 ? (0, 0) : row[0];
    });

    /// <summary>How many characters a project has (S7: the Projects card).</summary>
    public static int CountVoices(string projectFolder) => SqliteStore.Guard("voices count", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < 5) return 0;
        var row = Query(connection, "SELECT COUNT(*) FROM voices;", r => r.GetInt32(0));
        return row.Count == 0 ? 0 : row[0];
    });

    /// <summary>D231: how many times every clip was read, so a test can tell a Library read that reads them once per composed line.</summary>
    internal static int ClipsReads;

    public static IReadOnlyList<ClipRecord> ReadClips(string projectFolder) => SqliteStore.Guard("clips read", () =>
    {
        Interlocked.Increment(ref ClipsReads);
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyList<ClipRecord>)[];
        return Query(connection, $"SELECT {Columns(connection)} FROM clips ORDER BY created_utc DESC, item_id, start_ms;", ReadClip);
    });

    /// <summary>M2: the clips with only what the characters' inventories read of them: their file, kind, state, character, reasons and
    /// phrases; every other field is left empty. A third of a whole read on a 70,000-clip project.</summary>
    public static IReadOnlyList<ClipRecord> ReadClipVoices(string projectFolder) => SqliteStore.Guard("clips read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyList<ClipRecord>)[];
        return Query(connection, "SELECT id, item_id, kind, voice_id, state, reasons, phrase_ids FROM clips ORDER BY created_utc DESC, item_id, start_ms;",
            r => new ClipRecord(r.GetString(0), Guid.Parse(r.GetString(1)), Enum.Parse<ClipKind>(r.GetString(2)), 0, 0, "", null, null,
                r.IsDBNull(3) ? null : Guid.Parse(r.GetString(3)), false, null, null, Enum.Parse<ClipState>(r.GetString(4)), Split(r.GetString(5)), "", false,
                "", "", Split(r.GetString(6)), default));
    });

    /// <summary>D317: where a character's phrases that have a sure category are: the ones published, and the ones that wait for something else.</summary>
    public static IReadOnlyList<(Guid ItemId, long StartMs, long EndMs, string CategoryId)> ReadCategorized(string projectFolder, Guid voiceId) => SqliteStore.Guard("clips read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyList<(Guid, long, long, string)>)[];
        return Query(connection, "SELECT item_id, start_ms, end_ms, category_id, reasons, voice_id FROM clips WHERE kind = 'Speech' AND state <> 'Rejected' AND category_id IS NOT NULL AND voice_id IS NOT NULL;",
                r => (Item: Guid.Parse(r.GetString(0)), Start: r.GetInt64(1), End: r.GetInt64(2), Category: r.GetString(3), Reasons: Split(r.GetString(4)), Voice: Guid.Parse(r.GetString(5))))
            .Where(c => c.Voice == voiceId && !c.Reasons.Contains(ClipReasons.Category) && !c.Reasons.Contains(ClipReasons.Uncategorized))
            .Select(c => (c.Item, c.Start, c.End, c.Category)).ToList();
    });

    // D316: the clips a character's usual tone is taken from: its phrases of a second or so and more, not the rejected ones.
    const string ToneClips = "FROM clips WHERE voice_id = $voice AND kind = 'Speech' AND state <> 'Rejected' AND end_ms - start_ms >= 900";

    /// <summary>How many times they were counted, which reads the whole table, so a test can tell that playing does not do it each time.</summary>
    internal static int ToneClipCounts;

    public static int CountToneClips(string projectFolder, Guid voiceId) => SqliteStore.Guard("clips count", () =>
    {
        Interlocked.Increment(ref ToneClipCounts);
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return 0;
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) {ToneClips};";
        command.Parameters.AddWithValue("$voice", voiceId.ToString("D"));
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    });

    /// <summary>The masters of at most <paramref name="limit"/> of them, by id, which mixes every file's.</summary>
    public static IReadOnlyList<string> ReadToneClips(string projectFolder, Guid voiceId, int limit) => SqliteStore.Guard("clips read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT master_file {ToneClips} ORDER BY id LIMIT $limit;";
        command.Parameters.AddWithValue("$voice", voiceId.ToString("D"));
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        var files = new List<string>();
        while (reader.Read()) files.Add(reader.GetString(0));
        return (IReadOnlyList<string>)files;
    });

    /// <summary>D226: one file's clips.</summary>
    public static IReadOnlyList<ClipRecord> ReadItemClips(string projectFolder, Guid itemId) => SqliteStore.Guard("clips read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return (IReadOnlyList<ClipRecord>)[];
        return Query(connection, $"SELECT {Columns(connection)} FROM clips WHERE item_id = '{Id(itemId)}' ORDER BY start_ms;", ReadClip);
    });

    /// <summary>One clip by its id, or null (S7: playing or editing a clip no longer reads every clip).</summary>
    public static ClipRecord? ReadClip(string projectFolder, string clipId) => SqliteStore.Guard("clip read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return null;
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns(connection)} FROM clips WHERE id = $id;";
        command.Parameters.AddWithValue("$id", clipId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadClip(reader) : null;
    });

    /// <summary>The clip columns this database has: S5's, or S7's with «reviewed» and «category_hash».</summary>
    static string Columns(SqliteConnection connection) => SqliteStore.CurrentVersion(connection) switch
    {
        >= ModelReasonsVersion => ClipColumns,
        >= EditsVersion => ClipColumns.Replace(", model_reason, check_reason", ", NULL, NULL"),
        _ => ClipColumns.Replace(", reviewed, category_hash, model_reason, check_reason", ", 0, NULL, NULL, NULL"),
    };

    static ClipRecord ReadClip(SqliteDataReader r) => new(
        r.GetString(0), Guid.Parse(r.GetString(1)), Enum.Parse<ClipKind>(r.GetString(2)), r.GetInt64(3), r.GetInt64(4), r.GetString(5),
        NullableString(r, 6), NullableString(r, 7), r.IsDBNull(8) ? null : Guid.Parse(r.GetString(8)), r.GetInt64(9) != 0, NullableString(r, 10),
        NullableString(r, 11), Enum.Parse<ClipState>(r.GetString(12)), Split(r.GetString(13)), r.GetString(14), r.GetInt64(15) != 0,
        r.GetString(16), r.GetString(17), Split(r.GetString(18)), Utc(r.GetString(19)), r.GetInt64(20) != 0, NullableString(r, 21),
        NullableString(r, 22), NullableString(r, 23));

    static IReadOnlyList<string> Split(string text) => text.Length == 0 ? [] : text.Split(',');

    /// <summary>How many published and pending clips each file has (61 A, review 13).</summary>
    public static IReadOnlyDictionary<Guid, (int Published, int Pending)> CountClipsByItem(string projectFolder) => SqliteStore.Guard("clips count", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return new Dictionary<Guid, (int, int)>();
        return Query(connection, """
            SELECT item_id, COALESCE(SUM(CASE WHEN state = 'Published' THEN 1 ELSE 0 END), 0), COALESCE(SUM(CASE WHEN state = 'Pending' THEN 1 ELSE 0 END), 0)
            FROM clips GROUP BY item_id;
            """, r => (Item: Guid.Parse(r.GetString(0)), Published: r.GetInt32(1), Pending: r.GetInt32(2)))
            .ToDictionary(x => x.Item, x => (x.Published, x.Pending));
    });

    /// <summary>D322: how many clips of each file and character a new cut can change: speech that was not rejected.</summary>
    public static ILookup<Guid, (Guid? Voice, int Clips)> CountToRecut(string projectFolder) => SqliteStore.Guard("clips count", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        return Query(connection, "SELECT item_id, voice_id, COUNT(*) FROM clips WHERE kind = 'Speech' AND state <> 'Rejected' GROUP BY item_id, voice_id;",
            r => (Item: Guid.Parse(r.GetString(0)), Voice: r.IsDBNull(1) ? (Guid?)null : Guid.Parse(r.GetString(1)), Clips: r.GetInt32(2)))
            .ToLookup(x => x.Item, x => (x.Voice, x.Clips));
    });

    /// <summary>D228: the published clips of each character.</summary>
    public static IReadOnlyDictionary<Guid, int> CountPublishedByVoice(string projectFolder) => SqliteStore.Guard("clips count", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ClipsVersion) return new Dictionary<Guid, int>();
        return Query(connection, "SELECT voice_id, COUNT(*) FROM clips WHERE state = 'Published' AND voice_id IS NOT NULL GROUP BY voice_id;",
            r => (Voice: Guid.Parse(r.GetString(0)), Count: r.GetInt32(1))).ToDictionary(x => x.Voice, x => x.Count);
    });

    /// <summary>Stores a file's extraction: its pending clips are replaced and its published and rejected ones kept
    /// (D108, D112 point 9); a new clip that overlaps a kept one by more than half is not stored, so a rejected clip
    /// never comes back, nor one deleted by hand (D302). <paramref name="writeMaster"/> puts the master of
    /// each clip that is stored in place just before its row, so a kept clip's master is never written over
    /// (review 1). Returns the clips stored and the pending ones replaced. D226: a re-extraction for one character
    /// passes <paramref name="replaces"/>, the clips it replaces (its automatic clips); every other clip is kept.</summary>
    public static (IReadOnlyList<ClipRecord> Inserted, IReadOnlyList<ClipRecord> Replaced, IReadOnlyList<long> DroppedEdits) SaveExtraction(string projectFolder,
        ExtractionRecord extraction, IReadOnlyList<ClipRecord> clips, Action<ClipRecord> writeMaster, Func<ClipRecord, bool>? replaces = null)
    {
        replaces ??= c => c.State == ClipState.Pending;
        var replaced = new List<ClipRecord>();
        var inserted = new List<ClipRecord>();
        var dropped = new List<long>();
        Write(projectFolder, "extraction write", (connection, transaction) =>
        {
            var item = Id(extraction.ItemId);
            // S9: once a file is stored, its answers are no longer needed.
            DeleteMemoIn(connection, transaction, extraction.ItemId);
            if (!Exists(connection, transaction, "SELECT 1 FROM source_items WHERE id = $id;", item)) return;
            var existing = QueryIn(connection, transaction, $"SELECT {Columns(connection)} FROM clips WHERE item_id = '{item}';", ReadClip);
            var kept = existing.Where(c => !replaces(c)).ToList();
            replaced.AddRange(existing.Where(replaces));
            foreach (var gone in replaced) Run(connection, transaction, "DELETE FROM clips WHERE id = $id;", ("$id", gone.Id));
            // S7 (review 9): a replaced pending clip that came from a decision («Recuperar») takes that decision's history
            // with it, so a clip extracted again with the same id starts with nothing to undo.
            if (SqliteStore.CurrentVersion(connection) >= EditsVersion && replaced.Count > 0)
            {
                var gone = replaced.Select(r => r.Id).ToHashSet();
                foreach (var e in QueryIn(connection, transaction, $"SELECT id, item_id, kind, before, after, created_utc FROM clip_edits WHERE item_id = '{item}';", ReadEdit))
                {
                    if (!e.After.Any(gone.Contains)) continue;
                    Run(connection, transaction, "DELETE FROM clip_edits WHERE id = $id;", ("$id", e.Id));
                    dropped.Add(e.Id);
                }
            }
            // M9.5: nor does one deleted by hand, whose moment is all that is left of it. A longer phrase that only has it inside is another one.
            var deleted = DeletedIn(connection, transaction, item);
            foreach (var clip in clips)
            {
                if (deleted.Any(d => Math.Min(d.End, clip.EndMs) - Math.Max(d.Start, clip.StartMs) > 0.5 * clip.DurationMs)) continue;
                if (kept.Any(p => p.Id == clip.Id || Overlap(p, clip) > 0.5 * Math.Min(p.DurationMs, clip.DurationMs))) continue;
                if (inserted.Any(c => c.Id == clip.Id)) continue;
                writeMaster(clip);
                InsertClip(connection, transaction, clip);
                inserted.Add(clip);
            }
            InsertExtraction(connection, transaction, extraction);
        });
        return (inserted, replaced, dropped);
    }

    static long Overlap(ClipRecord a, ClipRecord b) => Math.Max(0, Math.Min(a.EndMs, b.EndMs) - Math.Max(a.StartMs, b.StartMs));

    static void InsertClip(SqliteConnection connection, SqliteTransaction transaction, ClipRecord c) => Run(connection, transaction, """
        INSERT INTO clips (id, item_id, kind, start_ms, end_ms, text, translation, translation_language, voice_id, voice_proposed, category_id,
                           sound_group, state, reasons, model, cleaned, master_file, sha256, phrase_ids, created_utc, reviewed, category_hash,
                           model_reason, check_reason)
        VALUES ($id, $item, $kind, $start, $end, $text, $translation, $tlang, $voice, $proposed, $category, $group, $state, $reasons, $model,
                $cleaned, $master, $sha, $phrases, $utc, $reviewed, $chash, $mreason, $creason)
        ON CONFLICT(id) DO NOTHING;
        """, ("$mreason", c.ModelReason), ("$creason", c.CheckReason), ("$reviewed", c.Reviewed ? 1 : 0), ("$chash", c.CategoryHash), ("$id", c.Id), ("$item", Id(c.ItemId)), ("$kind", c.Kind.ToString()), ("$start", c.StartMs), ("$end", c.EndMs), ("$text", c.Text),
        ("$translation", c.Translation), ("$tlang", c.TranslationLanguage), ("$voice", c.VoiceId?.ToString("D")), ("$proposed", c.VoiceProposed ? 1 : 0),
        ("$category", c.CategoryId), ("$group", c.SoundGroup), ("$state", c.State.ToString()), ("$reasons", string.Join(',', c.Reasons)),
        ("$model", c.Model), ("$cleaned", c.Cleaned ? 1 : 0), ("$master", c.MasterFile), ("$sha", c.Sha256), ("$phrases", string.Join(',', c.PhraseIds)),
        ("$utc", c.CreatedUtc.ToString("O", CultureInfo.InvariantCulture)));

    /// <summary>D322: the clips of a file cut again: only their edges and their sound change, and only in those that are still the one that was cut.
    /// <paramref name="writeMaster"/> puts each one's new master in place just before its row. With <paramref name="extraction"/>, the file has nothing
    /// else to do. Returns the clips changed.</summary>
    public static IReadOnlyList<ClipRecord> SaveRecut(string projectFolder, ExtractionRecord? extraction, IReadOnlyList<(ClipRecord Was, ClipRecord Now)> clips,
        Action<ClipRecord> writeMaster)
    {
        var stored = new List<ClipRecord>();
        Write(projectFolder, "recut write", (connection, transaction) =>
        {
            foreach (var (was, now) in clips)
            {
                if (ReadClipIn(connection, transaction, was.Id) is not { } current || current.StartMs != was.StartMs || current.EndMs != was.EndMs || current.Sha256 != was.Sha256) continue;
                writeMaster(current);
                Run(connection, transaction, "UPDATE clips SET start_ms = $start, end_ms = $end, sha256 = $sha WHERE id = $id;",
                    ("$id", was.Id), ("$start", now.StartMs), ("$end", now.EndMs), ("$sha", now.Sha256));
                stored.Add(now);
            }
            if (extraction is not null) InsertExtraction(connection, transaction, extraction);
        });
        return stored;
    }

    static void InsertExtraction(SqliteConnection connection, SqliteTransaction transaction, ExtractionRecord extraction) => Run(connection, transaction, """
        INSERT INTO extractions (item_id, identity, stage, error_code, published, pending, extracted_utc)
        VALUES ($item, $identity, $stage, $error, $published, $pending, $utc)
        ON CONFLICT(item_id) DO UPDATE SET identity = excluded.identity, stage = excluded.stage, error_code = excluded.error_code,
            published = excluded.published, pending = excluded.pending, extracted_utc = excluded.extracted_utc;
        """, ("$item", Id(extraction.ItemId)), ("$identity", extraction.Identity), ("$stage", extraction.Stage.ToString()), ("$error", extraction.ErrorCode),
        ("$published", extraction.Published), ("$pending", extraction.Pending),
        ("$utc", extraction.ExtractedUtc.ToString("O", CultureInfo.InvariantCulture)));

    /// <summary>Records a failed extraction; the file's clips stay as they were.</summary>
    public static void SaveExtractionFailure(string projectFolder, ExtractionRecord extraction) =>
        Write(projectFolder, "extraction write", (connection, transaction) =>
        {
            var item = Id(extraction.ItemId);
            if (!Exists(connection, transaction, "SELECT 1 FROM source_items WHERE id = $id;", item)) return;
            Run(connection, transaction, """
                INSERT INTO extractions (item_id, identity, stage, error_code, published, pending, extracted_utc)
                VALUES ($item, $identity, $stage, $error, 0, 0, $utc)
                ON CONFLICT(item_id) DO UPDATE SET identity = excluded.identity, stage = excluded.stage, error_code = excluded.error_code,
                    extracted_utc = excluded.extracted_utc;
                """, ("$item", item), ("$identity", extraction.Identity), ("$stage", extraction.Stage.ToString()), ("$error", extraction.ErrorCode),
                ("$utc", extraction.ExtractedUtc.ToString("O", CultureInfo.InvariantCulture)));
        });

    /// <summary>«Reintentar» or «Volver a extraer»: the file's extraction record goes, so it is queued again.</summary>
    public static void ClearExtraction(string projectFolder, Guid itemId) =>
        Write(projectFolder, "extraction write", (connection, transaction) =>
        {
            Run(connection, transaction, "DELETE FROM extractions WHERE item_id = $id;", ("$id", Id(itemId)));
            // S9: a file extracted again starts over, as its answers in memory do.
            DeleteMemoIn(connection, transaction, itemId);
        });

    /// <summary>Stores the translations of clips (D32), by clip id.</summary>
    public static void SaveTranslations(string projectFolder, IReadOnlyDictionary<string, string> translations, string language) =>
        Write(projectFolder, "translation write", (connection, transaction) =>
        {
            foreach (var (id, text) in translations)
                Run(connection, transaction, "UPDATE clips SET translation = $text, translation_language = $language WHERE id = $id;",
                    ("$id", id), ("$text", text), ("$language", language));
        });

    public static string? ReadSetting(string projectFolder, string key) => SqliteStore.Guard("project settings read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < 2) return null;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM project_settings WHERE key = $key;";
        command.Parameters.AddWithValue("$key", key);
        return command.ExecuteScalar() as string;
    });

    public static void WriteSetting(string projectFolder, string key, string? value) => Write(projectFolder, "project settings write", (connection, transaction) =>
    {
        if (value is null) Run(connection, transaction, "DELETE FROM project_settings WHERE key = $key;", ("$key", key));
        else Run(connection, transaction, "INSERT INTO project_settings (key, value) VALUES ($key, $value) ON CONFLICT(key) DO UPDATE SET value = excluded.value;",
            ("$key", key), ("$value", value));
    });

    static List<T> QueryIn<T>(SqliteConnection connection, SqliteTransaction transaction, string sql, Func<SqliteDataReader, T> read)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var result = new List<T>();
        while (reader.Read()) result.Add(read(reader));
        return result;
    }
}
