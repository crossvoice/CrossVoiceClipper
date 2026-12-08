using System.ComponentModel;
using System.Windows;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The report form, screen 102 B (D138). It gathers its draft when it opens; closing it with something written asks
/// first (point 8), and it cannot close while a report is being sent.</summary>
public partial class ReportWindow : Window
{
    bool _confirmed;

    public ReportWindow(ShellViewModel shell)
    {
        Model = new ReportViewModel(shell);
        DataContext = Model;
        InitializeComponent();
        Loaded += async (_, _) => await Model.LoadAsync();
    }

    public ReportViewModel Model { get; }

    void CloseClick(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (Model.Sending)
        {
            e.Cancel = true;
            return;
        }
        if (_confirmed || Model.IsSent || !Model.HasText) return;
        var discard = new ConfirmDialog(Loc.Text("Report.Discard.Caption"), Loc.Text("Report.Discard.Question"), Loc.Text("Report.Discard.Consequence"),
            Loc.Text("Report.Discard.Action"), true, () => Task.CompletedTask, Loc.Text("Report.Discard.Keep")) { Owner = this };
        if (discard.ShowDialog() == true) _confirmed = true;
        else e.Cancel = true;
    }

    void NoticeClick(object sender, RoutedEventArgs e) => new ReportNoticeWindow { Owner = this }.ShowDialog();

    async void SentClick(object sender, RoutedEventArgs e)
    {
        var rows = await Model.SentReportsAsync();
        new SentReportsWindow(rows) { Owner = this }.ShowDialog();
    }
}
