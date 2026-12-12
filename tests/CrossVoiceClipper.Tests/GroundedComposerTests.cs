using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>D232: the grounded Compositor's pieces that need no model: what it shows of an inventory (long complete lines first, the glue
/// apart), the lines retrieved for an idea, the review's part, a line opening with the character's name, and the context chosen.</summary>
static class GroundedComposerTests
{
    /// <summary>A run of a phrase, its text as said and its key; <paramref name="phrase"/> is the whole phrase it was cut from.</summary>
    static (string Key, CutRun Run) Run(string text, string? phrase = null, int clean = 50)
    {
        var key = Composition.LineKey(text);
        return (key, new CutRun(Guid.Empty, "p", phrase ?? text, 0, key.Split(' ').Length - 1, text, key, 0, 1000, 0.9, clean));
    }

    static Inventory Inventory(params (string Key, CutRun Run)[] runs)
    {
        var words = runs.SelectMany(r => r.Key.Split(' ')).GroupBy(w => w).Select(g => new InventoryWord(g.Key, g.Key, g.Count(), true)).ToList();
        return new Inventory(words, runs.GroupBy(r => r.Key).ToDictionary(g => g.Key, g => (IReadOnlyList<CutRun>)g.Select(r => r.Run).ToList()));
    }

    public static void Register(TestRunner t)
    {
        t.Add("grounded composer material: long complete lines first and varied, scraps out, the glue apart (D232)", () =>
        {
            var inventory = Inventory(
                Run("Give me your wallet or I'll cut you!"),
                Run("I'm sorry I treated you so badly."),
                // Nearly the same words as the line above: left out for variety.
                Run("I'm so sorry I treated you so badly.", clean: 0),
                // A scrap of a longer phrase, and a run that is not a sentence (a comma at its end, cut from a longer phrase): not lines.
                Run("claw man", "Claw man is here to help."),
                Run("And with a huge amount of modesty,", "And with a huge amount of modesty, I'm the greatest!"),
                Run("Wait,"), Run("Fry,"), Run("Hooray!"), Run("so", "So what?"));
            var material = LlmPhraseComposer.BuildMaterial(inventory);
            var lines = material.Lines.Select(l => l.Text).ToList();
            Assert.Equal("Give me your wallet or I'll cut you!", lines[0], "the most characteristic first (content words, an exclamation)");
            Assert.True(lines.Contains("I'm sorry I treated you so badly.") && lines.Count == 2, "one of two near-identical lines: " + string.Join(" | ", lines));
            Assert.True(!lines.Contains("claw man") && !lines.Any(l => l.StartsWith("And with", StringComparison.Ordinal)), "no scraps");
            var glue = material.Glue.Select(g => g.Text).ToList();
            Assert.True(glue.Contains("Wait,") && glue.Contains("Fry,") && glue.Contains("Hooray!") && !glue.Contains("so") && !glue.Contains("claw man"),
                "vocatives, interjections and one-word answers: " + string.Join(" | ", glue));
        });

        t.Add("grounded composer retrieval: the runs holding an idea's words, more of them first, never glue or common words (D232)", () =>
        {
            var material = LlmPhraseComposer.BuildMaterial(Inventory(
                Run("Give me your wallet or I'll cut you!"),
                Run("Hand over your wallet."),
                Run("I'm the good Santa."),
                Run("Let's see who's been naughty."),
                Run("Wallet,"),
                Run("You are the best.")));
            var found = LlmPhraseComposer.Retrieve(material, "Santa robs the naughty kids of their wallet", "give me your wallet or i'll cut you").Select(r => r.Text).ToList();
            Assert.Equal("Give me your wallet or I'll cut you!", found[0], "the punchline's own words first");
            Assert.True(found.Contains("I'm the good Santa.") && found.Contains("Let's see who's been naughty.") && found.Contains("Hand over your wallet."),
                "the idea's words: " + string.Join(" | ", found));
            Assert.True(!found.Contains("Wallet,") && !found.Contains("You are the best."), "glue and lines sharing only common words stay out");
            Assert.Equal(0, LlmPhraseComposer.Retrieve(material, "you are the one", "").Count, "an idea of common words retrieves nothing");
        });

        t.Add("grounded composer: the review's part, a line opening with the character's name, the list's budget by context (D232)", () =>
        {
            Assert.True(LlmPhraseComposer.SplitPart("turn - it does not land") == ("turn", "it does not land"), "the part and the reason");
            Assert.True(LlmPhraseComposer.SplitPart("fake") == (null, "fake") && LlmPhraseComposer.SplitPart("bad - joke") == (null, "bad - joke"),
                "a reason without a known part is kept whole");
            var keys = new HashSet<string> { "bender", "i've grown far beyond", "how much is that in dollars", "bender is great" };
            Assert.Equal("i've grown far beyond how much is that in dollars",
                LlmPhraseComposer.WithoutOwnName("bender i've grown far beyond how much is that in dollars", "Bender", "a joke about money", keys), "the name taken off");
            Assert.Equal("bender i've grown far beyond", LlmPhraseComposer.WithoutOwnName("bender i've grown far beyond", "Bender", "a joke about Bender", keys),
                "kept when the request names the character");
            Assert.Equal("bender", LlmPhraseComposer.WithoutOwnName("bender", "Bender", "a joke", keys), "a line that is only the name is kept");
            Assert.Equal(LlmPhraseComposer.SampleChars, LlmPhraseComposer.ListChars(8192, Composition.LinesAsked), "8,192 tokens: the short sample's size");
            Assert.Equal(48000, LlmPhraseComposer.ListChars(32768, Composition.LinesAsked), "32,768 tokens: the long list's full budget");
        });

        t.Add("language model context: 32,768 tokens down to the model's own; a remembered one for the same card only; the card's reserve (D232)", () =>
        {
            Assert.True(LlmContext.Candidates(4096, null).SequenceEqual([32768, 16384, 8192, 4096]), "from 32,768 down to 4,096");
            Assert.True(LlmContext.Candidates(4096, 8192).SequenceEqual([8192, 4096]), "from the one that fitted last time");
            Assert.True(LlmContext.Candidates(32768, null).SequenceEqual([32768]), "a model whose own context is already large");
            var stored = LlmContext.Store(16384, "NVIDIA GeForce RTX 5090", 34_000_000_000);
            Assert.Equal(16384, LlmContext.Remembered(stored, "NVIDIA GeForce RTX 5090", 34_000_000_000), "the same card");
            Assert.True(LlmContext.Remembered(stored, "NVIDIA GeForce RTX 4060", 8_000_000_000) is null && LlmContext.Remembered(null, "x", 1) is null, "another card, or none");
            Assert.True(LlmContext.Fits(34_000_000_000, 25_000_000_000), "9 GB left on a 34 GB card");
            Assert.True(!LlmContext.Fits(8_000_000_000, 4_500_000_000), "3.5 GB left on an 8 GB card is too little for the inference process");
            Assert.True(LlmContext.Fits(null, 4_500_000_000) && LlmContext.Fits(8_000_000_000, null), "unknown memory is accepted");
        });
    }
}
