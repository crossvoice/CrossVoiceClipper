using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>A piece of a composed clip (N2): the file it was cut from, its edges in that file's audio copy, the words it says and the
/// phrase they come from.</summary>
internal sealed record ComposedPieceRecord(Guid ItemId, long StartMs, long EndMs, string Text, string Key, string PhraseId, string PhraseText,
    string ItemName, string SourceName, string Origin,
    // D317: on each piece of a line joined inside a scene but its first, how it is joined to the one before (SceneJoinKinds).
    string? Join = null,
    // D319: on those same pieces, how long the whole joined line sounds, which their edges do not say: a line of the Compositor can hold it among others.
    long? JoinMs = null);

/// <summary>A composed clip (N2, D212): kept apart from <c>clips</c>, always marked as composed.</summary>
internal sealed record ComposedRecord(
    string Id,
    Guid? VoiceId,
    string? CategoryId,
    string Text,
    string LineKey,
    string? Translation,
    string? TranslationLanguage,
    ClipState State,
    ComposedOrigin Origin,
    string Model,
    bool Cleaned,
    string MasterFile,
    string Sha256,
    long DurationMs,
    IReadOnlyList<ComposedPieceRecord> Pieces,
    bool Reviewed,
    DateTimeOffset CreatedUtc);

internal static partial class ProjectStore
{
    const int ComposedVersion = 10;

    const string ComposedColumns = "id, voice_id, category_id, text, line_key, translation, translation_language, state, origin, model, cleaned, " +
        "master_file, sha256, duration_ms, pieces, reviewed, created_utc";

    static readonly JsonSerializerOptions PiecesJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static IReadOnlyList<ComposedRecord> ReadComposed(string projectFolder) => SqliteStore.Guard("composed clips read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ComposedVersion) return (IReadOnlyList<ComposedRecord>)[];
        return Query(connection, $"SELECT {ComposedColumns} FROM composed_clips ORDER BY created_utc DESC, id;", ReadComposedRow);
    });

    public static ComposedRecord? ReadComposedClip(string projectFolder, string id) => ReadComposed(projectFolder).FirstOrDefault(c => c.Id == id);

    static ComposedRecord ReadComposedRow(SqliteDataReader r)
    {
        List<ComposedPieceRecord> pieces;
        try { pieces = JsonSerializer.Deserialize<List<ComposedPieceRecord>>(r.GetString(14), PiecesJson) ?? []; }
        catch (JsonException ex) { throw new ClipperException(ErrorCodes.ProjectUnreadable, $"pieces of {r.GetString(0)}: {ex.Message}", inner: ex); }
        return new ComposedRecord(r.GetString(0), r.IsDBNull(1) ? null : Guid.Parse(r.GetString(1)), NullableString(r, 2), r.GetString(3), r.GetString(4),
            NullableString(r, 5), NullableString(r, 6), Enum.Parse<ClipState>(r.GetString(7)), Enum.Parse<ComposedOrigin>(r.GetString(8)), r.GetString(9),
            r.GetInt64(10) != 0, r.GetString(11), r.GetString(12), r.GetInt64(13), pieces, r.GetInt64(15) != 0, Utc(r.GetString(16)));
    }

    /// <summary>Stores a composed clip, or replaces the one with its id (new pieces or a decision). <paramref name="writeMaster"/> puts
    /// its master in place just before the row.</summary>
    public static void SaveComposed(string projectFolder, ComposedRecord clip, Action? writeMaster = null) => Write(projectFolder, "composed clip write", (connection, transaction) =>
    {
        writeMaster?.Invoke();
        Run(connection, transaction, $"""
            INSERT INTO composed_clips ({ComposedColumns})
            VALUES ($id, $voice, $category, $text, $key, $translation, $tlang, $state, $origin, $model, $cleaned, $master, $sha, $duration, $pieces, $reviewed, $utc)
            ON CONFLICT(id) DO UPDATE SET voice_id = excluded.voice_id, category_id = excluded.category_id, text = excluded.text,
                line_key = excluded.line_key, translation = excluded.translation, translation_language = excluded.translation_language,
                state = excluded.state, origin = excluded.origin, model = excluded.model, cleaned = excluded.cleaned, master_file = excluded.master_file,
                sha256 = excluded.sha256, duration_ms = excluded.duration_ms, pieces = excluded.pieces, reviewed = excluded.reviewed;
            """,
            ("$id", clip.Id), ("$voice", clip.VoiceId?.ToString("D")), ("$category", clip.CategoryId), ("$text", clip.Text), ("$key", clip.LineKey),
            ("$translation", clip.Translation), ("$tlang", clip.TranslationLanguage), ("$state", clip.State.ToString()), ("$origin", clip.Origin.ToString()),
            ("$model", clip.Model), ("$cleaned", clip.Cleaned ? 1 : 0), ("$master", clip.MasterFile), ("$sha", clip.Sha256), ("$duration", clip.DurationMs),
            ("$pieces", JsonSerializer.Serialize(clip.Pieces, PiecesJson)), ("$reviewed", clip.Reviewed ? 1 : 0),
            ("$utc", clip.CreatedUtc.ToString("O", CultureInfo.InvariantCulture)));
    });

    public static void DeleteComposed(string projectFolder, string id) => Write(projectFolder, "composed clip write", (connection, transaction) =>
        Run(connection, transaction, "DELETE FROM composed_clips WHERE id = $id;", ("$id", id)));

    /// <summary>Another take of a composed clip gives it a new id; its exported files keep their numbers (D118).</summary>
    public static void MoveExportRecords(string projectFolder, string fromId, string toId) => Write(projectFolder, "export write", (connection, transaction) =>
        Run(connection, transaction, """
            UPDATE export_files SET clip_id = $to WHERE clip_id = $from
                AND NOT EXISTS (SELECT 1 FROM export_files o WHERE o.clip_id = $to AND o.folder_key = export_files.folder_key);
            """, ("$from", fromId), ("$to", toId)));

    public static void SaveComposedTranslations(string projectFolder, IReadOnlyDictionary<string, string> translations, string language) =>
        Write(projectFolder, "translation write", (connection, transaction) =>
        {
            foreach (var (id, text) in translations)
                Run(connection, transaction, "UPDATE composed_clips SET translation = $text, translation_language = $language WHERE id = $id;",
                    ("$id", id), ("$text", text), ("$language", language));
        });
}
