using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace CrossVoiceClipper.Desktop.Views;

public partial class ProjectView : UserControl
{
    public ProjectView()
    {
        InitializeComponent();
        Focusable = true;
        Loaded += (_, _) => Focus();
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
