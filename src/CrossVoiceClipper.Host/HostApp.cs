using System.Reflection;
using System.Text.Json;
using System.Threading.Channels;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.AspNetCore.Http.Json;

namespace CrossVoiceClipper.Host;

public sealed class ClipperHostOptions
{
    /// <summary>The Windows desktop's transport: a named pipe only the current user can open (S0).</summary>
    public string? PipeName { get; init; }
    /// <summary>L1 (D140, D145): the loopback transport for a browser on the same PC, on 127.0.0.1 with a per-start key
    /// (<see cref="LoopbackGate"/>). Exactly one of this and <see cref="PipeName"/> is set.</summary>
    public bool Loopback { get; init; }
    public required EngineOptions Engine { get; init; }
}

/// <summary>The Host's local API, over a current-user named pipe (the Windows desktop) or, since L1, over loopback HTTP with
/// its protections (the web installation). Typed Engine errors become <see cref="ApiErrorDto"/> responses and are written
/// to diagnostics.</summary>
public static class HostApp
{
    public static string Version { get; } =
        typeof(HostApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    public static WebApplication Build(ClipperHostOptions options, string[]? args = null)
    {
        if (options.Loopback == (options.PipeName is not null))
            throw new ArgumentException("A Host listens either on a named pipe or on loopback HTTP.", nameof(options));
        var builder = WebApplication.CreateSlimBuilder(args ?? []);
        builder.Logging.ClearProviders();
        LoopbackGate? gate = null;
        if (options.PipeName is { } pipe)
        {
            // Kestrel's named pipes exist only on Windows; elsewhere the Host uses loopback HTTP.
            if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The named pipe is the Windows desktop's transport.");
            builder.WebHost.UseNamedPipes(pipes => pipes.CurrentUserOnly = true);
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.ListenNamedPipe(pipe));
        }
        else
        {
            gate = new LoopbackGate();
            builder.Services.AddSingleton(gate);
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(System.Net.IPAddress.Loopback, 0));
        }
        builder.Services.Configure<JsonOptions>(json =>
        {
            foreach (var converter in HostClient.Json.Converters) json.SerializerOptions.Converters.Add(converter);
        });
        // Malformed requests reach the middleware below as typed request.invalid errors.
        builder.Services.Configure<RouteHandlerOptions>(routes => routes.ThrowOnBadRequest = true);
        var engine = new ClipperEngine(options.Engine);
        var hub = new EventHub();
        engine.EventRaised += hub.Publish;
        builder.Services.AddSingleton(engine);
        builder.Services.AddSingleton(hub);

        var app = builder.Build();
        // L1: the loopback transport's checks come before anything else answers.
        if (gate is not null) app.Use(gate.InvokeAsync);
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch (ClipperException ex)
            {
                await Fail(context, engine, ex.Code, ex.Args, ex.Detail, Status(ex.Code));
            }
            catch (BadHttpRequestException ex)
            {
                await Fail(context, engine, ErrorCodes.InvalidRequest, null, ex.Message, StatusCodes.Status400BadRequest);
            }
            catch (JsonException ex)
            {
                await Fail(context, engine, ErrorCodes.InvalidRequest, null, ex.Message, StatusCodes.Status400BadRequest);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await Fail(context, engine, ErrorCodes.Unexpected, null, ex.ToString(), StatusCodes.Status500InternalServerError);
            }
        });
        Map(app, engine, hub);
        // Stop downloads and child processes (llama-server, the inference process) on exit.
        app.Lifetime.ApplicationStopping.Register(() => engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(20)));
        engine.Log(DiagnosticLevels.Info, EventCodes.HostStarted, ClipperException.Arg("version", Version));
        return app;
    }

    static void Map(WebApplication app, ClipperEngine engine, EventHub hub)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/status", () => new StatusDto(Version, ApiInfo.Version, Environment.ProcessId));

        api.MapGet("/settings", () => engine.GetSettings());
        api.MapPut("/settings/language", (LanguageRequest request) => engine.SetLanguage(request.Language));
        api.MapPost("/first-start", (FirstStartRequest request) => engine.CompleteFirstStart(request));

        api.MapGet("/library", () => engine.GetLibrary());
        api.MapPost("/library/check", (LibraryCheckRequest request) => engine.CheckLibrary(request.Path));
        api.MapPost("/library/change", (LibraryChangeRequest request) => engine.ChangeLibrary(request));
        api.MapPost("/library/recovery/dismiss", () => engine.DismissLibraryRecovery());

        api.MapGet("/projects", () => engine.ListProjects());
        api.MapPost("/projects", (ProjectCreateRequest request) => engine.CreateProject(request.Name, request.TemplateId));
        api.MapGet("/projects/suggested-template", () => Results.Json(engine.SuggestedTemplateId(), HostClient.Json));
        api.MapGet("/projects/{id:guid}", (Guid id) => engine.GetProject(id));
        api.MapPost("/projects/{id:guid}/open", (Guid id) => engine.OpenProject(id));
        api.MapPut("/projects/{id:guid}/name", (Guid id, ProjectNameRequest request) => engine.RenameProject(id, request.Name));
        api.MapGet("/projects/{id:guid}/delete-check", (Guid id) => engine.CheckDelete(id));
        api.MapDelete("/projects/{id:guid}", (Guid id, bool? permanent) =>
        {
            engine.DeleteProject(id, permanent == true);
            return Results.NoContent();
        });

        api.MapGet("/projects/{id:guid}/categories", (Guid id) => engine.GetProjectCategories(id));
        api.MapPut("/projects/{id:guid}/template", (Guid id, ProjectTemplateRequest request) => engine.SetProjectTemplate(id, request.TemplateId));
        api.MapPut("/projects/{id:guid}/categories/{categoryId}", (Guid id, string categoryId, CategorySwitchRequest request) =>
            engine.SetCategoryEnabled(id, categoryId, request.Enabled));
        api.MapPost("/projects/{id:guid}/categories/enable-all", (Guid id) => engine.EnableAllCategories(id));
        api.MapPut("/projects/{id:guid}/audio", (Guid id, ProjectAudioRequest request) => engine.SetProjectAudio(id, request.NoiseReduction));

        api.MapPost("/projects/{id:guid}/close", (Guid id) =>
        {
            engine.CloseProject(id);
            return Results.NoContent();
        });
        api.MapGet("/projects/{id:guid}/sources", (Guid id) => engine.GetSources(id));
        api.MapPost("/projects/{id:guid}/sources", (Guid id, SourceAddRequest request) => engine.AddSources(id, request));
        api.MapDelete("/projects/{id:guid}/sources/{sourceId:guid}", (Guid id, Guid sourceId) => engine.RemoveSource(id, sourceId));
        api.MapPost("/projects/{id:guid}/sources/{sourceId:guid}/retry", (Guid id, Guid sourceId) => engine.RetrySource(id, sourceId));
        api.MapPut("/projects/{id:guid}/sources/{sourceId:guid}/language", (Guid id, Guid sourceId, SourceLanguageRequest request) =>
            engine.SetSourceLanguage(id, sourceId, request));
        api.MapPut("/projects/{id:guid}/sources/{sourceId:guid}/range", (Guid id, Guid sourceId, SourceRangeRequest request) =>
            engine.SetSourceRange(id, sourceId, request));
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/waveform", (Guid id, Guid itemId, int? bins) =>
            engine.GetWaveform(id, itemId, bins ?? 1000));
        // A piece of the copy to listen to, decoded exactly: 48 kHz mono 16-bit samples.
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/audio", async (Guid id, Guid itemId, long start, long length, CancellationToken cancellation) =>
            Results.Bytes(await engine.GetAudioAsync(id, itemId, start, length, cancellation), "application/octet-stream"));
        api.MapPost("/links/check", (LinkCheckRequest request, CancellationToken cancellation) => engine.CheckLinkAsync(request.Url, cancellation));
        // S9 (D129, 91 A): the audio tracks of what is about to be added, and a piece of one to listen to.
        api.MapPost("/projects/{id:guid}/sources/tracks", (Guid id, TrackProbeRequest request, CancellationToken cancellation) =>
            engine.ProbeTracksAsync(id, request, cancellation));
        api.MapPost("/tracks/audio", async (TrackAudioRequest request, CancellationToken cancellation) =>
            Results.Bytes(await engine.TrackAudioAsync(request, cancellation), "application/octet-stream"));

        // S4: preparation and voices.
        api.MapGet("/projects/{id:guid}/voices", (Guid id, int? pool, Guid? item) => engine.GetVoices(id, pool ?? 24, item));
        api.MapPost("/projects/{id:guid}/voices", (Guid id, VoiceCreateRequest request) => engine.AddVoice(id, request));
        api.MapGet("/projects/{id:guid}/voices/{voiceId:guid}", (Guid id, Guid voiceId) => engine.GetVoice(id, voiceId));
        api.MapPut("/projects/{id:guid}/voices/{voiceId:guid}/name", (Guid id, Guid voiceId, VoiceNameRequest request) => engine.RenameVoice(id, voiceId, request));
        api.MapDelete("/projects/{id:guid}/voices/{voiceId:guid}", (Guid id, Guid voiceId) =>
        {
            engine.RemoveVoice(id, voiceId);
            return Results.NoContent();
        });
        api.MapPut("/projects/{id:guid}/voices/{voiceId:guid}/strictness", (Guid id, Guid voiceId, VoiceStrictnessRequest request) =>
            engine.SetVoiceStrictness(id, voiceId, request));
        api.MapGet("/projects/{id:guid}/voices/{voiceId:guid}/count", (Guid id, Guid voiceId, double min, double margin) =>
            engine.GetVoiceCount(id, voiceId, min, margin));
        api.MapPut("/projects/{id:guid}/phrases/{phraseId}/label", (Guid id, string phraseId, PhraseLabelRequest request) =>
        {
            engine.SetPhraseLabel(id, phraseId, request);
            return Results.NoContent();
        });
        api.MapPut("/projects/{id:guid}/sources/items/{itemId:guid}/answer", (Guid id, Guid itemId, SourceAnswerRequest request) =>
        {
            engine.AnswerSource(id, itemId, request);
            return Results.NoContent();
        });
        api.MapPost("/projects/{id:guid}/sources/items/{itemId:guid}/decline-single", (Guid id, Guid itemId) =>
        {
            engine.DeclineSingleVoice(id, itemId);
            return Results.NoContent();
        });

        // S5: extraction and the Library.
        api.MapGet("/projects/{id:guid}/extraction", (Guid id) => engine.GetExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/start", (Guid id) => engine.StartExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/pause", (Guid id) => engine.PauseExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/resume", (Guid id) => engine.ResumeExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/cancel", (Guid id) => engine.CancelExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/retry-failed", (Guid id) => engine.RetryFailedExtraction(id));
        api.MapPost("/projects/{id:guid}/sources/items/{itemId:guid}/reextract", (Guid id, Guid itemId) => engine.Reextract(id, itemId));
        api.MapGet("/projects/{id:guid}/extraction/items/{iid:guid}/console", (Guid id, Guid iid) => engine.GetExtractionConsole(id, iid));
        api.MapGet("/projects/{id:guid}/clips", (Guid id) => engine.GetClips(id));
        // A piece of a clip's master: 48 kHz mono 16-bit samples, at most 30 s.
        api.MapGet("/projects/{id:guid}/clips/{clipId}/audio", (Guid id, string clipId, long start, long length) =>
            Results.Bytes(engine.ReadClipAudio(id, clipId, start, length), "application/octet-stream"));

        // S7: editing in the Library (D106, D108–D112).
        api.MapPost("/projects/{id:guid}/clips/{clipId}/save", (Guid id, string clipId, ClipSaveRequest request, CancellationToken cancellation) =>
            engine.SaveClipAsync(id, clipId, request, cancellation));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/reject", (Guid id, string clipId) => engine.RejectClip(id, clipId));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/recover", (Guid id, string clipId) => engine.RecoverClip(id, clipId));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/undo", (Guid id, string clipId) => engine.UndoClip(id, clipId));
        api.MapPost("/projects/{id:guid}/clips/reclassify", (Guid id) => engine.RequestReclassify(id));
        api.MapPost("/projects/{id:guid}/clips/reextract", (Guid id, LibraryReextractRequest request) => engine.ReextractLibrary(id, request));

        // S8: exports (D116–D121).
        api.MapGet("/exports/profiles", () => engine.ListExportProfiles());
        api.MapPost("/exports/profiles", (ExportProfileRequest request) => engine.CreateExportProfile(request));
        api.MapPut("/exports/profiles/{profileId}", (string profileId, ExportProfileRequest request) => engine.UpdateExportProfile(profileId, request));
        api.MapDelete("/exports/profiles/{profileId}", (string profileId) =>
        {
            engine.DeleteExportProfile(profileId);
            return Results.NoContent();
        });
        api.MapGet("/exports/folder", () => engine.GetExportFolder());
        api.MapPut("/exports/folder", (ExportFolderRequest request) => engine.SetExportFolder(request.Path));
        api.MapGet("/projects/{id:guid}/export", (Guid id) => engine.GetExportState(id));
        api.MapPost("/projects/{id:guid}/export/preview", (Guid id, ExportRequest request) => engine.PreviewExport(id, request));
        api.MapPost("/projects/{id:guid}/export/start", (Guid id, ExportRequest request) => engine.StartExport(id, request));
        api.MapPost("/projects/{id:guid}/export/cancel", (Guid id) => Results.Json(engine.CancelExport(id), HostClient.Json));

        api.MapGet("/settings/processing", () => engine.GetProcessingSettings());
        api.MapPut("/settings/processing", (ProcessingSettingsDto request) => engine.SetProcessingSettings(request));

        api.MapGet("/templates", () => engine.ListTemplates());
        api.MapPost("/templates", (TemplateCreateRequest request) => engine.CreateTemplate(request));
        api.MapGet("/templates/{id}", (string id) => engine.GetTemplate(id));
        api.MapPut("/templates/{id}/name", (string id, TemplateNameRequest request) => engine.RenameTemplate(id, request.Name));
        api.MapDelete("/templates/{id}", (string id) =>
        {
            engine.DeleteTemplate(id);
            return Results.NoContent();
        });
        api.MapPost("/templates/{id}/categories", (string id, CategoryAddRequest request) => engine.AddCategory(id, request));
        api.MapPut("/templates/{id}/categories/{categoryId}", (string id, string categoryId, CategoryUpdateRequest request) =>
            engine.UpdateCategory(id, categoryId, request));
        api.MapDelete("/templates/{id}/categories/{categoryId}", (string id, string categoryId) => engine.RemoveCategory(id, categoryId));
        api.MapPost("/templates/{id}/builtin-update/accept", (string id) => engine.AcceptBuiltInUpdate(id));
        api.MapPost("/templates/{id}/builtin-update/keep", (string id) => engine.KeepBuiltInEdits(id));
        api.MapPost("/templates/{id}/categories/{categoryId}/suggestion", (string id, string categoryId, ApplySuggestionRequest request) =>
            engine.ApplySuggestion(id, categoryId, request.SuggestionId));
        api.MapGet("/categories/suggestions", () => engine.GetCategorySuggestions());

        api.MapGet("/models", (bool? refresh) => engine.GetModels(refresh == true));
        api.MapPost("/models/start", () => engine.StartModels());
        api.MapPost("/models/pause", () => engine.PauseModels());
        api.MapPost("/models/llms/{id}/activate", (string id) => engine.ActivateLlm(id));
        api.MapPost("/models/llms/import", (LlmImportRequest request) => engine.ImportLlm(request.Path));
        api.MapDelete("/models/llms/{id}", (string id) => engine.RemoveLlm(id));
        api.MapPost("/models/llm/load", (CancellationToken cancellation) => engine.LoadLlmAsync(cancellation));
        api.MapPost("/models/llm/release", () => engine.ReleaseLlmAsync());
        api.MapPost("/models/gpu", (GpuChoiceRequest request) => engine.ChooseGpuAsync(request.Uuid));

        api.MapGet("/diagnostics", () => engine.ReadDiagnostics());
        api.MapGet("/diagnostics/folder", () => Results.Json(engine.DiagnosticsFolder, HostClient.Json));
        api.MapGet("/diagnostics/errors", (DateTimeOffset since) => Results.Json(engine.CountErrorsSince(since), HostClient.Json));

        // S10: error reports (D134, D138); a report is sent only by «Enviar informe».
        api.MapPost("/reports/preview", (ReportPreviewRequest request) => engine.PreviewReport(request));
        api.MapPost("/reports/send", (ReportSendRequest request, CancellationToken cancellation) => engine.SendReportAsync(request, cancellation));
        api.MapGet("/reports/sent", () => engine.SentReports());
        api.MapPost("/diagnostics", (DiagnosticReportRequest request) =>
        {
            engine.Report(request.Events);
            return Results.NoContent();
        });

        api.MapGet("/events", async (HttpContext context, CancellationToken cancellation) =>
        {
            context.Response.Headers.ContentType = "text/event-stream";
            context.Response.Headers.CacheControl = "no-cache";
            await context.Response.WriteAsync(": connected\n\n", cancellation);
            await context.Response.Body.FlushAsync(cancellation);
            var reader = hub.Subscribe(cancellation);
            try
            {
                await foreach (var item in reader.ReadAllAsync(cancellation))
                {
                    await context.Response.WriteAsync("data: " + JsonSerializer.Serialize(item, HostClient.Json) + "\n\n", cancellation);
                    await context.Response.Body.FlushAsync(cancellation);
                }
            }
            catch (OperationCanceledException) { }
        });
    }

    static int Status(string code) => code switch
    {
        ErrorCodes.ProjectNotFound or ErrorCodes.ModelsLlmNotFound or ErrorCodes.TemplateNotFound or ErrorCodes.CategoryNotFound
            or ErrorCodes.SourceNotFound or ErrorCodes.VoiceNotFound or ErrorCodes.PhraseNotFound or ErrorCodes.ExportProfileNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.Unexpected or ErrorCodes.StorageFailed => StatusCodes.Status500InternalServerError,
        ErrorCodes.InvalidRequest or ErrorCodes.LanguageUnsupported or ErrorCodes.LibraryPathInvalid
            or ErrorCodes.ProjectNameEmpty or ErrorCodes.ProjectNameTooLong or ErrorCodes.ProjectNameInvalid
            or ErrorCodes.ModelsImportInvalid or ErrorCodes.ModelsImportPartMissing or ErrorCodes.SettingsOutOfRange or ErrorCodes.TemplateNameEmpty
            or ErrorCodes.TemplateNameTooLong or ErrorCodes.CategoryNameEmpty or ErrorCodes.CategoryNameTooLong
            or ErrorCodes.CategoryNameInvalid or ErrorCodes.SourcePathInvalid or ErrorCodes.SourceFileUnsupported
            or ErrorCodes.SourceRangeInvalid or ErrorCodes.SourceLanguageUnsupported or ErrorCodes.LinkInvalid
            or ErrorCodes.VoiceNameEmpty or ErrorCodes.VoiceNameTooLong or ErrorCodes.VoiceNameInvalid
            or ErrorCodes.ExportProfileNameEmpty or ErrorCodes.ExportProfileNameTooLong or ErrorCodes.ExportProfileInvalid
            or ErrorCodes.ExportProfileNameInvalid or ErrorCodes.ReportInvalid => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status409Conflict,
    };

    static async Task Fail(HttpContext context, ClipperEngine engine, string code, IReadOnlyDictionary<string, string>? args, string? detail, int status)
    {
        var level = status >= 500 ? DiagnosticLevels.Error : IsUserInput(code) ? DiagnosticLevels.Info : DiagnosticLevels.Error;
        engine.Log(level, code, args, detail);
        if (context.Response.HasStarted) return;
        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ApiErrorDto(code, args ?? new Dictionary<string, string>(), detail), HostClient.Json);
    }

    // Validation answers to what the user typed are recorded, but not as errors.
    static bool IsUserInput(string code) => code is ErrorCodes.ProjectNameEmpty or ErrorCodes.ProjectNameTooLong
        or ErrorCodes.ProjectNameInvalid or ErrorCodes.ProjectNameTaken or ErrorCodes.ProjectFolderExists
        or ErrorCodes.RecycleBinTooLarge or ErrorCodes.RecycleBinUnavailable or ErrorCodes.ModelsImportInvalid or ErrorCodes.ModelsImportPartMissing
        or ErrorCodes.ModelsLlmInUse or ErrorCodes.TemplateNameEmpty or ErrorCodes.TemplateNameTooLong or ErrorCodes.TemplateNameTaken
        or ErrorCodes.CategoryNameEmpty or ErrorCodes.CategoryNameTooLong or ErrorCodes.CategoryNameInvalid or ErrorCodes.CategoryNameTaken
        or ErrorCodes.TemplateEmpty or ErrorCodes.TemplateLastCategory or ErrorCodes.ProjectLastCategory or ErrorCodes.SettingsOutOfRange
        or ErrorCodes.TemplateReadOnly or ErrorCodes.SourcePathInvalid or ErrorCodes.SourceFileUnsupported
        or ErrorCodes.SourceFolderEmpty or ErrorCodes.SourceDuplicate or ErrorCodes.SourceRangeInvalid or ErrorCodes.SourceRangeNotAllowed
        or ErrorCodes.SourceLanguageUnsupported or ErrorCodes.LinkInvalid or ErrorCodes.LinkUnsupportedSite
        or ErrorCodes.VoiceNameEmpty or ErrorCodes.VoiceNameTooLong or ErrorCodes.VoiceNameInvalid or ErrorCodes.VoiceNameTaken
        or ErrorCodes.ExportProfileNameEmpty or ErrorCodes.ExportProfileNameTooLong or ErrorCodes.ExportProfileNameTaken
        or ErrorCodes.ExportProfileInvalid or ErrorCodes.ExportProfileReadOnly or ErrorCodes.ExportProfileNameInvalid or ErrorCodes.ExportFolderInLibrary
        or ErrorCodes.ReportInvalid or ErrorCodes.ReportDraftExpired;
}

/// <summary>Fans engine events out to every connected event-stream client.</summary>
public sealed class EventHub
{
    readonly object _sync = new();
    readonly List<Channel<HostEventDto>> _subscribers = [];

    public ChannelReader<HostEventDto> Subscribe(CancellationToken cancellation)
    {
        var channel = Channel.CreateBounded<HostEventDto>(new BoundedChannelOptions(256) { FullMode = BoundedChannelFullMode.DropOldest });
        lock (_sync) _subscribers.Add(channel);
        cancellation.Register(() =>
        {
            lock (_sync) _subscribers.Remove(channel);
            channel.Writer.TryComplete();
        });
        return channel.Reader;
    }

    public void Publish(HostEventDto item)
    {
        lock (_sync)
        {
            foreach (var subscriber in _subscribers) subscriber.Writer.TryWrite(item);
        }
    }
}
