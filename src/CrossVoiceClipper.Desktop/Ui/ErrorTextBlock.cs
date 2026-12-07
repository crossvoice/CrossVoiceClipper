using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>S9 (sheet 93 case 3): an error shown at its action, followed by «Ver diagnóstico» when its help says the
/// details are in the diagnostics, so the user can open them without leaving the action. Set <see cref="Message"/>
/// instead of <c>Text</c>.</summary>
public sealed class ErrorTextBlock : TextBlock
{
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(nameof(Message), typeof(string), typeof(ErrorTextBlock),
        new PropertyMetadata(null, (d, _) => ((ErrorTextBlock)d).Build()));

    public string? Message { get => (string?)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

    /// <summary>Whether a message points to the diagnostics: its help names them («Diagnostics.Word»).</summary>
    public static bool PointsToDiagnostics(string? message) =>
        !string.IsNullOrEmpty(message) && message.Contains(Loc.Text("Diagnostics.Word"), StringComparison.CurrentCultureIgnoreCase);

    void Build()
    {
        Inlines.Clear();
        var message = Message;
        if (string.IsNullOrEmpty(message)) return;
        Inlines.Add(new Run(message));
        if (!PointsToDiagnostics(message)) return;
        var link = new Hyperlink(new Run(Loc.Text("Error.SeeDiagnostics")))
        {
            Foreground = (System.Windows.Media.Brush)FindResource("Clipper.Accent"),
            TextDecorations = null,
            Cursor = System.Windows.Input.Cursors.Hand,
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(link, "SeeDiagnostics");
        link.Click += (_, _) =>
        {
            if (Application.Current?.MainWindow?.DataContext is ShellViewModel shell && shell.ShowDiagnosticsCommand.CanExecute(null))
                shell.ShowDiagnosticsCommand.Execute(null);
        };
        Inlines.Add(new Run("  "));
        Inlines.Add(link);
    }
}
