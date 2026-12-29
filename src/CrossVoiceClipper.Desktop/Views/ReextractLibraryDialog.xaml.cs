using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>«Volver a extraer toda la Biblioteca» (D109): keep what the user reviewed or delete everything, then the
/// queue extracts every file again with the active model. D226: «De quién» narrows it to one character, keeping what
/// was reviewed. D322: «Solo volver a cortar» extracts nothing: only where each clip starts and ends changes. The call runs here,
/// so a failure shows in place.</summary>
public partial class ReextractLibraryDialog : Window
{
    readonly ShellViewModel _shell;
    readonly Guid _project;
    readonly ClipLibraryDto _library;
    /// <summary>The characters of «De quién» after «Todos los personajes» (null).</summary>
    readonly List<Guid?> _voices = [null];
    bool _busy;

    public ReextractLibraryDialog(ShellViewModel shell, Guid project, string projectName, ClipLibraryDto library)
    {
        _shell = shell;
        _project = project;
        _library = library;
        InitializeComponent();
        Title = Loc.Text("Clips.Reextract.Caption");
        Question.Text = Loc.Format("Clips.Reextract.Question", ("project", projectName));
        var choices = new List<string> { Loc.Text("Clips.Reextract.WhoAll") };
        foreach (var character in library.CharacterChoices ?? [])
        {
            if (!Guid.TryParse(character.Id, out var id)) continue;
            _voices.Add(id);
            choices.Add(Loc.Format("Clips.Reextract.WhoOne", ("name", character.Name), ("count", N(library.Clips.Count(c => !c.Composed && c.VoiceId == id)))));
        }
        Who.ItemsSource = choices;
        AutomationProperties.SetName(Who, Loc.Text("Clips.Reextract.Who"));
        Who.SelectedIndex = 0;
        ShowTexts();
        Loaded += (_, _) => CancelButton.Focus();
        Closing += (_, e) => e.Cancel = _busy && DialogResult != true;
    }

    static string N(int n) => n.ToString("N0", Loc.Instance.Culture);

    Guid? Voice => _voices[Math.Max(0, Who.SelectedIndex)];

    void WhoChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Model is null) return;
        ShowTexts();
    }

    void OptionChanged(object sender, RoutedEventArgs e)
    {
        if (ActionText is null) return;
        ShowTexts();
    }

    bool OnlyCut => RecutOption.IsChecked == true;

    /// <summary>The texts for «De quién»: the whole Library's counts, or the chosen character's.</summary>
    void ShowTexts()
    {
        var voice = Voice;
        var name = voice is null ? "" : _library.CharacterChoices?.FirstOrDefault(c => c.Id == voice.Value.ToString("D"))?.Name ?? "";
        var clips = voice is null ? _library.Clips : _library.Clips.Where(c => !c.Composed && c.VoiceId == voice).ToList();
        var approved = clips.Count(c => c.Reviewed && c.State == ClipState.Published);
        var rejected = clips.Count(c => c.State == ClipState.Rejected);
        var kept = approved + rejected;
        var published = clips.Count(c => !c.Reviewed && c.State == ClipState.Published);
        var pending = clips.Count(c => c.State == ClipState.Pending);
        var model = _library.ActiveModel ?? "";
        ActionText.Text = Loc.Text(OnlyCut ? "Clips.Reextract.RecutAction" : "Clips.Reextract.Action");
        if (voice is null)
        {
            Model.Text = OnlyCut ? Loc.Text("Clips.Reextract.RecutModel") : Loc.Format("Clips.Reextract.Model", ("model", model));
            KeepText.Text = kept == 0
                ? Loc.Format("Clips.Reextract.KeepNone", ("total", N(clips.Count)))
                : Loc.Format("Clips.Reextract.KeepText", ("kept", N(kept)), ("approved", N(approved)), ("rejected", N(rejected)),
                    ("auto", N(published + pending)), ("published", N(published)), ("pending", N(pending)));
            WipeText.Text = kept == 0
                ? Loc.Format("Clips.Reextract.WipeNone", ("total", N(clips.Count)))
                : Loc.Format("Clips.Reextract.WipeText", ("total", N(clips.Count)), ("kept", N(kept)));
            WipeText.Text += " " + Loc.Text("Clips.Reextract.WipeDeleted");
            WipeOption.IsEnabled = !_busy;
            return;
        }
        Model.Text = OnlyCut ? Loc.Text("Clips.Reextract.RecutModel") : Loc.Format("Clips.Reextract.ModelVoice", ("name", name), ("model", model));
        KeepText.Text = kept == 0
            ? Loc.Format("Clips.Reextract.KeepVoiceNone", ("name", name), ("total", N(clips.Count)))
            : Loc.Format("Clips.Reextract.KeepVoiceText", ("name", name), ("kept", N(kept)), ("approved", N(approved)), ("rejected", N(rejected)),
                ("auto", N(published + pending)), ("published", N(published)), ("pending", N(pending)));
        // «Borrar todo» is for the whole Library only.
        WipeText.Text = Loc.Text("Clips.Reextract.WipeVoice");
        if (!OnlyCut) KeepOption.IsChecked = true;
        WipeOption.IsEnabled = false;
    }

    /// <summary>The Library after the reset, or null when cancelled.</summary>
    public ClipLibraryDto? Result { get; private set; }

    async void ActionClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        Action.IsEnabled = CancelButton.IsEnabled = KeepOption.IsEnabled = RecutOption.IsEnabled = WipeOption.IsEnabled = Who.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;
        // Cutting again asks no language model.
        LoadingText.Visibility = OnlyCut ? Visibility.Collapsed : Visibility.Visible;
        try
        {
            var voice = Voice;
            Result = await _shell.Client.ReextractLibraryAsync(_project, voice is not null || OnlyCut || KeepOption.IsChecked == true, voice, OnlyCut);
            _busy = false;
            DialogResult = true;
        }
        catch (HostApiException ex)
        {
            LoadingText.Visibility = Visibility.Collapsed;
            ErrorText.Message = Display.ErrorTitle(ex.Code, ex.Error.Args) + ". " + Display.ErrorHelp(ex.Code, ex.Error.Args);
            ErrorText.Visibility = Visibility.Visible;
            _busy = false;
            Action.IsEnabled = CancelButton.IsEnabled = KeepOption.IsEnabled = RecutOption.IsEnabled = Who.IsEnabled = true;
            WipeOption.IsEnabled = Voice is null;
        }
    }

    void Drag(object sender, MouseButtonEventArgs e) => DragMove();

    void Cancel(object sender, RoutedEventArgs e)
    {
        if (!_busy) DialogResult = false;
    }
}
