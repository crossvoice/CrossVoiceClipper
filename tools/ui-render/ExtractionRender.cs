using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>Slice S5 (D105, D106): the Extraction tab (61 A with its shared «before Extraer» panel and the 61
/// sheet's states), the cancel question, the Library (62 A) with a speech clip and a special sound chosen,
/// the Models page's noise reduction row, in Spanish and English. The Host runs in this process with the S4
/// fakes, but extraction is not run: the Extraction tab and the Library get the mockups' illustrative data
/// as the Host's contracts carry it, and a clip's audio is a synthetic signal, so nothing is heard and no
/// model is needed. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunExtractionAsync()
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

            // The new texts S5 maps (Sources tab, Models page).
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                Loc.Instance.SetLanguage(language);
                if (SourceText.Preparation(PreparationState.DetectingSounds).StartsWith('[')) _problems.Add($"53A ({language}): «Detectando sonidos» has no text");
            }

            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(1200);
                await ShootExtractionAsync(language, mandalorian);
                await ShootJoinedAsync(language, mandalorian);
                await ShootLibraryAsync(language, mandalorian);

                // The Models page with the noise reduction package (D103).
                _shell.ShowModels();
                await Settle(2000);
                if (!_shell.Models.Tiles.Any(t => t.Kind == ModelRowKind.Denoise)) _problems.Add($"models ({language}): no noise reduction row");
                Shot($"21A-reduccion-de-ruido-{language}");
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
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    async Task<ProjectViewModel> ProjectTabAsync(Guid id, Action<ProjectViewModel> tab)
    {
        if (_shell.Page is not ProjectViewModel { } open || open.Item.Id != id) await _shell.OpenProjectAsync(await Client.ProjectAsync(id));
        var project = (ProjectViewModel)_shell.Page!;
        tab(project);
        // The tab's own refresh from the Host comes first; the illustrative data replaces it.
        await Settle(1500);
        return project;
    }

    /// <summary>D319: the Compositor's inventory with lines joined inside a scene among its runs, and a line typed with one.</summary>
    async Task ShootJoinedAsync(string language, Guid id)
    {
        var composer = (await ProjectTabAsync(id, p => p.IsComposerTab = true)).Composer;
        var (voice, item) = (Guid.NewGuid(), Guid.NewGuid());
        InventoryRunDto Run(string text, long start, long end) => new(text, text.ToLowerInvariant().TrimEnd('.'), item, start, end);
        InventoryRunDto Joined(string text, long duration, params JoinPlaceDto[] places) => Run(text, 40_000, 41_000) with
        {
            Join = new InventoryJoinDto(places, duration, [.. Enumerable.Range(0, places.Length + 1).Select(i => new ComposedPieceRef(item, 40_000 + i * 12_000, 41_000 + i * 12_000, "abc"[i..(i + 1)]))]),
        };
        List<InventoryRunDto> phrases =
        [
            Run("Thanks.", 1_000, 1_700), Run("Follow me.", 5_000, 6_100), Joined("Thanks for the river.", 1_900, new JoinPlaceDto(SceneJoinKinds.Word, "the")),
            Run("Stay away from the ship.", 9_000, 11_200), Joined("Follow me now. I can pay handsomely.", 4_000, new JoinPlaceDto(SceneJoinKinds.Pause, null)),
            Joined("Thanks for the money. I can pay handsomely.", 5_000, new JoinPlaceDto(SceneJoinKinds.Word, "the"), new JoinPlaceDto(SceneJoinKinds.Pause, null)),
        ];
        var inventory = new InventoryDto(voice, "Mando", [new InventoryWordDto("thanks", 2, true)], 3, 2, phrases, "v1", 3);
        composer.InventorySource = _ => Task.FromResult(inventory);
        composer.Apply(new ComposerDto(id, [new ComposerCharacterDto(voice, "Mando", 1, 3, "v1")], "Qwen3.5 4B", null, true));
        await Settle(600);
        if (!composer.HasJoined || composer.Phrases.Count != 6 || composer.Phrases.Count(r => r.IsJoined) != 3 || composer.Phrases[2].DurationMs != 1_900)
            _problems.Add($"D319 ({language}): the joined lines are not in the inventory by their length ({composer.Phrases.Count})");
        if (composer.Phrases.Count == 6 && (composer.Phrases[2].Refs.Count != 2 || composer.Phrases[5].Refs.Count != 3 || !composer.Phrases[5].JoinText.Contains(" · ", StringComparison.Ordinal) || composer.Phrases[0].Refs.Count != 1 || composer.Phrases[2].JoinText.Length == 0))
            _problems.Add($"D319 ({language}): ▶ does not play a joined line's pieces");
        composer.SortJoined = true;
        await Settle(300);
        if (composer.Phrases.Count != 6 || !composer.Phrases.Take(3).All(p => p.IsJoined) || composer.Phrases[3].IsJoined) _problems.Add($"D319 ({language}): «joined first» does not sort them");
        Shot($"D319-inventario-{language}");
        // Without any, neither the count nor the order is there.
        composer.ShowInventory(inventory with { Phrases = [.. phrases.Where(p => p.Join is null)], Joined = 0, Version = "v2" });
        await Settle(300);
        if (composer.HasJoined || composer.Phrases.Count != 3) _problems.Add($"D319 ({language}): an inventory without joined lines offers their order");
        Shot($"D319-inventario-sin-unidas-{language}");
        composer.SortShortest = true;
    }

    async Task ShootExtractionAsync(string language, Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsExtractionTab = true);
        var extraction = project.Extraction;

        // 61, shared: before «Extraer».
        extraction.Apply(S5Data.Before(id));
        await Settle(500);
        if (!extraction.IsStopped || !extraction.CanStart || extraction.Voices.Count != 3) _problems.Add($"61 ({language}): the before panel is wrong ({extraction.Voices.Count} voices)");
        if (!extraction.ShowRename || extraction.HasPill) _problems.Add($"61 ({language}): the banner shows extraction buttons before «Extraer»");
        if (extraction.EstimateText.Length == 0) _problems.Add($"61 ({language}): no estimate");
        Shot($"61-antes-{language}");

        // 61 sheet, case 1: no character recognized yet.
        extraction.Apply(S5Data.NoVoices(id));
        await Settle(400);
        if (!extraction.IsBlocked || extraction.StartCommand.CanExecute(null)) _problems.Add($"61 sheet 1 ({language}): «Extraer» is not blocked");
        Shot($"61-sin-personajes-{language}");

        // 61 sheet, case 9: no compatible graphics card.
        extraction.Apply(S5Data.NoGpu(id));
        await Settle(400);
        if (!extraction.BlockedIsError) _problems.Add($"61 sheet 9 ({language}): no error banner");
        Shot($"61-sin-tarjeta-{language}");

        // D217: «Volver a componer» with every file done, whatever the pass is doing, while it has lines to replace; not with a file left.
        foreach (var (stage, pending, left, shown) in new[]
                 {
                     (CompositionStage.Paused, 288, false, true), (CompositionStage.Montaging, 288, false, true), (CompositionStage.Done, 0, false, true),
                     (CompositionStage.Paused, 0, false, false), (CompositionStage.Paused, 288, true, false),
                 })
        {
            extraction.Apply(S5Data.Composing(id, stage, pending, left));
            await Settle(400);
            if (extraction.ShowRecompose != shown || extraction.RecomposeCommand.CanExecute(null) != shown)
                _problems.Add($"D217 ({language}): «Volver a componer» is {(shown ? "missing" : "offered")} at {stage} with {pending} lines{(left ? " and a file left" : "")}");
            if (pending > 0 && !left) await TallShotAsync($"D217-{stage}-{language}");
        }

        // 61 A: running.
        extraction.Apply(S5Data.Running(id));
        await Settle(500);
        if (!extraction.ShowPause || !extraction.ShowCancel || extraction.ShowRename || extraction.ShowResume) _problems.Add($"61A ({language}): wrong banner buttons while running");
        if (extraction.ShowRetryFailed) _problems.Add($"s8.3 ({language}): «Reintentar las fuentes» shows while running");
        var current = extraction.Rows.First(r => r.Name == "S01E04");
        if (!current.Stages[0].IsDone || !current.Stages[1].IsCurrent || current.Stages[1].Percent != 62) _problems.Add($"61A ({language}): S01E04's stages are wrong");
        if (!extraction.Rows.Where(r => r.Dto.Stage == ExtractionStage.Done).All(r => r.IsDone && r.RetryCommand.CanExecute(null)))
            _problems.Add($"61A ({language}): «Volver a extraer» is not offered on done files");
        Shot($"61A-extrayendo-{language}");
        await TallShotAsync($"61A-extrayendo-alta-{language}");

        // «extraction.progress»: the row moves without a refresh.
        extraction.OnProgress(current.Id, ExtractionStage.Classifying, 80);
        await Settle(200);
        if (current.Stages[1].Percent != 80) _problems.Add($"61A ({language}): «extraction.progress» did not move the row");

        // My check of s5: whole names, files queued for preparation and the «Modelo local» box.
        extraction.Apply(S5Data.RealNames(id));
        await Settle(600);
        var active = extraction.Rows.Single(r => r.IsActiveRow);
        active.ShowConsole(S5Data.Console(id, active.Id, language));
        await Settle(300);
        if (!active.IsConsoleOpen) _problems.Add($"61A ({language}): the active file's «Modelo local» box did not open by itself");
        if (!active.ConsoleText.Contains("Follow me, kid.") || !active.ConsoleText.Contains("The speaker asks someone to come along."))
            _problems.Add($"61A ({language}): the box does not show the model's responses");
        var waiting = extraction.Rows.Where(r => r.IsWaitingPreparation).ToList();
        if (waiting.Count != 2 || waiting.Any(r => r.RightText != Loc.Text("Extraction.Row.WaitingPreparation") || r.Stages[0].IsCurrent))
            _problems.Add($"61A ({language}): files waiting for preparation do not say so");
        if (extraction.Rows.Count(r => r.Dto.Stage == ExtractionStage.Preparing && !r.IsWaitingPreparation) != 1) _problems.Add($"61A ({language}): no file preparing");
        Shot($"61A-consola-modelo-{language}");
        await TallShotAsync($"61A-consola-modelo-alta-{language}");
        active.ToggleConsoleCommand.Execute(null);
        await Settle(200);
        if (active.IsConsoleOpen) _problems.Add($"61A ({language}): a click did not close the box");
        extraction.Apply(S5Data.RealNames(id, activeEpisode: 5));
        await Settle(300);
        if (extraction.Rows.Single(r => r.IsActiveRow).IsConsoleOpen) _problems.Add($"61A ({language}): the next file opened its box after the user closed it");
        var finished = extraction.Rows.First(r => r.Id == active.Id);
        if (!finished.HasConsole) _problems.Add($"61A ({language}): a finished file with responses offers no box");
        finished.ToggleConsoleCommand.Execute(null);
        await Settle(300);
        if (!finished.IsConsoleOpen) _problems.Add($"61A ({language}): a click did not open a finished file's box");
        finished.ShowConsole(S5Data.Console(id, finished.Id, language) with { Activity = ModelActivity.Idle });
        await Settle(200);
        Shot($"61A-consola-terminada-{language}");

        // 61 sheet, case 3: the cancel question.
        await ShotDialogAsync($"61-cancelar-{language}", new ConfirmDialog(Loc.Text("Extraction.Cancel.Caption"), Loc.Text("Extraction.Cancel.Question"),
            extraction.CancelConsequence, Loc.Text("Extraction.Cancel.Action"), danger: true, () => Task.CompletedTask, Loc.Text("Extraction.Cancel.Keep")), settle: 400);

        // 61 sheet, cases 2 and 5: paused, with a source that failed.
        extraction.Apply(S5Data.Paused(id));
        await Settle(500);
        if (!extraction.ShowResume || extraction.ShowPause || !extraction.ShowCancel) _problems.Add($"61 sheet 2 ({language}): wrong banner buttons while paused");
        if (extraction.ShowRetryFailed) _problems.Add($"s8.3 ({language}): «Reintentar las fuentes» shows while paused");
        if (!extraction.Rows.Any(r => r.IsFailed)) _problems.Add($"61 sheet 5 ({language}): no failed row");
        if (extraction.PillText != Loc.Format("Extraction.Pill.Paused", ("done", 4), ("total", 9))) _problems.Add($"61 sheet 2 ({language}): the pill does not count the failed file: «{extraction.PillText}»");
        Shot($"61A-en-pausa-{language}");
        await TallShotAsync($"61A-en-pausa-alta-{language}");

        // 61 sheet, case 7: finished.
        extraction.Apply(S5Data.Finished(id));
        await Settle(500);
        if (!extraction.IsFinished || !extraction.ShowLibrary || extraction.ShowCancel) _problems.Add($"61 sheet 7 ({language}): not shown as finished");
        if (extraction.ShowRetryFailed) _problems.Add($"s8.3 ({language}): «Reintentar las fuentes» shows with nothing failed");
        Shot($"61A-terminada-{language}");

        // Review 5: finished with a failed file (amber), and every file failed (red, no «terminada»).
        extraction.Apply(S5Data.FinishedWithFailure(id));
        await Settle(300);
        if (extraction.PillKind != Desktop.Ui.PillKind.Warn || !extraction.ShowLibrary) _problems.Add($"61 sheet 7 ({language}): a failed file is not shown in the pill");
        // s8.3: a finished extraction with failed sources offers to retry them all.
        if (!extraction.ShowRetryFailed || extraction.RetryFailedText != Loc.Plural("Extraction.RetryFailed", 1))
            _problems.Add($"s8.3 ({language}): one failed source, but «{extraction.RetryFailedText}» shown {extraction.ShowRetryFailed}");
        Shot($"61A-terminada-con-fallo-{language}");
        extraction.Apply(S5Data.AllFailed(id));
        await Settle(300);
        if (extraction.PillKind != Desktop.Ui.PillKind.Err || extraction.ShowLibrary || extraction.PillText.Contains('✓'))
            _problems.Add($"61 sheet 7 ({language}): every file failed but the pill reads «{extraction.PillText}»");
        if (!extraction.ShowRetryFailed || extraction.RetryFailedText != Loc.Plural("Extraction.RetryFailed", 2))
            _problems.Add($"s8.3 ({language}): every source failed, but «{extraction.RetryFailedText}» shown {extraction.ShowRetryFailed}");
        Shot($"61A-todas-fallidas-{language}");
        // s8.3: the button works through the Host: the seeded project has nothing failed, so the queue comes back as it is.
        var bannerBefore = _shell.Banner;
        extraction.RetryFailedCommand.Execute(null);
        await Settle(800);
        // A missing route or a Host error would show a banner and then refresh the real data (review of s8.3).
        if (_shell.Banner is not null && !ReferenceEquals(_shell.Banner, bannerBefore) || extraction.ShowRetryFailed || extraction.Rows.Any(r => r.IsFailed))
            _problems.Add($"s8.3 ({language}): «Reintentar las fuentes» did not reach the Host ({_shell.Banner?.Code})");
    }

    async Task ShootLibraryAsync(string language, Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = S5Data.AudioOrFailure;

        library.Apply(S5Data.Empty(id));
        await Settle(400);
        if (!library.IsEmpty) _problems.Add($"62 ({language}): the empty Library does not show");
        Shot($"62-vacia-{language}");

        library.Apply(S5Data.Library(id, language));
        await Settle(400);
        if (project.LibraryBadge != library.Total.ToString()) _problems.Add($"62A ({language}): badge «{project.LibraryBadge}»");
        library.Selected = library.Rows.First(r => r.Dto.Text.StartsWith("The guild"));
        await Settle(800);
        if (library.Detail is not { Peaks.Count: > 0 } speech) _problems.Add($"62A ({language}): the waveform did not load");
        else if (!speech.Lines.Any(l => l.Text.Contains("thanks"))) _problems.Add($"62A ({language}): «Cómo se decidió» misses the category");
        Shot($"62A-biblioteca-{language}");
        await TallShotAsync($"62A-biblioteca-alta-{language}");

        library.Selected = library.Rows.First(r => r.Dto.Kind == ClipKind.Sound && r.Dto.SoundGroup == SoundGroups.Laughter);
        await Settle(800);
        if (library.Detail?.Facts[^1].Value != Loc.Text("Clips.SoundModel")) _problems.Add($"62A ({language}): «Detectado por» shows «{library.Detail?.Facts[^1].Value}»");
        Shot($"62A-sonido-{language}");

        // Review 2: a clip whose category left the template.
        var retired = library.Rows.First(r => r.Dto.CategoryId == S5Data.RetiredId);
        library.Selected = retired;
        await Settle(800);
        var retiredText = Loc.Text("Clips.RetiredCategory");
        if (retired.Category != retiredText || library.Detail?.Facts[1].Value != retiredText) _problems.Add($"62A ({language}): the retired category is not named «{retiredText}»");
        if (library.Categories.Count(c => c.Name == retiredText) != 1) _problems.Add($"62A ({language}): the category filter has no single «{retiredText}» choice");
        Shot($"62A-categoria-retirada-{language}");

        // Review 7: a clip whose audio cannot be read shows the typed error at the detail.
        library.Selected = library.Rows.First(r => r.Id == S5Data.BrokenClip);
        await Settle(800);
        if (library.Detail?.Error is not { } error || !error.StartsWith(Display.ErrorTitle(ErrorCodes.ClipAudioFailed))) _problems.Add($"62A ({language}): no typed error for unreadable audio");
        Shot($"62A-audio-ilegible-{language}");

        library.IsPending = true;
        await Settle(400);
        if (library.Rows.Any(r => r.IsPublished)) _problems.Add($"62A ({language}): the pending filter shows published clips");
        library.Category = library.Categories.FirstOrDefault(c => c.Name == Loc.Text("Clips.Filter.NoCategory"));
        if (library.Rows.Any(r => r.Dto.CategoryId is not null)) _problems.Add($"62A ({language}): «Sin categoría» shows a clip with a category");
        await Settle(400);
        if (library.Rows.Count != 1) _problems.Add($"62A ({language}): «Sin categoría» shows {library.Rows.Count} clips");
        Shot($"62A-pendientes-sin-categoria-{language}");
        library.Category = library.Categories[0];
        library.Kind = library.Kinds[2];
        await Settle(400);
        if (library.Rows.Any(r => r.Dto.Kind != ClipKind.Sound)) _problems.Add($"62A ({language}): the sounds filter shows phrases");
        Shot($"62A-pendientes-sonidos-{language}");
        library.Kind = library.Kinds[0];
        library.IsAll = true;
        await Settle(300);
    }
}

/// <summary>The S5 mockups' illustrative data (docs/design/s5-extraction-20261119/build.py) as the Host's
/// contracts carry it: Mandalorian with its watched folder «Temporada 1», nine episodes, and the Library's
/// clips. Lines, translations, times and counts are invented.</summary>
static class S5Data
{
    static readonly Guid Source = new("5e000000-0000-0000-0000-000000000001");
    static readonly Guid Mando = new("5e000000-0000-0000-0000-0000000000a1");
    static readonly Guid Greef = new("5e000000-0000-0000-0000-0000000000a2");
    static readonly Guid Cara = new("5e000000-0000-0000-0000-0000000000a3");
    static readonly Guid Kuiil = new("5e000000-0000-0000-0000-0000000000a4");

    static Guid Item(int episode) => new($"5e000000-0000-0000-0000-0000000001{episode:00}");

    static ExtractionItemDto Row(int episode, ExtractionStage stage, int? percent = null, int published = 0, int pending = 0, string? error = null, bool isNew = false) =>
        new(Item(episode), Source, $"S01E{episode:00}", "Temporada 1", stage, percent, published, pending, error, isNew);

    static IReadOnlyList<ExtractionVoiceDto> Voices(bool recognized = true) =>
    [
        new(Mando, "Mando", 12, recognized ? 1 : null, recognized),
        new(Greef, "Greef Karga", 13, recognized ? 0.92 : null, recognized),
        new(Cara, "Cara Dune", 5, recognized ? 0.5 : null, recognized),
        new(Kuiil, "Kuiil", 0, null, false),
    ];

    static ExtractionDto Dto(Guid project, ExtractionRun run, IReadOnlyList<ExtractionItemDto> items, double? left, string? blocked = null, bool recognized = true)
    {
        var done = items.Where(i => i.Stage == ExtractionStage.Done).ToList();
        return new ExtractionDto(project, run, blocked is null && run == ExtractionRun.Stopped, blocked, items.Count(i => i.Stage != ExtractionStage.Preparing), done.Count,
            done.Sum(i => i.Published), done.Sum(i => i.Pending), left, Voices(recognized), 18, true, items);
    }

    public static ExtractionDto Before(Guid project) =>
        Dto(project, ExtractionRun.Stopped, [.. Enumerable.Range(1, 8).Select(e => Row(e, ExtractionStage.Queued)), Row(9, ExtractionStage.Preparing)], 1500);

    /// <summary>The files done and the composed lines at a stage, with lines of an earlier pass to replace.</summary>
    public static ExtractionDto Composing(Guid project, CompositionStage stage, int pending, bool fileLeft) =>
        Dto(project, stage == CompositionStage.Paused ? ExtractionRun.Paused : ExtractionRun.Running,
            [.. Enumerable.Range(1, 3).Select(e => Row(e, e == 3 && fileLeft ? ExtractionStage.Queued : ExtractionStage.Done, published: 10, pending: 20))], null) with
        {
            Composition = new CompositionDto(true, stage, stage == CompositionStage.Montaging ? 40 : null, stage == CompositionStage.Montaging ? "Mando" : null, pending, 900, "Qwen",
                [new CompositionCharacterDto(Mando, "Mando", 4_209, 8_167, pending, 900, pending)], pending, 50),
        };

    public static ExtractionDto NoVoices(Guid project) =>
        Dto(project, ExtractionRun.Stopped, [.. Enumerable.Range(1, 8).Select(e => Row(e, ExtractionStage.Queued))], 1500, "noVoices", recognized: false);

    public static ExtractionDto NoGpu(Guid project) =>
        Dto(project, ExtractionRun.Stopped, [.. Enumerable.Range(1, 8).Select(e => Row(e, ExtractionStage.Queued))], null, "noGpu");

    /// <summary>s8.1: the queue paused because the active language model did not load.</summary>
    public static ExtractionDto ModelFailed(Guid project, string blocked) => Dto(project, ExtractionRun.Paused,
    [
        Row(1, ExtractionStage.Done, published: 14, pending: 5), Row(2, ExtractionStage.Done, published: 11, pending: 6),
        .. Enumerable.Range(3, 6).Select(e => Row(e, ExtractionStage.Queued)),
    ], 1080, blocked);

    public static ExtractionDto Running(Guid project) => Dto(project, ExtractionRun.Running,
    [
        Row(1, ExtractionStage.Done, published: 14, pending: 5), Row(2, ExtractionStage.Done, published: 11, pending: 6), Row(3, ExtractionStage.Done, published: 16, pending: 6),
        Row(4, ExtractionStage.Classifying, 62), Row(5, ExtractionStage.Queued), Row(6, ExtractionStage.Queued), Row(7, ExtractionStage.Queued), Row(8, ExtractionStage.Queued),
        Row(9, ExtractionStage.Preparing, isNew: true),
    ], 1080);

    /// <summary>My series: names that differ late (my check of s5), one file classifying, one
    /// preparing and two waiting for their preparation.</summary>
    public static ExtractionDto RealNames(Guid project, int activeEpisode = 4)
    {
        ExtractionItemDto Real(int episode, ExtractionStage stage, int? percent = null, int published = 0, int pending = 0, int responses = 0) =>
            new(Item(episode), Source, $"The.Mandalorian.S01E{episode:00}.Chapter.{episode}.1080p.DSNP.WEB-DL.DDP5.1.H.264.mkv", "Temporada 1", stage, percent,
                published, pending, null, false, responses);
        var rows = new List<ExtractionItemDto>();
        for (var e = 1; e <= 9; e++)
            rows.Add(e < activeEpisode ? Real(e, ExtractionStage.Done, published: 10 + e, pending: 4, responses: e == 4 ? 6 : 0)
                : e == activeEpisode ? Real(e, ExtractionStage.Classifying, 40, responses: 6)
                : e <= 6 ? Real(e, ExtractionStage.Queued)
                : e == 7 ? Real(e, ExtractionStage.Preparing, 45)
                : Real(e, ExtractionStage.Preparing));
        return Dto(project, ExtractionRun.Running, rows, 1500);
    }

    /// <summary>The «Modelo local» box of a file being classified, as the Host carries it.</summary>
    public static ExtractionConsoleDto Console(Guid project, Guid item, string language) => new(project, item, ModelActivity.Classifying, false,
    [
        new(1, ModelResponseKind.Classification, 3, 12, 1, false,
        [
            new("Follow me, kid.", "follow", language == Languages.Spanish ? "Sígueme" : "Follow me", null, "The speaker asks someone to come along."),
            new("This is the way.", null, null, null, "A statement of belief, not a request or an answer."),
            new("I can bring you in warm, or I can bring you in cold.", "intimidate", language == Languages.Spanish ? "Intimidar" : "Intimidate", null,
                "A threat that offers two outcomes to scare the listener."),
        ]),
        new(2, ModelResponseKind.Retry, 4, 12, 1, false, []),
        new(3, ModelResponseKind.Classification, 4, 12, 2, false,
        [
            new("Stay close.", "follow", language == Languages.Spanish ? "Sígueme" : "Follow me", null, "Asks the listener to keep near the speaker."),
        ]),
        new(4, ModelResponseKind.Check, 1, 0, 1, false,
        [
            new("Follow me, kid.", "follow", language == Languages.Spanish ? "Sígueme" : "Follow me", true, "It directly asks the listener to follow."),
            new("Stay close.", "follow", language == Languages.Spanish ? "Sígueme" : "Follow me", false, "Keeping near is not the same as following."),
        ]),
    ]);

    public static ExtractionDto Paused(Guid project) => Dto(project, ExtractionRun.Paused,
    [
        Row(1, ExtractionStage.Done, published: 14, pending: 5), Row(2, ExtractionStage.Done, published: 11, pending: 6), Row(3, ExtractionStage.Done, published: 16, pending: 6),
        Row(4, ExtractionStage.Queued), Row(5, ExtractionStage.Queued), Row(6, ExtractionStage.Failed, error: ErrorCodes.ExtractionFailed), Row(7, ExtractionStage.Queued),
        Row(8, ExtractionStage.Queued), Row(9, ExtractionStage.Queued, isNew: true),
    ], 1020);

    public static ExtractionDto Finished(Guid project) => Dto(project, ExtractionRun.Running,
    [
        Row(1, ExtractionStage.Done, published: 14, pending: 5), Row(2, ExtractionStage.Done, published: 11, pending: 6), Row(3, ExtractionStage.Done, published: 16, pending: 6),
        Row(4, ExtractionStage.Done, published: 15, pending: 4), Row(5, ExtractionStage.Done, published: 13, pending: 7), Row(6, ExtractionStage.Done, published: 18, pending: 5),
        Row(7, ExtractionStage.Done, published: 12, pending: 4), Row(8, ExtractionStage.Done, published: 17, pending: 5), Row(9, ExtractionStage.Done, published: 12, pending: 4, isNew: true),
    ], null);

    public static ExtractionDto FinishedWithFailure(Guid project) => Dto(project, ExtractionRun.Running,
    [
        Row(1, ExtractionStage.Done, published: 14, pending: 5), Row(2, ExtractionStage.Done, published: 11, pending: 6),
        Row(3, ExtractionStage.Failed, error: ErrorCodes.ExtractionFailed),
    ], null);

    public static ExtractionDto AllFailed(Guid project) => Dto(project, ExtractionRun.Running,
        [Row(1, ExtractionStage.Failed, error: ErrorCodes.ExtractionFailed), Row(2, ExtractionStage.Failed, error: ErrorCodes.ExtractionFailed)], null);

    public static ClipLibraryDto Empty(Guid project) => new(project, 0, 0, 0, [], [], []);

    /// <summary>A category removed from the template after its clips were extracted (review 2).</summary>
    public const string RetiredId = "retired-category";
    /// <summary>The clip whose master cannot be read (review 7).</summary>
    public const string BrokenClip = "clip-13";

    sealed record Line(string Text, string Spanish, Guid? Voice, string? Category, int Episode, string Start, double Seconds, string[] Reasons,
        string? Group = null, bool Proposed = false, bool Cleaned = false);

    static readonly Line[] Lines =
    [
        new("Stay close and keep your head down.", "Quédate cerca y agacha la cabeza.", Mando, "follow", 3, "12:41", 2.4, []),
        new("I can bring you in warm, or I can bring you in cold.", "Puedo llevarte caliente o frío.", Mando, "intimidate", 1, "08:02", 3.1, []),
        new("The guild pays on delivery, my friend.", "El gremio paga a la entrega, amigo mío.", Greef, "thanks", 1, "04:18", 2.9, [ClipReasons.Category], Cleaned: true),
        new("", "", Mando, "laugh", 2, "31:10", 0.9, [ClipReasons.SoundWho], SoundGroups.Laughter, Proposed: true),
        new("Get down!", "¡Al suelo!", Cara, "hold", 4, "19:55", 0.8, []),
        new("I'm a Mandalorian. Weapons are part of my religion.", "Soy mandaloriano. Las armas son parte de mi religión.", Mando, "respect", 2, "15:37", 3.6, []),
        new("We need to move before nightfall.", "Tenemos que irnos antes del anochecer.", Cara, "retreat", 4, "21:07", 2.1, [ClipReasons.Voice]),
        new("", "", Greef, "effort", 3, "40:02", 1.3, [ClipReasons.SoundGroup], SoundGroups.SighsEffort),
        new("Thank you.", "Gracias.", Mando, "thanks", 3, "22:48", 0.7, []),
        new("Who goes there?", "¿Quién anda ahí?", Cara, null, 5, "02:14", 1.1, [ClipReasons.Uncategorized, ClipReasons.Edges]),
        new("I have spoken.", "He dicho.", Mando, "no", 1, "37:20", 1.2, []),
        new("Hold the line! Hold it!", "¡Mantened la posición! ¡Aguantad!", Cara, "hold", 4, "33:52", 1.6, [], Cleaned: true),
        new("This is the way.", "Este es el camino.", Mando, RetiredId, 6, "44:31", 1.4, []),
        new("I'll take it from here.", "Yo me encargo desde aquí.", Mando, "follow", 6, "45:02", 1.5, []),
    ];

    static readonly Dictionary<Guid, string> Names = new() { [Mando] = "Mando", [Greef] = "Greef Karga", [Cara] = "Cara Dune" };

    /// <summary>The Library's clips. Translations are into the interface language, so the English Library has
    /// none (the clips' language is already English).</summary>
    public static ClipLibraryDto Library(Guid project, string language)
    {
        var clips = Lines.Select((l, i) =>
        {
            var parts = l.Start.Split(':');
            var start = (long.Parse(parts[0]) * 60 + long.Parse(parts[1])) * 1000;
            var length = (long)(l.Seconds * 1000);
            var sound = l.Group is not null;
            return new ClipDto($"clip-{i:00}", Item(l.Episode), $"S01E{l.Episode:00}", "Temporada 1", sound ? ClipKind.Sound : ClipKind.Speech, start, start + length, l.Text,
                language == Languages.Spanish && !sound ? l.Spanish : null, l.Voice, l.Voice is { } v ? Names[v] : null, l.Proposed, l.Category,
                l.Category == RetiredId ? null : l.Category, l.Group,
                l.Reasons.Length == 0 ? ClipState.Published : ClipState.Pending, l.Reasons, sound ? "AST AudioSet" : "Qwen 3.5 4B", l.Cleaned, length,
                DateTimeOffset.Now.AddMinutes(-i));
        }).ToList();
        var voices = clips.Where(c => c.VoiceId is not null).GroupBy(c => c.VoiceId!.Value).Select(g => new ClipOptionDto(g.Key.ToString("D"), g.First().VoiceName!, g.Count()))
            .OrderBy(o => o.Name).ToList();
        var categories = clips.Where(c => c.CategoryId is not null).GroupBy(c => c.CategoryId!)
            .Select(g => new ClipOptionDto(g.Key, g.First().CategoryName ?? "", g.Count())).OrderBy(o => o.Name).ToList();
        return new ClipLibraryDto(project, clips.Count, clips.Count(c => c.State == ClipState.Published), clips.Count(c => c.State == ClipState.Pending), clips, voices, categories);
    }

    /// <summary>The synthetic signal, and «clip.audio_failed» for <see cref="BrokenClip"/>.</summary>
    public static Task<byte[]> AudioOrFailure(string clip, long startMs, long lengthMs, CancellationToken stop) => clip == BrokenClip
        ? Task.FromException<byte[]>(new HostApiException(new ApiErrorDto(ErrorCodes.ClipAudioFailed, new Dictionary<string, string> { ["id"] = clip }, "render: unreadable master")))
        : Audio(clip, startMs, lengthMs, stop);

    /// <summary>A synthetic voice-like signal for a clip: syllable bumps under a tone, 48 kHz mono 16-bit,
    /// empty past its end. The renders never play it.</summary>
    public static Task<byte[]> Audio(string clip, long startMs, long lengthMs, CancellationToken stop)
    {
        var seed = clip.Aggregate(17, (h, c) => h * 31 + c);
        var random = new Random(seed);
        var bumps = Enumerable.Range(0, 9).Select(_ => (Center: random.NextDouble(), Width: 0.03 + random.NextDouble() * 0.06, Height: 0.3 + random.NextDouble() * 0.7)).ToList();
        var total = 3000.0;
        var samples = (int)(Math.Clamp(lengthMs, 0, 30_000) * 48);
        var bytes = new byte[samples * 2];
        for (var i = 0; i < samples; i++)
        {
            var t = (startMs * 48 + i) / 48_000.0;
            var x = t * 1000 / total;
            var envelope = 0.05 + bumps.Sum(b => b.Height * Math.Exp(-Math.Pow((x - b.Center) / b.Width, 2)));
            var value = (short)Math.Clamp(envelope * 12_000 * Math.Sin(2 * Math.PI * 180 * t) * (0.7 + 0.3 * Math.Sin(2 * Math.PI * 7 * t)), short.MinValue, short.MaxValue);
            bytes[i * 2] = (byte)value;
            bytes[i * 2 + 1] = (byte)(value >> 8);
        }
        return Task.FromResult(bytes);
    }
}
