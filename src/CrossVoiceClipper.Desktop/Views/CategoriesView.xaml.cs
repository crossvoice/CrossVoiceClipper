using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace CrossVoiceClipper.Desktop.Views;

public partial class CategoriesView : UserControl
{
    public CategoriesView() => InitializeComponent();

    /// <summary>V3 (243): «Colocación» of the templates and the category.</summary>
    void ShowArrange(object sender, RoutedEventArgs e) => Ui.ArrangeMenu.Show(ArrangeButton, ViewModels.PanelArrangement.Categories);

    /// <summary>The editor takes the height the chips leave, so a tall window shows it whole; a
    /// short one scrolls the page instead of squeezing the editor.</summary>
    void FitEditor(object sender, SizeChangedEventArgs e) =>
        EditorPanel.MinHeight = Math.Max(0, PageScroll.ActualHeight - TemplatePanel.ActualHeight - EditorPanel.Margin.Top);

    /// <summary>The wheel scrolls the page, unless what is under the pointer can still scroll that
    /// way itself (the chips, the suggestions, a long text). Text boxes and lists that cannot no
    /// longer swallow it (review of D72–D74, finding 10).</summary>
    void PageWheel(object sender, MouseWheelEventArgs e)
    {
        var node = e.OriginalSource as DependencyObject;
        for (; node is not null && node != PageScroll; node = ParentOf(node))
        {
            if (node is ScrollViewer inner && inner.ScrollableHeight > 0
                && (e.Delta > 0 ? inner.VerticalOffset > 0 : inner.VerticalOffset < inner.ScrollableHeight))
                return;
        }
        // Outside the page's own tree (an open dropdown is a popup), the wheel stays where it is
        // (validation of the review fixes, N3).
        if (node != PageScroll) return;
        e.Handled = true;
        // As a ScrollViewer does: three lines of 16 pixels per notch.
        PageScroll.ScrollToVerticalOffset(PageScroll.VerticalOffset - e.Delta * 0.4);
    }

    static DependencyObject? ParentOf(DependencyObject node) =>
        node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);

    void ShowMenu(object sender, RoutedEventArgs e)
    {
        var menu = More.ContextMenu!;
        menu.DataContext = DataContext;
        menu.PlacementTarget = More;
        menu.Placement = PlacementMode.Custom;
        // Right-aligned under the «⋯» button, as the project menu.
        menu.CustomPopupPlacementCallback = (popup, target, _) =>
            [new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height + 6), PopupPrimaryAxis.Horizontal)];
        menu.IsOpen = true;
    }
}
