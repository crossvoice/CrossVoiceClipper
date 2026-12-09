using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>One row of the licenses: the component, its version, its license and the text «Ver texto» shows.</summary>
public sealed record LicenseRow(string Name, string Version, string License, string Text)
{
    /// <summary>The rows of both lists, with Clipper's own first among the included components (112 A).</summary>
    public static (IReadOnlyList<LicenseRow> Included, IReadOnlyList<LicenseRow> Downloaded) From(LicensesDto dto)
    {
        var clipper = new LicenseRow(Loc.Text("App.Title"), dto.Version, dto.License + " · NOTICE", dto.Notice + "\n\n" + dto.LicenseText);
        LicenseRow Row(LicenseItemDto item) => new(item.Name, item.Version ?? "—", item.License,
            item.Text is { } text ? item.Notice + "\n\n" + text
            : item.Notice + (item.Url is { } url ? "\n\n" + Loc.Format("Licenses.Upstream", ("url", url)) : ""));
        return ([clipper, .. dto.Included.Select(Row)], dto.Downloaded.Select(Row).ToList());
    }
}

/// <summary>S11.1 (112 A, D176): Ajustes' «Ver licencias». It replaces opening THIRD-PARTY-NOTICES.txt in the system's editor; the same
/// data gives that file, which «Copiar todo» copies.</summary>
public partial class LicensesWindow : Window
{
    readonly string _notices;
    readonly DispatcherTimer _copied = new() { Interval = TimeSpan.FromSeconds(2) };

    public LicensesWindow(LicensesDto dto)
    {
        InitializeComponent();
        _notices = dto.Notices;
        Subtitle.Text = Loc.Format("Licenses.Subtitle", ("license", "Apache 2.0"));
        var (included, downloaded) = LicenseRow.From(dto);
        Included.ItemsSource = included;
        Downloaded.ItemsSource = downloaded;
        _copied.Tick += (_, _) => { _copied.Stop(); CopyText.Text = Loc.Text("Licenses.CopyAll"); };
        Closed += (_, _) => _copied.Stop();
    }

    void ViewClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not LicenseRow row) return;
        TextTitle.Text = row.Name;
        FullText.Text = row.Text;
        TextScroll.ScrollToTop();
        ListView.Visibility = Visibility.Collapsed;
        TextView.Visibility = Visibility.Visible;
    }

    void BackClick(object sender, RoutedEventArgs e)
    {
        TextView.Visibility = Visibility.Collapsed;
        ListView.Visibility = Visibility.Visible;
    }

    void CopyAllClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(_notices);
            CopyText.Text = Loc.Text("Diagnostics.Copied");
            _copied.Stop();
            _copied.Start();
            ErrorText.Visibility = Visibility.Collapsed;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Another program holds the clipboard; the button can be pressed again.
            ErrorText.Text = Loc.Text("Licenses.CopyFailed");
            ErrorText.Visibility = Visibility.Visible;
        }
    }

    void Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    void CloseClick(object sender, RoutedEventArgs e) => Close();
}
