using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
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

/// <summary>The vertical-screen audit: every main page and project tab, with S4's sources and voices, S5's extraction and M4's
/// Library, laid out at decreasing widths. For each page it finds the narrowest window in which nothing is cut (an element laid
/// out narrower than it needs, so WPF clips it) and lists what is cut and how many texts end in «…» at the current minimum
/// (1180) and at a vertical monitor's width. It shoots each page at 1600 × 900, 1180 × 1900 and 870 × 1900, with the assistant
/// closed and open. Nothing is changed in the Desktop: below 1180 the window cannot go today, so those shots show what the
/// layout would do if it could.</summary>
sealed partial class Renderer
{
    static readonly int[] Shots = [1600, 1180, 870];

    public async Task<int> RunNarrowAsync(IReadOnlyList<string> languages, bool shellOnly = false)
    {
        Directory.CreateDirectory(output);
        // The Desktop's preferences («Colocación», the divider) go to a folder of this run, never to the installed Clipper's.
        if (Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA") is not { Length: > 0 })
            Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA", Path.Combine(_temp, "desktop-data"));
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var fakes = new VoiceFakes();
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = fakes.Options(data) });
        await host.StartAsync();
        var report = new StringBuilder();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });

            var originals = Path.Combine(_temp, "Originales");
            var mandalorian = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            await Client.CreateProjectAsync("Escape from Tarkov", "squire-boy");
            await Client.CreateProjectAsync("Collinfurze", "game-communication");
            var season = Path.Combine(originals, Season);
            fakes.File(season, "S01E01.mkv", "e01", VoiceFakes.Script(70, 8, ("Mando", 3), ("Greef Karga", 2), ("Kuiil", 1)));
            fakes.File(season, "S01E02.mkv", "e02", VoiceFakes.Script(70, 8, ("Mando", 4), ("Kuiil", 1)));
            fakes.File(season, "S01E03.mkv", "e03", VoiceFakes.Script(70, 8, ("Mando", 2), ("Greef Karga", 2), ("Cara Dune", 1)));
            fakes.File(season, "S01E04.mkv", "e04", VoiceFakes.Script(70, 8, ("Mando", 2), ("Cara Dune", 1), ("Stranger", 2)));
            var behind = fakes.File(originals, "Detrás de las cámaras.mkv", "behind", VoiceFakes.Script(40, 8, ("Mando", 1), ("Cara Dune", 1)));
            await Client.OpenProjectAsync(mandalorian);
            await Client.AddSourcesAsync(mandalorian, new SourceAddRequest(SourceKind.Folder, [season], null));
            await Client.AddSourcesAsync(mandalorian, new SourceAddRequest(SourceKind.File, [behind], null));
            await WaitItemsAsync(mandalorian, "Mandalorian", items => items.Count(i => i.Preparation == PreparationState.Prepared) >= 5);
            await ConfirmMandalorianAsync(mandalorian);

            foreach (var language in languages)
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(1200);
                await CheckShellAsync(language, mandalorian);
                await CheckLibraryAsync(language, mandalorian);
                await CheckVoicesAsync(language, mandalorian);
                await CheckExportAsync(language, mandalorian);
                await CheckPagesAsync(language, mandalorian);
                await CheckLicensesAsync(language);
                if (shellOnly) continue;
                report.AppendLine($"## {language}");
                report.AppendLine();
                report.AppendLine("| Page | Narrowest window with nothing cut | Cut at 1180 | «…» at 1180 | Cut at 870 | «…» at 870 |");
                report.AppendLine("| --- | --- | --- | --- | --- | --- |");
                var details = new StringBuilder();
                foreach (var (name, open) in Pages(mandalorian, language))
                {
                    await open();
                    await MeasureAsync($"{name}-{language}", name, report, details, assistantOpen: false);
                }
                // The assistant, open, over the Library: beside the page where there is room, over it where there is not.
                await LibraryAsync(mandalorian, language);
                _shell.Assistant.IsOpen = true;
                await Settle(900);
                await MeasureAsync($"asistente-biblioteca-{language}", "assistant open · library", report, details, assistantOpen: true);
                _shell.Assistant.IsOpen = false;
                await Settle(400);
                report.AppendLine();
                report.Append(details);
                report.AppendLine();
            }
        }
        finally
        {
            (_host.Width, _host.Height) = (1600, 900);
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        File.WriteAllText(Path.Combine(output, "narrow.md"), report.ToString());
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(report);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    IEnumerable<(string Name, Func<Task> Open)> Pages(Guid project, string language)
    {
        yield return ("categorias", async () => { _shell.ShowCategories(); await Settle(); });
        yield return ("proyectos", async () => { _shell.ShowProjects(); await Settle(); });
        yield return ("modelos", async () => { _shell.ShowModels(); await Settle(); });
        yield return ("exportacion-perfiles", async () => { _shell.ShowExports(); await Settle(); });
        yield return ("ajustes", async () => { _shell.ShowSettings(); await Settle(); });
        yield return ("p-resumen", async () => { await ProjectTabAsync(project, p => p.IsSummaryTab = true); });
        yield return ("p-fuentes", async () => { await ProjectTabAsync(project, p => p.IsSourcesTab = true); });
        yield return ("p-voces", async () => { await ProjectTabAsync(project, p => p.IsVoicesTab = true); });
        yield return ("p-extraccion", async () =>
        {
            var p = await ProjectTabAsync(project, p => p.IsExtractionTab = true);
            p.Extraction.Apply(S5Data.Running(project));
            await Settle(500);
        });
        yield return ("p-biblioteca", () => LibraryAsync(project, language));
        yield return ("p-compositor", async () => { await ProjectTabAsync(project, p => p.IsComposerTab = true); });
        yield return ("p-exportacion", async () => { await ProjectTabAsync(project, p => p.IsExportTab = true); });
        yield return ("p-ajustes", async () => { await ProjectTabAsync(project, p => p.IsSettingsTab = true); });
    }

    async Task LibraryAsync(Guid project, string language)
    {
        var p = await ProjectTabAsync(project, p => p.IsLibraryTab = true);
        var library = p.Library;
        library.AudioSource = S5Data.AudioOrFailure;
        library.CopyAudio = (item, start, length, stop) => S5Data.Audio(item.ToString("N"), start, length, stop);
        library.LevelSource = (_, _) => Task.FromResult(new ClipLevelDto(true, 21.3));
        library.Apply(await GridLibraryAsync(project, language));
        await Settle(400);
        library.Selected = library.Rows.First(r => r.Dto is { State: ClipState.Pending, Kind: ClipKind.Speech });
        await Settle(700);
    }

    async Task MeasureAsync(string shot, string page, StringBuilder table, StringBuilder details, bool assistantOpen)
    {
        // What is already cut at 1600 (a search's hint, an icon by two pixels) is listed apart; the narrowest width is the first
        // one, from 1600 down in steps of 10 in a tall window so height cuts nothing, where something else is cut.
        (_host.Width, _host.Height) = (1600, 1300);
        await Settle(400);
        _host.UpdateLayout();
        var already = Cut(_host);
        var known = already.Select(Kind).ToHashSet();
        var narrowest = 0;
        List<string>? first = null;
        for (var width = 1600; width >= 500; width -= 10)
        {
            (_host.Width, _host.Height) = (width, 1300);
            await Settle(width % 100 == 0 ? 250 : 120);
            _host.UpdateLayout();
            var cut = Cut(_host).Where(c => !known.Contains(Kind(c))).ToList();
            if (cut.Count > 0) { first = cut; break; }
            narrowest = width;
        }
        string Width(int w) => w == 0 ? "over 1600" : w <= 500 ? "500 or less" : w.ToString(CultureInfo.InvariantCulture);
        var at = new Dictionary<int, (List<string> Cut, List<string> Ellipsis)>();
        foreach (var width in Shots)
        {
            (_host.Width, _host.Height) = (width, width == 1600 ? 900 : 1900);
            await Settle(500);
            _host.UpdateLayout();
            at[width] = (Cut(_host), Trimmed(_host));
            Shot($"{shot}-{width}");
        }
        (_host.Width, _host.Height) = (1600, 900);
        await Settle(300);
        table.AppendLine($"| {page} | {Width(narrowest)} | {at[1180].Cut.Count} | {at[1180].Ellipsis.Count} | {at[870].Cut.Count} | {at[870].Ellipsis.Count} |");
        details.AppendLine($"### {page}");
        details.AppendLine();
        if (already.Count > 0) details.AppendLine($"- already cut at 1600: {string.Join("; ", already.Take(4))}");
        if (first is not null) details.AppendLine($"- first cut below {Width(narrowest)}: {string.Join("; ", first.Take(6))}");
        foreach (var width in new[] { 1180, 870 })
        {
            if (at[width].Cut.Count > 0) details.AppendLine($"- cut at {width}: {string.Join("; ", at[width].Cut.Take(8))}");
            if (at[width].Ellipsis.Count > 0) details.AppendLine($"- «…» at {width}: {string.Join("; ", at[width].Ellipsis.Take(8))}");
        }
        if (assistantOpen) details.AppendLine($"- the assistant at 1180 and 870 opens over the page: {_shell.Assistant.IsOver}");
        details.AppendLine();
    }

    // ------------------------------------------------------------------ V1: the window and the shell (242)

    /// <summary>V1's checks (D284): at each size the sidebar has its step, its names are in tooltips under 1150, the
    /// footer keeps its status only under 1000, nothing of the sidebar, the project's header or its tabs is cut, the tabs that do not fit
    /// are in «Más» (which says the chosen tab's name when it holds it), and the assistant goes over a page that would keep less than its
    /// minimum.</summary>
    async Task CheckShellAsync(string language, Guid project)
    {
        string[] names = ["Categories", "Projects", "Models", "Exports", "Settings"];
        // The sidebar and the assistant turn on with the first page shown.
        _shell.ShowProjects();
        await Settle();
        if (!_shell.NavigationEnabled || !_shell.Assistant.IsAvailable) _problems.Add($"V1 ({language}): the navigation or the assistant is off");
        var body = Find<Grid>(_host, g => g.Name == "Body")!;
        foreach (var (width, height) in new[] { (1600, 900), (1280, 900), (1080, 2512), (800, 900), (720, 600) })
        {
            var where = $"V1 {width} × {height} ({language})";
            (_host.Width, _host.Height) = (width, height);
            await ProjectTabAsync(project, p => p.IsSettingsTab = true);
            await Settle(600);
            _host.UpdateLayout();
            var side = body.ColumnDefinitions[0].ActualWidth;
            var step = WindowSteps.SidebarWidth(body.ActualWidth);
            if (Math.Abs(side - step) > 0.5) _problems.Add($"{where}: the sidebar is {side:0}, not {step:0}");
            var compact = WindowSteps.IsCompact(body.ActualWidth);
            foreach (var name in names)
            {
                var button = Find<Button>(_host, b => AutomationProperties.GetAutomationId(b) == "Nav" + name);
                var label = button is null ? null : Find<TextBlock>(button, t => t.Text == Loc.Text("Nav." + name));
                if (button is null || label is null) { _problems.Add($"{where}: no «{name}» in the sidebar"); continue; }
                if (label.IsVisible == compact) _problems.Add($"{where}: «{label.Text}» is {(compact ? "shown in the bar of icons" : "hidden beside its icon")}");
                // Modelos' tooltip says the download's progress while there is one.
                var expected = name == "Models" ? _shell.ModelsNavTooltip : Loc.Text("Nav." + name);
                if (button.ToolTip as string != expected) _problems.Add($"{where}: «{name}» has the tooltip «{button.ToolTip}»");
            }
            var tip = Find<TextBlock>(_host, t => t.Text == Loc.Text("Footer.Tip"));
            if (tip is null || tip.IsVisible != WindowSteps.ShowsTip(body.ActualWidth)) _problems.Add($"{where}: the footer's tip is {(tip?.IsVisible == true ? "shown" : "hidden")}");
            foreach (var part in new[] { "SidebarFrame", "Hero", "TabsFrame" })
                if (Find<FrameworkElement>(_host, e => e.Name == part) is { } element && Cut(element) is { Count: > 0 } cut)
                    _problems.Add($"{where}: {part} is cut: {string.Join("; ", cut.Take(4))}");
            // Every tab is shown or in «Más»; the chosen one, «Ajustes del proyecto», is the last, so «Más» says its name when it holds it.
            var frame = Find<FrameworkElement>(_host, e => e.Name == "TabsFrame")!;
            var tabs = FindAll<RadioButton>(frame, r => r.GroupName == "ProjectTabs");
            var more = Find<RadioButton>(frame, r => AutomationProperties.GetAutomationId(r) == "ProjectTabMore")!;
            var hidden = tabs.Count(t => t.Visibility != Visibility.Visible);
            if (tabs.Count != 8) _problems.Add($"{where}: {tabs.Count} tabs");
            if ((hidden > 0) != (more.Visibility == Visibility.Visible)) _problems.Add($"{where}: {hidden} tabs hidden, «Más» {(more.IsVisible ? "shown" : "hidden")}");
            if (hidden > 0 && (more.IsChecked != true || !(more.Content as string ?? "").StartsWith(Loc.Text("Project.Tab.Settings"), StringComparison.Ordinal)))
                _problems.Add($"{where}: «Más» holds the chosen tab and reads «{more.Content}»");
            if (width >= 1400 && hidden > 0) _problems.Add($"{where}: {hidden} tabs in «Más» in a wide window");
            Shot($"v1-shell-{width}x{height}-{language}");
        }
        // The assistant beside a page while the page keeps its minimum: the Library needs more than the 1000 of the others.
        (_host.Width, _host.Height) = (1600, 900);
        await ProjectTabAsync(project, p => p.IsVoicesTab = true);
        _shell.Assistant.IsOpen = true;
        await Settle(600);
        if (_shell.Assistant.IsOver) _problems.Add($"V1 ({language}): at 1600 the assistant goes over Voces");
        await ProjectTabAsync(project, p => p.IsLibraryTab = true);
        await Settle(400);
        if (!_shell.Assistant.IsOver) _problems.Add($"V1 ({language}): at 1600 the assistant sits beside the Library and cuts it");
        _shell.Assistant.IsOpen = false;
        await Settle(400);
    }

    // ------------------------------------------------------------------ V2: the Library (240 A with B) and «Colocación» (244 B)

    async Task CheckLibraryAsync(string language, Guid project)
    {
        var arrangement = PanelArrangement.Library;
        arrangement.Place = PanelPlace.Window;
        arrangement.SecondFirst = false;
        foreach (var (width, height, expected) in new[] { (1600, 900, PanelLayout.Beside), (1080, 2512, PanelLayout.Stacked), (1280, 900, PanelLayout.OneAtATime),
                                                          (800, 900, PanelLayout.OneAtATime), (720, 600, PanelLayout.OneAtATime) })
        {
            var where = $"V2 Library {width} × {height} ({language})";
            (_host.Width, _host.Height) = (width, height);
            await LibraryAsync(project, language);
            _host.UpdateLayout();
            var view = Find<LibraryView>(_host, _ => true)!;
            if (view.Layout != expected) _problems.Add($"{where}: {view.Layout}, not {expected}");
            var table = Find<FrameworkElement>(view, e => e.Name == "TablePanel")!;
            var editor = Find<FrameworkElement>(view, e => e.Name == "EditorSide")!;
            var narrowFilters = Find<FrameworkElement>(view, e => e.Name == "Filters")!.ActualWidth < 1000;
            var character = Find<ComboBox>(view, c => AutomationProperties.GetAutomationId(c) == "LibraryCharacter")!;
            if ((Grid.GetRow(character) == 1) != narrowFilters) _problems.Add($"{where}: the filters are in {(narrowFilters ? "one row" : "two rows")}");
            CutIn(view, where);
            LowWindow(where, height <= 600);
            // The list shows rows: in a low window the project's page scrolls and the Library keeps the least it is used at.
            var rows = Find<ListBox>(view, l => l.Name == "ClipList")!;
            if (table.IsVisible && rows.ActualHeight < 120) _problems.Add($"{where}: the list is {rows.ActualHeight:0} high");
            Shot($"v2-library-{width}x{height}-{language}");
            if (expected != PanelLayout.OneAtATime)
            {
                if (!table.IsVisible || !editor.IsVisible) _problems.Add($"{where}: the table or the editor is hidden");
                continue;
            }
            // 240 B: the list, then a clip in the whole page with its way back and its neighbours.
            if (!table.IsVisible || editor.IsVisible) _problems.Add($"{where}: the list is not alone");
            var library = ((ProjectViewModel)_shell.Page!).Library;
            var chosen = library.Selected;
            view.OpenChosen();
            await Settle(500);
            _host.UpdateLayout();
            if (table.IsVisible || !editor.IsVisible || Find<FrameworkElement>(view, e => e.Name == "DeckBar") is not { IsVisible: true })
                _problems.Add($"{where}: the clip does not open in the whole page");
            var at = library.Rows.IndexOf(chosen!);
            if (Find<TextBlock>(view, t => t.Name == "DeckWhere")?.Text != Loc.Format("Clips.Deck.Where", ("n", (at + 1).ToString("N0", Loc.Instance.Culture)), ("count", library.Rows.Count.ToString("N0", Loc.Instance.Culture))))
                _problems.Add($"{where}: the bar says «{Find<TextBlock>(view, t => t.Name == "DeckWhere")?.Text}»");
            CutIn(view, where + " (clip)");
            Shot($"v2-library-{width}x{height}-clip-{language}");
            Click(view, "LibraryDeckNext");
            await Settle(400);
            if (at + 1 < library.Rows.Count && !ReferenceEquals(library.Selected, library.Rows[at + 1])) _problems.Add($"{where}: «Siguiente» does not choose the next clip");
            Click(view, "LibraryDeckBack");
            await Settle(400);
            if (!table.IsVisible || editor.IsVisible) _problems.Add($"{where}: «Volver a la lista» does not show the list");
        }
        // «Colocación»: one above the other in a wide window, the clip first; side by side where it does not fit stays one above the other.
        (_host.Width, _host.Height) = (1600, 900);
        await LibraryAsync(project, language);
        var shown = Find<LibraryView>(_host, _ => true)!;
        arrangement.Place = PanelPlace.Stacked;
        arrangement.SecondFirst = true;
        await Settle(500);
        var side = Find<FrameworkElement>(shown, e => e.Name == "EditorSide")!;
        if (shown.Layout != PanelLayout.Stacked || Grid.GetRow(side) != 0) _problems.Add($"V2 Library ({language}): «Una encima de otra» with the clip first is {shown.Layout}, the editor in row {Grid.GetRow(side)}");
        Shot($"v2-library-1600x900-stacked-clip-first-{language}");
        arrangement.Place = PanelPlace.Beside;
        (_host.Width, _host.Height) = (1080, 2512);
        await Settle(600);
        if (shown.Layout != PanelLayout.Stacked) _problems.Add($"V2 Library ({language}): «Una al lado de otra» where it does not fit is {shown.Layout}");
        arrangement.Place = PanelPlace.Window;
        arrangement.SecondFirst = false;
        (_host.Width, _host.Height) = (1600, 900);
        await Settle(400);
    }

    // ------------------------------------------------------------------ V2: Voces (244 B)

    // ------------------------------------------------------------------ V3: every other page, the first start (243, 246)

    static readonly (int Width, int Height)[] V3Sizes = [(1080, 2512), (1280, 900), (800, 900), (720, 600)];

    /// <summary>V3's check: every other page, project tab and state at 1080 × 2512, 1280 × 900, 800 × 900 and 720 × 600, with nothing cut
    /// that is not already cut at 1600 (a search's hint, an icon by two pixels).</summary>
    async Task CheckPagesAsync(string language, Guid project)
    {
        foreach (var (name, open, leave) in V3Pages(project))
        {
            (_host.Width, _host.Height) = (1600, 1300);
            await open();
            await Settle(500);
            _host.UpdateLayout();
            var known = Cut(_host).Select(Kind).ToHashSet();
            foreach (var (width, height) in V3Sizes)
            {
                (_host.Width, _host.Height) = (width, height);
                await Settle(450);
                _host.UpdateLayout();
                var cut = Cut(_host).Where(c => !known.Contains(Kind(c)) && !c.Contains("LibrarySearch", StringComparison.Ordinal)).ToList();
                if (cut.Count > 0) _problems.Add($"V3 {name} {width} × {height} ({language}): cut: {string.Join("; ", cut.Take(6))}");
                Shot($"v3-{name}-{width}x{height}-{language}");
            }
            (_host.Width, _host.Height) = (1600, 900);
            if (leave is not null) await leave();
            await Settle(300);
        }
    }

    /// <summary>V3 (247): the licences, the one dialog wider than a monitor turned upright, drawn at that monitor's width less the dialogs'
    /// margin: its two lists one above the other and nothing cut.</summary>
    async Task CheckLicensesAsync(string language)
    {
        var window = new LicensesWindow(await Client.LicensesAsync());
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        const double width = 1080 - 48, height = 720;
        var holder = new Border { Width = width, Height = height, Child = content, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)) };
        holder.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        using var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-dialog")
            { Width = (int)width, Height = (int)height, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup }) { RootVisual = holder };
        window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, window));
        await Settle(700);
        holder.UpdateLayout();
        var where = $"V3 licencias {width} × {height} ({language})";
        if (Find<PanelSplit>(holder, e => e.Name == "ListView") is not { Layout: PanelLayout.Stacked }) _problems.Add($"{where}: the two lists are not one above the other");
        if (Cut(holder) is { Count: > 0 } cut) _problems.Add($"{where}: cut: {string.Join("; ", cut.Take(6))}");
        Shot($"v3-licencias-{language}", holder);
        holder.Child = null;
    }

    IEnumerable<(string Name, Func<Task> Open, Func<Task>? Leave)> V3Pages(Guid project)
    {
        yield return ("categorias", async () => { _shell.ShowCategories(); await Settle(); }, null);
        yield return ("proyectos", async () => { _shell.ShowProjects(); await Settle(); }, null);
        yield return ("modelos", async () => { _shell.ShowModels(); await Settle(); }, null);
        yield return ("perfiles", async () => { _shell.ShowExports(); await Settle(); }, null);
        yield return ("ajustes", async () => { _shell.ShowSettings(); await Settle(); }, null);
        yield return ("resumen", async () => { await ProjectTabAsync(project, p => p.IsSummaryTab = true); }, null);
        yield return ("fuentes", async () => { await ProjectTabAsync(project, p => p.IsSourcesTab = true); }, null);
        yield return ("fuentes-archivo", async () =>
        {
            var p = await ProjectTabAsync(project, p => p.IsSourcesTab = true);
            if (p.Sources.Rows.FirstOrDefault(r => !r.IsFolder) is { } row) p.Sources.OpenDetail(row);
            await Settle(800);
        }, async () => { ((ProjectViewModel)_shell.Page!).Sources.CloseDetail(); await Settle(); });
        yield return ("voces-personaje", async () =>
        {
            var p = await ProjectTabAsync(project, p => p.IsVoicesTab = true);
            if (p.Voices.Characters.FirstOrDefault() is { } character) p.Voices.Select(character);
            await Settle(800);
        }, null);
        yield return ("extraccion-antes", async () =>
        {
            var p = await ProjectTabAsync(project, p => p.IsExtractionTab = true);
            p.Extraction.Apply(S5Data.Before(project));
            await Settle(500);
        }, null);
        yield return ("extraccion-en-marcha", async () =>
        {
            var p = await ProjectTabAsync(project, p => p.IsExtractionTab = true);
            p.Extraction.Apply(S5Data.Running(project));
            await Settle(500);
        }, null);
        yield return ("cobertura", async () =>
        {
            var p = await ProjectTabAsync(project, p => p.IsLibraryTab = true);
            p.Library.IsCoverage = true;
            await Settle(800);
        }, async () => { ((ProjectViewModel)_shell.Page!).Library.IsClipsView = true; await Settle(); });
        yield return ("compositor", async () => { await ProjectTabAsync(project, p => p.IsComposerTab = true); }, null);
        yield return ("ajustes-proyecto", async () => { await ProjectTabAsync(project, p => p.IsSettingsTab = true); }, null);
        yield return ("primer-arranque", async () => { _shell.ShowFirstStart(); await Settle(800); }, async () => { _shell.ShowProjects(); await Settle(); });
    }

    /// <summary>Where the page under the tabs would be lower than the least it is used at, the project's page scrolls as a whole; elsewhere
    /// it does not.</summary>
    void LowWindow(string where, bool scrolls)
    {
        var page = Find<ProjectView>(_host, _ => true)!;
        if (page.ScrollsAsAWhole != scrolls) _problems.Add($"{where}: the project's page {(page.ScrollsAsAWhole ? "scrolls" : "does not scroll")} as a whole");
    }

    async Task CheckVoicesAsync(string language, Guid project)
    {
        var arrangement = PanelArrangement.Voices;
        arrangement.Place = PanelPlace.Window;
        arrangement.SecondFirst = false;
        foreach (var (width, height, expected) in new[] { (1600, 900, PanelLayout.Beside), (1080, 2512, PanelLayout.Stacked), (800, 900, PanelLayout.Stacked), (720, 600, PanelLayout.Stacked) })
        {
            var where = $"V2 Voces {width} × {height} ({language})";
            (_host.Width, _host.Height) = (width, height);
            await ProjectTabAsync(project, p => p.IsVoicesTab = true);
            await Settle(600);
            _host.UpdateLayout();
            var view = Find<VoicesView>(_host, _ => true)!;
            if (view.Layout != expected) _problems.Add($"{where}: {view.Layout}, not {expected}");
            var list = Find<FrameworkElement>(view, e => e.Name == "VoicesListPanel")!;
            if (expected == PanelLayout.Stacked && (Grid.GetRow(list) != 0 || Grid.GetColumn(list) != 0)) _problems.Add($"{where}: the characters are not above");
            CutIn(view, where);
            // Voces one above the other keeps 600 for its characters and their samples: at 800 × 900 the page scrolls too.
            LowWindow(where, width <= 800);
            var samples = Find<FrameworkElement>(view, e => e.Name == "VoicesPanelBorder")!;
            if (samples.ActualHeight < 400) _problems.Add($"{where}: the samples are {samples.ActualHeight:0} high");
            Shot($"v2-voces-{width}x{height}-{language}");
        }
        (_host.Width, _host.Height) = (1080, 2512);
        arrangement.SecondFirst = true;
        await Settle(600);
        var shown = Find<VoicesView>(_host, _ => true)!;
        if (Grid.GetRow(Find<FrameworkElement>(shown, e => e.Name == "VoicesPanelBorder")!) != 0) _problems.Add($"V2 Voces ({language}): «Las muestras primero» leaves them below");
        Shot($"v2-voces-1080x2512-samples-first-{language}");
        arrangement.SecondFirst = false;
        (_host.Width, _host.Height) = (1600, 900);
        await Settle(400);
    }

    // ------------------------------------------------------------------ V2: Exportación (245 B)

    async Task CheckExportAsync(string language, Guid project)
    {
        var arrangement = PanelArrangement.Export;
        arrangement.Place = PanelPlace.Window;
        arrangement.SecondFirst = false;
        foreach (var (width, height, expected) in new[] { (1600, 900, PanelLayout.Beside), (1080, 2512, PanelLayout.Stacked), (800, 900, PanelLayout.Stacked), (720, 600, PanelLayout.Stacked) })
        {
            var where = $"V2 Exportación {width} × {height} ({language})";
            (_host.Width, _host.Height) = (width, height);
            await ProjectTabAsync(project, p => p.IsExportTab = true);
            await Settle(800);
            _host.UpdateLayout();
            var view = Find<ExportView>(_host, _ => true)!;
            if (view.Layout != expected) _problems.Add($"{where}: {view.Layout}, not {expected}");
            var choices = Find<Grid>(view, g => g.Name == "ChoicesBody")!;
            var summary = Find<FrameworkElement>(view, e => e.Name == "SummaryBlock");
            var actions = Find<FrameworkElement>(view, e => e.Name == "ActionsBlock");
            var inChoices = summary?.Parent == choices && actions?.Parent == choices;
            if (inChoices != (expected == PanelLayout.Stacked)) _problems.Add($"{where}: what will be generated and the buttons are {(inChoices ? "under the choices" : "in the preview")}");
            if (expected == PanelLayout.Stacked && Grid.GetRow(Find<FrameworkElement>(view, e => e.Name == "ChoicesPanel")!) != 0) _problems.Add($"{where}: the choices are not first");
            // The Overlay page's cells keep their height.
            if (Find<FrameworkElement>(view, e => AutomationProperties.GetAutomationId(e) == "ExportOverlayPage") is { } page
                && FindAll<Border>(page, b => b.Child is DockPanel).Select(b => b.ActualHeight).DefaultIfEmpty(0).Max() > 40)
                _problems.Add($"{where}: the Overlay page's cells are stretched");
            CutIn(view, where);
            Shot($"v2-export-{width}x{height}-{language}");
        }
        (_host.Width, _host.Height) = (1080, 2512);
        arrangement.SecondFirst = true;
        await Settle(600);
        var shown = Find<ExportView>(_host, _ => true)!;
        if (Grid.GetRow(Find<FrameworkElement>(shown, e => e.Name == "PreviewPanel")!) != 0) _problems.Add($"V2 Exportación ({language}): «Lo que se generará primero» leaves it below");
        Shot($"v2-export-1080x2512-preview-first-{language}");
        arrangement.SecondFirst = false;
        (_host.Width, _host.Height) = (1600, 900);
        await Settle(400);
    }

    /// <summary>Anything cut inside a page, but the search's hint, which its box cut already at 1600.</summary>
    void CutIn(FrameworkElement view, string where)
    {
        if (Cut(view).Where(c => !c.Contains("LibrarySearch", StringComparison.Ordinal)).ToList() is { Count: > 0 } cut)
            _problems.Add($"{where}: cut: {string.Join("; ", cut.Take(5))}");
    }

    static void Click(DependencyObject root, string id)
    {
        if (Find<Button>(root, b => AutomationProperties.GetAutomationId(b) == id) is { } button)
            button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, button));
    }

    static List<T> FindAll<T>(DependencyObject root, Func<T, bool> match) where T : DependencyObject
    {
        var found = new List<T>();
        void Walk(DependencyObject node)
        {
            if (node is T t && match(t)) found.Add(t);
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) Walk(VisualTreeHelper.GetChild(node, i));
        }
        Walk(root);
        return found;
    }

    /// <summary>Elements laid out narrower than they need: WPF arranges them at their own width and clips them (a layout clip
    /// without ClipToBounds). Only the outermost cut element of each branch is listed.</summary>
    static List<string> Cut(FrameworkElement root)
    {
        var found = new List<string>();
        void Walk(DependencyObject node)
        {
            if (node is FrameworkElement { IsVisible: true } element && node is not ScrollContentPresenter && !element.ClipToBounds
                && LayoutInformation.GetLayoutClip(element) is { } clip && !clip.Bounds.IsEmpty
                && clip.Bounds.Width + 1 < element.ActualWidth && element.ActualWidth > 4)
            {
                var visible = clip.Bounds.Width;
                found.Add($"{Describe(element)} {element.ActualWidth:0}→{Math.Max(0, visible):0}");
                return;
            }
            if (node is FrameworkElement { IsVisible: false }) return;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) Walk(VisualTreeHelper.GetChild(node, i));
        }
        Walk(root);
        return found;
    }

    /// <summary>Texts shown with «…» because their line does not fit.</summary>
    static List<string> Trimmed(FrameworkElement root)
    {
        var found = new List<string>();
        void Walk(DependencyObject node)
        {
            if (node is FrameworkElement { IsVisible: false }) return;
            if (node is TextBlock { TextTrimming: not TextTrimming.None, TextWrapping: TextWrapping.NoWrap } text && text.Text.Length > 0 && text.ActualWidth > 0)
            {
                var formatted = new FormattedText(text.Text, CultureInfo.CurrentUICulture, text.FlowDirection,
                    new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, Brushes.White, 1.0);
                var room = text.ActualWidth - text.Padding.Left - text.Padding.Right;
                if (formatted.Width > room + 1) found.Add($"«{(text.Text.Length > 40 ? text.Text[..40] + "…" : text.Text)}» {formatted.Width:0}→{room:0}");
            }
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) Walk(VisualTreeHelper.GetChild(node, i));
        }
        Walk(root);
        return found;
    }

    /// <summary>A cut without its sizes, to tell the same element at another width.</summary>
    static string Kind(string cut) => cut[..cut.LastIndexOf(' ')];

    static string Describe(FrameworkElement element)
    {
        var id = AutomationProperties.GetAutomationId(element);
        if (id.Length > 0) return $"{element.GetType().Name}#{id}";
        var text = element is TextBlock t ? $"«{(t.Text.Length > 30 ? t.Text[..30] + "…" : t.Text)}»" : "";
        for (DependencyObject? up = VisualTreeHelper.GetParent(element); up is not null; up = VisualTreeHelper.GetParent(up))
            if (up is FrameworkElement f && AutomationProperties.GetAutomationId(f) is { Length: > 0 } outer)
                return $"{element.GetType().Name}{text} in #{outer}";
        return element.GetType().Name + text;
    }
}
