using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Biblioteca» tab (62 A, 71 A). Its view model does the work; this keeps the chosen clip in sight when
/// it is chosen from outside the list (a filter, a refresh, playing another clip) or the list is ordered again (227 A), and remembers where the divider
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

    /// <summary>227 A: after a header orders the table, the chosen clip is brought into sight in its new place.</summary>
    void Reordered(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
        {
            if (ClipList.SelectedItem is { } chosen) ClipList.ScrollIntoView(chosen);
        });

    /// <summary>D254: another clip opens at its top, wherever the last one was left on the way to its decision.</summary>
    void ShowAnotherClip(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is ScrollViewer editor && (e.OldValue as ClipDetail)?.Id != (e.NewValue as ClipDetail)?.Id) editor.ScrollToTop();
    }

    /// <summary>D254: the decision is inside the editor's scroll, so a failure that appears there is brought into view with its
    /// «Reintentar» and «Descartar los cambios».</summary>
    void ShowFailure(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is FrameworkElement failure && e.NewValue is true)
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, (Action)failure.BringIntoView);
    }

    void SplitMoved(object sender, DragCompletedEventArgs e) =>
        DesktopPreferences.WriteNumber(EditorWidthKey, Math.Round(EditorColumn.ActualWidth));
}
