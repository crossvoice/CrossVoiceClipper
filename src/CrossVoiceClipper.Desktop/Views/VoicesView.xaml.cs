using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Voces» tab (51 A, 52 A). Its view model does the work; this opens a character's «⋯» menu and hands the keys of
/// one card at a time (D224: 1–n answer, Enter confirms, → skips, ← goes back) to the deck shown.</summary>
public partial class VoicesView : UserControl
{
    public VoicesView()
    {
        InitializeComponent();
        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>Never while a text field, a list or a slider has the keyboard, or with a modifier held.</summary>
    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not VoicesViewModel { Deck: { } deck }) return;
        if (Keyboard.FocusedElement is TextBox or ComboBox or ComboBoxItem or Slider or RangeBase) return;
        if (Keyboard.Modifiers != ModifierKeys.None) return;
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
