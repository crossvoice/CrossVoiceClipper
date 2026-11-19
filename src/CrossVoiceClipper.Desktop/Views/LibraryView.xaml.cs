using System.Windows.Controls;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Biblioteca» tab (62 A). Its view model does the work; this only keeps the chosen clip in
/// sight when it is chosen from outside the list (a filter, a refresh, playing another clip).</summary>
public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

    void ShowChosen(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox list && list.SelectedItem is { } chosen) list.ScrollIntoView(chosen);
    }
}
