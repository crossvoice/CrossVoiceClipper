using System.Diagnostics;
using System.IO;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>Slice S8 (D116–D121): the project's «Exportación» tab (81 B: a .cvo with its Overlay page, a folder exported
/// again, running, done, failed, a character without clips), the export profiles page (82 B) with its dialog, and the
/// export folder in Ajustes, in Spanish and English. The Host runs in this process with the S4 fakes; the profiles and
/// the folder are real, and the tab gets the S8 mockups' illustrative data. Problems go to problems.txt.</summary>
sealed partial class Renderer
{
    public async Task<int> RunExportsAsync()
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var fakes = new VoiceFakes();
        var options = fakes.Options(data);
        var host = HostApp.Build(new ClipperHostOptions
        {
            PipeName = _connection.PipeName,
            Engine = new Engine.Application.EngineOptions
            {
                DataDirectory = options.DataDirectory, Models = options.Models, Sources = options.Sources, Voices = options.Voices,
                Extraction = options.Extraction, Exports = new Engine.Application.ExportOptions { DefaultFolder = Path.Combine(_temp, "Exportaciones") },
            },
        });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            var mandalorian = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            var mp3 = await Client.CreateExportProfileAsync(new ExportProfileRequest("MP3 para Discord", ExportTarget.AudioFolder, ExportFormats.Mp3, 192, 48000));
            foreach (var language in new[] { Languages.Spanish, Languages.English })
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(1200);
                await ShootExportAsync(language, mandalorian);
                await ShootProfilesAsync(language, mp3);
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

    static readonly Guid Mando = Guid.Parse("b8c756c9-f5d5-4c7d-a051-1adfe871f702");
    static readonly Guid Greef = Guid.Parse("2f1c0a63-7b51-4d0e-9a2f-6c1e0d3b9a10");
    static readonly Guid Grogu = Guid.Parse("7d0e5b42-1c9a-4f3e-b6d2-8a4c2e1f0b77");

    static IReadOnlyList<ExportCharacterDto> Characters() =>
        [new(Mando, "Mando", 71, 18), new(Greef, "Greef Karga", 29, 14), new(Grogu, "Grogu", 0, 6)];

    static IReadOnlyList<ExportVoicelineDto> MandoPage()
    {
        (string Name, int Variants)[] lines =
        [
            ("yes", 9), ("no", 6), ("help", 4), ("insult", 3), ("intimidate", 7), ("sorry", 2), ("laugh", 5), ("thanks", 6), ("friendl", 3),
            ("retreat", 4), ("hold", 5), ("hello", 4), ("follow", 8), ("battle", 0), ("respect", 3), ("cry", 0), ("scream", 0), ("effort", 0),
        ];
        return lines.Select(l => new ExportVoicelineDto(l.Name, l.Name, l.Variants)).ToList();
    }

    async Task ShootExportAsync(string language, Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsExportTab = true);
        var export = project.Export;
        var profiles = await Client.ExportProfilesAsync();
        var folder = Path.Combine(_temp, "Exportaciones", "Mandalorian");
        var yesterday = DateTimeOffset.Now.AddDays(-1).Date.AddHours(18).AddMinutes(20);
        IReadOnlyList<ExportHistoryDto> history =
        [
            new(2, "CrossVoice Overlay", ExportTarget.Cvo, "Mando", Path.Combine(folder, "CrossVoice Overlay", "Mando.cvo"), 66, 18, yesterday),
            new(1, "WAV 48 kHz", ExportTarget.AudioFolder, null, Path.Combine(folder, "WAV 48 kHz"), 118, 0, yesterday.AddMinutes(-15)),
        ];
        ExportStateDto State(string profile, ExportRunDto? run = null) =>
            new(id, profiles, new ExportFolderDto(Path.Combine(_temp, "Exportaciones"), false), profile, Mando, false, run, history);
        var cvo = new ExportPreviewDto(id, "overlay", ExportTarget.Cvo, Mando, Path.Combine(folder, "CrossVoice Overlay"), "Mando.cvo", 69, MandoPage(),
            18, 0, 2, null, Characters(), null, yesterday);

        // 81 B: a .cvo with its Overlay page.
        export.Apply(State("overlay"), cvo);
        await Settle(500);
        if (export.Voicelines.Count != 18 || export.Voicelines.Count(v => v.Empty) != 4) _problems.Add($"81B ({language}): the page has {export.Voicelines.Count} voicelines");
        if (!export.ExportText.Contains("Mando.cvo", StringComparison.Ordinal)) _problems.Add($"81B ({language}): the action reads «{export.ExportText}»");
        if (export.LeftOut.Count != 3) _problems.Add($"81B ({language}): {export.LeftOut.Count} lines stay out");
        Shot($"81B-cvo-{language}");

        // 81 B: a WAV folder exported again (D118).
        var wav = new ExportPreviewDto(id, "wav-48", ExportTarget.AudioFolder, null, Path.Combine(folder, "WAV 48 kHz"), null, 128, [], 32, 0, 0,
            new ExportSyncDto(12, 3, 2, 113, 0), Characters(), null, yesterday.AddMinutes(-15));
        export.Apply(State("wav-48") with { LastAllCharacters = true }, wav);
        await Settle(500);
        if (export.Sync.Count != 4 || export.IsCvo) _problems.Add($"81B folder ({language}): {export.Sync.Count} sync lines");
        Shot($"81B-carpeta-sincronizar-{language}");

        // 83: running, done, failed.
        var started = DateTimeOffset.Now;
        var running = new ExportRunDto(id, "overlay", "CrossVoice Overlay", ExportTarget.Cvo, ExportOutcome.Running, 41, 69,
            Path.Combine(folder, "CrossVoice Overlay", "Mando.cvo"), null, 18, 69, 0, null, null, started);
        export.Apply(State("overlay", running), cvo with { Blocked = "exporting" });
        await Settle(500);
        if (!export.IsRunning || export.ProgressPercent < 50) _problems.Add($"83 running ({language}): not shown as running");
        Shot($"83-exportando-{language}");
        export.Apply(State("overlay", running with { Outcome = ExportOutcome.Done, Done = 69, Bytes = 2_200_000 }), cvo);
        await Settle(500);
        if (!export.IsDone) _problems.Add($"83 done ({language}): not shown as done");
        Shot($"83-listo-{language}");
        var failed = running with
        {
            ProfileId = "wav-48", ProfileName = "WAV 48 kHz", Target = ExportTarget.AudioFolder, Outcome = ExportOutcome.Failed, Path = Path.Combine(folder, "WAV 48 kHz"),
            Error = ErrorCodes.ExportNameTaken, ErrorArgs = new Dictionary<string, string> { ["name"] = "Mando_follow3_stay_close.wav" },
        };
        export.Apply(State("wav-48", failed), wav);
        await Settle(500);
        if (!export.IsFailed || export.FailedText.Contains('[')) _problems.Add($"83 failed ({language}): «{export.FailedText}»");
        Shot($"83-no-se-pudo-{language}");

        // 83: a character without published clips.
        export.Apply(State("overlay"), cvo with { VoiceId = Grogu, FileName = "Grogu.cvo", Files = 0, Voicelines = MandoPage().Select(v => v with { Variants = 0 }).ToList(), Blocked = "noClips", Pending = 6, LongClips = 0, PreviousUtc = null });
        await Settle(500);
        if (!export.IsBlocked || export.BlockedText?.Contains("Grogu", StringComparison.Ordinal) != true) _problems.Add($"83 blocked ({language}): «{export.BlockedText}»");
        Shot($"83-nada-que-exportar-{language}");

        // The real tab from the Host: the project has no clips, so «Exportar» says so.
        await export.RefreshAsync();
        await Settle(600);
        if (export.Profiles.Count < 4) _problems.Add($"81B real ({language}): {export.Profiles.Count} profiles");
    }

    async Task ShootProfilesAsync(string language, ExportProfileDto mp3)
    {
        _shell.ShowExports();
        await Settle(1200);
        var page = _shell.ExportProfiles;
        if (page.Rows.Count != 5) _problems.Add($"82B ({language}): {page.Rows.Count} rows");
        Shot($"82B-perfiles-{language}");
        var current = (await Client.ExportProfilesAsync()).Single(p => p.Id == mp3.Id);
        await ShotDialogAsync($"82B-editar-perfil-{language}", new ExportProfileDialog(_shell, current, null, page.Rows.Select(r => r.Dto).ToList()));
        await ShotDialogAsync($"82B-duplicar-overlay-{language}", new ExportProfileDialog(_shell, null, page.Rows.First().Dto, page.Rows.Select(r => r.Dto).ToList()));
        _shell.ShowSettings();
        await Settle(1200);
        if (string.IsNullOrEmpty(_shell.Settings.ExportFolderPath)) _problems.Add($"Ajustes ({language}): no export folder");
        Shot($"83-ajustes-carpeta-{language}");
        _shell.ShowProjects();
        await Settle(600);
    }
}
