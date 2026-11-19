using System.Windows;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>Screen 42 A: adds files, a folder or a link to a project. A link is checked once typing
/// stops; only an accepted link can be added, and a refusal says why.</summary>
public partial class AddSourceDialog : Window
{
    readonly ShellViewModel _shell;
    readonly Dialogs _dialogs;
    readonly Guid _project;
    readonly DispatcherTimer _checkLater;
    CancellationTokenSource? _check;
    LinkCheckDto? _checked;
    bool _busy;

    public AddSourceDialog(ShellViewModel shell, Dialogs dialogs, Guid project, string? link)
    {
        _shell = shell;
        _dialogs = dialogs;
        _project = project;
        InitializeComponent();
        _checkLater = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _checkLater.Tick += async (_, _) => { _checkLater.Stop(); await CheckAsync(); };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
        Closed += (_, _) => _check?.Cancel();
        if (link is not null)
        {
            Loaded += (_, _) =>
            {
                ShowLink();
                LinkBox.Text = link;
            };
        }
    }

    public SourcesAddedDto? Result { get; private set; }

    void FilesClick(object sender, RoutedEventArgs e)
    {
        HideLink();
        var files = _dialogs.PickMediaFiles(Loc.Text("Sources.Add.PickFiles"), this);
        if (files.Count > 0) _ = AddAsync(new SourceAddRequest(SourceKind.File, files, null));
        else FilesTile.IsChecked = false;
    }

    void FolderClick(object sender, RoutedEventArgs e)
    {
        HideLink();
        var folder = _dialogs.PickFolder(Loc.Text("Sources.Add.PickFolder"), null, this);
        if (folder is not null) _ = AddAsync(new SourceAddRequest(SourceKind.Folder, [folder], null));
        else FolderTile.IsChecked = false;
    }

    void LinkClick(object sender, RoutedEventArgs e) => ShowLink();

    void ShowLink()
    {
        LinkTile.IsChecked = true;
        LinkPanel.Visibility = Visibility.Visible;
        LinkBox.Focus();
        LinkBox.SelectAll();
    }

    void HideLink()
    {
        LinkPanel.Visibility = Visibility.Collapsed;
        AddButton.IsEnabled = false;
        HideError();
    }

    void LinkChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        _checked = null;
        AddButton.IsEnabled = false;
        LinkCard.Visibility = Visibility.Collapsed;
        HideError();
        _check?.Cancel();
        _checkLater.Stop();
        if (LinkBox.Text.Trim().Length > 0) _checkLater.Start();
    }

    async Task CheckAsync()
    {
        var url = LinkBox.Text.Trim();
        if (url.Length == 0) return;
        _check?.Cancel();
        var check = _check = new CancellationTokenSource();
        Checking.Visibility = Visibility.Visible;
        try
        {
            var result = await _shell.Client.CheckLinkAsync(url, check.Token);
            if (check.IsCancellationRequested || LinkBox.Text.Trim() != url) return;
            if (!result.Accepted)
            {
                ShowError(result.RefusalCode ?? ErrorCodes.LinkCheckFailed, null);
                return;
            }
            _checked = result;
            CardTitle.Text = result.Title ?? result.Url;
            CardMeta.Text = Loc.Format("Sources.Add.CardMeta", ("site", Loc.Text(result.Site == "twitch" ? "Sources.Kind.Twitch" : "Sources.Kind.YouTube")),
                ("uploader", result.Uploader ?? Loc.Text("Sources.Unknown")));
            CardDuration.Text = SourceText.Clock(result.DurationMs);
            CardAudio.Text = result.AudioBytesEstimate is long bytes
                ? Loc.Format("Sources.Add.CardAudio", ("size", Display.Bytes(bytes)))
                : Loc.Text("Sources.Add.CardAudioUnknown");
            LinkCard.Visibility = Visibility.Visible;
            AddButton.IsEnabled = true;
        }
        catch (OperationCanceledException) { }
        catch (HostApiException ex)
        {
            if (!check.IsCancellationRequested) ShowError(ex.Code, ex.Error.Args);
        }
        finally
        {
            if (ReferenceEquals(check, _check)) Checking.Visibility = Visibility.Collapsed;
        }
    }

    void AddClick(object sender, RoutedEventArgs e)
    {
        if (_checked is { } link) _ = AddAsync(new SourceAddRequest(SourceKind.Link, null, link.Url));
    }

    async Task AddAsync(SourceAddRequest request)
    {
        if (_busy) return;
        _busy = true;
        AddButton.IsEnabled = false;
        HideError();
        try
        {
            Result = await _shell.Client.AddSourcesAsync(_project, request);
            _busy = false;
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            _busy = false;
            ShowError(ex.Code, ex.Error.Args);
            AddButton.IsEnabled = _checked is not null;
            FilesTile.IsChecked = FolderTile.IsChecked = false;
        }
    }

    void ShowError(string code, IReadOnlyDictionary<string, string>? args)
    {
        ErrorTitle.Text = Display.ErrorTitle(code, args);
        ErrorHelp.Text = Display.ErrorHelp(code, args);
        ErrorBox.Visibility = Visibility.Visible;
    }

    void HideError() => ErrorBox.Visibility = Visibility.Collapsed;

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
