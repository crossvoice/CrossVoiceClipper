using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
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
    // S9 (91 A, D131): files or a folder that bring several audio tracks, waiting for the track to copy.
    (SourceKind Kind, IReadOnlyList<string> Paths)? _pending;
    SourceTrackChoice? _choice;
    TrackProbeDto? _probe;
    readonly PcmPlayer _player = new();
    Button? _playing;

    /// <summary>S9: files or a folder dropped or pasted that bring several tracks open the dialog at the track step.</summary>
    public AddSourceDialog(ShellViewModel shell, Dialogs dialogs, Guid project, SourceKind kind, IReadOnlyList<string> paths, TrackProbeDto probe)
        : this(shell, dialogs, project, null)
    {
        Loaded += (_, _) => ShowTracks(kind, paths, probe);
    }

    public AddSourceDialog(ShellViewModel shell, Dialogs dialogs, Guid project, string? link)
    {
        _shell = shell;
        _dialogs = dialogs;
        _project = project;
        InitializeComponent();
        _checkLater = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _checkLater.Tick += async (_, _) => { _checkLater.Stop(); await CheckAsync(); };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
        Closed += (_, _) => { _check?.Cancel(); _player.Dispose(); };
        _player.Ended += () => ShowPlaying(null);
        _player.Failed += _ => ShowPlaying(null);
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
        if (files.Count > 0) _ = ProbeThenAddAsync(SourceKind.File, files);
        else
        {
            FilesTile.IsChecked = _pending?.Kind == SourceKind.File;
            // A refused folder stays on screen until something else is chosen.
            if (_refused) FolderTile.IsChecked = true;
        }
    }

    void FolderClick(object sender, RoutedEventArgs e)
    {
        HideLink();
        var folder = _dialogs.PickFolder(Loc.Text("Sources.Add.PickFolder"), null, this);
        if (folder is not null) _ = ChooseFolderAsync(folder);
        else FolderTile.IsChecked = _pending?.Kind == SourceKind.Folder || _refused;
    }

    // ------------------------------------------------------------------ M2: the chosen folder, counted (176 D, 177 A)

    // The chosen folder is not added: only «Cancelar» and «Elegir otra carpeta…» are offered.
    bool _refused;

    /// <summary>A folder chosen in the picker: the Host counts its audio and video files before anything else. Over the limit, or inside
    /// Clipper's library, it is refused in red; otherwise its tracks are read and it is added as before.</summary>
    public async Task ChooseFolderAsync(string folder)
    {
        HideError();
        HideProblem();
        CountLine.Visibility = Visibility.Collapsed;
        _pending = null;
        ShowChosen(SourceKind.Folder, [folder]);
        TrackPanel.Visibility = Visibility.Visible;
        TrackChoice.Visibility = Visibility.Collapsed;
        TrackReading.Visibility = Visibility.Visible;
        ReadingText.Text = Loc.Text("Sources.Add.Counting");
        AddButton.IsEnabled = false;
        SourceFolderCheckDto? check;
        // A count that cannot be made never stops the add: the add itself says what is wrong.
        try { check = await _shell.Client.CheckSourceFolderAsync(_project, folder); }
        catch (HostApiException) { check = null; }
        ReadingText.Text = Loc.Text("Sources.Add.Track.Reading");
        if (check is not null && check.Problem != ErrorCodes.SourceFolderInLibrary) ShowCount(check);
        if (check is { Problem: { } problem })
        {
            ShowProblem(problem, check.Project);
            return;
        }
        await ProbeThenAddAsync(SourceKind.Folder, [folder]);
    }

    /// <summary>«70.412 archivos de audio y vídeo · 12,4 GB»: the count in bold, the size secondary.</summary>
    void ShowCount(SourceFolderCheckDto check)
    {
        var size = Display.Bytes(check.Bytes);
        var text = SourceText.FolderCount(check);
        CountText.Inlines.Clear();
        var at = text.LastIndexOf(size, StringComparison.Ordinal);
        var strong = at > 0 ? text[..at].TrimEnd(' ', '·') : text;
        CountText.Inlines.Add(new System.Windows.Documents.Run(strong) { FontWeight = FontWeights.SemiBold });
        if (strong.Length < text.Length)
        {
            var rest = new System.Windows.Documents.Run(text[strong.Length..]);
            rest.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Clipper.Secondary");
            CountText.Inlines.Add(rest);
        }
        CountLine.Visibility = Visibility.Visible;
    }

    /// <summary>176 D or 177 A: why the folder is not added, in red, and only «Cancelar» and «Elegir otra carpeta…».</summary>
    void ShowProblem(string code, string? project)
    {
        _refused = true;
        _pending = null;
        var check = new SourceFolderCheckDto("", "", 0, 0, 0, code, project);
        TrackReading.Visibility = Visibility.Collapsed;
        TrackChoice.Visibility = Visibility.Collapsed;
        FooterNote.Text = Loc.Text("Sources.Add.DropHint");
        ProblemIcon.Data = code == ErrorCodes.SourceFolderInLibrary ? Icons.Library : Icons.Alert;
        ProblemTitle.Text = SourceText.FolderProblemTitle(check);
        ProblemText.Text = SourceText.FolderProblemText(check);
        ProblemBox.Visibility = Visibility.Visible;
        FolderTile.IsChecked = true;
        AddButton.IsEnabled = false;
        AddButton.Visibility = Visibility.Collapsed;
        ChooseOtherButton.Visibility = Visibility.Visible;
    }

    void HideProblem()
    {
        _refused = false;
        ProblemBox.Visibility = Visibility.Collapsed;
        AddButton.Visibility = Visibility.Visible;
        ChooseOtherButton.Visibility = Visibility.Collapsed;
    }

    void LinkClick(object sender, RoutedEventArgs e) => ShowLink();

    // ------------------------------------------------------------------ S9: the audio track (91 A, D129, D131)

    /// <summary>Reads the tracks of what was chosen: nothing to ask adds it at once, as before S9; several tracks stay in the
    /// dialog for the user to choose one.</summary>
    async Task ProbeThenAddAsync(SourceKind kind, IReadOnlyList<string> paths)
    {
        HideError();
        HideProblem();
        if (kind != SourceKind.Folder) CountLine.Visibility = Visibility.Collapsed;
        _pending = null;
        ShowChosen(kind, paths);
        TrackReading.Visibility = Visibility.Visible;
        TrackChoice.Visibility = Visibility.Collapsed;
        TrackPanel.Visibility = Visibility.Visible;
        AddButton.IsEnabled = false;
        TrackProbeDto? probe;
        // Review of S9: tracks that cannot be read never stop an add that worked before S9.
        try { probe = await _shell.Client.ProbeTracksAsync(_project, new TrackProbeRequest(kind, paths)); }
        catch (HostApiException) { probe = null; }
        if (probe is not { WithTracks: > 0 })
        {
            TrackPanel.Visibility = Visibility.Collapsed;
            await AddAsync(new SourceAddRequest(kind, paths, null));
            return;
        }
        ShowTracks(kind, paths, probe);
    }

    void ShowChosen(SourceKind kind, IReadOnlyList<string> paths)
    {
        HideLink();
        LinkTile.IsChecked = false;
        FilesTile.IsChecked = kind == SourceKind.File;
        FolderTile.IsChecked = kind == SourceKind.Folder;
        ChosenIcon.Data = kind == SourceKind.Folder ? Icons.Folder : Icons.Film;
        var first = paths[0];
        ChosenText.Text = paths.Count == 1
            ? Loc.Format("Sources.Add.Track.Chosen", ("name", System.IO.Path.GetFileName(first.TrimEnd(System.IO.Path.DirectorySeparatorChar))), ("path", first))
            : Loc.Format("Sources.Add.Track.ChosenFiles", ("count", paths.Count), ("path", System.IO.Path.GetDirectoryName(first) ?? first));
    }

    /// <summary>The track step: one row per track when every file brings the same ones, otherwise one row per language; the
    /// main track (or the most common language) is chosen to start with (D131 point 5).</summary>
    void ShowTracks(SourceKind kind, IReadOnlyList<string> paths, TrackProbeDto probe)
    {
        _pending = (kind, paths);
        _probe = probe;
        ShowChosen(kind, paths);
        TrackPanel.Visibility = Visibility.Visible;
        TrackReading.Visibility = Visibility.Collapsed;
        TrackChoice.Visibility = Visibility.Visible;
        TrackLater.Visibility = kind == SourceKind.Folder ? Visibility.Visible : Visibility.Collapsed;
        FooterNote.Text = Loc.Text("Sources.Add.Track.OneTrack");
        TrackRows.Children.Clear();
        if (probe.Tracks.Count > 0)
        {
            TrackLead.Text = probe.Files == 1
                ? Loc.Format("Sources.Add.Track.LeadOne", ("tracks", probe.Tracks.Count))
                : Loc.Format("Sources.Add.Track.LeadSame", ("files", probe.WithTracks), ("tracks", probe.Tracks.Count));
            foreach (var track in probe.Tracks)
                AddRow((track.Index + 1).ToString(System.Globalization.CultureInfo.CurrentCulture), SourceText.TrackTitle(track), SourceText.TrackDetail(track),
                    new SourceTrackChoice(track.Index, track.Language), track.Index, track.Main);
        }
        else
        {
            TrackLead.Text = Loc.Format("Sources.Add.Track.LeadLanguages", ("files", probe.WithTracks));
            var first = true;
            foreach (var language in probe.Languages)
            {
                AddRow(null, SourceText.TrackLanguage(language.Language) ?? language.Language,
                    Loc.Format("Sources.Add.Track.Files", ("count", language.Files), ("total", probe.WithTracks)),
                    new SourceTrackChoice(language.SampleIndex ?? 0, language.Language), language.SampleIndex, first);
                first = false;
            }
        }
        AddButton.IsEnabled = true;
    }

    void AddRow(string? number, string title, string detail, SourceTrackChoice choice, int? listenTrack, bool chosen)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        if (number is not null)
        {
            var label = new TextBlock { Text = number, Width = 22, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            label.SetResourceReference(TextBlock.ForegroundProperty, "Clipper.Muted");
            grid.Children.Add(label);
        }
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold });
        if (detail.Length > 0)
        {
            var sub = new TextBlock { Text = detail, FontSize = 12, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "Clipper.Secondary");
            texts.Children.Add(sub);
        }
        Grid.SetColumn(texts, 1);
        grid.Children.Add(texts);
        if (listenTrack is int track && _probe?.Sample is not null)
        {
            var listen = new Button { Content = Loc.Text("Sources.Add.Track.Listen"), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Tag = track };
            listen.Style = (Style)FindResource("Clipper.Compact");
            System.Windows.Automation.AutomationProperties.SetAutomationId(listen, "AddTrackListen");
            listen.Click += (_, e) => { e.Handled = true; Listen(listen, track); };
            Grid.SetColumn(listen, 2);
            grid.Children.Add(listen);
        }
        var row = new RadioButton { Content = grid, GroupName = "AudioTrack", IsChecked = chosen, Style = (Style)FindResource("TrackRow") };
        System.Windows.Automation.AutomationProperties.SetAutomationId(row, "AddTrackRow");
        row.Checked += (_, _) => _choice = choice;
        if (chosen) _choice = choice;
        TrackRows.Children.Add(row);
    }

    /// <summary>«Escuchar»: 10 s from the middle of that track of the sample file, decoded by the Host (D131 point 4).</summary>
    void Listen(Button button, int track)
    {
        if (ReferenceEquals(_playing, button) && _player.Playing)
        {
            _player.Stop();
            ShowPlaying(null);
            return;
        }
        if (_probe?.Sample is not { } sample) return;
        var from = Math.Max(0, _probe.SampleDurationMs / 2 - 5_000);
        _player.Play((start, length, ct) => _shell.Client.TrackAudioAsync(new TrackAudioRequest(sample, track, start, Math.Min(length, 30_000)), ct), from, from + 10_000);
        ShowPlaying(button);
    }

    void ShowPlaying(Button? button)
    {
        if (_playing is { } old) old.Content = Loc.Text("Sources.Add.Track.Listen");
        _playing = button;
        if (button is not null) button.Content = Loc.Text("Sources.Add.Track.Stop");
    }

    void ChangeClick(object sender, RoutedEventArgs e)
    {
        if (_pending?.Kind == SourceKind.Folder || _refused || FolderTile.IsChecked == true) FolderClick(sender, e);
        else FilesClick(sender, e);
    }

    void ShowLink()
    {
        HideProblem();
        _pending = null;
        TrackPanel.Visibility = Visibility.Collapsed;
        FooterNote.Text = Loc.Text("Sources.Add.DropHint");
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
        _player.Stop();
        if (_pending is { } pending) _ = AddAsync(new SourceAddRequest(pending.Kind, pending.Paths, null, _choice));
        else if (_checked is { } link) _ = AddAsync(new SourceAddRequest(SourceKind.Link, null, link.Url));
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
        catch (HostApiException ex) when (ex.Code is ErrorCodes.SourceFolderTooLarge or ErrorCodes.SourceFolderInLibrary)
        {
            // M2: a folder the count let through (it grew meanwhile) is refused as the count would have.
            _busy = false;
            ShowProblem(ex.Code, ex.Error.Args?.GetValueOrDefault("project") is { Length: > 0 } project ? project : null);
        }
        catch (HostApiException ex)
        {
            _busy = false;
            ShowError(ex.Code, ex.Error.Args);
            AddButton.IsEnabled = _checked is not null || _pending is not null;
            if (_pending is null) FilesTile.IsChecked = FolderTile.IsChecked = false;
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
