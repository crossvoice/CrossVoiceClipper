using System.Windows;
using CrossVoiceClipper.Desktop.Localization;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Antes de componer frases» (160, D213): shown once, when automatic composition is turned on in Ajustes.</summary>
public partial class ComposerNoticeDialog : Window
{
    public ComposerNoticeDialog()
    {
        InitializeComponent();
        Points.ItemsSource = new[] { "Composer.Notice.Said", "Composer.Notice.Real", "Composer.Notice.Law" }.Select(Loc.Text).ToList();
    }

    void Close(object sender, RoutedEventArgs e) => DialogResult = true;
}
