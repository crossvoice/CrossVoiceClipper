using System.Windows.Controls;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

public partial class FirstStartView : UserControl
{
    public FirstStartView() => InitializeComponent();

    // Once the user types a path, the default folder no longer follows the language.
    void PathTyped(object sender, TextCompositionEventArgs e) => (DataContext as FirstStartViewModel)?.MarkEdited();
}
