using System.Windows;
using System.Windows.Input;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Clipper's notice about reports (sheet 104 case 7), opened from «Aviso de privacidad».</summary>
public partial class ReportNoticeWindow : Window
{
    public ReportNoticeWindow() => InitializeComponent();

    void Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    void CloseClick(object sender, RoutedEventArgs e) => Close();
}
