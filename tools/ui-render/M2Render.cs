using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M2 «Large projects» (D248, D249), the Desktop's part, in Spanish and English: «Añadir fuente» with a folder of more than
/// 1.000 files (176 D), a folder of Clipper's library (177 A, the project's and the root's), a folder that is added (its count above
/// the track step); Proyectos with «⋯», its menu and the hovered row's bin (179 A with B); Fuentes with a folder of 640 files, folded
/// and unfolded, and the banner preparing and paused on every tab (178 B). The Host runs in this process with the S4 fakes: one file
/// holds at 35 % of its transcription, so the work stays «Preparando». It also checks the Library with 70.000 synthetic clips (its
/// table virtualizes, a filter is one Reset, a read since a revision is merged in place) and the Fuentes list's virtualization.
/// Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    const int BigFolderFiles = 1_204;
    const int FolderFiles = 640;

    public async Task<int> RunLargeProjectsAsync()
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
            var library = Path.Combine(_temp, "Biblioteca");
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, library));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            // Proyectos as 179 draws it: the newest first.
            var collinfurze = (await Client.CreateProjectAsync("Collinfurze", "game-communication")).Id;
            await Client.CreateProjectAsync("Escape from Tarkov", "squire-boy");
            await Client.CreateProjectAsync("Mandalorian", "game-communication");
            var rick = await Client.CreateProjectAsync("Rick and Mory", "game-communication");
            var rick3 = (await Client.CreateProjectAsync("Rick and Mory 3", "game-communication")).Id;

            await CheckLibraryAsync(collinfurze);

            // 176 D: more than 1.000 audio and video files; a small folder whose files bring two tracks; 177 A: the library.
            var big = Path.Combine(_temp, "Series", "Archivo de audio");
            Directory.CreateDirectory(big);
            var bytes = new byte[10_800];
            for (var i = 1; i <= BigFolderFiles; i++) await File.WriteAllBytesAsync(Path.Combine(big, $"S01E01_{i:0000}.ogg"), bytes);
            var tracks = Path.Combine(_temp, "Series", "Temporada 1");
            for (var i = 1; i <= 3; i++) fakes.File(tracks, $"S01E0{i} (eng+,spa~Castellano).mkv", $"t{i}", []);
            var clips = Path.Combine((await Client.ProjectAsync(rick.Id)).FolderPath, "clips");
            Directory.CreateDirectory(clips);

            // Fuentes: a folder of 640 files; the third holds at 35 % of its transcription, so the work keeps «Preparando».
            var folder = Path.Combine(_temp, "Series", "Archivo de audio corto");
            for (var i = 1; i <= FolderFiles; i++) fakes.File(folder, $"S01E01_{i:0000}.ogg", $"a{i:0000}", [], 60_000);
            fakes.Hold["a0003"] = 0.35;

            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(600);
                await ShootProjectsMenuAsync(language, rick3);
                await ShootFolderDialogAsync($"176D-carpeta-rechazada-{language}", rick3, big, ErrorCodes.SourceFolderTooLarge, BigFolderFiles);
                await ShootFolderDialogAsync($"177A-biblioteca-{language}", rick3, clips, ErrorCodes.SourceFolderInLibrary, null, "Rick and Mory");
                await ShootFolderDialogAsync($"177A-biblioteca-raiz-{language}", rick3, library, ErrorCodes.SourceFolderInLibrary, null);
                await ShootFolderDialogAsync($"176-carpeta-admitida-pistas-{language}", rick3, tracks, null, 3);
                await ShootDroppedFolderAsync(language, rick3, big, clips);
            }

            await Client.AddSourcesAsync(rick3, new SourceAddRequest(SourceKind.Folder, [folder], null));
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await ShootWorkAsync(language, rick3);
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

    // ------------------------------------------------------------------ 179 A with B: Proyectos

    async Task ShootProjectsMenuAsync(string language, Guid id)
    {
        _shell.ShowProjects();
        await Settle();
        var projects = _shell.Projects;
        var item = projects.Items.FirstOrDefault(i => i.Id == id);
        var list = Find<ListBox>(_host, l => AutomationProperties.GetAutomationId(l) == "ProjectList");
        if (item is null || list is null) { _problems.Add($"179 ({language}): no row for «Rick and Mory 3»"); return; }
        if (list.ItemContainerGenerator.ContainerFromItem(item) is not ListBoxItem row) { _problems.Add($"179 ({language}): the row is not laid out"); return; }
        var more = Find<Button>(row, b => AutomationProperties.GetAutomationId(b) == "ProjectRowMenu");
        var bin = Find<Button>(row, b => AutomationProperties.GetAutomationId(b) == "ProjectRowDelete");
        if (more is null || bin is null) { _problems.Add($"179 ({language}): no «⋯» or bin on the row"); return; }
        if (bin.Visibility != Visibility.Hidden) _problems.Add($"179B ({language}): the bin shows on a row the pointer is not on");
        if (more.ToolTip as string != Loc.Text("Projects.Row.More")) _problems.Add($"179A ({language}): «⋯» says «{more.ToolTip}»");
        Shot($"179A-fila-con-mas-{language}");

        // A click on «⋯» does not open the project: the row's own click leaves a button's clicks to it.
        more.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent, Source = more });
        await Settle(400);
        if (_shell.Page is not ProjectsViewModel) _problems.Add($"179A ({language}): a click on «⋯» opened the project");

        // 179 B: the hovered row's bin (the pointer cannot hover off screen: the bin is shown by hand for the picture).
        bin.Visibility = Visibility.Visible;
        await Settle(200);
        Shot($"179B-papelera-{language}");
        bin.ClearValue(UIElement.VisibilityProperty);

        // The menu, laid out on its own: a context menu takes no parent, and its popup is not drawn off screen (opening it would put a
        // window on the desktop).
        var menu = (ContextMenu)row.FindResource("ProjectMenu");
        menu.DataContext = item;
        menu.Tag = projects;
        menu.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        for (var pass = 0; pass < 3; pass++)
        {
            menu.ApplyTemplate();
            menu.Measure(new Size(340, double.PositiveInfinity));
            menu.Arrange(new Rect(menu.DesiredSize));
            await Settle(250);
        }
        var items = menu.Items.OfType<MenuItem>().ToList();
        var headers = items.Select(m => m.Header as string).ToList();
        var expected = new[] { Loc.Text("Projects.Menu.Open"), Loc.Text("Detail.Rename"), Loc.Text("Project.Menu.EditCover"), Loc.Text("Project.Menu.Duplicate"), Loc.Text("Project.Menu.OpenFolder"), Loc.Text("Project.Menu.Delete") };
        if (!headers.SequenceEqual(expected)) _problems.Add($"179A ({language}): the menu reads «{string.Join(" | ", headers)}»");
        if (items.Count == 6 && (items[0].InputGestureText != Loc.Text("Projects.Menu.EnterKey") || items[5].InputGestureText != Loc.Text("Projects.Menu.DeleteKey")))
            _problems.Add($"179A ({language}): the keys read «{items[0].InputGestureText}» and «{items[5].InputGestureText}»");
        if (items.Any(m => m.Command is null || !m.Command.CanExecute(m.CommandParameter))) _problems.Add($"179A ({language}): a menu item cannot run");
        if (items.Count == 6 && !ReferenceEquals(items[5].Command, projects.DeleteCommand)) _problems.Add($"179A ({language}): «Eliminar proyecto…» is not the delete confirmation");
        if (menu.ActualWidth > 0) Shot($"179A-menu-{language}", menu);
        else _problems.Add($"179A ({language}): the menu was not laid out");
    }

    // ------------------------------------------------------------------ 176 D, 177 A: «Añadir fuente» with a folder

    async Task ShootFolderDialogAsync(string name, Guid project, string folder, string? problem, int? files, string? owner = null)
    {
        _shell.ShowProjects();
        var dialog = new AddSourceDialog(_shell, new Dialogs(), project, null);
        var content = (FrameworkElement)dialog.Content;
        dialog.Content = null;
        var holder = new Border { Width = dialog.Width, Child = content, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)) };
        holder.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        using var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-dialog") { Width = (int)dialog.Width, Height = 1000, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = holder,
            SizeToContent = SizeToContent.Height,
        };
        dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, dialog));
        await Settle(300);
        await dialog.ChooseFolderAsync(folder);
        await Settle(1200);
        T? Named<T>(string id) where T : DependencyObject => Find<T>(holder, e => AutomationProperties.GetAutomationId(e) == id);
        var refused = Named<Border>("AddFolderRefused");
        var count = Named<TextBlock>("AddFolderCount");
        var choose = Named<Button>("AddSourceChooseOther");
        var add = Named<Button>("AddSourceConfirm");
        var countText = count is null ? "" : new TextRange(count.ContentStart, count.ContentEnd).Text;
        if (problem is not null)
        {
            if (refused?.Visibility != Visibility.Visible) _problems.Add($"{name}: no red block");
            if (choose?.Visibility != Visibility.Visible || add?.Visibility == Visibility.Visible) _problems.Add($"{name}: the buttons are not «Cancelar» and «Elegir otra carpeta…»");
            var title = Named<TextBlock>("AddFolderRefusedTitle")?.Text;
            var text = Named<TextBlock>("AddFolderRefusedText")?.Text ?? "";
            if (title != Loc.Text($"Error.{problem}.Title")) _problems.Add($"{name}: the title reads «{title}»");
            var wanted = owner is not null ? Loc.Format("Sources.Add.InLibrary.Project", ("name", owner)) : Loc.Text($"Error.{problem}.Help");
            if (text != wanted) _problems.Add($"{name}: the text reads «{text}»");
        }
        else
        {
            if (refused?.Visibility == Visibility.Visible) _problems.Add($"{name}: a folder that may be added was refused");
            if (add?.Visibility != Visibility.Visible || choose?.Visibility == Visibility.Visible) _problems.Add($"{name}: «Añadir fuente» is not offered");
        }
        var countShown = count is not null && Find<Border>(holder, b => b.Name == "CountLine") is { Visibility: Visibility.Visible };
        if (files is { } n)
        {
            var number = n.ToString("N0", Loc.Instance.Culture);
            if (!countShown || !countText.StartsWith(number, StringComparison.Ordinal)) _problems.Add($"{name}: the count reads «{countText}»");
        }
        else if (countShown) _problems.Add($"{name}: a folder of the library shows a count «{countText}»");
        Shot(name, holder);
        holder.Child = null;
    }

    /// <summary>A folder dropped on Fuentes is counted first too: a refused one says why above the table, and nothing is added.</summary>
    async Task ShootDroppedFolderAsync(string language, Guid id, string big, string clips)
    {
        var project = await ProjectTabAsync(id, p => p.IsSourcesTab = true);
        await project.Sources.DropAsync([big]);
        await Settle(400);
        var tooLarge = Loc.Text("Error.source.folder_too_large.Title") + ". " + Loc.Text("Error.source.folder_too_large.Help");
        if (project.Sources.Error != tooLarge) _problems.Add($"176D ({language}): a dropped big folder says «{project.Sources.Error}»");
        Shot($"176D-soltada-en-la-pagina-{language}");
        await project.Sources.DropAsync([clips]);
        await Settle(400);
        var inLibrary = Loc.Text("Error.source.folder_in_library.Title") + ". " + Loc.Format("Sources.Add.InLibrary.Project", ("name", "Rick and Mory"));
        if (project.Sources.Error != inLibrary) _problems.Add($"177A ({language}): a dropped library folder says «{project.Sources.Error}»");
        if ((await Client.SourcesAsync(id)).Sources.Count != 0) _problems.Add($"176D ({language}): a refused folder was added");
        project.Sources.DismissErrorCommand.Execute(null);
        _shell.ShowProjects();
        await Settle(400);
    }

    // ------------------------------------------------------------------ 178 B: the banner, and Fuentes with a big folder

    async Task ShootWorkAsync(string language, Guid id)
    {
        // A project opened afresh: the folder of 640 files is folded and has no file rows yet.
        _shell.ShowProjects();
        await Settle(400);
        var project = await ProjectTabAsync(id, p => p.IsSourcesTab = true);
        await project.Sources.RefreshAsync();
        await project.Extraction.RefreshAsync();
        await Settle(1500);
        var row = project.Sources.Rows.FirstOrDefault(r => r.IsFolder);
        if (row is null) { _problems.Add($"178 ({language}): no folder in Fuentes"); return; }
        if (row.IsExpanded || row.Files.Count != 0) _problems.Add($"178 ({language}): the folder of {FolderFiles} files opened unfolded ({row.Files.Count} file rows)");
        var extraction = project.Extraction;
        if (!extraction.ShowsWork || !extraction.ShowWorkPause || extraction.ShowRename || extraction.ShowWorkResume)
            _problems.Add($"178B ({language}): the banner does not show the work (busy {extraction.Data?.SourcesBusy}, paused {extraction.Data?.WorkPaused})");
        var total = FolderFiles.ToString("N0", Loc.Instance.Culture);
        if (!extraction.WorkPillText.EndsWith(total, StringComparison.Ordinal)) _problems.Add($"178B ({language}): the pill reads «{extraction.WorkPillText}»");
        Shot($"178B-preparando-plegada-{language}");

        // Unfolded: the files the filter shows, in a list that lays out only the rows in sight.
        row.IsExpanded = true;
        await Settle(800);
        CheckFileList(language, row, "unfolded");
        Shot($"178B-preparando-desplegada-{language}");

        // «Pausar» in the banner.
        extraction.PauseCommand.Execute(null);
        await Settle(1500);
        await project.Sources.RefreshAsync();
        await Settle(600);
        if (!extraction.WorkPaused || !extraction.ShowWorkResume || extraction.ShowWorkPause) _problems.Add($"178B ({language}): «Pausar» did not pause the work");
        if (!row.FolderPaused || row.FolderStateKind != PillKind.Warn) _problems.Add($"178B ({language}): the folder reads «{row.FolderStateText}»");
        if (!row.Files.Any(f => f.IsPaused && f.StateText == Loc.Text("Sources.Item.Paused"))) _problems.Add($"178B ({language}): no file says «En pausa»");
        Shot($"178B-en-pausa-desplegada-{language}");
        row.IsExpanded = false;
        await Settle(400);
        Shot($"178B-en-pausa-plegada-{language}");
        project.IsVoicesTab = true;
        await Settle(800);
        if (!extraction.ShowsWork) _problems.Add($"178B ({language}): the banner left the work on another tab");
        Shot($"178B-en-pausa-voces-{language}");

        // «Reanudar».
        extraction.ResumeCommand.Execute(null);
        await Settle(1500);
        if (extraction.WorkPaused || !extraction.ShowWorkPause) _problems.Add($"178B ({language}): «Reanudar» did not resume the work");
        Shot($"178B-reanudada-voces-{language}");
        project.IsSourcesTab = true;
        await Settle(600);
    }

    void CheckFileList(string language, SourceRow row, string when)
    {
        var lists = new List<ItemsControl>();
        Collect(_host, lists);
        var list = lists.FirstOrDefault(l => ReferenceEquals(l.ItemsSource, row.ShownFiles));
        var panel = list is null ? null : Find<VirtualizingStackPanel>(list, _ => true);
        if (list is null || panel is null) { _problems.Add($"178 ({language}): no file list ({when})"); return; }
        if (row.ShownFiles.Count != FolderFiles) _problems.Add($"178 ({language}): {row.ShownFiles.Count} files shown ({when})");
        if (panel.Children.Count == 0 || panel.Children.Count > 80) _problems.Add($"178 ({language}): the file list laid out {panel.Children.Count} rows of {row.ShownFiles.Count} ({when})");
        Console.WriteLine($"fuentes ({language}, {when}): {panel.Children.Count} rows laid out of {row.ShownFiles.Count}, list {list.ActualHeight:0} px high");
    }

    static void Collect(DependencyObject root, List<ItemsControl> found)
    {
        if (root is ItemsControl control) found.Add(control);
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) Collect(VisualTreeHelper.GetChild(root, i), found);
    }

    // ------------------------------------------------------------------ the Library with 70.000 clips

    async Task CheckLibraryAsync(Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        // Synthetic audio, so the chosen clip's waveform never asks the Host for a clip it does not have.
        library.AudioSource = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        library.CopyAudio = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        var voice = Guid.NewGuid();
        var items = Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToArray();
        ClipDto Real(int i, ClipState? state = null) => new($"clip-{i:000000}", items[i % 100], $"S01E{i % 100:00}", "Temporada 1", ClipKind.Speech, 1000L * i, 1000L * i + 1500,
            $"Frase número {i}", null, voice, "Rick", false, "greeting", "Saludo", null, state ?? (i % 3 == 0 ? ClipState.Pending : ClipState.Published),
            i % 3 == 0 ? [ClipReasons.Voice] : [], "Qwen", true, 1500, DateTimeOffset.UnixEpoch);
        ClipDto Composed(int i) => Real(1_000_000 + i) with { Id = $"composed-{i:000}", ItemId = Guid.Empty, Composed = true, State = ClipState.Pending, Reasons = [] };
        var clips = Enumerable.Range(0, 69_500).Select(i => Real(i)).Concat(Enumerable.Range(0, 500).Select(Composed)).ToList();
        ClipLibraryDto Library(IReadOnlyList<ClipDto> all, long revision) => new(id, all.Count(c => c.State != ClipState.Rejected), all.Count(c => c.State == ClipState.Published),
            all.Count(c => c.State == ClipState.Pending), all, [new ClipOptionDto(voice.ToString("D"), "Rick", all.Count)], [new ClipOptionDto("greeting", "Saludo", all.Count)],
            Composed: 500, Revision: revision, CategoryChoices: [new ClipCategoryChoiceDto("greeting", "Saludo", "speech")]);

        var watch = Stopwatch.StartNew();
        library.Apply(Library(clips, 1000));
        var first = watch.ElapsedMilliseconds;
        await Settle(800);
        var table = Find<ListBox>(_host, l => AutomationProperties.GetAutomationId(l) == "LibraryClips");
        var panel = table is null ? null : Find<VirtualizingStackPanel>(table, _ => true);
        if (library.Rows.Count != clips.Count) _problems.Add($"library: {library.Rows.Count} rows of {clips.Count}");
        if (panel is null || panel.Children.Count == 0 || panel.Children.Count > 60) _problems.Add($"library: the table laid out {panel?.Children.Count} rows of {library.Rows.Count}");
        Console.WriteLine($"library: first Apply of {clips.Count} clips {first} ms, {panel?.Children.Count} rows laid out");

        // The chosen clip and the scroll position, then a read since the revision merged in place.
        library.Selected = library.Rows[2000];
        await Settle(400);
        var scroll = table is null ? null : Find<ScrollViewer>(table, _ => true);
        scroll?.ScrollToVerticalOffset(60_000);
        await Settle(400);
        var offset = scroll?.VerticalOffset ?? 0;
        var chosen = library.Selected;

        var changed = items[7];
        var fresh = new List<ClipDto>
        {
            Real(2_000_001) with { Id = "clip-new-1", ItemId = changed },
            Real(2_000_002) with { Id = "clip-new-2", ItemId = changed },
        };
        fresh.AddRange(clips.Where(c => !c.Composed && c.ItemId == changed && c.Id != "clip-000007"));
        fresh.Add(Real(11, ClipState.Rejected));
        fresh.AddRange(clips.Where(c => c.Composed && c.Id != "composed-005"));
        fresh.Add(Composed(999) with { Id = "composed-new" });
        // The answer's counters are the whole Library's, as the Engine gives them.
        var after = fresh.Take(2).Concat(clips.Where(c => c.Id is not ("clip-000007" or "clip-000010" or "composed-005"))
            .Select(c => c.Id == "clip-000011" ? fresh.First(f => f.Id == "clip-000011") : c)).Append(fresh[^1]).ToList();
        var answer = Library(after, 1005) with
        {
            Clips = fresh, Partial = true, ChangedItems = [changed], ChangedClips = ["clip-000010", "clip-000011"], ChangedComposed = true,
        };
        var merge = typeof(LibraryViewModel).GetMethod("MergedSince", BindingFlags.NonPublic | BindingFlags.Instance)!;
        watch.Restart();
        var merged = (ClipLibraryDto)merge.Invoke(library, [answer])!;
        var mergeMs = watch.ElapsedMilliseconds;
        var ids = merged.Clips.Select(c => c.Id).ToList();
        var expected = new List<string> { "clip-new-1", "clip-new-2" };
        expected.AddRange(clips.Where(c => c.Id is not ("clip-000007" or "clip-000010" or "composed-005")).Select(c => c.Id));
        expected.Add("composed-new");
        if (!ids.SequenceEqual(expected)) _problems.Add($"library: the merged read is {ids.Count} clips, first {string.Join(",", ids.Take(3))}, last {ids[^1]}");
        if (merged.Partial || merged.Clips.First(c => c.Id == "clip-000011").State != ClipState.Rejected) _problems.Add("library: the merged read lost a change");
        watch.Restart();
        library.Apply(merged);
        var applyMs = watch.ElapsedMilliseconds;
        await Settle(600);
        if (!ReferenceEquals(library.Selected, chosen) || table?.SelectedItem != chosen) _problems.Add("library: the chosen clip changed after a merged read");
        Console.WriteLine($"library: merge {mergeMs} ms, Apply {applyMs} ms; scroll {offset:0} -> {scroll?.VerticalOffset:0}");

        // A filter that changes most rows is one Reset; the chosen clip stays chosen when it is still listed.
        var resets = 0;
        var other = 0;
        library.Rows.CollectionChanged += Count;
        watch.Restart();
        library.IsPublished = true;
        var filterMs = watch.ElapsedMilliseconds;
        await Settle(400);
        library.IsAll = true;
        await Settle(400);
        library.Rows.CollectionChanged -= Count;
        if (resets != 2 || other != 0) _problems.Add($"library: two filter changes gave {resets} resets and {other} other notices");
        if (!ReferenceEquals(library.Selected, chosen) || table?.SelectedItem != chosen) _problems.Add("library: the chosen clip changed after a Reset of the rows");
        Console.WriteLine($"library: filter change {filterMs} ms, {resets} resets; scroll after them {scroll?.VerticalOffset:0}");
        Shot("62-biblioteca-70000");
        project.IsSummaryTab = true;
        _shell.ShowProjects();
        await Settle(400);

        void Count(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset) resets++;
            else other++;
        }
    }
}
