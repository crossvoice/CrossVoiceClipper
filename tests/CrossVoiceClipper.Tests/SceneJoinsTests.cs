using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using static CrossVoiceClipper.Tests.ComposerTests;

namespace CrossVoiceClipper.Tests;

/// <summary>D317: the lines the automatic pass joins inside one scene: which parts can be joined, which are left out, and what the Library and the
/// Compositor do with them.</summary>
static class SceneJoinsTests
{
    static readonly Guid File = Guid.NewGuid();

    /// <summary>A phrase of the same file whose words are 300 ms each, from <paramref name="start"/>.</summary>
    static ScenePhrase Said(string id, long start, string text, long? previous = null, long? next = null, double sure = 0.9, long wordMs = 300)
    {
        var words = text.Split(' ').Select((w, i) => new PhraseWord(start + i * wordMs, start + (i + 1) * wordMs - 20, " " + w, sure)).ToList();
        return new ScenePhrase(id, File, text, words, previous, next);
    }

    static List<string> Lines(params ScenePhrase[] phrases) => [.. SceneJoins.Best(SceneJoins.Lines(SceneJoins.Sentences(phrases))).Select(l => $"{l.Kind}: {SceneJoins.Display(l)}").Order(StringComparer.Ordinal)];

    /// <summary>Where each part of a line is in its file, the whole shared word in both.</summary>
    static List<(long StartMs, long EndMs)> Edges(SceneLine line) =>
        [.. line.Parts.Select(p => (p.Sentence.Words[p.From].StartMs, p.Sentence.Words[Math.Min(p.To, p.Sentence.Words.Count - 1)].EndMs))];

    public static void Register(TestRunner t)
    {
        t.Add("scene sentences (D317): a phrase is split where a sentence ends, and one goes on into the next phrase only within a breath", () =>
        {
            var first = Said("a", 1000, "I am the cook. I am the man", null, 3700);
            var second = Said("b", 3700, "who killed him. Now go.", 3380, 9000);
            var sentences = SceneJoins.Sentences([first, second]);
            Assert.True(sentences.Select(s => s.Key).SequenceEqual(["i am the cook", "i am the man who killed him", "now go"]), string.Join(" | ", sentences.Select(s => s.Key)));
            Assert.True(sentences[1] is { StartMs: 2200, PhraseId: "a", PreviousEnd: 2180, NextStart: 4600 } && sentences[2].NextStart == 9000,
                $"each one knows the words around it: {sentences[1]}");
            // Somebody speaks in between, or it is another moment: two sentences without an end.
            var other = SceneJoins.Sentences([first with { NextStart = 3400 }, second]);
            Assert.True(other.Select(s => s.Key).SequenceEqual(["i am the cook", "i am the man", "who killed him", "now go"]) && !other[1].Ends && !other[2].Starts,
                "somebody else's words cut it: " + string.Join(" | ", other.Select(s => s.Key)));
            var later = SceneJoins.Sentences([first with { NextStart = 9000 }, Said("b", 9000, "who killed him.", 3080, null)]);
            Assert.True(later.Count == 3 && !later[1].Ends, "a long silence cuts it too");
        });

        t.Add("scene joins with a pause (D317): whole sentences of one scene, sure words, not said in a row", () =>
        {
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "You need me.")).SequenceEqual(["pause: I am the cook. You need me."]), "two sentences of a scene");
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 3000, "You need me.")).Count == 0, "said in a row: a line the character said");
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 60_000, "You need me.")).Count == 0, "another moment");
            Assert.True(Lines(Said("a", 1000, "I am the cook,"), Said("b", 8000, "You need me.")).Count == 0, "the first one does not end");
            Assert.True(Lines(Said("a", 1000, "and I am the cook."), Said("b", 8000, "You need me.")).Count == 0, "the first one starts half way");
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "You need me.", sure: 0.3)).Count == 0, "words the transcription is not sure of");
            Assert.True(Lines(Said("a", 1000, "Get out."), Said("b", 8000, "You need me.")).Count == 0, "too short to be the first part");
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "I am the cook!")).Count == 0, "the same sentence twice");
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "You need me."), Said("c", 90_000, "I am the cook. You need me."))
                .All(l => l != "pause: I am the cook. You need me."), "said in a row somewhere else");
        });

        t.Add("scene lines (D317): one the model finds no category for takes the one of a phrase of its own", () =>
        {
            // «I am the cook. You need me now.» from 1000 and 8000, 300 ms a word.
            var line = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "I am the cook.", 700, 2600), Said("b", 8000, "You need me now.", 7700, 9400)])).Single();
            string? Of(params (long Start, long End, string Category)[] clips) => SceneJoins.Inherited(line, clips.Select(c => (File, c.Start, c.End, c.Category)));
            Assert.Equal("yes", Of((950, 2300, "yes")), "a whole sentence");
            Assert.Equal("no", Of((7950, 9300, "no"), (1000, 1500, "yes")), "two words of eight are not enough");
            Assert.True(Of((8000, 8850, "no")) is null, "three of eight neither");
            Assert.True(Of((300, 2300, "yes")) is null, "one that starts in the phrase before is of more than this line");
            Assert.True(Of() is null && SceneJoins.Inherited(line, [(Guid.NewGuid(), 950, 2300, "yes")]) is null, "nor one of another file");
            // Joined inside «need»: only the words the line keeps count.
            var word = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "I know you need a rest."), Said("b", 20_000, "They never need any help from me.")])).First(l => l.Kind == SceneJoinKinds.Word && l.FirstEnd == 3);
            Assert.Equal("help", SceneJoins.Inherited(word, [(File, 20_550, 22_100, "help")]), "«need any help from me», kept whole");
            Assert.True(SceneJoins.Inherited(word, [(File, 20_000, 22_100, "help")]) is null, "with «They never», which the line does not say");
        });

        t.Add("scene joins in other scripts (D317): a sentence ends with its own marks, and nothing is put between words written without spaces", () =>
        {
            ScenePhrase Together(string id, long start, params string[] words) => new(id, File, string.Concat(words),
                words.Select((w, i) => new PhraseWord(start + i * 300, start + (i + 1) * 300 - 20, w, 0.9)).ToList(), null, null);
            var lines = Lines(Together("a", 1000, "我", "现在", "要", "钱", "了。"), Together("b", 9000, "把", "你的", "钱", "给", "我！"));
            Assert.True(lines.SequenceEqual(["pause: 我现在要钱了。把你的钱给我！", "word: 我现在要钱给我！", "word: 把你的钱了。", "word: 把你的钱给我现在要钱了。"]), string.Join(" | ", lines));
            Assert.True(SceneJoins.EndsSentence("है।") && SceneJoins.EndsSentence("هنا؟") && SceneJoins.EndsSentence("だ。」") && SceneJoins.EndsSentence("home.") && !SceneJoins.EndsSentence("だ、"),
                "Hindi, Arabic and Japanese");
        });

        t.Add("scene joins (D317): hours without a full stop take no longer than the lines they give", () =>
        {
            var words = Enumerable.Range(0, 20_000).Select(i => "word" + i % 5_000).ToArray();
            var stream = Said("a", 1000, "You want " + string.Join(' ', words) + " now.", wordMs: 1);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Assert.True(SceneJoins.Lines(SceneJoins.Sentences([stream, Said("b", 22_000, "You want word3 back.")])).Count > 0 && clock.ElapsedMilliseconds < 3_000,
                $"{clock.ElapsedMilliseconds} ms");
        });

        t.Add("scene joins in a word (D317): the line changes from one sentence to the other in a word both have, and says nothing already said", () =>
        {
            var a = Said("a", 1000, "You have the money now.");
            var b = Said("b", 30_000, "Bring my Money, to Jesse's house.");
            var lines = Lines(a, b);
            Assert.True(lines.SequenceEqual(["pause: You have the money now. Bring my Money, to Jesse's house.", "word: Bring my Money now.", "word: You have the money, to Jesse's house."]),
                "from each one to the other: " + string.Join(" | ", lines));
            var line = SceneJoins.Lines(SceneJoins.Sentences([a, b])).Single(l => l.Kind == SceneJoinKinds.Word && l.FirstEnd == 3);
            Assert.True(line is { FirstKey: "you have the", SecondKey: "money to jesse's house", FirstEnd: 3, SecondStart: 2, FirstText: "You have the", SecondText: "money, to Jesse's house." },
                $"written as the first one has the word, with the second one's mark: {line.FirstText} + {line.SecondText}");
            Assert.True(Lines(a, b, Said("c", 50_000, "Well, you have the money to Jesse's house, right?")).All(l => l != "word: You have the money, to Jesse's house."),
                "part of something the character said");
            var both = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "You want the money now."), Said("b", 9000, "Bring the money to me.")])).Where(l => l.Key == "you want the money to me").ToList();
            Assert.True(both.Count == 2 && SceneJoins.Best([both[0] with { Cost = 6 }, both[1] with { Cost = 4 }]).Single().FirstEnd == both[1].FirstEnd,
                "two shared words in a row are one line, joined in the one that sounds best");
            Assert.True(Lines(a, Said("b", 70_000, "Bring the money to my house.")).All(l => !l.StartsWith("word", StringComparison.Ordinal)), "more than a minute apart: another scene");
            Assert.True(Lines(Said("a", 1000, "The money is here."), Said("b", 9000, "My money went away.")).All(l => !l.StartsWith("word", StringComparison.Ordinal)),
                "with one word before the shared one, it is the second sentence");
        });

        t.Add("scene joins (D320): a word said alone goes before or after a sentence; not one left hanging, nor another; and «Mr.» ends no sentence", () =>
        {
            var lines = Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "Absolutely."), Said("c", 20_000, "Never."));
            Assert.True(lines.SequenceEqual(["pause: Absolutely. I am the cook.", "pause: I am the cook. Absolutely.", "pause: I am the cook. Never.", "pause: Never. I am the cook."]), string.Join(" | ", lines));
            var orders = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "I am the cook."), Said("b", 8000, "Absolutely."), Said("d", 16_000, "You are the boss.")]));
            Assert.True(orders.Count(l => l.HasAlone) == 4 && orders.Where(l => l.HasAlone).Select(SceneJoins.Once).Distinct().Count() == 2
                && orders.Where(l => !l.HasAlone).All(l => SceneJoins.Once(l) == l.Key), "one of the two orders is made: " + string.Join(" | ", orders.Select(SceneJoins.Display)));
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "I...")).Count == 0 && Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "I…")).Count == 0, "left hanging");
            Assert.True(Lines(Said("a", 1000, "I am the cook."), Said("b", 8000, "No.", wordMs: 150)).Count == 0, "too short to be heard as a word");
            Assert.True(Lines(Said("a", 1000, "I am the cook. Absolutely.")).Count == 0, "said in a row");
            Assert.True(SceneJoins.Sentences([Said("a", 1000, "I talked to Mr. White today. He said no.")]).Select(s => s.Key).SequenceEqual(["i talked to mr white today", "he said no"]), "a title");
        });

        t.Add("scene lines of more parts (D320): a sentence entered by one join and left by the next, with something of its own between, and all alike", () =>
        {
            var said = new[]
            {
                Said("a", 1000, "You have the money now."), Said("b", 12_000, "Bring the car to my house tonight."), Said("c", 25_000, "They left my friends alone."), Said("d", 40_000, "I am the cook."),
            };
            var sentences = SceneJoins.Sentences(said);
            var known = new SceneJoins.Said(sentences);
            var joins = SceneJoins.Lines(sentences, default, known);
            List<SceneLine> Longer(Func<SceneSentence, SceneSentence, bool>? alike = null) => SceneJoins.Longer(joins, known, alike ?? ((_, _) => true), 3);
            SceneLine Of(string text) => Longer().FirstOrDefault(l => SceneJoins.Display(l) == text) ?? throw new Exception($"«{text}» is not among: " + string.Join(" | ", Longer().Select(SceneJoins.Display)));
            var line = Of("You have the car to my friends alone.");
            Assert.True(line.Parts.Select(p => (p.Text.Trim(), p.Key, p.Join)).SequenceEqual([("You have", "you have", null), ("the car to", "the car to", SceneJoinKinds.Word), ("my friends alone.", "my friends alone", SceneJoinKinds.Word)])
                && line.Key == "you have the car to my friends alone" && line.Sentences.Select(s => s.PhraseId).SequenceEqual(["a", "b", "c"]), "each part and how it is joined: " + string.Join(" | ", line.Parts));
            Assert.True(Of("You have the car to my house tonight. I am the cook.").Parts.Select(p => p.Join).SequenceEqual([null, SceneJoinKinds.Word, SceneJoinKinds.Pause]), "inside a word and then a pause");
            Assert.True(Of("You have the money now. Bring the car to my friends alone.").Parts[1].Text.Trim() == "Bring the car to", "a pause and then inside a word");
            Assert.True(Of("You have the money now. Bring the car to my house tonight. I am the cook.").Parts.Count == 3, "two pauses");
            Assert.True(Longer().All(l => l.Parts.Count == 3 && l.Parts.Select(p => p.Sentence.Key).Distinct().Count() >= 2 && l.Parts.Sum(p => p.To - p.From) <= SceneJoins.MaxLongWords), "never too long");
            var four = SceneJoins.Longer(joins, known, (_, _) => true).Where(l => l.Parts.Count == 4).Select(SceneJoins.Display).ToList();
            Assert.True(four.Contains("You have the car to my friends alone. I am the cook.") && SceneJoins.MaxParts == 4, "four at most: " + string.Join(" | ", four));
            var apart = SceneJoins.Longer(joins, known, (x, y) => (x.PhraseId, y.PhraseId) is not (("a", "d") or ("d", "a"))).Where(l => l.Parts.Count == 4).ToList();
            Assert.True(apart.Count > 0 && apart.All(l => l.Sentences.ToList() is var s && Enumerable.Range(0, 4).All(i => Enumerable.Range(0, 4).All(j => j - i < 2 || (s[i].PhraseId, s[j].PhraseId) is not (("a", "d") or ("d", "a"))))),
                "every two that do not touch are heard too");
            Assert.True(SceneJoins.AnyOrder("you know i am") == SceneJoins.AnyOrder("i am you know") && SceneJoins.AnyOrder("you know") != SceneJoins.AnyOrder("you know you"), "the same words in another order");
            // The sentences that do not touch are heard too.
            var ends = SceneJoins.Ends(joins, 3);
            Assert.True(ends.Any(e => (e.First.PhraseId, e.Second.PhraseId) == ("a", "c")) && ends.All(e => e.First.StartMs < e.Second.StartMs) && SceneJoins.Ends(joins).Any(e => (e.First.PhraseId, e.Second.PhraseId) == ("a", "d")), "the ones to compare, each pair once");
            Assert.True(Longer((x, y) => (x.PhraseId, y.PhraseId) is not (("a", "c") or ("c", "a"))).All(l => SceneJoins.Display(l) != "You have the car to my friends alone."), "the first and the last do not sound alike");
            // Nothing of the second one but the shared words is three sentences for nothing.
            var close = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "You have the money now."), Said("b", 12_000, "Bring the my house tonight."), Said("c", 25_000, "They left my friends alone.")]));
            Assert.True(SceneJoins.Longer(close, new SceneJoins.Said([]), (_, _) => true).All(l => l.Key != "you have the my friends alone"), "a word cut out of its sentence");
            var tight = joins.Select(j => j.Kind == SceneJoinKinds.Word ? j with { Cut = (j.First.Words[j.FirstEnd].StartMs / 1000.0, (j.First.PhraseId, j.Second.PhraseId) == ("a", "b") ? 13.05 : j.Second.Words[j.SecondStart].StartMs / 1000.0) } : j).ToList();
            Assert.True(SceneJoins.Longer(tight, known, (_, _) => true).All(l => l.Key != "you have the car to my friends alone"), "nor with less than 180 ms between the two cuts");
        });

        t.Add("scene lines of three parts (D320): back to the same sentence only further on in it; none already said, nor a sentence with less in it", () =>
        {
            var a = Said("a", 1000, "I just had to spend another second in that house.");
            var b = Said("b", 14_000, "You had to leave another man there.");
            List<string> Longer(params ScenePhrase[] phrases)
            {
                var sentences = SceneJoins.Sentences(phrases);
                var known = new SceneJoins.Said(sentences);
                return [.. SceneJoins.Longer(SceneJoins.Lines(sentences, default, known), known, (_, _) => true).Select(SceneJoins.Display)];
            }
            var lines = Longer(a, b);
            Assert.True(lines.Contains("I just had to leave another second in that house."), "there and back: " + string.Join(" | ", lines));
            Assert.True(lines.All(l => l.StartsWith("I just", StringComparison.Ordinal) ? l.EndsWith("house.", StringComparison.Ordinal) : l.EndsWith("there.", StringComparison.Ordinal)), "only between two words, further on");
            Assert.True(Longer(a, b, Said("c", 80_000, "I just had to leave another second in that house, you know.")).All(l => l != "I just had to leave another second in that house."), "already said");
            var less = Longer(Said("a", 1000, "I want the very big red car now."), Said("b", 14_000, "Take the big car away."));
            Assert.True(less.All(l => l != "I want the big car now."), "its own sentence with less in it: " + string.Join(" | ", less));
        });

        t.Add("scene lines of three parts (D320): the ones read have a place of their own, by turns of how they are joined, and no sentence in too many", () =>
        {
            var sentences = SceneJoins.Sentences([Said("a", 1000, "You have the money now."), Said("b", 12_000, "Bring the car to my house.")]);
            SceneLine Pair(string kind, string key, double cost) => new(kind, sentences[0] with { Keys = [key, "x"] }, 2, sentences[1], 2, "", "") { Cost = cost };
            SceneLine Three(string first, string second, string key, double cost) => Pair(first, key, cost) with { Then = Pair(second, key + "2", 0) };
            var many = Enumerable.Range(0, 5).SelectMany(i => new[] { Three("word", "word", $"ww{i}", 9 + i), Three("pause", "pause", $"pp{i}", i), Three("word", "pause", $"wp{i}", 5 + i) }).ToList();
            Assert.True(SceneJoins.Varied(many, 4).Select(l => l.Key.Split(' ')[0]).SequenceEqual(["ww0", "wp0", "pp0", "ww1"]), "by turns: " + string.Join(" | ", SceneJoins.Varied(many, 4).Select(l => l.Key)));
            var same = Enumerable.Range(0, 40).Select(i => Three("word", "word", $"ww{i}", i) with { First = sentences[0] }).ToList();
            Assert.True(SceneJoins.Varied(same.Select((l, i) => l with { Second = sentences[1] with { Keys = [$"k{i}", "to", "my", "house"] }, SecondStart = 0 })).Count == SceneJoins.MaxLongPerSentence, "a sentence in twelve at most");
            var best = SceneJoins.Best([Pair("word", "w", 1), Pair("pause", "p", 1), .. many], 1);
            Assert.True(best.Count == 1 + SceneJoins.MaxLongPerSentence && best[0].Then is null, "the pairs' limit is not theirs");
            var line = Three("pause", "word", "k", 1);
            Assert.True(SceneJoins.ReadsWell(Pair("pause", "p", 1), 7) && !SceneJoins.ReadsWell(line, 7) && SceneJoins.ReadsWell(line, 8), "and have to read better than a pause");
        });

        t.Add("scene joins by ear (D317): the limits heard, the best join of a text, both kinds within the most that are read", () =>
        {
            var pause = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "I am the cook."), Said("b", 8000, "You need me.")])).Single();
            Assert.True(SceneJoins.Fitting(pause, new ScenePhraseFit(6.5, 4, 5, 5)) is { Cost: 15.5 } && SceneJoins.Fitting(pause, new ScenePhraseFit(6.6, 0, 0, 0)) is null
                && SceneJoins.Fitting(pause, new ScenePhraseFit(0, 4.1, 0, 0)) is null && SceneJoins.Fitting(pause, new ScenePhraseFit(0, 0, 5.1, 0)) is null
                && SceneJoins.Fitting(pause, new ScenePhraseFit(0, 0, 0, 5.1)) is null && SceneJoins.Fitting(pause, (ScenePhraseFit?)null) is null, "each limit of a pause");
            var word = SceneJoins.Lines(SceneJoins.Sentences([Said("a", 1000, "You have the money now."), Said("b", 30_000, "Bring my money to the house.")]))
                .Single(l => l.Kind == SceneJoinKinds.Word && l.Key.StartsWith("you have the money", StringComparison.Ordinal));
            Assert.True(SceneJoins.Fitting(word, new SceneWordFit(8.1, 1.9, 30.7, 2.5)) is { Voiced: true, Cut: (1.9, 30.7) } && SceneJoins.Fitting(word, new SceneWordFit(8.2, 1, 2, 0)) is null
                && SceneJoins.Fitting(word, new SceneWordFit(5, 1, 2, 2.6)) is null && SceneJoins.Fitting(word, new SceneWordFit(5, 1, 2, null)) is { Voiced: false }, "each limit of a word");
            var good = SceneJoins.Fitting(word, new SceneWordFit(5, 1.9, 30.7, 0.5))!;
            SceneJoinResult Made(double a, double b, double? like, bool runsOn = false) => new([a, b], [like], runsOn, [(0, 1), (1, 2)]);
            Assert.True(SceneJoins.Fault(good, Made(2, 1.9, 0.5)) is null && SceneJoins.Fault(good, Made(0, 2.1, 0.9)) == ComposeOutcomes.Noisy
                && SceneJoins.Fault(good, Made(0, 0, 0.49)) == ComposeOutcomes.Join && SceneJoins.Fault(good with { Voiced = false }, Made(0, 0, 0.1)) is null
                && SceneJoins.Fault(pause, Made(0, 0, null, true)) == ComposeOutcomes.Join, "noise and joins that would be heard are left out");
            var longer = pause with { Then = good };
            SceneJoinResult Three(double noise, double like) => new([0, noise, 0], [null, like], false, [(0, 1), (1, 2), (2, 3)]);
            Assert.True(SceneJoins.Fault(longer, Three(0, 0.5)) is null && SceneJoins.Fault(longer, Three(2.1, 0.9)) == ComposeOutcomes.Noisy && SceneJoins.Fault(longer, Three(0, 0.49)) == ComposeOutcomes.Join,
                "in a line of three parts, each part and each join (D320)");
            var best = SceneJoins.Best([good with { Cost = 7 }, good with { Cost = 3 }, pause with { Cost = 9 }]);
            Assert.True(best.Count == 2 && best[0].Cost == 3, "one join per text, the best one");
            var many = Enumerable.Range(0, 13).Select(i => new SceneLine(i < 10 ? SceneJoinKinds.Word : SceneJoinKinds.Pause, good.First with { Keys = [$"w{i}", "x"] }, 2, good.Second, 2, "", "") { Cost = i }).ToList();
            var few = SceneJoins.Best(many, 8);
            Assert.True(few.Count(l => l.Kind == SceneJoinKinds.Word) == 5 && few.Count(l => l.Kind == SceneJoinKinds.Pause) == 3, "a kind with few leaves its place to the other");
        });

        t.Add("scene joins heard again (D317): the same words however they are written, one letter in six at most", () =>
        {
            Assert.True(SceneJoins.StillSays("I'm gonna be all right.", "I'm gonna be alright"), "written together");
            Assert.True(SceneJoins.StillSays("You have to bring me the money now.", "You have to bring me a money now."), "one word of eight");
            Assert.True(!SceneJoins.StillSays("Bring me the money.", "Bring me money."), "one word of four is missing");
            Assert.True(!SceneJoins.StillSays("I need you to go home.", "I need you home."), "two short ones");
            Assert.True(!SceneJoins.StillSays("Bring me the money.", ""), "nothing heard");
        });

        t.Add("scene pause (D317): the median between two sentences the character says in a row, or a usual one with too few", () =>
        {
            var phrases = new List<ScenePhrase>();
            for (var i = 0; i < 24; i++)
            {
                // Pairs 100, 200, … apart; the next pair, far away.
                var at = i * 20_000L;
                var gap = 100 + i * 25;
                phrases.Add(Said($"a{i}", at, "I said that.", null, at + 880 + gap));
                phrases.Add(Said($"b{i}", at + 880 + gap, "I did.", at + 880, null));
            }
            Assert.Equal(400L, SceneJoins.UsualPause(phrases), "the middle one");
            Assert.Equal(SceneJoins.DefaultPauseMs, SceneJoins.UsualPause(phrases.Take(8)), "too few to know");
            Assert.Equal(500L, SceneJoins.UsualPause(phrases.Skip(24)), "never longer than half a second");
        });

        // ------------------------------------------------------------------ through the Engine
        t.Add("scene lines (D317): asked, made and listened to once; what the model, the noise, the join or the words leave out is never made again", () =>
        {
            using var c = new Composing(perCategory: 100, composition: true);
            c.Composer.Senses = line => line.Contains("handsomely", StringComparison.Ordinal) ? 6 : 9;
            c.S.Audio.Joins = line => new SceneJoinResult([line.Text.Contains("home", StringComparison.Ordinal) ? 3 : 0.1, 0.1], [0.9], false, Edges(line));
            c.S.Audio.Hears = text => text.StartsWith("Follow me right now. Thanks", StringComparison.Ordinal) ? "Follow me." : text;
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var lines = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).Select(x => x.Text).Order(StringComparer.Ordinal).ToList();
            Assert.True(lines.SequenceEqual(["Follow me right now. Stay away from the ship over there.", "Thanks for the best ship over there."]), string.Join(" | ", lines));
            var log = c.Engine.GetComposerConsole(c.Project).Entries.SelectMany(e => e.Lines).GroupBy(l => l.Outcome).ToDictionary(g => g.Key, g => g.Count());
            Assert.True(log.GetValueOrDefault(ComposeOutcomes.LowScore) == 11 && log.GetValueOrDefault(ComposeOutcomes.Reads) > 0 && log.GetValueOrDefault(ComposeOutcomes.Fits) > 0
                && log.GetValueOrDefault(ComposeOutcomes.NoCategory) > 0 && log.GetValueOrDefault(ComposeOutcomes.Noisy) == 9 && log.GetValueOrDefault(ComposeOutcomes.Heard) == 1
                && log.GetValueOrDefault(ComposeOutcomes.Used) == 2 && log.GetValueOrDefault(ComposeOutcomes.Inventory) == 5, "«Ver el modelo» says what happened to each: " + string.Join(", ", log));
            var (judged, joined, compared) = (c.Composer.Judged.Count, c.S.Audio.Joined.Count, c.S.Audio.Compared.Count);
            // D319: the ones the Library has no place for are made too, for the Compositor's inventory.
            Assert.True(joined == log[ComposeOutcomes.Reads] && c.S.Audio.Joined.Select(j => j.Line.Key).Distinct().Count() == joined, $"each line that reads well made once: {joined}");
            List<string> Inventory() => c.Engine.GetInventory(c.Project, c.Mando).Phrases!.Where(p => p.Join is not null).Select(p => p.Text).Order(StringComparer.Ordinal).ToList();
            Assert.True(joined == 17 && Inventory().Count == 2 + 5 && Inventory().Contains("Thanks for the ship over there."),
                $"and the good ones stay there: {string.Join(", ", log)} {string.Join(" | ", Inventory())}");
            // A rejected line frees its place: the pass looks again and finds nothing new to read or make.
            void Reject(string text)
            {
                c.Engine.RejectClip(c.Project, c.Engine.GetClips(c.Project).Clips.Single(x => x.Composed && x.Text == text).Id);
                c.WaitComposed();
            }
            Reject("Follow me right now. Stay away from the ship over there.");
            Assert.True(c.Composer.Judged.Count == judged && c.S.Audio.Joined.Count == joined && c.S.Audio.Compared.Count == compared, "nothing is read, made or compared again");
            Assert.True(!Inventory().Contains("Follow me right now. Stay away from the ship over there."), "a rejected line is not offered in the Compositor either");
            // With the other, the line nearly the same as it, which it kept out, takes its place, with the sound the inventory has (D319).
            Reject("Thanks for the best ship over there.");
            c.S.WaitUntil(() => c.Engine.GetClips(c.Project).Clips.Any(x => x.Composed && x.Text == "Thanks for the ship over there."), "the one it kept out");
            c.WaitComposed();
            Assert.True(c.Composer.Judged.Count == judged && c.S.Audio.Joined.Count == joined && c.S.Audio.Compared.Count == compared, "nothing is made or read again");
            Assert.True(Inventory().Contains("Thanks for the ship over there.") && !Inventory().Contains("Thanks for the best ship over there."), "and is still one of the inventory");
        });

        t.Add("scene lines (D317): what fails or gets no answer is left for the next start, and the others are made", () =>
        {
            using var c = new Composing(perCategory: 100, composition: true);
            c.Composer.Senses = line => line.Contains("handsomely", StringComparison.Ordinal) ? -1 : 9;
            c.S.Audio.Joins = line => line.Text.StartsWith("Follow me right now. Thanks", StringComparison.Ordinal) ? throw new ClipperException(ErrorCodes.ExtractionFailed, "fake")
                : new SceneJoinResult([0.1, 0.1], [0.9], false, Edges(line));
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var lines = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).Select(x => x.Text).ToList();
            Assert.True(lines.Contains("Follow me right now. Stay away from the ship over there.") && !lines.Any(l => l.StartsWith("Follow me right now. Thanks", StringComparison.Ordinal)),
                "the others are there: " + string.Join(" | ", lines));
            Assert.True(!lines.Any(l => l.Contains("handsomely", StringComparison.Ordinal)), "one the model said nothing about is not made");
            var stored = ProjectStore.ReadSetting(c.S.W.ProjectFolder, $"composition_scene:{c.Mando:N}")!;
            Assert.True(!stored.Contains("handsomely", StringComparison.Ordinal) && !stored.Contains("Fail", StringComparison.OrdinalIgnoreCase), "and nothing is written down about it");

            // When every line fails it is not the lines: the character waits, and the pass ends.
            using var all = new Composing(perCategory: 100, composition: true);
            all.S.Audio.Joins = _ => throw new ClipperException(ErrorCodes.ExtractionFailed, "fake");
            all.Engine.StartExtraction(all.Project);
            all.S.WaitDone();
            all.WaitComposed();
            Assert.True(all.Engine.GetClips(all.Project).Clips.All(x => !x.Composed), "nothing made");
        });

        t.Add("scene lines (D317): a line whose phrase is published with its character and doubtful in another clip is made once and stays", () =>
        {
            using var c = new Composing(perCategory: 100, composition: false);
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            var folder = c.S.W.ProjectFolder;
            var clip = ProjectStore.ReadClips(folder).First(k => k.VoiceId == c.Mando && k.PhraseIds.Count > 0);
            Assert.True(clip.State == ClipState.Published, "a sure voice");
            // The same phrase in another clip that waits with «Voz dudosa».
            using (var db = SqliteStore.Open(ProjectStore.DatabasePath(folder)))
            {
                var columns = new List<string>();
                using (var read = db.CreateCommand())
                {
                    read.CommandText = "SELECT name FROM pragma_table_info('clips');";
                    using var rows = read.ExecuteReader();
                    while (rows.Read()) columns.Add(rows.GetString(0));
                }
                var values = columns.Select(n => n switch { "id" => "'doubtful'", "state" => "'Pending'", "reasons" => "'voice'", _ => n });
                SqliteStore.Execute(db, $"INSERT INTO clips ({string.Join(", ", columns)}) SELECT {string.Join(", ", values)} FROM clips WHERE id = '{clip.Id}';");
            }
            var settings = c.Engine.GetProcessingSettings();
            c.Engine.SetProcessingSettings(settings with { Composition = true });
            c.WaitComposed();
            var made = ProjectStore.ReadComposed(folder).Where(x => x.Pieces.Any(p => clip.PhraseIds.Contains(p.PhraseId))).ToList();
            Assert.True(made.Count > 0 && c.S.Audio.Joined.Select(j => j.Line.Key).Distinct().Count() == c.S.Audio.Joined.Count, $"{made.Count} lines with it, each made once");
        });

        t.Add("scene lines (D317): «Volver a componer» while the files are measured is not lost, and renaming the project does not wait for them", () =>
        {
            using var c = new Composing();
            using var measuring = new ManualResetEventSlim();
            var held = new TaskCompletionSource();
            c.S.Audio.Measuring = cancellation => { measuring.Set(); return held.Task.WaitAsync(cancellation); };
            c.Engine.StartExtraction(c.Project);
            Assert.True(measuring.Wait(TimeSpan.FromSeconds(30)), "measuring");
            measuring.Reset();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            c.Engine.RenameProject(c.Project, "Another name");
            Assert.True(clock.ElapsedMilliseconds < 2_500, $"renamed at once: {clock.ElapsedMilliseconds} ms");
            Assert.True(measuring.Wait(TimeSpan.FromSeconds(30)), "the step is done again after");
            c.Engine.Recompose(c.Project);
            held.SetResult();
            c.WaitComposed();
            var lines = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).ToList();
            Assert.True(lines.Count > 0, "its lines are made");

            // Approved with another character, its place is looked at again, and it still plays as it was made.
            var line = lines.First(l => l.Pieces!.Count == 2);
            var other = c.Engine.AddVoice(c.Project, new VoiceCreateRequest("Other")).Id;
            var refs = line.Pieces!.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key)).ToList();
            c.Engine.SaveClipAsync(c.Project, line.Id, new ClipSaveRequest(0, line.DurationMs, null, [new ClipFragmentRequest(other, line.CategoryId)], null), CancellationToken.None).GetAwaiter().GetResult();
            var cuts = c.S.Audio.RawCuts.Count;
            Assert.True(c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(other, refs, ComposedOrigin.Request, null), CancellationToken.None).GetAwaiter().GetResult().Length
                == line.DurationMs * 96 && c.S.Audio.RawCuts.Count == cuts, "its master, not a montage of its parts");
        });

        t.Add("scene lines (D317): one piece of audio, played, exported and evened as such; no other takes nor edges; its parts can go to the Compositor", () =>
        {
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var clip = c.Engine.GetClips(c.Project).Clips.First(x => x.Composed && x.Pieces![1].Join == SceneJoinKinds.Word);
            Assert.True(clip.Pieces!.Count == 2 && clip.Pieces[0].Join is null && clip.Pieces.All(p => p.Takes.Count == 1 && p.Take == 0 && p.ItemId == c.Item), "two parts, one take each");
            Assert.Equal("ship over there", clip.Pieces[1].Key, "the shared word is the second part's");
            var refs = clip.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key)).ToList();
            var cuts = c.S.Audio.RawCuts.Count;
            byte[] Play(params ComposedPieceRef[] pieces) => c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(c.Mando, pieces, ComposedOrigin.Request, null),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(Play([.. refs]).Length == clip.DurationMs * 96 && c.S.Audio.RawCuts.Count == cuts, "the whole line is its master, not a montage of its parts");
            Assert.True(Play(refs[0]).Length > 0 && c.S.Audio.RawCuts.Count == cuts + 1, "one part alone is cut from its file");
            // Sent back as it is, it is the same clip; with other edges, it is refused.
            Assert.True(c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, refs, ComposedOrigin.Request, null), CancellationToken.None).GetAwaiter().GetResult()
                .Produced.SequenceEqual([clip.Id]), "the same line");
            Assert.True(c.Engine.SetComposedPiecesAsync(c.Project, clip.Id, new ComposedPiecesRequest(refs), CancellationToken.None).GetAwaiter().GetResult().Produced.SequenceEqual([clip.Id]), "unchanged");
            Assert.Fails(ErrorCodes.ClipEditInvalid, () => c.Engine.SetComposedPiecesAsync(c.Project, clip.Id,
                new ComposedPiecesRequest([refs[0], refs[1] with { EndMs = refs[1].EndMs + 100 }]), CancellationToken.None).GetAwaiter().GetResult());
            c.Engine.RejectClip(c.Project, clip.Id);
            Assert.True(c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, refs, ComposedOrigin.Request, null), CancellationToken.None).GetAwaiter().GetResult()
                .Library.Clips.Single(x => x.Id == clip.Id).State == ClipState.Pending, "asked for again, it waits again");
            // In the Compositor its parts are pieces like the others, joined as they always were.
            var other = c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, [refs[1], refs[0]], ComposedOrigin.Typed, null), CancellationToken.None)
                .GetAwaiter().GetResult();
            Assert.True(other.Library.Clips.Single(x => x.Id == other.Produced.Single()).Pieces!.All(p => p.Join is null), "a line of the Compositor");
        });

        t.Add("inventory (D319): the lines joined inside a scene are played, typed and joined to others from the Compositor, with their own sound", () =>
        {
            using var c = new Composing();
            // No category takes any line: none of them can go to the Library.
            c.S.Classifier.FitsNone = true;
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var folder = c.S.W.ProjectFolder;
            Assert.True(c.Engine.GetClips(c.Project).Clips.All(x => !x.Composed), "nothing in the Library");
            var inventory = c.Engine.GetInventory(c.Project, c.Mando);
            var rows = inventory.Phrases!.Where(p => p.Join is not null).ToList();
            Assert.True(rows.Count > 3 && inventory.Joined == rows.Count && inventory.Phrases!.Count == inventory.Runs + rows.Count, $"{rows.Count} more in the list, counted apart");
            Assert.True(inventory.Version == c.Engine.GetComposer(c.Project).Characters.Single(x => x.VoiceId == c.Mando).Version, "a client knows when to read it again");
            var word = rows.Single(p => p.Text == "Thanks for the best ship over there.");
            var pause = rows.First(p => p.Join!.Places is [{ Kind: SceneJoinKinds.Pause }]);
            Assert.True(word.Join!.Places.Single() is { Kind: SceneJoinKinds.Word, Word: "ship" } && pause.Join!.Places[0].Word is null && word.Join.Pieces.Count == 2, $"how each is joined: {word.Join.Places[0]}");

            // ▶ plays its sound; it is cut and joined no more.
            var (cuts, joined) = (c.S.Audio.RawCuts.Count, c.S.Audio.Joined.Count);
            byte[] Play(IReadOnlyList<ComposedPieceRef> pieces) => c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(c.Mando, pieces, ComposedOrigin.Typed, null),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(Play(word.Join.Pieces).Length == word.Join.DurationMs * 96 && c.S.Audio.RawCuts.Count == cuts, "its own sound");

            // Typed, it is one piece of the line, though its words are more than a loose run's can be.
            ComposedLineDto Cover(string text) => c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, text));
            var alone = Cover(word.Text);
            Assert.True(alone.Missing.Count == 0 && alone.Pieces.Count == 2 && alone.Pieces[1].Join == SceneJoinKinds.Word && alone.Pieces.All(p => p.Takes.Count == 1), "its two parts, as one");
            var mixed = Cover(pause.Text + " thanks");
            Assert.True(mixed.Missing.Count == 0 && mixed.Pieces.Count == 3 && mixed.Pieces[1].Join == SceneJoinKinds.Pause && mixed.Pieces[2].Join is null, "and a loose piece after it");

            // «A la Biblioteca»: alone it goes with the sound it has; with others its sound is one of the montage's pieces.
            ClipDto Save(ComposedLineDto line)
            {
                var saved = c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key)).ToList(),
                    ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult();
                return saved.Library.Clips.Single(x => x.Id == saved.Produced.Single());
            }
            var clip = Save(alone);
            Assert.True(clip.State == ClipState.Pending && clip.CategoryId is null && clip.Text == word.Text && clip.DurationMs == word.Join.DurationMs && c.S.Audio.RawCuts.Count == cuts, "as it is");
            var both = Save(mixed);
            Assert.True(c.S.Audio.RawCuts.Count == cuts + 2 && both.Pieces!.Count == 3 && both.Pieces[2].Takes.Count >= 1 && both.DurationMs >= pause.Join!.DurationMs, "its sound and the loose piece, cut once each");
            Assert.True(c.S.Audio.Joined.Count == joined, "never joined again");
            var stored = ProjectStore.ReadComposedClip(folder, both.Id)!;
            Assert.True(CrossVoiceClipper.Engine.Application.ClipperEngine.PiecesToEven(stored) is { Count: 2 } even && even[0] == (0, pause.Join!.DurationMs), "its tone is evened as one stretch");

            // In the Library, it is offered once; rejected there, no more.
            int Offered() => c.Engine.GetInventory(c.Project, c.Mando).Phrases!.Count(p => p.Key == word.Key);
            Assert.True(Offered() == 1, "once");
            c.Engine.RejectClip(c.Project, clip.Id);
            Assert.True(Offered() == 0, "rejected");
        });

        t.Add("inventory (D320): lines of more than two parts: read twice, each one row with its joins, one piece of audio typed, played, saved and evened", () =>
        {
            using var c = new Composing();
            c.S.Classifier.FitsNone = true;
            c.Composer.Whole = line => line.StartsWith("Follow", StringComparison.Ordinal) ? 0.91 : line.StartsWith("It is", StringComparison.Ordinal) ? null : 0.92;
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            Assert.True(c.Composer.Again.Count > 3 && c.Composer.Again.Count == c.Composer.Again.Distinct().Count() && c.Composer.Again.All(c.Composer.Judged.Contains), "only those of more than two, once");
            var rows = c.Engine.GetInventory(c.Project, c.Mando).Phrases!.Where(p => p.Join is not null).ToList();
            var longer = rows.Where(p => p.Join!.Pieces.Count > 2).ToList();
            Assert.True(longer.Count > 1 && longer.All(p => !p.Text.StartsWith("Follow", StringComparison.Ordinal) && !p.Text.StartsWith("It is", StringComparison.Ordinal)) && rows.Any(p => p.Text.StartsWith("Follow", StringComparison.Ordinal)),
                "the ones it is not sure of are not made: " + string.Join(" | ", rows.Select(p => $"{p.Join!.Pieces.Count} {p.Text}")));
            Assert.True(longer.Any(p => p.Join!.Pieces.Count == 3) && longer.All(p => p.Join!.Pieces.Count <= 4) && longer.Select(p => SceneJoins.AnyOrder(p.Key)).Distinct().Count() == longer.Count, "up to four, and the same words in one order alone");
            var row = longer.First(p => p.Join!.Places.Select(j => j.Kind).SequenceEqual([SceneJoinKinds.Word, SceneJoinKinds.Word, SceneJoinKinds.Pause]));
            Assert.True(row.Join!.Places is [{ Word: { Length: > 0 } }, { Word: { Length: > 0 } }, { Word: null }], "each of its joins");

            var (cuts, joined) = (c.S.Audio.RawCuts.Count, c.S.Audio.Joined.Count);
            byte[] Play(IReadOnlyList<ComposedPieceRef> pieces) => c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(c.Mando, pieces, ComposedOrigin.Typed, null),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(Play(row.Join.Pieces).Length == row.Join.DurationMs * 96 && c.S.Audio.RawCuts.Count == cuts, "its own sound");
            var typed = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, row.Text + " thanks"));
            Assert.True(typed.Missing.Count == 0 && typed.Pieces.Count == 5 && typed.Pieces.Select(p => p.Join).SequenceEqual([null, SceneJoinKinds.Word, SceneJoinKinds.Word, SceneJoinKinds.Pause, null]), "its four parts and a loose piece");
            string Save(params ComposedPieceRef[] pieces) => c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, pieces, ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult().Produced.Single();
            ComposedPieceRef[] refs = [.. typed.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key))];
            var folder = c.S.W.ProjectFolder;
            var mixed = ProjectStore.ReadComposedClip(folder, Save(refs))!;
            Assert.True(c.S.Audio.RawCuts.Count == cuts + 2 && CrossVoiceClipper.Engine.Application.ClipperEngine.PiecesToEven(mixed) is { Count: 2 } even && even[0] == (0, row.Join.DurationMs), "one stretch and the loose piece");
            var alone = Save([.. row.Join.Pieces]);
            var clip = c.Engine.GetClips(c.Project).Clips.Single(x => x.Id == alone);
            Assert.True(clip.Pieces!.Count == 4 && clip.DurationMs == row.Join.DurationMs && clip.Pieces.All(p => p.Takes.Count == 1) && c.S.Audio.RawCuts.Count == cuts + 2 && c.S.Audio.Joined.Count == joined, "alone, the sound it has");
            Assert.True(CrossVoiceClipper.Engine.Application.ClipperEngine.PiecesToEven(ProjectStore.ReadComposedClip(folder, alone)) is null, "one tone already");
            // «Volver a componer» leaves the one a line of the Library is made of.
            c.Engine.Recompose(c.Project);
            c.WaitComposed();
            Assert.True(c.S.Audio.Joined.Skip(joined).All(j => j.Line.Key != row.Key) && c.Engine.GetInventory(c.Project, c.Mando).Phrases!.Count(p => p.Key == row.Key) == 1, "the one in use stays");
        });

        t.Add("inventory (D320): a project without voice categories has joined lines too, and none in the Library", () =>
        {
            using var c = new Composing();
            foreach (var category in c.Engine.GetClips(c.Project).CategoryChoices!.Where(x => x.Kind != CategoryKinds.Sound)) c.Engine.SetCategoryEnabled(c.Project, category.Id, false);
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var inventory = c.Engine.GetInventory(c.Project, c.Mando);
            Assert.True(inventory.Joined > 3 && inventory.Phrases!.Any(p => p.Join is { Pieces.Count: 3 }) && c.Engine.GetClips(c.Project).Clips.All(x => !x.Composed), $"{inventory.Joined} in the inventory alone");
            var (judged, joined) = (c.Composer.Judged.Count, c.S.Audio.Joined.Count);
            c.Engine.PauseExtraction(c.Project);
            c.Engine.ResumeExtraction(c.Project);
            c.WaitComposed();
            Assert.True(c.Composer.Judged.Count == judged && c.S.Audio.Joined.Count == joined, "once");
        });

        t.Add("inventory (D319): «Volver a componer» makes its joined lines again, a project finished before looks again, and the sounds left over go", () =>
        {
            using var c = new Composing();
            c.S.Classifier.FitsNone = true;
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var folder = c.S.W.ProjectFolder;
            var place = Path.Combine(folder, "composed", "inventory");
            List<InventoryRunDto> Joined() => c.Engine.GetInventory(c.Project, c.Mando).Phrases!.Where(p => p.Join is not null).ToList();
            var before = Joined();
            Assert.True(Directory.GetFiles(place, "*.wav").Length == before.Count, "a sound each");
            // A copy of the project with its clips has them, with sounds of its own.
            var copy = c.Engine.DuplicateProject(c.Project, new ProjectDuplicateRequest("The copy", true, true, true, true)).Id;
            var there = c.Engine.GetInventory(copy, c.Mando).Phrases!.Where(p => p.Join is not null).ToList();
            Assert.True(there.Select(p => p.Key).SequenceEqual(before.Select(p => p.Key)) && c.Engine.PreviewMontageAsync(copy,
                new ComposerMontageRequest(c.Mando, there[0].Join!.Pieces, ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult().Length == there[0].Join!.DurationMs * 96, "in a copy too");
            var (judged, joined) = (c.Composer.Judged.Count, c.S.Audio.Joined.Count);

            // As a project whose pass finished with a Clipper that kept none: its lines are read already, and only made.
            ProjectStore.WriteSetting(folder, "composition_tried", null);
            ProjectStore.WriteSetting(folder, $"composition_inventory:{c.Mando:N}", null);
            c.Engine.PauseExtraction(c.Project);
            c.Engine.ResumeExtraction(c.Project);
            c.S.WaitUntil(() => c.S.Audio.Joined.Count == joined + before.Count, "made");
            c.WaitComposed();
            Assert.True(c.Composer.Judged.Count == judged && Joined().Count == before.Count, "nothing read again");

            // One used in a line of the Library stays with it; the others are made again.
            var used = before.First(p => p.Join!.Places[0].Kind == SceneJoinKinds.Pause);
            var loose = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "thanks")).Pieces.Single();
            c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, [.. used.Join!.Pieces, new ComposedPieceRef(loose.ItemId, loose.StartMs, loose.EndMs, loose.Key)],
                ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult();
            joined = c.S.Audio.Joined.Count;
            c.Engine.Recompose(c.Project);
            c.S.WaitUntil(() => c.S.Audio.Joined.Count >= joined + before.Count - 1, "made again");
            c.WaitComposed();
            Assert.True(c.S.Audio.Joined.Count == joined + before.Count - 1 && Joined().Count == before.Count, $"all but the one in use: {c.S.Audio.Joined.Count - joined}");

            // Retention: a sound no line names goes, and so do the lines of a removed file.
            System.IO.File.WriteAllBytes(Path.Combine(place, "left.wav"), [0]);
            c.Engine.PauseExtraction(c.Project);
            c.Engine.RemoveSource(c.Project, ProjectStore.ReadSources(folder).Items.Single(i => i.Id == c.Item).SourceId);
            Assert.True(Directory.GetFiles(place, "*.wav").Length == 0 && ProjectStore.ReadSetting(folder, $"composition_inventory:{c.Mando:N}") is null, "nothing left over");
        });

        t.Add("scene lines (D317): a sentence that runs over a phrase the Library shows as a doubtful voice takes its line away (D230)", () =>
        {
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var folder = c.S.W.ProjectFolder;
            var line = ProjectStore.ReadComposed(folder).First(x => x.LineKey.StartsWith("thanks", StringComparison.Ordinal));
            // Its phrase is not the one the piece names, as when the sentence starts in the one before.
            ProjectStore.SaveComposed(folder, line with { Pieces = [.. line.Pieces.Select(p => p with { PhraseId = "another" })] });
            var clip = ProjectStore.ReadClips(folder).First(k => k.Text.StartsWith("Thanks", StringComparison.Ordinal));
            using (var db = SqliteStore.Open(ProjectStore.DatabasePath(folder)))
                SqliteStore.Execute(db, $"UPDATE clips SET state = 'Pending', reasons = 'voice' WHERE id = '{clip.Id}';");
            c.Engine.PauseExtraction(c.Project);
            c.Engine.ResumeExtraction(c.Project);
            c.S.WaitUntil(() => ProjectStore.ReadComposed(folder).All(x => !x.LineKey.StartsWith("thanks", StringComparison.Ordinal)), "the lines with that voice removed", 30);
        });
    }
}
