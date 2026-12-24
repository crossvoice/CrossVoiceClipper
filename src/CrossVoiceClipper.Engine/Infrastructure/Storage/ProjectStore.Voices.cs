using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>A file's preparation (S4): what it depended on, and how it ended.</summary>
internal sealed record PreparationRecord(
    Guid ItemId,
    string Identity,
    PreparationState State,
    string? ErrorCode,
    IReadOnlyDictionary<string, string>? ErrorArgs,
    string? Language,
    long SpeechMs,
    double LargestShare,
    DateTimeOffset PreparedUtc);

/// <summary>A phrase of a prepared file. Times are in milliseconds from the start of the file's audio
/// copy, so a range only decides which phrases exist.</summary>
internal sealed record PhraseRecord(
    string Id,
    Guid ItemId,
    long StartMs,
    long EndMs,
    string Text,
    double Quality,
    float[]? Vector,
    bool Unstable,
    int? Group,
    int? SampleRank,
    float[]? Style = null)
{
    public long DurationMs => EndMs - StartMs;
}

/// <summary>A character of the project (D13) with its own strictness, or null to follow Settings (D15).
/// D307: <c>NamedOn</c> and <c>NamedWords</c> are what I set of the search near its name; null, by itself and its own name.</summary>
internal sealed record VoiceRecord(Guid Id, string Name, int Position, DateTimeOffset CreatedUtc, double? MinSimilarity, double? Margin,
    bool? NamedOn = null, IReadOnlyList<string>? NamedWords = null);

/// <summary>What the user confirmed about a phrase (D87 point 4): a character's (a reference), «No es de
/// la lista», or «Varias voces o no se entiende». It keeps its own span, text and fingerprint.</summary>
internal sealed record LabelRecord(
    string PhraseId,
    Guid ItemId,
    PhraseLabelKind Kind,
    Guid? VoiceId,
    long StartMs,
    long EndMs,
    string Text,
    float[]? Vector,
    DateTimeOffset LabeledUtc,
    float[]? Style = null);

/// <summary>«Todo el audio de esta fuente es de X» (D85).</summary>
internal sealed record AnswerRecord(Guid ItemId, Guid VoiceId, DateTimeOffset AnsweredUtc);

internal static class ItemFlags
{
    /// <summary>«No, hay más voces» on the single-voice question.</summary>
    public const string SingleVoiceDeclined = "single_voice_declined";
    // «unrecognized_dismissed» («No me interesa» on a file nobody recognized) may still be stored from
    // candidate s4; D90 removed that notice and nothing reads it.
}

/// <summary>Everything about a project's voices, as stored.</summary>
internal sealed record ProjectVoicesData(
    IReadOnlyList<PreparationRecord> Preparations,
    IReadOnlyList<PhraseRecord> Phrases,
    IReadOnlyList<VoiceRecord> Voices,
    IReadOnlyList<LabelRecord> Labels,
    IReadOnlyList<AnswerRecord> Answers,
    IReadOnlyList<(Guid ItemId, string Flag)> Flags)
{
    public static readonly ProjectVoicesData Empty = new([], [], [], [], [], []);
    public bool Flagged(Guid itemId, string flag) => Flags.Any(f => f.ItemId == itemId && f.Flag == flag);
}

internal static partial class ProjectStore
{
    const int VoicesVersion = 5;
    const int StyleVersion = 11;
    const int NamedVersion = 14;

    /// <summary>The project's preparations and voices; a project from before S4 has none. Read without
    /// migrating. A value this Clipper cannot read is a typed <see cref="ErrorCodes.ProjectUnreadable"/>.</summary>
    public static ProjectVoicesData ReadVoices(string projectFolder, bool withVectors = true, bool withPhrases = true)
    {
        try { return ReadVoicesCore(projectFolder, withVectors, withPhrases); }
        catch (Exception ex) when (ex is ArgumentException or FormatException or System.Text.Json.JsonException or OverflowException)
        {
            throw new ClipperException(ErrorCodes.ProjectUnreadable, $"{projectFolder}: {ex.Message}", inner: ex);
        }
    }

    static ProjectVoicesData ReadVoicesCore(string projectFolder, bool withVectors, bool withPhrases) => SqliteStore.Guard("voices read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        if (version < VoicesVersion) return ProjectVoicesData.Empty;
        // D234: the style travels with the fingerprints; a project from before it has none yet.
        var style = withVectors && version >= StyleVersion ? "style" : "NULL";
        var preparations = Query(connection, """
            SELECT item_id, identity, state, error_code, error_args, language, speech_ms, largest_share, prepared_utc FROM preparations;
            """, r => new PreparationRecord(Guid.Parse(r.GetString(0)), r.GetString(1), Enum.Parse<PreparationState>(r.GetString(2)),
            NullableString(r, 3), ReadArgs(NullableString(r, 4)), NullableString(r, 5), r.GetInt64(6), r.GetDouble(7), Utc(r.GetString(8))));
        // M2: recognition keeps each file's phrases and reads only those of files prepared again (ReadPhrases).
        var phrases = withPhrases ? Query(connection, $"""
            SELECT id, item_id, start_ms, end_ms, text, quality, {(withVectors ? "embedding" : "NULL")}, unstable, voice_group, sample_rank, {style}
            FROM phrases ORDER BY item_id, start_ms;
            """, ReadPhrase) : [];
        var voices = ReadVoiceRows(connection, version);
        var labels = Query(connection, $"""
            SELECT phrase_id, item_id, kind, voice_id, start_ms, end_ms, text, embedding, labeled_utc, {(version >= StyleVersion ? "style" : "NULL")}
            FROM phrase_labels ORDER BY labeled_utc;
            """, r => new LabelRecord(r.GetString(0), Guid.Parse(r.GetString(1)), Enum.Parse<PhraseLabelKind>(r.GetString(2)),
            r.IsDBNull(3) ? null : Guid.Parse(r.GetString(3)), r.GetInt64(4), r.GetInt64(5), r.GetString(6),
            r.IsDBNull(7) ? null : VoiceMath.FromBytes((byte[])r.GetValue(7)), Utc(r.GetString(8)),
            r.IsDBNull(9) ? null : VoiceMath.FromBytes((byte[])r.GetValue(9))));
        var answers = Query(connection, "SELECT item_id, voice_id, answered_utc FROM source_answers;",
            r => new AnswerRecord(Guid.Parse(r.GetString(0)), Guid.Parse(r.GetString(1)), Utc(r.GetString(2))));
        var flags = Query(connection, "SELECT item_id, flag FROM item_flags;", r => (Guid.Parse(r.GetString(0)), r.GetString(1)));
        return new ProjectVoicesData(preparations, phrases, voices, labels, answers, flags);
    });

    static PhraseRecord ReadPhrase(SqliteDataReader r) => new(r.GetString(0), Guid.Parse(r.GetString(1)), r.GetInt64(2), r.GetInt64(3), r.GetString(4),
        r.GetDouble(5), r.IsDBNull(6) ? null : VoiceMath.FromBytes((byte[])r.GetValue(6)), r.GetInt64(7) != 0,
        r.IsDBNull(8) ? null : r.GetInt32(8), r.IsDBNull(9) ? null : r.GetInt32(9), r.IsDBNull(10) ? null : VoiceMath.FromBytes((byte[])r.GetValue(10)));

    /// <summary>M2: the phrases of the files given, with their fingerprints and styles, by file, each file's in the order of their start.
    /// Many files are read on several connections at once (opening a project of 1,580 files: 2 s on one).</summary>
    public static Dictionary<Guid, List<PhraseRecord>> ReadPhrases(string projectFolder, IReadOnlyList<Guid> items)
    {
        var parts = items.Count < 64 ? 1 : Math.Min(8, Environment.ProcessorCount);
        var results = new Dictionary<Guid, List<PhraseRecord>>[parts];
        Parallel.For(0, parts, part => results[part] = ReadPhrasesPart(projectFolder, items.Where((_, i) => i % parts == part).ToList()));
        var result = new Dictionary<Guid, List<PhraseRecord>>();
        foreach (var part in results)
            foreach (var (item, phrases) in part) result[item] = phrases;
        return result;
    }

    static Dictionary<Guid, List<PhraseRecord>> ReadPhrasesPart(string projectFolder, IReadOnlyList<Guid> items) => SqliteStore.Guard("phrases read", () =>
    {
        using var connection = SqliteStore.OpenForReading(DatabasePath(projectFolder));
        var version = SqliteStore.CurrentVersion(connection);
        var result = new Dictionary<Guid, List<PhraseRecord>>();
        if (version < VoicesVersion) return result;
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT id, item_id, start_ms, end_ms, text, quality, embedding, unstable, voice_group, sample_rank, {(version >= StyleVersion ? "style" : "NULL")}
            FROM phrases WHERE item_id = $id ORDER BY start_ms;
            """;
        var id = command.Parameters.Add("$id", SqliteType.Text);
        foreach (var item in items)
        {
            id.Value = Id(item);
            var list = new List<PhraseRecord>();
            using (var reader = command.ExecuteReader())
                while (reader.Read()) list.Add(ReadPhrase(reader));
            result[item] = list;
        }
        return result;
    });

    /// <summary>D231: the characters alone, in their order, without phrases or labels (the Library, a decision, an export: reading every
    /// phrase took 145 ms of Futurama's Library read).</summary>
    public static IReadOnlyList<VoiceRecord> ReadVoiceList(string projectFolder) => SqliteStore.Guard("voices read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        return version < VoicesVersion ? (IReadOnlyList<VoiceRecord>)[] : ReadVoiceRows(connection, version);
    });

    static List<VoiceRecord> ReadVoiceRows(SqliteConnection connection, int version) => Query(connection, $"""
        SELECT id, name, position, created_utc, min_similarity, margin, {(version >= NamedVersion ? "named_on, named_words" : "NULL, NULL")}
        FROM voices ORDER BY position;
        """, r => new VoiceRecord(Guid.Parse(r.GetString(0)), r.GetString(1), r.GetInt32(2), Utc(r.GetString(3)),
            r.IsDBNull(4) ? null : r.GetDouble(4), r.IsDBNull(5) ? null : r.GetDouble(5), r.IsDBNull(6) ? null : r.GetInt64(6) != 0,
            r.IsDBNull(7) ? null : JsonSerializer.Deserialize<List<string>>(r.GetString(7))));

    /// <summary>The preparations alone, without phrases (the worker's scan and «Reintentar»).</summary>
    public static IReadOnlyList<PreparationRecord> ReadPreparations(string projectFolder) => SqliteStore.Guard("preparations read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < VoicesVersion) return (IReadOnlyList<PreparationRecord>)[];
        return Query(connection, """
            SELECT item_id, identity, state, error_code, error_args, language, speech_ms, largest_share, prepared_utc FROM preparations;
            """, r => new PreparationRecord(Guid.Parse(r.GetString(0)), r.GetString(1), Enum.Parse<PreparationState>(r.GetString(2)),
            NullableString(r, 3), ReadArgs(NullableString(r, 4)), NullableString(r, 5), r.GetInt64(6), r.GetDouble(7), Utc(r.GetString(8))));
    });

    /// <summary>Stores a finished preparation: the file's phrases are replaced by the new ones and its
    /// preparation recorded, in one transaction. Labels stay, and a label whose phrase came back takes
    /// its new fingerprint, so references follow a new voice model (review 12).</summary>
    public static void SavePreparation(string projectFolder, PreparationRecord preparation, IReadOnlyList<PhraseRecord> phrases,
        IReadOnlyDictionary<string, IReadOnlyList<PhraseWord>>? words = null, SoundWindowsRecord? sounds = null) =>
        Write(projectFolder, "preparation write", (connection, transaction) =>
        {
            var item = Id(preparation.ItemId);
            if (!Exists(connection, transaction, "SELECT 1 FROM source_items WHERE id = $id;", item)) return;
            Run(connection, transaction, "DELETE FROM phrases WHERE item_id = $id;", ("$id", item));
            foreach (var phrase in phrases)
                Run(connection, transaction, """
                    INSERT INTO phrases (id, item_id, start_ms, end_ms, text, quality, embedding, unstable, voice_group, sample_rank, style)
                    VALUES ($id, $item, $start, $end, $text, $quality, $vector, $unstable, $group, $rank, $style)
                    ON CONFLICT(id) DO NOTHING;
                    """, ("$id", phrase.Id), ("$item", item), ("$start", phrase.StartMs), ("$end", phrase.EndMs), ("$text", phrase.Text),
                    ("$quality", phrase.Quality), ("$vector", phrase.Vector is null ? null : VoiceMath.ToBytes(phrase.Vector)),
                    ("$unstable", phrase.Unstable ? 1 : 0), ("$group", phrase.Group), ("$rank", phrase.SampleRank),
                    ("$style", phrase.Style is null ? null : VoiceMath.ToBytes(phrase.Style)));
            // D234: a label whose phrase came back keeps its style (same audio, same span), or takes the phrase's when it has one.
            Run(connection, transaction, """
                UPDATE phrase_labels SET embedding = (SELECT p.embedding FROM phrases p WHERE p.id = phrase_labels.phrase_id),
                    style = COALESCE((SELECT p.style FROM phrases p WHERE p.id = phrase_labels.phrase_id), style)
                WHERE item_id = $item AND EXISTS (SELECT 1 FROM phrases p WHERE p.id = phrase_labels.phrase_id AND p.embedding IS NOT NULL);
                """, ("$item", item));
            // S5: the phrases' words and the file's special-sound windows.
            WritePreparationExtras(connection, transaction, preparation.ItemId, words, sounds);
            UpsertPreparation(connection, transaction, preparation);
        });

    /// <summary>Records a failed preparation; the file's earlier phrases, if any, are dropped, since
    /// they no longer match what it depends on.</summary>
    public static void SavePreparationFailure(string projectFolder, PreparationRecord preparation) =>
        Write(projectFolder, "preparation write", (connection, transaction) =>
        {
            var item = Id(preparation.ItemId);
            if (!Exists(connection, transaction, "SELECT 1 FROM source_items WHERE id = $id;", item)) return;
            Run(connection, transaction, "DELETE FROM phrases WHERE item_id = $id;", ("$id", item));
            UpsertPreparation(connection, transaction, preparation);
        });

    /// <summary>«Reintentar»: the file's failed preparation goes, so it is queued again.</summary>
    public static void ClearPreparation(string projectFolder, Guid itemId) =>
        Write(projectFolder, "preparation write", (connection, transaction) =>
            Run(connection, transaction, "DELETE FROM preparations WHERE item_id = $id;", ("$id", Id(itemId))));

    static void UpsertPreparation(SqliteConnection connection, SqliteTransaction transaction, PreparationRecord p) =>
        Run(connection, transaction, """
            INSERT INTO preparations (item_id, identity, state, error_code, error_args, language, speech_ms, largest_share, prepared_utc)
            VALUES ($id, $identity, $state, $err, $eargs, $lang, $speech, $share, $utc)
            ON CONFLICT(item_id) DO UPDATE SET identity = excluded.identity, state = excluded.state, error_code = excluded.error_code,
                error_args = excluded.error_args, language = excluded.language, speech_ms = excluded.speech_ms,
                largest_share = excluded.largest_share, prepared_utc = excluded.prepared_utc;
            """, ("$id", Id(p.ItemId)), ("$identity", p.Identity), ("$state", p.State.ToString()), ("$err", p.ErrorCode),
            ("$eargs", WriteArgs(p.ErrorArgs)), ("$lang", p.Language), ("$speech", p.SpeechMs), ("$share", p.LargestShare),
            ("$utc", Text(p.PreparedUtc)));

    public static void AddVoice(string projectFolder, VoiceRecord voice) => Write(projectFolder, "voice add", (connection, transaction) =>
        Run(connection, transaction, """
            INSERT INTO voices (id, name, position, created_utc, min_similarity, margin) VALUES ($id, $name, $position, $utc, $min, $margin);
            """, ("$id", Id(voice.Id)), ("$name", voice.Name), ("$position", voice.Position), ("$utc", Text(voice.CreatedUtc)),
            ("$min", voice.MinSimilarity), ("$margin", voice.Margin)));

    public static void RenameVoice(string projectFolder, Guid voiceId, string name) => Write(projectFolder, "voice rename", (connection, transaction) =>
        Run(connection, transaction, "UPDATE voices SET name = $name WHERE id = $id;", ("$id", Id(voiceId)), ("$name", name)));

    public static void SetVoiceStrictness(string projectFolder, Guid voiceId, double? minSimilarity, double? margin) =>
        Write(projectFolder, "voice strictness write", (connection, transaction) =>
            Run(connection, transaction, "UPDATE voices SET min_similarity = $min, margin = $margin WHERE id = $id;",
                ("$id", Id(voiceId)), ("$min", minSimilarity), ("$margin", margin)));

    /// <summary>D307: the search near a character's name, as I set it; null, by itself or its own name.</summary>
    public static void SetVoiceNamed(string projectFolder, Guid voiceId, bool? on, IReadOnlyList<string>? words) =>
        Write(projectFolder, "voice name search write", (connection, transaction) =>
            Run(connection, transaction, "UPDATE voices SET named_on = $on, named_words = $words WHERE id = $id;",
                ("$id", Id(voiceId)), ("$on", on is { } value ? value ? 1 : 0 : null), ("$words", words is null ? null : JsonSerializer.Serialize(words))));

    /// <summary>Removes a character (D87 point 9): its references and its answers go with it, in one
    /// transaction, so its samples are unassigned again. «No es de la lista» said on its suggestions stays,
    /// for no character in particular (D90).</summary>
    public static void DeleteVoice(string projectFolder, Guid voiceId) => Write(projectFolder, "voice delete", (connection, transaction) =>
    {
        Run(connection, transaction, "UPDATE phrase_labels SET voice_id = NULL WHERE voice_id = $id AND kind = 'Other';", ("$id", Id(voiceId)));
        Run(connection, transaction, "DELETE FROM phrase_labels WHERE voice_id = $id;", ("$id", Id(voiceId)));
        Run(connection, transaction, "DELETE FROM source_answers WHERE voice_id = $id;", ("$id", Id(voiceId)));
        // S5: the character's clips stay, without character and pending.
        Run(connection, transaction, """
            UPDATE clips SET state = 'Pending', voice_id = NULL,
                reasons = CASE WHEN reasons = '' THEN 'voice' WHEN ',' || reasons || ',' LIKE '%,voice,%' THEN reasons ELSE reasons || ',voice' END
            WHERE voice_id = $id;
            """, ("$id", Id(voiceId)));
        // N2: its composed clips wait again; the foreign key leaves them without character.
        if (SqliteStore.CurrentVersion(connection) >= ComposedVersion)
            Run(connection, transaction, "UPDATE composed_clips SET state = 'Pending', reviewed = 0 WHERE voice_id = $id AND state = 'Published';", ("$id", Id(voiceId)));
        Run(connection, transaction, "DELETE FROM voices WHERE id = $id;", ("$id", Id(voiceId)));
    });

    /// <summary>A label for a phrase, replacing the one it had; null removes it. With
    /// <paramref name="newVoice"/>, the character is created in the same transaction («+ Otro personaje»).</summary>
    public static void SetLabel(string projectFolder, string phraseId, LabelRecord? label, VoiceRecord? newVoice = null) =>
        Write(projectFolder, "label write", (connection, transaction) =>
        {
            if (newVoice is { } voice)
                Run(connection, transaction, """
                    INSERT INTO voices (id, name, position, created_utc, min_similarity, margin) VALUES ($id, $name, $position, $utc, NULL, NULL);
                    """, ("$id", Id(voice.Id)), ("$name", voice.Name), ("$position", voice.Position), ("$utc", Text(voice.CreatedUtc)));
            Run(connection, transaction, "DELETE FROM phrase_labels WHERE phrase_id = $id;", ("$id", phraseId));
            if (label is null) return;
            Run(connection, transaction, """
                INSERT INTO phrase_labels (phrase_id, item_id, kind, voice_id, start_ms, end_ms, text, embedding, labeled_utc, style)
                VALUES ($phrase, $item, $kind, $voice, $start, $end, $text, $vector, $utc, $style);
                """, ("$phrase", label.PhraseId), ("$item", Id(label.ItemId)), ("$kind", label.Kind.ToString()),
                ("$voice", label.VoiceId is { } v ? Id(v) : null), ("$start", label.StartMs), ("$end", label.EndMs), ("$text", label.Text),
                ("$vector", label.Vector is null ? null : VoiceMath.ToBytes(label.Vector)), ("$utc", Text(label.LabeledUtc)),
                ("$style", label.Style is null ? null : VoiceMath.ToBytes(label.Style)));
        });

    /// <summary>D278: several labels in one transaction, each replacing the one its phrase had, with <paramref name="newVoice"/>
    /// created first (a possible new character named).</summary>
    public static void SetLabels(string projectFolder, IReadOnlyList<LabelRecord> labels, VoiceRecord? newVoice = null) =>
        Write(projectFolder, "labels write", (connection, transaction) =>
        {
            if (newVoice is { } voice)
                Run(connection, transaction, """
                    INSERT INTO voices (id, name, position, created_utc, min_similarity, margin) VALUES ($id, $name, $position, $utc, NULL, NULL);
                    """, ("$id", Id(voice.Id)), ("$name", voice.Name), ("$position", voice.Position), ("$utc", Text(voice.CreatedUtc)));
            foreach (var label in labels)
            {
                Run(connection, transaction, "DELETE FROM phrase_labels WHERE phrase_id = $id;", ("$id", label.PhraseId));
                Run(connection, transaction, """
                    INSERT INTO phrase_labels (phrase_id, item_id, kind, voice_id, start_ms, end_ms, text, embedding, labeled_utc, style)
                    VALUES ($phrase, $item, $kind, $voice, $start, $end, $text, $vector, $utc, $style);
                    """, ("$phrase", label.PhraseId), ("$item", Id(label.ItemId)), ("$kind", label.Kind.ToString()),
                    ("$voice", label.VoiceId is { } v ? Id(v) : null), ("$start", label.StartMs), ("$end", label.EndMs), ("$text", label.Text),
                    ("$vector", label.Vector is null ? null : VoiceMath.ToBytes(label.Vector)), ("$utc", Text(label.LabeledUtc)),
                    ("$style", label.Style is null ? null : VoiceMath.ToBytes(label.Style)));
            }
        });

    /// <summary>D234: the spans whose style is still missing, by file: phrases with a fingerprint, and labels (but «Varias
    /// voces») whose own phrase is gone. Read without migrating; before the style column, every phrase with a fingerprint.</summary>
    public static IReadOnlyDictionary<Guid, List<(string Id, long StartMs, long EndMs)>> ReadMissingStyles(string projectFolder) => SqliteStore.Guard("styles read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        var result = new Dictionary<Guid, List<(string, long, long)>>();
        if (version < VoicesVersion) return (IReadOnlyDictionary<Guid, List<(string, long, long)>>)result;
        var rows = Query(connection, version >= StyleVersion
            ? """
              SELECT item_id, id, start_ms, end_ms FROM phrases WHERE style IS NULL AND embedding IS NOT NULL
              UNION ALL
              SELECT item_id, phrase_id, start_ms, end_ms FROM phrase_labels l
              WHERE style IS NULL AND embedding IS NOT NULL AND kind <> 'Mixed' AND NOT EXISTS (SELECT 1 FROM phrases p WHERE p.id = l.phrase_id);
              """
            : "SELECT item_id, id, start_ms, end_ms FROM phrases WHERE embedding IS NOT NULL;",
            r => (Item: Guid.Parse(r.GetString(0)), Id: r.GetString(1), Start: r.GetInt64(2), End: r.GetInt64(3)));
        foreach (var row in rows)
        {
            if (!result.TryGetValue(row.Item, out var list)) result[row.Item] = list = [];
            list.Add((row.Id, row.Start, row.End));
        }
        foreach (var list in result.Values) list.Sort((a, b) => a.Item2.CompareTo(b.Item2));
        return result;
    });

    /// <summary>D234: stores worked-out styles, on the phrase and on its label, in one transaction.</summary>
    public static void SaveStyles(string projectFolder, IReadOnlyList<(string Id, float[] Style)> styles) =>
        Write(projectFolder, "styles write", (connection, transaction) =>
        {
            using var phrase = connection.CreateCommand();
            phrase.Transaction = transaction;
            phrase.CommandText = "UPDATE phrases SET style = $style WHERE id = $id;";
            var phraseId = phrase.Parameters.Add("$id", SqliteType.Text);
            var phraseStyle = phrase.Parameters.Add("$style", SqliteType.Blob);
            using var label = connection.CreateCommand();
            label.Transaction = transaction;
            label.CommandText = "UPDATE phrase_labels SET style = $style WHERE phrase_id = $id;";
            var labelId = label.Parameters.Add("$id", SqliteType.Text);
            var labelStyle = label.Parameters.Add("$style", SqliteType.Blob);
            foreach (var (id, style) in styles)
            {
                var bytes = VoiceMath.ToBytes(style);
                phraseId.Value = labelId.Value = id;
                phraseStyle.Value = labelStyle.Value = bytes;
                phrase.ExecuteNonQuery();
                label.ExecuteNonQuery();
            }
        });

    /// <summary>«Todo el audio de esta fuente es de X» (D85); null removes the answer. With
    /// <paramref name="newVoice"/>, the character is created in the same transaction.</summary>
    public static void SetAnswer(string projectFolder, Guid itemId, AnswerRecord? answer, VoiceRecord? newVoice = null) =>
        Write(projectFolder, "answer write", (connection, transaction) =>
        {
            if (newVoice is { } voice)
                Run(connection, transaction, """
                    INSERT INTO voices (id, name, position, created_utc, min_similarity, margin) VALUES ($id, $name, $position, $utc, NULL, NULL);
                    """, ("$id", Id(voice.Id)), ("$name", voice.Name), ("$position", voice.Position), ("$utc", Text(voice.CreatedUtc)));
            Run(connection, transaction, "DELETE FROM source_answers WHERE item_id = $id;", ("$id", Id(itemId)));
            if (answer is not null)
                Run(connection, transaction, "INSERT INTO source_answers (item_id, voice_id, answered_utc) VALUES ($id, $voice, $utc);",
                    ("$id", Id(itemId)), ("$voice", Id(answer.VoiceId)), ("$utc", Text(answer.AnsweredUtc)));
        });

    public static void SetItemFlag(string projectFolder, Guid itemId, string flag, bool on, DateTimeOffset utc) =>
        Write(projectFolder, "item flag write", (connection, transaction) =>
        {
            if (on)
                Run(connection, transaction, "INSERT INTO item_flags (item_id, flag, flagged_utc) VALUES ($id, $flag, $utc) ON CONFLICT DO NOTHING;",
                    ("$id", Id(itemId)), ("$flag", flag), ("$utc", Text(utc)));
            else Run(connection, transaction, "DELETE FROM item_flags WHERE item_id = $id AND flag = $flag;", ("$id", Id(itemId)), ("$flag", flag));
        });

    static List<T> Query<T>(SqliteConnection connection, string sql, Func<SqliteDataReader, T> read)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var result = new List<T>();
        while (reader.Read()) result.Add(read(reader));
        return result;
    }

    static bool Exists(SqliteConnection connection, SqliteTransaction transaction, string sql, string id)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteScalar() is not null;
    }
}
