using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The reports sent from this PC (sheet 104 case 3): only here, with the date, type, area, the beginning of the text
/// and the reference.</summary>
public partial class SentReportsWindow : Window
{
    public SentReportsWindow(IReadOnlyList<SentReportRow> rows)
    {
        InitializeComponent();
        List.ItemsSource = rows;
        ListFrame.Visibility = rows.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        EmptyText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    void CloseClick(object sender, RoutedEventArgs e) => Close();
}
