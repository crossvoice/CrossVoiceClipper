using System.Diagnostics;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>N2 (163 A): «Vídeo del momento» in the Voices tab. When it is unclear whether a sample or a suggestion is the character, the
/// tab shows its video: the phrase from <see cref="MomentRules.ContextMs"/> before to as much after, cut by FFmpeg from the original file
/// (never from the project's audio copy, which has no picture) into a small MP4 in Clipper's own work folder. The last
/// <see cref="MomentsKept"/> cuts are kept, so playing a moment again is immediate; nothing of it is in the project.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>How many cut moments stay in the work folder; the oldest go first.</summary>
    internal const int MomentsKept = 24;

    const string PartOfCut = ".part.mp4";

    readonly SemaphoreSlim _momentSync = new(1, 1);

    string MomentsFolder => Path.Combine(_dataDirectory, "work", "moments");

    /// <summary>Cuts (or finds already cut) the moment of the phrase <paramref name="phraseStartMs"/>–<paramref name="phraseEndMs"/> of
    /// file <paramref name="itemId"/>. A file with no picture, a link (only its audio is downloaded) and an original that is gone are
    /// typed errors, so the tab says why and plays the audio copy instead.</summary>
    public async Task<MomentVideoDto> GetMomentVideoAsync(Guid projectId, Guid itemId, long phraseStartMs, long phraseEndMs, CancellationToken cancellation = default)
    {
        if (phraseStartMs < 0 || phraseEndMs <= phraseStartMs || phraseEndMs - phraseStartMs > MomentRules.MaxPhraseMs)
            throw new ClipperException(ErrorCodes.InvalidRequest, $"moment {phraseStartMs}–{phraseEndMs} ms");
        SourceRecord source;
        SourceItemRecord item;
        string original;
        long windowStart, windowEnd;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            item = data.Items.FirstOrDefault(i => i.Id == itemId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            source = data.Sources.First(s => s.Id == item.SourceId);
            if (source.Kind == SourceKind.Link)
                throw new ClipperException(ErrorCodes.VoiceVideoLink, $"{item.Name} is a link: only its audio was downloaded", ClipperException.Arg("name", item.Name));
            // A file chosen on this PC, or a file of a watched folder. An upload of the web client is deleted once copied (D157).
            original = source.Kind == SourceKind.Folder ? Path.Combine(source.Origin, item.RelativePath ?? item.Name)
                : UploadPath(folder, source.Origin) is { } upload ? upload : source.Origin;
            (windowStart, windowEnd) = MomentWindow(item.DurationMs, phraseStartMs, phraseEndMs, ItemPhraseTimes(projectId, folder, itemId));
        }
        if (!File.Exists(original))
            throw new ClipperException(ErrorCodes.VoiceVideoMissing, original, ClipperException.Arg("name", item.Name));
        if (!_media.Ready) throw new ClipperException(ErrorCodes.SourceToolsMissing, "FFmpeg is not installed");

        var track = TrackUsed(item)?.Index ?? 0;
        // The original's size and time are in the name, so a file replaced by another one at the same place is cut again.
        var info = new FileInfo(original);
        var key = $"{itemId:N}-{track}-{windowStart}-{windowEnd}-{info.Length:x}-{info.LastWriteTimeUtc.Ticks:x}";
        var video = Path.Combine(MomentsFolder, key + ".mp4");
        var result = new MomentVideoDto(itemId, item.Name, windowStart, windowEnd, phraseStartMs, phraseEndMs, video, original);

        // A cut already made does not wait for another one under way (the next card's, D306).
        if (Kept(video)) return result;
        // One cut at a time: the tab plays one moment, and a second request for the same one waits for the first and finds it.
        await _momentSync.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            if (Kept(video)) return result;
            Directory.CreateDirectory(MomentsFolder);
            // A name of its own: a cut given up halfway (D306) can still hold its file for an instant.
            var part = Path.Combine(MomentsFolder, $"{key}.{Guid.NewGuid():N}{PartOfCut}");
            var watch = Stopwatch.StartNew();
            if (!await _media.CutVideoAsync(original, track, windowStart, windowEnd - windowStart, part, cancellation).ConfigureAwait(false))
                throw new ClipperException(ErrorCodes.VoiceVideoNone, $"{original} has no picture", ClipperException.Arg("name", item.Name));
            File.Move(part, video, overwrite: true);
            SafeLog(DiagnosticLevels.Info, EventCodes.VoiceMomentCut, new Dictionary<string, string>
            {
                ["name"] = item.Name, ["seconds"] = ((windowEnd - windowStart) / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                ["ms"] = watch.ElapsedMilliseconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
            });
            PruneMoments();
            return result;
        }
        finally
        {
            _momentSync.Release();
        }
    }

    /// <summary>The cut is there, whole (it only gets its name when it is done). Played again, it is the newest; one the web client's
    /// player has open keeps its time.</summary>
    static bool Kept(string video)
    {
        if (!File.Exists(video)) return false;
        try { File.SetLastWriteTimeUtc(video, DateTime.UtcNow); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return File.Exists(video);
    }

    /// <summary>From <see cref="MomentRules.ContextMs"/> before the phrase to as much after, inside the file; then each edge moves out to
    /// the start of the first phrase it falls in and the end of the last one, with <see cref="MomentRules.EdgeMarginMs"/> of quiet that
    /// never reaches into another phrase, so the video and «Este momento» hold the same whole phrases and none is heard cut. An edge
    /// moves at most <see cref="MomentRules.MaxSnapMs"/>.</summary>
    internal static (long Start, long End) MomentWindow(long? durationMs, long phraseStartMs, long phraseEndMs, IReadOnlyList<(long Start, long End)>? phrases = null)
    {
        var baseStart = Math.Max(0, phraseStartMs - MomentRules.ContextMs);
        var baseEnd = phraseEndMs + MomentRules.ContextMs;
        long? fileEnd = durationMs is { } duration && duration > phraseEndMs ? duration : null;
        if (fileEnd is { } capEnd) baseEnd = Math.Min(baseEnd, capEnd);
        if (phrases is null || phrases.Count == 0) return (baseStart, baseEnd);

        var minStart = Math.Max(0, baseStart - MomentRules.MaxSnapMs);
        var maxEnd = baseEnd + MomentRules.MaxSnapMs;
        if (fileEnd is { } capMax) maxEnd = Math.Min(maxEnd, capMax);
        long start = baseStart, end = baseEnd;
        bool startMoved = false, endMoved = false;
        // A phrase across an edge takes the edge with it; one moved edge may fall in another phrase, so again until none does.
        for (var moved = true; moved;)
        {
            moved = false;
            foreach (var (s, e) in phrases)
            {
                if (e <= start || s >= end) continue;
                if (s < start && start > minStart) { start = Math.Max(minStart, s); moved = startMoved = true; }
                if (e > end && end < maxEnd) { end = Math.Min(maxEnd, e); moved = endMoved = true; }
            }
        }
        // An edge moved to a phrase gets a little quiet, up to the next phrase outside.
        if (startMoved)
        {
            var before = phrases.Where(p => p.End <= start).Select(p => p.End).DefaultIfEmpty(0).Max();
            start = Math.Max(before, Math.Max(minStart, start - MomentRules.EdgeMarginMs));
        }
        if (endMoved)
        {
            var after = phrases.Where(p => p.Start >= end).Select(p => p.Start).DefaultIfEmpty(long.MaxValue).Min();
            end = Math.Min(after, Math.Min(maxEnd, end + MomentRules.EdgeMarginMs));
        }
        return (start, end);
    }

    /// <summary>The times of the phrases of the file's current preparation, for <see cref="MomentWindow"/>; none for a file not prepared.</summary>
    List<(long Start, long End)> ItemPhraseTimes(Guid projectId, string folder, Guid itemId)
    {
        var r = RecognitionFor(projectId, folder);
        return r.Current.Contains(itemId)
            ? r.Data.Phrases.Where(p => p.ItemId == itemId).Select(p => (p.StartMs, p.EndMs)).ToList()
            : [];
    }

    /// <summary>N2 (164 A): «Otras frases de este momento»: the phrases of the file's current preparation that overlap the moment's
    /// window, in time order, with their answers. Read from the stored phrases, with or without a video; answering one is
    /// <see cref="SetPhraseLabel"/>, as for a sample.</summary>
    public MomentPhrasesDto GetMomentPhrases(Guid projectId, Guid itemId, long phraseStartMs, long phraseEndMs)
    {
        if (phraseStartMs < 0 || phraseEndMs <= phraseStartMs || phraseEndMs - phraseStartMs > MomentRules.MaxPhraseMs)
            throw new ClipperException(ErrorCodes.InvalidRequest, $"moment {phraseStartMs}–{phraseEndMs} ms");
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            var item = r.Sources.Items.FirstOrDefault(i => i.Id == itemId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            var (start, end) = MomentWindow(item.DurationMs, phraseStartMs, phraseEndMs,
                r.Current.Contains(itemId) ? r.Data.Phrases.Where(p => p.ItemId == itemId).Select(p => (p.StartMs, p.EndMs)).ToList() : null);
            var phrases = r.Current.Contains(itemId)
                ? r.Data.Phrases.Where(p => p.ItemId == itemId && p.EndMs > start && p.StartMs < end).OrderBy(p => p.StartMs).ThenBy(p => p.EndMs)
                    .Select(p => Phrase(folder, r, p)).ToList()
                : [];
            return new MomentPhrasesDto(itemId, start, end, phrases);
        }
    }

    /// <summary>The cut MP4 of a moment for the web client's player, cut first when it is not there.</summary>
    public async Task<string> GetMomentVideoFileAsync(Guid projectId, Guid itemId, long phraseStartMs, long phraseEndMs, CancellationToken cancellation = default) =>
        (await GetMomentVideoAsync(projectId, itemId, phraseStartMs, phraseEndMs, cancellation).ConfigureAwait(false)).VideoPath;

    /// <summary>«Abrir en mi reproductor»: the original file of <paramref name="itemId"/> opened with the program the system has for it.
    /// Only a file the project took as media is opened, never a path from the request.</summary>
    public void OpenOriginal(Guid projectId, Guid itemId)
    {
        string original;
        string name;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadSources(folder);
            var item = data.Items.FirstOrDefault(i => i.Id == itemId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            var source = data.Sources.First(s => s.Id == item.SourceId);
            name = item.Name;
            if (source.Kind == SourceKind.Link)
                throw new ClipperException(ErrorCodes.VoiceVideoLink, $"{item.Name} is a link", ClipperException.Arg("name", item.Name));
            original = source.Kind == SourceKind.Folder ? Path.Combine(source.Origin, item.RelativePath ?? item.Name)
                : UploadPath(folder, source.Origin) is { } upload ? upload : source.Origin;
        }
        if (!File.Exists(original) || !MediaFiles.IsMedia(original))
            throw new ClipperException(ErrorCodes.VoiceVideoMissing, original, ClipperException.Arg("name", name));
        try
        {
            var info = OperatingSystem.IsWindows()
                ? new ProcessStartInfo(original) { UseShellExecute = true }
                : new ProcessStartInfo("xdg-open") { UseShellExecute = false, ArgumentList = { original } };
            using var process = Process.Start(info);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            throw new ClipperException(ErrorCodes.FilesFailed, ex.Message, ClipperException.Arg("path", original), ex);
        }
    }

    /// <summary>Keeps the newest <see cref="MomentsKept"/> cuts and nothing of the ones given up halfway; a file in use (being played)
    /// stays for the next time. Called inside <see cref="_momentSync"/>, with no cut under way.</summary>
    void PruneMoments()
    {
        try
        {
            var halves = new DirectoryInfo(MomentsFolder).GetFiles("*.mp4").ToLookup(f => f.Name.EndsWith(PartOfCut, StringComparison.Ordinal));
            foreach (var file in halves[true].Concat(halves[false].OrderByDescending(f => f.LastWriteTimeUtc).Skip(MomentsKept)))
            {
                try { file.Delete(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
