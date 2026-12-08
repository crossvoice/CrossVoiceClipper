using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>S10 (102 B): a text whose replaced names («‹archivo 3›») show in the accent color, as the report form marks
/// them. <c>ui:TokenText.Text="{Binding Message}"</c> on a TextBlock fills its inlines.</summary>
public static class TokenText
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text", typeof(string), typeof(TokenText), new PropertyMetadata(null, Changed));

    public static string? GetText(DependencyObject target) => (string?)target.GetValue(TextProperty);
    public static void SetText(DependencyObject target, string? value) => target.SetValue(TextProperty, value);

    static void Changed(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not TextBlock block) return;
        block.Inlines.Clear();
        var text = e.NewValue as string ?? "";
        var from = 0;
        while (from < text.Length)
        {
            var open = text.IndexOf('‹', from);
            var close = open < 0 ? -1 : text.IndexOf('›', open + 1);
            if (open < 0 || close < 0)
            {
                block.Inlines.Add(new Run(text[from..]));
                break;
            }
            if (open > from) block.Inlines.Add(new Run(text[from..open]));
            var token = new Run(text[(open + 1)..close]);
            token.SetResourceReference(TextElement.ForegroundProperty, "Clipper.Accent");
            token.SetResourceReference(TextElement.BackgroundProperty, "Clipper.SelectedSoft");
            block.Inlines.Add(token);
            from = close + 1;
        }
    }
}
