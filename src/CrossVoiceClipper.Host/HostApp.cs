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
    public required string PipeName { get; init; }
    public required EngineOptions Engine { get; init; }
}

/// <summary>The Host's local API over a current-user named pipe. Typed Engine errors become
/// <see cref="ApiErrorDto"/> responses and are written to diagnostics.</summary>
public static class HostApp
{
    public static string Version { get; } =
        typeof(HostApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

    public static WebApplication Build(ClipperHostOptions options, string[]? args = null)
    {
        var builder = WebApplication.CreateSlimBuilder(args ?? []);
        builder.Logging.ClearProviders();
        builder.WebHost.UseNamedPipes(pipes => pipes.CurrentUserOnly = true);
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.ListenNamedPipe(options.PipeName));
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

        api.MapGet("/projects", () => engine.ListProjects());
        api.MapPost("/projects", (ProjectNameRequest request) => engine.CreateProject(request.Name));
        api.MapGet("/projects/{id:guid}", (Guid id) => engine.GetProject(id));
        api.MapPost("/projects/{id:guid}/open", (Guid id) => engine.OpenProject(id));
        api.MapPut("/projects/{id:guid}/name", (Guid id, ProjectNameRequest request) => engine.RenameProject(id, request.Name));
        api.MapGet("/projects/{id:guid}/delete-check", (Guid id) => engine.CheckDelete(id));
        api.MapDelete("/projects/{id:guid}", (Guid id, bool? permanent) =>
        {
            engine.DeleteProject(id, permanent == true);
            return Results.NoContent();
        });

        api.MapGet("/models", (bool? refresh) => engine.GetModels(refresh == true));
        api.MapPost("/models/start", () => engine.StartModels());
        api.MapPost("/models/pause", () => engine.PauseModels());
        api.MapPost("/models/llms/{id}/activate", (string id) => engine.ActivateLlm(id));
        api.MapPost("/models/llms/import", (LlmImportRequest request) => engine.ImportLlm(request.Path));
        api.MapDelete("/models/llms/{id}", (string id) => engine.RemoveLlm(id));
        api.MapPost("/models/llm/load", (CancellationToken cancellation) => engine.LoadLlmAsync(cancellation));
        api.MapPost("/models/llm/release", () => engine.ReleaseLlmAsync());

        api.MapGet("/diagnostics", () => engine.ReadDiagnostics());
        api.MapGet("/diagnostics/folder", () => Results.Json(engine.DiagnosticsFolder, HostClient.Json));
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
        ErrorCodes.ProjectNotFound or ErrorCodes.ModelsLlmNotFound => StatusCodes.Status404NotFound,
        ErrorCodes.Unexpected or ErrorCodes.StorageFailed => StatusCodes.Status500InternalServerError,
        ErrorCodes.InvalidRequest or ErrorCodes.LanguageUnsupported or ErrorCodes.LibraryPathInvalid
            or ErrorCodes.ProjectNameEmpty or ErrorCodes.ProjectNameTooLong or ErrorCodes.ProjectNameInvalid
            or ErrorCodes.ModelsImportInvalid => StatusCodes.Status400BadRequest,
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
        or ErrorCodes.RecycleBinTooLarge or ErrorCodes.RecycleBinUnavailable or ErrorCodes.ModelsImportInvalid
        or ErrorCodes.ModelsLlmInUse;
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
