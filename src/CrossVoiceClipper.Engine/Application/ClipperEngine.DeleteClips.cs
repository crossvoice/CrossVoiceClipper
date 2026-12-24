using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M9.5 (D302; Technical Architecture §51.4): deleting clips, only ones already rejected (252 C): so nothing goes for good in one press. A clip goes with its decisions and its audio, which goes to the Recycle Bin under what it says; where it was is remembered, so
/// extracting its file again does not bring it back. The composed phrases made with its words stay, since each has its own audio, and a file already exported stays until the next export to that
/// folder, which takes away what is no longer published (D118). It cannot be undone: rejecting can.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The most clips one press deletes: more than the rejected ones of a very large project.</summary>
    internal const int ClipsAtOnce = 200_000;

    const string ClipsAside = ".removed-clips-";

    IReadOnlySet<string> ClipIds(ClipIdsRequest request)
    {
        var ids = (request.Ids ?? []).Where(i => !string.IsNullOrWhiteSpace(i)).ToHashSet(StringComparer.Ordinal);
        return ids.Count is > 0 and <= ClipsAtOnce ? ids : throw new ClipperException(ErrorCodes.InvalidRequest, $"{ids.Count} clips");
    }

    /// <summary>What deleting these clips would take, before the question.</summary>
    public ClipDeleteCheckDto CheckDeleteClips(Guid projectId, ClipIdsRequest request)
    {
        var ids = ClipIds(request);
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var clips = PickedNow(folder, ids);
            var bytes = clips.Sum(c => FileLength(Path.Combine(folder, MasterOf(c).Replace('/', Path.DirectorySeparatorChar))));
            return new ClipDeleteCheckDto(clips.Count, ProjectStore.CountExported(folder, ids), bytes, _recycleBin.Check(folder, bytes).Fits);
        }
    }

    static string MasterOf(PickedClip clip) => clip.Real?.MasterFile ?? clip.Composed!.MasterFile;

    /// <summary>These clips as they are now; one that is gone, or that is not rejected any more, is an error. Called inside the Engine's lock.</summary>
    static List<PickedClip> PickedNow(string folder, IReadOnlySet<string> ids)
    {
        var found = ProjectStore.ReadClips(folder).Where(c => ids.Contains(c.Id)).Select(c => new PickedClip(c.Id, c, null))
            .Concat(ProjectStore.ReadComposed(folder).Where(c => ids.Contains(c.Id)).Select(c => new PickedClip(c.Id, null, c))).ToList();
        if (found.Count != ids.Count) throw NotFound(ids.First(i => found.All(c => c.Id != i)));
        if (found.FirstOrDefault(c => c.State != ClipState.Rejected) is { } kept) throw new ClipperException(ErrorCodes.ClipChanged, $"clip {kept.Id} is {kept.State}, and only rejected clips are deleted");
        return found;
    }

    /// <summary>«Borrar»: the clips go for good; their audio, to the Recycle Bin.</summary>
    public ClipChangeDto DeleteClips(Guid projectId, ClipIdsRequest request)
    {
        var ids = ClipIds(request);
        var again = false;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var clips = PickedNow(folder, ids);
            // The audio is put aside first: if one cannot be moved, nothing is deleted.
            var (aside, moved) = PutAside(folder, clips);
            IReadOnlyList<ComposedRecord> composed;
            IReadOnlyList<long> dropped;
            try { (_, composed, dropped) = ProjectStore.DeleteClips(folder, ids, _time.GetUtcNow()); }
            catch
            {
                PutBack(aside, moved);
                throw;
            }
            // From here on they are deleted: what follows is only tidying up, and failing at it does not bring them back.
            try
            {
                DeleteHistory(folder, dropped);
                // As when it is rejected: the character and category of a composed line are composed again, without it.
                var tried = ReadTried(folder);
                if (composed.Count(c => c.VoiceId is { } v && c.CategoryId is { } k && tried.Remove(CellKey(v, k))) > 0)
                {
                    ProjectStore.WriteSetting(folder, CompositionTriedKey, JsonSerializer.Serialize(tried));
                    again = true;
                }
            }
            catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException or JsonException)
            {
                SafeLog(DiagnosticLevels.Warning, (ex as ClipperException)?.Code ?? ErrorCodes.Unexpected, (ex as ClipperException)?.Args, ex.Message);
            }
            RecycleAside(aside);
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.ClipsDeleted, ClipperException.Arg("count", ids.Count.ToString(CultureInfo.InvariantCulture)));
        RaiseClips(projectId, ClipSelection.Of(ids));
        if (again) KickExtraction();
        return Change(projectId, ids, []);
    }

    /// <summary>Moves the clips' audio to a folder of its own, each file under what the clip says, as it will be seen in the Recycle Bin.</summary>
    (string Folder, List<(string From, string To)> Moved) PutAside(string folder, IReadOnlyList<PickedClip> clips)
    {
        var aside = Path.Combine(folder, ClipsAside + Guid.NewGuid().ToString("N")[..8]);
        var moved = new List<(string From, string To)>();
        try
        {
            Directory.CreateDirectory(aside);
            foreach (var clip in clips)
            {
                var from = Path.Combine(folder, MasterOf(clip).Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(from)) continue;
                var says = ProjectName.ToFolderName(clip.Text.Trim().Length > 0 ? clip.Text.Trim() : clip.Real?.SoundGroup ?? "clip");
                var to = Path.Combine(aside, $"{says[..Math.Min(60, says.Length)].TrimEnd(' ', '.')} ({clip.Id}).wav");
                File.Move(from, to);
                moved.Add((from, to));
            }
            return (aside, moved);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            PutBack(aside, moved);
            throw new ClipperException(ErrorCodes.ClipDeleteBlocked, ex.Message, inner: ex);
        }
    }

    /// <summary>The clip a file put aside is of, by its name.</summary>
    static string? ClipOf(string file)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        return name.EndsWith(')') && name.LastIndexOf('(') is >= 0 and var at ? name[(at + 1)..^1] : null;
    }

    /// <summary>A deletion that Clipper closed in the middle of: the audio of the clips that are still in the Library goes back to it; true when nothing is left aside.</summary>
    static bool ReturnClips(string folder, string aside)
    {
        foreach (var file in Directory.EnumerateFiles(aside).ToList())
            if (ClipOf(file) is { } id && (Composition.IsComposedId(id) ? ProjectStore.ReadComposedClip(folder, id)?.MasterFile : ProjectStore.ReadClip(folder, id)?.MasterFile) is { } master)
            {
                var back = Path.Combine(folder, master.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(back)) File.Move(file, back);
            }
        if (Directory.EnumerateFileSystemEntries(aside).Any()) return false;
        Directory.Delete(aside);
        return true;
    }

    /// <summary>The audio of clips that stay after all, back in its place. One that cannot go back now keeps its folder, which <see cref="ReturnClips"/> looks at the next time the project is opened: it is
    /// the only copy there is.</summary>
    void PutBack(string aside, IEnumerable<(string From, string To)> moved)
    {
        foreach (var (from, to) in moved.Reverse())
            try { File.Move(to, from); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SafeLog(DiagnosticLevels.Error, EventCodes.ProjectLeftover, ClipperException.Arg("path", to), ex.Message); }
        try { if (Directory.Exists(aside) && !Directory.EnumerateFileSystemEntries(aside).Any()) Directory.Delete(aside); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { SafeLog(DiagnosticLevels.Warning, EventCodes.ProjectLeftover, ClipperException.Arg("path", aside), ex.Message); }
    }
}
