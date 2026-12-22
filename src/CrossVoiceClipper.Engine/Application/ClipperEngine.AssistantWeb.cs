using System.Globalization;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Web;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M6.2 (D257, D272–D274; Technical Architecture §40): a template's draft from the wikis, with the internet's own permission. The model searches and reads the wikis by itself,
/// with two tools and thinking, each page whole, and writes the categories from the situations it read; Clipper's rules hold every request it asks for, and every request is listed
/// with its site and its words. «Preguntar cada vez» asks once for the template, «Revisión automática» not at all; after that both go the same way.</summary>
public sealed partial class ClipperEngine
{
    const string InternetKey = "assistant_internet";

    WikiClient _wiki = null!;
    IReadOnlyList<WikiSite> _wikis = WikiSites.All;
    /// <summary>The wiki requests of each template asked for, by id; guarded by <see cref="_assistantSync"/>.</summary>
    readonly Dictionary<Guid, WebWork> _webs = [];

    /// <summary>One template's searches and readings: the message they come from, its requests in order, and what Clipper's rules count.</summary>
    sealed class WebWork(Guid id, Guid conversation, AssistantAsked turn, bool auto, CancellationToken closing)
    {
        public readonly Guid Id = id;
        public readonly Guid Conversation = conversation;
        public readonly AssistantAsked Turn = turn;
        /// <summary>What «Parar», the internet switched off or the conversation forgotten cancels.</summary>
        public readonly CancellationTokenSource Stop = CancellationTokenSource.CreateLinkedTokenSource(closing);
        public readonly List<WebRequest> Requests = [];
        /// <summary>The sites that said no: none is asked again for this template.</summary>
        public readonly HashSet<string> Refused = [];
        public bool Auto = auto;
        /// <summary>The site of a page's address in my message: the model reads that wiki through it (a wiki of wiki.gg in another language has its own API).</summary>
        public WikiSite? Named;
        /// <summary>It may go: «Revisión automática», or my press on its question (D273).</summary>
        public bool Approved = auto;
        /// <summary>The loop is under way; the model is thinking (between two requests); the draft is being made.</summary>
        public bool Looping, Thinking, Writing, Ended;
        public int Sent => Requests.Count(r => r.Sent);
    }

    /// <summary>A request to a wiki. <see cref="Words"/> are a search's words or a page's title; a page keeps its text, so a later part of it is not a request.</summary>
    sealed class WebRequest(string kind, WikiSite? site, string host, string words)
    {
        public readonly Guid Id = Guid.NewGuid();
        public readonly string Kind = kind;
        public readonly WikiSite? Site = site;
        public readonly string Host = host;
        public readonly string Words = words;
        public string? Address;
        public AssistantWebState State = AssistantWebState.Going;
        public AssistantTextDto? Note;
        public IReadOnlyList<WikiHit>? Hits;
        public WikiPage? Page;
        public string Text = "";
        public readonly HashSet<int> PartsRead = [];
        /// <summary>Refused before it could go: a site off Clipper's list, or one that had already said no.</summary>
        public bool Unsent;
        public bool Sent => !Unsent;
    }

    void InitializeWeb(AssistantOptions options)
    {
        _wikis = options.Wikis ?? WikiSites.All;
        _wiki = new WikiClient(options.WikiLoopback, options.WikiTimeout);
    }

    /// <summary>Any wiki of wiki.gg, beside the list (D273, D274): only with the list that ships, not a test's own.</summary>
    bool AnyWikiGg => ReferenceEquals(_wikis, WikiSites.All);

    bool InternetOn() => (_app.Get(InternetKey) ?? AssistantModes.Ask) != AssistantModes.Off;

    // ------------------------------------------------------------------ the permission, apart from the actions' (D272)

    /// <summary>«Revisión automática» of the internet only for a model measured with it; any other asks.</summary>
    static IReadOnlyList<string> InternetModesFor(string ability) =>
        ability == AssistantAbility.Alone ? [AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto] : [AssistantModes.Off, AssistantModes.Ask];

    string AssistantInternetNow(string ability)
    {
        var chosen = _app.Get(InternetKey) ?? AssistantModes.Ask;
        return InternetModesFor(ability).Contains(chosen) ? chosen : AssistantModes.Ask;
    }

    public AssistantDto SetAssistantInternet(string mode)
    {
        if (!InternetModesFor(AssistantAbilityNow()).Contains(mode)) throw new ClipperException(ErrorCodes.InvalidRequest, "assistant internet " + mode);
        _app.Set((InternetKey, mode));
        // Switched off, nothing more goes: what was under way stops.
        if (mode == AssistantModes.Off)
        {
            List<WebWork> every;
            lock (_assistantSync) every = [.. _webs.Values];
            foreach (var work in every) StopWebWork(work);
        }
        RaiseAssistant(null);
        return GetAssistant();
    }

    /// <summary>«Revisión automática» is for one template: once its searches end, with a draft or without one, the next one asks again. While one waits for my press, another template
    /// asks too (<see cref="WebAsync"/>).</summary>
    void EndAutomatic(WebWork work)
    {
        if (!work.Auto || _app.Get(InternetKey) != AssistantModes.Auto) return;
        _app.Set((InternetKey, AssistantModes.Ask));
        // Every window shows the setting, not only this conversation's.
        RaiseAssistant(null);
    }

    // ------------------------------------------------------------------ a message that goes to the wikis

    static AssistantPiece WebPiece(WebWork work) => new(null, Web: work.Id);

    /// <summary>The first request said it cannot, for the internet or a template from a list, and the message's words are about a template's lines or a wiki: the wikis are searched for
    /// it, at once in «Revisión automática», after one question in «Preguntar cada vez». Nothing goes to the model here; the searches start once the question ends.</summary>
    Task WebAsync(AssistantTalk talk, AssistantAsked turn, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var ability = AssistantAbilityNow();
        if (AssistantInternetNow(ability) == AssistantModes.Off)
        {
            Finish(turn, [Say(Tx("Assistant.Web.Off")), new(new AssistantBlockDto(Paste: true))], "said the internet is switched off in its permission, so they can paste the page's text");
            return Task.CompletedTask;
        }
        bool auto;
        // One template at a time in «Revisión automática»: while another waits for my press, this one asks.
        lock (_assistantSync) auto = AssistantInternetNow(ability) == AssistantModes.Auto && !_webs.Values.Any(w => w.Auto && !w.Ended);
        var work = new WebWork(Guid.NewGuid(), talk.Id, turn, auto, _assistantStop.Token);
        var named = WikiAddresses.In(turn.Question, _wikis, anyWikiGg: AnyWikiGg);
        if (named is { Site: null } address)
        {
            // A page of a site off Clipper's list: it is never asked, in any mode.
            work.Requests.Add(new WebRequest(AssistantWebKinds.Page, null, address.Host, address.Address)
            {
                State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.NotListed", ("site", TextOf(address.Host))),
                Address = address.Address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? address.Address : null,
            });
            work.Ended = true;
            Keep(work);
            Finish(turn, [WebPiece(work)], $"said that {address.Host} is not on Clipper's list of wikis it may read, so they can paste the page's text");
            return Task.CompletedTask;
        }
        lock (_assistantSync)
            if (_draft is { } there)
            {
                work.Stop.Dispose();
                var (shown, said) = ShowTheOne(there);
                Finish(turn, shown, said);
                return Task.CompletedTask;
            }
        work.Named = named?.Site;
        Keep(work);
        Finish(turn, [Say(Tx(auto ? "Assistant.Web.Search.Auto" : "Assistant.Web.Search.Ask")), WebPiece(work)],
            auto ? "started searching the wikis for the template's lines" : "asked whether to search the wikis for the template's lines");
        if (auto) StartWebLoop(work);
        return Task.CompletedTask;
    }

    /// <summary>Kept with its conversation; switched off or forgotten meanwhile, it ends at once instead.</summary>
    void Keep(WebWork work)
    {
        lock (_assistantSync)
        {
            _webs[work.Id] = work;
            if (!work.Ended && (!InternetOn() || !_talks.ContainsKey(work.Conversation))) work.Ended = true;
        }
    }

    // ------------------------------------------------------------------ the model searches and reads (D274)

    void StartWebLoop(WebWork work)
    {
        lock (_assistantSync)
        {
            if (work.Looping || work.Ended) return;
            work.Looping = true;
        }
        Interlocked.Increment(ref _questions);
        _ = Task.Run(() => RunWebAsync(work));
    }

    /// <summary>The model's steps, each under a turn of its own so a question goes in between: the tools it calls go out within Clipper's rules, and its last answer is the template's
    /// categories, or nothing. Then the draft.</summary>
    async Task RunWebAsync(WebWork work)
    {
        var token = work.Stop.Token;
        try
        {
            await AsQuestionAsync(async () =>
            {
                var messages = WebTools.Start(work.Turn.Question, work.Turn.Language, _wikis, AnyWikiGg);
                // The calls made, and which result each one's id has: a result left out of the conversation can be asked for again.
                var seen = new HashSet<string>();
                var keys = new Dictionary<string, string>();
                var plain = false;
                WebResult? result = null;
                for (var step = 0; ; step++)
                {
                    token.ThrowIfCancellationRequested();
                    int sent;
                    lock (_assistantSync) sent = work.Sent;
                    var last = plain || step >= WebTools.MostSteps - 1 || sent >= WebTools.MostRequests;
                    var answer = await StepAsync(work, messages, last, think: !plain, token).ConfigureAwait(false);
                    foreach (var id in ToolConversation.LeftOut(messages))
                        if (keys.Remove(id, out var key)) seen.Remove(key);
                    // A call cut off by the step's limit is not one: once more, without thinking, with what it read.
                    if (!answer.Whole && answer.Calls.Count > 0 && !plain)
                    {
                        plain = true;
                        continue;
                    }
                    if (answer.Calls.Count == 0 || last)
                    {
                        result = WebTools.ReadResult(answer.Content);
                        // Its thinking used the whole step and it wrote nothing: once more, without thinking, with what it read.
                        if (result is null && !plain && (!answer.Whole || answer.Content.Trim().Length == 0))
                        {
                            plain = true;
                            continue;
                        }
                        break;
                    }
                    messages.Add(ToolConversation.Called(answer.Content, [.. answer.Calls.Select(c => (c.Id, c.Name, ToolConversation.Arguments(c.Arguments) is null ? "{}" : c.Arguments))]));
                    foreach (var call in answer.Calls)
                    {
                        var key = call.Name + "\n" + call.Arguments;
                        var text = seen.Add(key)
                            ? await ToolAsync(work, call, token).ConfigureAwait(false)
                            : "You already did exactly this, and its answer is above. Do something else, or answer.";
                        keys[call.Id] = key;
                        messages.Add(ToolConversation.Answered(call.Id, text));
                    }
                }
                await EndWebAsync(work, result, token).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            var typed = ex as ClipperException;
            SafeLog(typed is null ? DiagnosticLevels.Error : DiagnosticLevels.Warning, typed?.Code ?? ErrorCodes.Unexpected, typed?.Args, typed?.Detail ?? ex.ToString());
            var said = typed?.Code switch
            {
                ErrorCodes.ModelsLlmLoadFailed => "Assistant.Web.ModelFailed",
                ErrorCodes.AssistantFailed => "Assistant.Web.Unread",
                _ => "Assistant.Web.Failed",
            };
            Append(work, [Say(Tx(said)), new(new AssistantBlockDto(Paste: true))], "");
        }
        finally
        {
            lock (_assistantSync)
            {
                work.Looping = false;
                work.Thinking = false;
                work.Ended = true;
            }
            EndAutomatic(work);
            Interlocked.Decrement(ref _questions);
            RaiseAssistant(work.Conversation);
            LetQuestionLlmGo();
        }
    }

    /// <summary>One step of the model, with what it read first left out when the conversation outgrows the context, and again if llama-server says it still does not fit.</summary>
    async Task<AssistantToolAnswer> StepAsync(WebWork work, List<JsonObject> messages, bool last, bool think, CancellationToken token)
    {
        var tokens = think ? WebTools.StepTokens : WebTools.PlainTokens;
        // About three characters a token; nothing to fit with a model of unknown context.
        var room = _assistant.Context > 0 ? Math.Max(12_000, (_assistant.Context - tokens - 1024) * 3) : 0;
        lock (_assistantSync) work.Thinking = true;
        RaiseAssistant(work.Conversation);
        try
        {
            for (var attempt = 1; ; attempt++)
            {
                ToolConversation.Fit(messages, room);
                List<JsonObject> sent = last ? [.. messages, WebTools.Now()] : messages;
                try
                {
                    using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
                    return await _assistant.ToolsAsync(new AssistantToolsPrompt(sent, last ? null : WebTools.Tools(), think, tokens, WebTools.Temperature, WebTools.TopP, WebTools.TopK), token)
                        .ConfigureAwait(false);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && ex.Args.TryGetValue("reason", out var why) && why == "context" && attempt < 4)
                {
                    room = (int)((room > 0 ? room : ToolConversation.Size(messages)) * 0.7);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && !last && ex.Detail?.Contains("parse tool call", StringComparison.OrdinalIgnoreCase) == true)
                {
                    // It wrote a call llama-server could not read: as a step cut off, once more without thinking.
                    return new AssistantToolAnswer("", [], false);
                }
            }
        }
        finally
        {
            lock (_assistantSync) work.Thinking = false;
            RaiseAssistant(work.Conversation);
        }
    }

    /// <summary>A tool the model called: what Clipper's rules let go goes, as a request listed with its site and words; the model is told what came back, or why nothing went.</summary>
    async Task<string> ToolAsync(WebWork work, AssistantToolCall call, CancellationToken token)
    {
        if (call.Name is not (WebTools.Search or WebTools.Read)) return "There is no such tool.";
        if (ToolConversation.Arguments(call.Arguments) is not { } args) return "Error: the arguments are not JSON.";
        var wiki = ToolConversation.Text(args["wiki"]);
        var words = (ToolConversation.Text(call.Name == WebTools.Search ? args["words"] : args["title"]) ?? "").Trim();
        if (wiki is null) return "Error: «wiki» is a wiki's id or host, as text.";
        if (words.Length == 0) return call.Name == WebTools.Search ? "Write some words to search." : "Name the page to read.";
        if (call.Name == WebTools.Search && words.Length > WebTools.WordsMaxChars) return $"Search with fewer words: at most {WebTools.WordsMaxChars} characters.";
        var part = 1;
        if (args["part"] is JsonValue p && p.TryGetValue<int>(out var asked)) part = Math.Max(1, asked);
        // The wiki of a page's address in my message is read through that address's own site (a wiki.gg language has its own API).
        var site = work.Named is { } named && (string.Equals(wiki.Trim(), named.Host, StringComparison.OrdinalIgnoreCase) || string.Equals(wiki.Trim(), named.Id, StringComparison.OrdinalIgnoreCase))
            ? named : WikiAddresses.Site(wiki, _wikis, AnyWikiGg);
        var kind = call.Name == WebTools.Search ? AssistantWebKinds.Search : AssistantWebKinds.Page;
        WebRequest? request = null;
        string? answer = null;
        lock (_assistantSync)
        {
            if (site is null)
            {
                // A site off Clipper's list is never asked: the row says so, and nothing went.
                var host = wiki.Trim();
                work.Requests.Add(new WebRequest(kind, null, host.Length > 0 ? host : "?", words)
                    { State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.NotListed.Model", ("site", TextOf(host))) });
                answer = "That is not a wiki you can read: use an id of the list or a wiki.gg host.";
            }
            else if (work.Refused.Contains(site.Host))
            {
                work.Requests.Add(new WebRequest(kind, site, site.Host, words)
                    { State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.Refused.Before", ("site", TextOf(site.Host))) });
                answer = $"{site.Host} refused to be read by a program: it is not asked again.";
            }
            // A later part of a page already read comes from what Clipper kept: no request.
            else if (kind == AssistantWebKinds.Page && work.Requests.FirstOrDefault(r => r.Kind == AssistantWebKinds.Page && r.Site?.Host == site.Host && r.State == AssistantWebState.Read
                         && (string.Equals(r.Words, words, StringComparison.OrdinalIgnoreCase) || string.Equals(r.Page?.Title, words, StringComparison.OrdinalIgnoreCase))) is { Page: { } page } kept)
            {
                kept.PartsRead.Add(Math.Min(part, WebTools.Parts(kept.Text)));
                kept.Note = PageNote(kept);
                answer = WebTools.Part(page.Title, Licence(kept), kept.Text, part);
            }
            else if (work.Sent >= WebTools.MostRequests) return $"No more requests: {WebTools.MostRequests} is the most for a template.";
            // Switched off meanwhile: nothing more goes, and the template ends.
            else if (!InternetOn()) answer = "";
            else
            {
                request = new WebRequest(kind, site, site.Host, words);
                work.Requests.Add(request);
            }
        }
        if (request is null)
        {
            if (answer!.Length == 0)
            {
                Cancel(work.Stop);
                throw new OperationCanceledException(work.Stop.Token);
            }
            RaiseAssistant(work.Conversation);
            return answer;
        }
        await GoAsync(work, request, token).ConfigureAwait(false);
        lock (_assistantSync)
        {
            if (request.State != AssistantWebState.Read)
                return request.State switch
                {
                    AssistantWebState.Refused => $"{request.Host} refused to be read by a program: it is not asked again.",
                    AssistantWebState.Missing => request.Kind == AssistantWebKinds.Search ? $"{request.Host} does not exist." : $"There is no page «{words}».",
                    _ => $"{request.Host} did not answer.",
                };
            if (request.Kind == AssistantWebKinds.Search) return WebTools.Results(request.Hits ?? []);
            request.PartsRead.Add(Math.Min(part, WebTools.Parts(request.Text)));
            request.Note = PageNote(request);
            return WebTools.Part(request.Page!.Title, Licence(request), request.Text, part);
        }
    }

    /// <summary>A page's row: read whole, or how many of its parts.</summary>
    static AssistantTextDto PageNote(WebRequest page)
    {
        var parts = WebTools.Parts(page.Text);
        return page.PartsRead.Count >= parts ? Tx("Assistant.Web.Page.Whole") : Tx("Assistant.Web.Page.Parts", ("read", NumberOf(page.PartsRead.Count)), ("parts", NumberOf(parts)));
    }

    static string Licence(WebRequest page) => page.Page?.Licence is { Length: > 0 } licence ? licence : page.Site?.Licence ?? "";

    /// <summary>One request, sent: its answer in its place, and the event that records its site and outcome, never its words. Whatever happens, it does not stay under way.</summary>
    async Task GoAsync(WebWork work, WebRequest request, CancellationToken token)
    {
        RaiseAssistant(work.Conversation);
        var site = request.Site!;
        var (outcome, status, seconds) = (WikiOutcome.Failed, (int?)null, 0.0);
        try
        {
            if (request.Kind == AssistantWebKinds.Search)
            {
                var reply = await _wiki.SearchAsync(site, request.Words, token).ConfigureAwait(false);
                (outcome, status, seconds) = (reply.Outcome, reply.Status, reply.Seconds);
                lock (_assistantSync) request.Hits = reply.Value;
            }
            else
            {
                var reply = await _wiki.PageAsync(site, request.Words, token).ConfigureAwait(false);
                (outcome, status, seconds) = (reply.Outcome, reply.Status, reply.Seconds);
                if (reply.Value is { } page)
                {
                    var text = WebTools.Cleaned(page.Source);
                    lock (_assistantSync) (request.Page, request.Text, request.Address) = (page, text, site.PageAddress(page.Title));
                }
            }
        }
        catch (OperationCanceledException)
        {
            lock (_assistantSync) request.State = AssistantWebState.Stopped;
            RaiseAssistant(work.Conversation);
            throw;
        }
        catch (Exception ex)
        {
            // Its type only: a message could hold the request's words.
            SafeLog(DiagnosticLevels.Warning, ErrorCodes.Unexpected, null, "a wiki's answer could not be read: " + ex.GetType().Name);
            outcome = WikiOutcome.Failed;
        }
        lock (_assistantSync)
        {
            request.State = outcome switch
            {
                WikiOutcome.Read => AssistantWebState.Read,
                WikiOutcome.Refused or WikiOutcome.Local or WikiOutcome.OffSite or WikiOutcome.NotHttps => AssistantWebState.Refused,
                WikiOutcome.Missing => AssistantWebState.Missing,
                _ => AssistantWebState.Failed,
            };
            request.Note = outcome switch
            {
                WikiOutcome.Read when request.Kind == AssistantWebKinds.Search => Tn("Assistant.Web.Found", request.Hits?.Count ?? 0),
                WikiOutcome.Read => null,
                WikiOutcome.Refused => Tx("Assistant.Web.Refused", ("site", TextOf(site.Host))),
                WikiOutcome.Local => Tx("Assistant.Web.Local", ("site", TextOf(site.Host))),
                WikiOutcome.OffSite => Tx("Assistant.Web.OffSite", ("site", TextOf(site.Host))),
                WikiOutcome.NotHttps => Tx("Assistant.Web.NotHttps", ("site", TextOf(site.Host))),
                WikiOutcome.Missing => Tx(request.Kind == AssistantWebKinds.Search ? "Assistant.Web.Missing.Wiki" : "Assistant.Web.Missing.Page"),
                WikiOutcome.Timeout => Tx("Assistant.Web.Timeout"),
                WikiOutcome.TooLarge => Tx("Assistant.Web.TooLarge"),
                _ => Tx("Assistant.Web.Failed"),
            };
            // A site that said no is not asked again for this template.
            if (request.State == AssistantWebState.Refused) work.Refused.Add(site.Host);
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantWeb, new Dictionary<string, string>
        {
            ["site"] = site.Host, ["kind"] = request.Kind, ["outcome"] = outcome.ToString(), ["status"] = status?.ToString(CultureInfo.InvariantCulture) ?? "",
            ["seconds"] = seconds.ToString("0.00", CultureInfo.InvariantCulture),
        });
        RaiseAssistant(work.Conversation);
    }

    /// <summary>How the template's searches end: a draft of the categories the model read, with the pages it read and their licence; or nothing, and «Pegar el texto».</summary>
    async Task EndWebAsync(WebWork work, WebResult? result, CancellationToken token)
    {
        if (result is not { Categories.Count: > 0 })
        {
            Append(work, [Say(Tx(result?.Nothing is not null ? "Assistant.Web.Nothing" : "Assistant.Web.Unread")), new(new AssistantBlockDto(Paste: true))],
                "found no page with the lines for the template; they can paste the text");
            return;
        }
        List<DraftPage> pages;
        string source;
        lock (_assistantSync)
        {
            var read = work.Requests.Where(r => r is { Kind: AssistantWebKinds.Page, State: AssistantWebState.Read, Page: not null }).ToList();
            // Categories with no page read are the model's own idea, not a template from a wiki (D274).
            if (read.Count == 0) (pages, source) = ([], "");
            else
            {
                // The pages it names as the template's, of the ones it read; all it read when it names none of them.
                var named = read.Where(r => result.Pages.Any(n => n.EndsWith(r.Page!.Title, StringComparison.OrdinalIgnoreCase) || n.EndsWith(r.Words, StringComparison.OrdinalIgnoreCase))).ToList();
                if (named.Count == 0) named = read;
                pages = [.. named.Select(r => new DraftPage(r.Page!.Title, r.Address ?? r.Site!.PageAddress(r.Page.Title), r.Site!.Name, Licence(r), r.Page.LicenceAddress ?? r.Site.LicenceAddress))];
                source = string.Join("\n\n", read.Select(r => r.Text));
                if (source.Length > WebTools.SourceMaxChars) source = source[..WebTools.SourceMaxChars];
                work.Writing = true;
            }
        }
        if (pages.Count == 0)
        {
            Append(work, [Say(Tx("Assistant.Web.Nothing")), new(new AssistantBlockDto(Paste: true))], "found no page with the lines for the template; they can paste the text");
            return;
        }
        RaiseAssistant(work.Conversation);
        try
        {
            var items = result.Categories.Select(c => new ListedCategory(c.Name, CategoryKinds.Speech, [], c.Definition))
                .DistinctBy(i => AssistantLanguage.Key(i.Name) is { Length: > 0 } key ? key : i.Name).ToList();
            HoldForDraft();
            try
            {
                using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
                var (blocks, told) = await DraftOfAsync(work.Turn, items, false, source.Length > 0 ? source : work.Turn.Question, pages, result.Name, token).ConfigureAwait(false);
                // 221 A: the draft first, and the list of requests under it.
                Append(work, blocks, told, beforeList: true);
            }
            finally { ReleaseForDraft(); }
        }
        finally
        {
            lock (_assistantSync) work.Writing = false;
        }
    }

    /// <summary>What ends the template's searches in the answer: the draft, above the list of requests (221 A), or why there is none, under it.</summary>
    void Append(WebWork work, List<AssistantPiece> pieces, string told, bool beforeList = false)
    {
        lock (_assistantSync)
        {
            var at = beforeList ? work.Turn.Blocks.FindIndex(b => b.Web == work.Id) : -1;
            work.Turn.Blocks = at < 0 ? [.. work.Turn.Blocks, .. pieces] : [.. work.Turn.Blocks.Take(at), .. pieces, .. work.Turn.Blocks.Skip(at)];
            if (told.Length > 0) work.Turn.Told = work.Turn.Told.Length > 0 ? work.Turn.Told + "; then " + told : told;
        }
        RaiseAssistant(work.Conversation);
    }

    // ------------------------------------------------------------------ what I press

    WebWork RequireWeb(Guid conversation, Guid web)
    {
        // Called inside _assistantSync.
        return _webs.TryGetValue(web, out var work) && work.Conversation == conversation ? work : throw new ClipperException(ErrorCodes.AssistantGone, "no wiki requests " + web.ToString("D"));
    }

    /// <summary>«Buscar» on the template's question (D273): the model searches and reads, within Clipper's rules.</summary>
    public AssistantConversationDto GoWeb(Guid conversation, Guid web)
    {
        if (AssistantInternetNow(AssistantAbilityNow()) == AssistantModes.Off) throw AssistantRefused("internetOff");
        WebWork work;
        lock (_assistantSync)
        {
            work = RequireWeb(conversation, web);
            if (work.Approved || work.Ended) throw new ClipperException(ErrorCodes.AssistantGone, "the wiki requests were already answered");
            work.Approved = true;
        }
        StartWebLoop(work);
        return Changed(conversation);
    }

    /// <summary>«No buscar» on the template's question: nothing goes.</summary>
    public AssistantConversationDto SkipWeb(Guid conversation, Guid web)
    {
        WebWork work;
        lock (_assistantSync)
        {
            work = RequireWeb(conversation, web);
            if (work.Approved || work.Ended) throw new ClipperException(ErrorCodes.AssistantGone, "the wiki requests were already answered");
            work.Ended = true;
        }
        Append(work, [Say(Tx("Assistant.Web.Skipped")), new(new AssistantBlockDto(Paste: true))], "did not search, as they asked; they can paste the text");
        return Changed(conversation);
    }

    /// <summary>«Parar»: nothing more goes, and no draft is made of it.</summary>
    public AssistantConversationDto StopWeb(Guid conversation, Guid web)
    {
        WebWork work;
        lock (_assistantSync) work = RequireWeb(conversation, web);
        StopWebWork(work);
        return Changed(conversation);
    }

    void StopWebWork(WebWork work)
    {
        lock (_assistantSync)
        {
            // One that ended has nothing to stop, and its «Revisión automática» already ended.
            if (work.Ended) return;
            // One that never started, waiting for its question, ends here; one under way ends when its loop sees the stop.
            if (!work.Looping) work.Ended = true;
        }
        // «Revisión automática» ends with it, as with its draft.
        EndAutomatic(work);
        Cancel(work.Stop);
        RaiseAssistant(work.Conversation);
    }

    // ------------------------------------------------------------------ as the clients see it

    /// <summary>Called inside _assistantSync.</summary>
    AssistantWebDto WebDto(WebWork work) => new(work.Id, work.Auto, !work.Approved && !work.Ended, work.Looping && work.Thinking && !work.Writing, work.Writing, work.Ended, work.Sent,
        WebTools.MostRequests,
        [.. work.Requests.Select(r => new AssistantWebRequestDto(r.Id, r.Kind, r.Host, r.Site?.Name ?? r.Host, Licence(r), r.Page?.Title ?? r.Words, r.State, r.Note, r.Address))]);

    /// <summary>The webs whose answer is no longer in a conversation (one forgotten, or its turns past the most kept) stop and go.</summary>
    void PruneWebs()
    {
        List<WebWork> gone;
        lock (_assistantSync)
        {
            gone = [.. _webs.Values.Where(w => !_talks.TryGetValue(w.Conversation, out var talk) || !talk.Turns.Contains(w.Turn))];
            foreach (var work in gone) _webs.Remove(work.Id);
        }
        foreach (var work in gone) StopWebWork(work);
    }

    /// <summary>The webs of a conversation that is forgotten stop with it.</summary>
    void ForgetWebs(Guid conversation)
    {
        List<WebWork> gone;
        lock (_assistantSync)
        {
            gone = [.. _webs.Values.Where(w => w.Conversation == conversation)];
            foreach (var work in gone) _webs.Remove(work.Id);
        }
        foreach (var work in gone) StopWebWork(work);
    }
}
