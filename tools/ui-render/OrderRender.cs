using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>N1 (D208): Categories before Projects. The first start's step 3 (132 B), Categories with its welcome strip while there is
/// no project (131 A), the empty Projects page with its link (133 A) and the side menu's order, in Spanish and English. It drives the
/// real view models: the chosen template reaches Categories, «Crear el primer proyecto» reaches Projects with it, the link goes back,
/// and the strip goes away with the first project. Step 2, the model download, is skipped: nothing reaches the network.</summary>
sealed partial class Renderer
{
    public async Task<int> RunOrderAsync()
    {
        Directory.CreateDirectory(output);
        var data = Path.Combine(_temp, "data");
        _data = data;
        Environment.SetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA", data);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions
        {
            PipeName = _connection.PipeName,
            Engine = new EngineOptions { DataDirectory = data, Models = new ModelsOptions { ResumeOnStart = false } },
        });
        await host.StartAsync();
        try
        {
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });

            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                Loc.Instance.SetLanguage(language);
                var step1 = new FirstStartViewModel(_shell);
                _shell.ShowFirstStart(step1);
                await Settle();
                Shot($"11A-primer-inicio-{language}");
                if (language == Languages.Spanish)
                    await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
                await Client.SetLanguageAsync(language);

                // 132 B: step 3, the suggested template chosen; Squire Boy is chosen, as a user would.
                _shell.ShowFirstStartTemplates(step1);
                await Settle(1200);
                var step3 = (FirstStartTemplatesViewModel)_shell.Page!;
                if (step3.Cards.Count != 2) _problems.Add($"132B ({language}): {step3.Cards.Count} cards, 2 expected");
                if (step3.Cards.FirstOrDefault(c => c.IsChosen)?.Id != "game-communication") _problems.Add($"132B ({language}): the suggested template is not chosen");
                if (_shell.NavigationEnabled) _problems.Add($"132B ({language}): the side menu is enabled during the first start");
                foreach (var card in step3.Cards) card.IsChosen = card.Id == "squire-boy";
                Shot($"132B-que-buscar-{language}");

                // 131 A: Categories with Squire Boy selected and the welcome strip.
                step3.ContinueCommand.Execute(null);
                await Settle(1200);
                if (_shell.Page is not CategoriesPageViewModel categories) { _problems.Add($"131A ({language}): Categories did not open"); continue; }
                if (categories.Selected?.Id != "squire-boy") _problems.Add($"131A ({language}): {categories.Selected?.Id} selected, squire-boy expected");
                if (!categories.ShowWelcome) _problems.Add($"131A ({language}): no welcome strip without projects");
                if (!_shell.IsCategoriesSection) _problems.Add($"131A ({language}): Categories is not marked in the side menu");
                Shot($"131A-categorias-bienvenida-{language}");

                // 133 A: «Crear el primer proyecto» opens Projects with Squire Boy chosen; the link goes back with the template chosen there.
                categories.CreateFirstProjectCommand.Execute(null);
                await Settle(1200);
                var projects = _shell.Projects;
                if (_shell.Page != projects || !projects.Empty) _problems.Add($"133A ({language}): the empty Projects page did not open");
                if (projects.NewTemplate?.Dto.Id != "squire-boy") _problems.Add($"133A ({language}): {projects.NewTemplate?.Dto.Id} chosen, squire-boy expected");
                Shot($"133A-sin-proyectos-{language}");
                projects.NewTemplate = projects.TemplateChoices.First(c => c.Dto.Id == "game-communication");
                projects.ShowTemplatesCommand.Execute(null);
                await Settle(1200);
                if (_shell.Page is not CategoriesPageViewModel { Selected.Id: "game-communication" }) _problems.Add($"133A ({language}): the link did not open Categories with Game communication");
            }

            // The strip goes away with the first project. (Every later start still opens Projects: ShellViewModel.InitializeAsync is unchanged.)
            await Client.CreateProjectAsync("Mandalorian", "squire-boy");
            _shell.ShowCategories();
            await Settle(1200);
            if (_shell.Categories.ShowWelcome) _problems.Add("131A: the welcome strip still shows with a project");
            Shot("131A-con-proyecto-en");
        }
        finally
        {
            PresentationTraceSources.DataBindingSource.Listeners.Remove(bindings);
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        _problems.AddRange(bindings.Errors.Distinct().Select(e => "binding: " + e));
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }
}
