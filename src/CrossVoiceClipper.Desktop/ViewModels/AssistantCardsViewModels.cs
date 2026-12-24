using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>What a card lists to hear: a clip (203 A) or a phrase of the Compositor's (257 A), with its mark and its ▶. One thing plays at a time in the whole conversation.</summary>
public abstract class AssistantHeard(AssistantViewModel owner, AssistantCard card, bool alone, bool marked = true) : ObservableObject
{
    bool _marked = marked;
    ICommand? _play;

    protected AssistantCard Card => card;
    public abstract string Id { get; }
    public Guid? Project => card.Dto.ProjectId;
    public bool HasMark => !alone;

    public bool IsMarked
    {
        get => _marked;
        set { if (Set(ref _marked, value)) card.OnMarks(); }
    }

    public bool IsPlaying => owner.IsPlaying(this);
    public Geometry PlayIcon => IsPlaying ? Icons.Stop : Icons.Play;
    public string PlayTooltip => card.Words[IsPlaying ? "Voices.Stop" : "Assistant.Card.Clips.Play"];
    public ICommand PlayCommand => _play ??= new RelayCommand(() => owner.Toggle(this));

    public void RefreshPlaying()
    {
        Raise(nameof(IsPlaying));
        Raise(nameof(PlayIcon));
        Raise(nameof(PlayTooltip));
    }
}

/// <summary>A clip on a card, with its mark and its ▶ (203 A). 258: on a card that deletes them, its state too.</summary>
public sealed class AssistantClip(AssistantViewModel owner, AssistantCard card, AssistantClipDto dto, bool alone) : AssistantHeard(owner, card, alone)
{
    public override string Id => dto.Id;
    public long DurationMs => dto.DurationMs;
    public string Text { get; } = dto.Text.Length > 0 ? card.Words.Format("Voices.Quote", ("text", dto.Text)) : dto.CategoryName ?? "";
    public string Under { get; } = dto.State is { } state ? string.Join(" · ", new[] { dto.VoiceName, dto.CategoryName, card.Words["Clips.State." + state] }.Where(n => !string.IsNullOrEmpty(n)))
        : dto.Translation ?? string.Join(" · ", new[] { dto.VoiceName, dto.CategoryName }.Where(n => !string.IsNullOrEmpty(n)));
    public string Length { get; } = card.Words.Seconds(dto.DurationMs);
}

/// <summary>257 A: a phrase of the Compositor's on a card: what it says, how many pieces it has and the review's mark. One the review did not find good enough comes without its mark, unless it is
/// the only one, which has no mark to put.</summary>
public sealed class AssistantPhrase(AssistantViewModel owner, AssistantCard card, AssistantPhraseDto dto, string? voice, bool alone) : AssistantHeard(owner, card, alone, alone || !dto.LowScore)
{
    public override string Id => dto.Id;
    public ComposerMontageRequest Montage { get; } = new(dto.VoiceId, dto.Pieces, ComposedOrigin.Request, null);
    public string Text { get; } = card.Words.Format("Voices.Quote", ("text", dto.Text));
    public string Under { get; } = (voice is null ? "" : voice + " · ") + card.Words.Plural("Assistant.Card.Phrases.Pieces", dto.Pieces.Count);
    public string Score { get; } = dto.Score is { } score ? card.Words.Whole(score) + "/" + card.Words.Whole(10) : "";
    /// <summary>Why the review gave it that mark, when it is pointed at.</summary>
    public string? Review => dto.Review;
}

/// <summary>258: a row of a card: its name and what it says, one under another; with ✓ what Clipper looked at and is right.</summary>
public sealed class AssistantRow(AssistantWords words, AssistantRowDto dto)
{
    public string Id => dto.Name.Key;
    public string Name { get; } = words.Plain(dto.Name);
    public IReadOnlyList<IReadOnlyList<TextPiece>> Values { get; } = [.. dto.Values.Select(words.Say)];
    public bool IsChecked => dto.Checked;
}

/// <summary>256 C: a category's text on a card, in boxes to correct by hand before it is saved, with what it says now under it.</summary>
public sealed class AssistantWordsBox : ObservableObject
{
    readonly AssistantCard _card;
    readonly CategoryTextDto? _now;
    string _definition, _examples, _exclude;
    bool _open;

    public AssistantWordsBox(AssistantCard card, AssistantWordsDto dto)
    {
        (_card, _now) = (card, dto.Now);
        (_definition, _examples, _exclude) = (dto.Text.Definition, string.Join(Environment.NewLine, dto.Text.Examples), dto.Text.Exclude);
        ShowNowCommand = new RelayCommand(() => IsNowOpen = !IsNowOpen);
    }

    public AssistantWords Words => _card.Words;
    public string Definition { get => _definition; set => Write(ref _definition, value, nameof(Definition)); }
    /// <summary>One in each line.</summary>
    public string Examples { get => _examples; set => Write(ref _examples, value, nameof(Examples)); }
    public string Exclude { get => _exclude; set => Write(ref _exclude, value, nameof(Exclude)); }

    void Write(ref string field, string value, string name)
    {
        if (field == value) return;
        field = value;
        Raise(name);
        Raise(nameof(IsEmpty));
        _card.OnMarks();
    }

    /// <summary>Without what goes in there is nothing to save.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(_definition);

    public CategoryTextDto Text => new(_definition.Trim(), [.. _examples.Split('\n').Select(e => e.Trim()).Where(e => e.Length > 0)], _exclude.Trim());

    public bool HasNow => _now is not null;
    public ICommand ShowNowCommand { get; }
    public bool IsNowOpen
    {
        get => _open;
        set { if (Set(ref _open, value)) Raise(nameof(NowIcon)); }
    }
    public Geometry NowIcon => _open ? Icons.ChevronDown : Icons.ChevronRight;
    public string NowDefinition => _now is { Definition.Length: > 0 } now ? now.Definition : "—";
    public string NowExamples => string.Join(Environment.NewLine, _now?.Examples.Select(e => "• " + e) ?? []);
    public string NowExclude => _now?.Exclude ?? "";
}

/// <summary>259 A: the files of Clipper's own code an answer about how it works comes from, each opening on GitHub at the lines read.</summary>
public sealed class AssistantCode(AssistantViewModel owner, AssistantWords words, AssistantCodeDto dto)
{
    public string Title { get; } = words.Format("Assistant.Code.From", ("version", dto.Version));
    public IReadOnlyList<AssistantCodeFile> Files { get; } = [.. dto.Files.Select(f => new AssistantCodeFile(owner, words, f))];
}

public sealed class AssistantCodeFile(AssistantViewModel owner, AssistantWords words, AssistantCodeFileDto dto)
{
    public string Name => dto.Name;
    public string Folder => dto.Folder;
    /// <summary>A build that does not know what it was made from has no page to open.</summary>
    public bool CanOpen { get; } = dto.Address?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;
    public string Tip { get; } = words.Format("Assistant.Code.Open", ("from", words.Whole(dto.FromLine)), ("to", words.Whole(dto.ToLine)));
    public ICommand OpenCommand { get; } = new RelayCommand(() => owner.OpenPage(dto.Address));
}

/// <summary>M9.2: my browser with the search written, where nothing was found: Clipper never reads a search engine.</summary>
public sealed class AssistantSearch(AssistantViewModel owner, AssistantWords words, string search)
{
    public string Text => words["Assistant.Web.Button.Browser"];
    public string Address => search;
    public ICommand SearchCommand { get; } = new RelayCommand(() => owner.OpenPage(search));
}

/// <summary>M9.6: what a card that takes files out of the project, or deletes clips, says of the ones left marked: the Engine's words for all of them, with the totals of these.</summary>
static class AssistantTotals
{
    const string Remove = "Assistant.Do.FilesRemove.", Delete = "Assistant.Do.ClipsDelete.";

    /// <summary>The same for the card that deletes clips: how many, how much their audio takes up and how many are exported.</summary>
    public static AssistantStepDto Of(AssistantStepDto step, IReadOnlySet<string> marked)
    {
        if (step.Clips is not { Count: > 0 } clips || clips.Any(c => c.Bytes is null)) return step;
        var left = clips.Where(c => marked.Contains(c.Id)).ToList();
        if (left.Count == clips.Count || left.Count == 0) return step;
        var exported = left.Count(c => c.Exported);
        var size = left.Sum(c => c.Bytes!.Value).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return step with
        {
            Title = step.Title with { Count = left.Count },
            Details = [.. step.Details.Where(d => d.Key != Delete + "Exported" || exported > 0).Select(d => d.Key switch
            {
                Delete + "Exported" => d with { Count = exported },
                Delete + "Recycled" or Delete + "Forever" when d.Values?.GetValueOrDefault("size") is { } was => d with { Values = new Dictionary<string, AssistantValueDto>(d.Values) { ["size"] = was with { Text = size } } },
                _ => d,
            })],
        };
    }

    static bool Stays(AssistantFileDto file, IReadOnlySet<string> going) => file.Note.Key == Remove + "Leaves" && !going.Contains(file.Note.Values?.GetValueOrDefault("name")?.Text ?? "");

    /// <summary>The step with the title, the details and the files' notes of <paramref name="marked"/>; as it is with all of them, none, or files that take nothing with them.</summary>
    public static AssistantStepDto Of(AssistantStepDto step, IReadOnlySet<Guid> marked)
    {
        if (step.Files is not { Count: > 0 } files || files.Any(f => f.Takes is null)) return step;
        var left = files.Where(f => marked.Contains(f.Id)).ToList();
        if (left.Count == files.Count || left.Count == 0) return step;
        // A copy that was going too and is not marked any more stays.
        var going = left.Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
        var alone = left.Count(f => f.Note.Key == Remove + "None" || f.Note.Key == Remove + "Leaves" && !Stays(f, going));
        var unknown = left.Count(f => f.Note.Key == Remove + "Unknown");
        var samples = left.Sum(f => f.Takes!.Samples);
        var details = new List<AssistantTextDto>();
        foreach (var detail in step.Details)
        {
            switch (detail.Key)
            {
                case "Assistant.Do.SourceDelete.Holds" when detail.Values is { } values:
                    var now = values.ToDictionary(v => v.Key, v => v.Value);
                    void Put(string name, int count) { if (now.TryGetValue(name, out var value)) now[name] = value with { Text = count.ToString(System.Globalization.CultureInfo.InvariantCulture) }; }
                    Put("files", left.Count);
                    Put("phrases", left.Sum(f => f.Takes!.Phrases));
                    Put("clips", left.Sum(f => f.Takes!.Clips));
                    Put("published", left.Sum(f => f.Takes!.Published));
                    details.Add(detail with { Values = now });
                    break;
                case Remove + "Samples": if (samples > 0) details.Add(detail with { Count = samples }); break;
                case Remove + "Alone": if (alone > 0) details.Add(detail with { Count = alone }); break;
                case Remove + "NotKnown": if (unknown > 0) details.Add(detail with { Count = unknown }); break;
                // A line with pieces of two files counts once: of fewer files, only how many at most is known.
                case Remove + "Composed": details.Add(detail with { Key = Remove + "ComposedAtMost" }); break;
                default: details.Add(detail); break;
            }
        }
        return step with
        {
            Title = step.Title with { Count = left.Count }, Details = details,
            Files = [.. files.Select(f => Stays(f, going) ? f with { Note = f.Note with { Key = Remove + "Stays" } } : f)],
        };
    }
}
