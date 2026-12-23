using System.Windows;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;

namespace CrossVoiceClipper.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // The vertical window (D284): the window comes back where it was, or maximized when it does not fit.
        WindowPlacement.Attach(this);
        // S7 (D112 point 11): closing the window with a clip's draft asks first, through «Salir».
        Closing += (_, e) =>
        {
            if (DataContext is not ViewModels.ShellViewModel { HasDraft: true, ExitConfirmed: false } shell) return;
            e.Cancel = true;
            shell.ExitCommand.Execute(null);
        };
        StateChanged += (_, _) =>
        {
            // A maximized WindowChrome window extends past the screen by its resize border.
            Frame.Padding = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            Frame.BorderThickness = WindowState == WindowState.Maximized ? new Thickness(0) : new Thickness(1);
        };
    }

    /// <summary>The shell's steps by its width (242), and M8 (195): the assistant knows how much room there is beside the navigation.</summary>
    void BodyResized(object sender, SizeChangedEventArgs e)
    {
        var width = e.NewSize.Width;
        SidebarColumn.Width = new GridLength(WindowSteps.SidebarWidth(width));
        SidebarFrame.Padding = WindowSteps.SidebarPadding(width);
        Brand.Margin = new Thickness(WindowSteps.IsCompact(width) ? 8 : 6, 0, 0, 22);
        PageArea.Margin = WindowSteps.PageMargin(width);
        FooterTip.Visibility = WindowSteps.ShowsTip(width) ? Visibility.Visible : Visibility.Collapsed;
        if (DataContext is not ViewModels.ShellViewModel shell) return;
        shell.IsCompactNav = WindowSteps.IsCompact(width);
        shell.Assistant.SetRoom(width - WindowSteps.SidebarWidth(width));
    }

    void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void Maximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}
