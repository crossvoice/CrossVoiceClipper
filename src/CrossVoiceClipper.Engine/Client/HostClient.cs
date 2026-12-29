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
/// port is opened and no other Windows user can connect. L1: also over the loopback transport, with the Host's per-start
/// key as its cookie (the tests where there are no named pipes).</summary>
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

    /// <summary>L1: a client of a loopback Host at <paramref name="address"/> («http://127.0.0.1:&lt;port&gt;/»), which
    /// sends <paramref name="key"/> as the transport's cookie.</summary>
    public HostClient(Uri address, string key)
    {
        _http = CreateLoopback(address, key, TimeSpan.FromMinutes(30));
        _stream = CreateLoopback(address, key, Timeout.InfiniteTimeSpan);
    }

    /// <summary>The named pipe; null for a loopback client.</summary>
    public string? PipeName { get; }

    static HttpClient CreateLoopback(Uri address, string key, TimeSpan timeout)
    {
        var handler = new SocketsHttpHandler { UseCookies = false, UseProxy = false, PooledConnectionIdleTimeout = TimeSpan.FromSeconds(30) };
        var http = new HttpClient(handler) { BaseAddress = address, Timeout = timeout };
        http.DefaultRequestHeaders.Add("Cookie", ApiInfo.LoopbackCookie(address.Port) + "=" + key);
        return http;
    }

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
    /// <summary>S9: «Entendido» on the notice of a library move a closed Clipper interrupted.</summary>
    public Task<LibraryDto> DismissLibraryRecoveryAsync(CancellationToken ct = default) =>
        Send<LibraryDto>(HttpMethod.Post, "api/library/recovery/dismiss", null, ct);
    public Task<LibraryDto> ChangeLibraryAsync(LibraryChangeRequest request, CancellationToken ct = default) => Send<LibraryDto>(HttpMethod.Post, "api/library/change", request, ct, _stream);

    public Task<IReadOnlyList<ProjectDto>> ProjectsAsync(CancellationToken ct = default) => Get<IReadOnlyList<ProjectDto>>("api/projects", ct);
    public Task<ProjectDto> ProjectAsync(Guid id, CancellationToken ct = default) => Get<ProjectDto>($"api/projects/{id:D}", ct);
    public Task<ProjectDto> CreateProjectAsync(string name, string? templateId = null, CancellationToken ct = default) =>
        Send<ProjectDto>(HttpMethod.Post, "api/projects", new ProjectCreateRequest(name, templateId), ct);
    public Task<string> SuggestedTemplateAsync(CancellationToken ct = default) => Get<string>("api/projects/suggested-template", ct);
    public Task<ProjectDto> OpenProjectAsync(Guid id, CancellationToken ct = default) => Send<ProjectDto>(HttpMethod.Post, $"api/projects/{id:D}/open", null, ct);
    public Task<ProjectDto> RenameProjectAsync(Guid id, string name, CancellationToken ct = default) => Send<ProjectDto>(HttpMethod.Put, $"api/projects/{id:D}/name", new ProjectNameRequest(name), ct);
    /// <summary>D254: a project's cover, and the framed PNG that takes its place.</summary>
    public Task<byte[]> ProjectCoverAsync(Guid id, CancellationToken ct = default) => Get<byte[]>($"api/projects/{id:D}/cover", ct);
    public Task<ProjectDto> SetProjectCoverAsync(Guid id, byte[] png, CancellationToken ct = default) =>
        Send<ProjectDto>(HttpMethod.Put, $"api/projects/{id:D}/cover", png, ct);
    public Task<ProjectDto> RemoveProjectCoverAsync(Guid id, CancellationToken ct = default) =>
        Send<ProjectDto>(HttpMethod.Delete, $"api/projects/{id:D}/cover", null, ct);
    public Task<DeleteCheckDto> CheckDeleteAsync(Guid id, CancellationToken ct = default) => Get<DeleteCheckDto>($"api/projects/{id:D}/delete-check", ct);
    /// <summary>M5: what «Duplicar…» offers of a project.</summary>
    public Task<ProjectDuplicateInfoDto> DuplicateInfoAsync(Guid id, CancellationToken ct = default) => Get<ProjectDuplicateInfoDto>($"api/projects/{id:D}/duplicate", ct);
    /// <summary>M5: duplicates a project; ends when the copy is ready, however long it takes.</summary>
    public Task<ProjectDto> DuplicateProjectAsync(Guid id, ProjectDuplicateRequest request, CancellationToken ct = default) =>
        Send<ProjectDto>(HttpMethod.Post, $"api/projects/{id:D}/duplicate", request, ct, _stream);
    public Task CancelDuplicateAsync(Guid id, CancellationToken ct = default) => Send<object>(HttpMethod.Post, $"api/projects/{id:D}/duplicate/cancel", null, ct);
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

    /// <summary>D251: the project's «Igualar el volumen de los clips»; null follows Ajustes.</summary>
    public Task<ProjectCategoriesDto> SetProjectLevelAsync(Guid id, bool? level, CancellationToken ct = default) =>
        Send<ProjectCategoriesDto>(HttpMethod.Put, $"api/projects/{id:D}/level", new ProjectLevelRequest(level), ct);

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

    /// <summary>M1 (D247, 175 A): downloads a model while the active one keeps working, and makes it active when it is downloaded.</summary>
    public Task<ModelsDto> DownloadAndUseLlmAsync(string id, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, $"api/models/llms/{Uri.EscapeDataString(id)}/download-and-use", null, ct);

    /// <summary>M1 (D245, 175 A): «Ahora no» on the offer after an update.</summary>
    public Task<ModelsDto> DismissRecommendedOfferAsync(CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, "api/models/offer/dismiss", null, ct);
    /// <summary>No time limit: hashing and copying a large model file can take minutes.</summary>
    public Task<ModelsDto> ImportLlmAsync(string path, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, "api/models/llms/import", new LlmImportRequest(path), ct, _stream);
    public Task<ModelsDto> RemoveLlmAsync(string id, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Delete, $"api/models/llms/{Uri.EscapeDataString(id)}", null, ct);
    // M8: the assistant.
    public Task<AssistantDto> GetAssistantAsync(CancellationToken ct = default) => Send<AssistantDto>(HttpMethod.Get, "api/assistant", null, ct);
    public Task<AssistantDto> SetAssistantModeAsync(string mode, CancellationToken ct = default) =>
        Send<AssistantDto>(HttpMethod.Put, "api/assistant/mode", new AssistantModeRequest(mode), ct);
    public Task OpenAssistantAsync(CancellationToken ct = default) => Send<object?>(HttpMethod.Post, "api/assistant/open", null, ct);
    public Task CloseAssistantAsync(CancellationToken ct = default) => Send<object?>(HttpMethod.Post, "api/assistant/close", null, ct);
    public Task<AssistantConversationDto> GetAssistantConversationAsync(Guid id, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Get, $"api/assistant/conversations/{id:D}", null, ct);
    public Task<AssistantGuideSectionDto> GetGuideSectionAsync(string id, string language, CancellationToken ct = default) =>
        Send<AssistantGuideSectionDto>(HttpMethod.Get, $"api/assistant/guide/{id}?language={language}", null, ct);
    public Task ForgetAssistantConversationAsync(Guid id, CancellationToken ct = default) => Send<object?>(HttpMethod.Delete, $"api/assistant/conversations/{id:D}", null, ct);
    public Task<AssistantConversationDto> AskAssistantAsync(Guid id, AssistantAskRequest request, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/ask", request, ct);
    // M6.1: the text pasted with a question, and a template's draft.
    public Task<AssistantPastedDto> GetAssistantPastedAsync(Guid id, Guid turn, CancellationToken ct = default) =>
        Send<AssistantPastedDto>(HttpMethod.Get, $"api/assistant/conversations/{id:D}/turns/{turn:D}/pasted", null, ct);
    /// <summary>D292: an image pasted in the box, as PNG, before the question that names it; and an image of the conversation, to show it again.</summary>
    public Task<AssistantImageDto> AddAssistantImageAsync(Guid id, byte[] png, CancellationToken ct = default) =>
        Send<AssistantImageDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/images", png, ct);
    public Task<byte[]> GetAssistantImageAsync(Guid id, Guid image, CancellationToken ct = default) => Get<byte[]>($"api/assistant/conversations/{id:D}/images/{image:D}", ct);
    public Task RemoveAssistantImageAsync(Guid id, Guid image, CancellationToken ct = default) => Send<object?>(HttpMethod.Delete, $"api/assistant/conversations/{id:D}/images/{image:D}", null, ct);
    Task<AssistantConversationDto> Draft(HttpMethod method, Guid id, Guid draft, string path, object? body, CancellationToken ct) =>
        Send<AssistantConversationDto>(method, $"api/assistant/conversations/{id:D}/draft/{draft:D}{path}", body, ct);
    public Task<AssistantConversationDto> RenameDraftAsync(Guid id, Guid draft, string name, CancellationToken ct = default) => Draft(HttpMethod.Put, id, draft, "", new TemplateNameRequest(name), ct);
    public Task<AssistantConversationDto> ChangeDraftCategoryAsync(Guid id, Guid draft, string category, AssistantDraftCategoryRequest request, CancellationToken ct = default) =>
        Draft(HttpMethod.Put, id, draft, "/categories/" + category, request, ct);
    public Task<AssistantConversationDto> WriteDraftAsync(Guid id, Guid draft, AssistantDraftWriteRequest request, CancellationToken ct = default) => Draft(HttpMethod.Post, id, draft, "/write", request, ct);
    public Task<AssistantConversationDto> StopDraftAsync(Guid id, Guid draft, CancellationToken ct = default) => Draft(HttpMethod.Post, id, draft, "/stop", null, ct);
    public Task<AssistantConversationDto> CreateFromDraftAsync(Guid id, Guid draft, CancellationToken ct = default) => Draft(HttpMethod.Post, id, draft, "/create", null, ct);
    public Task<AssistantConversationDto> DiscardDraftAsync(Guid id, Guid draft, CancellationToken ct = default) => Draft(HttpMethod.Post, id, draft, "/discard", null, ct);
    // M6.2: the internet's permission, and a template's requests to wikis.
    public Task<AssistantDto> SetAssistantInternetAsync(string mode, CancellationToken ct = default) =>
        Send<AssistantDto>(HttpMethod.Put, "api/assistant/internet", new AssistantModeRequest(mode), ct);
    Task<AssistantConversationDto> Web(HttpMethod method, Guid id, Guid web, string path, object? body, CancellationToken ct) =>
        Send<AssistantConversationDto>(method, $"api/assistant/conversations/{id:D}/web/{web:D}{path}", body, ct);
    public Task<AssistantConversationDto> GoWebAsync(Guid id, Guid web, CancellationToken ct = default) => Web(HttpMethod.Post, id, web, "/go", null, ct);
    public Task<AssistantConversationDto> SkipWebAsync(Guid id, Guid web, CancellationToken ct = default) => Web(HttpMethod.Post, id, web, "/skip", null, ct);
    public Task<AssistantConversationDto> StopWebAsync(Guid id, Guid web, CancellationToken ct = default) => Web(HttpMethod.Post, id, web, "/stop", null, ct);
    public Task<AssistantConversationDto> WidenWebAsync(Guid id, Guid web, bool widen, CancellationToken ct = default) => Web(HttpMethod.Post, id, web, widen ? "/widen" : "/keep", null, ct);
    public Task<AssistantConversationDto> MoreWebAsync(Guid id, Guid web, bool more, CancellationToken ct = default) => Web(HttpMethod.Post, id, web, more ? "/more" : "/enough", null, ct);
    /// <summary>M9.3 (D300): at the limit of the looks at my projects, going on or answering with what it found.</summary>
    public Task<AssistantConversationDto> MoreLooksAsync(Guid id, Guid look, bool more, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/looks/{look:D}{(more ? "/more" : "/enough")}", null, ct);
    public Task<AssistantConversationDto> CancelAssistantAsync(Guid id, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/cancel", null, ct);
    public Task<AssistantConversationDto> RunAssistantCardAsync(Guid id, Guid card, AssistantRunRequest request, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/cards/{card:D}/run", request, ct);
    public Task<AssistantConversationDto> DismissAssistantCardAsync(Guid id, Guid card, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/cards/{card:D}/dismiss", null, ct);
    /// <summary>M9.5 (257 A): «Más» on the Compositor's phrases.</summary>
    public Task<AssistantConversationDto> MoreOfAssistantCardAsync(Guid id, Guid card, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/cards/{card:D}/more", null, ct);
    public Task<AssistantConversationDto> UndoAssistantStepAsync(Guid id, Guid step, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/steps/{step:D}/undo", null, ct);
    public Task<AssistantConversationDto> StopAssistantStepAsync(Guid id, Guid step, CancellationToken ct = default) =>
        Send<AssistantConversationDto>(HttpMethod.Post, $"api/assistant/conversations/{id:D}/steps/{step:D}/stop", null, ct);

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
    /// <summary>D235 (170 C): «Mantener y no avisar más», «Excluir del proyecto» or «Incluir de nuevo», the selection's counts and
    /// «Quitarlos del proyecto», for several files of a folder.</summary>
    public Task<ProjectSourcesDto> KeepGoneItemsAsync(Guid id, Guid sourceId, SourceItemsRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/{sourceId:D}/items/keep", request, ct);
    public Task<ProjectSourcesDto> SetItemsExcludedAsync(Guid id, Guid sourceId, SourceItemsExcludeRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/{sourceId:D}/items/exclude", request, ct);
    public Task<SourceItemsImpactDto> ItemsImpactAsync(Guid id, Guid sourceId, SourceItemsRequest request, CancellationToken ct = default) =>
        Send<SourceItemsImpactDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/{sourceId:D}/items/impact", request, ct);
    public Task<ProjectSourcesDto> RemoveItemsAsync(Guid id, Guid sourceId, SourceItemsRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/{sourceId:D}/items/remove", request, ct);
    public Task<ProjectSourcesDto> SetSourceLanguageAsync(Guid id, Guid sourceId, SourceLanguageRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Put, $"api/projects/{id:D}/sources/{sourceId:D}/language", request, ct);
    public Task<ProjectSourcesDto> SetSourceRangeAsync(Guid id, Guid sourceId, SourceRangeRequest request, CancellationToken ct = default) =>
        Send<ProjectSourcesDto>(HttpMethod.Put, $"api/projects/{id:D}/sources/{sourceId:D}/range", request, ct);
    public Task<WaveformDto> WaveformAsync(Guid id, Guid itemId, int bins, CancellationToken ct = default) =>
        Get<WaveformDto>($"api/projects/{id:D}/sources/items/{itemId:D}/waveform?bins={bins}", ct);
    /// <summary>A piece of a copied file to listen to, decoded exactly: 48 kHz mono 16-bit samples,
    /// at most 30 s per request, empty at the end of the file.</summary>
    /// <summary>M2 (176 D, 177 A): a folder about to be added, counted, and whether it would be refused.</summary>
    public Task<SourceFolderCheckDto> CheckSourceFolderAsync(Guid id, string path, CancellationToken ct = default) =>
        Send<SourceFolderCheckDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/folder-check", new SourceFolderCheckRequest(path), ct);
    /// <summary>S9 (D129): the audio tracks of files or a folder about to be added.</summary>
    public Task<TrackProbeDto> ProbeTracksAsync(Guid id, TrackProbeRequest request, CancellationToken ct = default) =>
        Send<TrackProbeDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/tracks", request, ct);

    /// <summary>S9: a piece of a track of a file not added yet (48 kHz mono 16-bit samples).</summary>
    public Task<byte[]> TrackAudioAsync(TrackAudioRequest request, CancellationToken ct = default) =>
        Send<byte[]>(HttpMethod.Post, "api/tracks/audio", request, ct);

    public Task<byte[]> AudioAsync(Guid id, Guid itemId, long startMs, long lengthMs, CancellationToken ct = default) =>
        Get<byte[]>(FormattableString.Invariant($"api/projects/{id:D}/sources/items/{itemId:D}/audio?start={startMs}&length={lengthMs}"), ct);
    /// <summary>A piece of the copy cleaned as a save cleans a clip, or, not <paramref name="clean"/>, only without the room's echo (D318), in
    /// one piece up to two minutes (§13).</summary>
    public Task<byte[]> CleanAudioAsync(Guid id, Guid itemId, long startMs, long lengthMs, bool clean = true, CancellationToken ct = default) =>
        Get<byte[]>(FormattableString.Invariant($"api/projects/{id:D}/sources/items/{itemId:D}/audio?start={startMs}&length={lengthMs}&{(clean ? "clean" : "echo")}=true"), ct);
    /// <summary>No time limit: reading a link can wait for yt-dlp to update itself first (D77).</summary>
    public Task<LinkCheckDto> CheckLinkAsync(string url, CancellationToken ct = default) =>
        Send<LinkCheckDto>(HttpMethod.Post, "api/links/check", new LinkCheckRequest(url), ct, _stream);

    // S4: preparation and voices.
    public Task<ProjectVoicesDto> VoicesAsync(Guid id, int pool = 24, Guid? itemId = null, CancellationToken ct = default) =>
        Get<ProjectVoicesDto>($"api/projects/{id:D}/voices?pool={pool}" + (itemId is { } item ? $"&item={item:D}" : ""), ct);
    public Task<VoiceDto> AddVoiceAsync(Guid id, string name, CancellationToken ct = default) =>
        Send<VoiceDto>(HttpMethod.Post, $"api/projects/{id:D}/voices", new VoiceCreateRequest(name), ct);
    public Task<VoiceDetailDto> VoiceAsync(Guid id, Guid voiceId, CancellationToken ct = default) =>
        Get<VoiceDetailDto>($"api/projects/{id:D}/voices/{voiceId:D}", ct);
    public Task<VoiceDto> RenameVoiceAsync(Guid id, Guid voiceId, string name, CancellationToken ct = default) =>
        Send<VoiceDto>(HttpMethod.Put, $"api/projects/{id:D}/voices/{voiceId:D}/name", new VoiceNameRequest(name), ct);
    public Task RemoveVoiceAsync(Guid id, Guid voiceId, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Delete, $"api/projects/{id:D}/voices/{voiceId:D}", null, ct);
    public Task<VoiceDto> SetVoiceStrictnessAsync(Guid id, Guid voiceId, VoiceStrictnessRequest request, CancellationToken ct = default) =>
        Send<VoiceDto>(HttpMethod.Put, $"api/projects/{id:D}/voices/{voiceId:D}/strictness", request, ct);
    public Task<VoiceDto> SetVoiceNamedAsync(Guid id, Guid voiceId, VoiceNamedRequest request, CancellationToken ct = default) =>
        Send<VoiceDto>(HttpMethod.Put, $"api/projects/{id:D}/voices/{voiceId:D}/named", request, ct);
    public Task<VoiceCountDto> VoiceCountAsync(Guid id, Guid voiceId, double min, double margin, CancellationToken ct = default) =>
        Get<VoiceCountDto>(FormattableString.Invariant($"api/projects/{id:D}/voices/{voiceId:D}/count?min={min}&margin={margin}"), ct);
    public Task SetPhraseLabelAsync(Guid id, string phraseId, PhraseLabelRequest request, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Put, $"api/projects/{id:D}/phrases/{Uri.EscapeDataString(phraseId)}/label", request, ct);
    public Task AnswerSourceAsync(Guid id, Guid itemId, SourceAnswerRequest request, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Put, $"api/projects/{id:D}/sources/items/{itemId:D}/answer", request, ct);
    public Task DeclineSingleVoiceAsync(Guid id, Guid itemId, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Post, $"api/projects/{id:D}/sources/items/{itemId:D}/decline-single", null, ct);
    /// <summary>D278 (225 A2): a voice I keep saying «No» to, named, undone or set aside.</summary>
    public Task<VoiceDto> NameNewVoiceAsync(Guid id, NewVoiceNameRequest request, CancellationToken ct = default) =>
        Send<VoiceDto>(HttpMethod.Post, $"api/projects/{id:D}/voices/new/name", request, ct);
    public Task UndoNewVoiceAsync(Guid id, Guid voiceId, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Post, $"api/projects/{id:D}/voices/{voiceId:D}/new/undo", null, ct);
    public Task SetAsideNewVoiceAsync(Guid id, IReadOnlyList<string> phraseIds, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Post, $"api/projects/{id:D}/voices/new/aside", new NewVoiceSetAsideRequest(phraseIds), ct);
    /// <summary>N2 (163 A): «Vídeo del momento», the phrase's moment cut from its original (the MP4 is on this PC).</summary>
    public Task<MomentVideoDto> MomentVideoAsync(Guid id, Guid itemId, long phraseStartMs, long phraseEndMs, CancellationToken ct = default) =>
        Get<MomentVideoDto>(FormattableString.Invariant($"api/projects/{id:D}/sources/items/{itemId:D}/moment?start={phraseStartMs}&end={phraseEndMs}"), ct);
    /// <summary>N2 (164 A): «Otras frases de este momento».</summary>
    public Task<MomentPhrasesDto> MomentPhrasesAsync(Guid id, Guid itemId, long phraseStartMs, long phraseEndMs, CancellationToken ct = default) =>
        Get<MomentPhrasesDto>(FormattableString.Invariant($"api/projects/{id:D}/sources/items/{itemId:D}/moment/phrases?start={phraseStartMs}&end={phraseEndMs}"), ct);
    /// <summary>«Abrir en mi reproductor»: the original opened with the system's own program.</summary>
    public Task OpenOriginalAsync(Guid id, Guid itemId, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Post, $"api/projects/{id:D}/sources/items/{itemId:D}/open-original", null, ct);
    public Task<ModelsDto> ChooseGpuAsync(string uuid, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, "api/models/gpu", new GpuChoiceRequest(uuid), ct);

    /// <summary>M1 (D259): the language model's extra memory, used from its next load.</summary>
    public Task<ModelsDto> SetLlmExtraMemoryAsync(int mib, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, "api/models/extra-memory", new LlmExtraMemoryRequest(mib), ct);
    public Task<ModelsDto> SetWebRequestsAsync(int requests, CancellationToken ct = default) =>
        Send<ModelsDto>(HttpMethod.Post, "api/models/web-requests", new LlmWebRequestsRequest(requests), ct);

    // S5: extraction and the Library.
    public Task<ExtractionDto> ExtractionAsync(Guid id, CancellationToken ct = default) =>
        Get<ExtractionDto>($"api/projects/{id:D}/extraction", ct);
    public Task<ExtractionDto> StartExtractionAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/extraction/start", null, ct);
    public Task<ExtractionDto> PauseExtractionAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/extraction/pause", null, ct);
    public Task<ExtractionDto> ResumeExtractionAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/extraction/resume", null, ct);
    /// <summary>M2 (178 B): «Pausar» in the project banner pauses the sources' copying and preparation and the extraction together;
    /// «Reanudar» undoes it.</summary>
    public Task<ExtractionDto> PauseWorkAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/work/pause", null, ct);
    public Task<ExtractionDto> ResumeWorkAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/work/resume", null, ct);
    public Task<ExtractionDto> CancelExtractionAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/extraction/cancel", null, ct);
    /// <summary>s8.3: every file whose extraction failed goes back to the queue.</summary>
    public Task<ExtractionDto> RetryFailedExtractionAsync(Guid id, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/extraction/retry-failed", null, ct);
    public Task<ExtractionDto> ReextractAsync(Guid id, Guid itemId, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/sources/items/{itemId:D}/reextract", null, ct);
    /// <summary>A file's «Modelo local» box: the model's activity and its latest responses.</summary>
    public Task<ExtractionConsoleDto> ExtractionConsoleAsync(Guid id, Guid itemId, CancellationToken ct = default) =>
        Get<ExtractionConsoleDto>($"api/projects/{id:D}/extraction/items/{itemId:D}/console", ct);
    public Task<ClipLibraryDto> ClipsAsync(Guid id, CancellationToken ct = default) =>
        Get<ClipLibraryDto>($"api/projects/{id:D}/clips", ct);
    /// <summary>M2: only what changed after <paramref name="since"/> (a revision this client shows), when the Engine still remembers it;
    /// otherwise the whole Library (<see cref="ClipLibraryDto.Partial"/> says which).</summary>
    public Task<ClipLibraryDto> ClipsSinceAsync(Guid id, long since, CancellationToken ct = default) =>
        Get<ClipLibraryDto>(FormattableString.Invariant($"api/projects/{id:D}/clips?since={since}"), ct);
    /// <summary>227 A: keeps the project's order of the Library's table; no column is «Más recientes primero».</summary>
    public Task<LibraryOrderDto> SetLibraryOrderAsync(Guid id, LibraryOrderDto order, CancellationToken ct = default) =>
        Send<LibraryOrderDto>(HttpMethod.Put, $"api/projects/{id:D}/library/order", order, ct);
    /// <summary>A piece of a clip's master: 48 kHz mono 16-bit samples, at most 30 s, empty past its end.</summary>
    public Task<byte[]> ClipAudioAsync(Guid id, string clipId, long startMs, long lengthMs, CancellationToken ct = default) =>
        Get<byte[]>(FormattableString.Invariant($"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/audio?start={startMs}&length={lengthMs}"), ct);

    /// <summary>D251: the gain a clip is played and exported with.</summary>
    public Task<ClipLevelDto> ClipLevelAsync(Guid id, string clipId, CancellationToken ct = default) =>
        Get<ClipLevelDto>($"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/level", ct);

    // S7: editing in the Library.
    /// <summary>The editor shows a cleaned clip: its cleaning is made ready ahead of the save (§13).</summary>
    public Task ReadyCleaningAsync(Guid id, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Post, $"api/projects/{id:D}/clips/cleaning", null, ct);
    public Task<ClipChangeDto> SaveClipAsync(Guid id, string clipId, ClipSaveRequest request, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/save", request, ct);
    public Task<ClipChangeDto> RejectClipAsync(Guid id, string clipId, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/reject", null, ct);
    public Task<ClipChangeDto> RecoverClipAsync(Guid id, string clipId, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/recover", null, ct);
    public Task<ClipChangeDto> UndoClipAsync(Guid id, string clipId, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/undo", null, ct);
    /// <summary>M9.5: what deleting these rejected clips would take, and the deletion.</summary>
    public Task<ClipDeleteCheckDto> CheckDeleteClipsAsync(Guid id, ClipIdsRequest request, CancellationToken ct = default) =>
        Send<ClipDeleteCheckDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/delete/check", request, ct);
    public Task<ClipChangeDto> DeleteClipsAsync(Guid id, ClipIdsRequest request, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/delete", request, ct);
    public Task<ClipLibraryDto> ReclassifyAsync(Guid id, CancellationToken ct = default) =>
        Send<ClipLibraryDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/reclassify", null, ct);
    public Task<ClipLibraryDto> ReextractLibraryAsync(Guid id, bool keepReviewed, Guid? voiceId = null, bool onlyCut = false, CancellationToken ct = default) =>
        Send<ClipLibraryDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/reextract", new LibraryReextractRequest(keepReviewed, voiceId, onlyCut), ct);

    // N2: the phrase composer (D212).
    public Task<ComposerDto> ComposerAsync(Guid id, CancellationToken ct = default) => Get<ComposerDto>($"api/projects/{id:D}/composer", ct);
    public Task<InventoryDto> InventoryAsync(Guid id, Guid voiceId, CancellationToken ct = default) =>
        Get<InventoryDto>($"api/projects/{id:D}/composer/voices/{voiceId:D}/inventory", ct);
    /// <summary>D242: the kinds of a character's loose words; the first time it may load the language model, so it is a long call.</summary>
    public Task<WordKindsDto> WordKindsAsync(Guid id, Guid voiceId, CancellationToken ct = default) =>
        Send<WordKindsDto>(HttpMethod.Get, $"api/projects/{id:D}/composer/voices/{voiceId:D}/word-kinds", null, ct, _stream);
    public Task<ComposerProposalsDto> ProposeAsync(Guid id, ComposerProposeRequest request, CancellationToken ct = default) =>
        Send<ComposerProposalsDto>(HttpMethod.Post, $"api/projects/{id:D}/composer/propose", request, ct, _stream);
    /// <summary>D229: the project's running Compositor request, for its live console.</summary>
    public Task<ComposerProgressDto> ComposerProgressAsync(Guid id, CancellationToken ct = default) =>
        Get<ComposerProgressDto>($"api/projects/{id:D}/composer/progress", ct);

    public Task<ComposerProgressDto> PauseComposerAsync(Guid id, CancellationToken ct = default) =>
        Send<ComposerProgressDto>(HttpMethod.Post, $"api/projects/{id:D}/composer/pause", null, ct);

    public Task<ComposerProgressDto> ResumeComposerAsync(Guid id, CancellationToken ct = default) =>
        Send<ComposerProgressDto>(HttpMethod.Post, $"api/projects/{id:D}/composer/resume", null, ct);

    public Task<ComposerProgressDto> CancelComposerAsync(Guid id, CancellationToken ct = default) =>
        Send<ComposerProgressDto>(HttpMethod.Post, $"api/projects/{id:D}/composer/cancel", null, ct);
    public Task<ComposedLineDto> CoverLineAsync(Guid id, ComposerLineRequest request, CancellationToken ct = default) =>
        Send<ComposedLineDto>(HttpMethod.Post, $"api/projects/{id:D}/composer/cover", request, ct);
    /// <summary>A line's montage: 48 kHz mono 16-bit samples, at most 30 s.</summary>
    public Task<byte[]> ComposedAudioAsync(Guid id, ComposerMontageRequest request, CancellationToken ct = default) =>
        Send<byte[]>(HttpMethod.Post, $"api/projects/{id:D}/composer/audio", request, ct);
    public Task<ClipChangeDto> SaveComposedAsync(Guid id, ComposerMontageRequest request, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/composer/save", request, ct);
    public Task<ClipChangeDto> SetComposedPiecesAsync(Guid id, string clipId, ComposedPiecesRequest request, CancellationToken ct = default) =>
        Send<ClipChangeDto>(HttpMethod.Post, $"api/projects/{id:D}/clips/{Uri.EscapeDataString(clipId)}/pieces", request, ct);
    public Task<ProjectCategoriesDto> SetProjectCompositionAsync(Guid id, bool? composition, CancellationToken ct = default) =>
        Send<ProjectCategoriesDto>(HttpMethod.Put, $"api/projects/{id:D}/composition", new ProjectCompositionRequest(composition), ct);
    /// <summary>«Ver el modelo» on «Frases compuestas» (D219): the composer's latest requests.</summary>
    public Task<ComposerConsoleDto> ComposerConsoleAsync(Guid id, CancellationToken ct = default) =>
        Get<ComposerConsoleDto>($"api/projects/{id:D}/composition/console", ct);
    /// <summary>«Volver a componer» (D217): the pass's pending lines are composed again.</summary>
    public Task<ExtractionDto> RecomposeAsync(Guid id, Guid? voiceId = null, CancellationToken ct = default) =>
        Send<ExtractionDto>(HttpMethod.Post, $"api/projects/{id:D}/composition/recompose" + (voiceId is { } v ? $"?voice={v:D}" : ""), null, ct);
    public Task<ProcessingSettingsDto> DismissComposerNoticeAsync(CancellationToken ct = default) =>
        Send<ProcessingSettingsDto>(HttpMethod.Post, "api/settings/composer-notice", null, ct);

    public Task<IReadOnlyList<DiagnosticEventDto>> DiagnosticsAsync(CancellationToken ct = default) => Get<IReadOnlyList<DiagnosticEventDto>>("api/diagnostics", ct);
    public Task ReportAsync(IReadOnlyList<DiagnosticEventDto> events, CancellationToken ct = default) => Send<object>(HttpMethod.Post, "api/diagnostics", new DiagnosticReportRequest(events), ct);
    public Task<string> DiagnosticsFolderAsync(CancellationToken ct = default) => Get<string>("api/diagnostics/folder", ct);
    /// <summary>S11.1 (D176 112 A): Clipper's license and the third-party components.</summary>
    public Task<LicensesDto> LicensesAsync(CancellationToken ct = default) => Get<LicensesDto>("api/licenses", ct);
    /// <summary>S10: the errors recorded after <paramref name="since"/>, for the count next to «Incidencias».</summary>
    public Task<int> DiagnosticErrorsAsync(DateTimeOffset since, CancellationToken ct = default) =>
        Get<int>("api/diagnostics/errors?since=" + Uri.EscapeDataString(since.UtcDateTime.ToString("o", System.Globalization.CultureInfo.InvariantCulture)), ct);

    // Error reports (D138, D197): gathered here, copied by the client; Clipper sends none.
    public Task<ReportPreviewDto> PreviewReportAsync(ReportPreviewRequest request, CancellationToken ct = default) =>
        Send<ReportPreviewDto>(HttpMethod.Post, "api/reports/preview", request, ct);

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

    // S8: exports.
    public Task<IReadOnlyList<ExportProfileDto>> ExportProfilesAsync(CancellationToken ct = default) =>
        Get<IReadOnlyList<ExportProfileDto>>("api/exports/profiles", ct);
    public Task<ExportProfileDto> CreateExportProfileAsync(ExportProfileRequest request, CancellationToken ct = default) =>
        Send<ExportProfileDto>(HttpMethod.Post, "api/exports/profiles", request, ct);
    public Task<ExportProfileDto> UpdateExportProfileAsync(string id, ExportProfileRequest request, CancellationToken ct = default) =>
        Send<ExportProfileDto>(HttpMethod.Put, $"api/exports/profiles/{Uri.EscapeDataString(id)}", request, ct);
    public Task DeleteExportProfileAsync(string id, CancellationToken ct = default) =>
        Send<object>(HttpMethod.Delete, $"api/exports/profiles/{Uri.EscapeDataString(id)}", null, ct);
    public Task<ExportFolderDto> ExportFolderAsync(CancellationToken ct = default) => Get<ExportFolderDto>("api/exports/folder", ct);
    public Task<ExportFolderDto> SetExportFolderAsync(string path, CancellationToken ct = default) =>
        Send<ExportFolderDto>(HttpMethod.Put, "api/exports/folder", new ExportFolderRequest(path), ct);
    public Task<ExportStateDto> ExportStateAsync(Guid id, CancellationToken ct = default) => Get<ExportStateDto>($"api/projects/{id:D}/export", ct);
    public Task<ExportPreviewDto> PreviewExportAsync(Guid id, ExportRequest request, CancellationToken ct = default) =>
        Send<ExportPreviewDto>(HttpMethod.Post, $"api/projects/{id:D}/export/preview", request, ct);
    public Task<ExportRunDto> StartExportAsync(Guid id, ExportRequest request, CancellationToken ct = default) =>
        Send<ExportRunDto>(HttpMethod.Post, $"api/projects/{id:D}/export/start", request, ct);
    public Task<ExportRunDto?> CancelExportAsync(Guid id, CancellationToken ct = default) =>
        Send<ExportRunDto?>(HttpMethod.Post, $"api/projects/{id:D}/export/cancel", null, ct);

    Task<T> Get<T>(string path, CancellationToken ct) => Send<T>(HttpMethod.Get, path, null, ct);

    async Task<T> Send<T>(HttpMethod method, string path, object? body, CancellationToken ct, HttpClient? client = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is byte[] bytes) request.Content = new ByteArrayContent(bytes);
        else if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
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
            if (typeof(T) == typeof(byte[])) return (T)(object)await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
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
