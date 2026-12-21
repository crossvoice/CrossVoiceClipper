using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>Clips that share everything the assistant's figures look at, and how many they are (M8, M7.2).</summary>
internal sealed record ClipGroup(Guid? VoiceId, string? CategoryId, ClipState State, ClipKind Kind, IReadOnlyList<string> Reasons, string Model,
    string? CategoryHash, bool Reviewed, bool Composed, int Count);

internal static partial class ProjectStore
{
    /// <summary>M8: the Library counted by the database, without reading it: 76 ms on the 70,000-clip copy, whose whole Library is 51 MB.</summary>
    public static IReadOnlyList<ClipGroup> CountClipGroups(string projectFolder) => SqliteStore.Guard("clips count", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        var version = SqliteStore.CurrentVersion(connection);
        if (version < ClipsVersion) return (IReadOnlyList<ClipGroup>)[];
        var (hash, reviewed) = version >= EditsVersion ? ("category_hash", "reviewed") : ("NULL", "0");
        var groups = Query(connection, $"SELECT voice_id, category_id, state, kind, reasons, model, {hash}, {reviewed}, COUNT(*) FROM clips GROUP BY 1, 2, 3, 4, 5, 6, 7, 8;",
            r => new ClipGroup(r.IsDBNull(0) ? null : Guid.Parse(r.GetString(0)), NullableString(r, 1), Enum.Parse<ClipState>(r.GetString(2)),
                Enum.Parse<ClipKind>(r.GetString(3)), Split(r.GetString(4)), r.GetString(5), NullableString(r, 6), r.GetInt64(7) != 0, false, r.GetInt32(8)));
        if (version < ComposedVersion) return groups;
        return [.. groups, .. Query(connection, "SELECT voice_id, category_id, state, reviewed, COUNT(*) FROM composed_clips GROUP BY 1, 2, 3, 4;",
            r => new ClipGroup(r.IsDBNull(0) ? null : Guid.Parse(r.GetString(0)), NullableString(r, 1), Enum.Parse<ClipState>(r.GetString(2)), ClipKind.Speech,
                [ClipReasons.Composed], "", null, r.GetInt64(3) != 0, true, r.GetInt32(4)))];
    });
}
