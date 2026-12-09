using System.Windows;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Informar en GitHub», screen 121 B (D199). It gathers the diagnostics when it opens. «Copiar» puts the text on the clipboard;
/// «Copiar y abrir GitHub» also opens a new issue in the browser and closes the window. When the clipboard fails, the text stays to be
/// selected and GitHub is not opened (sheet 122 case 4).</summary>
public partial class ReportWindow : Window
{
    readonly ShellViewModel _shell;

    public ReportWindow(ShellViewModel shell)
    {
        _shell = shell;
        Model = new ReportViewModel(shell);
        DataContext = Model;
        InitializeComponent();
        Loaded += async (_, _) => await Model.LoadAsync();
    }

    public ReportViewModel Model { get; }

    void CloseClick(object sender, RoutedEventArgs e) => Close();

    async void ReloadClick(object sender, RoutedEventArgs e) => await Model.LoadAsync();

    async void CopyClick(object sender, RoutedEventArgs e)
    {
        if (!Copy()) return;
        // «Copiado» for two seconds (sheet 122 case 3).
        CopyLabel.Text = Loc.Text("Report.Copied");
        await Task.Delay(2000);
        CopyLabel.Text = Loc.Text("Report.Copy");
    }

    void CopyOpenClick(object sender, RoutedEventArgs e)
    {
        if (!Copy()) return;
        _shell.Dialogs.OpenWebPage(new Uri(ReportCatalog.IssueAddress));
        Close();
    }

    bool Copy()
    {
        if (!Model.CanCopy) return false;
        try
        {
            Clipboard.SetText(Model.Text);
            CopyFailed.Visibility = Visibility.Collapsed;
            return true;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            CopyFailed.Visibility = Visibility.Visible;
            IssueText.Focus();
            IssueText.SelectAll();
            return false;
        }
    }
}
