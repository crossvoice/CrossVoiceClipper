using System.Diagnostics;
using System.IO;
using System.Reflection;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>Slice S7 (D106, D108–D113): the Library with the clip editor (71 A), trimming, context, a split and a join
/// (72), the editor's states (73: a sound without a character, «Rechazados», a reviewed clip, a failed save, the
/// reclassification notice, the search) and the dialogs of 74 (extracting the whole Library again, reclassifying), in
/// Spanish and English. The Host runs in this process with the S4 fakes; the Library gets S5's illustrative data with
/// S7's fields, and the audio is a synthetic signal. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunEditingAsync()
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var fakes = new VoiceFakes();
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = fakes.Options(data) });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            var mandalorian = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(1200);
                await ShootEditorAsync(language, mandalorian);
            }
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            PresentationTraceSources.DataBindingSource.Listeners.Remove(bindings);
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        _problems.AddRange(bindings.Errors.Distinct().Select(e => "binding: " + e));
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : $"{_problems.Count} problems, see problems.txt");
        return _problems.Count == 0 ? 0 : 1;
    }

    /// <summary>The playhead goes with a trimmed edge, «Escuchar» plays from it, also after it has played once, the clock moves with the sound,
    /// and an end moved while it sounds is where it stops. The audio is silence: nothing is heard while this runs.</summary>
    async Task CheckPlayheadAsync(LibraryViewModel library, ClipDetail detail, string language)
    {
        void Check(bool right, string what) { if (!right) _problems.Add($"playhead ({language}): {what}"); }
        // The copy as it is, and the copy cleaned as a save cleans the clip: where each was asked from.
        var asked = new List<long>();
        var cleaned = new List<(long Start, long Length)>();
        var copy = library.CopyAudio;
        var clean = library.CleanAudio;
        library.CopyAudio = (_, start, length, _) =>
        {
            lock (asked) asked.Add(start);
            return Task.FromResult(new byte[length * PcmPlayer.Rate / 1000 * 2]);
        };
        library.CleanAudio = (_, start, length, _, _) =>
        {
            lock (asked) cleaned.Add((start, length));
            return Task.FromResult(new byte[length * PcmPlayer.Rate / 1000 * 2]);
        };
        async Task<long> ListenAsync()
        {
            lock (asked)
            {
                asked.Clear();
                cleaned.Clear();
            }
            var at = detail.Position;
            detail.PlayCommand.Execute(null);
            // Until it was asked for and the playhead moved (a short stretch may end first: then a second at most).
            for (var i = 0; i < 40; i++)
            {
                bool any;
                lock (asked) any = asked.Count > 0 || cleaned.Count > 0;
                if (any && detail.Position > at) break;
                await Settle(25);
            }
            lock (asked) return cleaned.Count > 0 ? cleaned[0].Start : asked.Count > 0 ? asked[0] : -1;
        }
        async Task StopAsync()
        {
            if (detail.IsPlaying) detail.StopCommand.Execute(null);
            for (var i = 0; i < 40 && detail.IsPlaying; i++) await Settle(25);
        }
        detail.IsClipView = true;
        await Settle(300);
        Check(detail.Row.Dto.Cleaned, "the clip of this check is not a cleaned one");

        // The clip as it is: a click is where «Escuchar» starts its master, and once it has played the playhead is back at the trim's
        // start, where the next one starts (my rule of 2026-12-22).
        var heard = new List<long>();
        var master = library.AudioSource;
        library.AudioSource = (_, start, length, _) =>
        {
            lock (heard) heard.Add(start);
            return Task.FromResult(new byte[length * PcmPlayer.Rate / 1000 * 2]);
        };
        async Task<long> MasterAsync()
        {
            lock (heard) heard.Clear();
            detail.PlayCommand.Execute(null);
            for (var i = 0; i < 40; i++)
            {
                lock (heard) if (heard.Count > 0) break;
                await Settle(25);
            }
            lock (heard) return heard.Count > 0 ? heard[0] : -1;
        }
        detail.Position = 500;
        var started = await MasterAsync();
        Check(started == 500, $"the clip as it is, clicked at 500, was played from {started}");
        await StopAsync();
        Check(detail.Position == detail.RangeStart, $"at {detail.Position} after playing from a click, not back at the trim's start {detail.RangeStart}");
        started = await MasterAsync();
        Check(started == 0, $"the next «Escuchar» played the clip from {started}, not from its start");
        await StopAsync();
        library.AudioSource = master;

        detail.RangeStart = 200;
        Check(detail.Position == 200, $"at {detail.Position} after the start moved to 200");
        detail.Position = 500;
        detail.RangeStart = 300;
        Check(detail.Position == 500, $"at {detail.Position}, put at 500 and still inside");
        detail.RangeStart = 600;
        Check(detail.Position == 600, $"at {detail.Position} after the start passed it, at 600");
        detail.Position = detail.RangeEnd - 100;
        detail.RangeEnd -= 200;
        Check(detail.Position == 600, $"at {detail.Position} after the end left it outside");

        var clock = 0;
        void Heard(object? _, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == nameof(ClipDetail.TimeText)) clock++; }
        detail.PropertyChanged += Heard;
        var from = await ListenAsync();
        detail.PropertyChanged -= Heard;
        Check(from == detail.ViewStart + 600, $"«Escuchar» asked for {from - detail.ViewStart}, not for 600");
        Check(detail.Position > 600, "it does not move while it plays");
        Check(clock > 0, "the clock does not move while it plays");
        detail.PlayCommand.Execute(null);
        Check(detail.Position == 600, $"at {detail.Position} after stopping, not back at 600");
        detail.RangeStart = 800;
        Check(detail.Position == 800, $"at {detail.Position} after a second trim to 800");
        from = await ListenAsync();
        Check(from == detail.ViewStart + 800, $"after a second trim «Escuchar» asked for {from - detail.ViewStart}, not for 800");

        // The end moved while it sounds: it stops there, with most of what it was going to play left.
        var left = detail.RangeEnd - detail.Position;
        var watch = Stopwatch.StartNew();
        detail.RangeEnd = Math.Max(detail.Position, detail.RangeStart) + 200;
        while (detail.IsPlaying && watch.ElapsedMilliseconds < left + 2000) await Settle(20);
        Check(left > 700 && watch.ElapsedMilliseconds < left - 200, $"the end moved while it sounds stopped it after {watch.ElapsedMilliseconds} ms of {left}");
        Check(detail.Position == 800, $"at {detail.Position} after the moved end, not back at 800");

        // A click inside the trimmed clip: «Escuchar» starts there; once it has played, the playhead is back at the trim's start.
        var inside = detail.RangeStart + (detail.RangeEnd - detail.RangeStart) / 2;
        detail.Position = inside;
        from = await ListenAsync();
        Check(from == detail.ViewStart + inside, $"clicked at {inside}, «Escuchar» asked for {from - detail.ViewStart}");
        await StopAsync();
        Check(detail.Position == detail.RangeStart, $"at {detail.Position} after playing from a click, not back at the trim's start {detail.RangeStart}");
        from = await ListenAsync();
        Check(from == detail.ViewStart + detail.RangeStart, $"the next «Escuchar» asked for {from - detail.ViewStart}, not for the trim's start {detail.RangeStart}");
        await StopAsync();

        // Put outside on purpose, to hear the context before the clip, it stays; «Escuchar» starts there, the clip cleaned with its context
        // as its save cleans it, never the copy as it is; then the playhead is back at the trim's start.
        detail.IsContextView = true;
        await Settle(300);
        detail.Position = 100;
        detail.RangeStart += 100;
        Check(detail.Position == 100, $"at {detail.Position}, put at 100 in the context");
        from = await ListenAsync();
        List<long> raw;
        List<(long Start, long Length)> pieces;
        lock (asked) (raw, pieces) = ([.. asked], [.. cleaned]);
        Check(from == detail.ViewStart + 100, $"put at 100 in the context, «Escuchar» asked for {from - detail.ViewStart}");
        await StopAsync();
        Check(detail.Position == detail.RangeStart, $"at {detail.Position} after playing the context, not back at the trim's start {detail.RangeStart}");
        Check(raw.Count == 0, $"a cleaned clip with its context played the copy as it is from {string.Join(", ", raw.Select(r => r - detail.ViewStart))}");
        Check(pieces.Count == 1 && pieces[0].Length == detail.RangeEnd - 100,
            $"the cleaned context was asked as {string.Join(", ", pieces.Select(p => $"{p.Start - detail.ViewStart}+{p.Length}"))}, not once from 100 to the clip's end {detail.RangeEnd}");
        detail.IsClipView = true;
        detail.DiscardCommand.Execute(null);
        library.CopyAudio = copy;
        library.CleanAudio = clean;
        await Settle(300);
        Check(detail.Position == 0, $"at {detail.Position} after «Descartar los cambios»");
    }

    /// <summary>A press on a trim edge or a cut mark let go without dragging is a click: the playhead goes onto that edge or mark and nothing is
    /// trimmed; a drag of 4 px or more moves it (2026-12-22: the playhead could hardly be put at the trim's start, a click there took the edge).</summary>
    async Task CheckEdgeClickAsync(ClipDetail detail, string language)
    {
        void Check(bool right, string what) { if (!right) _problems.Add($"edge click ({language}): {what}"); }
        detail.IsClipView = true;
        await Settle(300);
        var wave = Find<CrossVoiceClipper.Desktop.Ui.Waveform>(_host, w => w.IsVisible && System.Windows.Automation.AutomationProperties.GetAutomationId(w) == "EditorWaveform");
        if (wave is null || wave.ActualWidth <= 0 || wave.Duration <= 0)
        {
            Check(false, "no editor waveform laid out");
            return;
        }
        double X(long ms) => wave.ActualWidth * ms / wave.Duration;
        void Press(double x, double moved = 0)
        {
            wave.PointerPressed(x);
            if (moved != 0) wave.PointerMoved(x + moved);
            wave.PointerReleased();
        }
        var middle = (detail.RangeStart + detail.RangeEnd) / 2;
        Press(X(middle));
        Check(Math.Abs(detail.Position - middle) <= 5, $"a click in the middle put the playhead at {detail.Position}, not at {middle}");
        var start = detail.RangeStart;
        Press(X(start) + 3);
        Check(detail.Position == start && detail.RangeStart == start && !detail.Dirty,
            $"a click 3 px inside the start edge left the playhead at {detail.Position} and the start at {detail.RangeStart}, not both at {start}");
        Press(X(middle));
        Press(X(start) + 3, moved: 2);
        Check(detail.Position == start && detail.RangeStart == start && !detail.Dirty,
            $"a press on the start edge moved 2 px left the playhead at {detail.Position} and the start at {detail.RangeStart}");
        Press(X(detail.RangeEnd) - 3);
        Check(detail.Position == detail.RangeEnd && !detail.Dirty, $"a click 3 px inside the end edge left the playhead at {detail.Position}, not at {detail.RangeEnd}");
        Press(X(start) + 3, moved: 30);
        Check(detail.RangeStart > start && detail.Dirty, $"dragging the start edge 30 px left it at {detail.RangeStart}");
        detail.DiscardCommand.Execute(null);
        await Settle(200);
        // A cut mark: a click on it puts the playhead there; it stays where it is.
        detail.Position = middle;
        detail.SplitCommand.Execute(null);
        await Settle(200);
        var cut = detail.CutMarks.FirstOrDefault(-1);
        Press(X(start) + 40);
        Press(X(cut) + 2);
        Check(cut > 0 && detail.Position == cut && detail.CutMarks.SequenceEqual([cut]),
            $"a click on the cut mark at {cut} left the playhead at {detail.Position} and the marks at {string.Join(",", detail.CutMarks)}");
        detail.DiscardCommand.Execute(null);
        await Settle(200);
    }

    /// <summary>«Guardar cambios» on a published clip whose end moved: the Host answers with the clip under a new id, in its place as the
    /// list's second clip, and the editor shows it with its waveform; with its new master unreadable, the editor says why it has none.
    /// 2026-12-22: the frame stayed empty and said nothing (the list's first clip is chosen for a moment while the answer is shown, and
    /// its read-ahead of the next two took the new clip's waveform from the editor). The Host of these renders holds no clips, so the
    /// check gives the editor the Host's answer as SaveAsync does.</summary>
    async Task CheckSavedWaveformAsync(LibraryViewModel library, ClipLibraryDto data, string language)
    {
        void Check(bool right, string what) { if (!right) _problems.Add($"saved waveform ({language}): {what}"); }
        var applyChange = typeof(LibraryViewModel).GetMethod("ApplyChange", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var master = library.AudioSource;
        foreach (var unreadable in new[] { false, true })
        {
            library.IsAll = true;
            await Settle(300);
            var row = library.Rows.ElementAtOrDefault(1);
            if (row?.Dto is not { State: ClipState.Published, Kind: ClipKind.Speech, Composed: false } dto)
            {
                Check(false, $"the list's second clip is {row?.Id ?? "missing"}, not a published speech clip");
                return;
            }
            library.Selected = row;
            await Settle(600);
            var detail = library.Detail!;
            detail.RangeEnd -= 200;
            var saved = dto with
            {
                Id = $"{dto.Id}-saved-{language}{(unreadable ? "-unreadable" : "")}", EndMs = dto.EndMs - 200, DurationMs = dto.DurationMs - 200, Reviewed = true,
                UndoSteps = dto.UndoSteps + 1,
            };
            if (unreadable)
                library.AudioSource = (clip, start, length, stop) => clip == saved.Id
                    ? Task.FromException<byte[]>(new HostApiException(new ApiErrorDto(ErrorCodes.ClipAudioFailed, new Dictionary<string, string> { ["id"] = clip }, "render: unreadable master")))
                    : master(clip, start, length, stop);
            var change = new ClipChangeDto(data with { Clips = data.Clips.Select(c => c.Id == dto.Id ? saved : c).ToList() }, [saved.Id]);
            applyChange.Invoke(library, [change, -1, detail, null]);
            await Settle(900);
            var shown = library.Detail;
            Check(shown?.Id == saved.Id && ReferenceEquals(library.Selected, library.Rows.ElementAtOrDefault(1)),
                $"the editor shows {shown?.Id}, not the saved clip as the list's second");
            if (unreadable) Check(shown is { HasError: true, Peaks: null }, "with its new master unreadable, the saved clip's editor does not say why it has no waveform");
            else Check(shown is { Peaks.Count: > 0, Dirty: false }, "the saved clip's editor has no waveform");
            library.AudioSource = master;
            library.Apply(data);
            await Settle(300);
        }
    }

    async Task ShootEditorAsync(string language, Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = S5Data.AudioOrFailure;
        library.CopyAudio = (item, start, length, stop) => S5Data.Audio(item.ToString("N"), start, length, stop);
        var data = S7Data.Library(id, language);
        library.Apply(data);
        await Settle(400);

        // 71 A: a pending clip in the editor.
        library.IsPending = true;
        await Settle(300);
        library.Selected = library.Rows.First(r => r.Dto.Text.StartsWith("The guild", StringComparison.Ordinal));
        await Settle(900);
        var detail = library.Detail;
        if (detail is not { Peaks.Count: > 0 }) _problems.Add($"71A ({language}): the waveform did not load");
        if (detail?.MainText != Loc.Text("Clips.Edit.ApproveNext")) _problems.Add($"71A ({language}): the main action reads «{detail?.MainText}»");
        if (detail?.Single?.CategoryId != "thanks") _problems.Add($"71A ({language}): the category is not chosen");
        Shot($"71A-editor-pendiente-{language}");

        // 72 case 1: context, then edges dragged out of their place.
        detail!.IsContextView = true;
        await Settle(900);
        if (detail.Peaks is not { Count: > 0 } || detail.UsesMaster) _problems.Add($"72 ({language}): the context waveform did not load from the copy");
        detail.RangeStart -= 1200;
        detail.RangeEnd += 700;
        await Settle(600);
        if (!detail.Dirty) _problems.Add($"72 ({language}): dragged edges do not make a draft");
        Shot($"72-recortar-con-contexto-{language}");

        // 72 case 2: two cut marks give three fragments, the last without a category.
        detail.Position = detail.RangeStart + (detail.RangeEnd - detail.RangeStart) / 3;
        detail.SplitCommand.Execute(null);
        detail.Position = detail.RangeStart + 2 * (detail.RangeEnd - detail.RangeStart) / 3;
        detail.SplitCommand.Execute(null);
        detail.Fragments[2].CategoryId = null;
        await Settle(600);
        if (detail.Fragments.Count != 3) _problems.Add($"72 ({language}): {detail.Fragments.Count} fragments after two cuts");
        if (!detail.HasHint) _problems.Add($"72 ({language}): a fragment without a category gives no hint");
        Shot($"72-dividir-{language}");
        detail.DiscardCommand.Execute(null);
        await Settle(300);
        if (detail.Dirty) _problems.Add($"72 ({language}): «Descartar los cambios» left a draft");

        // 73 case 4: a failed save keeps the draft (the clips are not in the Host, so it says the clip no longer exists).
        detail.RangeEnd -= 200;
        await library.SaveAsync(detail);
        await Settle(500);
        if (!detail.HasSaveError || !detail.Dirty) _problems.Add($"73 ({language}): a failed save did not stay at the action with the draft");
        Shot($"73-error-al-guardar-{language}");
        detail.DiscardCommand.Execute(null);
        // «clip.not_found» asks the Host for the Library again, which has none of these clips: the data comes back.
        await Settle(1200);
        library.Apply(data);
        await Settle(300);

        // D322: the clips are cut again while one is open. Without a draft the editor follows it, with its new waveform, and nothing is
        // asked when another clip is chosen; edges moved by hand stay a draft.
        var open = library.Detail!;
        var was = open.Row.Dto;
        var (oldPeaks, oldKey) = (open.Peaks, open.PeaksKey);
        ClipLibraryDto Recut(long start, long end) => data with { Clips = [.. data.Clips.Select(c => c.Id != was.Id ? c : c with { StartMs = was.StartMs + start, EndMs = was.EndMs + end, DurationMs = was.DurationMs + end - start })] };
        library.Apply(Recut(100, -40));
        if (open.Dirty || library.HasDraft) _problems.Add($"recut ({language}): the open clip, cut again, looks like it has changes");
        await Settle(600);
        if (!ReferenceEquals(library.Detail, open) || open.RangeEnd - open.RangeStart != was.DurationMs - 140) _problems.Add($"recut ({language}): the editor keeps the old edges");
        if (open.Peaks is not { Count: > 0 } || ReferenceEquals(open.Peaks, oldPeaks) || open.PeaksKey == oldKey) _problems.Add($"recut ({language}): the waveform is the old sound's");
        open.RangeEnd -= 150;
        library.Apply(Recut(60, -80));
        if (!open.Dirty || open.RangeEnd - open.RangeStart != was.DurationMs - 290) _problems.Add($"recut ({language}): edges moved by hand did not stay when the clip was cut again");
        open.DiscardCommand.Execute(null);
        if (open.Dirty || open.RangeEnd - open.RangeStart != was.DurationMs - 140) _problems.Add($"recut ({language}): «Descartar los cambios» does not take the last cut");
        library.Apply(data);
        await Settle(300);

        // Review 2: a draft stays in the editor when the search takes its clip out of the list, and a filter brings it back.
        var drafted = library.Detail!;
        drafted.RangeEnd -= 150;
        library.Search = "zzz-nothing";
        await Settle(300);
        if (!ReferenceEquals(library.Detail, drafted) || !drafted.Dirty) _problems.Add($"review 2 ({language}): the search dropped the draft");
        library.Search = "";
        await Settle(300);
        drafted.DiscardCommand.Execute(null);
        await Settle(300);

        await CheckPlayheadAsync(library, drafted, language);
        await CheckEdgeClickAsync(drafted, language);

        // Review 3: a laugh whose character is only proposed asks for it before approving (D102).
        library.Selected = library.Rows.First(r => r.Dto.Kind == ClipKind.Sound && r.Dto.VoiceProposed);
        await Settle(600);
        if (library.Detail is not { HasHint: true } proposed || proposed.Single?.VoiceId is not null) _problems.Add($"review 3 ({language}): a proposed character is taken as chosen");

        // 73 case 1: a special sound nobody holds.
        library.Selected = library.Rows.First(r => r.Id == S7Data.Nobody);
        await Settle(800);
        if (library.Detail is not { HasHint: true } sound || sound.Hint != Loc.Text("Clips.Edit.HintWho")) _problems.Add($"73 ({language}): the sound without a character gives no hint");
        Shot($"73-sonido-sin-personaje-{language}");

        // 72 cases 3 and 4: joining with the next clip.
        library.IsAll = true;
        await Settle(300);
        library.Selected = library.Rows.First(r => r.Dto.Text.StartsWith("Stay close", StringComparison.Ordinal));
        await Settle(800);
        var stay = library.Detail!;
        if (!stay.JoinCommand.CanExecute(null)) _problems.Add($"72 ({language}): the next clip cannot be joined");
        stay.JoinCommand.Execute(null);
        await Settle(800);
        if (!stay.IsJoined || stay.MainText != Loc.Text("Clips.Edit.SaveChanges")) _problems.Add($"72 ({language}): the join does not show");
        Shot($"72-unir-{language}");
        stay.DiscardCommand.Execute(null);

        // 73 case 7: a clip the user reviewed.
        library.Selected = library.Rows.First(r => r.Id == S7Data.Reviewed);
        await Settle(800);
        if (library.Detail is not { } reviewed || !reviewed.Lines.Any(l => l.Text == Loc.Text("Clips.Edit.ReviewedByYou")) || reviewed.UndoText != Loc.Format("Clips.Edit.UndoCount", ("count", "1")))
            _problems.Add($"73 ({language}): the reviewed clip is not shown as such");
        Shot($"73-publicado-revisado-{language}");

        await CheckSavedWaveformAsync(library, data, language);

        // 73 case 2: «Rechazados».
        library.IsRejected = true;
        await Settle(600);
        if (library.Rows.Count != 1 || library.Detail?.MainText != Loc.Text("Clips.Edit.Recover")) _problems.Add($"73 ({language}): «Rechazados» does not show the rejected clip with «Recuperar»");
        Shot($"73-rechazados-{language}");

        // 73 case 8: the search, and «Buscar en todos».
        library.Search = "zzz";
        await Settle(300);
        if (library.ShowSearchAll) _problems.Add($"73 ({language}): «Buscar en todos» shows without a match anywhere being possible");
        library.Search = language == Languages.Spanish ? "gremio" : "guild";
        await Settle(400);
        if (!library.ShowSearchAll) _problems.Add($"73 ({language}): no «Buscar en todos» when the search finds nothing among the rejected");
        Shot($"73-buscar-sin-resultados-{language}");
        library.SearchAllCommand.Execute(null);
        await Settle(400);
        if (library.Rows.Count == 0 || library.Rows.Any(r => !r.Searchable.Contains(ClipText.Plain(library.Search)))) _problems.Add($"73 ({language}): the search over all clips is wrong");
        Shot($"73-buscar-{language}");
        library.Search = "";
        await Settle(300);

        // 73 cases 5 and 6: the reclassification notice, and its dialog.
        library.Apply(S7Data.Library(id, language, due: true));
        await Settle(500);
        if (!library.HasDue || !library.DueText.Contains("Qwen 3.5 4B")) _problems.Add($"73 ({language}): no reclassification notice");
        Shot($"73-reclasificar-{language}");
        await ShotDialogAsync($"74-reclasificar-{language}", new ConfirmDialog(Loc.Text("Clips.Reclassify.Caption"), Loc.Format("Clips.Reclassify.Question", ("count", "12")),
            Loc.Format("Clips.Reclassify.Model", ("models", "Qwen 3.5 4B"), ("active", "Qwen3.6-35B-A3B")), Loc.Text("Clips.Reclassify.Action"), false, () => Task.CompletedTask));

        // 74 case 2: extracting the whole Library again (D109).
        await ShotDialogAsync($"74-volver-a-extraer-{language}", new ReextractLibraryDialog(_shell, id, "Mandalorian", library.Data!));
        // D322: only cut again, which uses no language model.
        var recut = new ReextractLibraryDialog(_shell, id, "Mandalorian", library.Data!);
        ((System.Windows.Controls.RadioButton)recut.FindName("RecutOption")).IsChecked = true;
        await ShotDialogAsync($"74-volver-a-cortar-{language}", recut);
        library.Apply(S7Data.Library(id, language));
        await Settle(300);
    }
}

/// <summary>S5's Library with S7's fields: a clip the user reviewed, a rejected one, a sound nobody holds, a clip right
/// after «Stay close…» to join, the editor's choices and, on request, clips due for reclassification (D22).</summary>
static class S7Data
{
    public const string Reviewed = "clip-00";
    public const string Rejected = "clip-09";
    public const string Nobody = "clip-s7-sound";
    const string Next = "clip-s7-next";

    static readonly HashSet<string> SoundCategories = ["laugh", "scream", "effort", "cry", "sigh"];

    public static ClipLibraryDto Library(Guid project, string language, bool due = false)
    {
        var s5 = S5Data.Library(project, language);
        var clips = s5.Clips.Select(c => c.Id switch
        {
            Reviewed => c with { Reviewed = true, UndoSteps = 1 },
            Rejected => c with { State = ClipState.Rejected, Reviewed = true },
            _ => due && c.State == ClipState.Pending && c.Kind == ClipKind.Speech ? c with { Due = true, Model = "Qwen 3.5 4B" } : c,
        }).ToList();
        var stay = clips.First(c => c.Text.StartsWith("Stay close", StringComparison.Ordinal));
        clips.Add(stay with
        {
            Id = Next, StartMs = stay.EndMs + 500, EndMs = stay.EndMs + 1700, DurationMs = 1200, Text = "Come on, move.",
            Translation = language == Languages.Spanish ? "Vamos, muévete." : null, Reviewed = false, UndoSteps = 0,
        });
        var sound = clips.First(c => c.Kind == ClipKind.Sound);
        clips.Add(sound with
        {
            Id = Nobody, StartMs = sound.StartMs + 60_000, EndMs = sound.StartMs + 60_700, DurationMs = 700, VoiceId = null, VoiceName = null, VoiceProposed = false,
            CategoryId = "effort", CategoryName = "effort", SoundGroup = SoundGroups.SighsEffort, State = ClipState.Pending,
            Reasons = [ClipReasons.SoundWho, ClipReasons.SoundGroup],
        });
        var characters = s5.Voices.Select(v => v with { Count = 0 }).ToList();
        var categories = s5.Categories.Where(c => c.Name.Length > 0)
            .Select(c => new ClipCategoryChoiceDto(c.Id, c.Name, SoundCategories.Contains(c.Id) ? CategoryKinds.Sound : CategoryKinds.Speech)).ToList();
        if (categories.All(c => c.Id != "effort")) categories.Add(new ClipCategoryChoiceDto("effort", "effort", CategoryKinds.Sound));
        var dueCount = clips.Count(c => c.Due);
        return new ClipLibraryDto(project, clips.Count(c => c.State != ClipState.Rejected), clips.Count(c => c.State == ClipState.Published),
            clips.Count(c => c.State == ClipState.Pending), clips, s5.Voices, s5.Categories, clips.Count(c => c.State == ClipState.Rejected), dueCount, null,
            characters, categories, "Qwen3.6-35B-A3B", due ? ["Qwen 3.5 4B"] : [], [], 10_000);
    }
}
