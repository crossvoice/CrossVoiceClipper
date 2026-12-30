using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>31, the dialog that copies a template: confirmed before its list of templates arrives, «Duplicar» makes the whole copy, and «Nueva
/// plantilla» cannot be confirmed as a copy of nothing, only as an empty one. No pictures: it reads the button and the templates of the real
/// Host. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunTemplateCopyAsync()
    {
        Directory.CreateDirectory(output);
        var data = Path.Combine(_temp, "data");
        _connection = new HostConnection(data);
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = new EngineOptions { DataDirectory = data } });
        await host.StartAsync();
        // The dialog is confirmed without ShowDialog, so WPF refuses its DialogResult once the Host has answered.
        var refused = 0;
        void Refused(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (e.Exception is not InvalidOperationException) return;
            refused++;
            e.Handled = true;
        }
        Application.Current.DispatcherUnhandledException += Refused;
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            var original = (await Client.TemplatesAsync()).Single(t => t.Id == "game-communication");

            var (duplicate, confirm) = Open(original);
            if (!confirm.IsEnabled) _problems.Add("template copy: «Duplicar» waits for a list it does not need");
            confirm.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, confirm));
            for (var i = 0; i < 100 && refused == 0 && confirm.IsEnabled == false; i++) await Settle(100);
            if (duplicate.Result is not { } copy) _problems.Add($"template copy: no copy was made; the dialog says «{Named<ErrorTextBlock>(duplicate, "ErrorText").Message}»");
            else if (copy.Categories.Count != original.CategoryCount || copy.Summary.BasedOn != original.Name)
                _problems.Add($"template copy: confirmed at once it has {copy.Categories.Count} categories of {original.CategoryCount}, based on «{copy.Summary.BasedOn}»");
            if (refused != 1) _problems.Add($"template copy: the dialog closed {refused} times");

            var (created, create) = Open(null);
            if (create.IsEnabled) _problems.Add("template copy: a new template can be confirmed as a copy before there is one to copy");
            Named<RadioButton>(created, "EmptyOption").IsChecked = true;
            if (!create.IsEnabled) _problems.Add("template copy: an empty template waits for the list");
            Named<RadioButton>(created, "CopyOption").IsChecked = true;
            if (create.IsEnabled) _problems.Add("template copy: back to the copy, it can be confirmed without one");
            for (var i = 0; i < 100 && !create.IsEnabled; i++) await Settle(100);
            if (!create.IsEnabled || Named<ComboBox>(created, "SourceBox").SelectedItem is null) _problems.Add("template copy: with the list there, it cannot be confirmed");
        }
        finally
        {
            Application.Current.DispatcherUnhandledException -= Refused;
            await host.StopAsync();
            await host.DisposeAsync();
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;

        // The dialog as it is just loaded: its list is still on its way, since the answer needs this thread.
        (TemplateNameDialog Dialog, Button Confirm) Open(TemplateSummaryDto? copyFrom)
        {
            var dialog = new TemplateNameDialog(_shell, copyFrom, null);
            dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, dialog));
            return (dialog, Named<Button>(dialog, "Confirm"));
        }

        static T Named<T>(FrameworkElement root, string name) where T : class => (T)root.FindName(name);
    }
}
