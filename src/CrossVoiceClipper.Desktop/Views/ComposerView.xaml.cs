using System.Windows.Controls;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Compositor» tab (157 C, 158 A). Its view model does the work.</summary>
public partial class ComposerView : UserControl
{
    public ComposerView() => InitializeComponent();

    /// <summary>D233 (169 A): the editor keeps where the caret is in the line, so + of the inventory inserts there.</summary>
    void LineSelectionChanged(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is TextBox { DataContext: ViewModels.ComposerEditor editor } box && box.IsKeyboardFocused) editor.Caret = box.CaretIndex;
    }

    /// <summary>D229: the live console keeps its newest line in sight while the user is at its end; scrolled up, it stays where it is.</summary>
    void LiveScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (sender is not ScrollViewer viewer) return;
        if (e.ExtentHeightChange == 0)
        {
            viewer.Tag = viewer.VerticalOffset + viewer.ViewportHeight >= viewer.ExtentHeight - 24;
            return;
        }
        if (viewer.Tag is not false) viewer.ScrollToEnd();
    }
}
