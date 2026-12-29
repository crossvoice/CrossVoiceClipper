using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Voces» tab (51 A, 52 A). Its view model does the work; this opens a character's «⋯» menu, hands the keys of
/// one card at a time (D224: 1–n answer, Enter confirms, → skips, ← goes back) to the deck shown, and places the characters and the
/// samples (the vertical window, 244 B): side by side while both fit, the characters above in a page taller than wide, or as «Colocación»
/// says.</summary>
public partial class VoicesView : UserControl
{
    const string ListHeightKey = "voicesListHeight";
    /// <summary>The characters' column; the gap; what the samples need beside it: the phrases' 300, the video's least and the panel.</summary>
    const double ListWidth = 330, Gap = 18, PanelNeed = 640, EntryWidth = 230;
    /** The least the characters and the samples are given one above the other; under their sum the page scrolls. */
    const double ListLeast = 150, PanelLeast = 420;

    /// <summary>Whether Voces sets its characters above the samples in a page this wide (the project's page keeps it room for both).</summary>
    public static bool StacksAt(double width) => PanelArrangement.Voices.Place == PanelPlace.Stacked || width < ListWidth + Gap + PanelNeed;

    Size _room;
    double? _listHeight;
    PanelLayout _layout = PanelLayout.Beside;
    double _entryWidth;

    /// <remarks>The page itself can have the keyboard: what had it may be switched off or gone (the switch of the search near the name while
    /// it is saved, its names once changed), and the keyboard then stays here, where the deck's keys work.</remarks>
    public VoicesView()
    {
        InitializeComponent();
        PreviewKeyDown += OnPreviewKeyDown;
        if (DesktopPreferences.ReadNumber(ListHeightKey) is { } height && height >= 100 && height < 8000) _listHeight = height;
        Loaded += (_, _) => { PanelArrangement.Voices.Changed += LayoutPanels; LayoutPanels(); };
        // A character added or removed changes what the list needs above the samples.
        CharacterEntries.ItemContainerGenerator.ItemsChanged += (_, _) => LayoutPanels();
        PendingEntries.ItemContainerGenerator.ItemsChanged += (_, _) => LayoutPanels();
        Unloaded += (_, _) => PanelArrangement.Voices.Changed -= LayoutPanels;
    }

    /// <summary>What the page shows now, for the checks.</summary>
    public PanelLayout Layout => _layout;

    /// <summary>The room the page is given decides, not the size its panels ask for.</summary>
    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Width) && !double.IsInfinity(constraint.Height) && constraint != _room)
        {
            _room = constraint;
            LayoutPanels();
        }
        return base.MeasureOverride(constraint);
    }

    void LayoutPanels()
    {
        var (width, height) = (_room.Width, _room.Height);
        if (width <= 0 || height <= 0) return;
        var arrangement = PanelArrangement.Voices;
        _layout = arrangement.LayoutFor(width, height, width >= ListWidth + Gap + PanelNeed);
        VoicesReady.Visibility = _layout == PanelLayout.Beside ? Visibility.Visible : Visibility.Collapsed;
        var swap = arrangement.SecondFirst;
        var columns = VoicesSplit.ColumnDefinitions;
        var rows = VoicesSplit.RowDefinitions;
        var star = new GridLength(1, GridUnitType.Star);
        var none = new GridLength(0);
        UIElement first = swap ? VoicesPanelBorder : VoicesListPanel, second = swap ? VoicesListPanel : VoicesPanelBorder;
        if (_layout == PanelLayout.Beside)
        {
            columns[0].Width = swap ? star : new GridLength(ListWidth);
            columns[1].Width = new GridLength(Gap);
            columns[2].Width = swap ? new GridLength(ListWidth) : star;
            rows[0].Height = star; rows[1].Height = none; rows[2].Height = none;
            Place(first, 0, 0); Place(second, 0, 2);
            VoicesDivider.Visibility = Visibility.Collapsed;
            VoicesSplit.Height = double.NaN;
            VoicesScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }
        else
        {
            // The characters keep the height they were left at, else what their rows need, at most 45 % of the page; the samples have the rest.
            var perRow = Math.Clamp(Math.Floor((width - 16) / EntryWidth), 1, 4);
            static double Rows(int count, double perRow) => Math.Ceiling(count / perRow);
            // A character's entry has its bar of steps too (D314), and a question's line may take two.
            var needed = 56 + 2 * 28 + 104 * (Rows(CharacterEntries.Items.Count, perRow) + Rows(PendingEntries.Items.Count, perRow)) + 12;
            // A page too low for both scrolls: the characters at what they need up to 300, the samples at the least they are used at.
            var low = height < ListLeast + Gap + PanelLeast;
            var list = low
                ? Math.Clamp(_listHeight ?? Math.Min(needed, 300), ListLeast, 400)
                : Math.Clamp(_listHeight ?? Math.Min(needed, height * 0.45), ListLeast, Math.Max(ListLeast, height - Gap - PanelLeast));
            var samples = low ? new GridLength(PanelLeast) : star;
            columns[0].Width = star; columns[1].Width = none; columns[2].Width = none;
            rows[0].Height = swap ? samples : new GridLength(list);
            rows[1].Height = new GridLength(Gap);
            rows[2].Height = swap ? new GridLength(list) : samples;
            VoicesSplit.Height = low ? list + Gap + PanelLeast : double.NaN;
            VoicesScroll.VerticalScrollBarVisibility = low ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            Place(first, 0, 0); Place(VoicesDivider, 1, 0); Place(second, 2, 0);
            VoicesDivider.Visibility = Visibility.Visible;
        }
        // Above the samples the characters sit side by side, as many as fit, up to four.
        var entry = _layout == PanelLayout.Beside ? 0 : Math.Floor((width - 16 - 4) / Math.Clamp(Math.Floor((width - 16) / EntryWidth), 1, 4));
        if (Math.Abs(entry - _entryWidth) > 0.5)
        {
            _entryWidth = entry;
            foreach (var entries in new[] { CharacterEntries, PendingEntries }) entries.ItemsPanel = EntriesPanel(entry);
        }
    }

    static ItemsPanelTemplate EntriesPanel(double itemWidth)
    {
        if (itemWidth <= 0) return new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
        var wrap = new FrameworkElementFactory(typeof(WrapPanel));
        wrap.SetValue(WrapPanel.ItemWidthProperty, itemWidth);
        return new ItemsPanelTemplate(wrap);
    }

    static void Place(UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
    }

    void DividerMoved(object sender, DragCompletedEventArgs e)
    {
        _listHeight = Math.Round(VoicesSplit.RowDefinitions[PanelArrangement.Voices.SecondFirst ? 2 : 0].ActualHeight);
        DesktopPreferences.WriteNumber(ListHeightKey, _listHeight.Value);
        LayoutPanels();
    }

    /// <summary>Never while a text field, a list, a slider or a button of the search near the name has the keyboard, or with a modifier held.</summary>
    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not VoicesViewModel { Deck: { } deck }) return;
        if (Keyboard.FocusedElement is TextBox or ComboBox or ComboBoxItem or Slider or RangeBase or Button { DataContext: NameSearchPanel or SpokenNameItem }) return;
        if (Keyboard.Modifiers != ModifierKeys.None) return;
        // D314: Enter on «Seguir con X» or «Ir a Extracción» is theirs, not the card's.
        if (e.Key is Key.Enter && Keyboard.FocusedElement is Button { Tag: "Enter" }) return;
        if (deck.HandleKey(e.Key)) e.Handled = true;
    }

    void ShowMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.ContextMenu is not { } menu) return;
        menu.DataContext = button.DataContext;
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Custom;
        // Right-aligned under the «⋯» button.
        menu.CustomPopupPlacementCallback = (popup, target, _) =>
            [new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height + 6), PopupPrimaryAxis.Horizontal)];
        menu.IsOpen = true;
    }
}
