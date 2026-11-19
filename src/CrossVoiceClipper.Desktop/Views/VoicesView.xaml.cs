using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Voces» tab (51 A, 52 A). Its view model does the work; this only opens a character's
/// «⋯» menu.</summary>
public partial class VoicesView : UserControl
{
    public VoicesView() => InitializeComponent();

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
