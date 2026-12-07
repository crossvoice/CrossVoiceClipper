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
    long? OriginalMtime = null)
{
    public bool Copied => AudioFile is not null;
}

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
        return new ProjectSources(sources, items);
    });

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
