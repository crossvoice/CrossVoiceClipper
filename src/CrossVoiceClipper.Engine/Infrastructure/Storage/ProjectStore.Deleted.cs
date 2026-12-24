using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>Clips deleted by hand (M9.5, D302): the clip's row, its decisions and its audio go, and what is left is where it was, so that the same moment of the same file, or the same composed line,
/// does not come back when it is extracted or composed again.</summary>
internal static partial class ProjectStore
{
    const int DeletedVersion = 13;

    /// <summary>Takes some clips out in one transaction. Returns them as they were and the decisions that no longer lead anywhere, whose audio the caller deletes. A clip that is not there is a
    /// <see cref="ErrorCodes.ClipNotFound"/> and nothing is deleted.</summary>
    public static (IReadOnlyList<ClipRecord> Clips, IReadOnlyList<ComposedRecord> Composed, IReadOnlyList<long> DroppedEdits) DeleteClips(string projectFolder,
        IReadOnlyCollection<string> ids, DateTimeOffset utc)
    {
        var composed = ReadComposed(projectFolder).Where(c => ids.Contains(c.Id)).ToList();
        if (ids.FirstOrDefault(i => Composition.IsComposedId(i) && composed.All(c => c.Id != i)) is { } missing)
            throw new ClipperException(ErrorCodes.ClipNotFound, missing, ClipperException.Arg("id", missing));
        var clips = new List<ClipRecord>();
        var dropped = new List<long>();
        var at = utc.ToString("O", CultureInfo.InvariantCulture);
        Write(projectFolder, "clips delete", (connection, transaction) =>
        {
            var edits = QueryIn(connection, transaction, "SELECT id, item_id, kind, before, after, created_utc FROM clip_edits ORDER BY id;", ReadEdit);
            var all = QueryIn(connection, transaction, "SELECT id FROM clips;", r => r.GetString(0)).ToHashSet(StringComparer.Ordinal);
            var before = Reachable(edits, all);
            foreach (var id in ids.Where(i => !Composition.IsComposedId(i)))
            {
                var clip = ReadClipIn(connection, transaction, id) ?? throw new ClipperException(ErrorCodes.ClipNotFound, id, ClipperException.Arg("id", id));
                clips.Add(clip);
                all.Remove(id);
                Run(connection, transaction, "DELETE FROM clips WHERE id = $id;", ("$id", id));
                Run(connection, transaction, "INSERT INTO deleted_clips (item_id, start_ms, end_ms, deleted_utc) VALUES ($item, $start, $end, $utc);",
                    ("$item", Id(clip.ItemId)), ("$start", clip.StartMs), ("$end", clip.EndMs), ("$utc", at));
            }
            foreach (var line in composed)
            {
                Run(connection, transaction, "DELETE FROM composed_clips WHERE id = $id;", ("$id", line.Id));
                if (line.VoiceId is { } voice)
                    Run(connection, transaction, "INSERT INTO deleted_clips (voice_id, line_key, deleted_utc) VALUES ($voice, $key, $utc);",
                        ("$voice", voice.ToString("D")), ("$key", line.LineKey), ("$utc", at));
            }
            // A decision with a deleted product can no longer be undone, nor the ones that only it led to.
            var gone = clips.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
            var after = Reachable([.. edits.Where(e => !e.After.Any(gone.Contains))], all);
            foreach (var edit in edits.Where(e => before.Contains(e.Id) && !after.Contains(e.Id)))
            {
                Run(connection, transaction, "DELETE FROM clip_edits WHERE id = $id;", ("$id", edit.Id));
                dropped.Add(edit.Id);
            }
        });
        return (clips, composed, dropped);
    }

    /// <summary>The composed lines of a character that were deleted: not composed again.</summary>
    public static IReadOnlyList<string> ReadDeletedLines(string projectFolder, Guid voiceId) => SqliteStore.Guard("deleted clips read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < DeletedVersion) return (IReadOnlyList<string>)[];
        return Query(connection, $"SELECT DISTINCT line_key FROM deleted_clips WHERE line_key IS NOT NULL AND voice_id = '{voiceId:D}';", r => r.GetString(0));
    });

    /// <summary>The moments of a file whose clips were deleted.</summary>
    static List<(long Start, long End)> DeletedIn(SqliteConnection connection, SqliteTransaction transaction, string item) =>
        QueryIn(connection, transaction, $"SELECT start_ms, end_ms FROM deleted_clips WHERE item_id = '{item}';", r => (r.GetInt64(0), r.GetInt64(1)));

    /// <summary>How many of these clips are in some exported folder.</summary>
    public static int CountExported(string projectFolder, IReadOnlyCollection<string> ids) => ReadExportedIds(projectFolder).Count(ids.Contains);

    /// <summary>The clips with a file in some export.</summary>
    public static IReadOnlySet<string> ReadExportedIds(string projectFolder) => SqliteStore.Guard<IReadOnlySet<string>>("export read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ExportsVersion) return new HashSet<string>();
        return Query(connection, "SELECT DISTINCT clip_id FROM export_files;", r => r.GetString(0)).ToHashSet(StringComparer.Ordinal);
    });
}
