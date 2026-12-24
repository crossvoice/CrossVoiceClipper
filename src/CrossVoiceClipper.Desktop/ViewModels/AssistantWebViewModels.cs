using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>M6.2 (D272–D274): a template's searches in the wikis in the conversation. «Preguntar cada vez» asks once for the template (D273). 221 A: each search and page as the model
/// asks for it, against Clipper's limit, a last row while the model thinks or the draft is written, and «Parar». 220: a site that does not let a program read it, with «Abrir en el
/// navegador» and «Pegar el texto».</summary>
public sealed class AssistantWeb : ObservableObject
{
    readonly AssistantViewModel _owner;

    public AssistantWeb(AssistantViewModel owner, AssistantWords words, AssistantWebDto dto)
    {
        (_owner, Words, Dto) = (owner, words, dto);
        GoCommand = new RelayCommand(() => _owner.GoWeb(Dto.Id));
        SkipCommand = new RelayCommand(() => _owner.SkipWeb(Dto.Id));
        StopCommand = new RelayCommand(() => _owner.StopWeb(Dto.Id));
        PasteCommand = new RelayCommand(() => _owner.PasteHere());
        OpenCommand = new RelayCommand(() => _owner.OpenPage(First?.Address));
        WidenCommand = new RelayCommand(() => _owner.WidenWeb(Dto.Id, true));
        KeepCommand = new RelayCommand(() => _owner.WidenWeb(Dto.Id, false));
        MoreCommand = new RelayCommand(() => _owner.MoreWeb(Dto.Id, true));
        EnoughCommand = new RelayCommand(() => _owner.MoreWeb(Dto.Id, false));
        Update(dto);
    }

    public AssistantWebDto Dto { get; private set; }
    public AssistantWords Words { get; }
    public Guid Id => Dto.Id;
    public ObservableCollection<AssistantWebRequest> Requests { get; } = [];
    public ICommand GoCommand { get; }
    public ICommand SkipCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand PasteCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand WidenCommand { get; }
    public ICommand KeepCommand { get; }
    public ICommand MoreCommand { get; }
    public ICommand EnoughCommand { get; }
    public AssistantViewModel Owner => _owner;

    AssistantWebRequestDto? First => Dto.Requests.Count > 0 ? Dto.Requests[0] : null;

    /// <summary>220: the address of a site off Clipper's list, in my message; never asked.</summary>
    public bool IsRefusedSite => Dto.Ended && Dto.Used == 0 && Dto.Requests.Count == 1 && First!.Note?.Key == "Assistant.Web.NotListed";
    /// <summary>The template's one question (D273).</summary>
    public bool IsQuestion => Dto.Asks && !IsRefusedSite;
    /// <summary>221 A; nothing at all for one that ended with no request (not searched, or switched off while it asked).</summary>
    public bool IsList => !Dto.Asks && !IsRefusedSite && (Dto.Requests.Count > 0 || !Dto.Ended);
    public string RefusedTitle => Words["Assistant.Web.Refused.Title"];
    public string RefusedText => First?.Note is { } note ? Words.Plain(note) : "";
    public bool CanOpen => First?.Address is { } a && a.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    /// <summary>M9.2: what it searches for: a template's lines, something about the series of a project, or Clipper's own releases and issues on GitHub. The texts that are not the same say so.</summary>
    bool AtGitHub => Dto.Purpose == "clipper";
    string For(string key) => Words[Dto.Purpose != "lines" && Loc.Has(key + ".Facts") ? key + ".Facts" : key];

    public string Question => Words[AtGitHub ? "Assistant.Web.GitHub.Ask" : "Assistant.Web.Ask.Search"];
    public string Out => Words[AtGitHub ? "Assistant.Web.GitHub.Out" : "Assistant.Web.Ask.Out"];
    public string GoText => Words[AtGitHub ? "Assistant.Web.GitHub.Button" : "Assistant.Web.Button.Search"];

    public Geometry Icon => Dto.Auto ? Icons.Shield : Icons.Globe;
    /// <summary>D283: in the wikis, or beyond them once I let it.</summary>
    public string Title => Words[AtGitHub ? (Dto.Ended ? "Assistant.Web.GitHub.Done" : "Assistant.Web.GitHub.Title") : Dto.Level >= 2 ? (Dto.Ended ? "Assistant.Web.Beyond.Done" : "Assistant.Web.Beyond.Title") : Dto.Ended ? "Assistant.Web.Auto.Done" : "Assistant.Web.Auto.Title"];
    public bool CanStop => !Dto.Ended;
    public string Count => Dto.MostRequests == 0 ? Words.Plural("Assistant.Looks.Count.NoLimit", Dto.Used)
        : Words.Format("Assistant.Looks.Count", ("used", Words.Whole(Dto.Used)), ("most", Words.Whole(Dto.MostRequests)));
    public double Percent => Dto.MostRequests == 0 ? 0 : Math.Min(100, 100.0 * Dto.Used / Dto.MostRequests);
    public bool HasLimit => Dto.MostRequests > 0;

    /// <summary>D283 (233 A): the list stops on the question to go beyond the wikis, or to go on after the limit.</summary>
    public bool AsksWiden => Dto.Widen && !Dto.Ended;
    public bool AsksMore => Dto.More && !Dto.Ended;
    public string WidenQuestion => For("Assistant.Web.Widen.Ask");
    public string WidenOut => For("Assistant.Web.Widen.Out");
    public string WidenText => Words["Assistant.Web.Button.Widen"];
    public string KeepText => For("Assistant.Web.Button.Keep");
    public string MoreQuestion => Words.Format("Assistant.Web.More.Ask", ("count", Words.Whole(Dto.Used)));
    public string MoreOut => Dto.Next == 0 ? Words[Dto.Purpose == "lines" ? "Assistant.Web.More.Text.NoLimit" : "Assistant.Web.More.Text.Facts.NoLimit"]
        : Words.Format(Dto.Purpose == "lines" ? "Assistant.Web.More.Text" : "Assistant.Web.More.Text.Facts", ("more", Words.Whole(Dto.Next)));
    public string MoreText => Dto.Next == 0 ? Words["Assistant.Web.Button.More.NoLimit"] : Words.Format("Assistant.Web.Button.More", ("more", Words.Whole(Dto.Next)));
    public string EnoughText => For("Assistant.Web.Button.Enough");
    public string Rules => AtGitHub ? Words["Assistant.Web.GitHub.Rules"] : For("Assistant.Web.Auto.Rules");
    public bool ShowRules => !Dto.Ended && !AsksWiden && !AsksMore;
    /// <summary>221 A's last row: the model thinking what to search or read, or the draft being written.</summary>
    public bool ShowWorking => !Dto.Ended && (Dto.Thinking || Dto.Writing);
    public string WorkingKind => Words[Dto.Writing ? "Assistant.Web.Row.Write" : "Assistant.Web.Row.Think"];
    public string WorkingText => Dto.Writing ? For("Assistant.Web.Row.Write.Text") : Words["Assistant.Web.Row.Think.Text"];
    public string WorkingState => Words[Dto.Writing ? "Assistant.Web.Going.write" : "Assistant.Web.Going.think"];
    public bool HasRequests => Dto.Requests.Count > 0;
    public string StopText => Words["Assistant.Web.Button.Stop"];
    public string SkipText => Words[AtGitHub ? "Assistant.Web.GitHub.Button.Skip" : "Assistant.Web.Button.Skip"];
    public string PasteText => Words["Assistant.Web.Button.Paste"];
    public string OpenText => Words["Assistant.Web.Button.Open"];

    public void Update(AssistantWebDto dto)
    {
        Dto = dto;
        ListSync.Sync(Requests, dto.Requests, r => r.Id, r => r.Id, r => new AssistantWebRequest(this, r), (row, r) => row.Update(r));
        Raise(string.Empty);
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>221 A: one request, its mark, kind, words and site, and how it ended: how many pages a search found, how much of a page was read, or why nothing went.</summary>
public sealed class AssistantWebRequest : ObservableObject
{
    readonly AssistantWeb _web;

    public AssistantWebRequest(AssistantWeb web, AssistantWebRequestDto dto)
    {
        (_web, Dto) = (web, dto);
        Update(dto);
    }

    public AssistantWebRequestDto Dto { get; private set; }
    AssistantWords Words => _web.Words;
    public Guid Id => Dto.Id;

    /// <summary>A search's words in quotes, a page by its title: what goes out.</summary>
    public static string Shown(AssistantWebRequestDto dto) => dto.Kind == AssistantWebKinds.Search ? Loc.Format("Voices.Quote", ("text", dto.Words)) : dto.Words;

    public string Kind => Words["Assistant.Web.Kind." + Dto.Kind];
    /// <summary>D283 (235 A): its mark: a wiki, Steam, or a page of the web.</summary>
    public string Source => Words["Assistant.Web.Source." + Dto.Source];
    public bool IsWiki => Dto.Source == AssistantWebSources.Wiki;
    public bool IsSteam => Dto.Source == AssistantWebSources.Steam;
    public bool IsPage => Dto.Source == AssistantWebSources.Web;
    /// <summary>M9.2: Clipper's own releases and issues.</summary>
    public bool IsGitHub => Dto.Source == AssistantWebSources.GitHub;
    public string Text => Shown(Dto);
    public string Site => Dto.Site;
    public bool IsGoing => Dto.State == AssistantWebState.Going;
    public bool IsRead => Dto.State == AssistantWebState.Read;
    public bool IsTrouble => Dto.State is AssistantWebState.Refused or AssistantWebState.Failed or AssistantWebState.Missing;
    public bool IsQuiet => Dto.State == AssistantWebState.Stopped;
    public string Result => Dto.State switch
    {
        AssistantWebState.Going => Words["Assistant.Web.Going." + Dto.Kind],
        AssistantWebState.Stopped => Words["Assistant.Web.State.Stopped"],
        AssistantWebState.Read when Dto.Note is { } note => Words.Plain(note),
        _ => "",
    };
    public string Note => Dto.Note is { } note && IsTrouble ? Words.Plain(note) : "";

    public void Update(AssistantWebRequestDto dto)
    {
        Dto = dto;
        Raise(string.Empty);
    }
}

/// <summary>220: «Pegar el texto», where nothing could go or a page could not be read; with an address, «Abrir en el navegador» beside it: where the lines are,
/// on a site Clipper does not read; with a search, «Buscar en el navegador»: my browser with the search written (D283).</summary>
public sealed class AssistantPaste(AssistantViewModel owner, AssistantWords words, string? open = null, string? search = null)
{
    public string Text => words["Assistant.Web.Button.Paste"];
    public ICommand PasteCommand { get; } = new RelayCommand(owner.PasteHere);
    public bool CanOpen => open?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;
    public string OpenText => words["Assistant.Web.Button.Open"];
    public string Address => open ?? "";
    public ICommand OpenCommand { get; } = new RelayCommand(() => owner.OpenPage(open));
    public bool CanSearch => search?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;
    public string SearchText => words["Assistant.Web.Button.Browser"];
    public string SearchAddress => search ?? "";
    public ICommand SearchCommand { get; } = new RelayCommand(() => owner.OpenPage(search));
}

/// <summary>D283 (236 B): the pages a question's answer comes from, each one a link to open in my browser.</summary>
public sealed class AssistantSources(AssistantViewModel owner, AssistantWords words, IReadOnlyList<AssistantDraftPageDto> pages)
{
    public string Label => words["Assistant.Web.Sources"];
    public IReadOnlyList<AssistantSource> Pages { get; } = [.. pages.Select(p => new AssistantSource(owner, p))];
}

public sealed class AssistantSource(AssistantViewModel owner, AssistantDraftPageDto page)
{
    public string Title => page.Title;
    public string Wiki => page.Wiki;
    public string Address => page.Address;
    public ICommand OpenCommand { get; } = new RelayCommand(() => owner.OpenPage(page.Address));
}
