using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

internal sealed record SourceRecord(
    Guid Id,
    SourceKind Kind,
    string Name,
    string Origin,
    DateTimeOffset AddedUtc,
    int Position,
    string? ManualLanguage,
    long? RangeStartMs,
    long? RangeEndMs,
    // S9 (D129): the track the source chose, as JSON (SourceTrackChoice); null copies the main track.
    string? AudioTrack = null);

internal sealed record SourceItemRecord(
    Guid Id,
    Guid SourceId,
    string Name,
    string? RelativePath,
    int Position,
    DateTimeOffset AddedUtc,
    bool AddedByWatch,
    long? OriginalSize = null,
    string? OriginalSha256 = null,
    string? AudioSha256 = null,
    string? AudioFile = null,
    long? DurationMs = null,
    long? AudioBytes = null,
    SourceItemState State = SourceItemState.Waiting,
    string? ErrorCode = null,
    IReadOnlyDictionary<string, string>? ErrorArgs = null,
    string? DetectedLanguage = null,
    bool LanguageDoubtful = false,
    int LanguageAgreeing = 0,
    int LanguageCounted = 0,
    string? ManualLanguage = null,
    // S9 (D129): the track the file was copied from, as JSON (AudioTrackUsedDto).
    string? AudioTrack = null,
    // S9: the original's last write time (UTC ticks) when its hash was taken, so an unchanged file is not hashed again.
    long? OriginalMtime = null,
    // D235 (170 C): read from item_flags, never written by UpdateItem. Its original is no longer in its watched folder; I chose to keep
    // it without a notice; it is excluded from the project.
    bool Gone = false,
    bool GoneKept = false,
    bool Excluded = false)
{
    public bool Copied => AudioFile is not null;
}

/// <summary>D235: the item flags of a folder's files (stored in <c>item_flags</c>, schema 5, so no migration).</summary>
internal static class SourceItemFlags
{
    /// <summary>The original is no longer at its place in the watched folder (seen by a scan that listed the folder).</summary>
    public const string Gone = "gone_from_folder";
    /// <summary>«Mantener y no avisar más»: still listed under «Ya no están», no longer counted as a notice.</summary>
    public const string GoneKept = "gone_kept";
    /// <summary>«Excluir del proyecto»: not acquired, prepared, extracted or recognized; its phrases and clips stay.</summary>
    public const string Excluded = "excluded";
}

/// <summary>D235: what removing some files would take with them: their phrases, their clips (published ones among them), the
/// composed lines that use a piece of theirs and the voice samples confirmed in them (M9.6).</summary>
internal sealed record ItemsImpact(int Phrases, int Clips, int Published, int Composed, int Samples);

/// <summary>The sources of a project and their files (S3).</summary>
internal sealed record ProjectSources(IReadOnlyList<SourceRecord> Sources, IReadOnlyList<SourceItemRecord> Items)
{
    public static readonly ProjectSources Empty = new([], []);
    public IEnumerable<SourceItemRecord> ItemsOf(Guid sourceId) => Items.Where(i => i.SourceId == sourceId).OrderBy(i => i.Position);
}

internal static partial class ProjectStore
{
    const int SourcesVersion = 3;
    const int TracksVersion = 9;

    /// <summary>The project's sources; a project from before S3 has none. Read without migrating. A
    /// value this Clipper cannot read (a state from a later one, a damaged row) is a typed
    /// <see cref="ErrorCodes.ProjectUnreadable"/>.</summary>
    public static ProjectSources ReadSources(string projectFolder)
    {
        try { return ReadSourcesCore(projectFolder); }
        catch (Exception ex) when (ex is ArgumentException or FormatException or JsonException or OverflowException)
        {
            throw new ClipperException(ErrorCodes.ProjectUnreadable, $"{projectFolder}: {ex.Message}", inner: ex);
        }
    }

    static ProjectSources ReadSourcesCore(string projectFolder) => SqliteStore.Guard("sources read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        if (version < SourcesVersion) return ProjectSources.Empty;
        // S9: the track columns exist from schema 9; an older project is read as it is, without migrating.
        var tracks = version >= TracksVersion;
        var sources = new List<SourceRecord>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = $"""
                SELECT id, kind, name, origin, added_utc, position, manual_language, range_start_ms, range_end_ms{(tracks ? ", audio_track" : "")}
                FROM sources ORDER BY position;
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
                sources.Add(new SourceRecord(
                    Guid.Parse(reader.GetString(0)), Enum.Parse<SourceKind>(reader.GetString(1)), reader.GetString(2), reader.GetString(3),
                    Utc(reader.GetString(4)), reader.GetInt32(5), NullableString(reader, 6), NullableLong(reader, 7), NullableLong(reader, 8),
                    tracks ? NullableString(reader, 9) : null));
        }
        var items = new List<SourceItemRecord>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = $"SELECT {ItemColumns}{(tracks ? ", audio_track, original_mtime" : "")} FROM source_items ORDER BY position;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                items.Add(ReadItem(reader) with { AudioTrack = tracks ? NullableString(reader, 21) : null, OriginalMtime = tracks ? NullableLong(reader, 22) : null });
        }
        // D235: a folder's files that left it, kept without a notice, or excluded.
        if (version >= 5)
        {
            var flags = new Dictionary<Guid, (bool Gone, bool Kept, bool Excluded)>();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT item_id, flag FROM item_flags WHERE flag IN ($gone, $kept, $excluded);";
            command.Parameters.AddWithValue("$gone", SourceItemFlags.Gone);
            command.Parameters.AddWithValue("$kept", SourceItemFlags.GoneKept);
            command.Parameters.AddWithValue("$excluded", SourceItemFlags.Excluded);
            using (var reader = command.ExecuteReader())
                while (reader.Read())
                {
                    var id = Guid.Parse(reader.GetString(0));
                    var f = flags.GetValueOrDefault(id);
                    flags[id] = reader.GetString(1) switch
                    {
                        SourceItemFlags.Gone => f with { Gone = true },
                        SourceItemFlags.GoneKept => f with { Kept = true },
                        _ => f with { Excluded = true },
                    };
                }
            if (flags.Count > 0)
                for (var i = 0; i < items.Count; i++)
                    if (flags.TryGetValue(items[i].Id, out var f))
                        items[i] = items[i] with { Gone = f.Gone, GoneKept = f.Gone && f.Kept, Excluded = f.Excluded };
        }
        return new ProjectSources(sources, items);
    });

    /// <summary>D235: a scan of a watched folder that listed it: the files no longer at their place are marked gone, and the ones
    /// back lose both marks (so leaving again is told again). One transaction.</summary>
    public static void SetGone(string projectFolder, IReadOnlyCollection<Guid> gone, IReadOnlyCollection<Guid> back, DateTimeOffset utc) =>
        Write(projectFolder, "source item flag write", (connection, transaction) =>
        {
            foreach (var id in gone)
                Run(connection, transaction, "INSERT INTO item_flags (item_id, flag, flagged_utc) VALUES ($id, $flag, $utc) ON CONFLICT DO NOTHING;",
                    ("$id", Id(id)), ("$flag", SourceItemFlags.Gone), ("$utc", Text(utc)));
            foreach (var id in back)
                Run(connection, transaction, "DELETE FROM item_flags WHERE item_id = $id AND flag IN ($gone, $kept);",
                    ("$id", Id(id)), ("$gone", SourceItemFlags.Gone), ("$kept", SourceItemFlags.GoneKept));
        });

    /// <summary>D235: one flag set or cleared on several files, in one transaction.</summary>
    public static void SetItemsFlag(string projectFolder, IReadOnlyCollection<Guid> itemIds, string flag, bool on, DateTimeOffset utc) =>
        Write(projectFolder, "source item flag write", (connection, transaction) =>
        {
            foreach (var id in itemIds)
                if (on)
                    Run(connection, transaction, "INSERT INTO item_flags (item_id, flag, flagged_utc) VALUES ($id, $flag, $utc) ON CONFLICT DO NOTHING;",
                        ("$id", Id(id)), ("$flag", flag), ("$utc", Text(utc)));
                else Run(connection, transaction, "DELETE FROM item_flags WHERE item_id = $id AND flag = $flag;", ("$id", Id(id)), ("$flag", flag));
        });

    /// <summary>D235: the counts of <see cref="ItemsImpact"/> for some files, in one query. Read without migrating.</summary>
    public static ItemsImpact ReadItemsImpact(string projectFolder, IReadOnlyCollection<Guid> itemIds) => SqliteStore.Guard("source items impact read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        if (version < VoicesVersion || itemIds.Count == 0) return new ItemsImpact(0, 0, 0, 0, 0);
        var clips = version >= 6;
        var composed = version >= ComposedVersion;
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            WITH sel(id) AS (SELECT value FROM json_each($ids))
            SELECT (SELECT COUNT(*) FROM phrases WHERE item_id IN (SELECT id FROM sel)),
                   {(clips ? "(SELECT COUNT(*) FROM clips WHERE item_id IN (SELECT id FROM sel))" : "0")},
                   {(clips ? "(SELECT COUNT(*) FROM clips WHERE item_id IN (SELECT id FROM sel) AND state = 'Published')" : "0")},
                   {(composed ? ComposedUsingSelection : "0")},
                   (SELECT COUNT(*) FROM phrase_labels WHERE item_id IN (SELECT id FROM sel) AND kind = 'Voice');
            """;
        command.Parameters.AddWithValue("$ids", JsonSerializer.Serialize(itemIds.Select(Id)));
        using var reader = command.ExecuteReader();
        reader.Read();
        return new ItemsImpact(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4));
    });

    /// <summary>M7.4: the clips of these files, all and published, for Clipper's choice of which copy of a repeated episode stays. Read without migrating.</summary>
    public static IReadOnlyDictionary<Guid, (int Clips, int Published)> CountClipsOf(string projectFolder, IReadOnlyCollection<Guid> itemIds) => SqliteStore.Guard("clips by file read", () =>
    {
        var counts = new Dictionary<Guid, (int, int)>();
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < 6 || itemIds.Count == 0) return counts;
        using var command = connection.CreateCommand();
        command.CommandText = """
            WITH sel(id) AS (SELECT value FROM json_each($ids))
            SELECT item_id, COUNT(*), SUM(state = 'Published') FROM clips WHERE item_id IN (SELECT id FROM sel) GROUP BY item_id;
            """;
        command.Parameters.AddWithValue("$ids", JsonSerializer.Serialize(itemIds.Select(Id)));
        using var reader = command.ExecuteReader();
        while (reader.Read()) counts[Guid.Parse(reader.GetString(0))] = (reader.GetInt32(1), reader.GetInt32(2));
        return counts;
    });

    /// <summary>M9.6: what goes with each of these files, for a card whose totals follow the ones left marked. Read without migrating.</summary>
    public static IReadOnlyDictionary<Guid, ItemsImpact> ReadImpactOfEach(string projectFolder, IReadOnlyCollection<Guid> itemIds) => SqliteStore.Guard("source items impact read by file", () =>
    {
        var each = itemIds.ToDictionary(i => i, _ => new ItemsImpact(0, 0, 0, 0, 0));
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        if (version < VoicesVersion || itemIds.Count == 0) return each;
        void Count(string sql, Func<ItemsImpact, SqliteDataReader, ItemsImpact> with)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "WITH sel(id) AS (SELECT value FROM json_each($ids)) " + sql;
            command.Parameters.AddWithValue("$ids", JsonSerializer.Serialize(itemIds.Select(Id)));
            using var reader = command.ExecuteReader();
            while (reader.Read()) if (Guid.Parse(reader.GetString(0)) is var id) each[id] = with(each[id], reader);
        }
        Count("SELECT item_id, COUNT(*) FROM phrases WHERE item_id IN (SELECT id FROM sel) GROUP BY item_id;", (i, r) => i with { Phrases = r.GetInt32(1) });
        Count("SELECT item_id, COUNT(*) FROM phrase_labels WHERE item_id IN (SELECT id FROM sel) AND kind = 'Voice' GROUP BY item_id;", (i, r) => i with { Samples = r.GetInt32(1) });
        if (version >= 6) Count("SELECT item_id, COUNT(*), SUM(state = 'Published') FROM clips WHERE item_id IN (SELECT id FROM sel) GROUP BY item_id;", (i, r) => i with { Clips = r.GetInt32(1), Published = r.GetInt32(2) });
        return each;
    });

    /// <summary>The composed lines with a piece cut from a file of «sel».</summary>
    const string ComposedUsingSelection = """
        (SELECT COUNT(*) FROM composed_clips c WHERE EXISTS (SELECT 1 FROM json_each(c.pieces) j WHERE json_extract(j.value, '$.itemId') IN (SELECT id FROM sel)))
        """;

    /// <summary>D235 «Quitarlos del proyecto»: the composed lines that use a piece of these files go, then the files' rows, which take
    /// their preparation, phrases, labels, answers, flags, sound windows, extraction, clips and their history with them (foreign keys),
    /// in one transaction. Returns the composed lines removed.</summary>
    public static int DeleteItems(string projectFolder, IReadOnlyCollection<Guid> itemIds, (string Key, string Value)? setting = null)
    {
        var removed = 0;
        Write(projectFolder, "source items delete", (connection, transaction) =>
        {
            var ids = JsonSerializer.Serialize(itemIds.Select(Id));
            if (SqliteStore.CurrentVersion(connection) >= ComposedVersion)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = """
                    WITH sel(id) AS (SELECT value FROM json_each($ids))
                    DELETE FROM composed_clips WHERE EXISTS (SELECT 1 FROM json_each(composed_clips.pieces) j
                        WHERE json_extract(j.value, '$.itemId') IN (SELECT id FROM sel));
                    """;
                command.Parameters.AddWithValue("$ids", ids);
                removed = command.ExecuteNonQuery();
            }
            Run(connection, transaction, "DELETE FROM source_items WHERE id IN (SELECT value FROM json_each($ids));", ("$ids", ids));
            if (setting is { } kept)
                Run(connection, transaction, "INSERT INTO project_settings (key, value) VALUES ($key, $value) ON CONFLICT(key) DO UPDATE SET value = excluded.value;",
                    ("$key", kept.Key), ("$value", kept.Value));
        });
        return removed;
    }

    /// <summary>Adds a source with its first files, in one transaction.</summary>
    public static void AddSource(string projectFolder, SourceRecord source, IReadOnlyList<SourceItemRecord> items) =>
        Write(projectFolder, "source add", (connection, transaction) =>
        {
            Run(connection, transaction, """
                INSERT INTO sources (id, kind, name, origin, added_utc, position, manual_language, range_start_ms, range_end_ms, audio_track)
                VALUES ($id, $kind, $name, $origin, $added, $position, $lang, $start, $end, $track);
                """, ("$id", Id(source.Id)), ("$kind", source.Kind.ToString()), ("$name", source.Name), ("$origin", source.Origin),
                ("$added", Text(source.AddedUtc)), ("$position", source.Position), ("$lang", source.ManualLanguage),
                ("$start", source.RangeStartMs), ("$end", source.RangeEndMs), ("$track", source.AudioTrack));
            foreach (var item in items) InsertItem(connection, transaction, item);
        });

    public static void AddItems(string projectFolder, IReadOnlyList<SourceItemRecord> items) =>
        Write(projectFolder, "source items add", (connection, transaction) =>
        {
            foreach (var item in items) InsertItem(connection, transaction, item);
        });

    /// <summary>Writes every column of a file's row.</summary>
    public static void UpdateItem(string projectFolder, SourceItemRecord item) =>
        Write(projectFolder, "source item write", (connection, transaction) =>
            Run(connection, transaction, """
                UPDATE source_items SET name = $name, relative_path = $rel, original_size = $osize, original_sha256 = $osha,
                    audio_sha256 = $asha, audio_file = $afile, duration_ms = $dur, audio_bytes = $abytes, state = $state,
                    error_code = $err, error_args = $eargs, detected_language = $dlang, language_doubtful = $doubt,
                    language_agreeing = $agree, language_counted = $counted, manual_language = $mlang, audio_track = $track,
                    original_mtime = $omtime
                WHERE id = $id;
                """, ItemParameters(item)));

    public static void DeleteItem(string projectFolder, Guid itemId) =>
        Write(projectFolder, "source item delete", (connection, transaction) =>
            Run(connection, transaction, "DELETE FROM source_items WHERE id = $id;", ("$id", Id(itemId))));

    public static void DeleteSource(string projectFolder, Guid sourceId) =>
        Write(projectFolder, "source delete", (connection, transaction) =>
        {
            Run(connection, transaction, "DELETE FROM source_items WHERE source_id = $id;", ("$id", Id(sourceId)));
            Run(connection, transaction, "DELETE FROM sources WHERE id = $id;", ("$id", Id(sourceId)));
        });

    /// <summary>A hand choice of language for the whole source: it replaces the files' own hand
    /// choices, so every file follows it (D80, point 5).</summary>
    public static void SetSourceLanguage(string projectFolder, Guid sourceId, string? language) =>
        Write(projectFolder, "source language write", (connection, transaction) =>
        {
            Run(connection, transaction, "UPDATE sources SET manual_language = $lang WHERE id = $id;", ("$id", Id(sourceId)), ("$lang", language));
            Run(connection, transaction, "UPDATE source_items SET manual_language = NULL WHERE source_id = $id;", ("$id", Id(sourceId)));
        });

    public static void SetItemLanguage(string projectFolder, Guid itemId, string? language) =>
        Write(projectFolder, "source item language write", (connection, transaction) =>
            Run(connection, transaction, "UPDATE source_items SET manual_language = $lang WHERE id = $id;", ("$id", Id(itemId)), ("$lang", language)));

    public static void RenameSource(string projectFolder, Guid sourceId, string name) =>
        Write(projectFolder, "source rename", (connection, transaction) =>
            Run(connection, transaction, "UPDATE sources SET name = $name WHERE id = $id;", ("$id", Id(sourceId)), ("$name", name)));

    public static void SetRange(string projectFolder, Guid sourceId, long? startMs, long? endMs) =>
        Write(projectFolder, "source range write", (connection, transaction) =>
            Run(connection, transaction, "UPDATE sources SET range_start_ms = $start, range_end_ms = $end WHERE id = $id;",
                ("$id", Id(sourceId)), ("$start", startMs), ("$end", endMs)));

    // ------------------------------------------------------------------ helpers

    const string ItemColumns = """
        id, source_id, name, relative_path, position, added_utc, added_by_watch, original_size, original_sha256, audio_sha256,
        audio_file, duration_ms, audio_bytes, state, error_code, error_args, detected_language, language_doubtful,
        language_agreeing, language_counted, manual_language
        """;

    static SourceItemRecord ReadItem(SqliteDataReader reader) => new(
        Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)), reader.GetString(2), NullableString(reader, 3), reader.GetInt32(4),
        Utc(reader.GetString(5)), reader.GetInt64(6) != 0, NullableLong(reader, 7), NullableString(reader, 8), NullableString(reader, 9),
        NullableString(reader, 10), NullableLong(reader, 11), NullableLong(reader, 12), Enum.Parse<SourceItemState>(reader.GetString(13)),
        NullableString(reader, 14), ReadArgs(NullableString(reader, 15)), NullableString(reader, 16), reader.GetInt64(17) != 0,
        reader.GetInt32(18), reader.GetInt32(19), NullableString(reader, 20));

    static void InsertItem(SqliteConnection connection, SqliteTransaction transaction, SourceItemRecord item) =>
        Run(connection, transaction, $"""
            INSERT INTO source_items ({ItemColumns}, audio_track, original_mtime) VALUES ($id, $source, $name, $rel, $position, $added, $watch, $osize,
                $osha, $asha, $afile, $dur, $abytes, $state, $err, $eargs, $dlang, $doubt, $agree, $counted, $mlang, $track, $omtime);
            """, [.. ItemParameters(item), ("$source", Id(item.SourceId)), ("$position", item.Position), ("$added", Text(item.AddedUtc)),
            ("$watch", item.AddedByWatch ? 1 : 0)]);

    static (string, object?)[] ItemParameters(SourceItemRecord item) =>
    [
        ("$id", Id(item.Id)), ("$name", item.Name), ("$rel", item.RelativePath), ("$osize", item.OriginalSize), ("$osha", item.OriginalSha256),
        ("$asha", item.AudioSha256), ("$afile", item.AudioFile), ("$dur", item.DurationMs), ("$abytes", item.AudioBytes),
        ("$state", item.State.ToString()), ("$err", item.ErrorCode), ("$eargs", WriteArgs(item.ErrorArgs)), ("$dlang", item.DetectedLanguage),
        ("$doubt", item.LanguageDoubtful ? 1 : 0), ("$agree", item.LanguageAgreeing), ("$counted", item.LanguageCounted),
        ("$mlang", item.ManualLanguage), ("$track", item.AudioTrack), ("$omtime", item.OriginalMtime),
    ];

    static string Id(Guid id) => id.ToString("D");
    static string Text(DateTimeOffset utc) => utc.ToString("O", CultureInfo.InvariantCulture);
    static DateTimeOffset Utc(string text) => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture);
    static string? NullableString(SqliteDataReader reader, int i) => reader.IsDBNull(i) ? null : reader.GetString(i);
    static long? NullableLong(SqliteDataReader reader, int i) => reader.IsDBNull(i) ? null : reader.GetInt64(i);

    static string? WriteArgs(IReadOnlyDictionary<string, string>? args) => args is null || args.Count == 0 ? null : JsonSerializer.Serialize(args);

    static IReadOnlyDictionary<string, string>? ReadArgs(string? json) =>
        json is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(json);
}
