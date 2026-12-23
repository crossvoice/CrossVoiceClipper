using System.Windows.Controls;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.UiRender;

/// <summary>M6.2 (D272–D274), in Spanish and English: the internet's permission in the menu (198), the template's one question (D273), 221 A while the model thinks and reads with the
/// chip of «Revisión automática», 221 A ended with the draft and the pages it comes from, a request off Clipper's list and a wiki that said no, and 220: a site off the list and the
/// internet off with «Pegar el texto». The wiki's names are real; the rest is made up, given as the Host's contracts.</summary>
sealed partial class Renderer
{
    /// <summary>D283: 233 A (the question to go beyond the wikis, and the one at the limit), 235 A (each row's mark), 236 B (a question's answer with its pages) and «Buscar en el
    /// navegador», as the Host would give them.</summary>
    async Task ShootBeyondAsync(string language, Func<string, AssistantBlockDto[], AssistantTurnDto> asked)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        var mordhau = es ? "me puedes crear una nueva categoría llamada Mordhau game únicamente con los dialogos de voz que se proporcionan en ese mítico juego?" : "make me a category of Mordhau's voice lines";
        var card = WebRequest(AssistantWebKinds.Card, "Mordhau", AssistantWebState.Read, SayCount("Assistant.Web.Wikis", 1), site: "www.wikidata.org", wiki: "www.wikidata.org", licence: "");
        var fandom = WebRequest(AssistantWebKinds.Search, "voice lines", AssistantWebState.Refused, Say("Assistant.Web.Never.Rules", ("site", Named("mordhau.fandom.com"))), site: "mordhau.fandom.com",
            wiki: "mordhau.fandom.com", licence: "");
        Talk(asked(mordhau, [new AssistantBlockDto(Text: Say("Assistant.Web.Search.Auto")), new AssistantBlockDto(Web: Web([card, fandom], auto: true, widen: true))]));
        await Settle(500);
        var web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { AsksWiden: true, ShowRules: false, CanStop: true } && InPanel<Border>("AssistantWebWiden") is not null && InPanel<Button>("AssistantWebWidenGo") is not null
            && InPanel<Button>("AssistantWebKeep") is not null, "233A: the question to go beyond the wikis");
        Shot($"233A-ampliar-{language}");

        var guides = WebRequest(AssistantWebKinds.Search, "voice lines", AssistantWebState.Read, SayCount("Assistant.Web.Guides", 30), site: "steamcommunity.com", wiki: "Steam", licence: "",
            source: AssistantWebSources.Steam);
        var guide = WebRequest(AssistantWebKinds.Page, "Mordhau - All Voice Lines Transcription (Standalone)", AssistantWebState.Read, Say("Assistant.Web.Page.Whole"), site: "steamcommunity.com", wiki: "Steam",
            licence: "", address: "https://steamcommunity.com/sharedfiles/filedetails/?id=2199906974", source: AssistantWebSources.Steam);
        var reddit = WebRequest(AssistantWebKinds.Page, "https://www.reddit.com/r/Mordhau/comments/x/voice_lines/", AssistantWebState.Refused, Say("Assistant.Web.Never.Rules", ("site", Named("www.reddit.com"))),
            site: "www.reddit.com", wiki: "www.reddit.com", licence: "", source: AssistantWebSources.Web);
        Talk(asked(mordhau, [new AssistantBlockDto(Text: Say("Assistant.Web.Search.Auto")), new AssistantBlockDto(Web: Web([card, fandom, guides, guide, reddit], ended: true, level: 2))]));
        await Settle(500);
        web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web.Title == Loc.Text("Assistant.Web.Beyond.Done") && web.Requests.Select(r => r.Source).SequenceEqual(["Wiki", "Wiki", "Steam", "Steam", "Web"]) && web.Requests[2].IsSteam
            && web.Requests[4].IsPage && InPanel<Border>("AssistantWebSource") is not null, "235A: each row's mark: " + string.Join(", ", web.Requests.Select(r => r.Source)));
        Shot($"235A-marcas-{language}");

        var many = Enumerable.Range(1, 6).Select(i => WebRequest(AssistantWebKinds.Search, $"Tarkov scav voice lines {i}", AssistantWebState.Read, SayCount("Assistant.Web.Found", 10 - i))).ToList();
        Talk(asked(es ? "plantilla con las frases de los scavs de escape from tarkov" : "template with the scavs' lines from escape from tarkov",
            [new AssistantBlockDto(Web: Web(many, used: 30, more: true))]));
        await Settle(500);
        web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { AsksMore: true } && web.MoreText == Loc.Format("Assistant.Web.Button.More", ("more", "30")) && web.MoreQuestion == Loc.Format("Assistant.Web.More.Ask", ("count", "30"))
            && InPanel<Button>("AssistantWebMoreGo") is not null && InPanel<Button>("AssistantWebEnough") is not null, $"233A: at the limit: «{web.MoreQuestion}» / «{web.MoreText}»");
        Shot($"233A-seguir-{language}");

        var pages = new List<AssistantDraftPageDto> { new("Conduit/Voice lines", "https://apexlegends.wiki.gg/wiki/Conduit/Voice_lines", WikiName, WikiLicence, null),
            new("Mirage/Voice lines", "https://apexlegends.wiki.gg/wiki/Mirage/Voice_lines", WikiName, WikiLicence, null) };
        Talk(asked(es ? "¿qué juegos tienen líneas de voz que podamos utilizar?" : "which games have voice lines we can use?",
            [new AssistantBlockDto(Web: Web([WebRequest(AssistantWebKinds.Search, "voice lines", AssistantWebState.Read, SayCount("Assistant.Web.Found", 10))], ended: true)),
             new AssistantBlockDto(Lines: [Line(es ? "Apex Legends tiene sus frases por leyenda en su wiki, y Clipper puede leerlas: Conduit y Mirage, por ejemplo. ¿Te hago la plantilla de alguna?"
                 : "Apex Legends has each legend's lines on its wiki, and Clipper can read them: Conduit and Mirage, for one. Shall I make the template of one?")]),
             new AssistantBlockDto(Sources: pages)]),
            asked(mordhau, [new AssistantBlockDto(Text: Say("Assistant.Web.Elsewhere", ("site", Named("mordhau.fandom.com")))),
                new AssistantBlockDto(Paste: true, Open: "https://mordhau.fandom.com/wiki/Special:Search?search=Voice%20lines", Search: "https://duckduckgo.com/?q=Mordhau%20voice%20lines")]));
        await Settle(500);
        var sources = assistant.Turns[^2].Blocks.OfType<AssistantSources>().Single();
        Check(sources.Pages.Count == 2 && InPanel<WrapPanel>("AssistantSources") is not null && assistant.Turns[^1].Blocks.OfType<AssistantPaste>().Single() is { CanSearch: true, CanOpen: true }
            && InPanel<Button>("AssistantWebBrowser") is not null, "236B: the answer's pages; «Buscar en el navegador»");
        Shot($"236B-respuesta-{language}");
    }

    const string WikiSite = "apexlegends.wiki.gg", WikiName = "Apex Legends Wiki", WikiLicence = "CC BY-NC-SA 4.0";

    static AssistantWebRequestDto WebRequest(string kind, string words, AssistantWebState state, AssistantTextDto? note = null, string site = WikiSite, string wiki = WikiName,
        string licence = WikiLicence, string? address = null, string source = AssistantWebSources.Wiki) => new(Guid.NewGuid(), kind, site, wiki, licence, words, state, note, address, source);

    static AssistantWebDto Web(IReadOnlyList<AssistantWebRequestDto> requests, bool auto = false, bool asks = false, bool thinking = false, bool writing = false, bool ended = false, int? used = null,
        bool widen = false, bool more = false, int level = 1) =>
        new(Guid.NewGuid(), auto, asks, thinking, writing, ended, used ?? requests.Count(r => r.State is not AssistantWebState.Stopped && r.Note?.Key is not ("Assistant.Web.NotListed.Model" or "Assistant.Web.Refused.Before")),
            30, requests, widen, more, level, more ? 30 : 0);

    async Task ShootWebAsync(string language)
    {
        var es = language == "es";
        var assistant = _shell.Assistant;
        (_host.Width, _host.Height) = (2048, 1152);
        assistant.IsOpen = false;
        _shell.ShowCategories();
        await Settle(600);
        assistant.IsOpen = true;
        await Settle(600);
        assistant.SetWidth(620, keep: false);
        var ask = es ? "hazme una plantilla con las frases de octane de apex legends" : "make me a template with octane's lines from apex legends";
        AssistantTurnDto Asked(string question, params AssistantBlockDto[] blocks) => new(Guid.NewGuid(), null, null, question, AssistantTurnState.Done, DateTimeOffset.UtcNow, blocks, Language: language);
        var info = assistant.Info!;

        // 198: the internet's permission, below the actions'.
        assistant.SetInfo(info with { Internet = AssistantModes.Ask, InternetModes = [AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto] });
        Talk();
        assistant.IsMenuOpen = true;
        await Settle(400);
        Check(assistant.InternetModes.Count == 3 && assistant.InternetModes.Single(m => m.IsChosen).Id == "AssistantInternet-ask" && InPanel<Button>("AssistantInternet-auto") is not null, "the internet's modes are not in the menu");
        Shot($"198-menu-internet-{language}");
        assistant.IsMenuOpen = false;

        // D273: one question for the template.
        Talk(Asked(ask, new AssistantBlockDto(Text: Say("Assistant.Web.Search.Ask")), new AssistantBlockDto(Web: Web([], asks: true))));
        await Settle(500);
        var web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { IsQuestion: true, IsList: false } && web.Question == Loc.Text("Assistant.Web.Ask.Search") && InPanel<Button>("AssistantWebGo") is not null, $"the question says «{web.Question}»");
        Shot($"221-pregunta-{language}");

        // 221 A: «Revisión automática» while the model thinks, with its chip beside the actions' mode; then while it reads a page.
        assistant.SetInfo(info with { Internet = AssistantModes.Auto, InternetModes = [AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto] });
        var searched = WebRequest(AssistantWebKinds.Search, "Octane voice lines", AssistantWebState.Read, SayCount("Assistant.Web.Found", 10));
        var read = WebRequest(AssistantWebKinds.Page, "Octane/Voice lines", AssistantWebState.Read, Say("Assistant.Web.Page.Whole"));
        var quips = WebRequest(AssistantWebKinds.Search, "Octane quips", AssistantWebState.Read, SayCount("Assistant.Web.Found", 8));
        Talk(Asked(ask, new AssistantBlockDto(Text: Say("Assistant.Web.Search.Auto")), new AssistantBlockDto(Web: Web([searched, read, quips], auto: true, thinking: true))));
        await Settle(500);
        web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { IsList: true, CanStop: true, ShowWorking: true } && web.Requests.Count == 3 && assistant.ShowInternetChip && InPanel<Button>("AssistantInternetChip") is not null
            && InPanel<Button>("AssistantWebStop") is not null && InPanel<Border>("AssistantWebWorking") is not null, "the requests while the model thinks");
        Shot($"221A-piensa-{language}");
        var reading = WebRequest(AssistantWebKinds.Page, "Octane (character)", AssistantWebState.Going);
        Talk(Asked(ask, new AssistantBlockDto(Text: Say("Assistant.Web.Search.Auto")), new AssistantBlockDto(Web: Web([searched, read, quips, reading], auto: true))));
        await Settle(500);
        web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { ShowWorking: false } && web.Requests[3].IsGoing, "a page under way");
        Shot($"221A-lee-{language}");

        // 221 A ended: the draft with its pages, and the list under it.
        assistant.SetInfo(info with { Internet = AssistantModes.Ask, InternetModes = [AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto] });
        var draftId = Guid.NewGuid();
        string[] names = es ? ["Selección de personaje", "Intro", "Bajas", "Derribado", "Reanimar", "Definitiva", "Pings"] : ["Character Select", "Intro", "Kills", "Knocked Down", "Revive", "Ultimate", "Pings"];
        var rows = names.Select(n => new AssistantDraftCategoryDto(n, n, "speech", [], new CategoryTextDto(es ? "El hablante lo dice de alguna manera." : "The speaker says it in some way.", ["Uno.", "Dos.", "Tres."], ""), true, AssistantDraftState.Ready,
            Say("Assistant.Draft.From.Model", ("model", Named("Qwen4-35B-A3B"))), [])).ToList();
        var draft = new AssistantDraftDto(draftId, "Octane · Apex Legends", language, false, 0, 0, 0, rows.Count, rows, [], null,
            [new AssistantDraftPageDto("Octane/Voice lines", $"https://{WikiSite}/wiki/Octane/Voice_lines", WikiName, "Creative Commons Attribution-NonCommercial-ShareAlike 4.0", null)]);
        Talk(Asked(ask, new AssistantBlockDto(Text: Say("Assistant.Web.Search.Auto")), new AssistantBlockDto(Text: SayCount("Assistant.Draft.Found.New", 7)), new AssistantBlockDto(Draft: draft),
            new AssistantBlockDto(Web: Web([searched, read, quips], auto: true, ended: true))));
        await Settle(500);
        web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        var shownDraft = assistant.Turns[^1].Blocks.OfType<AssistantDraft>().Single();
        Check(web is { CanStop: false, ShowRules: false, ShowWorking: false } && shownDraft.HasPages && InPanel<Border>("AssistantDraftPages") is not null, $"the draft's pages: «{shownDraft.PagesBefore}»");
        Shot($"221A-borrador-{language}");

        // What Clipper's rules kept from going: a site off its list the model asked for, a wiki that said no, and the one not asked again.
        var refusedRows = Web([
            WebRequest(AssistantWebKinds.Search, "Heavy voice lines", AssistantWebState.Refused, Say("Assistant.Web.NotListed.Model"), site: "teamfortress.fandom.com", wiki: "teamfortress.fandom.com", licence: ""),
            WebRequest(AssistantWebKinds.Search, "Heavy quotes", AssistantWebState.Refused, Say("Assistant.Web.Refused", ("site", Named("tf2.wiki.gg"))), site: "tf2.wiki.gg", wiki: "tf2.wiki.gg", licence: ""),
            WebRequest(AssistantWebKinds.Search, "Heavy lines", AssistantWebState.Refused, Say("Assistant.Web.Refused.Before", ("site", Named("tf2.wiki.gg"))), site: "tf2.wiki.gg", wiki: "tf2.wiki.gg", licence: "")],
            ended: true);
        Talk(Asked(es ? "plantilla con las frases del heavy de tf2, de la wiki" : "template with the heavy's lines from tf2, from the wiki", new AssistantBlockDto(Text: Say("Assistant.Web.Search.Ask")),
            new AssistantBlockDto(Web: refusedRows), new AssistantBlockDto(Text: Say("Assistant.Web.Elsewhere", ("site", Named("teamfortress.fandom.com")))),
            new AssistantBlockDto(Paste: true, Open: "https://teamfortress.fandom.com/wiki/Heavy_responses")));
        await Settle(500);
        web = assistant.Turns[^1].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { IsList: true, IsRefusedSite: false } && web.Requests.All(r => r.IsTrouble && r.Note.Length > 0), "what did not go");
        // D283: where the lines are, on a site Clipper does not read, with «Abrir en el navegador» beside «Pegar el texto».
        Check(assistant.Turns[^1].Blocks.OfType<AssistantPaste>().Single() is { CanOpen: true, Address: "https://teamfortress.fandom.com/wiki/Heavy_responses" }
            && InPanel<Button>("AssistantWebOpen") is not null, "where the lines are, to open");
        Shot($"221A-no-sale-{language}");

        // 220: a site off the list in my message, and the internet switched off with «Pegar el texto».
        var refused = Web([WebRequest(AssistantWebKinds.Page, "https://apexlegends.fandom.com/wiki/Conduit/Voice_lines", AssistantWebState.Refused, Say("Assistant.Web.NotListed", ("site", Named("apexlegends.fandom.com"))),
            site: "apexlegends.fandom.com", wiki: "apexlegends.fandom.com", licence: "", address: "https://apexlegends.fandom.com/wiki/Conduit/Voice_lines")], ended: true, used: 0);
        assistant.SetInfo(info with { Internet = AssistantModes.Off, InternetModes = [AssistantModes.Off, AssistantModes.Ask, AssistantModes.Auto] });
        Talk(Asked((es ? "Lee esta página y saca las categorías: " : "Read this page and take its categories: ") + "https://apexlegends.fandom.com/wiki/Conduit/Voice_lines", new AssistantBlockDto(Web: refused)),
            Asked(es ? "Busca en la wiki las frases de Conduit" : "Search the wiki for Conduit's lines", new AssistantBlockDto(Text: Say("Assistant.Web.Off")), new AssistantBlockDto(Paste: true)));
        await Settle(500);
        web = assistant.Turns[^2].Blocks.OfType<AssistantWeb>().Single();
        Check(web is { IsRefusedSite: true, CanOpen: true } && assistant.Turns[^1].Blocks.OfType<AssistantPaste>().Any() && InPanel<Border>("AssistantWebRefused") is not null, "a site off the list, or the internet off");
        assistant.Turns[^1].Blocks.OfType<AssistantPaste>().Single().PasteCommand.Execute(null);
        await Settle(300);
        Check(assistant.ShowPasteHint && InPanel<TextBlock>("AssistantPasteHint") is not null, "«Pegar el texto» does not get the box ready");
        Shot($"220-no-deja-y-desactivado-{language}");
        await ShootBeyondAsync(language, Asked);
        assistant.Text = "";
        assistant.SetInfo(info);
        Talk();
        assistant.ResetWidth();
    }
}
