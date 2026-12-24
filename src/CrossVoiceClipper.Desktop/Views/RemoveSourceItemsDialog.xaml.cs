using System.IO;
using System.Windows;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>D235 «Quitar del proyecto…» (the dialog shared by the 170 mockups): what the selected files hold, counted by the Host, and
/// the choice, «Mantenerlos en el proyecto» by default. Keeping marks the ones gone from the folder as kept; removing deletes them with
/// what they hold. The call runs here, so a failure shows in place.</summary>
public partial class RemoveSourceItemsDialog : Window
{
    readonly ShellViewModel _shell;
    readonly Guid _project;
    readonly SourceDto _source;
    readonly IReadOnlyList<SourceItemDto> _files;
    bool _busy;

    public RemoveSourceItemsDialog(ShellViewModel shell, Guid project, SourceDto source, IReadOnlyList<SourceItemDto> files)
    {
        _shell = shell;
        _project = project;
        _source = source;
        _files = files;
        InitializeComponent();
        Title = Loc.Text("Sources.RemoveItems.Caption");
        var gone = AllGone;
        Question.Text = Loc.Plural(gone ? "Sources.RemoveItems.GoneTitle" : "Sources.RemoveItems.Title", files.Count);
        Summary.Text = Loc.Text("Sources.RemoveItems.Counting");
        KeepTitle.Text = Loc.Plural("Sources.RemoveItems.Keep", files.Count);
        KeepText.Text = Loc.Text(gone ? "Sources.RemoveItems.KeepGoneText" : "Sources.RemoveItems.KeepText");
        RemoveTitle.Text = Loc.Plural("Sources.RemoveItems.Remove", files.Count);
        Loaded += async (_, _) =>
        {
            CancelButton.Focus();
            await CountAsync();
        };
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    /// <summary>Every file chosen left the folder (and none is excluded): the mockup's texts.</summary>
    bool AllGone => _files.All(f => f.Gone && !f.Excluded);

    static string N(int n) => n.ToString("N0", Loc.Instance.Culture);

    /// <summary>«S07E01–S09E10», or the one file's name, without its extension.</summary>
    string Names => _files.Count == 1 ? Path.GetFileNameWithoutExtension(_files[0].Name)
        : Loc.Format("Sources.RemoveItems.Range", ("first", Path.GetFileNameWithoutExtension(_files[0].Name)), ("last", Path.GetFileNameWithoutExtension(_files[^1].Name)));

    async Task CountAsync()
    {
        try
        {
            var impact = await _shell.Client.ItemsImpactAsync(_project, _source.Id, new SourceItemsRequest(_files.Select(f => f.Id).ToList()));
            Summary.Text = Loc.Plural(AllGone ? "Sources.RemoveItems.GoneText" : "Sources.RemoveItems.Text", _files.Count, ("names", Names), ("source", _source.Name),
                ("phrases", N(impact.Phrases)), ("clips", N(impact.Clips)), ("published", N(impact.Published)), ("composed", N(impact.Composed)));
            SamplesText.Text = SourceText.Samples(impact);
            SamplesText.Visibility = impact.Samples > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (HostApiException ex)
        {
            Summary.Text = "";
            Show(ex);
        }
    }

    void Show(HostApiException ex)
    {
        ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
        ErrorText.Visibility = Visibility.Visible;
    }

    /// <summary>The sources after the change, or null when nothing changed.</summary>
    public ProjectSourcesDto? Result { get; private set; }

    async void ActionClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var remove = RemoveOption.IsChecked == true;
        var ids = _files.Select(f => f.Id).ToList();
        if (!remove && !_files.Any(f => f.Gone && !f.GoneKept && !f.Excluded))
        {
            DialogResult = false;
            return;
        }
        _busy = true;
        Action.IsEnabled = CancelButton.IsEnabled = KeepOption.IsEnabled = RemoveOption.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;
        try
        {
            Result = remove
                ? await _shell.Client.RemoveItemsAsync(_project, _source.Id, new SourceItemsRequest(ids))
                : await _shell.Client.KeepGoneItemsAsync(_project, _source.Id, new SourceItemsRequest(ids));
            _busy = false;
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            Show(ex);
            _busy = false;
            Action.IsEnabled = CancelButton.IsEnabled = KeepOption.IsEnabled = RemoveOption.IsEnabled = true;
        }
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
