using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M1 (D244–D247): the screens of Qwen4 35B A3B as the recommended model, on an RTX 3070 with 8 GB where it does not fit
/// whole, in Spanish and English, with the real catalog. 172 A (its card in Models, slower on this card) and 173 A (the first start, with
/// the 4B to download in its place) on a PC with 31 GiB of system memory; 174 B (the first start and Models) with 16 GiB; 175 A (the
/// notice after an update with the 4B active, and the recommended model downloading to become active). The Host gets a fake card and
/// system memory, and downloads of zeros that move slowly and never leave this process; nothing is loaded. It checks what each view
/// model shows; problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    const string Qwen4 = "qwen4-35b-a3b-ud-iq2_m";
    const string Small = "qwen3.5-4b-q4_k_s";

    public async Task<int> RunRecommendedModelAsync()
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        try
        {
            await M1ScenarioAsync("floor", 31L << 30, updated: false, FloorAsync);
            await M1ScenarioAsync("low", 16L << 30, updated: false, LowMemoryAsync);
            await M1ScenarioAsync("updated", 31L << 30, updated: true, UpdatedAsync);
        }
        finally
        {
            PresentationTraceSources.DataBindingSource.Listeners.Remove(bindings);
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        _problems.AddRange(bindings.Errors.Distinct().Select(e => "binding: " + e));
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    /// <summary>A Host of its own for one PC: the fake card, <paramref name="memory"/> of system memory and, for <paramref name="updated"/>,
    /// part of the 4B's file on disk, as a PC updated from 1.1.0 (the update keeps the 4B active).</summary>
    async Task M1ScenarioAsync(string name, long memory, bool updated, Func<Task> body)
    {
        var data = Path.Combine(_temp, name);
        _data = data;
        var store = Path.Combine(data, "models");
        var sizes = CatalogFiles();
        if (updated)
        {
            var small = sizes.Single(f => f.Path.Contains("Qwen3.5-4B", StringComparison.Ordinal));
            var part = Path.Combine(store, small.Path.Replace('/', Path.DirectorySeparatorChar)) + ".part";
            Directory.CreateDirectory(Path.GetDirectoryName(part)!);
            File.WriteAllBytes(part, new byte[65_536]);
        }
        var models = new ModelsOptions { ResumeOnStart = false, StoreFolder = store };
        EngineTypes.SetInternal(models, "Gpu", EngineFake.Create("Infrastructure.Models.IGpuProbe", (method, _) => method.Name switch
        {
            "Probe" => FloorCard,
            "ProbeAll" => (IReadOnlyList<GpuDto>)[FloorCard],
            _ => throw new NotSupportedException(method.Name),
        }));
        EngineTypes.SetInternal(models, "SystemMemory", (Func<long?>)(() => memory));
        EngineTypes.SetInternal(models, "Http", new ZerosHandler(sizes.ToDictionary(f => f.Url, f => f.Size)));
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = new EngineOptions { DataDirectory = data, Models = models } });
        await host.StartAsync();
        try
        {
            if (updated)
            {
                await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(data, "Biblioteca")));
                foreach (var project in new[] { "Mandalorian", "Escape from Tarkov", "Collinfurze" }) await Client.CreateProjectAsync(project, "game-communication");
            }
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            await body();
        }
        finally
        {
            _source?.Dispose();
            _source = null;
            await host.StopAsync();
            await host.DisposeAsync();
        }
    }

    static readonly GpuDto FloorCard = new("NVIDIA GeForce RTX 3070", 8L << 30, "610.88", "8.6", GpuStatus.Compatible, "GPU-3070-0000-render");

    async Task SetLanguageAsync(string language)
    {
        try { await Client.SetLanguageAsync(language); } catch (CrossVoiceClipper.Engine.Client.HostApiException) { }
        Loc.Instance.SetLanguage(language);
    }

    /// <summary>The first start's step 2, its download started as the step starts it.</summary>
    async Task<ModelsState> FirstStartModelsAsync()
    {
        _shell.ShowFirstStartModels(new FirstStartViewModel(_shell));
        await Settle(2500);
        await _shell.Models.RefreshAsync();
        await Settle(600);
        return _shell.Models;
    }

    async Task<ModelsState> ModelsPageAsync()
    {
        _shell.ShowModels();
        await _shell.Models.RefreshAsync();
        await Settle(1500);
        return _shell.Models;
    }

    static LlmCard? Card(ModelsState models, string id) => models.LlmItems.OfType<LlmCard>().SingleOrDefault(c => c.Dto.Id == id);

    /// <summary>Runs a models command as a click does: once it can run (one command at a time, the step's own start first).</summary>
    async Task ExecuteAsync(System.Windows.Input.ICommand command, object? parameter, string what)
    {
        for (var i = 0; i < 100 && !command.CanExecute(parameter); i++) await Settle(100);
        if (!command.CanExecute(parameter)) { _problems.Add($"{what}: the command never became available"); return; }
        command.Execute(parameter);
        await Settle(1500);
    }

    // ------------------------------------------------------------------ 31 GiB: 173 A, then 172 A

    async Task FloorAsync()
    {
        foreach (var language in new[] { Languages.Spanish, Languages.English })
        {
            await SetLanguageAsync(language);
            var models = await FirstStartModelsAsync();
            var row = models.DownloadRows.LastOrDefault();
            if (row?.Llm?.Id != Qwen4 || row.Title != Loc.Format("Models.Llm.RowName", ("name", "Qwen4 35B A3B")))
                _problems.Add($"173A ({language}): the last row is «{row?.Title}»");
            if (models.LlmNote != Loc.Text("Models.Llm.SlowerOnThisCard") || models.LlmNoteIsMemory) _problems.Add($"173A ({language}): note «{models.LlmNote}»");
            if (models.Instead?.Id != Small) _problems.Add($"173A ({language}): the model in its place is {models.Instead?.Id}");
            if (models.DownloadRows.Any(r => r.NotDownloaded)) _problems.Add($"173A ({language}): a row not downloaded on a 32 GB PC");
            if (row is not { HasNoteBelow: true }) _problems.Add($"173A ({language}): the row keeps its line above the note");
            Shot($"173A-primer-inicio-{language}");

            models = await ModelsPageAsync();
            var qwen4 = Card(models, Qwen4);
            var small = Card(models, Small);
            if (qwen4 is not { IsRecommended: true, ShowSlowNote: true, ShowMemoryNote: false, IsActive: true }) _problems.Add($"172A ({language}): Qwen4's card");
            if (small is not { IsRecommended: false, IsSuggested: false, ShowSlowNote: false, ShowDownload: true }) _problems.Add($"172A ({language}): the 4B's card");
            if (models.LlmItems.OfType<LlmCard>().FirstOrDefault()?.Dto.Id != Qwen4) _problems.Add($"172A ({language}): Qwen4 is not the first card");
            if (qwen4?.Description != Loc.Text("Models.Llm.Qwen4.Text") || small?.Description != Loc.Text("Models.Llm.Qwen35.Text"))
                _problems.Add($"172A ({language}): descriptions «{qwen4?.Description}» «{small?.Description}»");
            await TallShotAsync($"172A-modelos-{language}");
            await ExtraMemoryAsync(models, language);
            await WebRequestsAsync(models, language);
        }

        // «Descargar Qwen 3.5 4B en su lugar» (173 A) switches the download to the 4B.
        await SetLanguageAsync(Languages.Spanish);
        var step = await FirstStartModelsAsync();
        await ExecuteAsync(step.UseCommand, step.Instead?.Id, "173A «en su lugar»");
        if (step.DownloadRows.LastOrDefault()?.Llm?.Id != Small || step.DownloadRows.LastOrDefault()?.Title != "Qwen 3.5 4B" || step.LlmNote is not null || step.Instead is not null)
            _problems.Add($"173A: after «en su lugar» the row is «{step.DownloadRows.LastOrDefault()?.Title}», note «{step.LlmNote}»");
        Shot("173A-primer-inicio-4b-es");
    }

    /// <summary>202 A (D259, D266): «Memoria extra» in the active model strip, 2 GB until a step is chosen; the Host keeps the choice.</summary>
    /// <summary>D283 (234 B): «Peticiones a internet» under the extra memory, 30 until a step is chosen; the Host keeps the choice.</summary>
    async Task WebRequestsAsync(ModelsState models, string language)
    {
        var labels = string.Join(" ", models.WebRequestsSteps.Select(s => s.Label));
        if (labels != "30 50 100 200 " + Loc.Text("Models.WebRequests.NoLimit")) _problems.Add($"234B ({language}): the steps are «{labels}»");
        if (models.WebRequestsSteps.Single(s => s.IsChecked).Requests != 30 || models.WebRequestsNote != Loc.Text("Models.WebRequests.Note")) _problems.Add($"234B ({language}): not 30 at first");
        models.WebRequestsSteps[4].IsChecked = true;
        await Settle(800);
        if ((await Client.ModelsAsync()).WebRequests != 0 || models.WebRequestsNote != Loc.Text("Models.WebRequests.Note.NoLimit")) _problems.Add($"234B ({language}): «Sin límite» did not reach the Host");
        await TallShotAsync($"234B-peticiones-{language}");
        models.WebRequestsSteps[0].IsChecked = true;
        await Settle(800);
        if ((await Client.ModelsAsync()).WebRequests != 30) _problems.Add($"234B ({language}): back to 30 did not reach the Host");
    }

    async Task ExtraMemoryAsync(ModelsState models, string language)
    {
        var recommended = Loc.Format("Models.ExtraMemory.Recommended", ("size", "2 GB"));
        var labels = string.Join(" ", models.ExtraMemorySteps.Select(s => s.Label));
        if (labels != Loc.Text("Models.ExtraMemory.None") + " 1 GB 2 GB 4 GB 8 GB") _problems.Add($"202A ({language}): the steps are «{labels}»");
        if (models.ExtraMemorySteps.Single(s => s.IsChecked).Mib != 2048 || models.ExtraMemoryNote != recommended)
            _problems.Add($"202A ({language}): not 2 GB at first, «{models.ExtraMemoryNote}»");
        models.ExtraMemorySteps[4].IsChecked = true;
        await Settle(800);
        if ((await Client.ModelsAsync()).ExtraMemoryMib != 8192 || models.ExtraMemorySteps.Single(s => s.IsChecked).Mib != 8192)
            _problems.Add($"202A ({language}): 8 GB did not reach the Host");
        await TallShotAsync($"202A-memoria-extra-8-{language}");
        models.ExtraMemorySteps[2].IsChecked = true;
        await Settle(800);
        if ((await Client.ModelsAsync()).ExtraMemoryMib != 2048) _problems.Add($"202A ({language}): back to 2 GB did not reach the Host");
    }

    // ------------------------------------------------------------------ 16 GiB: 174 B

    async Task LowMemoryAsync()
    {
        foreach (var language in new[] { Languages.Spanish, Languages.English })
        {
            await SetLanguageAsync(language);
            var models = await FirstStartModelsAsync();
            var need = Loc.Format("Models.Llm.SystemMemoryShort", ("need", "32 GB"), ("have", "16 GB"));
            var skipped = models.DownloadRows.SingleOrDefault(r => r.NotDownloaded);
            if (skipped is not { Llm.Id: Qwen4 } || skipped.Note != need || skipped.StateText != Loc.Text("FirstStart.Models.NotDownloaded"))
                _problems.Add($"174B ({language}): the recommended row «{skipped?.Title}» «{skipped?.Note}» «{skipped?.StateText}»");
            var active = models.DownloadRows.LastOrDefault();
            if (active is not { Llm.Id: Small, IsSuggested: true } || active.Title != "Qwen 3.5 4B") _problems.Add($"174B ({language}): the active row «{active?.Title}»");
            if (models.LlmNote is not null) _problems.Add($"174B ({language}): a note under the 4B «{models.LlmNote}»");
            Shot($"174B-primer-inicio-{language}");

            models = await ModelsPageAsync();
            var qwen4 = Card(models, Qwen4);
            var small = Card(models, Small);
            if (qwen4 is not { IsRecommended: true, ShowMemoryNote: true, ShowSlowNote: false, IsActive: false } || qwen4.MemoryNote != need)
                _problems.Add($"174B ({language}): Qwen4's card «{qwen4?.MemoryNote}»");
            if (small is not { IsSuggested: true, IsRecommended: false, IsActive: true }) _problems.Add($"174B ({language}): the 4B's card");
            await TallShotAsync($"174B-modelos-{language}");

            // Chosen anyway (the mockup's Models page): Qwen4 active with its note, the 4B suggested with «Descargar y usar».
            await ExecuteAsync(models.DownloadCommand, qwen4, $"174B ({language}) «Descargar y usar»");
            qwen4 = Card(models, Qwen4);
            small = Card(models, Small);
            if (qwen4 is not { IsActive: true, ShowMemoryNote: true } || small is not { IsSuggested: true, ShowDownload: true })
                _problems.Add($"174B ({language}): after «Descargar y usar» on Qwen4");
            await TallShotAsync($"174B-modelos-recomendado-igualmente-{language}");

            // The first start with Qwen4 chosen anyway: its memory note under it, and the 4B to go back to.
            models = await FirstStartModelsAsync();
            if (!models.LlmNoteIsMemory || models.LlmNote != need || models.Instead?.Id != Small || models.DownloadRows.Any(r => r.NotDownloaded))
                _problems.Add($"174B ({language}): the first start with Qwen4 chosen anyway «{models.LlmNote}» {models.Instead?.Id}");
            Shot($"174B-primer-inicio-igualmente-{language}");
            await ExecuteAsync(models.UseCommand, Small, $"174B ({language}) back to the 4B");
            if (models.DownloadRows.LastOrDefault()?.Llm?.Id != Small) _problems.Add($"174B ({language}): back to the 4B");
        }
    }

    // ------------------------------------------------------------------ an update with the 4B active: 175 A

    async Task UpdatedAsync()
    {
        foreach (var language in new[] { Languages.Spanish, Languages.English })
        {
            await SetLanguageAsync(language);
            _shell.ShowProjects();
            await _shell.Models.RefreshAsync();
            await Settle(1500);
            if (_shell.Models.Dto is not { OfferRecommended: true } dto) { _problems.Add($"175A ({language}): the Host does not offer the recommended model"); return; }
            if (dto.Llms.SingleOrDefault(l => l.Active)?.Id != Small) _problems.Add($"175A ({language}): the 4B is not active after the update");
            Shot($"175A-proyectos-{language}");
            await ShotDialogAsync($"175A-aviso-{language}", new OfferRecommendedDialog(_shell, dto));
        }

        // «Descargar y usar»: the 4B stays active while Qwen4 downloads, which becomes active when it is there.
        var after = await Client.DownloadAndUseLlmAsync(Qwen4);
        _shell.Models.ApplyResult(after);
        if (after.OfferRecommended || after.Llms.SingleOrDefault(l => l.Active)?.Id != Small || after.Llms.SingleOrDefault(l => l.Id == Qwen4) is not { ActivatesWhenReady: true })
            _problems.Add("175A: after «Descargar y usar» the 4B should stay active and Qwen4 wait for its download");
        foreach (var language in new[] { Languages.Spanish, Languages.English })
        {
            await SetLanguageAsync(language);
            var models = await ModelsPageAsync();
            var qwen4 = Card(models, Qwen4);
            if (qwen4 is not { ActivatesWhenReady: true, ShowDownload: false, ShowDownloadBar: true, IsActive: false })
                _problems.Add($"175A ({language}): Qwen4's card while it downloads to become active");
            await TallShotAsync($"175A-descargando-para-usar-{language}");
        }
    }

    // ------------------------------------------------------------------ the catalog's files and their downloads

    sealed record CatalogFileInfo(string Url, string Path, long Size);

    /// <summary>Every file of the Engine's embedded catalog, read through reflection: the Engine grants this tool no access.</summary>
    static List<CatalogFileInfo> CatalogFiles()
    {
        static object Prop(object target, string name) =>
            target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(target)!;
        var catalog = EngineTypes.Get("Infrastructure.Models.ModelCatalog")
            .GetMethod("LoadEmbedded", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(null, null)!;
        var files = new List<CatalogFileInfo>();
        foreach (var list in new[] { "Packages", "Llms" })
            foreach (var item in (IEnumerable)Prop(catalog, list))
                foreach (var file in (IEnumerable)Prop(item, "Files"))
                    files.Add(new((string)Prop(file, "Url"), (string)Prop(file, "Path"), (long)Prop(file, "Size")));
        return files;
    }

    /// <summary>Each catalog file as zeros at about 6 MB/s: the download moves, never ends while the renders run, and nothing leaves this
    /// process.</summary>
    sealed class ZerosHandler(Dictionary<string, long> sizes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var from = request.Headers.Range?.Ranges.First().From ?? 0;
            var size = sizes.GetValueOrDefault(request.RequestUri!.ToString(), 1_000_000);
            var response = new HttpResponseMessage(from > 0 ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new StreamContent(new Zeros(size - from)) };
            response.Content.Headers.ContentLength = size - from;
            return Task.FromResult(response);
        }
    }

    sealed class Zeros(long length) : Stream
    {
        long _position;
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get => _position; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Delay(10, cancellationToken);
            var n = (int)Math.Min(Math.Min(buffer.Length, 65_536), length - _position);
            if (n <= 0) return 0;
            buffer.Span[..n].Clear();
            _position += n;
            return n;
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
