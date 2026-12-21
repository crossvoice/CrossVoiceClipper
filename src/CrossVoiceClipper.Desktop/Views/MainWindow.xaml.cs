using System.Windows;

namespace CrossVoiceClipper.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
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

    /// <summary>M8 (195): the assistant knows how much room there is beside the navigation.</summary>
    void BodyResized(object sender, SizeChangedEventArgs e) => (DataContext as ViewModels.ShellViewModel)?.Assistant.SetRoom(e.NewSize.Width - 180);

    void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void Maximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}
