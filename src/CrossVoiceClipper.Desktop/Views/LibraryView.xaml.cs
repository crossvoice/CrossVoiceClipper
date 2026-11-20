using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CrossVoiceClipper.Desktop.Services;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Biblioteca» tab (62 A, 71 A). Its view model does the work; this keeps the chosen clip in sight when
/// it is chosen from outside the list (a filter, a refresh, playing another clip) and remembers where the divider
/// between the table and the editor was left (D113).</summary>
public partial class LibraryView : UserControl
{
    const string EditorWidthKey = "libraryEditorWidth";

    public LibraryView()
    {
        InitializeComponent();
        if (DesktopPreferences.ReadNumber(EditorWidthKey) is { } width && width >= EditorColumn.MinWidth && width < 4000)
            EditorColumn.Width = new GridLength(width);
    }

    void ShowChosen(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox list && list.SelectedItem is { } chosen) list.ScrollIntoView(chosen);
    }

    void SplitMoved(object sender, DragCompletedEventArgs e) =>
        DesktopPreferences.WriteNumber(EditorWidthKey, Math.Round(EditorColumn.ActualWidth));
}
