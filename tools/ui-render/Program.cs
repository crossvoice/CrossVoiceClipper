using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.UiRender;

/// <summary>Renders the Desktop's real S2 screens to PNG without showing a window: the views are
/// laid out in never-shown HwndSources, bound to the real view models, which talk to a real Host
/// running in this process with isolated data. usage: UiRender [output folder]</summary>
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        var output = Path.GetFullPath(args.Length > 0 ? args[0] : "ui-render");
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (var name in new[] { "Brand", "Typography", "Controls" })
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/CrossVoiceClipper.Desktop;component/Theme/{name}.xaml") });
        // The Desktop's font path is relative to the entry assembly; point it at the Desktop's.
        app.Resources["Clipper.Font"] = new FontFamily(new Uri("pack://application:,,,/CrossVoiceClipper.Desktop;component/"), "./Fonts/#Noto Sans, Segoe UI");
        var code = 0;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try { await new Renderer(output).RunAsync(); }
            catch (Exception ex) { Console.Error.WriteLine(ex); code = 1; }
            finally { app.Shutdown(); }
        });
        app.Run();
        return code;
    }
}

sealed class Renderer(string output)
{
    const int WsPopup = unchecked((int)0x80000000);
    readonly string _temp = Path.Combine(Path.GetTempPath(), "clipper-ui-render", Guid.NewGuid().ToString("N")[..8]);
    HostConnection _connection = null!;
    ShellViewModel _shell = null!;
    HwndSource? _source;
    Border _host = null!;
    readonly List<string> _problems = [];

    HostClient Client => _connection.Client;
    string _data = "";

    public async Task RunAsync()
    {
        Directory.CreateDirectory(output);
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = new EngineOptions { DataDirectory = data } });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });

            _shell.ShowProjects();
            await Settle();
            Shot("32C-sin-proyectos");

            var ids = await SeedAsync();
            await ShootAsync(ids, "es");
            await Client.SetLanguageAsync(Languages.English);
            Loc.Instance.SetLanguage(Languages.English);
            await ShootAsync(ids, "en");

            // The update itself, through the page's command.
            Loc.Instance.SetLanguage(Languages.Spanish);
            var tarkov = await OpenAsync(ids.Tarkov, settingsTab: true);
            tarkov.Settings.UpdateCommand.Execute(null);
            await Settle();
            if (_shell.Page is TemplateUpdateViewModel update)
            {
                update.ApplyCommand.Execute(null);
                await Settle(1500);
            }
            var after = await Client.ProjectAsync(ids.Tarkov);
            if (after.Template is not { Version: 2 }) _problems.Add($"update: project at version {after.Template?.Version}");
            if (_shell.Page is ProjectViewModel back) back.IsSettingsTab = true;
            await Settle();
            Shot("33B-tras-actualizar-es");

            await CheckCategoryEditorAsync(ids.TemplateId);
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        var diagnostics = await Task.FromResult(_problems);
        File.WriteAllLines(Path.Combine(output, "problems.txt"), diagnostics);
        Console.WriteLine(diagnostics.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", diagnostics));
    }

    sealed record Ids(Guid Tarkov, Guid Old, string TemplateId);

    /// <summary>Drives the Categories page's view models through «Usar», «Deshacer», a late edit
    /// and a double «x», and checks what the Engine stored (review of D72–D74, findings 1, 2, 7).
    /// Problems go to problems.txt.</summary>
    async Task CheckCategoryEditorAsync(string templateId)
    {
        _shell.ShowCategories();
        await Settle();
        var page = _shell.Categories;
        page.Selected = page.Templates.First(t => t.Id == templateId);
        await Settle();
        var chip = page.Chips.FirstOrDefault(c => c.Name == "Nueva categoría");
        if (chip is null) { _problems.Add("check: no «Nueva categoría»"); return; }
        page.SelectedChip = chip;
        await Settle();
        var id = chip.Id;

        async Task<CategoryDto> Stored() => (await Client.TemplateAsync(templateId)).Categories.First(c => c.Id == id);
        static string Definition(CategoryDto c) => c.Texts.Values.First().Definition;

        // 1. Text typed before «Usar» comes back with «Deshacer».
        var editor = page.Editor!;
        editor.Definition = "Texto propio de prueba";
        await editor.FlushAsync();
        editor.UseSuggestionCommand.Execute(editor.SuggestionRows.First());
        await Settle(1500);
        if ((await Stored()).Name == "Nueva categoría") _problems.Add("check: «Usar» did not fill the category");
        if (page.Editor is not { HasSuggestionUndo: true } filled) { _problems.Add("check: no «Deshacer» after «Usar»"); return; }
        filled.UndoSuggestionCommand.Execute(null);
        await Settle(1500);
        var undone = await Stored();
        if (undone.Name != "Nueva categoría" || Definition(undone) != "Texto propio de prueba")
            _problems.Add($"check: «Deshacer» stored «{undone.Name}» / «{Definition(undone)}»");
        if (page.Editor is not { ShowsSuggestions: true }) _problems.Add("check: the suggestions did not come back after «Deshacer»");

        // 2. A late edit right before «Deshacer» does not land after it.
        page.Editor!.UseSuggestionCommand.Execute(page.Editor.SuggestionRows.First());
        await Settle(1500);
        var late = page.Editor!;
        late.Definition = "Tecleado justo antes";
        late.UndoSuggestionCommand.Execute(null);
        await Settle(2500);
        var final = await Stored();
        if (Definition(final) != "Texto propio de prueba") _problems.Add($"check: after a late edit the Engine stored «{Definition(final)}»");
        if (page.Editor?.Definition != Definition(final)) _problems.Add($"check: the editor shows «{page.Editor?.Definition}», the Engine «{Definition(final)}»");

        // 3. A double «x» removes once, with no error, and leaves the next chip alone.
        await Settle(700);
        var other = page.Chips.First(c => c.Name == "Extract");
        page.RemoveChipCommand.Execute(other);
        page.RemoveChipCommand.Execute(other);
        await Settle(1500);
        if (_shell.Banner is not null) _problems.Add($"check: a double «x» showed «{_shell.Banner.Title}»");
        var afterRemoval = await Client.TemplateAsync(templateId);
        if (afterRemoval.Categories.Any(c => c.Name == "Extract")) _problems.Add("check: «x» did not remove Extract");
        if (afterRemoval.Removed.Count != 2) _problems.Add($"check: a double «x» removed {afterRemoval.Removed.Count - 1} categories");
        Console.WriteLine("checked the category editor");
    }

    /// <summary>The mockups' situation (docs/design/s2-categories-20261118/README.md).</summary>
    async Task<Ids> SeedAsync()
    {
        var template = (await Client.CreateTemplateAsync(new TemplateCreateRequest("Tarkov PMC", "squire-boy"))).Summary.Id;
        await Client.CreateTemplateAsync(new TemplateCreateRequest("Vacía", null));
        await Client.CreateProjectAsync("Mandalorian", "game-communication");
        await Client.CreateProjectAsync("Collinfurze", "game-communication");
        var tarkov = (await Client.CreateProjectAsync("Escape from Tarkov", template)).Id;
        var old = (await Client.CreateProjectAsync("Antiguo")).Id;
        var categories = (await Client.TemplateAsync(template)).Categories;
        string Id(string name) => categories.First(c => c.Name == name).Id;
        foreach (var name in new[] { "Sit", "Whinging", "Bye" }) await Client.SetCategoryEnabledAsync(tarkov, Id(name), false);

        // Version 2: Grenade and Extract added, Sit removed, Reviving renamed, Enemy redefined.
        await Client.UpdateCategoryAsync(template, Id("Reviving"), new CategoryUpdateRequest(Name: "Healing"));
        await Client.UpdateCategoryAsync(template, Id("Enemy"), new CategoryUpdateRequest(Definition: "El hablante avisa de jugadores enemigos cerca o a la vista.", Language: Languages.Spanish));
        await Client.RemoveCategoryAsync(template, Id("Sit"));
        foreach (var (name, definition) in new[] { ("Grenade", "El hablante avisa de una granada o anuncia que lanza una."), ("Extract", "El hablante habla de ir a la extracción o de salir de la partida.") })
        {
            var added = await Client.AddCategoryAsync(template, new CategoryAddRequest(name, null));
            await Client.UpdateCategoryAsync(template, added.CategoryId, new CategoryUpdateRequest(Definition: definition, Language: Languages.Spanish));
        }
        await Client.PublishTemplateAsync(template);

        // A draft of version 3: Scav added, Enemy edited, Bye removed.
        var scav = await Client.AddCategoryAsync(template, new CategoryAddRequest("Scav", null));
        await Client.UpdateCategoryAsync(template, scav.CategoryId, new CategoryUpdateRequest(
            Definition: "El hablante avisa de que hay scavs (enemigos que controla la partida) cerca o a la vista.",
            Examples: ["¡Scav a la izquierda!", "Cuidado, hay scavs en la gasolinera.", "Oigo scavs por la carretera."],
            Exclude: "Avisos de jugadores enemigos y órdenes de atacar.", Language: Languages.Spanish));
        await Client.UpdateCategoryAsync(template, Id("Enemy"), new CategoryUpdateRequest(Definition: "El hablante avisa de jugadores enemigos cerca o a la vista, sin pedir una acción concreta.", Language: Languages.Spanish));
        await Client.RemoveCategoryAsync(template, Id("Bye"));
        // A new category without a definition: the editor offers the suggestions (D73).
        await Client.AddCategoryAsync(template, new CategoryAddRequest("Nueva categoría", null));

        // A later Clipper's version of Game communication waiting for the user's choice (D72):
        // what the Engine records when the user had edited it.
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = Path.Combine(_data, "clipper.db"), Pooling = false }.ToString()))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE templates SET builtin_pending = 2 WHERE id = 'game-communication';";
            command.ExecuteNonQuery();
        }
        return new Ids(tarkov, old, template);
    }

    async Task ShootAsync(Ids ids, string language)
    {
        _shell.ShowProjects();
        await Settle();
        var row = _shell.Projects.Items.FirstOrDefault(i => i.Id == ids.Tarkov);
        if (row is not null) _shell.Projects.Selected = row;
        await Settle(300);
        Shot($"01-proyectos-{language}");

        _shell.ShowCategories();
        await Settle();
        var categories = _shell.Categories;
        categories.Selected = categories.Templates.First(t => t.Id == ids.TemplateId);
        await Settle();
        categories.SelectedChip = categories.Chips.First(c => c.Name == "Scav");
        await Settle();
        Shot($"31A-categorias-{language}");

        categories.SelectedChip = categories.Chips.First(c => c.Name == "Nueva categoría");
        await Settle();
        Shot($"31A-nueva-categoria-sugerencias-{language}");
        await TallShotAsync($"31A-nueva-categoria-sugerencias-alta-{language}");
        if (categories.Editor is { } editor)
        {
            editor.SuggestionQuery = language == "es" ? "enem" : "enem";
            await Settle(300);
            Shot($"31A-sugerencias-buscar-{language}");
            editor.SuggestionQuery = "";
        }

        var empty = categories.Templates.FirstOrDefault(t => t.Name == "Vacía");
        if (empty is not null)
        {
            categories.Selected = empty;
            await Settle();
            Shot($"31A-plantilla-vacia-{language}");
        }

        categories.Selected = categories.Templates.First(t => t.Id == "squire-boy");
        await Settle();
        categories.SelectedChip = categories.Chips.First(c => c.Name == "Laugh");
        await Settle();
        Shot($"31A-plantilla-de-serie-{language}");
        await TallShotAsync($"31A-plantilla-de-serie-alta-{language}");
        categories.CategoryQuery = "re";
        await Settle(300);
        Shot($"31A-buscar-categoria-{language}");
        categories.CategoryQuery = "";

        categories.Selected = categories.Templates.First(t => t.Id == "game-communication");
        await Settle();
        Shot($"31A-aviso-de-clipper-{language}");

        var tarkov = await OpenAsync(ids.Tarkov, settingsTab: true);
        Shot($"33B-ajustes-del-proyecto-{language}");
        tarkov.IsSummaryTab = true;
        await Settle();
        Shot($"17-resumen-con-plantilla-{language}");
        tarkov.Settings.UpdateCommand.Execute(null);
        await Settle();
        Shot($"34B-actualizar-{language}");

        await OpenAsync(ids.Old, settingsTab: true);
        Shot($"33-sin-plantilla-{language}");

        _shell.ShowSettings();
        await Settle();
        _shell.Settings.Customize = true;
        await Settle();
        Shot($"35B-ajustes-{language}");

        await ShotDialogAsync($"32B-crear-proyecto-{language}", new ProjectNameDialog(_shell, null));
        await ShotDialogAsync($"31-nueva-plantilla-{language}", new TemplateNameDialog(_shell, null, null));
        var detail = await Client.TemplateAsync(ids.TemplateId);
        await ShotDialogAsync($"31-anadir-categoria-{language}", new AddCategoryDialog(_shell, detail));
    }

    async Task<ProjectViewModel> OpenAsync(Guid id, bool settingsTab)
    {
        await _shell.OpenProjectAsync(await Client.ProjectAsync(id));
        var project = (ProjectViewModel)_shell.Page!;
        project.IsSettingsTab = settingsTab;
        await Settle();
        return project;
    }

    /// <summary>The main window's content, with its page templates, in a never-shown HwndSource.</summary>
    void Attach(MainWindow window)
    {
        var root = (FrameworkElement)window.Content;
        window.Content = null;
        _host = new Border { Width = 1600, Height = 900, Child = root, DataContext = _shell };
        _host.SetResourceReference(Border.BackgroundProperty, "Clipper.Window");
        _host.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        foreach (var key in window.Resources.Keys) _host.Resources[key] = window.Resources[key];
        _source = new HwndSource(new HwndSourceParameters("clipper-ui-render") { Width = 1600, Height = 900, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = _host,
            SizeToContent = SizeToContent.WidthAndHeight,
        };
    }

    /// <summary>The same screen in a taller window (1600 × 1300), as on a 1440p monitor.</summary>
    async Task TallShotAsync(string name)
    {
        _host.Height = 1300;
        await Settle(400);
        Shot(name);
        _host.Height = 900;
        await Settle(300);
    }

    async Task ShotDialogAsync(string name, Window dialog)
    {
        var content = (FrameworkElement)dialog.Content;
        dialog.Content = null;
        var host = new Border { Width = dialog.Width, Child = content, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)) };
        host.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        using var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-dialog") { Width = (int)dialog.Width, Height = 1000, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = host,
            SizeToContent = SizeToContent.Height,
        };
        dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, dialog));
        await Settle(1500);
        Shot(name, host);
    }

    void Shot(string name, FrameworkElement? element = null)
    {
        var target = element ?? _host;
        target.UpdateLayout();
        CheckText(name, target);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(target.ActualWidth * 1.5), (int)Math.Ceiling(target.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
        bitmap.Render(target);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(output, name + ".png"));
        encoder.Save(file);
        Console.WriteLine("shot " + name);
    }

    /// <summary>A missing catalog key shows as «[key]»: record it.</summary>
    void CheckText(string shot, DependencyObject root)
    {
        if (root is TextBlock block && block.Text.Contains('[') && block.Text.Contains(']') && block.Text.Contains('.')) _problems.Add($"{shot}: {block.Text}");
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) CheckText(shot, VisualTreeHelper.GetChild(root, i));
    }

    static Task Settle(int ms = 900) => Task.Delay(ms);
}
