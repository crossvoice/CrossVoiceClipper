using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Engine.Infrastructure.Web;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>M6.2 (D257, D272–D274, D283; Technical Architecture §40): a template's draft, or a question's answer, from the wikis and, with my permission, from other pages, with the
/// internet's own permission. The model searches and reads by itself, with tools and thinking, each page whole, and writes the categories from the situations it read; Clipper's
/// rules hold every request it asks for, and every request is listed with its site and its words. «Preguntar cada vez» asks once for the template, «Revisión automática» not at all;
/// after that both go the same way, and both ask before going beyond the wikis and when the requests run out (233 A).
/// M9.2 (D304; §51.3): the same loop answers a question about a series, film or game of mine, fact by fact with the page of each (<see cref="WebFacts"/>), and one about Clipper from its
/// releases and issues on GitHub.</summary>
public sealed partial class ClipperEngine
{
    const string InternetKey = "assistant_internet";
    const string BrowserSearch = "https://duckduckgo.com/?q=";

    WikiClient _wiki = null!;
    IReadOnlyList<WikiSite> _wikis = WikiSites.All;
    bool _anyWikiOption, _webPlain;
    Uri _wikidataApi = null!, _steamStore = null!, _steamCommunity = null!, _gitHubApi = null!;
    /// <summary>The wiki requests of each template asked for, by id; guarded by <see cref="_assistantSync"/>.</summary>
    readonly Dictionary<Guid, WebWork> _webs = [];

    /// <summary>One template's searches and readings: the message they come from, its requests in order, and what Clipper's rules count.</summary>
    sealed class WebWork(Guid id, Guid conversation, AssistantAsked turn, bool auto, int allowed, CancellationToken closing, string purpose = WebPurposes.Lines)
    {
        /// <summary>M9.2: what it looks for (<see cref="WebPurposes"/>).</summary>
        public readonly string Purpose = purpose;
        /// <summary>M9.2: Clipper's releases and issues read on GitHub, each a page a fact can come from.</summary>
        public readonly List<WebFactPage> OnGitHub = [];
        /// <summary>260 B: the project's characters that the question needs and I have not written, so the search does not have them.</summary>
        public IReadOnlyList<string> Unsent = [];
        /// <summary>What <see cref="Waiting"/> waits for.</summary>
        public const string Widen = "widen", More = "more", Reply = "reply";
        public readonly Guid Id = id;
        public readonly Guid Conversation = conversation;
        /// <summary>The question whose answer shows it: my reply to what it asked takes it over (D297).</summary>
        public AssistantAsked Turn = turn;
        /// <summary>What «Parar», the internet switched off or the conversation forgotten cancels.</summary>
        public readonly CancellationTokenSource Stop = CancellationTokenSource.CreateLinkedTokenSource(closing);
        public readonly List<WebRequest> Requests = [];
        /// <summary>The sites that said no: none is asked again for this template.</summary>
        public readonly HashSet<string> Refused = new(StringComparer.OrdinalIgnoreCase);
        public bool Auto = auto;
        /// <summary>Its «Revisión automática» has gone back to asking: one given since then is the next template's.</summary>
        public bool GaveBack;
        /// <summary>The site of a page's address in my message: the model reads that wiki through it (a wiki of wiki.gg in another language has its own API).</summary>
        public WikiSite? Named;
        /// <summary>It may go: «Revisión automática», or my press on its question (D273).</summary>
        public bool Approved = auto;
        /// <summary>The loop is under way; the model is thinking (between two requests); the draft is being made.</summary>
        public bool Looping, Thinking, Writing, Ended;
        /// <summary>Which run of the loop is the current one: a run that paused does not touch the one my press started.</summary>
        public int Run;
        /// <summary>The parts of pages given to the model, kept ones too: reading them is progress though nothing goes out.</summary>
        public int Served;
        /// <summary>D283: 1 in the wikis, 2 beyond them, once I let it.</summary>
        public int Level = 1;
        /// <summary>D283: the requests it may make before it asks whether to go on; 0, no limit.</summary>
        public int Allowed = allowed;
        /// <summary>D283 (233 A): it waits for my press to go beyond the wikis («widen») or to go on after the limit («more»), or for my next message, which answers what it asked
        /// («reply», D297); the loop is not running meanwhile.</summary>
        public string? Waiting;
        /// <summary>D283: what the loop keeps while it waits for my press, to go on from there.</summary>
        public WebLoop? Loop;
        /// <summary>D283: a site's `robots.txt` once read, a wiki found by its host (null: none there), a game's Steam application.</summary>
        public readonly Dictionary<string, Robots> Robots = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, WikiSite?> Found = new(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, (string Id, string Name)> Apps = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Every request that went out, a `robots.txt` and a wiki's own `siteinfo` among them.</summary>
        public int Sent => Requests.Where(r => r.Sent).Sum(r => r.Calls);
    }

    /// <summary>D283: the model's conversation and Clipper's counts of it, kept while the loop waits for my press.</summary>
    sealed class WebLoop(List<JsonObject> messages)
    {
        public readonly List<JsonObject> Messages = messages;
        /// <summary>The calls made, and which result each one's id has: a result left out of the conversation can be asked for again.</summary>
        public readonly HashSet<string> Seen = [];
        public readonly Dictionary<string, string> Keys = [];
        /// <summary>How many times nearly the same look went (M7.3's guard), how many such were told to answer, and steps in a row that sent nothing new.</summary>
        public readonly Dictionary<string, int> Shapes = [];
        public int Circled, Idle, Steps;
        /// <summary><see cref="Rechecked"/>: it was told once which of its quotes are not on their pages; <see cref="Rejudged"/>: and once that the words of none of them say it (M9.2).</summary>
        public bool Plain, WidenAsked, Enough, Rechecked, Rejudged;
        /// <summary>The facts of an answer that passed the last check, kept so that it is asked once.</summary>
        public (WebResult Of, IReadOnlyList<WebFacts.Shown> Good)? Judged;
        /// <summary>Its «nothing» while it waits for my press to go beyond the wikis.</summary>
        public WebResult? Pending;
    }

    /// <summary>A request to a wiki or, beyond them, to Steam or a page. <see cref="Words"/> are a search's words, a page's title or address, a game's name; a page keeps its text, so a
    /// later part of it is not a request.</summary>
    sealed class WebRequest(string kind, WikiSite? site, string host, string words, string source = AssistantWebSources.Wiki)
    {
        public readonly Guid Id = Guid.NewGuid();
        public readonly string Kind = kind;
        public readonly WikiSite? Site = site;
        public readonly string Host = host;
        public readonly string Words = words;
        public readonly string Source = source;
        public string? Address;
        public AssistantWebState State = AssistantWebState.Going;
        public AssistantTextDto? Note;
        public IReadOnlyList<WikiHit>? Hits;
        public WikiPage? Page;
        public string Text = "";
        public readonly HashSet<int> PartsRead = [];
        /// <summary>Refused before it could go: a site whose rules refuse a program, or one that had already said no.</summary>
        public bool Unsent;
        public bool Sent => !Unsent;
        /// <summary>What went out for it: a `robots.txt` or a wiki's `siteinfo` before it count too.</summary>
        public int Calls = 1;
    }

    void InitializeWeb(AssistantOptions options)
    {
        _wikis = options.Wikis ?? WikiSites.All;
        _anyWikiOption = options.AnyWiki;
        _webPlain = options.WikiLoopback;
        _wiki = new WikiClient(options.WikiLoopback, options.WikiTimeout);
        _wikidataApi = new Uri(options.WikidataApi);
        _steamStore = new Uri(options.SteamStore.TrimEnd('/') + "/");
        _steamCommunity = new Uri(options.SteamCommunity.TrimEnd('/') + "/");
        _gitHubApi = new Uri(options.GitHubApi.TrimEnd('/') + "/");
    }

    /// <summary>Any wiki of wiki.gg, beside the list (D273, D274): only with the list that ships, not a test's own.</summary>
    bool AnyWikiGg => ReferenceEquals(_wikis, WikiSites.All);

    /// <summary>D283: any other wiki, by its host, when its rules let a program read it.</summary>
    bool AnyWiki => AnyWikiGg || _anyWikiOption;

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
        // Not between a search's look at the setting and its giving it back.
        lock (_assistantSync) _app.Set((InternetKey, mode));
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
    /// asks too (<see cref="WebAsync"/>). One that asked me which game it is has ended for this: it goes on with my reply all the same (D297), and nothing on the screen would say that it
    /// still lasts. The setting goes back once for each search, in the same step that ends it: whoever sees it ended can give «Revisión automática» to the next template at once.
    /// Called inside _assistantSync; true when the setting changed, which every window shows and not only this conversation's. A setting that cannot be stored never keeps a search from
    /// ending or stopping.</summary>
    bool GiveBack(WebWork work)
    {
        if (!work.Auto || work.GaveBack) return false;
        try
        {
            var auto = _app.Get(InternetKey) == AssistantModes.Auto;
            if (auto) _app.Set((InternetKey, AssistantModes.Ask));
            work.GaveBack = true;
            return auto;
        }
        catch (ClipperException ex)
        {
            SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
            return false;
        }
    }

    // ------------------------------------------------------------------ a message that goes to the wikis

    static AssistantPiece WebPiece(WebWork work) => new(null, Web: work.Id);

    /// <summary>The first request said it cannot, for the internet or a template from a list, and the message's words are about a template's lines or a wiki: the wikis are searched for
    /// it, at once in «Revisión automática», after one question in «Preguntar cada vez». Nothing goes to the model here; the searches start once the question ends. M9.2:
    /// <paramref name="purpose"/> says whether it is for a template's lines, for a question about a series, or for Clipper's page on GitHub.</summary>
    Task WebAsync(AssistantTalk talk, AssistantAsked turn, string purpose, CancellationToken token, IReadOnlyList<string>? unsent = null)
    {
        token.ThrowIfCancellationRequested();
        var ability = AssistantAbilityNow();
        if (AssistantInternetNow(ability) == AssistantModes.Off && purpose != WebPurposes.Lines)
        {
            Finish(turn, [Say(Tx("Assistant.Web.Facts.Off"))], "said the internet is switched off in its permission, so it cannot look it up");
            return Task.CompletedTask;
        }
        if (AssistantInternetNow(ability) == AssistantModes.Off)
        {
            Finish(turn, [Say(Tx("Assistant.Web.Off")), new(new AssistantBlockDto(Paste: true))], "said the internet is switched off in its permission, so they can paste the page's text");
            return Task.CompletedTask;
        }
        bool auto;
        // One template at a time in «Revisión automática»: while another has it, under way or waiting for my press, this one asks.
        lock (_assistantSync) auto = AssistantInternetNow(ability) == AssistantModes.Auto && !_webs.Values.Any(w => w is { Auto: true, GaveBack: false, Ended: false });
        var work = new WebWork(Guid.NewGuid(), talk.Id, turn, auto, WebRequestsLimit(), _assistantStop.Token, purpose) { Unsent = unsent ?? [] };
        var named = purpose == WebPurposes.Clipper ? null : WikiAddresses.In(turn.Question, _wikis, anyWikiGg: AnyWikiGg);
        if (named is { Site: null } address && (WebSources.Never(address.Host) is not null || !AnyWiki))
        {
            // A page of a site whose rules refuse a program (or, with a test's own list, off it): it is never asked, in any mode.
            work.Requests.Add(new WebRequest(AssistantWebKinds.Page, null, address.Host, address.Address)
            {
                State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.NotListed", ("site", TextOf(address.Host))),
                Address = address.Address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? address.Address : null,
            });
            work.Ended = true;
            Keep(work);
            Finish(turn, [WebPiece(work)], $"said that {address.Host} does not let a program read it, so they can paste the page's text");
            return Task.CompletedTask;
        }
        lock (_assistantSync)
            if (purpose == WebPurposes.Lines && _draft is { } there)
            {
                work.Stop.Dispose();
                var (shown, said) = ShowTheOne(there);
                Finish(turn, shown, said);
                return Task.CompletedTask;
            }
        work.Named = named?.Site;
        Keep(work);
        var (text, where) = purpose switch
        {
            WebPurposes.Series => ("Assistant.Web.Facts.Search", "the wikis"),
            WebPurposes.Clipper => ("Assistant.Web.GitHub.Search", "Clipper's page on GitHub"),
            _ => ("Assistant.Web.Search", "the wikis"),
        };
        Finish(turn, [Say(Tx(text + (auto ? ".Auto" : ".Ask"))), WebPiece(work)], auto ? "started searching " + where : $"asked whether to search {where}");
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

    /// <summary>What the last search a question made, or went on with, was for.</summary>
    string PurposeOf(AssistantAsked turn)
    {
        lock (_assistantSync) return _webs.Values.LastOrDefault(w => w.Turn == turn)?.Purpose ?? WebPurposes.Lines;
    }

    // ------------------------------------------------------------------ the model searches and reads (D274)

    void StartWebLoop(WebWork work)
    {
        int run;
        lock (_assistantSync)
        {
            if (work.Looping || work.Ended || work.Waiting is not null) return;
            work.Looping = true;
            run = ++work.Run;
        }
        Interlocked.Increment(ref _questions);
        _ = Task.Run(() => RunWebAsync(work, run));
    }

    /// <summary>The model's steps, each under a turn of its own so a question goes in between: the tools it calls go out within Clipper's rules, and its last answer is the template's
    /// categories, a question's answer, or nothing. Then the draft. D283: when the requests run out, or the wikis have nothing, it stops and asks; my press starts it again from
    /// where it was.</summary>
    async Task RunWebAsync(WebWork work, int run)
    {
        var token = work.Stop.Token;
        var waits = false;
        try
        {
            await AsQuestionAsync(async () =>
            {
                WebLoop loop;
                lock (_assistantSync) loop = work.Loop ??= new WebLoop(work.Purpose == WebPurposes.Lines
                    ? WebTools.Start(work.Turn.Question, work.Turn.Language, _wikis, AnyWiki, BeforeSearch(work))
                    : WebFacts.Start(work.Purpose, work.Turn.Question, work.Turn.Language, _wikis, AnyWiki, ClipperVersion, BeforeSearch(work)));
                var messages = loop.Messages;
                WebResult? result = null;
                for (; ; loop.Steps++)
                {
                    token.ThrowIfCancellationRequested();
                    int sent, allowed, level;
                    lock (_assistantSync) (sent, allowed, level) = (work.Sent, work.Allowed, work.Level);
                    // The limit reached: it asks whether to go on, in every mode (233 A).
                    if (!loop.Enough && !loop.Plain && allowed > 0 && sent >= allowed)
                    {
                        lock (_assistantSync) (work.Waiting, work.Looping, work.Thinking) = (WebWork.More, false, false);
                        waits = true;
                        return;
                    }
                    var steps = allowed > 0 ? allowed + WebTools.MoreSteps : int.MaxValue;
                    var last = loop.Plain || loop.Enough || loop.Steps >= steps - 1 || loop.Circled >= 2 || loop.Idle >= WebTools.IdleSteps;
                    var tools = work.Purpose == WebPurposes.Lines ? WebTools.Tools(level >= 2) : WebFacts.Tools(work.Purpose, level >= 2);
                    var answer = await StepAsync(work, messages, last ? null : tools, think: !loop.Plain, token).ConfigureAwait(false);
                    foreach (var id in ToolConversation.LeftOut(messages))
                        if (loop.Keys.Remove(id, out var key)) loop.Seen.Remove(key);
                    // A call cut off by the step's limit is not one: once more, without thinking, with what it read.
                    if (!answer.Whole && answer.Calls.Count > 0 && !loop.Plain)
                    {
                        loop.Plain = true;
                        continue;
                    }
                    if (answer.Calls.Count == 0 || last)
                    {
                        result = work.Purpose == WebPurposes.Lines ? WebTools.ReadResult(answer.Content) : WebFacts.Read(answer.Content);
                        // Its thinking used the whole step and it wrote nothing: once more, without thinking, with what it read.
                        if (result is null && !loop.Plain && (!answer.Whole || answer.Content.Trim().Length == 0))
                        {
                            loop.Plain = true;
                            continue;
                        }
                        // M9.2: the words of a fact have to be on its page: told once which are not, and the second time those facts are not shown.
                        if (result is { Facts.Count: > 0 } && !loop.Rechecked && Checked(work, result.Facts).Where(f => f.Unproved.Count > 0).ToList() is { Count: > 0 } unproved)
                        {
                            loop.Rechecked = true;
                            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = answer.Content });
                            messages.Add(WebFacts.Again(unproved));
                            continue;
                        }
                        // And told once when the words it copied say none of its facts: the page may say them with others, as the one on an episode, which says somewhere else who appears first in it.
                        if (result is { Facts.Count: > 0 } && !loop.Rejudged && Checked(work, result.Facts).Where(f => f.Pages.Count > 0).ToList() is { Count: > 0 } shown
                            && (await JudgedAsync(work, result, token).ConfigureAwait(false)).Count == 0)
                        {
                            loop.Rejudged = true;
                            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = answer.Content });
                            messages.Add(WebFacts.NotSaid(shown));
                            continue;
                        }
                        // D283: nothing in the wikis: it asks before going beyond them, in every mode (233 A).
                        if (result is { Nothing: not null } && work.Purpose != WebPurposes.Clipper && level == 1 && !loop.WidenAsked && !loop.Enough)
                        {
                            loop.WidenAsked = true;
                            loop.Pending = result;
                            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = answer.Content });
                            lock (_assistantSync) (work.Waiting, work.Looping, work.Thinking) = (WebWork.Widen, false, false);
                            waits = true;
                            return;
                        }
                        // D297: nothing says which game it is: it asks me, and my next message goes on from here.
                        if (result is { Ask: { } question })
                        {
                            messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = answer.Content });
                            // 260 B: the series may be the one my project is called after, which the search was not told.
                            List<AssistantPiece> asks = [new(new AssistantBlockDto(Lines: RichLines.Of(question)))];
                            if (work.Purpose == WebPurposes.Series && ProjectUnwritten(work) is { } called) asks.Add(Say(Tx("Assistant.Web.Facts.Ask.Project", ("project", TextOf(called)))));
                            bool gave;
                            // Shown and waiting in one step: a message written as soon as the question shows is its reply.
                            lock (_assistantSync)
                            {
                                Put(work, asks, "asked them which game or character they mean, to go on with the search", $"asked them: «{question}»");
                                (work.Waiting, work.Looping, work.Thinking) = (WebWork.Reply, false, false);
                                gave = GiveBack(work);
                            }
                            waits = true;
                            if (gave) RaiseAssistant(null);
                            RaiseAssistant(work.Conversation);
                            return;
                        }
                        break;
                    }
                    messages.Add(ToolConversation.Called(answer.Content, [.. answer.Calls.Select(c => (c.Id, c.Name, ToolConversation.Arguments(c.Arguments) is null ? "{}" : c.Arguments))]));
                    int served;
                    lock (_assistantSync) served = work.Served;
                    foreach (var call in answer.Calls)
                    {
                        var key = call.Name + "\n" + call.Arguments;
                        var shape = WebTools.Shape(call.Name, call.Arguments);
                        string text;
                        if (!loop.Seen.Add(key)) text = "You already did exactly this, and its answer is above. Do something else, or answer.";
                        else if ((loop.Shapes[shape] = loop.Shapes.GetValueOrDefault(shape) + 1) > WebTools.CirclingAfter)
                        {
                            // Nearly the same look again and again: it is told to answer, and the second time its tools are taken away (M7.3).
                            text = "You have done nearly this several times without finding more. Answer now with what you read.";
                            loop.Circled++;
                        }
                        else
                        {
                            text = await ToolAsync(work, call, token).ConfigureAwait(false);
                            // Refused only for now (the limit, a tool not given yet): once I let it, it can be asked again.
                            if (text.StartsWith(WebTools.NotNow, StringComparison.Ordinal))
                            {
                                loop.Seen.Remove(key);
                                loop.Shapes[shape]--;
                            }
                        }
                        loop.Keys[call.Id] = key;
                        messages.Add(ToolConversation.Answered(call.Id, text));
                    }
                    lock (_assistantSync) loop.Idle = work.Sent > sent || work.Served > served ? 0 : loop.Idle + 1;
                }
                await EndWebAsync(work, result, token).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { waits = false; }
        catch (Exception ex)
        {
            waits = false;
            var typed = ex as ClipperException;
            SafeLog(typed is null ? DiagnosticLevels.Error : DiagnosticLevels.Warning, typed?.Code ?? ErrorCodes.Unexpected, typed?.Args, typed?.Detail ?? ex.ToString());
            var said = typed?.Code switch
            {
                ErrorCodes.ModelsLlmLoadFailed => "Assistant.Web.ModelFailed",
                ErrorCodes.AssistantFailed => work.Purpose == WebPurposes.Lines ? "Assistant.Web.Unread" : "Assistant.Web.Facts.Unread",
                _ => "Assistant.Web.Failed",
            };
            Append(work, [Say(Tx(said)), .. work.Purpose == WebPurposes.Lines ? new[] { new AssistantPiece(new AssistantBlockDto(Paste: true)) } : []], "");
        }
        finally
        {
            var gave = false;
            lock (_assistantSync)
            {
                // A run that paused has already let go of the loop; my press may have started the next one meanwhile.
                if (!waits)
                {
                    (work.Looping, work.Thinking, work.Waiting, work.Ended) = (false, false, null, true);
                    gave = GiveBack(work);
                }
                // Stopped or switched off while it decided to wait: it ends.
                else if (work.Stop.IsCancellationRequested && work.Run == run && !work.Looping)
                {
                    (work.Waiting, work.Ended) = (null, true);
                    gave = GiveBack(work);
                }
                // What was going when it ended was stopped.
                if (work.Ended)
                    foreach (var request in work.Requests.Where(r => r.State == AssistantWebState.Going)) request.State = AssistantWebState.Stopped;
            }
            if (gave) RaiseAssistant(null);
            Interlocked.Decrement(ref _questions);
            RaiseAssistant(work.Conversation);
            LetQuestionLlmGo();
        }
    }

    /// <summary>D297: what the search is told of the conversation before its message: what I wrote and how the earlier searches ended, never what was answered about Clipper or my projects.
    /// Called inside _assistantSync.</summary>
    string? BeforeSearch(WebWork work)
    {
        if (!_talks.TryGetValue(work.Conversation, out var talk)) return null;
        var room = _assistant.Context > 0 ? Math.Max(12_000, (_assistant.Context - WebTools.StepTokens - 1024) * 3) : int.MaxValue;
        // On the smallest cards a page hardly fits by itself: a tenth, the last messages.
        return AssistantMemory.ForSearch([.. talk.Turns.TakeWhile(t => t != work.Turn).Select(t => new AssistantSearched(WrittenLater(t), t.Searched)).Where(t => t.Question.Length > 0)],
            room <= 12_000 ? room / 10 : Math.Min(AssistantMemory.Search, room / 5));
    }

    /// <summary>What the last search of a conversation was told before it looked anything up, for the measurement.</summary>
    internal string? WebTold(Guid conversation)
    {
        lock (_assistantSync)
            return _webs.Values.Where(w => w.Conversation == conversation && w.Loop is not null).Select(w => ToolConversation.Text(w.Loop!.Messages[1]["content"])).LastOrDefault();
    }

    /// <summary>One step of the model, with what it read first left out when the conversation outgrows the context, and again if llama-server says it still does not fit.</summary>
    async Task<AssistantToolAnswer> StepAsync(WebWork work, List<JsonObject> messages, JsonArray? tools, bool think, CancellationToken token)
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
                List<JsonObject> sent = tools is null ? [.. messages, WebTools.Now()] : messages;
                try
                {
                    using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
                    return await _assistant.ToolsAsync(new AssistantToolsPrompt(sent, tools, think, tokens, WebTools.Temperature, WebTools.TopP, WebTools.TopK), token)
                        .ConfigureAwait(false);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && ex.Args.TryGetValue("reason", out var why) && why == "context" && attempt < 4)
                {
                    room = (int)((room > 0 ? room : ToolConversation.Size(messages)) * 0.7);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && tools is not null && ex.Detail?.Contains("parse tool call", StringComparison.OrdinalIgnoreCase) == true)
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

    // ------------------------------------------------------------------ the tools

    /// <summary>A tool the model called: what Clipper's rules let go goes, as a request listed with its site and words; the model is told what came back, or why nothing went.</summary>
    async Task<string> ToolAsync(WebWork work, AssistantToolCall call, CancellationToken token)
    {
        var gitHub = call.Name is WebFacts.Releases or WebFacts.Issues or WebFacts.Issue;
        if (!gitHub && call.Name is not (WebTools.Search or WebTools.Read or WebTools.Wikis or WebTools.Steam or WebTools.Page) || gitHub != (work.Purpose == WebPurposes.Clipper)
            || call.Name == WebTools.Steam && work.Purpose != WebPurposes.Lines) return "There is no such tool.";
        if (ToolConversation.Arguments(call.Arguments) is not { } args) return "Error: the arguments are not JSON.";
        int level;
        lock (_assistantSync) level = work.Level;
        if (call.Name is WebTools.Steam or WebTools.Page && level < 2) return WebTools.NotNow + "that tool is not yours yet: the user has not let you look beyond the wikis.";
        var part = 1;
        if (args["part"] is JsonValue p && p.TryGetValue<int>(out var asked)) part = Math.Max(1, asked);
        lock (_assistantSync)
        {
            // Switched off meanwhile: nothing more goes, and the template ends.
            if (!InternetOn())
            {
                Cancel(work.Stop);
                throw new OperationCanceledException(work.Stop.Token);
            }
            if (work.Allowed > 0 && work.Sent >= work.Allowed) return WebTools.NotNow + "no more requests: answer with what you read, or wait for the user.";
        }
        if (gitHub) return await GitHubToolAsync(work, call.Name, args["number"] is JsonValue n && n.TryGetValue<int>(out var issue) ? issue : 0, token).ConfigureAwait(false);
        return call.Name switch
        {
            WebTools.Wikis => await WikisToolAsync(work, ToolConversation.Text(args["game"])?.Trim() ?? "", token).ConfigureAwait(false),
            WebTools.Steam => await SteamToolAsync(work, ToolConversation.Text(args["game"])?.Trim() ?? "", ToolConversation.Text(args["words"])?.Trim() ?? "", token).ConfigureAwait(false),
            WebTools.Page => await PageToolAsync(work, ToolConversation.Text(args["address"])?.Trim() ?? "", part, token).ConfigureAwait(false),
            _ => await WikiToolAsync(work, call.Name, ToolConversation.Text(args["wiki"]), (ToolConversation.Text(call.Name == WebTools.Search ? args["words"] : args["title"]) ?? "").Trim(), part, token)
                .ConfigureAwait(false),
        };
    }

    /// <summary>A request listed before it goes; refused ones are listed too, with why, and nothing goes.</summary>
    WebRequest Listed(WebWork work, WebRequest request)
    {
        lock (_assistantSync) work.Requests.Add(request);
        RaiseAssistant(work.Conversation);
        return request;
    }

    /// <summary>A site that already said no to this template: listed, not asked again.</summary>
    string? RefusedBefore(WebWork work, string kind, string host, string words, string source)
    {
        lock (_assistantSync)
        {
            if (!work.Refused.Contains(host)) return null;
            work.Requests.Add(new WebRequest(kind, null, host, words, source) { State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.Refused.Before", ("site", TextOf(host))) });
        }
        RaiseAssistant(work.Conversation);
        return $"{host} refused to be read by a program: it is not asked again.";
    }

    /// <summary>A site whose rules refuse a program, or a search engine's page: never asked (D283).</summary>
    static AssistantTextDto NeverNote(string why, string host) => Tx(why == "engine" ? "Assistant.Web.Never.Engine" : "Assistant.Web.Never.Rules", ("site", TextOf(host)));

    /// <summary>A wiki's search or page (D274), on Clipper's list, of wiki.gg, or (D283) any other wiki found by its host.</summary>
    async Task<string> WikiToolAsync(WebWork work, string name, string? wiki, string words, int part, CancellationToken token)
    {
        if (wiki is null) return "Error: «wiki» is a wiki's id or host, as text.";
        if (words.Length == 0) return name == WebTools.Search ? "Write some words to search." : "Name the page to read.";
        if (name == WebTools.Search && words.Length > WebTools.WordsMaxChars) return $"Search with fewer words: at most {WebTools.WordsMaxChars} characters.";
        var kind = name == WebTools.Search ? AssistantWebKinds.Search : AssistantWebKinds.Page;
        // The wiki of a page's address in my message is read through that address's own site (a wiki.gg language has its own API).
        var site = work.Named is { } named && (string.Equals(wiki.Trim(), named.Host, StringComparison.OrdinalIgnoreCase) || string.Equals(wiki.Trim(), named.Id, StringComparison.OrdinalIgnoreCase))
            ? named : WikiAddresses.Site(wiki, _wikis, AnyWikiGg);
        var host = HostOf(wiki);
        if (site is null)
        {
            // Not a wiki Clipper knows: never one whose rules refuse a program; any other only by its host, once its API is found and its rules let it.
            if (host is null || !AnyWiki)
            {
                Listed(work, new WebRequest(kind, null, wiki.Trim().Length > 0 ? wiki.Trim() : "?", words) { State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.NotListed.Model") });
                return "That is not a wiki you can read: use an id of the list or a wiki's host.";
            }
            if (WebSources.Never(host) is { } why)
            {
                Listed(work, new WebRequest(kind, null, host, words) { State = AssistantWebState.Refused, Unsent = true, Note = NeverNote(why, host) });
                return $"{host} does not let a program read it: it is never asked. Tell the user where it is, if the lines are there.";
            }
        }
        if (site is null)
            lock (_assistantSync)
                if (work.Found.TryGetValue(host!, out var found) && found is not null) site = found;
        var siteHost = site?.Host ?? host!;
        string? early = null;
        lock (_assistantSync)
        {
            if (work.Refused.Contains(siteHost))
            {
                work.Requests.Add(new WebRequest(kind, site, siteHost, words) { State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.Refused.Before", ("site", TextOf(siteHost))) });
                early = $"{siteHost} refused to be read by a program: it is not asked again.";
            }
            // A later part of a page already read comes from what Clipper kept: no request.
            else if (site is not null && kind == AssistantWebKinds.Page && work.Requests.FirstOrDefault(r => r.Kind == AssistantWebKinds.Page && r.Site?.Host == site.Host && r.State == AssistantWebState.Read
                    && (string.Equals(r.Words, words, StringComparison.OrdinalIgnoreCase) || string.Equals(r.Page?.Title, words, StringComparison.OrdinalIgnoreCase))) is { Page: { } page } kept)
            {
                kept.PartsRead.Add(Math.Min(part, WebTools.Parts(kept.Text)));
                kept.Note = PageNote(kept);
                work.Served++;
                early = WebTools.Part(page.Title, Licence(kept), kept.Text, part);
            }
        }
        if (early is not null)
        {
            RaiseAssistant(work.Conversation);
            return early;
        }
        var request = Listed(work, new WebRequest(kind, site, siteHost, words));
        if (site is null)
        {
            site = await FindWikiAsync(work, request, siteHost, token).ConfigureAwait(false);
            if (site is null) return Untold(request, words);
        }
        await GoAsync(work, request, site, token).ConfigureAwait(false);
        lock (_assistantSync)
        {
            if (request.State != AssistantWebState.Read) return Untold(request, words);
            if (request.Kind == AssistantWebKinds.Search) return WebTools.Results(request.Hits ?? []);
            request.PartsRead.Add(Math.Min(part, WebTools.Parts(request.Text)));
            request.Note = PageNote(request);
            work.Served++;
            return WebTools.Part(request.Page!.Title, Licence(request), request.Text, part);
        }
    }

    /// <summary>What the model is told of a request that read nothing.</summary>
    static string Untold(WebRequest request, string words) => request.State switch
    {
        AssistantWebState.Refused => $"{request.Host} refused to be read by a program: it is not asked again. Tell the user where it is, if the lines are there.",
        AssistantWebState.Missing when request.Kind == AssistantWebKinds.Search => $"{request.Host} has no wiki Clipper can search.",
        AssistantWebState.Missing => $"There is no page «{words}».",
        _ => $"{request.Host} did not answer.",
    };

    /// <summary>A host the model names: «mordhau.wiki», «https://wiki.example.org/…»; null when it is no host.</summary>
    string? HostOf(string? text)
    {
        var name = (text ?? "").Trim();
        if (name.Length == 0) return null;
        if (!name.Contains("://", StringComparison.Ordinal)) name = "https://" + name;
        return Uri.TryCreate(name, UriKind.Absolute, out var uri) && uri.HostNameType == UriHostNameType.Dns && (uri.Host.Contains('.') || Plain(uri.Authority))
            ? uri.Authority.ToLowerInvariant() : null;
    }

    /// <summary>D283: a wiki by its host, once per template: its `robots.txt` must let a program read its API (unless its API rules govern, as wiki.gg's and Miraheze's), and one
    /// `siteinfo` finds it at `/api.php` or `/w/api.php`. Each of these goes out as part of the request that needed it.</summary>
    async Task<WikiSite?> FindWikiAsync(WebWork work, WebRequest request, string host, CancellationToken token)
    {
        bool found;
        WikiSite? known;
        lock (_assistantSync) found = work.Found.TryGetValue(host, out known);
        if (found)
        {
            if (known is null)
            {
                lock (_assistantSync) (request.Calls, request.Unsent) = (0, true);
                Settle(work, request, WikiOutcome.Missing, null, 0, missing: "Assistant.Web.NoApi");
            }
            return known;
        }
        var origin = Origin(host);
        Robots? rules = null;
        if (!WebSources.ApiRulesGovern(host))
        {
            rules = await RobotsOfAsync(work, request, origin, token).ConfigureAwait(false);
            if (rules == Robots.Unreachable)
            {
                NotGone(request);
                Settle(work, request, WikiOutcome.Failed, null, 0);
                return null;
            }
            // As the requests go: the API's path with its query.
            if (!rules.Allows("/api.php?action=query") && !rules.Allows("/w/api.php?action=query"))
            {
                NotGone(request);
                Settle(work, request, WikiOutcome.Refused, null, 0, refused: "Assistant.Web.Robots");
                return null;
            }
        }
        foreach (var path in new[] { "/api.php", "/w/api.php" })
        {
            if (rules is not null && !rules.Allows(path + "?action=query")) continue;
            lock (_assistantSync) request.Calls++;
            var info = await _wiki.SiteInfoAsync(new Uri(origin, path), token).ConfigureAwait(false);
            if (info.Outcome == WikiOutcome.Refused)
            {
                NotGone(request);
                Settle(work, request, info.Outcome, info.Status, info.Seconds);
                return null;
            }
            if (info is { Outcome: WikiOutcome.Read, Value: { } wiki })
            {
                var site = new WikiSite(host, host, host, new Uri(origin, path).AbsoluteUri, "en", wiki.Licence ?? "", wiki.LicenceAddress ?? "", "a wiki");
                lock (_assistantSync) work.Found[host] = site;
                return site;
            }
        }
        lock (_assistantSync) work.Found[host] = null;
        NotGone(request);
        Settle(work, request, WikiOutcome.Missing, null, 0, missing: "Assistant.Web.NoApi");
        return null;
    }

    /// <summary>The request itself did not go: only what went before it (a `robots.txt`, a wiki's `siteinfo`) counts.</summary>
    void NotGone(WebRequest request)
    {
        lock (_assistantSync)
        {
            request.Calls--;
            if (request.Calls <= 0) (request.Calls, request.Unsent) = (0, true);
        }
    }

    /// <summary>https, or the fake server's http on this PC in tests.</summary>
    Uri Origin(string host) => new((Plain(host) ? "http://" : "https://") + host + "/");

    bool Plain(string host) => _webPlain && (host.StartsWith("127.0.0.1:", StringComparison.Ordinal) || host.StartsWith("localhost:", StringComparison.Ordinal));

    /// <summary>A site's `robots.txt`, read once per template and counted in the request that needed it.</summary>
    async Task<Robots> RobotsOfAsync(WebWork work, WebRequest request, Uri origin, CancellationToken token)
    {
        lock (_assistantSync)
            if (work.Robots.TryGetValue(origin.Authority, out var known)) return known;
        lock (_assistantSync) request.Calls++;
        var (rules, status, seconds) = await _wiki.RobotsAsync(origin, token).ConfigureAwait(false);
        lock (_assistantSync) work.Robots[origin.Authority] = rules;
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantWeb, new Dictionary<string, string>
        {
            ["site"] = origin.Authority, ["kind"] = "robots", ["outcome"] = rules == Robots.Unreachable ? "Failed" : "Read", ["status"] = status?.ToString(CultureInfo.InvariantCulture) ?? "",
            ["seconds"] = seconds.ToString("0.00", CultureInfo.InvariantCulture),
        });
        return rules;
    }

    /// <summary>D283: a game's wikis and its Steam application, as Wikidata names them (two requests: the search, and the item's statements).</summary>
    async Task<string> WikisToolAsync(WebWork work, string game, CancellationToken token)
    {
        if (WebTools.IsNoGame(game)) return WebTools.NoGameText;
        if (game.Length > WebTools.WordsMaxChars) return $"Name the game in fewer words: at most {WebTools.WordsMaxChars} characters.";
        if (RefusedBefore(work, AssistantWebKinds.Card, _wikidataApi.Authority, game, AssistantWebSources.Wiki) is { } no) return no;
        var request = Listed(work, new WebRequest(AssistantWebKinds.Card, null, _wikidataApi.Authority, game));
        var found = await _wiki.JsonAsync(new Uri(_wikidataApi + "?" + Query(new()
        {
            ["action"] = "wbsearchentities", ["search"] = game, ["language"] = "en", ["type"] = "item", ["limit"] = "5", ["format"] = "json",
        })), token).ConfigureAwait(false);
        WebSources.Game? card = null;
        var (outcome, status, seconds) = (found.Outcome, found.Status, found.Seconds);
        try
        {
            if (found is { Outcome: WikiOutcome.Read, Value: { } json } && WebSources.Found(json) is { } item)
            {
                lock (_assistantSync) request.Calls++;
                var claims = await _wiki.JsonAsync(new Uri(_wikidataApi + "?" + Query(new() { ["action"] = "wbgetentities", ["ids"] = item.Id, ["props"] = "claims", ["format"] = "json" })), token)
                    .ConfigureAwait(false);
                (outcome, status, seconds) = (claims.Outcome, claims.Status, seconds + claims.Seconds);
                if (claims is { Outcome: WikiOutcome.Read, Value: { } statements }) card = WebSources.GameOf(statements, item.Id, item.Label, item.Description);
            }
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException) { outcome = WikiOutcome.Failed; }
        if (card is null)
        {
            Settle(work, request, outcome, status, seconds, note: outcome == WikiOutcome.Read ? Tn("Assistant.Web.Wikis", 0) : null);
            return outcome == WikiOutcome.Read ? "Wikidata knows no such game." : "Wikidata did not answer.";
        }
        if (card.Steam is { } steam) lock (_assistantSync) work.Apps[Key(game)] = (steam, card.Label);
        Settle(work, request, WikiOutcome.Read, status, seconds, note: Tn("Assistant.Web.Wikis", card.WikiGg.Count + card.Fandom.Count));
        return WebSources.Told(card);
    }

    /// <summary>M9.2: Clipper's own page on GitHub, by its public API: its releases, its issues, and one issue with its comments. Only these addresses, whatever the model writes: none of my words
    /// goes. What was read once is kept.</summary>
    async Task<string> GitHubToolAsync(WebWork work, string name, int number, CancellationToken token)
    {
        if (name == WebFacts.Issue && number <= 0) return "Error: «number» is the issue's number, as issues() gives it.";
        var words = name switch { WebFacts.Releases => "Releases", WebFacts.Issues => "Issues", _ => "#" + number.ToString(CultureInfo.InvariantCulture) };
        string? kept;
        lock (_assistantSync) kept = work.Requests.FirstOrDefault(r => r.Words == words && r.State == AssistantWebState.Read)?.Text;
        if (kept is not null) return kept;
        if (RefusedBefore(work, AssistantWebKinds.Page, _gitHubApi.Authority, words, AssistantWebSources.GitHub) is { } no) return no;
        var address = new Uri(_gitHubApi, "repos/" + Repository["https://github.com/".Length..] + name switch
        {
            WebFacts.Releases => "/releases?per_page=30", WebFacts.Issues => "/issues?state=all&sort=updated&per_page=100", _ => $"/issues/{number.ToString(CultureInfo.InvariantCulture)}",
        });
        var request = Listed(work, new WebRequest(AssistantWebKinds.Page, null, _gitHubApi.Authority, words, AssistantWebSources.GitHub)
        {
            Address = Repository + name switch { WebFacts.Releases => "/releases", WebFacts.Issues => "/issues", _ => "/issues/" + number.ToString(CultureInfo.InvariantCulture) },
        });
        var reply = await _wiki.JsonAsync(address, token).ConfigureAwait(false);
        var (outcome, status, seconds) = (reply.Outcome, reply.Status, reply.Seconds);
        var text = "";
        try
        {
            if (reply is { Outcome: WikiOutcome.Read, Value: { } json })
            {
                var pages = name == WebFacts.Releases ? WebFacts.ReleasesOf(json, "GitHub") : WebFacts.IssuesOf(json, "GitHub");
                if (name == WebFacts.Issue && pages is [var one])
                {
                    lock (_assistantSync) request.Calls++;
                    var comments = await _wiki.JsonAsync(new Uri(address.AbsoluteUri + "/comments?per_page=100"), token).ConfigureAwait(false);
                    seconds += comments.Seconds;
                    pages = [one with { Text = one.Text + (comments is { Outcome: WikiOutcome.Read, Value: { } said } ? WebFacts.CommentsOf(said) : "\n\n(Its comments could not be read now: say so, and never that it has none.)") }];
                }
                text = name switch
                {
                    WebFacts.Issue => pages.Count == 0 ? "" : pages[0].Text.Length <= WebTools.PartChars * 2 ? pages[0].Text : pages[0].Text[..(WebTools.PartChars * 2)] + "…",
                    _ => pages.Count == 0 ? $"There are no {name}." : WebFacts.List(pages, name == WebFacts.Releases ? 4000 : 400, WebTools.PartChars * 2),
                };
                if (text.Length == 0) outcome = WikiOutcome.Missing;
                lock (_assistantSync)
                {
                    // An issue read whole takes the place of its line in the list.
                    work.OnGitHub.RemoveAll(p => pages.Any(n => n.Title == p.Title && n.Text.Length > p.Text.Length));
                    work.OnGitHub.AddRange(pages.Where(p => work.OnGitHub.All(k => k.Title != p.Title)));
                    request.Text = text;
                }
            }
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException or FormatException) { outcome = WikiOutcome.Failed; }
        // Without signing in, GitHub answers some tens of requests an hour, and then says no.
        Settle(work, request, outcome, status, seconds, note: outcome == WikiOutcome.Read ? Tx("Assistant.Web.Page.Whole") : null, refused: "Assistant.Web.GitHub.Refused", missing: "Assistant.Web.GitHub.Missing");
        return outcome switch
        {
            WikiOutcome.Read => text,
            WikiOutcome.Missing => $"There is no {(name == WebFacts.Issue ? "issue " + words : "such page")}.",
            WikiOutcome.Refused => "GitHub does not answer more requests from this PC now: it is not asked again. Say so.",
            _ => "GitHub did not answer.",
        };
    }

    static string Key(string game) => new([.. game.ToLowerInvariant().Where(char.IsLetterOrDigit)]);

    static string Query(Dictionary<string, string> query) => string.Join('&', query.Select(q => q.Key + "=" + Uri.EscapeDataString(q.Value)));

    /// <summary>D283, beyond the wikis: a game's guides on Steam's Community, by its store's search when Wikidata did not give its application.</summary>
    async Task<string> SteamToolAsync(WebWork work, string game, string words, CancellationToken token)
    {
        if (WebTools.IsNoGame(game)) return WebTools.NoGameText;
        if (words.Length == 0) return "Write some words to search.";
        if (game.Length > WebTools.WordsMaxChars || words.Length > WebTools.WordsMaxChars) return $"Use fewer words: at most {WebTools.WordsMaxChars} characters each.";
        (string Id, string Name) app;
        bool known;
        lock (_assistantSync) known = work.Apps.TryGetValue(Key(game), out app);
        if (!known)
        {
            if (RefusedBefore(work, AssistantWebKinds.Card, _steamStore.Authority, game, AssistantWebSources.Steam) is { } no) return no;
            var card = Listed(work, new WebRequest(AssistantWebKinds.Card, null, _steamStore.Authority, game, AssistantWebSources.Steam));
            var search = new Uri(_steamStore, "api/storesearch/?" + Query(new() { ["term"] = game, ["l"] = "english", ["cc"] = "US" }));
            var storeRules = await RobotsOfAsync(work, card, new Uri(_steamStore.GetLeftPart(UriPartial.Authority) + "/"), token).ConfigureAwait(false);
            if (storeRules == Robots.Unreachable || !storeRules.Allows(search.PathAndQuery))
            {
                NotGone(card);
                Settle(work, card, storeRules == Robots.Unreachable ? WikiOutcome.Failed : WikiOutcome.Refused, null, 0, refused: "Assistant.Web.Robots");
                return "Steam's store does not let a program search it now.";
            }
            var reply = await _wiki.JsonAsync(search, token).ConfigureAwait(false);
            (string Id, string Name)? found = null;
            try { if (reply is { Outcome: WikiOutcome.Read, Value: { } json }) found = WebSources.App(json, game); }
            catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException) { }
            if (found is not { } f)
            {
                Settle(work, card, reply.Outcome == WikiOutcome.Read ? WikiOutcome.Missing : reply.Outcome, reply.Status, reply.Seconds, missing: "Assistant.Web.NoApp");
                return reply.Outcome == WikiOutcome.Read ? $"Steam's store has no game «{game}»." : "Steam's store did not answer.";
            }
            app = f;
            lock (_assistantSync) work.Apps[Key(game)] = app;
            Settle(work, card, WikiOutcome.Read, reply.Status, reply.Seconds, note: Tx("Assistant.Web.App", ("name", TextOf(app.Name))));
        }
        if (RefusedBefore(work, AssistantWebKinds.Search, _steamCommunity.Authority, words, AssistantWebSources.Steam) is { } refused) return refused;
        var request = Listed(work, new WebRequest(AssistantWebKinds.Search, null, _steamCommunity.Authority, words, AssistantWebSources.Steam));
        var address = new Uri(_steamCommunity, $"app/{app.Id}/guides/?" + Query(new() { ["searchText"] = words, ["browsefilter"] = "trend" }));
        var rules = await RobotsOfAsync(work, request, new Uri(_steamCommunity.GetLeftPart(UriPartial.Authority) + "/"), token).ConfigureAwait(false);
        if (rules == Robots.Unreachable || !rules.Allows(address.PathAndQuery))
        {
            NotGone(request);
            Settle(work, request, rules == Robots.Unreachable ? WikiOutcome.Failed : WikiOutcome.Refused, null, 0, refused: "Assistant.Web.Robots");
            return "Steam's Community does not let a program read its guides.";
        }
        var page = await _wiki.TextAsync(address, token).ConfigureAwait(false);
        if (page.Outcome != WikiOutcome.Read)
        {
            Settle(work, request, page.Outcome, page.Status, page.Seconds);
            return Untold(request, words);
        }
        // The list comes from the page's own HTML, not its text: read again as it came.
        var guides = await GuidesAsync(page, token).ConfigureAwait(false);
        Settle(work, request, WikiOutcome.Read, page.Status, page.Seconds, note: Tn("Assistant.Web.Guides", guides.Count));
        if (guides.Count == 0) return $"No guide of {app.Name} on Steam has those words.";
        return $"Guides of {app.Name} on Steam:\n" + string.Join('\n', guides.Take(WikiClient.Hits).Select(g => $"- «{g.Title}»: {new Uri(_steamCommunity, "sharedfiles/filedetails/?id=" + g.Id).AbsoluteUri}"));
    }

    /// <summary>A guides' list from Steam's Community page: <see cref="WikiClient.TextAsync"/> keeps the page's HTML for this.</summary>
    static Task<IReadOnlyList<(string Id, string Title)>> GuidesAsync(WikiReply<WebText> page, CancellationToken token) => Task.FromResult(WebSources.Guides(page.Value!.Raw));

    /// <summary>D283, beyond the wikis: any page by its address, as text, when its site's rules and its `robots.txt` let a program read it; in parts, as a wiki's page.</summary>
    async Task<string> PageToolAsync(WebWork work, string address, int part, CancellationToken token)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && Plain(uri.Authority)))
            return "Error: «address» is a page's https address.";
        if (uri.UserInfo.Length > 0 || address.Length > 500) return "Error: that is not a page's address.";
        var host = uri.Authority.ToLowerInvariant();
        var source = string.Equals(uri.Authority, _steamCommunity.Authority, StringComparison.OrdinalIgnoreCase) ? AssistantWebSources.Steam : AssistantWebSources.Web;
        if (WebSources.NeverPage(uri) is { } why)
        {
            Listed(work, new WebRequest(AssistantWebKinds.Page, null, host, uri.AbsoluteUri, source) { State = AssistantWebState.Refused, Unsent = true, Note = NeverNote(why, WebSources.CopyOf(uri) ?? uri.Host), Address = Opened(uri) });
            return $"{WebSources.CopyOf(uri) ?? uri.Host} does not let a program read it, nor a copy of it on another site: it is never asked. Tell the user where it is, if the lines are there.";
        }
        string? early = null;
        lock (_assistantSync)
        {
            if (work.Refused.Contains(host))
            {
                work.Requests.Add(new WebRequest(AssistantWebKinds.Page, null, host, uri.AbsoluteUri, source)
                    { State = AssistantWebState.Refused, Unsent = true, Note = Tx("Assistant.Web.Refused.Before", ("site", TextOf(host))), Address = Opened(uri) });
                early = $"{host} refused to be read by a program: it is not asked again.";
            }
            // A later part of a page already read comes from what Clipper kept: no request.
            else if (work.Requests.FirstOrDefault(r => r.Kind == AssistantWebKinds.Page && r.Site is null && r.State == AssistantWebState.Read && r.Address == uri.AbsoluteUri) is { Page: { } kept } done)
            {
                done.PartsRead.Add(Math.Min(part, WebTools.Parts(done.Text)));
                done.Note = PageNote(done);
                work.Served++;
                early = WebTools.Part(kept.Title, PageLicence, done.Text, part);
            }
        }
        if (early is not null)
        {
            RaiseAssistant(work.Conversation);
            return early;
        }
        var request = Listed(work, new WebRequest(AssistantWebKinds.Page, null, host, uri.AbsoluteUri, source) { Address = Opened(uri) });
        var rules = await RobotsOfAsync(work, request, new Uri(uri.GetLeftPart(UriPartial.Authority) + "/"), token).ConfigureAwait(false);
        if (rules == Robots.Unreachable)
        {
            NotGone(request);
            Settle(work, request, WikiOutcome.Failed, null, 0);
            return $"{host} did not answer.";
        }
        if (!rules.Allows(uri.PathAndQuery))
        {
            NotGone(request);
            Settle(work, request, WikiOutcome.Refused, null, 0, refused: "Assistant.Web.Robots");
            return $"{host}'s robots.txt does not let a program read that page.";
        }
        var reply = await _wiki.TextAsync(uri, token).ConfigureAwait(false);
        if (reply is { Outcome: WikiOutcome.Read, Value: { } text } && text.Text.Length > 0)
        {
            var title = text.Title.Length > 0 ? text.Title : uri.AbsoluteUri;
            lock (_assistantSync) (request.Page, request.Text) = (new WikiPage(title, text.Text, null, null), text.Text);
            Settle(work, request, WikiOutcome.Read, reply.Status, reply.Seconds);
            lock (_assistantSync)
            {
                request.PartsRead.Add(Math.Min(part, WebTools.Parts(request.Text)));
                request.Note = PageNote(request);
                work.Served++;
                return WebTools.Part(title, PageLicence, request.Text, part);
            }
        }
        Settle(work, request, reply.Outcome == WikiOutcome.Read ? WikiOutcome.Missing : reply.Outcome, reply.Status, reply.Seconds);
        return reply.Outcome == WikiOutcome.Read ? "That page has no text." : Untold(request, uri.AbsoluteUri);
    }

    /// <summary>What a page outside the wikis is told to be: its own authors' text.</summary>
    const string PageLicence = "its authors' text";

    /// <summary>https only for my browser.</summary>
    static string? Opened(Uri uri) => uri.Scheme == Uri.UriSchemeHttps ? uri.AbsoluteUri : null;

    /// <summary>A page's row: read whole, or how many of its parts.</summary>
    static AssistantTextDto PageNote(WebRequest page)
    {
        var parts = WebTools.Parts(page.Text);
        return page.PartsRead.Count >= parts ? Tx("Assistant.Web.Page.Whole") : Tx("Assistant.Web.Page.Parts", ("read", NumberOf(page.PartsRead.Count)), ("parts", NumberOf(parts)));
    }

    static string Licence(WebRequest page) => page.Page?.Licence is { Length: > 0 } licence ? licence : page.Site?.Licence ?? "";

    /// <summary>One request to a wiki, sent: its answer in its place. Whatever happens, it does not stay under way.</summary>
    async Task GoAsync(WebWork work, WebRequest request, WikiSite site, CancellationToken token)
    {
        RaiseAssistant(work.Conversation);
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
        Settle(work, request, outcome, status, seconds, site: site);
    }

    /// <summary>How a request ended, in its row, and the event that records its site and outcome, never its words. A site that said no is not asked again for this template.</summary>
    void Settle(WebWork work, WebRequest request, WikiOutcome outcome, int? status, double seconds, AssistantTextDto? note = null, string? refused = null, string? missing = null,
        WikiSite? site = null)
    {
        var host = site?.Host ?? request.Host;
        lock (_assistantSync)
        {
            request.State = outcome switch
            {
                WikiOutcome.Read => AssistantWebState.Read,
                WikiOutcome.Refused or WikiOutcome.Local or WikiOutcome.OffSite or WikiOutcome.NotHttps => AssistantWebState.Refused,
                WikiOutcome.Missing => AssistantWebState.Missing,
                _ => AssistantWebState.Failed,
            };
            request.Note = note ?? outcome switch
            {
                WikiOutcome.Read when request.Kind == AssistantWebKinds.Search => Tn("Assistant.Web.Found", request.Hits?.Count ?? 0),
                WikiOutcome.Read => null,
                WikiOutcome.Refused => Tx(refused ?? "Assistant.Web.Refused", ("site", TextOf(host))),
                WikiOutcome.Local => Tx("Assistant.Web.Local", ("site", TextOf(host))),
                WikiOutcome.OffSite => Tx("Assistant.Web.OffSite", ("site", TextOf(host))),
                WikiOutcome.NotHttps => Tx("Assistant.Web.NotHttps", ("site", TextOf(host))),
                WikiOutcome.Missing => Tx(missing ?? (request.Kind == AssistantWebKinds.Search ? "Assistant.Web.Missing.Wiki" : "Assistant.Web.Missing.Page")),
                WikiOutcome.Timeout => Tx("Assistant.Web.Timeout"),
                WikiOutcome.TooLarge => Tx("Assistant.Web.TooLarge"),
                WikiOutcome.NotText => Tx("Assistant.Web.NotText"),
                _ => Tx("Assistant.Web.Failed"),
            };
            // A site that said no is not asked again; a robots.txt rule says no to its own paths only (wowhead's `/search`, in the run of 2026-12-23).
            if (request.State == AssistantWebState.Refused && refused != "Assistant.Web.Robots") work.Refused.Add(host);
        }
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantWeb, new Dictionary<string, string>
        {
            ["site"] = host, ["kind"] = request.Kind, ["outcome"] = outcome.ToString(), ["status"] = status?.ToString(CultureInfo.InvariantCulture) ?? "",
            ["seconds"] = seconds.ToString("0.00", CultureInfo.InvariantCulture),
        });
        RaiseAssistant(work.Conversation);
    }

    // ------------------------------------------------------------------ how it ends

    /// <summary>How the template's searches end: a draft of the categories the model read, with the pages it read and their licence; a question's answer with its pages (236 B); or
    /// nothing, with where the lines seem to be, «Buscar en el navegador» and «Pegar el texto».</summary>
    async Task EndWebAsync(WebWork work, WebResult? result, CancellationToken token)
    {
        if (work.Purpose != WebPurposes.Lines)
        {
            await EndFactsAsync(work, result, token).ConfigureAwait(false);
            return;
        }
        if (result?.Answer is { } said)
        {
            // M9.7: a question's answer comes with no draft, so it cannot say that there is one.
            using (await _assistant.EnterAsync(token).ConfigureAwait(false)) said = await WithoutClaimsAsync(work.Turn, said, token).ConfigureAwait(false);
            if (said.Trim().Length == 0)
            {
                Append(work, [Say(Tx("Assistant.Say.NothingReady"))], "said that nothing was prepared, and asked what they want done");
                return;
            }
            List<AssistantDraftPageDto> sources;
            lock (_assistantSync) sources = SourcesOf(work, result.Pages);
            var answered = new List<AssistantPiece> { new(new AssistantBlockDto(Lines: RichLines.Of(said))) };
            if (sources.Count > 0) answered.Add(new(new AssistantBlockDto(Sources: sources)));
            Append(work, answered, $"answered the question from what it read, with {sources.Count} pages", $"answered from what it read: «{said}»" + From(sources.Select(p => (p.Title, p.Wiki, p.Address))));
            return;
        }
        if (result is not { Categories.Count: > 0 })
        {
            var search = BrowserSearchOf(work, result);
            // Where the model says the lines are, on a site Clipper does not read: I am told where, and can open it and paste its text (D283).
            if (result?.Nothing is not null && result.Where is { } where && WikiAddresses.In(where, _wikis, AnyWikiGg) is { Site: null } elsewhere
                && (WebSources.Never(elsewhere.Host) is not null || !AnyWiki || Said(work, elsewhere.Host) || !Readable(work, elsewhere.Host) && Level(work) < 2))
            {
                Append(work, [Say(Tx("Assistant.Web.Elsewhere", ("site", TextOf(elsewhere.Host)))), new(new AssistantBlockDto(Paste: true, Open: WikiAddresses.Opened(where), Search: search))],
                    $"said the lines seem to be on {elsewhere.Host}, which Clipper does not read; they can open it, search in their browser or paste the text");
                return;
            }
            Append(work, [Say(Tx(result?.Nothing is not null ? "Assistant.Web.Nothing" : "Assistant.Web.Unread")), new(new AssistantBlockDto(Paste: true, Search: search))],
                "found no page with the lines; they can search in their browser or paste the text");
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
                pages = [.. named.Select(DraftPageOf)];
                source = string.Join("\n\n", read.Select(r => r.Text));
                if (source.Length > WebTools.SourceMaxChars) source = source[..WebTools.SourceMaxChars];
                work.Writing = true;
            }
        }
        if (pages.Count == 0)
        {
            Append(work, [Say(Tx("Assistant.Web.Nothing")), new(new AssistantBlockDto(Paste: true, Search: BrowserSearchOf(work, null)))],
                "found no page with the lines; they can search in their browser or paste the text");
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
                Append(work, blocks, told, told + From(pages.Select(p => (p.Title, p.Wiki, p.Address))), beforeList: true);
            }
            finally { ReleaseForDraft(); }
        }
        finally
        {
            lock (_assistantSync) work.Writing = false;
        }
    }

    /// <summary>M9.2: the facts with their pages, of the ones this search, and the earlier ones of the conversation, read.</summary>
    IReadOnlyList<WebFacts.Shown> Checked(WebWork work, IReadOnlyList<WebFact> facts)
    {
        List<WebFactPage> pages = [];
        lock (_assistantSync)
            foreach (var web in _webs.Values.Where(w => w != work && w.Conversation == work.Conversation).Prepend(work))
            {
                pages.AddRange(web.OnGitHub);
                pages.AddRange(web.Requests.Where(r => r is { Kind: AssistantWebKinds.Page, State: AssistantWebState.Read, Page: not null })
                    .Select(r => DraftPageOf(r) is var page ? new WebFactPage(page.Title, r.Text, page.Address, page.Wiki) : null!));
            }
        return WebFacts.Check(facts, pages);
    }

    /// <summary>The facts that a page shows: the ones whose words are on it, and that those words say, by one last question to the model. Asked once for each answer.</summary>
    async Task<IReadOnlyList<WebFacts.Shown>> JudgedAsync(WebWork work, WebResult result, CancellationToken token)
    {
        if (work.Loop?.Judged is { } judged && judged.Of == result) return judged.Good;
        var watch = Stopwatch.StartNew();
        List<WebFacts.Shown> good = [.. Checked(work, result.Facts ?? []).Where(f => f.Pages.Count > 0)];
        if (good.Count > 0)
        {
            using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
            var wrong = NumbersOf((await _assistant.FillAsync(WebFacts.CheckForm(good), token).ConfigureAwait(false)).Content);
            good = [.. good.Where((_, i) => !wrong.Contains(i + 1))];
        }
        if (result.Facts is { Count: > 0 } facts)
            SafeLog(DiagnosticLevels.Info, EventCodes.AssistantChecked, new Dictionary<string, string>
            {
                ["shown"] = good.Count.ToString(CultureInfo.InvariantCulture),
                ["lines"] = facts.Count.ToString(CultureInfo.InvariantCulture),
                ["changed"] = (facts.Count - good.Count).ToString(CultureInfo.InvariantCulture),
                ["looks"] = Checked(work, facts).Count(f => f.Pages.Count > 0).ToString(CultureInfo.InvariantCulture),
                ["seconds"] = watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture),
            });
        if (work.Loop is { } loop) loop.Judged = (result, good);
        return good;
    }

    /// <summary>M9.2 (259 A): how a question about a series, or about Clipper on GitHub, ends: each fact with a link to the page that says it; what no page says, told as not found; and, when the facts say
    /// that one actor plays two characters of the open project, what that means for its doubtful phrases, in Clipper's words. A fact whose words are not on its page, or that they do not
    /// show, is not said.</summary>
    async Task EndFactsAsync(WebWork work, WebResult? result, CancellationToken token)
    {
        var series = work.Purpose == WebPurposes.Series;
        if (result is null || result.Other)
        {
            Append(work, [Say(Tx(result is null ? "Assistant.Web.Facts.Unread" : "Assistant.Web.Facts.Other"))],
                result is null ? "read some pages, but could not write what they say" : "said that is about something else than their series or Clipper");
            return;
        }
        var good = await JudgedAsync(work, result, token).ConfigureAwait(false);
        var lost = (result.Facts?.Count ?? 0) - good.Count;
        IReadOnlyList<IReadOnlyList<string>> alike = [];
        if (series && good.Count > 0 && work.Turn.Project is { } project && CharactersOf(project) is { Count: >= 2 } characters)
        {
            // Only the ones the facts name: the rest have nothing to say here.
            var words = " " + string.Join(' ', good.Select(f => WebFacts.Words(f.Fact.Text))) + " ";
            List<string> named = [.. characters.Where(c => WebFacts.Words(c) is { Length: > 1 } key && words.Contains(" " + key + " ", StringComparison.Ordinal)).Take(20)];
            if (named.Count >= 2)
            {
                using var held = await _assistant.EnterAsync(token).ConfigureAwait(false);
                List<string> texts = [.. good.Select(f => f.Fact.Text)];
                try { alike = WebFacts.Tied((await _assistant.FillAsync(WebFacts.TieForm(texts, named), token).ConfigureAwait(false)).Content, texts, named); }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed)
                {
                    // The facts are read and checked: they are told, without that.
                    SafeLog(DiagnosticLevels.Warning, ex.Code, ex.Args, ex.Detail);
                }
            }
        }
        var pieces = new List<AssistantPiece>();
        if (good.Count > 0)
        {
            var lines = new List<AssistantLineDto>();
            foreach (var fact in good)
            {
                var written = RichLines.Of(fact.Fact.Text);
                if (written.Count == 0) continue;
                lines.AddRange(written.SkipLast(1));
                lines.Add(written[^1] with { Spans = [.. written[^1].Spans, .. fact.Pages.Select(p => new AssistantSpanDto(p.Page.Title, AssistantSpanStyles.Source,
                    p.Page.Address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? p.Page.Address : null))] });
            }
            pieces.Add(new(new AssistantBlockDto(Lines: lines)));
        }
        if (result.Missing is { Count: > 0 } missing) pieces.Add(Say(Tx(series ? "Assistant.Web.Facts.Missing" : "Assistant.Web.GitHub.NotThere", ("what", TextOf(string.Join("; ", missing))))));
        else if (good.Count == 0) pieces.Add(Say(Tx(series ? "Assistant.Web.Facts.Nothing" : "Assistant.Web.GitHub.Nothing")));
        if (lost > 0) pieces.Add(Say(Tn("Assistant.Web.Facts.Dropped", lost)));
        // 260 B: the names of the project that the search was not told, since I had not written them. One it wrote by itself, as another character of a known series, is not told as not looked for.
        List<string> sent;
        lock (_assistantSync) sent = [.. work.Requests.Where(r => r.Sent).Select(r => r.Words)];
        var told = " " + string.Join(' ', good.Select(f => f.Fact.Text).Concat(sent).Select(WebFacts.Words)) + " ";
        List<string> unsent = [.. work.Unsent.Where(n => !told.Contains(" " + WebFacts.Words(n) + " ", StringComparison.Ordinal))];
        if (unsent.Count > 0) pieces.Add(Say(Tx("Assistant.Web.Facts.Unsent", ("names", TextOf(string.Join(", ", unsent))))));
        foreach (var same in alike)
            pieces.Add(Say(Tx("Assistant.Web.Facts.SameActor", ("first", TextOf(string.Join(", ", same.SkipLast(1)))), ("last", TextOf(same[^1])))));
        if (good.Count == 0 && series && BrowserSearchOf(work, result) is { } search) pieces.Add(new(new AssistantBlockDto(Search: search)));
        var from = good.SelectMany(f => f.Pages).Select(p => (p.Page.Title, p.Page.Site, p.Page.Address)).DistinctBy(p => p.Address).ToList();
        Append(work, pieces, good.Count > 0 ? $"answered the question from what it read, with {from.Count} pages" : "found no page that says it",
            (good.Count > 0 ? "answered from what it read: «" + string.Join(" ", good.Select(f => f.Fact.Text)) + "»" + From(from) : "found no page that says it")
            + (result.Missing is { Count: > 0 } not ? $"; not found: {string.Join("; ", not)}" : ""));
    }

    static HashSet<int> NumbersOf(string content) => [.. content.Split(',').Select(n => int.TryParse(n.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0).Where(n => n > 0)];

    /// <summary>The characters of a project, by their voices' names.</summary>
    IReadOnlyList<string> CharactersOf(Guid project)
    {
        try { lock (_sync) return [.. ProjectStore.ReadVoices(ProjectFolder(project), withVectors: false, withPhrases: false).Voices.Select(v => v.Name)]; }
        // A project that cannot be read now has nothing to say here.
        catch (ClipperException) { return []; }
    }

    /// <summary>The pages a search ended with, as the conversation is told of them (D297).</summary>
    static string From(IEnumerable<(string Title, string Wiki, string Address)> pages) =>
        pages.Take(6).Select(p => $"«{p.Title}» ({p.Wiki}, {p.Address})").ToList() is { Count: > 0 } named ? ", from " + string.Join("; ", named) : "";

    /// <summary>Whether this template found a wiki it can read on that host (then its lines are not «elsewhere»).</summary>
    bool Readable(WebWork work, string host)
    {
        lock (_assistantSync) return work.Found.TryGetValue(host, out var site) && site is not null;
    }

    /// <summary>A site that said no to this search.</summary>
    bool Said(WebWork work, string host)
    {
        lock (_assistantSync) return work.Refused.Contains(host);
    }

    int Level(WebWork work)
    {
        lock (_assistantSync) return work.Level;
    }

    /// <summary>A page read, as the draft's foot shows it: a wiki's with its wiki and licence; another's with its site.</summary>
    static DraftPage DraftPageOf(WebRequest r) => r.Site is { } site
        ? new DraftPage(r.Page!.Title, r.Address ?? site.PageAddress(r.Page.Title), site.Name, Licence(r), r.Page.LicenceAddress ?? site.LicenceAddress)
        : new DraftPage(r.Page!.Title, r.Address ?? r.Words, r.Source == AssistantWebSources.Steam ? "Steam" : r.Host, "", null);

    /// <summary>236 B: the pages a question's answer names, only those Clipper's own requests read or found, for it or for an earlier search of the conversation (D297); the pages it read
    /// when it names none of them. Called inside _assistantSync.</summary>
    List<AssistantDraftPageDto> SourcesOf(WebWork work, IReadOnlyList<string> named)
    {
        var known = KnownPages(work);
        var before = _webs.Values.Where(w => w != work && w.Conversation == work.Conversation).SelectMany(KnownPages).ToList();
        static string Title(string name) => name.Contains(": ", StringComparison.Ordinal) ? name[(name.IndexOf(": ", StringComparison.Ordinal) + 2)..].Trim() : name.Trim();
        var chosen = named.Select(Title).Select(t => known.Concat(before).FirstOrDefault(k => string.Equals(k.Title, t, StringComparison.OrdinalIgnoreCase))).OfType<AssistantDraftPageDto>()
            .DistinctBy(k => k.Address).Take(10).ToList();
        if (chosen.Count == 0) chosen = [.. known.Where(k => work.Requests.Any(r => r.Kind == AssistantWebKinds.Page && r.Page?.Title == k.Title)).DistinctBy(k => k.Address).Take(10)];
        // The clients open only https addresses.
        return chosen;
    }

    /// <summary>The pages a search's requests read or found. Called inside _assistantSync.</summary>
    static List<AssistantDraftPageDto> KnownPages(WebWork work)
    {
        var known = new List<AssistantDraftPageDto>();
        foreach (var r in work.Requests.Where(r => r.State == AssistantWebState.Read))
        {
            if (r.Kind == AssistantWebKinds.Page && r.Page is not null)
            {
                var page = DraftPageOf(r);
                known.Add(new AssistantDraftPageDto(page.Title, page.Address, page.Wiki, page.Licence, page.LicenceAddress));
            }
            else if (r.Kind == AssistantWebKinds.Search && r.Site is { } site)
                known.AddRange((r.Hits ?? []).Select(h => new AssistantDraftPageDto(h.Title, site.PageAddress(h.Title), site.Name, site.Licence, site.LicenceAddress)));
        }
        return known;
    }

    /// <summary>«Buscar en el navegador»: a search engine's page with the words the model gave for my own search, or its first search's; my browser opens it, never Clipper.</summary>
    string? BrowserSearchOf(WebWork work, WebResult? result)
    {
        string? words = result?.Search;
        lock (_assistantSync) words ??= work.Requests.FirstOrDefault(r => r.Kind == AssistantWebKinds.Search)?.Words;
        return words is { Length: > 0 } w ? BrowserSearch + Uri.EscapeDataString(w) : null;
    }

    /// <summary>What ends the template's searches in the answer: the draft, above the list of requests (221 A), or why there is none, under it. <paramref name="told"/> is how the first
    /// request, which chooses the actions, is told of it: in Clipper's words, never a page's. <paramref name="searched"/>, with what was found, is for the answer to a later question and for
    /// a later search (D297); empty when there was no search.</summary>
    void Append(WebWork work, List<AssistantPiece> pieces, string told, string? searched = null, bool beforeList = false)
    {
        lock (_assistantSync) Put(work, pieces, told, searched, beforeList);
        RaiseAssistant(work.Conversation);
    }

    /// <summary><see cref="Append"/> without telling the windows. Called inside _assistantSync.</summary>
    static void Put(WebWork work, List<AssistantPiece> pieces, string told, string? searched = null, bool beforeList = false)
    {
        var at = beforeList ? work.Turn.Blocks.FindIndex(b => b.Web == work.Id) : -1;
        work.Turn.Blocks = at < 0 ? [.. work.Turn.Blocks, .. pieces] : [.. work.Turn.Blocks.Take(at), .. pieces, .. work.Turn.Blocks.Skip(at)];
        if (told.Length > 0) work.Turn.Told = work.Turn.Told.Length > 0 ? work.Turn.Told + "; then " + told : told;
        if ((searched ?? told).Length > 0) work.Turn.Searched = searched ?? told;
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
        if (work.Purpose == WebPurposes.Lines) Append(work, [Say(Tx("Assistant.Web.Skipped")), new(new AssistantBlockDto(Paste: true))], "did not search, as they asked; they can paste the text", searched: "");
        else Append(work, [Say(Tx("Assistant.Web.Facts.Skipped"))], "did not look it up, as they asked", searched: "");
        return Changed(conversation);
    }

    /// <summary>D297: whether my message goes on with the search made for the one before it. A request of its own, under the question's turn, which the caller holds.</summary>
    async Task<bool> GoesOnAsync(AssistantAsked before, AssistantAsked turn, CancellationToken token)
    {
        string went;
        lock (_assistantSync) went = before.Searched ?? "";
        return AssistantMemory.GoesOn((await _assistant.FillAsync(AssistantMemory.GoesOnForm(WrittenLater(before), went, turn.Question), token).ConfigureAwait(false)).Content);
    }

    /// <summary>D297: my answer to what the search asked me: it goes on from where it was, with the same permission and requests, and shows in my message's answer. False when it does not
    /// wait any more (the internet switched off meanwhile).</summary>
    bool ReplyWeb(AssistantAsked turn, WebWork work)
    {
        lock (_assistantSync)
        {
            if (work.Waiting != WebWork.Reply || work.Ended || work.Loop is null) return false;
            work.Waiting = null;
            work.Turn.Blocks = [.. work.Turn.Blocks.Where(b => b.Web != work.Id)];
            work.Turn = turn;
            work.Named ??= WikiAddresses.In(turn.Question, _wikis, anyWikiGg: AnyWikiGg)?.Site;
            work.Loop.Messages.Add(ToolConversation.Now(turn.Question));
            (work.Loop.Plain, work.Loop.Enough, work.Loop.Idle, work.Loop.Circled, work.Loop.Steps) = (false, false, 0, 0, 0);
        }
        Finish(turn, [WebPiece(work)], "went on with the search");
        StartWebLoop(work);
        return true;
    }

    /// <summary>D297: a search that asked me something ends when my next message is about something else.</summary>
    void LeaveUnanswered(WebWork work, AssistantAsked turn)
    {
        lock (_assistantSync) if (work.Turn == turn || work.Waiting != WebWork.Reply || turn.State != AssistantTurnState.Done) return;
        StopWebWork(work);
    }

    /// <summary>D283 (233 A): «Buscar en otras páginas» goes beyond the wikis, with Steam's guides and any page; «No, pegaré el texto» ends with what the wikis gave.</summary>
    public AssistantConversationDto WidenWeb(Guid conversation, Guid web, bool widen)
    {
        if (widen && AssistantInternetNow(AssistantAbilityNow()) == AssistantModes.Off) throw AssistantRefused("internetOff");
        WebWork work;
        WebResult? pending;
        var gave = false;
        lock (_assistantSync)
        {
            work = RequireWeb(conversation, web);
            if (work.Waiting != WebWork.Widen || work.Ended || work.Loop is null) throw new ClipperException(ErrorCodes.AssistantGone, "the question to go beyond the wikis was already answered");
            work.Waiting = null;
            pending = work.Loop.Pending;
            work.Loop.Pending = null;
            if (widen)
            {
                work.Level = 2;
                work.Loop.Messages.Add(work.Purpose == WebPurposes.Lines ? WebTools.Widened() : ToolConversation.Now(WebFacts.WidenText));
                // A level that ended on its guards or its steps does not end the next one before it starts.
                (work.Loop.Plain, work.Loop.Idle, work.Loop.Circled, work.Loop.Steps) = (false, 0, 0, 0);
            }
            else
            {
                work.Ended = true;
                gave = GiveBack(work);
            }
        }
        if (widen) StartWebLoop(work);
        else _ = EndWebAsync(work, pending, CancellationToken.None);
        if (gave) RaiseAssistant(null);
        return Changed(conversation);
    }

    /// <summary>D283 (233 A): «Sigue» allows as many requests again as the setting says (none: no limit); «Escribe con lo leído» asks for the answer with what was read.</summary>
    public AssistantConversationDto MoreWeb(Guid conversation, Guid web, bool more)
    {
        if (more && AssistantInternetNow(AssistantAbilityNow()) == AssistantModes.Off) throw AssistantRefused("internetOff");
        var batch = WebRequestsLimit();
        WebWork work;
        lock (_assistantSync)
        {
            work = RequireWeb(conversation, web);
            if (work.Waiting != WebWork.More || work.Ended || work.Loop is null) throw new ClipperException(ErrorCodes.AssistantGone, "the question to go on was already answered");
            work.Waiting = null;
            if (more)
            {
                work.Allowed = batch == 0 ? 0 : work.Allowed + batch;
                work.Loop.Messages.Add(WebTools.Resumed());
                (work.Loop.Idle, work.Loop.Circled) = (0, 0);
            }
            else work.Loop.Enough = true;
        }
        StartWebLoop(work);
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
        bool gave;
        lock (_assistantSync)
        {
            // One that ended has nothing to stop, and its «Revisión automática» already ended.
            if (work.Ended) return;
            // One that never started, or waits for my press, ends here; one under way ends when its loop sees the stop.
            if (!work.Looping) (work.Ended, work.Waiting) = (true, null);
            // «Revisión automática» ends with it, as with its draft.
            gave = GiveBack(work);
        }
        Cancel(work.Stop);
        if (gave) RaiseAssistant(null);
        RaiseAssistant(work.Conversation);
    }

    // ------------------------------------------------------------------ as the clients see it

    /// <summary>Called inside _assistantSync.</summary>
    AssistantWebDto WebDto(WebWork work) => new(work.Id, work.Auto, !work.Approved && !work.Ended, work.Looping && work.Thinking && !work.Writing, work.Writing,
        // Waiting for my message, it shows as ended: nothing goes on, and its question is in the answer.
        work.Ended || work.Waiting == WebWork.Reply, work.Sent,
        work.Allowed,
        [.. work.Requests.Select(r => new AssistantWebRequestDto(r.Id, r.Kind, r.Host, r.Site?.Name ?? (r.Source == AssistantWebSources.Steam ? "Steam" : r.Source == AssistantWebSources.GitHub ? "GitHub" : r.Host), Licence(r),
            r.Page?.Title ?? r.Words, r.State, r.Note, r.Address, r.Source))],
        work.Waiting == WebWork.Widen && !work.Ended, work.Waiting == WebWork.More && !work.Ended, work.Level, work.Waiting == WebWork.More ? WebRequestsLimit() : 0, work.Purpose);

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
