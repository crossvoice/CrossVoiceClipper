using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>s8.1: the Models page (21 A) with an imported model split into two files that lacks one
/// of them in the store, as a split model imported before s8.1 is: «Faltan archivos» on its card, with
/// «Quitar» while it is not active, in Spanish and English. The model files are tiny fake GGUF files;
/// nothing is loaded. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunSplitModelsAsync()
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = new VoiceFakes().Options(data) });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });

            var downloads = Path.Combine(_temp, "downloads");
            Directory.CreateDirectory(downloads);
            string[] parts = ["Qwen4-35B-A3B-UD-IQ2_M-00001-of-00002.gguf", "Qwen4-35B-A3B-UD-IQ2_M-00002-of-00002.gguf"];
            for (var i = 0; i < parts.Length; i++) File.WriteAllBytes(Path.Combine(downloads, parts[i]), [.. "GGUF"u8.ToArray(), .. new byte[2_000 + i]]);
            var single = Path.Combine(downloads, "Qwen3.6-35B-A3B-Q4_K_M.gguf");
            File.WriteAllBytes(single, [.. "GGUF"u8.ToArray(), .. new byte[3_000]]);
            var split = (await Client.ImportLlmAsync(Path.Combine(downloads, parts[1]))).Llms.Single(l => l.Source == LlmSource.Imported);
            var whole = (await Client.ImportLlmAsync(single)).Llms.Single(l => l.Source == LlmSource.Imported && l.Id != split.Id);
            var stored = Path.Combine((await Client.ModelsAsync()).Storage.Folder, "llm", split.Id, parts[1]);
            var projectId = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            if (split.Name != "Qwen4-35B-A3B-UD-IQ2_M") _problems.Add($"split name: {split.Name}");

            async Task ShootAsync(string name, bool active)
            {
                _shell.ShowModels();
                await _shell.Models.RefreshAsync();
                await Settle(1500);
                var card = _shell.Models.LlmItems.OfType<LlmCard>().SingleOrDefault(c => c.Dto.Id == split.Id);
                if (card is null) { _problems.Add($"{name}: no card for the split model"); return; }
                if (card.Download?.StateText != Loc.Text("Models.State.FilesMissing")) _problems.Add($"{name}: state «{card.Download?.StateText}»");
                if (card.ShowRemove == active) _problems.Add($"{name}: «Quitar» {(card.ShowRemove ? "shown" : "hidden")} while {(active ? "active" : "not active")}");
                if (card.ShowUse) _problems.Add($"{name}: «Usar» shown for an incomplete model");
                if (card.ShowDownloadBar) _problems.Add($"{name}: a download bar for an imported model");
                await TallShotAsync(name);
            }

            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                // Not active: «Faltan archivos» and «Quitar».
                await Client.ActivateLlmAsync(whole.Id);
                File.Delete(stored);
                await ShootAsync($"21A-modelo-incompleto-{language}", active: false);
                // Active: importing it again brings the part back; then the part goes again.
                await Client.ImportLlmAsync(Path.Combine(downloads, parts[0]));
                await Client.ActivateLlmAsync(split.Id);
                File.Delete(stored);
                await ShootAsync($"21A-modelo-incompleto-activo-{language}", active: true);
                await Client.ImportLlmAsync(Path.Combine(downloads, parts[0]));

                // The Extraction tab when the language model did not load: the queue paused once, with the reason.
                var project = await ProjectTabAsync(projectId, p => p.IsExtractionTab = true);
                var extraction = project.Extraction;
                foreach (var (blocked, title) in new[] { ("llmUnsupported", "Extraction.Blocked.LlmUnsupported.Title"), ("llmMemory", "Extraction.Blocked.LlmMemory.Title"), ("llmFailed", "Extraction.Blocked.LlmFailed.Title") })
                {
                    extraction.Apply(S5Data.ModelFailed(projectId, blocked));
                    await Settle(400);
                    if (!extraction.IsBlocked || !extraction.BlockedIsError) _problems.Add($"{blocked} ({language}): no error banner");
                    if (extraction.BlockedTitle != Loc.Text(title)) _problems.Add($"{blocked} ({language}): title «{extraction.BlockedTitle}»");
                    if (!extraction.ShowResume || !extraction.ResumeCommand.CanExecute(null)) _problems.Add($"{blocked} ({language}): «Reanudar» is not offered");
                    if (blocked == "llmUnsupported") Shot($"61A-modelo-no-carga-{language}");
                }
                // The help of a load failure names a model this version cannot read.
                var unsupported = Display.ErrorHelp(ErrorCodes.ModelsLlmLoadFailed, new Dictionary<string, string> { ["reason"] = "unsupported" });
                if (unsupported != Loc.Text("Error.models.llm_load_failed.unsupported.Help")) _problems.Add($"help ({language}): «{unsupported}»");
                if (Display.ErrorHelp(ErrorCodes.ModelsLlmLoadFailed, new Dictionary<string, string> { ["reason"] = "memory" }) != Loc.Text("Error.models.llm_load_failed.Help"))
                    _problems.Add($"help ({language}): another reason lost the general help");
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
}
