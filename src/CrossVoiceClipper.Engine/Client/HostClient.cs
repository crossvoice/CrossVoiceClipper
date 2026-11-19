using System.IO.Pipes;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Client;

/// <summary>A typed failure returned by the Host, or a transport failure turned into
/// <see cref="ErrorCodes.HostUnreachable"/>.</summary>
public sealed class HostApiException(ApiErrorDto error, Exception? inner = null)
    : Exception(error.Code + (error.Detail is null ? "" : ": " + error.Detail), inner)
{
    public ApiErrorDto Error { get; } = error;
    public string Code => Error.Code;
}

/// <summary>Client of the Host's local API: HTTP over a current-user named pipe, so no network
/// port is opened and no other Windows user can connect.</summary>
public sealed class HostClient : IDisposable
{
    public static readonly JsonSerializerOptions Json = CreateJson();

    readonly HttpClient _http;
    readonly HttpClient _stream;

    public HostClient(string pipeName)
    {
        PipeName = pipeName;
        _http = Create(pipeName, TimeSpan.FromMinutes(30));
        _stream = Create(pipeName, Timeout.InfiniteTimeSpan);
    }

    public string PipeName { get; }

    static JsonSerializerOptions CreateJson()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    static HttpClient Create(string pipeName, TimeSpan timeout)
    {
        var handler = new SocketsHttpHandler
        {
            ConnectCallback = async (_, cancellation) =>
            {
                var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                try
                {
                    await pipe.ConnectAsync(TimeSpan.FromSeconds(5), cancellation).ConfigureAwait(false);
                    return pipe;
                }
                catch
                {
                    await pipe.DisposeAsync().ConfigureAwait(false);
                    throw;
                }
            },
            PooledConnectionIdleTimeout = TimeSpan.FromSeconds(30),
        };
        return new HttpClient(handler) { BaseAddress = new Uri(ApiInfo.BaseAddress), Timeout = timeout };
    }

    public Task<StatusDto> StatusAsync(CancellationToken ct = default) => Get<StatusDto>("api/status", ct);
    public Task<SettingsDto> SettingsAsync(CancellationToken ct = default) => Get<SettingsDto>("api/settings", ct);
    public Task<SettingsDto> SetLanguageAsync(string language, CancellationToken ct = default) => Send<SettingsDto>(HttpMethod.Put, "api/settings/language", new LanguageRequest(language), ct);
    public Task<SettingsDto> CompleteFirstStartAsync(FirstStartRequest request, CancellationToken ct = default) => Send<SettingsDto>(HttpMethod.Post, "api/first-start", request, ct);

    public Task<LibraryDto> LibraryAsync(CancellationToken ct = default) => Get<LibraryDto>("api/library", ct);
    public Task<LibraryCheckDto> CheckLibraryAsync(string path, CancellationToken ct = default) => Send<LibraryCheckDto>(HttpMethod.Post, "api/library/check", new LibraryCheckRequest(path), ct);
    /// <summary>No time limit: moving a large library across drives can take hours, and the
    /// Host finishes or undoes the move on its own.</summary>
    public Task<LibraryDto> ChangeLibraryAsync(LibraryChangeRequest request, CancellationToken ct = default) => Send<LibraryDto>(HttpMethod.Post, "api/library/change", request, ct, _stream);

    public Task<IReadOnlyList<ProjectDto>> ProjectsAsync(CancellationToken ct = default) => Get<IReadOnlyList<ProjectDto>>("api/projects", ct);
    public Task<ProjectDto> ProjectAsync(Guid id, CancellationToken ct = default) => Get<ProjectDto>($"api/projects/{id:D}", ct);
    public Task<ProjectDto> CreateProjectAsync(string name, string? templateId = null, CancellationToken ct = default) =>
        Send<ProjectDto>(HttpMethod.Post, "api/projects", new ProjectCreateRequest(name, templateId), ct);
    public Task<string> SuggestedTemplateAsync(CancellationToken ct = default) => Get<string>("api/projects/suggested-template", ct);
    public Task<ProjectDto> OpenProjectAsync(Guid id, CancellationToken ct = default) => Send<ProjectDto>(HttpMethod.Post, $"api/projects/{id:D}/open", null, ct);
    public Task<ProjectDto> RenameProjectAsync(Guid id, string name, CancellationToken ct = default) => Send<ProjectDto>(HttpMethod.Put, $"api/projects/{id:D}/name", new ProjectNameRequest(name), ct);
    public Task<DeleteCheckDto> CheckDeleteAsync(Guid id, CancellationToken ct = default) => Get<DeleteCheckDto>($"api/projects/{id:D}/delete-check", ct);
    public Task DeleteProjectAsync(Guid id, bool permanent, CancellationToken ct = default) => Send<object>(HttpMethod.Delete, $"api/projects/{id:D}?permanent={(permanent ? "true" : "false")}", null, ct);

    public Task<ProjectCategoriesDto> ProjectCategoriesAsync(Guid id, CancellationToken ct = default) => Get<ProjectCategoriesDto>($"api/projects/{id:D}/categories", ct);
    public Task<ProjectCategoriesDto> SetProjectTemplateAsync(Guid id, string templateId, CancellationToken ct = default) =>
        Send<ProjectCategoriesDto>(HttpMethod.Put, $"api/projects/{id:D}/template", new ProjectTemplateRequest(templateId), ct);
    public Task<ProjectCategoriesDto> SetCategoryEnabledAsync(Guid id, string categoryId, bool enabled, CancellationToken ct = default) =>
        Send<ProjectCategoriesDto>(HttpMethod.Put, $"api/projects/{id:D}/categories/{Uri.EscapeDataString(categoryId)}", new CategorySwitchRequest(enabled), ct);
    public Task<ProjectCategoriesDto> EnableAllCategoriesAsync(Guid id, CancellationToken ct = default) =>
        Send<ProjectCategoriesDto>(HttpMethod.Post, $"api/projects/{id:D}/categories/enable-all", null, ct);
    public Task<ProjectCategoriesDto> SetProjectAudioAsync(Guid id, bool? noiseReduction, CancellationToken ct = default) =>
        Send<ProjectCategoriesDto>(HttpMethod.Put, $"api/projects/{id:D}/audio", new ProjectAudioRequest(noiseReduction), ct);

    public Task<ProcessingSettingsDto> ProcessingSettingsAsync(CancellationToken ct = default) => Get<ProcessingSettingsDto>("api/settings/processing", ct);
    public Task<ProcessingSettingsDto> SetProcessingSettingsAsync(ProcessingSettingsDto value, CancellationToken ct = default) =>
        Send<ProcessingSettingsDto>(HttpMethod.Put, "api/settings/processing", value, ct);

    public Task<IReadOnlyList<TemplateSummaryDto>> TemplatesAsync(CancellationToken ct = default) => Get<IReadOnlyList<TemplateSummaryDto>>("api/templates", ct);
    public Task<TemplateDetailDto> TemplateAsync(string id, CancellationToken ct = default) => Get<TemplateDetailDto>($"api/templates/{T(id)}", ct);
    public Task<TemplateDetailDto> CreateTemplateAsync(TemplateCreateRequest request, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Post, "api/templates", request, ct);
    public Task<TemplateDetailDto> RenameTemplateAsync(string id, string name, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Put, $"api/templates/{T(id)}/name", new TemplateNameRequest(name), ct);
    public Task DeleteTemplateAsync(string id, CancellationToken ct = default) => Send<object>(HttpMethod.Delete, $"api/templates/{T(id)}", null, ct);
    public Task<CategoryAddedDto> AddCategoryAsync(string id, CategoryAddRequest request, CancellationToken ct = default) =>
        Send<CategoryAddedDto>(HttpMethod.Post, $"api/templates/{T(id)}/categories", request, ct);
    public Task<TemplateDetailDto> UpdateCategoryAsync(string id, string categoryId, CategoryUpdateRequest request, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Put, $"api/templates/{T(id)}/categories/{T(categoryId)}", request, ct);
    public Task<TemplateDetailDto> RemoveCategoryAsync(string id, string categoryId, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Delete, $"api/templates/{T(id)}/categories/{T(categoryId)}", null, ct);

    public Task<TemplateDetailDto> AcceptBuiltInUpdateAsync(string id, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Post, $"api/templates/{T(id)}/builtin-update/accept", null, ct);
    public Task<TemplateDetailDto> KeepBuiltInEditsAsync(string id, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Post, $"api/templates/{T(id)}/builtin-update/keep", null, ct);
    public Task<CategorySuggestionsDto> CategorySuggestionsAsync(CancellationToken ct = default) => Get<CategorySuggestionsDto>("api/categories/suggestions", ct);
    public Task<TemplateDetailDto> ApplySuggestionAsync(string id, string categoryId, string suggestionId, CancellationToken ct = default) =>
        Send<TemplateDetailDto>(HttpMethod.Post, $"api/templates/{T(id)}/categories/{T(categoryId)}/suggestion", new ApplySuggestionRequest(suggestionId), ct);

    static string T(string segment) => Uri.EscapeDataString(segment);

    public Task<ModelsDto> ModelsAsync(bool refreshGpu = false, CancellationToken ct = default) =>
        Get<ModelsDto>($"api/models?refresh={(refreshGpu ? "true" : "false")}", ct);
    public Task<ModelsDto> StartModelsAsync(CancellationToken ct = default) => Send<ModelsDto>(HttpMethod.Post, "api/models/start", null, ct);
    public Task<ModelsDto> PauseModelsAsync(CancellationToken ct = default) => Send<ModelsDto>(HttpMethod.Post, "api/models/pause", null, ct);
    public Task<ModelsDto> ActivateLlmAsync(string id, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, $"api/models/llms/{Uri.EscapeDataString(id)}/activate", null, ct);
    /// <summary>No time limit: hashing and copying a large model file can take minutes.</summary>
    public Task<ModelsDto> ImportLlmAsync(string path, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, "api/models/llms/import", new LlmImportRequest(path), ct, _stream);
    public Task<ModelsDto> RemoveLlmAsync(string id, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Delete, $"api/models/llms/{Uri.EscapeDataString(id)}", null, ct);
    public Task<ModelsDto> LoadLlmAsync(CancellationToken ct = default) => Send<ModelsDto>(HttpMethod.Post, "api/models/llm/load", null, ct, _stream);
    public Task<ModelsDto> ReleaseLlmAsync(CancellationToken ct = default) => Send<ModelsDto>(HttpMethod.Post, "api/models/llm/release", null, ct);

    public Task CloseProjectAsync(Guid id, CancellationToken ct = default) => Send<object>(HttpMethod.Post, $"api/projects/{id:D}/close", null, ct);
    public Task<ProjectSourcesDto> SourcesAsync(Guid id, CancellationToken ct = default) => Get<ProjectSourcesDto>($"api/projects/{id:D}/sources", ct);
    /// <summary>No time limit: a large folder takes a while to list.</summary>
    public Task<SourcesAddedDto> AddSourcesAsync(Guid id, SourceAddRequest request, CancellationToken ct = default) =>
        Send<SourcesAddedDto>(HttpMethod.Post, $"api/projects/{id:D}/sources", request, ct, _stream);
    public Task<ProjectSourcesDto> RemoveSourceAsync(Guid id, Guid sourceId, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Delete, $"api/projects/{id:D}/sources/{sourceId:D}", null, ct);
    public Task<ProjectSourcesDto> RetrySourceAsync(Guid id, Guid sourceId, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/{sourceId:D}/retry", null, ct);
    public Task<ProjectSourcesDto> SetSourceLanguageAsync(Guid id, Guid sourceId, SourceLanguageRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Put, $"api/projects/{id:D}/sources/{sourceId:D}/language", request, ct);
    public Task<ProjectSourcesDto> SetSourceRangeAsync(Guid id, Guid sourceId, SourceRangeRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Put, $"api/projects/{id:D}/sources/{sourceId:D}/range", request, ct);
    public Task<WaveformDto> WaveformAsync(Guid id, Guid itemId, int bins, CancellationToken ct = default) =>
        Get<WaveformDto>($"api/projects/{id:D}/sources/items/{itemId:D}/waveform?bins={bins}", ct);
    /// <summary>No time limit: reading a link can wait for yt-dlp to update itself first (D77).</summary>
    public Task<LinkCheckDto> CheckLinkAsync(string url, CancellationToken ct = default) =>
        Send<LinkCheckDto>(HttpMethod.Post, "api/links/check", new LinkCheckRequest(url), ct, _stream);

    public Task<IReadOnlyList<DiagnosticEventDto>> DiagnosticsAsync(CancellationToken ct = default) => Get<IReadOnlyList<DiagnosticEventDto>>("api/diagnostics", ct);
    public Task ReportAsync(IReadOnlyList<DiagnosticEventDto> events, CancellationToken ct = default) => Send<object>(HttpMethod.Post, "api/diagnostics", new DiagnosticReportRequest(events), ct);
    public Task<string> DiagnosticsFolderAsync(CancellationToken ct = default) => Get<string>("api/diagnostics/folder", ct);

    /// <summary>The Host's event stream (server-sent events). Ends when the Host stops or the
    /// token is cancelled.</summary>
    public async IAsyncEnumerable<HostEventDto> EventsAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/events");
        HttpResponseMessage response;
        try
        {
            response = await _stream.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TimeoutException)
        {
            throw Unreachable(ex);
        }
        using (response)
        {
            response.EnsureSuccessStatusCode();
            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false));
            while (!ct.IsCancellationRequested)
            {
                string? line;
                try { line = await reader.ReadLineAsync(ct).ConfigureAwait(false); }
                catch (Exception ex) when (ex is IOException or HttpRequestException) { yield break; }
                if (line is null) yield break;
                if (!line.StartsWith("data: ", StringComparison.Ordinal)) continue;
                var item = JsonSerializer.Deserialize<HostEventDto>(line[6..], Json);
                if (item is not null) yield return item;
            }
        }
    }

    Task<T> Get<T>(string path, CancellationToken ct) => Send<T>(HttpMethod.Get, path, null, ct);

    async Task<T> Send<T>(HttpMethod method, string path, object? body, CancellationToken ct, HttpClient? client = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        HttpResponseMessage response;
        try
        {
            response = await (client ?? _http).SendAsync(request, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TimeoutException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            throw Unreachable(ex);
        }
        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                ApiErrorDto? error = null;
                try { error = await response.Content.ReadFromJsonAsync<ApiErrorDto>(Json, ct).ConfigureAwait(false); }
                catch (JsonException) { }
                throw new HostApiException(error ?? new ApiErrorDto(ErrorCodes.Unexpected, new Dictionary<string, string>(), $"HTTP {(int)response.StatusCode}"));
            }
            if (typeof(T) == typeof(object) || response.Content.Headers.ContentLength == 0) return default!;
            return (await response.Content.ReadFromJsonAsync<T>(Json, ct).ConfigureAwait(false))!;
        }
    }

    static HostApiException Unreachable(Exception ex) =>
        new(new ApiErrorDto(ErrorCodes.HostUnreachable, new Dictionary<string, string>(), ex.Message), ex);

    public void Dispose()
    {
        _http.Dispose();
        _stream.Dispose();
    }
}
