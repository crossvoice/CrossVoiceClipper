using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M3 (D251, 180 A): «Igualar el volumen de los clips» in Ajustes (A1) and in «Ajustes del proyecto» (A2), and the Library's
/// chip (A3), in Spanish and English. The Host runs in this process with the S4 fakes; the Library gets S7's illustrative data and a
/// level of +21 dB for the chosen clip. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunLevelAsync()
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
                await ShootLevelAsync(language, mandalorian);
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

    async Task ShootLevelAsync(string language, Guid id)
    {
        // 180 A1: the switch beside noise reduction, on by default.
        _shell.ShowSettings();
        await Settle(900);
        if (!_shell.Settings.LevelVolume) _problems.Add($"180A1 ({language}): «Igualar el volumen de los clips» is not on by default");
        if (_shell.Settings.LevelVolumeState != Loc.Text("Settings.Level.On")) _problems.Add($"180A1 ({language}): the switch reads «{_shell.Settings.LevelVolumeState}»");
        // D316: «Igualar el tono de los clips», under it and off by default.
        if (_shell.Settings.EvenTone || _shell.Settings.EvenToneState != Loc.Text("Settings.Level.Off"))
            _problems.Add($"D316 ({language}): the tone's switch reads «{_shell.Settings.EvenToneState}»");
        // D318: «Quitar el eco de la sala en los clips», under it and off by default, without its note.
        if (_shell.Settings.RemoveEcho || _shell.Settings.RemoveEchoState != Loc.Text("Settings.Level.Off") || _shell.Settings.Models.EchoMissing)
            _problems.Add($"D318 ({language}): the echo's switch reads «{_shell.Settings.RemoveEchoState}»");
        Shot($"180A1-ajustes-{language}");

        // 180 A2: the project's choice.
        var project = await ProjectTabAsync(id, p => p.IsSettingsTab = true);
        await Settle(900);
        var settings = project.Settings;
        if (settings.LevelOptions.Count != 3 || settings.Level?.Value is not null)
            _problems.Add($"180A2 ({language}): {settings.LevelOptions.Count} choices, chosen {settings.Level?.Value}");
        if (settings.LevelOptions.FirstOrDefault()?.Label != Loc.Format("Project.Level.Global", ("state", Loc.Text("Project.Level.On"))))
            _problems.Add($"180A2 ({language}): the first choice reads «{settings.LevelOptions.FirstOrDefault()?.Label}»");
        Shot($"180A2-proyecto-{language}");

        // 180 A3: the chip in the Library's detail.
        project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = S5Data.AudioOrFailure;
        library.CopyAudio = (item, start, length, stop) => S5Data.Audio(item.ToString("N"), start, length, stop);
        library.LevelSource = (_, _) => Task.FromResult(new ClipLevelDto(true, 21.3));
        library.Apply(S7Data.Library(id, language));
        await Settle(400);
        library.Selected = library.Rows.First(r => r.Dto.Text.StartsWith("The guild", StringComparison.Ordinal));
        await Settle(900);
        var detail = library.Detail;
        var chip = Loc.Format("Library.Level.Chip", ("gain", "+21 dB"));
        if (detail is not { HasLevel: true } || detail.LevelChip != chip) _problems.Add($"180A3 ({language}): the chip reads «{detail?.LevelChip}», not «{chip}»");
        Shot($"180A3-biblioteca-{language}");
        // Not levelled: no chip.
        library.LevelSource = (_, _) => Task.FromResult(new ClipLevelDto(false, 0));
        library.Selected = library.Rows.First(r => !r.Dto.Text.StartsWith("The guild", StringComparison.Ordinal));
        await Settle(900);
        if (library.Detail is { HasLevel: true }) _problems.Add($"180A3 ({language}): a clip that is not levelled shows the chip");
    }
}
