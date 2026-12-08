using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

public sealed record DiagnosticRow(DiagnosticEventDto Item, string Time, Geometry Icon, Brush IconBrush, string Message, string Code);

/// <summary>Local diagnostics (16 A): the Host's events plus those the Desktop has not sent
/// yet, with the selected event's technical details. Nothing leaves the PC.</summary>
public partial class DiagnosticsWindow : Window
{
    readonly ShellViewModel _shell;
    List<DiagnosticEventDto> _items = [];

    public DiagnosticsWindow(ShellViewModel shell)
    {
        _shell = shell;
        InitializeComponent();
        FooterText.Text = Loc.Format("Diagnostics.Footer", ("days", 7));
        Loaded += async (_, _) => await RefreshAsync();
        _shell.DiagnosticsChanged += OnChanged;
        Closed += (_, _) => _shell.DiagnosticsChanged -= OnChanged;
    }

    async void OnChanged() => await RefreshAsync();

    async Task RefreshAsync()
    {
        var items = new List<DiagnosticEventDto>(_shell.Host.PendingDiagnostics);
        var offline = false;
        try { items.AddRange(await _shell.Client.DiagnosticsAsync()); }
        catch (HostApiException) { offline = true; }
        _items = items.OrderByDescending(i => i.Time).ToList();
        OfflineText.Visibility = offline ? Visibility.Visible : Visibility.Collapsed;
        AllFilter.Content = Loc.Format("Diagnostics.All", ("count", _items.Count));
        ErrorFilter.Content = Loc.Format("Diagnostics.Errors", ("count", _items.Count(i => i.Level == DiagnosticLevels.Error)));
        WarningFilter.Content = Loc.Format("Diagnostics.Warnings", ("count", _items.Count(i => i.Level == DiagnosticLevels.Warning)));
        Apply();
    }

    void FilterChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Apply();
    }

    void Apply()
    {
        var selected = (Events.SelectedItem as DiagnosticRow)?.Item;
        var level = ErrorFilter.IsChecked == true ? DiagnosticLevels.Error : WarningFilter.IsChecked == true ? DiagnosticLevels.Warning : null;
        var rows = _items.Where(i => level is null || i.Level == level).Select(Row).ToList();
        Events.ItemsSource = rows;
        // Records with dictionaries never compare equal: keep the selection by its identity.
        Events.SelectedItem = rows.FirstOrDefault(r => selected is not null && SameEvent(r.Item, selected)) ?? rows.FirstOrDefault();
        EmptyText.Text = Loc.Format("Diagnostics.Empty", ("days", 7));
        EmptyText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (rows.Count == 0) DetailsText.Text = "";
    }

    static bool SameEvent(DiagnosticEventDto a, DiagnosticEventDto b) =>
        a.Time == b.Time && a.Code == b.Code && a.Source == b.Source && a.Detail == b.Detail;

    DiagnosticRow Row(DiagnosticEventDto item)
    {
        var (icon, brush) = item.Level switch
        {
            DiagnosticLevels.Error => (Icons.Alert, "Clipper.Error"),
            DiagnosticLevels.Warning => (Icons.Alert, "Clipper.Warning"),
            _ => (Icons.Info, "Clipper.Muted"),
        };
        return new DiagnosticRow(item, item.Time.ToLocalTime().ToString("t", Loc.Instance.Culture), icon, (Brush)FindResource(brush), Display.EventMessage(item), item.Code);
    }

    void SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        CopyText.Text = Loc.Text("Diagnostics.Copy");
        DetailsText.Text = Events.SelectedItem is DiagnosticRow row ? Details(row.Item) : "";
    }

    static string Details(DiagnosticEventDto item)
    {
        var text = new StringBuilder();
        void Line(string key, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            var label = Loc.Text(key);
            var lines = value.Replace("\r", "").Split('\n');
            text.Append(label.PadRight(13)).AppendLine(lines[0]);
            foreach (var more in lines.Skip(1)) text.Append(new string(' ', 13)).AppendLine(more);
        }
        Line("Diagnostics.Field.Code", item.Code);
        Line("Diagnostics.Field.Time", item.Time.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture));
        Line("Diagnostics.Field.Level", item.Level);
        Line("Diagnostics.Field.Source", item.Source);
        foreach (var (name, value) in item.Args) Line("Diagnostics.Field.Data", name + " = " + value);
        Line("Diagnostics.Field.Detail", item.Detail);
        return text.ToString().TrimEnd();
    }

    void Copy(object sender, RoutedEventArgs e)
    {
        if (DetailsText.Text.Length == 0) return;
        try
        {
            Clipboard.SetText(DetailsText.Text);
            CopyText.Text = Loc.Text("Diagnostics.Copied");
        }
        catch (System.Runtime.InteropServices.ExternalException) { }
    }

    async void OpenFolder(object sender, RoutedEventArgs e)
    {
        try { _shell.Dialogs.OpenFolder(await _shell.Client.DiagnosticsFolderAsync()); }
        catch (HostApiException) { }
    }

    void ReportClick(object sender, RoutedEventArgs e) => _shell.Dialogs.ShowReport(_shell, this);

    void CloseClick(object sender, RoutedEventArgs e) => Close();
}
