using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>A choice in a drop-down of the profile dialog.</summary>
public sealed class ExportChoice(int value, string label)
{
    public int Value { get; } = value;
    public string Label { get; } = label;
    public override string ToString() => Label;
}

/// <summary>Creates, duplicates or edits an export profile of the user's own (82 B, D121 point 15). A built-in profile
/// is never edited here; «Duplicar» opens its copy.</summary>
public partial class ExportProfileDialog : Window
{
    static readonly HashSet<string> NameCodes = [ErrorCodes.ExportProfileNameEmpty, ErrorCodes.ExportProfileNameTooLong, ErrorCodes.ExportProfileNameTaken,
        ErrorCodes.ExportProfileNameInvalid];
    static readonly int[] Bitrates = [64, 96, 128, 160, 192, 256, 320];

    readonly ShellViewModel _shell;
    readonly ExportProfileDto? _edit;
    readonly Dictionary<string, RadioButton> _formats = [];
    string _format = ExportFormats.Mp3;
    bool _busy;

    public ExportProfileDialog(ShellViewModel shell, ExportProfileDto? edit, ExportProfileDto? copyFrom, IReadOnlyList<ExportProfileDto> existing)
    {
        _shell = shell;
        _edit = edit;
        InitializeComponent();
        var key = edit is not null ? "Edit" : copyFrom is not null ? "Duplicate" : "New";
        Title = CaptionText.Text = Loc.Text("Export.Edit." + key + ".Caption");
        ConfirmText.Text = Loc.Text(edit is not null ? "Export.Edit.Save" : "Export.Edit.Create");
        DeleteButton.Visibility = edit is not null ? Visibility.Visible : Visibility.Collapsed;
        foreach (var format in ExportFormats.All)
        {
            var card = new RadioButton
            {
                Style = (Style)FindResource("Clipper.RadioCard"), GroupName = "Format", Margin = new Thickness(0, 0, 6, 6),
                Content = new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = Loc.Text("Export.Format." + format), Style = (Style)FindResource("Clipper.Strong") },
                        new TextBlock { Text = Loc.Text("Export.Format." + format + ".Text"), Style = (Style)FindResource("Clipper.SmallSecondary"), Margin = new Thickness(0, 2, 0, 0) },
                    },
                },
            };
            AutomationProperties.SetAutomationId(card, "ExportFormat_" + format);
            var chosen = format;
            card.Checked += (_, _) => { _format = chosen; FormatChanged(); };
            _formats[format] = card;
            Formats.Children.Add(card);
        }
        var start = edit ?? copyFrom;
        NameBox.Text = edit?.Name ?? (copyFrom is not null ? UniqueCopyName(copyFrom.Name, existing) : "");
        if (start is { Target: ExportTarget.Cvo }) CvoTarget.IsChecked = true;
        _format = start is { Target: ExportTarget.AudioFolder } ? start.Format : ExportFormats.Mp3;
        _formats[_format].IsChecked = true;
        FormatChanged(start?.BitrateKbps, start?.SampleRate);
        CatalogText.Text = Loc.Text("Export.Edit.CatalogText");
        TargetChanged(this, new RoutedEventArgs());
        Loaded += (_, _) => { NameBox.Focus(); NameBox.SelectAll(); };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    static string UniqueCopyName(string name, IReadOnlyList<ExportProfileDto> existing)
    {
        var copy = Loc.Format("Export.Edit.CopyName", ("name", name));
        var candidate = copy;
        for (var n = 2; existing.Any(p => string.Equals(p.Name, candidate, StringComparison.OrdinalIgnoreCase)); n++) candidate = $"{copy} {n}";
        return candidate.Length > 40 ? candidate[..40] : candidate;
    }

    public bool Changed { get; private set; }

    bool Cvo => CvoTarget.IsChecked == true;

    void TargetChanged(object sender, RoutedEventArgs e)
    {
        if (FormatPanel is null) return;
        FormatPanel.Visibility = Cvo ? Visibility.Collapsed : Visibility.Visible;
        CvoPanel.Visibility = Cvo ? Visibility.Visible : Visibility.Collapsed;
        UpdateNames();
    }

    void FormatChanged(int? bitrate = null, int? rate = null)
    {
        var lossless = ExportFormats.IsLossless(_format);
        var keepBitrate = bitrate ?? (QualityBox.SelectedItem as ExportChoice)?.Value;
        QualityBox.ItemsSource = lossless
            ? [new ExportChoice(0, Loc.Text("Export.Quality.Lossless"))]
            : Bitrates.Select(b => new ExportChoice(b, Loc.Format("Export.Quality.Kbps", ("n", b)))).ToList();
        var qualities = (IReadOnlyList<ExportChoice>)QualityBox.ItemsSource;
        QualityBox.SelectedItem = qualities.FirstOrDefault(q => q.Value == keepBitrate) ?? qualities.FirstOrDefault(q => q.Value == (_format == ExportFormats.Opus ? 96 : 192)) ?? qualities[0];
        QualityBox.IsEnabled = !lossless;
        var keepRate = rate ?? (RateBox.SelectedItem as ExportChoice)?.Value ?? 48000;
        RateBox.ItemsSource = (_format == ExportFormats.Opus ? [48000] : ExportFormats.SampleRates).Select(r => new ExportChoice(r, ExportDisplay.Rate(r))).ToList();
        var rates = (IReadOnlyList<ExportChoice>)RateBox.ItemsSource;
        RateBox.SelectedItem = rates.FirstOrDefault(r => r.Value == keepRate) ?? rates[0];
        RateBox.IsEnabled = rates.Count > 1;
        UpdateNames();
    }

    void UpdateNames()
    {
        var extension = Cvo ? ".cvo" : ExportFormats.Extension(_format);
        NamesText.Text = Cvo ? Loc.Text("Export.Edit.NamesCvo") : Loc.Format("Export.Edit.NamesText", ("ext", extension));
    }

    void NameChanged(object sender, TextChangedEventArgs e) => ShowError(null);

    async void ConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Confirm.IsEnabled = false;
        try
        {
            var bitrate = ExportFormats.IsLossless(_format) ? (int?)null : (QualityBox.SelectedItem as ExportChoice)?.Value;
            var rate = (RateBox.SelectedItem as ExportChoice)?.Value ?? 48000;
            var request = new ExportProfileRequest(NameBox.Text, Cvo ? ExportTarget.Cvo : ExportTarget.AudioFolder, _format, bitrate, rate);
            if (_edit is not null) await _shell.Client.UpdateExportProfileAsync(_edit.Id, request);
            else await _shell.Client.CreateExportProfileAsync(request);
            Changed = true;
            _busy = false;
            DialogResult = true;
            return;
        }
        catch (HostApiException ex) { ShowError(ex); }
        _busy = false;
        Confirm.IsEnabled = true;
    }

    async void DeleteClick(object sender, RoutedEventArgs e)
    {
        if (_busy || _edit is null) return;
        var confirmed = await _shell.Dialogs.ConfirmAsync(_shell, Loc.Text("Export.Delete.Caption"), Loc.Format("Export.Delete.Question", ("name", _edit.Name)),
            Loc.Text("Export.Delete.Consequence"), Loc.Text("Export.Edit.Delete"), true, () => _shell.Client.DeleteExportProfileAsync(_edit.Id));
        if (!confirmed) return;
        Changed = true;
        DialogResult = true;
    }

    void ShowError(HostApiException? ex)
    {
        Hint.SetInvalid(NameBox, ex is not null && NameCodes.Contains(ex.Code));
        if (ex is null)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            return;
        }
        ErrorText.Message = NameCodes.Contains(ex.Code)
            ? Display.ErrorHelp(ex.Code, ex.Error.Args)
            : Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
