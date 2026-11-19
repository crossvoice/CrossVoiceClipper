using System.Windows.Controls;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Extracción» tab (61 A). Its view model does the work.</summary>
public partial class ExtractionView : UserControl
{
    public ExtractionView() => InitializeComponent();

    /// <summary>The «Modelo local» box follows the newest response, unless the user scrolled up to read.</summary>
    void ConsoleTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        var wasAtEnd = box.Tag is not double previous || box.VerticalOffset + box.ViewportHeight >= previous - 24;
        if (wasAtEnd) box.ScrollToEnd();
        box.Tag = box.ExtentHeight;
    }
}
