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
    /// <summary>L2 (D141): the built web client a loopback Host serves from its own origin; null or missing serves only the API.</summary>
    public string? WebRoot { get; init; }
    /// <summary>L2 (D144, D148 point 5): a loopback Host stops by itself once no tab has had the event stream open and no work has
    /// run for this long; null never stops.</summary>
    public TimeSpan? IdleStop { get; init; }
    /// <summary>L3.7 (D170): where the version notice reads the latest release; null reads <see cref="UpdateCheck.Source"/> (the
    /// repository from S11, or <c>CROSSVOICE_CLIPPER_RELEASES_URL</c>). A function that returns null reads nothing.</summary>
    public Func<Uri?>? UpdateSource { get; init; }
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
        if (options.PipeName is not null && !OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("The named pipe is the Windows desktop's transport.");
        // L2 (D147): one Clipper per data folder, whichever client; a second Host refuses to start with host.data_in_use.
        var instance = InstanceLock.Acquire(options.Engine.DataDirectory, TimeSpan.FromSeconds(3));
        try
        {
            return Build(options, args, instance);
        }
        catch
        {
            instance.Dispose();
            throw;
        }
    }

    static WebApplication Build(ClipperHostOptions options, string[]? args, InstanceLock instance)
    {
        var started = DateTimeOffset.UtcNow;
        try { started = new DateTimeOffset(System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()); }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or System.ComponentModel.Win32Exception) { }
        var builder = WebApplication.CreateSlimBuilder(args ?? []);
        builder.Logging.ClearProviders();
        LoopbackGate? gate = null;
        if (options.PipeName is { } pipe && OperatingSystem.IsWindows())
        {
            // Kestrel's named pipes exist only on Windows (checked above); elsewhere the Host uses loopback HTTP.
            builder.WebHost.UseNamedPipes(pipes => pipes.CurrentUserOnly = true);
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.ListenNamedPipe(pipe));
        }
        else
        {
            gate = new LoopbackGate(options.Engine.Time);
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
        // Created by the container, so it is disposed with the app, which frees the data folder (L2).
        builder.Services.AddSingleton(_ => instance);
        var activity = new HostActivity();
        builder.Services.AddSingleton(activity);
        builder.Services.AddSingleton(new UpdateNotice(engine, options.UpdateSource ?? (() => UpdateCheck.Source())));

        var app = builder.Build();
        app.Services.GetRequiredService<InstanceLock>();
        // L1: the loopback transport's checks come before anything else answers.
        if (gate is not null) app.Use(gate.InvokeAsync);
        // L2 (D144): an API call in flight is work (a library move runs inside its request); the event stream is a tab.
        app.Use(async (context, next) =>
        {
            var counted = context.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal)
                && !context.Request.Path.StartsWithSegments("/api/events", StringComparison.Ordinal);
            if (counted) activity.Begin();
            try { await next(context); }
            finally { if (counted) activity.End(); }
        });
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
        // L2 (D141): the web client, from the Host's own origin, behind the loopback checks.
        var web = gate is not null && options.WebRoot is { } root && File.Exists(Path.Combine(root, "index.html"))
            ? new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.GetFullPath(root)) : null;
        if (web is not null)
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = web,
                OnPrepareResponse = file =>
                {
                    var headers = file.Context.Response.Headers;
                    // Vite names every built file after its content, so only the page itself must never be kept.
                    if (file.File.Name == "index.html") WebPage(file.Context);
                    else headers.CacheControl = file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache";
                },
            });
        }
        // L2 review: the web client follows the events on a WebSocket, which browsers do not count in their six connections per host
        // (one event stream per tab would block a seventh tab's calls).
        if (gate is not null) app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });
        // Routing after the static files, so a built file is served before the page's fallback matches its path.
        app.UseRouting();
        Map(app, engine, hub);
        if (web is not null)
        {
            app.MapFallback(async context =>
            {
                // An unknown API path is not the page: a client gets a plain 404.
                if (context.Request.Path.StartsWithSegments("/api", StringComparison.Ordinal) || !HttpMethods.IsGet(context.Request.Method))
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                WebPage(context);
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.SendFileAsync(web.GetFileInfo("index.html"));
            });
        }
        // Stop downloads and child processes (llama-server, the inference process) on exit.
        app.Lifetime.ApplicationStopping.Register(() => engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(20)));
        // L2: the event streams end as soon as the Host starts stopping, so a tab says at once that Clipper is closing instead of
        // waiting for the shutdown timeout (seen on Linux, where SIGTERM stops the Host in order).
        app.Lifetime.ApplicationStopping.Register(hub.DisconnectAll);
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            // L2: who holds the data folder, for the other client and for a web launcher (with the address and its secret). A note that
            // cannot be written is recorded and the Host goes on, its own stop included (review of L2).
            var endpoint = LoopbackGate.Endpoint(app);
            try
            {
                instance.Publish(new InstanceNoteDto(endpoint is null ? InstanceClients.Desktop : InstanceClients.Web, Environment.ProcessId, started,
                    endpoint?.Address.AbsoluteUri, endpoint?.Launcher));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                engine.Log(DiagnosticLevels.Warning, ErrorCodes.Unexpected, null, "host.json: " + ex.Message);
            }
            if (endpoint is not null && gate is not null && options.IdleStop is { } idle) _ = WatchIdleAsync(app, engine, hub, activity, gate, idle);
            // S11.2 (D182): with no tab open, the desktop app takes over: this Host stops (its work stops in order, as on any stop) and
            // the desktop's own Host resumes it. A tab open, a call in flight or a launch address not yet used keeps it in the browser.
            if (endpoint is not null && gate is not null)
                gate.HandOver = () =>
                {
                    if (hub.Count > 0 || activity.InFlight > 0 || gate.LaunchPending || app.Lifetime.ApplicationStopping.IsCancellationRequested) return false;
                    engine.Log(DiagnosticLevels.Info, EventCodes.HostHandedOver, ClipperException.Arg("working", engine.IsWorking ? "true" : "false"));
                    _ = Task.Run(app.Lifetime.StopApplication);
                    return true;
                };
        });
        engine.Log(DiagnosticLevels.Info, EventCodes.HostStarted, ClipperException.Arg("version", Version));
        return app;
    }

    /// <summary>The web client's page: never kept, and a content security policy that allows only this origin (its WebSocket
    /// named, since not every browser counts «ws:» as 'self').</summary>
    static void WebPage(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.CacheControl = "no-store";
        headers.ContentSecurityPolicy = "default-src 'self'; script-src 'self'; style-src 'self'; style-src-attr 'unsafe-inline'; img-src 'self' data:; "
            + $"font-src 'self'; connect-src 'self' ws://{context.Request.Host.Value}; media-src 'self' blob:; object-src 'none'; base-uri 'none'; "
            + "frame-ancestors 'none'; form-action 'self'";
    }

    /// <summary>L2 (D144, D148 point 5): the web Host stops by itself once no tab has had the event stream open, no API call has
    /// been in flight and the Engine has had no work for <paramref name="idle"/>. A tab that comes back after that finds Clipper
    /// closed (123 A).</summary>
    static async Task WatchIdleAsync(WebApplication app, ClipperEngine engine, EventHub hub, HostActivity activity, LoopbackGate gate, TimeSpan idle)
    {
        // A launch address given and not yet used (a browser still starting) counts too (review of L2).
        var stopping = app.Lifetime.ApplicationStopping;
        var step = TimeSpan.FromTicks(Math.Clamp(idle.Ticks / 10, TimeSpan.FromMilliseconds(50).Ticks, TimeSpan.FromSeconds(15).Ticks));
        var quietSince = (DateTimeOffset?)null;
        try
        {
            while (!stopping.IsCancellationRequested)
            {
                await Task.Delay(step, stopping);
                var quiet = hub.Count == 0 && activity.InFlight == 0 && !gate.LaunchPending && !engine.IsWorking;
                var now = DateTimeOffset.UtcNow;
                if (!quiet) { quietSince = null; continue; }
                quietSince ??= now;
                if (now - quietSince < idle) continue;
                // D154, D168: the time in seconds (10 by default); «minutes» stays for older readers of the event.
                engine.Log(DiagnosticLevels.Info, EventCodes.HostIdleStopped, new Dictionary<string, string>
                {
                    ["seconds"] = idle.TotalSeconds.ToString("0", System.Globalization.CultureInfo.InvariantCulture),
                    ["minutes"] = idle.TotalMinutes.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                });
                app.Lifetime.StopApplication();
                return;
            }
        }
        catch (OperationCanceledException) { }
    }

    static void Map(WebApplication app, ClipperEngine engine, EventHub hub)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/status", () => new StatusDto(Version, ApiInfo.Version, Environment.ProcessId));
        // L3.7 (D170): the version notice of the browser version, read once per start.
        api.MapGet("/update", (UpdateNotice notice) => notice.GetAsync());

        api.MapGet("/settings", () => engine.GetSettings());
        api.MapPut("/settings/language", (LanguageRequest request) => engine.SetLanguage(request.Language));
        api.MapPost("/first-start", (FirstStartRequest request) => engine.CompleteFirstStart(request));

        // L2 (D147 121 A): the folder browser the web client shows, and opening a folder in the system's file manager.
        api.MapGet("/files/places", () => engine.GetPlaces());
        api.MapPost("/files/list", (FolderListRequest request) => engine.ListFolder(request));
        api.MapPost("/files/folder", (FolderCreateRequest request) => engine.CreateFolder(request));
        api.MapPost("/files/reveal", (RevealRequest request) =>
        {
            engine.RevealFolder(request);
            return Results.NoContent();
        });

        api.MapGet("/library", () => engine.GetLibrary());
        api.MapPost("/library/check", (LibraryCheckRequest request) => engine.CheckLibrary(request.Path));
        api.MapPost("/library/change", (HttpContext context, LibraryChangeRequest request) => Long(context, engine, () => engine.ChangeLibrary(request)));
        api.MapPost("/library/recovery/dismiss", () => engine.DismissLibraryRecovery());

        api.MapGet("/projects", () => engine.ListProjects());
        api.MapPost("/projects", (ProjectCreateRequest request) => engine.CreateProject(request.Name, request.TemplateId));
        api.MapGet("/projects/suggested-template", () => Results.Json(engine.SuggestedTemplateId(), HostClient.Json));
        api.MapGet("/projects/{id:guid}", (Guid id) => engine.GetProject(id));
        // L3.2 (D156): a web tab names itself; the tab that opens a project takes the work, and the others are told.
        api.MapPost("/projects/{id:guid}/open", (HttpContext context, Guid id) =>
            Tab(context) is { } tab ? engine.OpenProjectInTab(id, tab) : engine.OpenProject(id));
        api.MapPost("/projects/{id:guid}/view", (HttpContext context, Guid id) =>
        {
            engine.ShowProjectInTab(id, Tab(context) ?? throw new ClipperException(ErrorCodes.InvalidRequest, "a web tab is needed"));
            return Results.NoContent();
        });
        api.MapGet("/projects/open", () => engine.GetOpenProject());
        api.MapPut("/projects/{id:guid}/name", (Guid id, ProjectNameRequest request) => engine.RenameProject(id, request.Name));
        // D254 (183 A): the project's cover; the clients ask with the key of ProjectDto.Cover, so a changed one is read again.
        api.MapGet("/projects/{id:guid}/cover", (HttpContext context, Guid id) =>
        {
            context.Response.Headers.CacheControl = context.Request.Query.ContainsKey("v") ? "private, max-age=86400" : "no-store";
            return Results.Bytes(engine.GetProjectCover(id), "image/png");
        });
        api.MapPut("/projects/{id:guid}/cover", (HttpContext context, Guid id) => engine.SetProjectCoverAsync(id, context.Request.Body, context.RequestAborted));
        api.MapDelete("/projects/{id:guid}/cover", (Guid id) => engine.RemoveProjectCover(id));
        // M5 (185 A, 186 A): what each part of a copy holds, the copy itself (which can take minutes on a drive that cannot share the
        // audio) and its «Cancelar».
        api.MapGet("/projects/{id:guid}/duplicate", (Guid id) => engine.GetDuplicateInfo(id));
        api.MapPost("/projects/{id:guid}/duplicate", (HttpContext context, Guid id, ProjectDuplicateRequest request) =>
            Long(context, engine, () => engine.DuplicateProject(id, request)));
        api.MapPost("/projects/{id:guid}/duplicate/cancel", (Guid id) =>
        {
            engine.CancelDuplicate(id);
            return Results.NoContent();
        });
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
        // D251: the project's «Igualar el volumen de los clips».
        api.MapPut("/projects/{id:guid}/level", (Guid id, ProjectLevelRequest request) => engine.SetProjectLevel(id, request.LevelVolume));

        api.MapPost("/projects/{id:guid}/close", (HttpContext context, Guid id) =>
        {
            if (Tab(context) is { } tab) engine.CloseProjectInTab(id, tab);
            else engine.CloseProject(id);
            return Results.NoContent();
        });
        api.MapGet("/projects/{id:guid}/sources", (Guid id) => engine.GetSources(id));
        api.MapPost("/projects/{id:guid}/sources", (Guid id, SourceAddRequest request) => engine.AddSources(id, request));
        // L3.2 (D157): a file dropped in the browser, its bytes as the body; any size.
        api.MapPost("/projects/{id:guid}/uploads", async (HttpContext context, Guid id, string? name) =>
        {
            if (context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
                limit.MaxRequestBodySize = null;
            return await engine.ReceiveUploadAsync(id, name, context.Request.Body, context.RequestAborted);
        });
        api.MapDelete("/projects/{id:guid}/sources/{sourceId:guid}", (Guid id, Guid sourceId) => engine.RemoveSource(id, sourceId));
        api.MapPost("/projects/{id:guid}/sources/{sourceId:guid}/retry", (Guid id, Guid sourceId) => engine.RetrySource(id, sourceId));
        // D235 (170 C): several files of a folder at once.
        api.MapPost("/projects/{id:guid}/sources/{sourceId:guid}/items/keep", (Guid id, Guid sourceId, SourceItemsRequest request) =>
            engine.KeepGoneItems(id, sourceId, request));
        api.MapPost("/projects/{id:guid}/sources/{sourceId:guid}/items/exclude", (Guid id, Guid sourceId, SourceItemsExcludeRequest request) =>
            engine.SetItemsExcluded(id, sourceId, request));
        api.MapPost("/projects/{id:guid}/sources/{sourceId:guid}/items/impact", (Guid id, Guid sourceId, SourceItemsRequest request) =>
            engine.GetItemsImpact(id, sourceId, request));
        api.MapPost("/projects/{id:guid}/sources/{sourceId:guid}/items/remove", (Guid id, Guid sourceId, SourceItemsRequest request) =>
            engine.RemoveItems(id, sourceId, request));
        api.MapPut("/projects/{id:guid}/sources/{sourceId:guid}/language", (Guid id, Guid sourceId, SourceLanguageRequest request) =>
            engine.SetSourceLanguage(id, sourceId, request));
        api.MapPut("/projects/{id:guid}/sources/{sourceId:guid}/range", (Guid id, Guid sourceId, SourceRangeRequest request) =>
            engine.SetSourceRange(id, sourceId, request));
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/waveform", (Guid id, Guid itemId, int? bins) =>
            engine.GetWaveform(id, itemId, bins ?? 1000));
        // A piece of the copy to listen to, decoded exactly: 48 kHz mono 16-bit samples; «clean=true» cleans it as a save cleans a clip (§13), and «echo=true» only
        // takes out the room's echo while that option is on (D318).
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/audio", async (Guid id, Guid itemId, long start, long length, bool? clean, bool? echo, CancellationToken cancellation) =>
            Results.Bytes(await engine.GetAudioAsync(id, itemId, start, length, cancellation, clean == true, echo == true), "application/octet-stream"));
        api.MapPost("/links/check", (LinkCheckRequest request, CancellationToken cancellation) => engine.CheckLinkAsync(request.Url, cancellation));
        // M2 (176 D, 177 A): a folder counted before it is added, outside the Engine's lock.
        api.MapPost("/projects/{id:guid}/sources/folder-check", (Guid id, SourceFolderCheckRequest request) => engine.CheckSourceFolder(id, request.Path));
        // S9 (D129, 91 A): the audio tracks of what is about to be added, and a piece of one to listen to.
        api.MapPost("/projects/{id:guid}/sources/tracks", (Guid id, TrackProbeRequest request, CancellationToken cancellation) =>
            engine.ProbeTracksAsync(id, request, cancellation));
        api.MapPost("/tracks/audio", async (TrackAudioRequest request, CancellationToken cancellation) =>
            Results.Bytes(await engine.TrackAudioAsync(request, cancellation), "application/octet-stream"));

        // S4: preparation and voices.
        // N2 (163 A): «Vídeo del momento»: a phrase's moment cut from its original, that MP4 for the web client's player (with ranges,
        // which a browser's video element asks for), and the original opened with the system's own program.
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/moment", (Guid id, Guid itemId, long start, long end, CancellationToken cancellation) =>
            engine.GetMomentVideoAsync(id, itemId, start, end, cancellation));
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/moment/video", async (Guid id, Guid itemId, long start, long end, CancellationToken cancellation) =>
            Results.File(await engine.GetMomentVideoFileAsync(id, itemId, start, end, cancellation), "video/mp4", enableRangeProcessing: true));
        // N2 (164 A): the phrases of the moment's window with their answers, «Otras frases de este momento».
        api.MapGet("/projects/{id:guid}/sources/items/{itemId:guid}/moment/phrases", (Guid id, Guid itemId, long start, long end) =>
            engine.GetMomentPhrases(id, itemId, start, end));
        api.MapPost("/projects/{id:guid}/sources/items/{itemId:guid}/open-original", (Guid id, Guid itemId) =>
        {
            engine.OpenOriginal(id, itemId);
            return Results.NoContent();
        });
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
        api.MapPut("/projects/{id:guid}/voices/{voiceId:guid}/named", (Guid id, Guid voiceId, VoiceNamedRequest request) => engine.SetVoiceNamed(id, voiceId, request));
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
        // D278 (225 A2): a voice I keep saying «No» to, named, undone or set aside.
        api.MapPost("/projects/{id:guid}/voices/new/name", (Guid id, NewVoiceNameRequest request) => engine.NameNewVoice(id, request));
        api.MapPost("/projects/{id:guid}/voices/{voiceId:guid}/new/undo", (Guid id, Guid voiceId) =>
        {
            engine.UndoNewVoice(id, voiceId);
            return Results.NoContent();
        });
        api.MapPost("/projects/{id:guid}/voices/new/aside", (Guid id, NewVoiceSetAsideRequest request) =>
        {
            engine.SetAsideNewVoice(id, request);
            return Results.NoContent();
        });

        // S5: extraction and the Library.
        api.MapGet("/projects/{id:guid}/extraction", (Guid id) => engine.GetExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/start", (Guid id) => engine.StartExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/pause", (Guid id) => engine.PauseExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/resume", (Guid id) => engine.ResumeExtraction(id));
        // M2 (178 B): the banner's «Pausar» and «Reanudar», for the sources' work and the extraction together.
        api.MapPost("/projects/{id:guid}/work/pause", (Guid id) => engine.PauseWork(id));
        api.MapPost("/projects/{id:guid}/work/resume", (Guid id) => engine.ResumeWork(id));
        api.MapPost("/projects/{id:guid}/extraction/cancel", (Guid id) => engine.CancelExtraction(id));
        api.MapPost("/projects/{id:guid}/extraction/retry-failed", (Guid id) => engine.RetryFailedExtraction(id));
        api.MapPost("/projects/{id:guid}/sources/items/{itemId:guid}/reextract", (Guid id, Guid itemId) => engine.Reextract(id, itemId));
        api.MapGet("/projects/{id:guid}/extraction/items/{iid:guid}/console", (Guid id, Guid iid) => engine.GetExtractionConsole(id, iid));
        // M2: «since» a revision the client shows, only what changed after it, when the Engine still remembers it.
        api.MapGet("/projects/{id:guid}/clips", (Guid id, long? since) => since is { } revision ? engine.GetClipsSince(id, revision) : engine.GetClips(id));
        // 227 A: the project's order of the Library's table.
        api.MapPut("/projects/{id:guid}/library/order", (Guid id, LibraryOrderDto order) => engine.SetLibraryOrder(id, order));
        // A piece of a clip's master: 48 kHz mono 16-bit samples, at most 30 s.
        api.MapGet("/projects/{id:guid}/clips/{clipId}/audio", (Guid id, string clipId, long start, long length) =>
            Results.Bytes(engine.ReadClipAudio(id, clipId, start, length), "application/octet-stream"));
        // D251: the gain a clip is played and exported with.
        api.MapGet("/projects/{id:guid}/clips/{clipId}/level", (Guid id, string clipId) => engine.ReadClipLevel(id, clipId));
        // The editor shows a cleaned clip: its cleaning is made ready, so the save does not wait for it to start. Not cancelled with the
        // request: a load stopped halfway would stop the inference process.
        api.MapPost("/projects/{id:guid}/clips/cleaning", async (Guid id) =>
        {
            await engine.ReadyCleaningAsync(CancellationToken.None);
            return Results.NoContent();
        });

        // S7: editing in the Library (D106, D108–D112).
        api.MapPost("/projects/{id:guid}/clips/{clipId}/save", (Guid id, string clipId, ClipSaveRequest request, CancellationToken cancellation) =>
            engine.SaveClipAsync(id, clipId, request, cancellation));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/reject", (Guid id, string clipId) => engine.RejectClip(id, clipId));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/recover", (Guid id, string clipId) => engine.RecoverClip(id, clipId));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/undo", (Guid id, string clipId) => engine.UndoClip(id, clipId));
        // M9.5 (D302): deleting clips already rejected.
        api.MapPost("/projects/{id:guid}/clips/delete/check", (Guid id, ClipIdsRequest request) => engine.CheckDeleteClips(id, request));
        api.MapPost("/projects/{id:guid}/clips/delete", (Guid id, ClipIdsRequest request) => engine.DeleteClips(id, request));
        api.MapPost("/projects/{id:guid}/clips/reclassify", (Guid id) => engine.RequestReclassify(id));
        api.MapPost("/projects/{id:guid}/clips/reextract", (Guid id, LibraryReextractRequest request) => engine.ReextractLibrary(id, request));

        // N2: the phrase composer (D212).
        api.MapGet("/projects/{id:guid}/composer", (Guid id) => engine.GetComposer(id));
        api.MapGet("/projects/{id:guid}/composer/voices/{voiceId:guid}/inventory", (Guid id, Guid voiceId) => engine.GetInventory(id, voiceId));
        api.MapGet("/projects/{id:guid}/composer/voices/{voiceId:guid}/word-kinds", (Guid id, Guid voiceId, CancellationToken cancellation) =>
            engine.GetWordKindsAsync(id, voiceId, cancellation));
        api.MapPost("/projects/{id:guid}/composer/propose", (Guid id, ComposerProposeRequest request, CancellationToken cancellation) =>
            engine.ProposeAsync(id, request, cancellation));
        api.MapGet("/projects/{id:guid}/composer/progress", (Guid id) => engine.GetComposerProgress(id));
        api.MapPost("/projects/{id:guid}/composer/pause", (Guid id) => engine.PauseComposer(id));
        api.MapPost("/projects/{id:guid}/composer/resume", (Guid id) => engine.ResumeComposer(id));
        api.MapPost("/projects/{id:guid}/composer/cancel", (Guid id) => engine.CancelComposer(id));
        api.MapPost("/projects/{id:guid}/composer/cover", (Guid id, ComposerLineRequest request) => engine.CoverLine(id, request));
        // The montage of a line: 48 kHz mono 16-bit samples, at most 30 s.
        api.MapPost("/projects/{id:guid}/composer/audio", async (Guid id, ComposerMontageRequest request, CancellationToken cancellation) =>
            Results.Bytes(await engine.PreviewMontageAsync(id, request, cancellation), "application/octet-stream"));
        api.MapPost("/projects/{id:guid}/composer/save", (Guid id, ComposerMontageRequest request, CancellationToken cancellation) =>
            engine.SaveComposedAsync(id, request, cancellation));
        api.MapPost("/projects/{id:guid}/clips/{clipId}/pieces", (Guid id, string clipId, ComposedPiecesRequest request, CancellationToken cancellation) =>
            engine.SetComposedPiecesAsync(id, clipId, request, cancellation));
        // D225: «?voice=» recomposes one character's lines only.
        api.MapPost("/projects/{id:guid}/composition/recompose", (Guid id, Guid? voice) => engine.Recompose(id, voice));
        api.MapGet("/projects/{id:guid}/composition/console", (Guid id) => engine.GetComposerConsole(id));
        api.MapPut("/projects/{id:guid}/composition", (Guid id, ProjectCompositionRequest request) => engine.SetProjectComposition(id, request.Composition));
        api.MapPost("/settings/composer-notice", () => engine.DismissComposerNotice());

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
        // M1 (D245, D247, 175 A): the offer after an update: download and use once downloaded, or «Ahora no».
        api.MapPost("/models/llms/{id}/download-and-use", (string id) => engine.DownloadAndUseLlm(id));
        api.MapPost("/models/offer/dismiss", () => engine.DismissRecommendedOffer());
        api.MapPost("/models/llms/import", (HttpContext context, LlmImportRequest request) => Long(context, engine, () => engine.ImportLlm(request.Path)));
        api.MapDelete("/models/llms/{id}", (string id) => engine.RemoveLlm(id));
        api.MapPost("/models/llm/load", (CancellationToken cancellation) => engine.LoadLlmAsync(cancellation));
        api.MapPost("/models/llm/release", () => engine.ReleaseLlmAsync());
        api.MapPost("/models/gpu", (GpuChoiceRequest request) => engine.ChooseGpuAsync(request.Uuid));
        api.MapPost("/models/extra-memory", (LlmExtraMemoryRequest request) => engine.SetLlmExtraMemory(request.Mib));
        api.MapPost("/models/web-requests", (LlmWebRequestsRequest request) => engine.SetWebRequests(request.Requests));

        // M8: the assistant (D255, D256): its permission, the panel that opens and closes, a question, and what its cards do. A conversation's
        // id is the client's own; the web's tabs are told apart by their id, and the desktop is one.
        api.MapGet("/assistant", () => engine.GetAssistant());
        api.MapPut("/assistant/mode", (AssistantModeRequest request) => engine.SetAssistantMode(request.Mode));
        api.MapPost("/assistant/open", (HttpContext context) => { engine.OpenAssistant(Tab(context) ?? "desktop"); return Results.NoContent(); });
        api.MapPost("/assistant/close", (HttpContext context) => { engine.CloseAssistant(Tab(context) ?? "desktop"); return Results.NoContent(); });
        api.MapGet("/assistant/conversations/{id:guid}", (Guid id) => engine.GetAssistantConversation(id));
        // M7.1: a section of the guide, by its page and its place in it.
        api.MapGet("/assistant/guide/{page}/{place:int}", (string page, int place, string? language) => engine.GetGuideSection($"{page}/{place}", language));
        api.MapDelete("/assistant/conversations/{id:guid}", (Guid id) => { engine.ForgetAssistantConversation(id); return Results.NoContent(); });
        api.MapPost("/assistant/conversations/{id:guid}/ask", (HttpContext context, Guid id, AssistantAskRequest request) => engine.AskAssistant(id, request with { Browser = Tab(context) is not null }));
        api.MapPost("/assistant/conversations/{id:guid}/cancel", (Guid id) => engine.CancelAssistant(id));
        api.MapPost("/assistant/conversations/{id:guid}/cards/{card:guid}/run", (Guid id, Guid card, AssistantRunRequest request) => engine.RunAssistantCard(id, card, request));
        // M9.5 (257 A): «Más» on the Compositor's phrases.
        api.MapPost("/assistant/conversations/{id:guid}/cards/{card:guid}/more", (Guid id, Guid card) => engine.MoreOfAssistantCard(id, card));
        api.MapPost("/assistant/conversations/{id:guid}/cards/{card:guid}/dismiss", (Guid id, Guid card) => engine.DismissAssistantCard(id, card));
        api.MapPost("/assistant/conversations/{id:guid}/steps/{step:guid}/undo", (Guid id, Guid step) => engine.UndoAssistantStepAsync(id, step));
        api.MapPost("/assistant/conversations/{id:guid}/steps/{step:guid}/stop", (Guid id, Guid step) => engine.StopAssistantStep(id, step));
        // M6.1: the text pasted with a question, and a template's draft: its name, its categories, its writing, and what becomes of it.
        api.MapGet("/assistant/conversations/{id:guid}/turns/{turn:guid}/pasted", (Guid id, Guid turn) => engine.GetAssistantPasted(id, turn));
        // D292: an image pasted in the box, its PNG as the body (16 MiB at most), kept in the Engine's memory only; and an image of the conversation to show again.
        api.MapPost("/assistant/conversations/{id:guid}/images", (HttpContext context, Guid id) => engine.AddAssistantImageAsync(id, context.Request.Body, context.RequestAborted));
        api.MapGet("/assistant/conversations/{id:guid}/images/{image:guid}", (HttpContext context, Guid id, Guid image) =>
        {
            context.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.Bytes(engine.GetAssistantImage(id, image), "image/png");
        });
        api.MapDelete("/assistant/conversations/{id:guid}/images/{image:guid}", (Guid id, Guid image) => { engine.RemoveAssistantImage(id, image); return Results.NoContent(); });
        var draft = api.MapGroup("/assistant/conversations/{id:guid}/draft/{draft:guid}");
        draft.MapPut("", (Guid id, Guid draft, TemplateNameRequest request) => engine.RenameDraft(id, draft, request.Name));
        draft.MapPut("/categories/{category}", (Guid id, Guid draft, string category, AssistantDraftCategoryRequest request) => engine.ChangeDraftCategory(id, draft, category, request));
        draft.MapPost("/write", (Guid id, Guid draft, AssistantDraftWriteRequest request) => engine.WriteDraft(id, draft, request));
        draft.MapPost("/stop", (Guid id, Guid draft) => engine.StopDraft(id, draft));
        draft.MapPost("/create", (Guid id, Guid draft) => engine.CreateFromDraft(id, draft));
        draft.MapPost("/discard", (Guid id, Guid draft) => engine.DiscardDraft(id, draft));
        // M6.2 (D272–D274): the internet's permission, and a template's searches in the wikis: its question («Buscar», «No buscar») and «Parar».
        api.MapPut("/assistant/internet", (AssistantModeRequest request) => engine.SetAssistantInternet(request.Mode));
        var web = api.MapGroup("/assistant/conversations/{id:guid}/web/{web:guid}");
        web.MapPost("/go", (Guid id, Guid web) => engine.GoWeb(id, web));
        web.MapPost("/skip", (Guid id, Guid web) => engine.SkipWeb(id, web));
        web.MapPost("/stop", (Guid id, Guid web) => engine.StopWeb(id, web));
        // D283 (233 A): going beyond the wikis, or not; going on after the limit, or writing with what was read.
        web.MapPost("/widen", (Guid id, Guid web) => engine.WidenWeb(id, web, true));
        web.MapPost("/keep", (Guid id, Guid web) => engine.WidenWeb(id, web, false));
        web.MapPost("/more", (Guid id, Guid web) => engine.MoreWeb(id, web, true));
        web.MapPost("/enough", (Guid id, Guid web) => engine.MoreWeb(id, web, false));
        // M9.3 (D300): the same at the limit of the looks at my projects: going on, or answering with what it found.
        var looks = api.MapGroup("/assistant/conversations/{id:guid}/looks/{look:guid}");
        looks.MapPost("/more", (Guid id, Guid look) => engine.MoreLooks(id, look, true));
        looks.MapPost("/enough", (Guid id, Guid look) => engine.MoreLooks(id, look, false));

        api.MapGet("/diagnostics", () => engine.ReadDiagnostics());
        api.MapGet("/diagnostics/folder", () => Results.Json(engine.DiagnosticsFolder, HostClient.Json));
        // S11.1 (D176 112 A): Ajustes' «Licencias».
        api.MapGet("/licenses", () => engine.Licenses());
        api.MapGet("/diagnostics/errors", (DateTimeOffset since) => Results.Json(engine.CountErrorsSince(since), HostClient.Json));

        // Error reports (D138, D197): what «Informar en GitHub» copies; Clipper sends no report.
        api.MapPost("/reports/preview", (ReportPreviewRequest request) => engine.PreviewReport(request));
        api.MapPost("/diagnostics", (DiagnosticReportRequest request) =>
        {
            engine.Report(request.Events);
            return Results.NoContent();
        });

        // L2 review: the web client's events on a WebSocket (loopback Hosts only); the same events as /api/events, one text message each.
        api.MapGet("/events/socket", async (HttpContext context) =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            // L3.2 (D156): the tab that holds this stream; when it ends, the tab shows no project any more (nothing stops, D144).
            var tab = ValidTab(context.Request.Query["tab"].ToString());
            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            if (tab is not null) engine.TabStreamOpened(tab);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
            var reader = hub.Subscribe(linked.Token);
            // The client never sends anything but its close: reading notices it.
            var receiving = Task.Run(async () =>
            {
                var buffer = new byte[512];
                try
                {
                    while (socket.State == System.Net.WebSockets.WebSocketState.Open)
                    {
                        var received = await socket.ReceiveAsync(buffer, linked.Token);
                        if (received.MessageType == System.Net.WebSockets.WebSocketMessageType.Close) break;
                    }
                }
                catch (Exception ex) when (ex is OperationCanceledException or System.Net.WebSockets.WebSocketException) { }
                await linked.CancelAsync();
            });
            try
            {
                await foreach (var item in reader.ReadAllAsync(linked.Token))
                    await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(item, HostClient.Json), System.Net.WebSockets.WebSocketMessageType.Text, true, linked.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or System.Net.WebSockets.WebSocketException) { }
            finally
            {
                hub.Unsubscribe(reader);
                // Also when the client closed first: its close is answered, which completes the handshake.
                if (socket.State is System.Net.WebSockets.WebSocketState.Open or System.Net.WebSockets.WebSocketState.CloseReceived)
                {
                    try { await socket.CloseOutputAsync(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, null, CancellationToken.None); }
                    catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException or IOException or ObjectDisposedException) { }
                }
                await linked.CancelAsync();
                await receiving;
                if (tab is not null) engine.ForgetTab(tab);
            }
        });

        api.MapGet("/events", async (HttpContext context, CancellationToken aborted) =>
        {
            // L2: a stream also ends when the Host stops, also one opened while it is stopping, so no tab holds the shutdown.
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(aborted, app.Lifetime.ApplicationStopping);
            var cancellation = linked.Token;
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
            finally
            {
                // L2: a stream that ended (not only one the client left) no longer counts as an open tab (D144).
                hub.Unsubscribe(reader);
            }
        });
    }

    /// <summary>The header with which the web client asks for a long call's answer to start at once.</summary>
    public const string LongHeader = "X-Clipper-Long";
    /// <summary>L3.2 (D156): the web tab a call comes from (a random id per page load, the same on its event stream).</summary>
    public const string TabHeader = "X-Clipper-Tab";

    static string? Tab(HttpContext context) => ValidTab(context.Request.Headers[TabHeader].ToString());

    static string? ValidTab(string? value) =>
        value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? value : null;

    /// <summary>L2 review: Firefox gives up on a request whose answer has not started after 300 s, and a library move or a model
    /// import across drives can take longer. With «X-Clipper-Long: 1» the answer starts at once (200), a space is written every 20 s
    /// while the work runs, and the body ends as {"result":…} or {"error":ApiErrorDto}, recorded as the error middleware records it.
    /// The work goes on if the tab leaves (D144), and the request counts as work until the work ends. Without the header (the desktop)
    /// the call answers as before.</summary>
    static async Task Long<T>(HttpContext context, ClipperEngine engine, Func<T> work)
    {
        if (context.Request.Headers[LongHeader] != "1")
        {
            await context.Response.WriteAsJsonAsync(work(), HostClient.Json);
            return;
        }
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        var running = Task.Run(work);
        var listening = true;
        async Task Write(string text)
        {
            if (!listening) return;
            try
            {
                await context.Response.WriteAsync(text);
                await context.Response.Body.FlushAsync();
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException or InvalidOperationException)
            {
                // The tab left; the work goes on.
                listening = false;
            }
        }
        await Write(" ");
        while (!running.IsCompleted)
        {
            await Task.WhenAny(running, Task.Delay(TimeSpan.FromSeconds(20)));
            if (!running.IsCompleted) await Write(" ");
        }
        string body;
        try
        {
            body = "{\"result\":" + JsonSerializer.Serialize(await running, HostClient.Json) + "}";
        }
        catch (ClipperException ex)
        {
            engine.Log(IsUserInput(ex.Code) ? DiagnosticLevels.Info : DiagnosticLevels.Error, ex.Code, ex.Args, ex.Detail);
            body = "{\"error\":" + JsonSerializer.Serialize(new ApiErrorDto(ex.Code, ex.Args, ex.Detail), HostClient.Json) + "}";
        }
        catch (Exception ex)
        {
            engine.Log(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, ex.ToString());
            body = "{\"error\":" + JsonSerializer.Serialize(new ApiErrorDto(ErrorCodes.Unexpected, new Dictionary<string, string>(), ex.ToString()), HostClient.Json) + "}";
        }
        await Write(body);
    }

    static int Status(string code) => code switch
    {
        ErrorCodes.ProjectNotFound or ErrorCodes.ModelsLlmNotFound or ErrorCodes.TemplateNotFound or ErrorCodes.CategoryNotFound
            or ErrorCodes.SourceNotFound or ErrorCodes.VoiceNotFound or ErrorCodes.PhraseNotFound or ErrorCodes.ExportProfileNotFound
            or ErrorCodes.FilesNotFound or ErrorCodes.ProjectCoverMissing => StatusCodes.Status404NotFound,
        ErrorCodes.Unexpected or ErrorCodes.StorageFailed => StatusCodes.Status500InternalServerError,
        ErrorCodes.InvalidRequest or ErrorCodes.LanguageUnsupported or ErrorCodes.LibraryPathInvalid
            or ErrorCodes.ProjectNameEmpty or ErrorCodes.ProjectNameTooLong or ErrorCodes.ProjectNameInvalid
            or ErrorCodes.ModelsImportInvalid or ErrorCodes.ModelsImportPartMissing or ErrorCodes.SettingsOutOfRange or ErrorCodes.TemplateNameEmpty
            or ErrorCodes.TemplateNameTooLong or ErrorCodes.CategoryNameEmpty or ErrorCodes.CategoryNameTooLong
            or ErrorCodes.CategoryNameInvalid or ErrorCodes.SourcePathInvalid or ErrorCodes.SourceFileUnsupported
            or ErrorCodes.SourceRangeInvalid or ErrorCodes.SourceLanguageUnsupported or ErrorCodes.LinkInvalid
            or ErrorCodes.VoiceNameEmpty or ErrorCodes.VoiceNameTooLong or ErrorCodes.VoiceNameInvalid
            or ErrorCodes.ExportProfileNameEmpty or ErrorCodes.ExportProfileNameTooLong or ErrorCodes.ExportProfileInvalid
            or ErrorCodes.ExportProfileNameInvalid or ErrorCodes.FilesNameInvalid or ErrorCodes.ProjectCoverInvalid => StatusCodes.Status400BadRequest,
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
        or ErrorCodes.ProjectCopyCancelled or ErrorCodes.RecycleBinTooLarge or ErrorCodes.RecycleBinUnavailable or ErrorCodes.ModelsImportInvalid or ErrorCodes.ModelsImportPartMissing
        or ErrorCodes.ModelsLlmInUse or ErrorCodes.TemplateNameEmpty or ErrorCodes.TemplateNameTooLong or ErrorCodes.TemplateNameTaken
        or ErrorCodes.CategoryNameEmpty or ErrorCodes.CategoryNameTooLong or ErrorCodes.CategoryNameInvalid or ErrorCodes.CategoryNameTaken
        or ErrorCodes.TemplateEmpty or ErrorCodes.TemplateLastCategory or ErrorCodes.ProjectLastCategory or ErrorCodes.SettingsOutOfRange
        or ErrorCodes.TemplateReadOnly or ErrorCodes.SourcePathInvalid or ErrorCodes.SourceFileUnsupported
        or ErrorCodes.SourceFolderEmpty or ErrorCodes.SourceDuplicate or ErrorCodes.SourceRangeInvalid or ErrorCodes.SourceRangeNotAllowed
        or ErrorCodes.SourceLanguageUnsupported or ErrorCodes.LinkInvalid or ErrorCodes.LinkUnsupportedSite
        or ErrorCodes.VoiceNameEmpty or ErrorCodes.VoiceNameTooLong or ErrorCodes.VoiceNameInvalid or ErrorCodes.VoiceNameTaken
        or ErrorCodes.ExportProfileNameEmpty or ErrorCodes.ExportProfileNameTooLong or ErrorCodes.ExportProfileNameTaken
        or ErrorCodes.ExportProfileInvalid or ErrorCodes.ExportProfileReadOnly or ErrorCodes.ExportProfileNameInvalid or ErrorCodes.ExportFolderInLibrary
        // M8: a question the assistant could not take, or a card used twice.
        or ErrorCodes.AssistantNotReady or ErrorCodes.AssistantGone
        // L2: browsing the PC's folders.
        or ErrorCodes.FilesNotFound or ErrorCodes.FilesAccessDenied or ErrorCodes.FilesNameInvalid or ErrorCodes.FilesExists;
}

/// <summary>L2 (D144): the API calls in flight, which count as work for the web Host's own stop.</summary>
public sealed class HostActivity
{
    int _inFlight;
    public int InFlight => Volatile.Read(ref _inFlight);
    public void Begin() => Interlocked.Increment(ref _inFlight);
    public void End() => Interlocked.Decrement(ref _inFlight);
}

/// <summary>Fans engine events out to every connected event-stream client.</summary>
public sealed class EventHub
{
    readonly object _sync = new();
    readonly List<Channel<HostEventDto>> _subscribers = [];

    /// <summary>L2 (D144): how many clients follow the event stream; for the web client, its open tabs.</summary>
    public int Count
    {
        get { lock (_sync) return _subscribers.Count; }
    }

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

    /// <summary>Forgets a stream whose response ended.</summary>
    public void Unsubscribe(ChannelReader<HostEventDto> reader)
    {
        lock (_sync) _subscribers.RemoveAll(c => c.Reader == reader);
    }

    /// <summary>Ends every event stream, as a dropped connection would (the web client's reconnection checks, L2).</summary>
    internal void DisconnectAll()
    {
        lock (_sync)
        {
            foreach (var subscriber in _subscribers) subscriber.Writer.TryComplete();
        }
    }

    public void Publish(HostEventDto item)
    {
        lock (_sync)
        {
            foreach (var subscriber in _subscribers) subscriber.Writer.TryWrite(item);
        }
    }
}
