using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CrossVoiceClipper.Desktop.Ui;

/// <summary>A piece of a sentence: plain words, a category's name, which keeps its own type, or a name on the screen, in bold (M7.1).</summary>
public sealed record TextPiece(string Text, bool Code = false, bool Bold = false);

/// <summary>M8: a text whose category names show in their own type, as the assistant's sheets draw them. <c>ui:RichText.Pieces</c> on a
/// TextBlock fills its inlines.</summary>
public static class RichText
{
    public static readonly DependencyProperty PiecesProperty = DependencyProperty.RegisterAttached(
        "Pieces", typeof(IReadOnlyList<TextPiece>), typeof(RichText), new PropertyMetadata(null, Changed));

    public static IReadOnlyList<TextPiece>? GetPieces(DependencyObject target) => (IReadOnlyList<TextPiece>?)target.GetValue(PiecesProperty);
    public static void SetPieces(DependencyObject target, IReadOnlyList<TextPiece>? value) => target.SetValue(PiecesProperty, value);

    static void Changed(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not TextBlock block) return;
        block.Inlines.Clear();
        foreach (var piece in e.NewValue as IReadOnlyList<TextPiece> ?? [])
        {
            var run = new Run(piece.Text);
            if (piece.Code)
            {
                run.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Mono");
                run.SetResourceReference(TextElement.ForegroundProperty, "Clipper.Accent");
            }
            if (piece.Bold) run.FontWeight = FontWeights.SemiBold;
            block.Inlines.Add(run);
        }
        // I3: an answer reads in its own direction, by its words, not by the category names in it.
        ContentDirection.Follow(block, string.Concat((e.NewValue as IReadOnlyList<TextPiece> ?? []).Where(p => !p.Code).Select(p => p.Text)));
    }
}
