using System.Windows;

namespace CrossVoiceClipper.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        StateChanged += (_, _) =>
        {
            // A maximized WindowChrome window extends past the screen by its resize border.
            Frame.Padding = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            Frame.BorderThickness = WindowState == WindowState.Maximized ? new Thickness(0) : new Thickness(1);
        };
    }

    void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void Maximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
}
