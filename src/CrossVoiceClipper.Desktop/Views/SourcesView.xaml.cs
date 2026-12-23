using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Fuentes» tab (41 B, 42 C, 43 A): files and folders dropped on it are added, Ctrl+V
/// with a link opens the add dialog on it, the space bar plays the preview and Esc closes it.</summary>
public partial class SourcesView : UserControl
{
    public SourcesView() => InitializeComponent();

    SourcesViewModel? Model => DataContext as SourcesViewModel;

    void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.UnicodeText) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    async void OnDrop(object sender, DragEventArgs e)
    {
        if (Model is not { } model) return;
        e.Handled = true;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length > 0) await model.DropAsync(paths);
        else if (e.Data.GetData(DataFormats.UnicodeText) is string text && LooksLikeLink(text)) await model.AddAsync(text.Trim());
    }

    async void OnKey(object sender, KeyEventArgs e)
    {
        if (Model is not { } model || e.OriginalSource is TextBox) return;
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled = true;
            if (Clipboard.ContainsFileDropList()) await model.DropAsync([.. Clipboard.GetFileDropList().Cast<string>()]);
            else if (Clipboard.ContainsText() && Clipboard.GetText() is var text && LooksLikeLink(text)) await model.AddAsync(text.Trim());
            return;
        }
        if (model.Detail is not { } detail || e.OriginalSource is ComboBox) return;
        if (e.Key == Key.Space)
        {
            detail.PlayCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            model.CloseDetail();
            e.Handled = true;
        }
    }

    static bool LooksLikeLink(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length < 2048 && !trimmed.Contains('\n') && (trimmed.Contains("youtu", StringComparison.OrdinalIgnoreCase)
            || trimmed.Contains("twitch.tv", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("http", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>«DropDownClosed» is not a routed event, so each list subscribes when it loads.</summary>
    void LanguageLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not ComboBox box) return;
        box.DropDownClosed -= LanguageClosed;
        box.DropDownClosed += LanguageClosed;
    }

    /// <summary>A language list commits its choice when it closes, never while keys move through it.</summary>
    void LanguageClosed(object? sender, EventArgs e)
    {
        if (sender is not ComboBox { SelectedItem: LanguageChoice choice } box) return;
        switch (box.DataContext)
        {
            case SourceFileRow file: file.Choose(choice); break;
            case SourceRow row: row.Choose(choice); break;
            case SourceDetailViewModel detail: detail.Choose(choice); break;
        }
    }

    /// <summary>On a closed language list, a key opens it (and types into it) instead of changing the
    /// language at once.</summary>
    void LanguageKey(object sender, KeyEventArgs e)
    {
        if (sender is ComboBox { IsDropDownOpen: false } box && e.Key is not (Key.Tab or Key.Escape or Key.LeftShift or Key.RightShift or Key.LeftCtrl
                or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.System))
        {
            box.IsDropDownOpen = true;
            if (e.Key is Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End or Key.Enter or Key.Space or Key.F4) e.Handled = true;
        }
    }

    /// <summary>M2: a folder's file list scrolls on its own; at its top or its end (or when it has nothing to scroll) the wheel moves the
    /// table instead, as it did before the list had a scroll of its own.</summary>
    void FilesWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ItemsControl list || list.Template?.FindName("FilesScroll", list) is not ScrollViewer inner) return;
        var canScroll = e.Delta > 0 ? inner.VerticalOffset > 0 : inner.VerticalOffset < inner.ScrollableHeight - 0.5;
        if (inner.ScrollableHeight > 0 && canScroll) return;
        e.Handled = true;
        for (var node = VisualTreeHelper.GetParent(list); node is not null; node = VisualTreeHelper.GetParent(node))
            if (node is ScrollViewer outer)
            {
                outer.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = list });
                return;
            }
    }

    void ShowRowMenu(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.ContextMenu is not { } menu) return;
        menu.DataContext = button.DataContext;
        OpenUnder(menu, button);
    }

    /// <summary>D299: a file's «⋯».</summary>
    void ShowFileMenu(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SourceFileRow file } button) OpenUnder(FileMenu(file), button);
    }

    /// <summary>D299: a right click on a file, or on a source, shows its «⋯» where the pointer is.</summary>
    void FileRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: SourceFileRow file } line) return;
        e.Handled = true;
        OpenAt(FileMenu(file), line);
    }

    void SourceRightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Border { DataContext: SourceRow row, Child: Grid cells } line) return;
        if (cells.Children.OfType<StackPanel>().SelectMany(p => p.Children.OfType<Button>()).FirstOrDefault(b => b.ContextMenu is not null) is not { ContextMenu: { } menu }) return;
        e.Handled = true;
        menu.DataContext = row;
        OpenAt(menu, line);
    }

    ContextMenu FileMenu(SourceFileRow file)
    {
        var menu = (ContextMenu)FindResource("FileMenu");
        menu.DataContext = file;
        return menu;
    }

    static void OpenAt(ContextMenu menu, UIElement line)
    {
        menu.CustomPopupPlacementCallback = null;
        menu.PlacementTarget = line;
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    static void OpenUnder(ContextMenu menu, Button button)
    {
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Custom;
        // Right-aligned under the «⋯» button.
        menu.CustomPopupPlacementCallback = (popup, target, _) =>
            [new CustomPopupPlacement(new Point(target.Width - popup.Width, target.Height + 6), PopupPrimaryAxis.Horizontal)];
        menu.IsOpen = true;
    }
}
