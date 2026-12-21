using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D234: the style of every phrase (<see cref="VoiceStyle"/>), worked out in the background for the open project
/// from its audio copies, on one CPU thread below normal priority, a window of at most ten minutes of audio at a time: a
/// file just prepared, and once every phrase prepared before D234. What is done is stored as it goes, so a closed project
/// or a stopped Clipper goes on where it was. The Engine's lock is held only to find the work and to store each window;
/// FFmpeg reads the copy outside it, counted like a sample being played, so a rename waits for it.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>One FFmpeg read covers at most this much audio, so it stays short and its WAV small.</summary>
    const long StyleWindowMs = 10 * 60 * 1000;

    bool _styleEnabled;
    readonly object _styleSync = new();
    Thread? _styleThread;
    bool _styleAgain;
    CancellationTokenSource? _styleStop;
    /// <summary>Files whose audio could not be read this session, by project: not tried again until Clipper starts again.</summary>
    readonly HashSet<(Guid Project, Guid Item)> _styleFailed = [];

    sealed record StyleJob(Guid ProjectId, string Folder, Guid ItemId, string Name, string Flac, IReadOnlyList<(string Id, long StartMs, long EndMs)> Spans);

    /// <summary>Whether the style worker is running (tests and the live check wait for it).</summary>
    internal bool StyleRunning
    {
        get { lock (_styleSync) return _styleThread is not null; }
    }

    void KickStyle()
    {
        if (!_styleEnabled || _media is null) return;
        lock (_styleSync)
        {
            if (_styleThread is not null)
            {
                _styleAgain = true;
                return;
            }
            _styleAgain = false;
            _styleStop = new CancellationTokenSource();
            var stop = _styleStop.Token;
            _styleThread = new Thread(() => StyleLoop(stop)) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Clipper voice style" };
            _styleThread.Start();
        }
    }

    void StyleLoop(CancellationToken stop)
    {
        Guid? written = null;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                StyleJob? job;
                try { job = NextStyleJob(); }
                catch (Exception ex)
                {
                    SafeLog(DiagnosticLevels.Error, ex is ClipperException typed ? typed.Code : ErrorCodes.Unexpected, null, ex.ToString());
                    break;
                }
                if (job is null)
                {
                    lock (_styleSync)
                    {
                        if (_styleAgain && !stop.IsCancellationRequested)
                        {
                            _styleAgain = false;
                            continue;
                        }
                    }
                    break;
                }
                if (AnalyzeStyle(job, stop))
                {
                    written = job.ProjectId;
                    // M2: recognition reads this file's phrases again, with their style, once the run ends.
                    lock (_voicesSync) _styleRuns[(job.ProjectId, job.ItemId)] = _styleRuns.GetValueOrDefault((job.ProjectId, job.ItemId)) + 1;
                }
            }
        }
        finally
        {
            bool again;
            lock (_styleSync)
            {
                _styleThread = null;
                _styleStop?.Dispose();
                _styleStop = null;
                // Asked for again while this run was being stopped (another project opened): a new run starts.
                again = _styleAgain;
                _styleAgain = false;
            }
            if (again) KickStyle();
            // Recognition learns the new styles once the run ends, not after every file.
            if (written is { } project)
            {
                InvalidateRecognition();
                RaiseVoices(project);
                RaiseSources(project);
            }
        }
    }

    /// <summary>The open project's next file whose prepared phrases or labels have no style yet.</summary>
    StyleJob? NextStyleJob()
    {
        Guid? open;
        lock (_acquisitionSync) open = _openProject;
        if (open is not { } projectId || !_media.Ready) return null;
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            // M2 (178 B): no style is worked out while the project's work is paused.
            if (WorkPaused(folder)) return null;
            var missing = ProjectStore.ReadMissingStyles(folder);
            if (missing.Count == 0) return null;
            var data = ProjectStore.ReadSources(folder);
            var sources = data.Sources.ToDictionary(s => s.Id);
            var preparations = ProjectStore.ReadPreparations(folder).ToDictionary(p => p.ItemId);
            foreach (var item in data.Items.OrderBy(i => i.Name, StringComparer.Ordinal))
            {
                if (!missing.TryGetValue(item.Id, out var spans) || item.State != SourceItemState.Ready || item.AudioFile is null) continue;
                lock (_styleSync) if (_styleFailed.Contains((projectId, item.Id))) continue;
                // A file waiting to be prepared again gets its style after it.
                if (!sources.TryGetValue(item.SourceId, out var source) || !preparations.TryGetValue(item.Id, out var preparation)
                    || preparation.State != PreparationState.Prepared || !IsCurrent(source, item, preparation)) continue;
                return new StyleJob(projectId, folder, item.Id, item.Name, AudioPath(folder, item.AudioFile), spans);
            }
            return null;
        }
    }

    /// <summary>Works out and stores one file's missing styles, window by window; false when nothing was stored.</summary>
    bool AnalyzeStyle(StyleJob job, CancellationToken stop)
    {
        var stored = false;
        var index = 0;
        var wav = Path.Combine(_prepareFolder, $"style-{job.ItemId:N}.wav");
        try
        {
            while (index < job.Spans.Count && !stop.IsCancellationRequested)
            {
                var from = job.Spans[index].StartMs;
                var end = index;
                long until = job.Spans[index].EndMs;
                while (end + 1 < job.Spans.Count && job.Spans[end + 1].EndMs - from <= StyleWindowMs)
                {
                    end++;
                    until = Math.Max(until, job.Spans[end].EndMs);
                }
                lock (_sync)
                {
                    // Only while the project is still the open one and the file still the same copy.
                    lock (_acquisitionSync) if (_openProject != job.ProjectId) return stored;
                    if (!File.Exists(job.Flac)) throw new FileNotFoundException(job.Flac);
                    lock (_decodeSync) _decodes++;
                }
                try { _media.ExtractPieceAsync(job.Flac, from / 1000.0, (until - from) / 1000.0 + 0.05, wav, stop).GetAwaiter().GetResult(); }
                finally { EndDecode(); }
                var styles = new List<(string Id, float[] Style)>();
                using (var stream = new FileStream(wav, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var data = VoiceStyle.FloatWav(stream);
                    for (var i = index; i <= end && !stop.IsCancellationRequested; i++)
                    {
                        var (id, start, finish) = job.Spans[i];
                        styles.Add((id, VoiceStyle.Compute(VoiceStyle.Samples(stream, data, from, start, finish))));
                    }
                }
                if (stop.IsCancellationRequested) break;
                lock (_sync)
                {
                    lock (_acquisitionSync) if (_openProject != job.ProjectId) return stored;
                    ProjectStore.SaveStyles(job.Folder, styles);
                }
                stored = true;
                index = end + 1;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            // The file is left for this session; its phrases stay without style, and recognition as before D234.
            lock (_styleSync) _styleFailed.Add((job.ProjectId, job.ItemId));
            // No code of its own (no new text): the copy could not be read, as when a sample cannot be played.
            SafeLog(DiagnosticLevels.Warning, ErrorCodes.SourceAudioFailed, ClipperException.Arg("name", job.Name), $"voice style: {ex}");
        }
        finally
        {
            try { if (File.Exists(wav)) File.Delete(wav); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return stored;
    }

    /// <summary>Stops the style worker and waits for it (a project switch, the Engine stopping).</summary>
    void CancelStyle(bool wait)
    {
        Thread? thread;
        lock (_styleSync)
        {
            thread = _styleThread;
            _styleAgain = false;
            try { _styleStop?.Cancel(); }
            catch (ObjectDisposedException) { }
        }
        if (wait && thread is not null && thread != Thread.CurrentThread) thread.Join(TimeSpan.FromSeconds(15));
    }
}
