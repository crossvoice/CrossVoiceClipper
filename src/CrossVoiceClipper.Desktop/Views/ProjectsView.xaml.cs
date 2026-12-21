using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

public partial class ProjectsView : UserControl
{
    public ProjectsView() => InitializeComponent();

    /// <summary>D153: one click on a row opens its project (a project that cannot be read does not open). A click on one of the row's
    /// own buttons (a broken project's folder or delete, M2's bin and «⋯») is left to that button.</summary>
    void RowClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && FindButton(source) is not null) return;
        if (DataContext is ProjectsViewModel model && sender is ListBoxItem { DataContext: ProjectItem { IsProblem: false } item })
            model.OpenCommand.Execute(item);
    }

    static ButtonBase? FindButton(DependencyObject? node)
    {
        while (node is not null and not ListBoxItem)
        {
            if (node is ButtonBase button) return button;
            node = node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        }
        return null;
    }

    /// <summary>M2 (179 A): «⋯» shows the project's actions right-aligned under it, without opening the project.</summary>
    void ShowRowMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ProjectItem item } button) return;
        var menu = Menu(item);
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Custom;
        menu.CustomPopupPlacementCallback = (popup, target, _) =>
            [new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height + 6), PopupPrimaryAxis.Horizontal)];
        menu.IsOpen = true;
    }

    /// <summary>M2 (179 B): a right click on a row shows the same actions where the pointer is (the row is chosen first).</summary>
    void RowRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ListBoxItem { DataContext: ProjectItem item } row) return;
        e.Handled = true;
        var menu = Menu(item);
        menu.PlacementTarget = row;
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    /// <summary>The context menu key, or Shift+F10, shows the chosen row's actions under it.</summary>
    void ListKey(object sender, KeyEventArgs e)
    {
        var menuKey = e.Key == Key.Apps || e.SystemKey == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift;
        if (!menuKey || sender is not ListBox { SelectedItem: ProjectItem item } list) return;
        if (list.ItemContainerGenerator.ContainerFromItem(item) is not ListBoxItem row) return;
        e.Handled = true;
        var menu = Menu(item);
        menu.PlacementTarget = row;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    ContextMenu Menu(ProjectItem item)
    {
        var menu = (ContextMenu)FindResource("ProjectMenu");
        menu.DataContext = item;
        // The menu's items reach the page's commands through its Tag (a context menu is not in the page's tree).
        menu.Tag = DataContext;
        return menu;
    }
}
