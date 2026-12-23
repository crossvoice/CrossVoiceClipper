using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>The vertical window's «Colocación» (D285, 244 B): how a page with two panels places them. By the window,
/// they sit side by side while both keep their minimum and go one above the other in a window taller than wide; I can also choose side
/// by side or one above the other, and which goes first. Each page keeps its choice in this PC's Desktop preferences.</summary>
public enum PanelPlace { Window = 0, Beside = 1, Stacked = 2 }

/// <summary>What a page actually shows, from its choice, its size and whether its two panels fit side by side.</summary>
public enum PanelLayout { Beside, Stacked, OneAtATime }

public sealed class PanelArrangement : ObservableObject
{
    readonly string _key;
    PanelPlace _place;
    bool _secondFirst;

    PanelArrangement(string key, string firstKey, string secondKey)
    {
        _key = key;
        FirstKey = firstKey;
        SecondKey = secondKey;
        _place = DesktopPreferences.ReadNumber(PlaceKey) is double place && Enum.IsDefined(typeof(PanelPlace), (int)place) ? (PanelPlace)(int)place : PanelPlace.Window;
        _secondFirst = DesktopPreferences.ReadNumber(OrderKey) is 1;
    }

    public static PanelArrangement Library { get; } = new("library", "Arrange.Library.ListFirst", "Arrange.Library.ClipFirst");
    public static PanelArrangement Voices { get; } = new("voices", "Arrange.Voices.VoicesFirst", "Arrange.Voices.SamplesFirst");
    public static PanelArrangement Export { get; } = new("export", "Arrange.Export.ChoicesFirst", "Arrange.Export.PageFirst");
    // V3 (246, 243): the other pages with two panels.
    public static PanelArrangement Summary { get; } = new("summary", "Arrange.Summary.ProjectFirst", "Arrange.Summary.DetailsFirst");
    public static PanelArrangement Sources { get; } = new("sources", "Arrange.Sources.ListFirst", "Arrange.Sources.FileFirst");
    public static PanelArrangement Extraction { get; } = new("extraction", "Arrange.Extraction.SourcesFirst", "Arrange.Extraction.StartFirst");
    public static PanelArrangement Composer { get; } = new("composer", "Arrange.Composer.ProposalsFirst", "Arrange.Composer.InventoryFirst");
    public static PanelArrangement Categories { get; } = new("categories", "Arrange.Categories.TemplatesFirst", "Arrange.Categories.CategoryFirst");

    string PlaceKey => $"arrange.{_key}";
    string OrderKey => $"arrange.{_key}.order";

    /// <summary>Catalog keys of «La lista primero» and «El clip primero», and the like.</summary>
    public string FirstKey { get; }
    public string SecondKey { get; }

    public PanelPlace Place
    {
        get => _place;
        set
        {
            if (!Set(ref _place, value)) return;
            DesktopPreferences.WriteNumber(PlaceKey, (int)value);
            Changed?.Invoke();
        }
    }

    /// <summary>The second panel (the clip, the samples, the Overlay page) goes first: above, or on the left.</summary>
    public bool SecondFirst
    {
        get => _secondFirst;
        set
        {
            if (!Set(ref _secondFirst, value)) return;
            DesktopPreferences.WriteNumber(OrderKey, value ? 1 : 0);
            Changed?.Invoke();
        }
    }

    public event Action? Changed;

    /// <summary>The layout for a page of this size: side by side when chosen or by the window when both fit; one above the other when
    /// chosen, when side by side does not fit, or by the window in a page taller than wide; else, where the page allows it (the
    /// Library), one at a time.</summary>
    public PanelLayout LayoutFor(double width, double height, bool fitsBeside, bool canTakeTurns = false) => _place switch
    {
        PanelPlace.Beside when fitsBeside => PanelLayout.Beside,
        PanelPlace.Beside or PanelPlace.Stacked => PanelLayout.Stacked,
        _ when fitsBeside => PanelLayout.Beside,
        _ when height >= width || !canTakeTurns => PanelLayout.Stacked,
        _ => PanelLayout.OneAtATime,
    };

    public static string PlaceText(PanelPlace place) => Loc.Text("Arrange." + place);
}
