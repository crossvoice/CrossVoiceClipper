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

    public string Question => Words["Assistant.Web.Ask.Search"];
    public string Out => Words["Assistant.Web.Ask.Out"];
    public string GoText => Words["Assistant.Web.Button.Search"];

    public Geometry Icon => Dto.Auto ? Icons.Shield : Icons.Globe;
    public string Title => Words[Dto.Ended ? "Assistant.Web.Auto.Done" : "Assistant.Web.Auto.Title"];
    public bool CanStop => !Dto.Ended;
    public string Count => Words.Format("Assistant.Web.Auto.Count", ("used", Words.Whole(Dto.Used)), ("most", Words.Whole(Dto.MostRequests)));
    public double Percent => Dto.MostRequests == 0 ? 0 : Math.Min(100, 100.0 * Dto.Used / Dto.MostRequests);
    public string Rules => Words.Format("Assistant.Web.Auto.Rules", ("most", Words.Whole(Dto.MostRequests)));
    public bool ShowRules => !Dto.Ended;
    /// <summary>221 A's last row: the model thinking what to search or read, or the draft being written.</summary>
    public bool ShowWorking => !Dto.Ended && (Dto.Thinking || Dto.Writing);
    public string WorkingKind => Words[Dto.Writing ? "Assistant.Web.Row.Write" : "Assistant.Web.Row.Think"];
    public string WorkingText => Words[Dto.Writing ? "Assistant.Web.Row.Write.Text" : "Assistant.Web.Row.Think.Text"];
    public string WorkingState => Words[Dto.Writing ? "Assistant.Web.Going.write" : "Assistant.Web.Going.think"];
    public bool HasRequests => Dto.Requests.Count > 0;
    public string StopText => Words["Assistant.Web.Button.Stop"];
    public string SkipText => Words["Assistant.Web.Button.Skip"];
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

/// <summary>220: «Pegar el texto», where nothing could go or a page could not be read.</summary>
public sealed class AssistantPaste(AssistantViewModel owner, AssistantWords words)
{
    public string Text => words["Assistant.Web.Button.Paste"];
    public ICommand PasteCommand { get; } = new RelayCommand(owner.PasteHere);
}
