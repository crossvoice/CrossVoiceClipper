using System.Text;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>«Informar en GitHub», screen 121 B (D197, D199): the Engine gathers the diagnostics with names and paths replaced, and the
/// window shows the exact English text that «Copiar» and «Copiar y abrir GitHub» put on the clipboard. Clipper sends nothing.</summary>
public sealed class ReportViewModel(ShellViewModel shell) : ObservableObject(followLanguage: true)
{
    ReportPreviewDto? _preview;
    string _text = "";
    bool _loading = true;
    HostApiException? _error;

    public bool Loading
    {
        get => _loading;
        private set
        {
            if (!Set(ref _loading, value)) return;
            Raise(nameof(CanCopy));
        }
    }

    /// <summary>The text that is copied, exactly as shown.</summary>
    public string Text
    {
        get => _text;
        private set
        {
            Set(ref _text, value);
            Raise(nameof(CanCopy));
            Raise(nameof(SummaryText));
        }
    }

    public bool CanCopy => !_loading && _preview is not null && _text.Length > 0;

    /// <summary>How many errors and warnings the last 7 days hold and about how much the text weighs (121 B).</summary>
    public string SummaryText => _preview is not { } p ? ""
        : Loc.Format("Report.Summary", ("count", (p.Errors + p.Warnings).ToString("N0", Loc.Instance.Culture)),
            ("size", Display.Bytes(Encoding.UTF8.GetByteCount(_text))));

    public HostApiException? Error
    {
        get => _error;
        private set
        {
            Set(ref _error, value);
            Raise(nameof(ErrorText));
            Raise(nameof(HasError));
        }
    }

    public bool HasError => _error is not null;
    public string ErrorText => _error is null ? "" : Display.ErrorTitle(_error.Code, _error.Error.Args) + " " + Display.ErrorHelp(_error.Code, _error.Error.Args);

    /// <summary>Gathers the diagnostics and writes the text, with the replaced words in English like the rest of it.</summary>
    public async Task LoadAsync()
    {
        Loading = true;
        Error = null;
        try
        {
            var words = ReportCatalog.TokenKinds.ToDictionary(k => k, k => Loc.TextIn("Report.Token." + k, Languages.English));
            _preview = await shell.Client.PreviewReportAsync(new ReportPreviewRequest(Loc.Instance.Language, words));
            Text = ReportIssue.Text(_preview, e => Display.EventTitleIn(e.Code, e.Args, Languages.English));
        }
        catch (HostApiException ex)
        {
            _preview = null;
            Text = "";
            Error = ex;
        }
        finally
        {
            Loading = false;
        }
    }
}
