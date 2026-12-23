using System.Windows;
using System.Windows.Controls;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>I3: a text a person or a model wrote, not Clipper (a question to the assistant, its answer, a clip's words), takes the direction most of
/// its letters are written in, as a browser's <c>dir="auto"</c> does: English inside an Arabic window reads left to right whole, with its final stop
/// at its end, and Arabic inside a Latin one right to left. A text without letters keeps the window's. <c>ui:ContentDirection.Text</c> on a TextBlock
/// sets its text and its direction.</summary>
public static class ContentDirection
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
        "Text", typeof(string), typeof(ContentDirection), new PropertyMetadata(null, Changed));

    public static string? GetText(DependencyObject target) => (string?)target.GetValue(TextProperty);
    public static void SetText(DependencyObject target, string? value) => target.SetValue(TextProperty, value);

    static void Changed(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not TextBlock block) return;
        var text = e.NewValue as string ?? "";
        block.Text = text;
        Follow(block, text);
    }

    /// <summary>Sets an element's direction from its text; none, the window's.</summary>
    public static void Follow(FrameworkElement element, string? text)
    {
        if (RightToLeft(text) is { } rtl) element.FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        else element.ClearValue(FrameworkElement.FlowDirectionProperty);
    }

    /// <summary>Whether most of a text's letters are Arabic's or Hebrew's; null for a text without letters.</summary>
    public static bool? RightToLeft(string? text)
    {
        int right = 0, left = 0;
        foreach (var c in text ?? "")
        {
            if (c is >= '\u0590' and <= '\u08FF' or >= '\uFB1D' and <= '\uFDFF' or >= '\uFE70' and <= '\uFEFF') right++;
            else if (char.IsLetter(c)) left++;
        }
        return right + left == 0 ? null : right > left;
    }
}
