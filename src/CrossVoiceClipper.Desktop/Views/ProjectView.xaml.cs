using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using PanelArrangementOf = CrossVoiceClipper.Desktop.ViewModels.PanelArrangement;

namespace CrossVoiceClipper.Desktop.Views;

public partial class ProjectView : UserControl
{
    public ProjectView()
    {
        InitializeComponent();
        Focusable = true;
        Loaded += (_, _) => Focus();
        // A tab chosen elsewhere (the assistant, «Ver en la Biblioteca») may be one in «Más».
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is ViewModels.ProjectViewModel old)
            {
                old.PropertyChanged -= TabChanged;
                old.Sources.PropertyChanged -= PanelsChanged;
                old.Extraction.PropertyChanged -= PanelsChanged;
            }
            if (e.NewValue is ViewModels.ProjectViewModel model)
            {
                model.PropertyChanged += TabChanged;
                // «Colocación» comes and goes with a file opened in Fuentes and with Extracción starting.
                model.Sources.PropertyChanged += PanelsChanged;
                model.Extraction.PropertyChanged += PanelsChanged;
            }
        };
        // F2 renames, as in the «⋯» menu.
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.F2 && DataContext is ViewModels.ProjectViewModel model)
            {
                model.RenameCommand.Execute(null);
                e.Handled = true;
            }
        };
    }

    // ------------------------------------------------------------------ the vertical window (242)

    /// <summary>Under this width the cover is smaller and the tabs closer together.</summary>
    const double NarrowPage = 1000;
    /// <summary>What the project's name and its line keep beside the cover before the buttons go under them.</summary>
    const double IdentityMinimum = 320;

    void HeaderResized(object sender, SizeChangedEventArgs e)
    {
        var width = Hero.ActualWidth - Hero.Padding.Left - Hero.Padding.Right - Hero.BorderThickness.Left - Hero.BorderThickness.Right;
        if (width <= 0) return;
        var cover = width < NarrowPage ? 64 : 96;
        if (HeroCover.Size != cover) HeroCover.Size = cover;
        HeaderActions.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var inline = width - cover - 18 - HeaderActions.DesiredSize.Width - 12 >= IdentityMinimum;
        Grid.SetRow(HeaderActions, inline ? 0 : 1);
        Grid.SetColumn(HeaderActions, inline ? 2 : 0);
        Grid.SetColumnSpan(HeaderActions, inline ? 1 : 3);
        HeaderActions.HorizontalAlignment = inline ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        HeaderActions.Margin = new Thickness(0, inline ? 0 : 12, 0, 0);
    }

    void TabsResized(object sender, SizeChangedEventArgs e) => LayoutTabs();

    /// <summary>The least height a page is used at under the tabs; in a lower window the project's page scrolls as a whole, its header going up
    /// out of sight. The Library's filters take two rows in a narrow page; Voces one above the other has its characters and their samples.</summary>
    const double PageLeast = 380, NarrowLibraryLeast = 480, StackedVoicesLeast = 600;

    double LeastHeight(double width) => DataContext switch
    {
        ViewModels.ProjectViewModel { IsLibraryTab: true } when width < NarrowPage => NarrowLibraryLeast,
        ViewModels.ProjectViewModel { IsVoicesTab: true } when VoicesView.StacksAt(width) => StackedVoicesLeast,
        _ => PageLeast,
    };

    protected override Size MeasureOverride(Size constraint)
    {
        if (!double.IsInfinity(constraint.Height) && !double.IsInfinity(constraint.Width))
        {
            var header = 0.0;
            foreach (var part in new FrameworkElement[] { BackButton, Hero, TabsFrame })
            {
                part.Measure(new Size(constraint.Width, double.PositiveInfinity));
                header += part.DesiredSize.Height;
            }
            var least = LeastHeight(constraint.Width);
            var low = constraint.Height - header < least;
            var height = low ? Math.Ceiling(header + least) : double.NaN;
            if (!height.Equals(ProjectGrid.Height)) ProjectGrid.Height = height;
            var bar = low ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            if (ProjectScroll.VerticalScrollBarVisibility != bar) ProjectScroll.VerticalScrollBarVisibility = bar;
        }
        return base.MeasureOverride(constraint);
    }

    /// <summary>True when the project's page scrolls as a whole (the checks of the vertical window read it).</summary>
    public bool ScrollsAsAWhole => ProjectScroll.VerticalScrollBarVisibility == ScrollBarVisibility.Auto;

    PanelArrangementOf? _shownArrangement;

    /// <summary>Extracción raises all its properties at each update: the tabs are laid out again only when «Colocación» comes or goes.</summary>
    void PanelsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is null or "" or "HasDetail" or "IsStopped" && Arrangement() != _shownArrangement) LayoutTabs();
    }

    void TabChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName?.EndsWith("Tab", StringComparison.Ordinal) != true) return;
        LayoutTabs();
        InvalidateMeasure();
    }

    /// <summary>The tabs that fit, in their order; the rest in «Más», which shows the chosen tab's name when it is one of them.</summary>
    void LayoutTabs()
    {
        var available = TabsFrame.ActualWidth;
        if (available <= 0) return;
        // 244 B: «Colocación» at the row's right end, on the pages with two panels; only its icon in a narrow page.
        var arrangement = Arrangement();
        _shownArrangement = arrangement;
        ArrangeButton.Visibility = arrangement is null ? Visibility.Collapsed : Visibility.Visible;
        ArrangeText.Visibility = available < NarrowPage ? Visibility.Collapsed : Visibility.Visible;
        if (arrangement is not null)
        {
            Remeasure(ArrangeButton);
            available -= ArrangeButton.DesiredSize.Width;
        }
        var tabs = Tabs.Children.OfType<RadioButton>().ToList();
        var padding = available < NarrowPage ? new Thickness(11, 11, 11, 11) : new Thickness(16, 11, 16, 11);
        foreach (var tab in tabs)
        {
            tab.Padding = padding;
            tab.Visibility = Visibility.Visible;
            Remeasure(tab);
        }
        if (tabs.Sum(t => t.DesiredSize.Width) <= available)
        {
            MoreTabs.Visibility = Visibility.Collapsed;
            return;
        }
        var chosen = tabs.FirstOrDefault(t => t.IsChecked == true);
        MoreTabs.Padding = padding;
        MoreTabs.Visibility = Visibility.Visible;
        // «Más» says the chosen tab's name when it holds it: room is kept for the longer of the two.
        var reserve = 0.0;
        foreach (var text in new[] { MoreText(null), MoreText(chosen) })
        {
            MoreTabs.Content = text;
            Remeasure(MoreTabs);
            reserve = Math.Max(reserve, MoreTabs.DesiredSize.Width);
        }
        var used = 0.0;
        var shown = 0;
        foreach (var tab in tabs)
        {
            if (used + tab.DesiredSize.Width + reserve > available) break;
            used += tab.DesiredSize.Width;
            shown++;
        }
        for (var i = 0; i < tabs.Count; i++) tabs[i].Visibility = i < shown ? Visibility.Visible : Visibility.Collapsed;
        var hidden = chosen is not null && tabs.IndexOf(chosen) >= shown;
        MoreTabs.Content = MoreText(hidden ? chosen : null);
        MoreTabs.IsChecked = hidden;
    }

    /// <summary>A measure that does not answer with the size kept from before the padding or the text changed.</summary>
    static void Remeasure(FrameworkElement element)
    {
        element.ApplyTemplate();
        foreach (var inner in Descendants(element)) inner.InvalidateMeasure();
        element.InvalidateMeasure();
        element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
    }

    static IEnumerable<UIElement> Descendants(DependencyObject root)
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            if (System.Windows.Media.VisualTreeHelper.GetChild(root, i) is UIElement child)
            {
                yield return child;
                foreach (var inner in Descendants(child)) yield return inner;
            }
    }

    static string MoreText(RadioButton? chosen) => (chosen?.Content as string ?? Loc.Text("Project.Tab.More")) + " ▾";

    void ShowMoreTabs(object sender, RoutedEventArgs e)
    {
        var tabs = Tabs.Children.OfType<RadioButton>().ToList();
        MoreTabs.IsChecked = tabs.Any(t => t.IsChecked == true && t.Visibility != Visibility.Visible);
        var menu = MoreTabs.ContextMenu!;
        menu.Items.Clear();
        foreach (var tab in tabs.Where(t => t.Visibility != Visibility.Visible))
        {
            var badge = TabBadge.GetText(tab);
            var item = new MenuItem
            {
                Header = string.IsNullOrEmpty(badge) ? tab.Content : $"{tab.Content} · {badge}",
                IsCheckable = false,
                FontWeight = tab.IsChecked == true ? FontWeights.SemiBold : FontWeights.Normal,
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(item, "More" + System.Windows.Automation.AutomationProperties.GetAutomationId(tab));
            var target = tab;
            item.Click += (_, _) => target.IsChecked = true;
            menu.Items.Add(item);
        }
        menu.PlacementTarget = MoreTabs;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    /// <summary>The arrangement of the tab shown, when it has two panels.</summary>
    /// <summary>The «Colocación» of the tab shown, when it has two panels now: Fuentes only with a file open, Extracción only before it
    /// starts.</summary>
    PanelArrangementOf? Arrangement() => DataContext switch
    {
        ViewModels.ProjectViewModel { IsLibraryTab: true } => ViewModels.PanelArrangement.Library,
        ViewModels.ProjectViewModel { IsVoicesTab: true } => ViewModels.PanelArrangement.Voices,
        ViewModels.ProjectViewModel { IsExportTab: true } => ViewModels.PanelArrangement.Export,
        ViewModels.ProjectViewModel { IsSummaryTab: true } => ViewModels.PanelArrangement.Summary,
        ViewModels.ProjectViewModel { IsSourcesTab: true, Sources.HasDetail: true } => ViewModels.PanelArrangement.Sources,
        ViewModels.ProjectViewModel { IsExtractionTab: true, Extraction.IsStopped: true } => ViewModels.PanelArrangement.Extraction,
        ViewModels.ProjectViewModel { IsComposerTab: true } => ViewModels.PanelArrangement.Composer,
        _ => null,
    };

    void ShowArrange(object sender, RoutedEventArgs e)
    {
        if (Arrangement() is { } arrangement) ArrangeMenu.Show(ArrangeButton, arrangement, InvalidateMeasure);
    }

    void ShowMenu(object sender, RoutedEventArgs e)
    {
        var menu = More.ContextMenu!;
        menu.DataContext = DataContext;
        menu.PlacementTarget = More;
        menu.Placement = PlacementMode.Custom;
        // Right-aligned under the «⋯» button.
        menu.CustomPopupPlacementCallback = (popup, target, _) =>
            [new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height + 6), PopupPrimaryAxis.Horizontal)];
        menu.IsOpen = true;
    }
}
