using System.Collections.ObjectModel;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>M7.3 (D276, D277): the assistant looks at my projects by itself. 222 A: each look a row as it goes, in Clipper's words (never the query itself), with what it found by
/// Clipper's count, how many it has used of the limit I chose (M9.3), «Parar», and a last row while it thinks or checks its answer; at the limit it asks whether to go on (255 A); once it
/// has answered, the list stays under the answer.</summary>
public sealed class AssistantLooks : ObservableObject
{
    /// <param name="images">D293: the looks of a question with images, at them and at the guide.</param>
    public AssistantLooks(AssistantViewModel owner, AssistantWords words, AssistantLooksDto dto, bool project, bool images = false)
    {
        (Words, Dto, _project, StopCommand, _images) = (words, dto, project, owner.CancelCommand, images);
        MoreCommand = new RelayCommand(() => { if (Dto.Id is { } id) owner.MoreLooks(id, true); });
        EnoughCommand = new RelayCommand(() => { if (Dto.Id is { } id) owner.MoreLooks(id, false); });
        Update(dto);
    }

    readonly bool _project, _images;
    public AssistantLooksDto Dto { get; private set; }
    public AssistantWords Words { get; }
    public ObservableCollection<AssistantLook> Looks { get; } = [];
    /// <summary>«Parar» stops the question: what it looked at stays.</summary>
    public ICommand StopCommand { get; }
    public ICommand MoreCommand { get; }
    public ICommand EnoughCommand { get; }

    public bool IsGoing => !Dto.Ended;
    /// <summary>While it asks whether to go on nothing is under way: «Responde con lo visto» is what ends it.</summary>
    public bool CanStop => Dto is { Ended: false, More: false };
    public bool IsEnded => Dto.Ended;
    /// <summary>Nothing for one that was stopped before its first look.</summary>
    public bool IsShown => !Dto.Ended || Dto.Looks.Count > 0;
    public string Title => Dto.Ended ? Words.Plural("Assistant.Looks.Done", Dto.Used) : Words[_images ? "Assistant.Looks.Title.Images" : AtClipper ? "Assistant.Looks.Title.Clipper" : _project ? "Assistant.Looks.Title" : "Assistant.Looks.Title.All"];
    static bool Inside(AssistantLookDto look) => look.Kind is AssistantLookKinds.Clipper or AssistantLookKinds.Code or AssistantLookKinds.File;
    /// <summary>M9.1: every look so far is at Clipper itself, not at a project.</summary>
    bool AtClipper => Dto.Looks.Any(Inside) && Dto.Looks.All(l => Inside(l) || l.Kind == AssistantLookKinds.Guide);
    /// <summary>M9.3: with no limit, how many, and no bar.</summary>
    public string Count => Dto.MostLooks == 0 ? Words.Plural("Assistant.Looks.Count.NoLimit", Dto.Used)
        : Words.Format("Assistant.Looks.Count", ("used", Words.Whole(Dto.Used)), ("most", Words.Whole(Dto.MostLooks)));
    public bool HasLimit => Dto.MostLooks > 0;
    /// <summary>255 A: at the limit it asks whether to go on, as the internet's list does.</summary>
    public bool AsksMore => !Dto.Ended && Dto is { More: true, Id: not null };
    public string MoreQuestion => Words.Format("Assistant.Looks.More.Ask", ("count", Words.Whole(Dto.Used)));
    public string MoreOut => Dto.Next == 0 ? Words["Assistant.Looks.More.Text.NoLimit"] : Words.Format("Assistant.Looks.More.Text", ("more", Words.Whole(Dto.Next)));
    public string MoreText => Dto.Next == 0 ? Words["Assistant.Web.Button.More.NoLimit"] : Words.Format("Assistant.Web.Button.More", ("more", Words.Whole(Dto.Next)));
    public string EnoughText => Words["Assistant.Looks.Button.Enough"];
    public bool ShowRules => !Dto.Ended && !Dto.More;
    public double Percent => Dto.MostLooks == 0 ? 0 : Math.Min(100, 100.0 * Dto.Used / Dto.MostLooks);
    public string Rules => Words[_images ? "Assistant.Looks.Rules.Images" : "Assistant.Looks.Rules"];
    public string StopText => Words["Assistant.State.Stop"];
    /// <summary>The last row: while it checks its answer, or while it thinks what to look at next.</summary>
    public bool ShowWorking => !Dto.Ended && !Dto.More && (Dto.Checking || Dto.Looks.All(l => l.State != AssistantLookState.Going));
    public bool HasList => Dto.Looks.Count > 0 || ShowWorking;
    public string WorkingKind => Words[Dto.Checking ? "Assistant.Looks.Row.Check" : "Assistant.Looks.Row.Think"];
    public string WorkingText => Words[Dto.Checking ? "Assistant.Looks.Row.Check.Text" : "Assistant.Looks.Row.Think.Text"];
    public string WorkingState => Words["Assistant.Looks.Thinking"];

    public void Update(AssistantLooksDto dto)
    {
        Dto = dto;
        for (var i = 0; i < dto.Looks.Count; i++)
        {
            if (i < Looks.Count) Looks[i].Update(dto.Looks[i]);
            else Looks.Add(new AssistantLook(Words, dto.Looks[i]));
        }
        while (Looks.Count > dto.Looks.Count) Looks.RemoveAt(Looks.Count - 1);
        Raise(string.Empty);
    }

    /// <summary>The tables a query read, as one phrase: «Clips, personajes y archivos».</summary>
    public static string TablesSaid(AssistantWords words, IReadOnlyList<string> tables)
    {
        var names = tables.Select(t => Loc.Has("Assistant.Looks.Table." + t) ? words["Assistant.Looks.Table." + t] : t).ToList();
        var said = names.Count switch
        {
            0 => words["Assistant.Looks.Table.none"],
            1 => names[0],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " " + words["Assistant.Looks.And"] + " " + names[^1],
        };
        return said.Length == 0 ? said : char.ToUpper(said[0], System.Globalization.CultureInfo.CurrentCulture) + said[1..];
    }
}

/// <summary>222 A: one look, its mark, kind, what it was about and what it found.</summary>
public sealed class AssistantLook : ObservableObject
{
    public AssistantLook(AssistantWords words, AssistantLookDto dto)
    {
        (Words, Dto) = (words, dto);
    }

    public AssistantLookDto Dto { get; private set; }
    AssistantWords Words { get; }

    public bool IsGoing => Dto.State == AssistantLookState.Going;
    public bool IsDone => Dto.State == AssistantLookState.Done;
    public bool IsFailed => Dto.State == AssistantLookState.Failed;
    public string Kind => Words["Assistant.Looks.Kind." + Dto.Kind];
    public string About => Dto.Kind switch
    {
        AssistantLookKinds.Query => AssistantLooks.TablesSaid(Words, Dto.Tables),
        AssistantLookKinds.Compare => Dto.Words ?? Words["Assistant.Looks.Compare.Text"],
        AssistantLookKinds.Guide or AssistantLookKinds.Code => Words.Format("Voices.Quote", ("text", Dto.Words ?? "")),
        AssistantLookKinds.Clipper => Words["Assistant.Looks.Clipper.Text"],
        AssistantLookKinds.Zoom => Words.Format("Assistant.Looks.Zoom.Text", ("number", Dto.Words ?? "")),
        _ => Dto.Words ?? "",
    };
    /// <summary>A query of another project names it, as a request names its wiki.</summary>
    public string Other => Dto.Kind == AssistantLookKinds.Query ? Dto.Words ?? "" : "";
    public string Found => Dto.State switch
    {
        AssistantLookState.Going => Words["Assistant.Looks.Going"],
        AssistantLookState.Failed => Words["Assistant.Looks.Failed"],
        _ => Dto.Found is { } n && Counted(Dto.Kind) is { } key ? Words.Plural(key, n) : "",
    };

    static string? Counted(string kind) => kind switch
    {
        AssistantLookKinds.Query => "Assistant.Looks.Rows",
        AssistantLookKinds.Read => "Assistant.Looks.Phrases",
        AssistantLookKinds.Compare => "Assistant.Looks.Matches",
        AssistantLookKinds.Guide => "Assistant.Looks.Sections",
        AssistantLookKinds.Code => "Assistant.Unit.Files",
        AssistantLookKinds.File => "Assistant.Looks.Lines",
        _ => null,
    };

    public void Update(AssistantLookDto dto)
    {
        Dto = dto;
        Raise(string.Empty);
    }
}
