using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

// D251 (180 A): one loudness for the clips. Each master is measured once and levelled as a gain where a clip is heard or written:
// its audio for both clients, the composer's preview and every export. The masters never change (D20), so switching it off brings
// every clip back as it was cut.
public sealed partial class ClipperEngine
{
    const string LevelKey = "level_volume";

    readonly ClipLevelCache _levels = new();

    bool? LevelOverride(string folder) => ProjectStore.ReadSetting(folder, LevelKey) switch
    {
        "true" => true,
        "false" => false,
        _ => null,
    };

    /// <summary>Ajustes' value alone: ReadClipAudio asks for it with every piece, so it reads one setting, not all of them.</summary>
    bool LevelDefault() => _app.Get(AppStore.KeyLevelVolume) is { } value ? value == "true" : ProcessingLimits.DefaultLevelVolume;

    /// <summary>Whether a project evens out its clips: its own choice, or Ajustes'.</summary>
    bool LevelFor(string folder) => LevelOverride(folder) ?? LevelDefault();

    /// <summary>The level a clip is played and exported with, for the Library's chip and for context audio played around it.</summary>
    public ClipLevelDto ReadClipLevel(Guid projectId, string clipId)
    {
        string path;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (!LevelFor(folder)) return new ClipLevelDto(false, 0);
            path = MasterPath(folder, clipId);
        }
        try
        {
            return new ClipLevelDto(true, _levels.GainOf(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or EndOfStreamException)
        {
            throw new ClipperException(ErrorCodes.ClipAudioFailed, $"{path}: {ex.Message}", ClipperException.Arg("id", clipId), ex);
        }
    }

    /// <summary>The full path of a clip's master, a composed line's too.</summary>
    static string MasterPath(string folder, string clipId) => ClipSource(folder, clipId).Path;

    /// <summary>A clip's master and, when it is speech, whose it is; a composed line's pieces too (D316).</summary>
    static (string Path, Guid? Speaker, IReadOnlyList<(long StartMs, long EndMs)>? Pieces) ClipSource(string folder, string clipId)
    {
        string Full(string master) => Path.Combine(folder, master.Replace('/', Path.DirectorySeparatorChar));
        if (Composition.IsComposedId(clipId))
        {
            if (ProjectStore.ReadComposedClip(folder, clipId) is { } composed)
                return (Full(composed.MasterFile), composed.VoiceId, [.. composed.Pieces.Select(p => (p.StartMs, p.EndMs))]);
        }
        else if (ProjectStore.ReadClip(folder, clipId) is { } clip) return (Full(clip.MasterFile), clip.Kind == ClipKind.Speech ? clip.VoiceId : null, null);
        throw new ClipperException(ErrorCodes.ClipNotFound, clipId, ClipperException.Arg("id", clipId));
    }

    /// <summary>The levelling gain of each master, measured once while its file stays the same: a master is written once under its
    /// clip's id, and one written again (a file extracted again) has another size or time. Measuring one takes a few milliseconds;
    /// the cache keeps a Library's clips from being read whole for every piece played.</summary>
    internal sealed class ClipLevelCache
    {
        const int Capacity = 100_000;
        readonly object _gate = new();
        readonly Dictionary<string, (long Length, DateTime Written, double GainDb)> _gains = new(StringComparer.Ordinal);

        public double GainOf(string path)
        {
            var info = new FileInfo(path);
            if (!info.Exists) throw new FileNotFoundException("the master is missing", path);
            var (length, written) = (info.Length, info.LastWriteTimeUtc);
            lock (_gate)
                if (_gains.TryGetValue(path, out var known) && known.Length == length && known.Written == written) return known.GainDb;
            var gain = ClipLevel.GainDb(ReadWavSamples(path));
            lock (_gate)
            {
                if (_gains.Count >= Capacity) _gains.Clear();
                _gains[path] = (length, written, gain);
            }
            return gain;
        }
    }
}
