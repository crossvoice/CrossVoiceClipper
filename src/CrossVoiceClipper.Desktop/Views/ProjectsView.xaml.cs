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
    /// own buttons (a broken project's folder or delete) is left to that button.</summary>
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
}
