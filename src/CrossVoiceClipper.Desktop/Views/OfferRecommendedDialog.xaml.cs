using System.Windows;
using System.Windows.Documents;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>M1 (175 A, D245, D247): «Hay un modelo recomendado nuevo», once when Clipper starts after an update with the 4B active.
/// «Descargar y usar» asks the Host itself and shows a failure in place; <see cref="Result"/> is then the models after it. «Ahora no»,
/// the ×, Esc and closing leave <see cref="Result"/> null: the caller answers the offer with «Ahora no».</summary>
public partial class OfferRecommendedDialog : Window
{
    readonly ShellViewModel _shell;
    readonly LlmDto _recommended;
    bool _busy;

    public OfferRecommendedDialog(ShellViewModel shell, ModelsDto models)
    {
        _shell = shell;
        _recommended = models.Llms.First(l => l.Recommended);
        var active = models.Llms.First(l => l.Active);
        InitializeComponent();
        Subtitle.Text = Loc.Format("Models.Offer.Subtitle", ("recommended", _recommended.Name), ("active", active.Name));
        NowValue.Text = Loc.Format("Models.Offer.NowValue", ("name", active.Name));
        // The recommended model's name in bold, inside the sentence of its download.
        const string Mark = "\u0001";
        var parts = Loc.Format("Models.Offer.RecommendedValue", ("name", Mark), ("size", Display.Gigabytes(_recommended.SizeBytes))).Split(Mark);
        RecommendedValue.Inlines.Add(new Run(parts[0]));
        RecommendedValue.Inlines.Add(new Run(_recommended.Name) { FontWeight = FontWeights.SemiBold });
        if (parts.Length > 1) RecommendedValue.Inlines.Add(new Run(parts[1]));
        MeanwhileValue.Text = Loc.Format("Models.Offer.MeanwhileValue", ("name", active.Name));
        CardValue.Text = shell.Models.GpuName;
        SlowNote.Visibility = _recommended.SlowerOnThisCard ? Visibility.Visible : Visibility.Collapsed;
        // «Ahora no» has the focus, as in the browser: a 26 GB download is never started by a stray Enter.
        Loaded += (_, _) => LaterButton.Focus();
        // Once the download has been asked for, its answer is awaited; Esc and closing wait for it.
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    /// <summary>The models after «Descargar y usar»; null when the user chose «Ahora no» or closed the notice.</summary>
    public ModelsDto? Result { get; private set; }

    async void Accept(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        AcceptButton.IsEnabled = LaterButton.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;
        try
        {
            Result = await _shell.Client.DownloadAndUseLlmAsync(_recommended.Id);
            _busy = false;
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            ErrorText.Visibility = Visibility.Visible;
            _busy = false;
            AcceptButton.IsEnabled = LaterButton.IsEnabled = true;
        }
    }

    void Later(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
