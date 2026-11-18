using System.Windows.Controls;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

public partial class ProjectsView : UserControl
{
    public ProjectsView() => InitializeComponent();

    void RowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ProjectsViewModel model && sender is ListBoxItem { DataContext: ProjectItem item })
            model.OpenCommand.Execute(item);
    }
}
