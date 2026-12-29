using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Engine.Application;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice N2: the phrase composer (D212) with S5's fakes and a fake language model: the cut rule on the audio's peaks, the
/// inventory, the grammar, a line split into runs, the montage, the automatic pass (pending composed clips stored apart, a rejected line
/// never proposed again, a model that does not load pausing the queue), the Compositor, approving with a category, and the export marks.</summary>
static class ComposerTests
{
    /// <summary>Lines made only of the character's runs: each call gives the next lines of two runs, so the pass gets different lines
    /// for each category; <see cref="Lines"/> replaces it.</summary>
    internal sealed class FakeComposer : IPhraseComposer
    {
        public int Calls;
        public readonly List<ComposeAsk> Asks = [];
        public Func<ComposeAsk, IReadOnlyList<string>>? Lines { get; set; }
        public string? LoadFailure { get; set; }

        /// <summary>D229: awaited before each round of a Compositor request (an ask with a request), to look at or hold its live state.</summary>
        public Func<ComposeAsk, Task>? BeforeRequestRound { get; set; }

        /// <summary>Awaited inside each call of a Compositor request with the call's token, to hold the model as if it were working.</summary>
        public Func<ComposeAsk, CancellationToken, Task>? Working { get; set; }

        public async Task<IReadOnlyList<string>> ProposeAsync(ComposeAsk ask, CancellationToken cancellation)
        {
            // The call's token ends a held round, as the model's own call ends when «Pausar» or «Cancelar» cuts it.
            if (ask.Request is not null && BeforeRequestRound is { } before) await before(ask).WaitAsync(cancellation);
            if (ask.Request is not null && Working is { } working) await working(ask, cancellation);
            var call = Interlocked.Increment(ref Calls);
            lock (Asks) Asks.Add(ask);
            if (LoadFailure is { } reason)
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "fake", ClipperException.Arg("reason", reason));
            if (Lines is { } lines) return lines(ask);
            var singles = ask.RunKeys.Where(k => !k.Contains(' ')).Order(StringComparer.Ordinal).ToList();
            var several = ask.RunKeys.Where(k => k.Contains(' ')).Order(StringComparer.Ordinal).ToList();
            return Enumerable.Range(0, ask.Lines)
                .Select(i => $"{several[(call * 7 + i * 3) % several.Count]} {singles[(call * 5 + i * 11 + 1) % singles.Count]}").ToList();
        }

        /// <summary>D317: every line of the automatic pass read, in order, and the score of each: 10 unless set.</summary>
        public readonly List<string> Judged = [];
        public Func<string, int>? Senses { get; set; }

        public Task<IReadOnlyList<(int Score, string Reason)>> JudgeAsync(string character, IReadOnlyList<string> lines, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Calls);
            if (LoadFailure is { } reason)
                throw new ClipperException(ErrorCodes.ModelsLlmLoadFailed, "fake", ClipperException.Arg("reason", reason));
            lock (Judged) Judged.AddRange(lines);
            return Task.FromResult<IReadOnlyList<(int, string)>>(lines.Select(l => (Senses?.Invoke(l) ?? 10, "fake")).ToList());
        }

        /// <summary>D320: every line read a second time, and how sure of it: all of it unless set.</summary>
        public readonly List<string> Again = [];
        public Func<string, double?>? Whole { get; set; }

        public Task<IReadOnlyList<double?>> WholeAsync(IReadOnlyList<string> lines, CancellationToken cancellation)
        {
            lock (Again) Again.AddRange(lines);
            return Task.FromResult<IReadOnlyList<double?>>(lines.Select(l => Whole is { } whole ? whole(l) : 1).ToList());
        }

        /// <summary>D220: the review's score of each line; every line 10 unless set.</summary>
        public Func<string, int>? Scores { get; set; }
        /// <summary>D232: the review's reason of each line; <see cref="DefaultReason"/> unless set.</summary>
        public Func<string, string>? Reasons { get; set; }
        /// <summary>The review's reason when <see cref="Reasons"/> is not set: «fake» here; the web scenario uses a plain sentence, since its
        /// screens are the user's guide's screenshots.</summary>
        public string DefaultReason { get; set; } = "fake";

        public Task<IReadOnlyList<(int Score, string Reason)>> ReviewAsync(string character, string request, IReadOnlyList<string> lines, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<(int, string)>>(lines.Select(l => (Scores?.Invoke(l) ?? 10, Reasons?.Invoke(l) ?? DefaultReason)).ToList());

        /// <summary>D242: the words each tagging was asked for, and their kinds: «follow» and «stay» verbs, «friend» and «help» nouns,
        /// «i» and «me» pronouns, the rest «other».</summary>
        public readonly List<IReadOnlyList<(string Word, string Line)>> Tagged = [];

        public Task<IReadOnlyList<string>> TagWordsAsync(IReadOnlyList<(string Word, string Line)> words, CancellationToken cancellation)
        {
            lock (Tagged) Tagged.Add(words);
            return Task.FromResult<IReadOnlyList<string>>(words.Select(w => w.Word.ToLowerInvariant() switch
            {
                "follow" or "stay" => WordKinds.Verb,
                "friend" or "help" => WordKinds.Noun,
                "i" or "me" => WordKinds.Pronoun,
                _ => WordKinds.Other,
            }).ToList());
        }
    }

    static InventoryPhrase Phrase(string id, Guid item, params (long Start, long End, string Text)[] words) =>
        new(id, item, string.Concat(words.Select(w => w.Text)).Trim(), words.Select(w => new PhraseWord(w.Start, w.End, w.Text, 0.9)).ToList(), null, null);

    /// <summary>Peaks of <paramref name="ms"/> milliseconds: silence, loud inside each given stretch.</summary>
    static byte[] Peaks(long ms, params (long From, long To)[] loud)
    {
        var peaks = new byte[ms / 10];
        foreach (var (from, to) in loud)
            for (var f = from / 10; f < to / 10 && f < peaks.Length; f++) peaks[f] = 200;
        return peaks;
    }

    /// <summary>The fake preparer's words (evenly spaced over a line), loud only inside each word with 100 ms of silence at every edge,
    /// so every word and run can be cut; with <paramref name="fluent"/>, the words of the listed lines touch with no pause.</summary>
    internal static void QuietBetweenWords(ExtractionTests.Setup s, List<Line> lines, long durationMs, params string[] fluent)
    {
        var peaks = PeaksOf(lines, durationMs, fluent);
        foreach (var file in Directory.GetFiles(s.W.ProjectFolder, "*.peaks", SearchOption.AllDirectories)) File.WriteAllBytes(file, peaks);
    }

    /// <summary>A file's peaks with its words apart (<see cref="QuietBetweenWords"/>).</summary>
    internal static byte[] PeaksOf(List<Line> lines, long durationMs, params string[] fluent)
    {
        var loud = new List<(long, long)>();
        foreach (var line in lines)
        {
            var words = line.Text.Split(' ');
            var step = (line.End - line.Start) / words.Length;
            for (var i = 0; i < words.Length; i++)
            {
                var start = (long)((line.Start + i * step) * 1000);
                var end = (long)((line.Start + (i + 1) * step - 0.01) * 1000);
                loud.Add(fluent.Contains(line.Text) ? (start - 60, end + 60) : (start + 110, end - 110));
            }
        }
        return Peaks(durationMs, [.. loud]);
    }

    internal static readonly List<Line> MandoLines =
    [
        new(5, 7, "Follow me now", "Mando"),
        new(10, 12, "Thanks for the help friend", "Mando"),
        new(15, 17, "Stay down womp rat", "Mando"),
        new(20, 22, "I can pay handsomely", "Mando"),
        new(25, 27, "Talking all at once", "Mando"),
    ];

    /// <summary>D317: five sentences of one scene. «Follow» and «thanks» have a category for the fake classifier; «the» and «ship» are words the
    /// second one and the third one share.</summary>
    internal static readonly List<Line> SceneLines =
    [
        new(5, 7, "Follow me right now", "Mando"),
        new(10, 12, "Thanks for the best ship", "Mando"),
        new(15, 17, "Stay away from the ship over there", "Mando"),
        new(20, 22, "I can pay you handsomely", "Mando"),
        new(25, 27, "It is my only way home", "Mando"),
    ];

    internal sealed class Composing : IDisposable
    {
        public readonly ExtractionTests.Setup S;
        public readonly FakeComposer Composer = new();
        public readonly Guid Item, Mando;

        public Composing(bool composition = true, params string[] fluent) : this(3, composition, fluent) { }

        public Composing(int perCategory, bool composition, params string[] fluent)
        {
            S = new ExtractionTests.Setup(composer: Composer, perCategory: perCategory);
            S.English();
            // The automatic pass joins the sentences of a scene (D317); the Compositor's lines are of loose pieces.
            var lines = composition ? SceneLines : MandoLines;
            (_, Item, Mando) = S.MandoFile("ep1", lines);
            QuietBetweenWords(S, lines, 600_000, fluent);
            if (composition)
            {
                var settings = S.Engine.GetProcessingSettings();
                S.Engine.SetProcessingSettings(settings with { Composition = true });
            }
        }

        public ClipperEngine Engine => S.Engine;
        public Guid Project => S.Project;
        public void Dispose() => S.Dispose();

        public CompositionDto WaitComposed(int seconds = 30)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (true)
            {
                var c = Engine.GetExtraction(Project).Composition;
                if (c is { Stage: CompositionStage.Done }) return c;
                if (DateTime.UtcNow > until) throw new Exception($"timed out waiting for the composition: {c?.Stage} {c?.Composed}/{c?.Target}");
                Thread.Sleep(25);
            }
        }
    }

    public static void Register(TestRunner t)
    {
        // ------------------------------------------------------------------ the cut rule (audit §5 A)
        t.Add("composer cut rule: a pause is found in the audio near Whisper's edges, never inside fluent speech", () =>
        {
            var item = Guid.NewGuid();
            // «Stay down» with a real pause between the words, though Whisper puts them touching and 150 ms late.
            var peaks = Peaks(5000, (1000, 1400), (1600, 2000));
            var phrase = Phrase("p", item, (1150, 1550, " Stay"), (1550, 2100, " down."));
            var b = Composition.Boundaries(phrase, peaks);
            Assert.True(b.Count == 3 && b.All(x => x is not null), "a pause before, between and after: " + string.Join(", ", b));
            Assert.True(b[1]!.StartMs >= 1400 && b[1]!.EndMs <= 1600, $"the inner pause is the real one, not Whisper's edge: {b[1]}");
            var runs = Composition.Runs(phrase, b, 10_000, peaks);
            Assert.True(runs.Select(r => r.Key).Order().SequenceEqual(["down", "stay", "stay down"]), "both single words and the run: " + string.Join(", ", runs.Select(r => r.Key)));
            var stay = runs.Single(r => r.Key == "stay");
            Assert.True(stay.StartMs >= 900 && stay.StartMs < 1000 && stay.EndMs > 1400 && stay.EndMs <= 1550 && stay.EndMs < 1600,
                $"a piece keeps up to 100 ms of its pause before and 150 ms after, never reaching the next word: {stay.StartMs}–{stay.EndMs}");
            // A soft ending under the phrase's quiet level but over the pause's floor stays in the piece (my check: «some», «and»).
            var soft = Peaks(5000, (1000, 1400));
            for (var f = 140; f < 145; f++) soft[f] = 8;
            for (var f = 145; f < 200; f++) soft[f] = 1;
            var softPhrase = Phrase("soft", item, (1000, 1300, " some."));
            var softRun = Composition.Runs(softPhrase, Composition.Boundaries(softPhrase, soft), 10_000, soft).Single();
            Assert.True(softRun.EndMs > 1450 + 60, $"the soft tail (1400–1450) is kept with a margin past it: ends {softRun.EndMs}");
            // «and so…»: a word another follows after 150 ms is in connected speech, so it never ends a piece (D219).
            var quick = Peaks(5000, (1000, 1200), (1350, 1700));
            var andSo = Phrase("q", item, (1000, 1200, " And"), (1350, 1700, " so."));
            var qruns = Composition.Runs(andSo, Composition.Boundaries(andSo, quick), 10_000, quick);
            Assert.True(qruns.Select(r => r.Key).Order().SequenceEqual(["and so", "so"]), "only runs that end at a long pause: " + string.Join(", ", qruns.Select(r => r.Key)));
            // Fluent speech: no quiet frames between the words, so only the whole run can be cut.
            var fluent = Peaks(5000, (1000, 2000));
            var fb = Composition.Boundaries(phrase, fluent);
            Assert.True(fb[0] is not null && fb[1] is null && fb[2] is not null, "no pause inside fluent speech");
            Assert.True(Composition.Runs(phrase, fb, 10_000, fluent).Select(r => r.Key).SequenceEqual(["stay down"]), "only the run between pauses");
            Assert.True(Composition.Runs(phrase, fb, 500, fluent).Count == 0, "a run longer than the clip limit is not cut");
            // My check of the candidate: Whisper puts «You're» in the silence before the voice; both its pauses fall in that silence, and
            // the piece between them has no voice, so it is not a piece.
            var late = Peaks(5000, (1500, 1900), (2100, 2500));
            var misplaced = Phrase("m", item, (1000, 1200, " You're"), (2100, 2500, " safe."));
            var mb = Composition.Boundaries(misplaced, late);
            var mruns = Composition.Runs(misplaced, mb, 10_000, late);
            Assert.True(mruns.All(r => r.Key != "you're"), "no voiceless piece: " + string.Join(", ", mruns.Select(r => $"{r.Key} {r.StartMs}–{r.EndMs}")));
            // «safe» alone would take «You're»'s late voice with it (800 ms of voice for 400 ms of word): not a piece; the whole phrase,
            // which holds all its voice, still is.
            Assert.True(mruns.Select(r => r.Key).SequenceEqual(["you're safe"]), "only the whole phrase: " + string.Join(", ", mruns.Select(r => r.Key)));
            // «-11?», a «word» without a letter, is never a piece nor part of one (my check of the candidate).
            var numbers = Peaks(5000, (1000, 1300), (1500, 1800), (2000, 2300));
            var eleven = Phrase("e", item, (1000, 1300, " I'll go"), (1500, 1800, " -11?"), (2000, 2300, " now."));
            var nruns = Composition.Runs(eleven, Composition.Boundaries(eleven, numbers), 10_000, numbers);
            Assert.True(nruns.Count > 0 && nruns.All(r => !r.Key.Contains("11")), "no number in a piece: " + string.Join(", ", nruns.Select(r => r.Key)));
            // «There it is» in fluent speech with a consonant's 80 ms closure before «is»: not a pause, so «it» alone is not a piece;
            // and a «piece» whose voice runs far longer than its words is not one either.
            var closure = Peaks(5000, (1000, 1500), (1580, 1800));
            var there = Phrase("t", item, (1000, 1250, " There"), (1250, 1350, " it"), (1350, 1800, " is."));
            var truns = Composition.Runs(there, Composition.Boundaries(there, closure), 10_000, closure);
            Assert.True(truns.Select(r => r.Key).SequenceEqual(["there it is"]), "only the whole run: " + string.Join(", ", truns.Select(r => r.Key)));
            var long_ = Peaks(5000, (1000, 1900));
            var short_ = Phrase("s", item, (1400, 1500, " it."));
            Assert.True(Composition.Runs(short_, Composition.Boundaries(short_, long_), 10_000, long_).Count == 0, "900 ms of voice for a 100 ms word is not «it»");
            Assert.True(Composition.FindPause(Peaks(1000, (0, 1000)), 200, 100, 900) is null, "no pause in loud audio");
        });

        t.Add("composer inventory: every word with its count, cuttable only with a pause at both edges; takes best first", () =>
        {
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var peaksA = Peaks(10_000, (1000, 1400), (1600, 2000), (5000, 6000));
            var peaksB = Peaks(10_000, (1000, 1400));
            var phrases = new[]
            {
                Phrase("a1", a, (1000, 1400, " Stay"), (1600, 2000, " down.")),
                Phrase("a2", a, (5000, 5500, " Womp"), (5500, 6000, " rat.")),
                Phrase("b1", b, (1000, 1400, " stay!")) with { Words = [new PhraseWord(1000, 1400, " stay!", 0.99)] },
            };
            var inventory = Composition.Build(phrases, id => id == a ? peaksA : id == b ? peaksB : null, 10_000);
            Assert.True(inventory.Words.Select(w => (w.Key, w.Count, w.Cuttable)).SequenceEqual([("down", 1, true), ("rat", 1, false), ("stay", 2, true), ("womp", 1, false)]),
                "words, counts and cuttable: " + string.Join(", ", inventory.Words));
            Assert.True(inventory.Runs.Keys.Order().SequenceEqual(["down", "stay", "stay down", "womp rat"]), "runs by key");
            Assert.True(inventory.Runs["stay"].Count == 2 && inventory.Runs["stay"][0].ItemId == b, "two takes of «stay», the surer first");
            var signature = inventory.Signature;
            Assert.Equal(signature, Composition.Build(phrases, id => id == a ? peaksA : id == b ? peaksB : null, 10_000).Signature, "a stable signature");
            Assert.True(Composition.Build(phrases.Take(1), id => peaksA, 10_000).Signature != signature, "it changes with the runs said");
            var unsure = phrases[0] with { Words = [new PhraseWord(1000, 1400, " Stay", 0.04), new PhraseWord(1600, 2000, " down.", 0.9)] };
            Assert.True(Composition.Build([unsure], id => peaksA, 10_000).Runs.Keys.SequenceEqual(["down"]), "a word faster-whisper is unsure of is never in a run (D220)");
            Assert.True(Composition.Build(phrases, _ => null, 10_000).Runs.Count == 0, "a file without peaks gives words, no runs");
            // The cleanest take first (my choice, 2026-12-11): «stay» in a file whose pauses hold a noise floor comes second,
            // however sure its transcription.
            var noisy = Peaks(10_000, (1000, 1400));
            for (var f = 0; f < noisy.Length; f++) if (noisy[f] == 0) noisy[f] = 10;
            var ordered = Composition.Build(phrases, id => id == a ? peaksA : id == b ? noisy : null, 10_000);
            Assert.True(ordered.Runs["stay"][0].ItemId == a && ordered.Runs["stay"][0].Clean > ordered.Runs["stay"][1].Clean,
                $"the cleaner take first: {string.Join(", ", ordered.Runs["stay"].Select(r => r.Clean))}");
            Assert.True(ordered.Runs["stay"][0].Clean == 100, "silent pauses and no background: fully clean");
        });

        t.Add("composer cut rule: a pause at the very start or end of a file never cuts outside the audio (review of N2)", () =>
        {
            var item = Guid.NewGuid();
            var peaks = Peaks(1000, (100, 900));
            var phrase = Phrase("p", item, (120, 880, " Hello."));
            var b = Composition.Boundaries(phrase, peaks);
            Assert.True(b[0] is { StartMs: >= 0 } && b[1] is { } end && end.EndMs <= 1000, $"clamped to the audio: {b[0]} {b[1]}");
            var run = Composition.Runs(phrase, b, 10_000, peaks).Single();
            Assert.True(run.StartMs >= 0 && run.EndMs <= 1000 && run.StartMs < 100 && run.EndMs > 900, $"the piece is inside the file: {run.StartMs}–{run.EndMs}");
        });

        t.Add("composer cut rule experiment (2026-12-12): a local dip over music, a phrase's own edges and a sentence's end, off by default", () =>
        {
            var item = Guid.NewGuid();
            // «Stay down» over a music floor 14 dB under the voice: the phrase's quiet level (−24 dB) is never reached.
            static byte[] Music(long ms, byte floor, params (long From, long To)[] loud)
            {
                var peaks = Peaks(ms, loud);
                for (var f = 0; f < peaks.Length; f++) if (peaks[f] == 0) peaks[f] = floor;
                return peaks;
            }
            var music = Music(5000, 40, (1000, 1400), (1700, 2100));
            var phrase = Phrase("p", item, (1000, 1400, " Stay"), (1700, 2100, " down."));
            Assert.True(Composition.Runs(phrase, Composition.Boundaries(phrase, music), 10_000, music).Count == 0, "the default finds no pause over the music");
            var dip = new CutRule(LocalDipDb: 12);
            var runs = Composition.Runs(phrase, Composition.Boundaries(phrase, music, dip), 10_000, music);
            Assert.True(runs.Select(r => r.Key).Order().SequenceEqual(["down", "stay", "stay down"]), "a 12 dB dip is a pause: " + string.Join(", ", runs.Select(r => r.Key)));
            // A floor only 6 dB under the voice is not a dip; nor is an 80 ms dip inside fluent speech.
            var loudMusic = Music(5000, 100, (1000, 1400), (1700, 2100));
            Assert.True(Composition.Runs(phrase, Composition.Boundaries(phrase, loudMusic, dip), 10_000, loudMusic).Count == 0, "no dip, no pause");
            var fluent = Music(5000, 40, (1000, 1500), (1580, 2100));
            var fluentPhrase = Phrase("f", item, (1000, 1500, " Stay"), (1580, 2100, " down."));
            var fruns = Composition.Runs(fluentPhrase, Composition.Boundaries(fluentPhrase, fluent, dip), 10_000, fluent);
            Assert.True(fruns.Select(r => r.Key).SequenceEqual(["stay down"]), "fluent speech stays whole: " + string.Join(", ", fruns.Select(r => r.Key)));
            // «Thanks, sucker.» over music 4 dB under the voice: no pause anywhere; the phrase's own edges cut it whole as a clip is cut
            // (100 ms before, 250 ms after), never its words alone.
            var loud = Music(5000, 120, (1000, 1360), (1500, 1760));
            var thanks = Phrase("t", item, (1000, 1360, " Thanks,"), (1500, 1760, " sucker."));
            Assert.True(Composition.Runs(thanks, Composition.Boundaries(thanks, loud), 10_000, loud).Count == 0, "the default: no run");
            var edges = new CutRule(PhraseEdges: true);
            var whole = Composition.Runs(thanks, Composition.Boundaries(thanks, loud, edges), 10_000, loud);
            Assert.True(whole.Count == 1 && whole[0].Key == "thanks sucker" && whole[0].StartMs == 900 && whole[0].EndMs == 2010,
                "the whole phrase with a clip's edges: " + string.Join(", ", whole.Select(r => $"{r.Key} {r.StartMs}–{r.EndMs}")));
            var followed = thanks with { NextStart = 1850 };
            Assert.True(Composition.Runs(followed, Composition.Boundaries(followed, loud, edges), 10_000, loud).Count == 0,
                "a phrase another follows within 200 ms keeps no assumed end");
            var after = thanks with { PreviousEnd = 950 };
            Assert.True(Composition.Runs(after, Composition.Boundaries(after, loud, edges), 10_000, loud).Count == 0, "nor one another ends within 200 ms before");
            var near = thanks with { PreviousEnd = 750 };
            Assert.True(Composition.Runs(near, Composition.Boundaries(near, loud, edges), 10_000, loud).Single().StartMs == 900,
                "a clip's 100 ms lead when the previous phrase is far enough");
            // A sentence's last word with a reply 150 ms after it: the default needs a 200 ms pause; with the sentence rule a 120 ms one ends
            // the phrase, never a word inside it («And» is still followed at once).
            var reply = Peaks(5000, (1000, 1200), (1350, 1700), (1850, 2500));
            var andSo = Phrase("s", item, (1000, 1200, " And"), (1350, 1700, " so."));
            Assert.True(Composition.Runs(andSo, Composition.Boundaries(andSo, reply), 10_000, reply).Count == 0, "the default: no run ends 150 ms before a reply");
            var sentence = Composition.Runs(andSo, Composition.Boundaries(andSo, reply, new CutRule(SentenceEnds: true)), 10_000, reply);
            Assert.True(sentence.Select(r => r.Key).Order().SequenceEqual(["and so", "so"]) && sentence.All(r => r.EndMs <= 1850),
                "the sentence's end is a piece's end: " + string.Join(", ", sentence.Select(r => $"{r.Key} {r.StartMs}–{r.EndMs}")));
            var open = Phrase("o", item, (1000, 1200, " And"), (1350, 1700, " so"));
            Assert.True(Composition.Runs(open, Composition.Boundaries(open, reply, new CutRule(SentenceEnds: true)), 10_000, reply).Count == 0, "not without a full stop");
            // A real pause is still used where there is one.
            var quiet = Peaks(5000, (1000, 1360), (1500, 1760));
            var real = Composition.Runs(thanks, Composition.Boundaries(thanks, quiet, edges), 10_000, quiet);
            Assert.True(real.Select(r => r.Key).Order().SequenceEqual(Composition.Runs(thanks, Composition.Boundaries(thanks, quiet), 10_000, quiet).Select(r => r.Key).Order()),
                "with real pauses, the same runs as the default");
        });

        t.Add("composer prompt: the sample of runs stays within its budget, runs of several words first and varied", () =>
        {
            var keys = Enumerable.Range(0, 3000).Select(i => string.Join(' ', Enumerable.Range(0, 1 + i % 9).Select(j => $"word{(i * 7 + j) % 500}"))).ToList();
            var sample = LlmPhraseComposer.Sample(keys);
            Assert.True(sample.Sum(k => k.Length + 3) <= LlmPhraseComposer.SampleChars, "within the budget");
            Assert.True(sample[0].Contains(' ') && sample.Count > 100, $"runs of several words first, many of them: {sample.Count}");
        });

        t.Add("composer montage: FFmpeg's float32 and extensible WAVs are read as samples", () =>
        {
            using var temp = new TempDir();
            var path = Path.Combine(temp.Path, "f.wav");
            ClipperEngine.WriteFloatWav(path, [0.5f, -0.25f, 1f]);
            var read = ClipperEngine.ReadWavSamples(path);
            Assert.True(read.SequenceEqual([0.5f, -0.25f, 1f]), "float32");
            var bytes = File.ReadAllBytes(path).ToList();
            // The same as WAVE_FORMAT_EXTENSIBLE (40-byte fmt with the float sub-format), as FFmpeg writes pcm_f32le with -rf64 or channel masks.
            var fmt = new byte[40];
            BitConverter.GetBytes((ushort)0xFFFE).CopyTo(fmt, 0);
            BitConverter.GetBytes((ushort)1).CopyTo(fmt, 2);
            BitConverter.GetBytes(48000).CopyTo(fmt, 4);
            BitConverter.GetBytes(192000).CopyTo(fmt, 8);
            BitConverter.GetBytes((ushort)4).CopyTo(fmt, 12);
            BitConverter.GetBytes((ushort)32).CopyTo(fmt, 14);
            BitConverter.GetBytes((ushort)22).CopyTo(fmt, 16);
            BitConverter.GetBytes((ushort)3).CopyTo(fmt, 24);
            var data = bytes.Skip(36).ToList();
            var extensible = new List<byte>();
            extensible.AddRange("RIFF"u8.ToArray()); extensible.AddRange(BitConverter.GetBytes(4 + 8 + 40 + data.Count)); extensible.AddRange("WAVEfmt "u8.ToArray());
            extensible.AddRange(BitConverter.GetBytes(40)); extensible.AddRange(fmt); extensible.AddRange(data);
            File.WriteAllBytes(path, [.. extensible]);
            Assert.True(ClipperEngine.ReadWavSamples(path).SequenceEqual([0.5f, -0.25f, 1f]), "extensible float32");
        });

        // ------------------------------------------------------------------ the grammar and a line split into runs
        t.Add("composer grammar: lines of 2 to 4 runs as a trie of their words, escaped; a line splits into the fewest runs", () =>
        {
            var grammar = Composition.Grammar(["stay", "stay down", "you little womp rat", "womp", "don't"], 3);
            Assert.True(grammar.StartsWith("root ::= line \"\\n\" line \"\\n\" line \"\\n\"\n", StringComparison.Ordinal), "three lines:\n" + grammar);
            Assert.True(grammar.Contains("line ::= piece (\" \" piece){1,3}\n", StringComparison.Ordinal), "two to four pieces");
            Assert.True(grammar.Contains("\"stay\" (\" \" n", StringComparison.Ordinal), "«stay» is a run and the start of «stay down»");
            Assert.True(grammar.Contains("\"don't\"", StringComparison.Ordinal) && !grammar.Contains("\"stay down\"", StringComparison.Ordinal), "words, not whole runs");
            foreach (var line in grammar.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                Assert.True(line.Contains(" ::= ", StringComparison.Ordinal), $"each line is a rule: {line}");
            var keys = new HashSet<string> { "stay", "stay down", "you little womp rat", "womp", "rat", "you" };
            var (pieces, missing) = Composition.Segment("Stay down, you little womp rat!", keys);
            Assert.True(pieces.SequenceEqual(["stay down", "you little womp rat"]) && missing.Count == 0, "the fewest runs: " + string.Join(" | ", pieces));
            var (typed, absent) = Composition.Segment("stay down you cookies", keys);
            Assert.True(typed.SequenceEqual(["stay down", "you", "cookies"]) && absent.SequenceEqual(["cookies"]), "a word no run says is missing");
            Assert.Equal("Stay down, you little womp rat.", Composition.DisplayText(["stay down,", "you little womp rat"]), "the line as Clipper writes it");
            Assert.True(Composition.NearDuplicate("Not gonna need you to scout ahead.", "I'm not gonna need you to scout ahead.")
                && Composition.NearDuplicate("I'm sorry, I don't speak binary.", "Sorry, I don't speak binary, go ahead.")
                && !Composition.NearDuplicate("Fair enough, let's go.", "Trust me, it is."), "nearly the same lines (D217)");
            Assert.Equal("Thanks friend, follow.", Composition.DisplayText(["Thanks friend.", "Follow."]), "a full stop inside the line reads as a comma");
            Assert.Equal("Don't worry, I can pay, wait?", Composition.DisplayText(["Don't worry.", "I can pay.", "Wait?"]), "«I» keeps its capital");
            Assert.Equal("Wait here, until I get back.", Composition.DisplayText(["wait", "here?", "until I get back"]), "a question mark inside the line reads as a comma");
            Assert.Equal("You're a good pilot.", Composition.DisplayText(["You're", "a good", "-pilot."]), "a stutter's hyphen goes");
            var planned = Composition.Grammar(["stay", "stay down"], 2, Composition.RequestMaxPieces, plan: true);
            Assert.True(planned.StartsWith("root ::= idea line \"\\n\" idea line \"\\n\"\n", StringComparison.Ordinal)
                && planned.Contains("idea ::= \"idea: \" [^\\n]{1,300} \"\\n\"\n", StringComparison.Ordinal)
                && planned.Contains("line ::= piece (\" \" piece){1,11}\n", StringComparison.Ordinal), "a request's line comes after a free idea, up to 12 pieces:\n" + planned);
            Assert.True(Composition.PieceInside(["and i'll help you with your problem if", "it's not on any of the maps", "i'll help you with your problem if"])
                && !Composition.PieceInside(["let's go", "go ahead"]) && !Composition.PieceInside(["i", "i'm not your ship"]), "a piece inside another of the line");
            Assert.True(Composition.UntilRepeat(["may the force be with you", "that's a joke", "that's a joke", "that's a joke"]).SequenceEqual(["may the force be with you", "that's a joke"])
                && Composition.UntilRepeat(["follow me now", "follow me now"]).Count == 1 && Composition.UntilRepeat(["let's go", "go ahead"]).Count == 2,
                "a line that starts repeating itself ends where the repeat starts");
            Assert.True(LlmPhraseComposer.RequestRuns("bastard phrases, please", ["fat bastard", "you crazy dutch bastard", "stay down", "a"]).SequenceEqual(["fat bastard", "you crazy dutch bastard"]),
                "a request's words point at the runs holding them (D222)");
        });

        // ------------------------------------------------------------------ the montage
        t.Add("composer montage: pieces joined with a 10 ms crossfade and faded at the ends", () =>
        {
            var a = Enumerable.Repeat(1f, 4800).ToArray();
            var b = Enumerable.Repeat(-1f, 4800).ToArray();
            var joined = Composition.Join([a, b], 480);
            Assert.Equal(4800 + 4800 - 480, joined.Length, "the crossfade overlaps the pieces");
            Assert.True(joined[0] < 0.01f && Math.Abs(joined[^1]) < 0.01f, "faded in and out");
            Assert.True(joined[4320] > 0.9f && joined[4800] < -0.9f, "the first piece before the join, the second after");
            Assert.True(Math.Abs(joined[4320 + 240]) < 0.05f, "crossfaded in the middle of the join");
            Assert.True(Composition.Join([new float[30], new float[30]], 480).Length == 50, "a crossfade never longer than a third of a short piece");
            // D222: pieces brought to one loudness, within ±12 dB, never clipping.
            var quiet = Enumerable.Range(0, 4800).Select(i => (float)(0.05 * Math.Sin(i / 10.0))).ToArray();
            var mid = Enumerable.Range(0, 4800).Select(i => (float)(0.2 * Math.Sin(i / 10.0))).ToArray();
            var loud = Enumerable.Range(0, 4800).Select(i => (float)(0.9 * Math.Sin(i / 10.0))).ToArray();
            var matched = Composition.MatchLoudness([quiet, mid, loud]);
            Assert.True(Math.Abs(matched[0].Max() - matched[1].Max()) < 0.01 && matched[2].Max() <= 0.98f && matched[2].Max() < loud.Max(),
                $"the quiet piece raised to the middle one, the loud one lowered: {matched[0].Max():0.00} {matched[1].Max():0.00} {matched[2].Max():0.00}");
            var whisper = Enumerable.Range(0, 4800).Select(i => (float)(0.001 * Math.Sin(i / 10.0))).ToArray();
            Assert.True(Composition.MatchLoudness([whisper, mid])[0].Max() < 0.0045f, "never more than 12 dB");
        });

        // ------------------------------------------------------------------ the automatic pass (D212)
        t.Add("composer pass: off by default; on, it joins up to 3 pending lines per character and active category, stored apart (D317)", () =>
        {
            using (var off = new Composing(composition: false))
            {
                Assert.True(!off.Engine.GetProcessingSettings().Composition, "off by default (D212)");
                off.Engine.StartExtraction(off.Project);
                off.S.WaitDone();
                Thread.Sleep(300);
                Assert.Equal(0, off.Composer.Calls, "nothing composed while off");
                Assert.True(off.Engine.GetExtraction(off.Project).Composition is { Enabled: false }, "the row says it is off");
            }
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            var done = c.WaitComposed();
            var library = c.Engine.GetClips(c.Project);
            var composed = library.Clips.Where(x => x.Composed).ToList();
            var (_, speech) = (0, c.Engine.GetClips(c.Project).CategoryChoices!.Where(x => x.Kind != CategoryKinds.Sound).ToList());
            Assert.True(composed.Count > 0 && composed.All(x => x.State == ClipState.Pending && x.Reasons.SequenceEqual([ClipReasons.Composed])
                && x.VoiceId == c.Mando && x.CategoryId is not null && x.Origin == ComposedOrigin.Pass), "pending, marked, with character and category");
            Assert.True(composed.GroupBy(x => x.CategoryId).All(g => g.Count() <= 3), "at most 3 per category");
            Assert.True(library.Composed == composed.Count && library.Pending >= composed.Count, "counted in the Library");
            Assert.True(done.Characters.Single().Name == "Mando" && done.Characters.Single().Words == 25 && done.Characters.Single().Runs > 20,
                $"the character's box: {done.Characters.Single()}");
            Assert.Equal(composed.Count, done.Composed, "155 A's tile");
            Assert.Equal(3, done.PerCategory, "the box's note says the lines per category in use");
            Assert.True(c.Engine.GetExtraction(c.Project).SecondsWorked > 0, "the time the queue spent working, for «Tiempo total» (D220)");
            var tile = c.Engine.GetExtraction(c.Project);
            Assert.Equal(tile.Published, tile.Voices.Single(v => v.Id == c.Mando).Published, "the «Clips publicados» tile, per character (D228)");
            Assert.True(ProjectStore.ReadClips(c.S.W.ProjectFolder).All(x => !Composition.IsComposedId(x.Id)), "never in the clips table");
            var first = composed[0];
            Assert.True(first.Pieces!.Count == 2 && first.Pieces.All(p => p.ItemId == c.Item && p.Takes.Count == 1 && !p.SourceRemoved)
                && first.Pieces[1].Join is SceneJoinKinds.Pause or SceneJoinKinds.Word, "its two parts and how they are joined");
            Assert.True(File.Exists(Path.Combine(c.S.W.ProjectFolder, "composed", first.Id + ".wav")), "its rendered master");
            Assert.True(c.Engine.ReadClipAudio(c.Project, first.Id, 0, 100).Length > 0, "it plays");
            Assert.True(c.Composer.Asks.Count == 0 && c.Composer.Judged.Count == c.Composer.Judged.Distinct().Count() && c.Composer.Judged.Count > composed.Count,
                "the model writes no line: it reads each possible one, once");
            // A second pass with the same phrases composes nothing more.
            var calls = c.Composer.Calls;
            c.Engine.PauseExtraction(c.Project);
            c.Engine.ResumeExtraction(c.Project);
            Thread.Sleep(400);
            Assert.Equal(calls, c.Composer.Calls, "the character's scenes were looked at already");
        });

        t.Add("composer pass: with Qwen 3.5 4B its lines are translated only into the languages it does well (D296)", () =>
        {
            using var c = new Composing();
            new AppStore(c.S.W.Data).Set((AppStore.KeyActiveLlm, ClipperEngine.PreviousRecommendedLlm));
            c.Engine.SetLanguage("de");
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            IReadOnlyList<ClipDto> Lines() => [.. c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed)];
            Thread.Sleep(400);
            Assert.True(c.S.Classifier.Translations == 0 && Lines() is { Count: > 0 } german && german.All(x => x.Translation is null), $"into German the model is not asked: {c.S.Classifier.Translations}");
            c.Engine.SetLanguage("it");
            c.Engine.OpenProject(c.Project);
            c.S.WaitUntil(() => Lines().All(x => x.Translation == $"IT: {x.Text}"), "into Italian it is");
        });

        t.Add("composer pass: a rejected line never comes back and another takes its place; new phrases are looked at (D317)", () =>
        {
            using var c = new Composing(perCategory: 1, composition: true);
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            IReadOnlyList<ClipDto> Lines(ClipState state) => [.. c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed && x.State == state)];
            Assert.True(Lines(ClipState.Pending).Count == 2 && Lines(ClipState.Pending).Select(x => x.CategoryId).Order().SequenceEqual(["follow", "thanks"]), "one per category");
            var rejected = Lines(ClipState.Pending).Single(x => x.CategoryId == "follow");
            var read = c.Composer.Judged.Count;
            c.Engine.RejectClip(c.Project, rejected.Id);
            // Its place is taken at once by the next one (my check of the N2 candidate).
            c.S.WaitUntil(() => Lines(ClipState.Pending).Any(x => x.CategoryId == "follow"), "another line in its place");
            c.WaitComposed();
            Assert.True(Lines(ClipState.Rejected).Single().Id == rejected.Id && Lines(ClipState.Pending).All(x => x.Text != rejected.Text) && c.Composer.Judged.Count == read,
                "without reading again the lines it knows");
            // New phrases give new lines; the rejected one stays out.
            c.S.MandoFile("ep2", [new(5, 7, "Follow the old road home", "Mando"), new(12, 14, "You will find me there", "Mando")]);
            // An answer about whose a file is starts no work by itself, and the file may have been extracted before it.
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone(2);
            c.S.WaitUntil(() => c.Composer.Judged.Contains("Follow the old road home. You will find me there."), "the new scene read", 30);
            c.WaitComposed();
            Assert.True(c.Composer.Judged.Count == c.Composer.Judged.Distinct().Count(), "each line read once");
            Assert.True(c.Engine.GetClips(c.Project).Clips.Count(x => x.Composed && x.Text == rejected.Text) == 1, "and the rejected one never comes back as a new clip");
        });

        t.Add("composer recompose: «Volver a componer» replaces only the pass's pending lines; nothing is extracted again (D217)", () =>
        {
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            var first = c.WaitComposed();
            var lines = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).ToList();
            var realBefore = c.Engine.GetClips(c.Project).Clips.Where(x => !x.Composed).Select(x => x.Id).Order().ToList();
            var approved = lines[0];
            c.Engine.SaveClipAsync(c.Project, approved.Id, new ClipSaveRequest(0, approved.EndMs, null, [new ClipFragmentRequest(c.Mando, approved.CategoryId)], null),
                CancellationToken.None).GetAwaiter().GetResult();
            var rejected = lines[1];
            c.Engine.RejectClip(c.Project, rejected.Id);
            c.WaitComposed();
            var pending = c.Engine.GetExtraction(c.Project).Composition!.PendingPass;
            Assert.True(pending > 0, "pending lines of the pass, counted for the dialog");
            // D225: another character's recompose leaves Mando's lines alone; his own counts them.
            Assert.Equal(pending, c.Engine.Recompose(c.Project, Guid.NewGuid()).Composition!.PendingPass, "another character's recompose removes none of Mando's");
            Assert.Equal(pending, c.Engine.GetExtraction(c.Project).Composition!.Characters.Single().PendingPass, "the character's own pending lines, for the dialog");
            c.Engine.Recompose(c.Project, c.Mando);
            c.S.WaitUntil(() => c.Engine.GetExtraction(c.Project).Composition is { Stage: CompositionStage.Done, Composed: > 0 } done && done.Composed >= first.Composed - 1, "composed again", 30);
            // D317: the lines of a scene are read again by the model of now, and the good ones come back; one of loose pieces, made before, does not.
            Assert.True(c.Composer.Judged.Count > c.Composer.Judged.Distinct().Count(), "read again");
            var after = c.Engine.GetClips(c.Project).Clips;
            Assert.True(after.Single(x => x.Id == approved.Id).State == ClipState.Published && after.Single(x => x.Id == rejected.Id).State == ClipState.Rejected,
                "the approved and the rejected lines stay");
            Assert.True(after.Where(x => !x.Composed).Select(x => x.Id).Order().SequenceEqual(realBefore), "real clips untouched");
            foreach (var group in after.Where(x => x.Composed && x.State != ClipState.Rejected).GroupBy(x => x.CategoryId))
                foreach (var x in group)
                    Assert.True(group.All(y => y.Id == x.Id || !Composition.NearDuplicate(x.Text, y.Text)), $"no near repeats in {group.Key}");
        });

        t.Add("composer recompose: asked for in pause it goes on, as «Reanudar» does, and with files left it stays paused; cancelled, it waits for «Extraer» (D217)", () =>
        {
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            var first = c.WaitComposed();
            Assert.True(first.PendingPass > 0, "lines to replace");
            var folder = c.S.W.ProjectFolder;
            CompositionDto Now() => c.Engine.GetExtraction(c.Project).Composition!;

            // Lines of loose pieces an earlier Clipper made, and the pass still to look at the scenes: paused as soon as it is opened.
            var old = ProjectStore.ReadComposed(folder)[0];
            ProjectStore.SaveComposed(folder, old with { Id = "k" + new string('0', 19), Text = "Follow, ship.", LineKey = "follow ship", Pieces = [.. old.Pieces.Select(p => p with { Join = null })] });
            c.Engine.PauseWork(c.Project);
            ProjectStore.WriteSetting(folder, "composition_tried", null);
            Assert.True(Now() is { Stage: CompositionStage.Paused, PendingPass: > 0 }, $"paused with its lines counted: {Now().Stage}");
            var after = c.Engine.Recompose(c.Project);
            Assert.True(after is { Run: ExtractionRun.Running, WorkPaused: false }, $"it goes on: {after.Run}");
            c.WaitComposed();
            var lines = ProjectStore.ReadComposed(folder);
            Assert.True(lines.Count > 0 && lines.All(l => l.LineKey != "follow ship"), "new lines, without the old one");

            // Cancelled: nothing starts by itself.
            c.Engine.CancelExtraction(c.Project);
            var calls = c.Composer.Calls;
            Assert.True(c.Engine.Recompose(c.Project) is { Run: ExtractionRun.Stopped } stopped && stopped.Composition!.PendingPass == 0, "its lines go");
            Thread.Sleep(300);
            Assert.Equal(calls, c.Composer.Calls, "and it waits for «Extraer»");
            c.Engine.StartExtraction(c.Project);
            c.WaitComposed();

            // A file left to extract: the pause is the user's.
            c.Engine.PauseWork(c.Project);
            c.Engine.Reextract(c.Project, c.Item);
            Assert.Equal(ExtractionRun.Paused, c.Engine.Recompose(c.Project).Run, "with a file left it stays paused");
        });

        t.Add("composer pass: as many lines per category as Ajustes says while there are new ones, one sentence in three at most; then done (D218, D317)", () =>
        {
            using var c = new Composing(perCategory: 6, composition: true);
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            var done = c.WaitComposed();
            var composed = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).ToList();
            Assert.True(composed.Count is > 3 and < 12 && composed.Select(x => x.Text).Distinct().Count() == composed.Count, $"each line once, fewer than the most: {composed.Count}");
            Assert.True(composed.SelectMany(x => x.Pieces!.Select(p => p.Context)).GroupBy(p => p).All(g => g.Count() <= SceneJoins.MaxPerSentence),
                "no sentence in more than three: " + string.Join(" | ", composed.Select(x => x.Text)));
            Assert.True(done.Target == c.Engine.GetClips(c.Project).CategoryChoices!.Count(x => x.Kind != CategoryKinds.Sound) * 6, $"the target is 6 per category: {done.Target}");
            var calls = c.Composer.Calls;
            Thread.Sleep(300);
            Assert.Equal(calls, c.Composer.Calls, "done: nothing more asked");
            // A pending line of loose pieces, as the pass made them before D317, goes with «Volver a componer» and never comes back.
            var folder = c.S.W.ProjectFolder;
            var old = ProjectStore.ReadComposed(folder)[0];
            ProjectStore.SaveComposed(folder, old with { Id = "k" + new string('0', 19), Text = "Follow, ship.", LineKey = "follow ship", Pieces = [.. old.Pieces.Select(p => p with { Join = null })] });
            c.Engine.Recompose(c.Project);
            c.S.WaitUntil(() => c.Engine.GetExtraction(c.Project).Composition is { Stage: CompositionStage.Done } d && c.Composer.Calls > calls, "composed again", 30);
            var again = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).Select(x => x.Text).Order(StringComparer.Ordinal).ToList();
            Assert.True(again.SequenceEqual(composed.Select(x => x.Text).Order(StringComparer.Ordinal)), "the scenes' lines come back, the old one does not: " + string.Join(" | ", again));
            Assert.True(ProjectStore.ReadSetting(folder, "composition_retired")!.Contains("follow ship", StringComparison.Ordinal), "the old one is kept out for good");
        });

        t.Add("composer edges: a line of the Compositor is montaged again with its edges nudged by hand (D219)", () =>
        {
            using var c = new Composing(composition: false);
            var typed = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "follow me now thanks"));
            var saved = c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando,
                typed.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key)).ToList(), ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult();
            var composed = saved.Library.Clips.Where(x => x.Composed).ToList();
            // Nudging a piece's edges by hand montages it again with them; past 500 ms it is refused.
            var clip = composed[0];
            var refs = clip.Pieces!.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs)).ToList();
            refs[^1] = refs[^1] with { EndMs = refs[^1].EndMs + 120 };
            var changed = c.Engine.SetComposedPiecesAsync(c.Project, clip.Id, new ComposedPiecesRequest(refs), CancellationToken.None).GetAwaiter().GetResult();
            var now = changed.Library.Clips.Single(x => x.Id == changed.Produced.Single());
            Assert.True(now.Pieces![^1].EndMs == refs[^1].EndMs && now.Pieces[^1].Takes.Count >= 1, "the nudged edge is kept, its take still known");
            Assert.Fails(ErrorCodes.ComposerLineInvalid, () => c.Engine.SetComposedPiecesAsync(c.Project, now.Id,
                new ComposedPiecesRequest([.. refs.SkipLast(1), refs[^1] with { EndMs = refs[^1].EndMs + 5000 }]), CancellationToken.None).GetAwaiter().GetResult());
            // Every piece's start dragged nearly 500 ms earlier, where a longer run of the same file is nearer: each stays its own words (D220).
            var wide = now.Pieces!.Select(p => new ComposedPieceRef(p.ItemId, Math.Max(0, p.StartMs - 480), p.EndMs)).ToList();
            var widened = c.Engine.SetComposedPiecesAsync(c.Project, now.Id, new ComposedPiecesRequest(wide), CancellationToken.None).GetAwaiter().GetResult();
            var after = widened.Library.Clips.Single(x => x.Id == widened.Produced.Single());
            Assert.True(after.Text == now.Text && after.Pieces!.Select(p => p.StartMs).SequenceEqual(wide.Select(w => w.StartMs)), "the dragged starts kept, the line the same");
            var keyed = after.Pieces!.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs, p.Key)).ToList();
            Assert.True(c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(c.Mando, keyed, ComposedOrigin.Pass, null), CancellationToken.None)
                .GetAwaiter().GetResult().Length > 0 && after.Pieces!.All(p => p.Key.Length > 0), "each piece carries its words back");
            // D239: an edge moves in further than 500 ms, from either side, while the piece keeps voice; out, still at most 500 ms.
            var longest = keyed.Select((p, i) => (Length: p.EndMs - p.StartMs, Index: i)).MaxBy(x => x.Length).Index;
            var span = keyed[longest].EndMs - keyed[longest].StartMs;
            Assert.True(span > 1200, "a piece long enough to trim 600 ms and keep voice: " + span);
            foreach (var trim in new[] { keyed[longest] with { StartMs = keyed[longest].StartMs + 600 }, keyed[longest] with { EndMs = keyed[longest].EndMs - 600 } })
            {
                var pieces = keyed.ToList();
                pieces[longest] = trim;
                var trimmed = c.Engine.SetComposedPiecesAsync(c.Project, after.Id, new ComposedPiecesRequest(pieces), CancellationToken.None).GetAwaiter().GetResult();
                var cut = trimmed.Library.Clips.Single(x => x.Id == trimmed.Produced.Single());
                Assert.True(cut.Pieces![longest].StartMs == trim.StartMs && cut.Pieces[longest].EndMs == trim.EndMs, $"trimmed in: {trim.StartMs}–{trim.EndMs}");
                after = cut;
            }
            // Ajustes' lines per category: at least 3.
            var settings = c.Engine.GetProcessingSettings();
            Assert.Equal(100, settings.CompositionPerCategory, "100 by default (D219)");
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => c.Engine.SetProcessingSettings(settings with { CompositionPerCategory = 2 }));
            Assert.Equal(250, c.Engine.SetProcessingSettings(settings with { CompositionPerCategory = 250 }).CompositionPerCategory, "no maximum");
        });

        t.Add("composer pass: a phrase the Library shows as a doubtful voice is never a piece, and lines built from one are composed again (D230)", () =>
        {
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var folder = c.S.W.ProjectFolder;
            var clips = ProjectStore.ReadClips(folder);
            var (line, phrase, clip) = ProjectStore.ReadComposed(folder).Where(x => x.Origin == ComposedOrigin.Pass && x.State == ClipState.Pending)
                .SelectMany(x => x.Pieces.Select(p => (Line: x, Phrase: p.PhraseId, Clip: clips.FirstOrDefault(k => k.PhraseIds.Contains(p.PhraseId)))))
                .First(x => x.Clip is not null);
            // The Library now shows that phrase's clip as pending with a doubtful voice.
            using (var db = CrossVoiceClipper.Engine.Infrastructure.Storage.SqliteStore.Open(ProjectStore.DatabasePath(folder)))
                CrossVoiceClipper.Engine.Infrastructure.Storage.SqliteStore.Execute(db,
                    $"UPDATE clips SET state = 'Pending', reasons = 'voice' WHERE id = '{clip!.Id}';");
            c.Engine.PauseExtraction(c.Project);
            c.Engine.ResumeExtraction(c.Project);
            c.S.WaitUntil(() => ProjectStore.ReadComposed(folder).All(x => x.Id != line.Id), "the line built from a doubtful voice removed", 30);
            c.WaitComposed();
            Assert.True(ProjectStore.ReadComposed(folder).All(x => x.Pieces.All(p => p.PhraseId != phrase)), "no composed line uses the doubtful phrase any more");
        });

        t.Add("extraction time left: the fixed 75 s per minute of speech until the project has its own rate (D227)", () =>
        {
            using var c = new Composing(composition: false);
            var before = c.Engine.GetExtraction(c.Project).SecondsLeft;
            Assert.True(before is > 0, "a time left before «Extraer»");
            // Ten minutes of speech extracted in 60 s: 6 s per minute of speech, a twelfth of the fixed guess.
            ProjectStore.WriteSetting(c.S.W.ProjectFolder, "extraction_rate_ms", "60000 600000");
            var learnt = c.Engine.GetExtraction(c.Project).SecondsLeft;
            Assert.True(learnt is { } l && Math.Abs(l - before!.Value * 6 / 75) < 0.01, $"the learnt rate: {before} → {learnt}");
            ProjectStore.WriteSetting(c.S.W.ProjectFolder, "extraction_rate_ms", "6000 60000");
            Assert.Equal(before, c.Engine.GetExtraction(c.Project).SecondsLeft, "under ten minutes of speech the fixed guess stays");
        });

        t.Add("composer pass: a language model that does not load pauses the queue with its reason", () =>
        {
            using var c = new Composing();
            c.Composer.LoadFailure = "memory";
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.S.WaitUntil(() => c.Engine.GetExtraction(c.Project).Run == ExtractionRun.Paused, "the queue paused");
            var e = c.Engine.GetExtraction(c.Project);
            Assert.Equal("llmMemory", e.Blocked, "the reason, as extraction says it (s8.1)");
            Assert.Equal(CompositionStage.Paused, e.Composition!.Stage, "the composed lines' row says the queue is paused, not waiting for files");
            Assert.True(c.Engine.GetClips(c.Project).Clips.All(x => !x.Composed), "nothing composed");
            c.Composer.LoadFailure = null;
            c.Engine.ResumeExtraction(c.Project);
            c.WaitComposed();
            Assert.True(c.Engine.GetClips(c.Project).Clips.Any(x => x.Composed), "«Reanudar» composes");
        });

        t.Add("composer project override: a project turns composition on or off against Ajustes (D212, like D14)", () =>
        {
            using var c = new Composing(composition: false);
            var on = c.Engine.SetProjectComposition(c.Project, true);
            Assert.True(on.CompositionOverride == true && !on.CompositionDefault, "the override and Ajustes' value");
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            Assert.True(c.Composer.Calls > 0, "composed with Ajustes off");
            Assert.True(c.Engine.SetProjectComposition(c.Project, null).CompositionOverride is null, "follows Ajustes again");
        });

        // ------------------------------------------------------------------ the Compositor (157 C)
        t.Add("composer tab: proposals without a category, a typed line, ▶, «A la Biblioteca» pending without category, approving asks for one", () =>
        {
            using var c = new Composing(composition: false);
            var tab = c.Engine.GetComposer(c.Project);
            Assert.True(tab.Characters.Single().VoiceId == c.Mando && !tab.NoticeSeen, "Mando with an inventory, the notice not seen");
            c.Composer.Lines = ask => ["idea: a soldier who only knows orders tries to be friendly", "follow me now thanks for the help friend", "stay down womp rat", "follow me now follow me now", "stay down womp rat follow me now", "cookies please",
                "follow me now thanks for the help friend"];
            var proposals = c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "un chiste", null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(proposals.Proposals.Count == 2 && proposals.Proposals[0].Pieces.Count == 2 && proposals.Proposals[0].Text == "Follow me now, thanks for the help friend.",
                "two usable, distinct lines: " + string.Join(" | ", proposals.Proposals.Select(p => p.Text)));
            Assert.True(c.Composer.Asks.Last().Category is null && c.Composer.Asks.Last().Request == "un chiste", "no category in the request (157 C)");
            var asked = c.Engine.GetComposerConsole(c.Project).Entries.Last();
            Assert.True(asked.Lines[0] is { Outcome: ComposeOutcomes.Idea, Line: "a soldier who only knows orders tries to be friendly" },
                "the model's idea is shown in «Ver el modelo», never montaged");
            Assert.True(asked.Lines.Where(l => l.Outcome == ComposeOutcomes.Used).All(l => l.Score == 10), "each proposed line carries its review");
            // The model's review drops a line that makes no sense, and none is proposed when none does (D220).
            c.Composer.Scores = line => line.StartsWith("Stay down", StringComparison.Ordinal) ? 2 : 9;
            var reviewed = c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "otro chiste", null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(reviewed.Proposals.Count == 1 && reviewed.Proposals[0].Text.StartsWith("Follow me now", StringComparison.Ordinal) && reviewed.Proposals[0] is { Score: 9, LowScore: false }
                && c.Engine.GetComposerConsole(c.Project).Entries.Last().Lines.Any(l => l is { Outcome: ComposeOutcomes.LowScore, Score: 2 }),
                "a line the review scores low is left out: " + string.Join(" | ", reviewed.Proposals.Select(x => x.Text)));
            c.Composer.Scores = _ => 1;
            var weak = c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "un tercer chiste", null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(weak.Proposals.Count is > 0 and <= 3 && weak.Proposals.All(x => x is { LowScore: true, Score: 1 }),
                "when no line is good, the best three are shown anyway, marked with their score (D222)");
            c.Composer.Scores = null;
            Assert.Fails(ErrorCodes.ComposerLineInvalid, () => c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, " ", null), CancellationToken.None).GetAwaiter().GetResult());
            var typed = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "Stay down, cookies"));
            Assert.True(typed.Missing.SequenceEqual(["cookies"]) && typed.Pieces.Count == 1, "the missing word is listed");
            Assert.True(proposals.Proposals.All(p => p.Pieces.Count >= 2 && p.Pieces.Select(x => x.Text).Distinct().Count() == p.Pieces.Count), "a single run is not a new line, nor one piece twice");
            var line = proposals.Proposals[1];
            var refs = line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs)).ToList();
            var pcm = c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(c.Mando, refs, ComposedOrigin.Request, proposals.Model), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(pcm.Length > 0, "▶ plays the montage");
            Assert.Fails(ErrorCodes.ComposerLineInvalid, () => c.Engine.PreviewMontageAsync(c.Project,
                new ComposerMontageRequest(c.Mando, [new ComposedPieceRef(c.Item, 1, 2)], ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult());
            var saved = c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, refs, ComposedOrigin.Request, proposals.Model), CancellationToken.None)
                .GetAwaiter().GetResult();
            var clip = saved.Library.Clips.Single(x => x.Id == saved.Produced.Single());
            Assert.True(clip.Composed && clip.State == ClipState.Pending && clip.CategoryId is null && clip.Origin == ComposedOrigin.Request, "pending, without a category");
            Assert.Fails(ErrorCodes.ClipEditInvalid, () => c.Engine.SaveClipAsync(c.Project, clip.Id,
                new ClipSaveRequest(0, clip.EndMs, null, [new ClipFragmentRequest(c.Mando, null)], null), CancellationToken.None).GetAwaiter().GetResult());
            var approved = c.Engine.SaveClipAsync(c.Project, clip.Id, new ClipSaveRequest(0, clip.EndMs, null, [new ClipFragmentRequest(c.Mando, "insult")], null),
                CancellationToken.None).GetAwaiter().GetResult().Library.Clips.Single(x => x.Id == clip.Id);
            Assert.True(approved.State == ClipState.Published && approved.CategoryId == "insult" && approved.Reviewed && approved.Reasons.Count == 0, "published with its category");
            Assert.True(c.Engine.DismissComposerNotice().ComposerNoticeSeen && c.Engine.GetComposer(c.Project).NoticeSeen, "the notice, once");
        });

        t.Add("composer inventory 169 A: «Usar» puts a run in place of the longest stretch of the line it says in a row (D233)", () =>
        {
            var item = Guid.NewGuid();
            CutRun Run(string text, long ms) => new(item, "p", text, 0, 0, text, Composition.LineKey(text), 1000, 1000 + ms, 0.9);
            var runs = new[] { Run("Thank you.", 600), Run("Thank you, Fry, I mean it.", 1800), Run("Well, thank goodness.", 900), Run("You.", 300), Run("Thank.", 2000),
                Run("No thanks.", 500) }.ToDictionary(r => r.Key, r => (IReadOnlyList<CutRun>)new List<CutRun> { r });
            var swaps = Composition.Swaps("Oh, thank you, Fry", ["thank"], runs);
            Assert.True(swaps.Select(s => s.Run.Key).SequenceEqual(["thank you fry i mean it", "thank you", "thank"]),
                "the run that says most of the line first, then fewer words of its own, at most three: " + string.Join(" | ", swaps.Select(s => s.Run.Key)));
            Assert.True(swaps[0] is { Missing: "thank", Replaces: "thank you, Fry", Line: "Oh, thank you, Fry, I mean it." }, $"the whole stretch replaced, lowercased: {swaps[0]}");
            Assert.True(swaps[1] is { Replaces: "thank you", Line: "Oh, thank you, Fry" }, $"a run that says less of the line keeps the rest, with its comma: {swaps[1]}");
            var start = Composition.Swaps("thank you", ["thank"], runs);
            Assert.True(start[0] is { Replaces: "thank you", Line: "Thank you." }, $"at the start the run keeps its capital and stop: {start[0]}");
            var i = new Dictionary<string, IReadOnlyList<CutRun>> { ["i mean it"] = [Run("I mean it!", 700)] };
            Assert.True(Composition.Swaps("well mean it now", ["mean"], i).Single().Line == "well I mean it now", "«I» keeps its capital, the stop goes inside the line");
            Assert.True(Composition.Swaps("cookies please", ["cookies"], runs).Count == 0, "no run says it: nothing to offer");
            Assert.True(Composition.Swaps("thank thank", ["thank", "thank"], runs).Count == 3, "a word missing twice is offered once");
        });

        t.Add("composer inventory 169 A: the runs with their best take, whole phrases, a version, and «Usar» for a word said only in fluent speech (D233)", () =>
        {
            using var c = new Composing(false, "Talking all at once");
            var inventory = c.Engine.GetInventory(c.Project, c.Mando);
            var phrases = inventory.Phrases!;
            Assert.True(phrases.Count == inventory.Runs && phrases.Select(p => p.Key).Distinct().Count() == phrases.Count, "one row per run");
            Assert.True(phrases.Zip(phrases.Skip(1)).All(x => x.First.EndMs - x.First.StartMs <= x.Second.EndMs - x.Second.StartMs), "shortest first");
            Assert.True(phrases.Any(p => p.Key == "talking all at once") && phrases.All(p => p.Key != "talking"), "the fluent line is a run as a whole, its words are not");
            Assert.Equal(5, inventory.Whole, "every line of Mando's is a whole phrase");
            var tab = c.Engine.GetComposer(c.Project).Characters.Single();
            Assert.True(tab.Version.Length > 0 && tab.Version == inventory.Version, "the tab's version is the inventory's");
            Assert.Equal(inventory.Version, c.Engine.GetInventory(c.Project, c.Mando).Version, "the same inventory, the same version");
            var run = phrases.First(p => p.Key == "talking all at once");
            var pcm = c.Engine.PreviewMontageAsync(c.Project, new ComposerMontageRequest(c.Mando, [new ComposedPieceRef(run.ItemId, run.StartMs, run.EndMs, run.Key)],
                ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(pcm.Length > 0, "▶ of a row plays its run");

            var typed = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "talking thanks"));
            Assert.True(typed.Missing.SequenceEqual(["talking"]), "«talking» was said only in fluent speech");
            var swap = typed.Swaps!.Single();
            Assert.True(swap is { Missing: "talking", Key: "talking all at once", Replaces: "talking", Line: "Talking all at once thanks" } && swap.ItemId == run.ItemId,
                $"the run that holds it, for «Usar»: {swap}");
            var used = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, swap.Line));
            Assert.True(used.Missing.Count == 0 && used.Pieces.Count == 2 && (used.Swaps ?? []).Count == 0, "the line montages: " + used.Text);
            Assert.True(c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "cookies thanks")).Swaps is { Count: 0 }, "no run says «cookies»: none offered");
        });

        t.Add("composer live console: a running request shows its round, each line's outcome and review score, and is cleared after (D229)", () =>
        {
            using var c = new Composing(composition: false);
            Assert.True(!c.Engine.GetComposerProgress(c.Project).Running, "no request runs");
            c.Composer.Lines = _ => ["idea: a soldier who only knows orders tries to be friendly", "follow me now thanks for the help friend", "stay down womp rat",
                "stay down womp rat follow me now", "cookies please"];
            // One line good, one low: fewer than the three wanted, so a second round is asked, and the first one is seen from there.
            c.Composer.Scores = line => line.StartsWith("Follow me now", StringComparison.Ordinal) ? 9 : 2;
            var seen = new List<ComposerProgressDto>();
            var events = new List<string>();
            c.Engine.EventRaised += e => { if (e.Kind == HostEventKinds.ComposerProgress) lock (events) events.Add(e.Data["project"]); };
            c.Composer.BeforeRequestRound = _ => { seen.Add(c.Engine.GetComposerProgress(c.Project)); return Task.CompletedTask; };
            var answer = c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "un chiste", null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(seen.Count == 2, "two rounds: " + seen.Count);
            var first = seen[0];
            Assert.True(first is { Running: true, Round: 1, Rounds: 3, Wanted: 3, Good: 0, Stage: ComposerStages.Writing, Request: "un chiste", VoiceName: "Mando" }
                && first.RoundLog!.Count == 1 && first.RoundLog[0].Lines.Count == 0 && first.RoundLog[0].Asked == Composition.LinesAsked,
                $"round 1 asked, nothing written yet: {first.Round}/{first.Rounds} {first.Stage}");
            var second = seen[1];
            var lines = second.RoundLog![0].Lines;
            Assert.True(second is { Round: 2, Stage: ComposerStages.Writing, Good: 1 } && second.RoundLog.Count == 2 && second.RoundLog[1].Lines.Count == 0,
                $"round 2 being written, one line good so far: {second.Round} {second.Stage} {second.Good}");
            Assert.True(lines[0].Outcome == ComposeOutcomes.Idea && lines.Any(l => l.Outcome == ComposeOutcomes.Missing && l.Line == "cookies please")
                && lines.Any(l => l is { Outcome: ComposeOutcomes.Used, Score: 9, Review: "fake" }) && lines.Any(l => l is { Outcome: ComposeOutcomes.Used, Score: 2 }),
                "round 1's idea, a line left out and why, and the reviewed lines with their scores: "
                + string.Join(" | ", lines.Select(l => $"{l.Line} {l.Outcome} {l.Score}")));
            Assert.True(answer.Proposals.Count == 1 && answer.Proposals[0].Score == 9, "the request's answer is unchanged");
            Assert.True(!c.Engine.GetComposerProgress(c.Project).Running && c.Engine.GetComposerProgress(c.Project).RoundLog is null, "cleared when the request ends");
            lock (events) Assert.True(events.Count >= 5 && events.All(p => p == c.Project.ToString("D")), "announced to the clients: " + events.Count);
            // A failed request clears it too.
            c.Composer.BeforeRequestRound = null;
            c.Composer.LoadFailure = "memory";
            Assert.Fails(ErrorCodes.ModelsLlmLoadFailed, () => c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "otro", null), CancellationToken.None).GetAwaiter().GetResult());
            Assert.True(!c.Engine.GetComposerProgress(c.Project).Running, "cleared after a failure");
        });

        t.Add("composer request: the banner pauses it (the model's call cut and run again), resumes and cancels it; it pauses a running extraction", () =>
        {
            using var c = new Composing(composition: false);
            c.Composer.Lines = _ => ["follow me now thanks for the help friend", "stay down womp rat follow me now", "i can pay handsomely stay down womp rat"];
            var started = 0;
            var entered = new SemaphoreSlim(0);
            // The first call works until it is cut; the call made again after «Reanudar» answers at once.
            c.Composer.Working = async (_, token) =>
            {
                if (Interlocked.Increment(ref started) > 1) return;
                entered.Release();
                await Task.Delay(Timeout.Infinite, token);
            };
            var request = Task.Run(() => c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "un chiste", null), CancellationToken.None));
            Assert.True(entered.Wait(10_000), "the model is working");
            Assert.True(c.Engine.PauseComposer(c.Project) is { Running: true, Paused: true }, "paused");
            Thread.Sleep(300);
            Assert.True(Volatile.Read(ref started) == 1 && !request.IsCompleted, "the cut call is not made again while paused");
            Assert.True(c.Engine.ResumeComposer(c.Project) is { Running: true, Paused: false }, "resumed");
            var answer = request.GetAwaiter().GetResult();
            Assert.True(!answer.Cancelled && answer.Proposals.Count > 0 && Volatile.Read(ref started) >= 2, $"the cut call ran again: {started} calls, {answer.Proposals.Count} lines");
            Assert.True(!c.Engine.GetComposerProgress(c.Project).Running, "cleared when it ends");

            // A running extraction is paused while a request works, and resumed when it is cancelled.
            c.S.Classifier.Gate = new TaskCompletionSource();
            c.Engine.StartExtraction(c.Project);
            Assert.Equal(ExtractionRun.Running, c.Engine.GetExtraction(c.Project).Run, "extracting");
            started = 0;
            request = Task.Run(() => c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "otro", null), CancellationToken.None));
            Assert.True(entered.Wait(10_000), "the model is working again");
            Assert.Equal(ExtractionRun.Paused, c.Engine.GetExtraction(c.Project).Run, "the request paused the extraction");
            // «Extraer» or «Reanudar» while it works: the extraction waits.
            Assert.Equal(ExtractionRun.Paused, c.Engine.ResumeExtraction(c.Project).Run, "«Reanudar» waits for the request");
            var copy = c.Engine.DuplicateProject(c.Project, new ProjectDuplicateRequest("Copia", true, true, true, true));
            Assert.Equal(ExtractionRun.Running, c.Engine.GetExtraction(copy.Id).Run, "a copy made meanwhile waits for no request (M5)");
            c.Engine.CancelComposer(c.Project);
            answer = request.GetAwaiter().GetResult();
            Assert.True(answer is { Cancelled: true, Proposals.Count: 0 }, "cancelled, with no lines");
            Assert.True(!c.Engine.GetComposerProgress(c.Project).Running, "cleared after a cancel");
            Assert.Equal(ExtractionRun.Running, c.Engine.GetExtraction(c.Project).Run, "the extraction it paused runs again");
            c.S.Classifier.Gate.TrySetResult();
            c.S.WaitDone();

            // An extraction I paused myself stays paused after a request.
            c.Engine.PauseExtraction(c.Project);
            var paused = c.Engine.GetExtraction(c.Project).Run;
            c.Composer.Working = null;
            c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "tercero", null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.Equal(paused, c.Engine.GetExtraction(c.Project).Run, "a request does not resume what it did not pause");
        });

        t.Add("composer words by kind: tagged once with a line each was said in, kept in the project, only new words asked again (D242)", () =>
        {
            using var c = new Composing(composition: false);
            var inventory = c.Engine.GetInventory(c.Project, c.Mando);
            var cuttable = inventory.Words.Where(w => w.Cuttable).ToList();
            var kinds = c.Engine.GetWordKindsAsync(c.Project, c.Mando, CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(kinds.Tagged && kinds.Kinds.Count == cuttable.Select(w => w.Text).Distinct().Count(), $"every cuttable word has a kind: {kinds.Kinds.Count} of {cuttable.Count}");
            Assert.True(kinds.Kinds.Where(k => k.Key.Equals("follow", StringComparison.OrdinalIgnoreCase)).All(k => k.Value == WordKinds.Verb)
                && kinds.Kinds.Where(k => k.Key.Equals("friend", StringComparison.OrdinalIgnoreCase)).All(k => k.Value == WordKinds.Noun), "the model's kinds kept by word");
            var asked = c.Composer.Tagged.Single();
            Assert.True(asked.Count == cuttable.Count && asked.All(a => a.Line.Contains(a.Word, StringComparison.OrdinalIgnoreCase)),
                "each word asked once, with a line the character said it in: " + string.Join(" | ", asked.Select(a => $"{a.Word} in «{a.Line}»")));
            // Read again: nothing new, nothing asked; the kinds come from the project.
            var again = c.Engine.GetWordKindsAsync(c.Project, c.Mando, CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(again.Tagged && c.Composer.Tagged.Count == 1 && again.Kinds.SequenceEqual(kinds.Kinds), "kept: the model is not asked again");
            Assert.True(ProjectStore.ReadSetting(c.S.W.ProjectFolder, $"word_kinds:{c.Mando:N}") is { Length: > 0 }, "kept in the project");
        });

        t.Add("composer live console: the grounded stages and the part the review says fails; the request gives the inventory and the reviews (D232)", () =>
        {
            using var c = new Composing(composition: false);
            var stages = new List<ComposerProgressDto>();
            c.Composer.Lines = ask =>
            {
                // The grounded composer says which stage it is in; the console follows it.
                foreach (var stage in new[] { ComposerStages.Preparing, ComposerStages.Ideas, ComposerStages.Lines })
                {
                    ask.Stage!(stage);
                    stages.Add(c.Engine.GetComposerProgress(c.Project));
                }
                return ["follow me now thanks for the help friend"];
            };
            // Low, so a second round is asked with the first one's review.
            c.Composer.Scores = _ => 2;
            c.Composer.Reasons = _ => "turn - it does not land";
            var answer = c.Engine.ProposeAsync(c.Project, new ComposerProposeRequest(c.Mando, "un chiste", null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(stages.Take(3).Select(s => s.Stage).SequenceEqual([ComposerStages.Preparing, ComposerStages.Ideas, ComposerStages.Lines])
                && stages.All(s => s is { Running: true, VoiceName: "Mando" }) && stages[0].Round == 1,
                "the stages in order: " + string.Join(", ", stages.Select(s => $"{s.Round}:{s.Stage}")));
            var asks = c.Composer.Asks.Where(a => a.Request is not null).ToList();
            Assert.True(asks.Count >= 2 && asks.All(a => a.Inventory is { Runs.Count: > 0 }) && asks[0].Feedback is { Count: 0 }
                && asks[1].Feedback!.Any(f => f is { Line: "Follow me now, thanks for the help friend.", Score: 2, Reason: "turn - it does not land" }),
                $"the whole inventory, and the earlier rounds' reviews: {asks.Count} asks; "
                + string.Join(" / ", asks.Select(a => $"{a.Inventory?.Runs.Count} runs, " + string.Join(", ", a.Feedback?.Select(f => $"{f.Line} {f.Score} {f.Reason}") ?? []))));
            var line = c.Engine.GetComposerConsole(c.Project).Entries[^1].Lines.First(l => l.Score is not null);
            Assert.True(line is { Part: "turn", Review: "it does not land", Score: 2 }, $"the part apart from the reason: {line.Part} «{line.Review}»");
            Assert.True(answer.Proposals.Count == 1 && answer.Proposals[0].Review == "it does not land", "a proposal's review without its part: " + answer.Proposals[0].Review);
        });

        t.Add("composer takes and characters: another take montages the clip again; a removed character's composed clips wait again", () =>
        {
            using var c = new Composing(composition: false);
            // «follow» said twice between pauses: two takes of one piece.
            var more = new List<Line> { new(40, 41, "Follow", "Mando") };
            c.S.MandoFile("ep2", more);
            QuietBetweenWords(c.S, [.. MandoLines, .. more], 600_000);
            var line = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "stay down womp rat follow"));
            var refs = line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs)).ToList();
            var saved = c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, refs, ComposedOrigin.Typed, null), CancellationToken.None).GetAwaiter().GetResult();
            var clip = saved.Library.Clips.Single(x => x.Id == saved.Produced.Single());
            Assert.True(clip.Pieces!.Count == 2, "two pieces");
            Assert.True(clip.Pieces[1].Takes.Count == 2, $"«follow» has two takes: {clip.Pieces[1].Takes.Count}");
            {
                var other = clip.Pieces[1].Takes[(clip.Pieces[1].Take + 1) % clip.Pieces[1].Takes.Count];
                var changed = c.Engine.SetComposedPiecesAsync(c.Project, clip.Id,
                    new ComposedPiecesRequest([refs[0], new ComposedPieceRef(other.ItemId, other.StartMs, other.EndMs)]), CancellationToken.None).GetAwaiter().GetResult();
                var now = changed.Library.Clips.Single(x => x.Id == changed.Produced.Single());
                Assert.True(now.Pieces![1].StartMs == other.StartMs && changed.Library.Clips.Count(x => x.Composed) == 1, "the other take, one clip");
                clip = now;
            }
            Assert.Fails(ErrorCodes.ClipEditInvalid, () => c.Engine.SetComposedPiecesAsync(c.Project, clip.Id, new ComposedPiecesRequest([refs[0]]), CancellationToken.None).GetAwaiter().GetResult());
            c.Engine.SaveClipAsync(c.Project, clip.Id, new ClipSaveRequest(0, clip.EndMs, null, [new ClipFragmentRequest(c.Mando, "insult")], null), CancellationToken.None).GetAwaiter().GetResult();
            c.Engine.RemoveVoice(c.Project, c.Mando);
            var after = c.Engine.GetClips(c.Project).Clips.Single(x => x.Composed);
            Assert.True(after.State == ClipState.Pending && after.VoiceId is null, "pending again, without character");
            Assert.True(File.Exists(Path.Combine(c.S.W.ProjectFolder, "composed", after.Id + ".wav")), "its master stays");
        });

        // ------------------------------------------------------------------ the export marks (audit §3)
        t.Add("composer export: «_compuesta» in the name, «composed» and its pieces in the catalog, the .cvo variant named after the file", () =>
        {
            using var c = new Composing(composition: false);
            var line = c.Engine.CoverLine(c.Project, new ComposerLineRequest(c.Mando, "stay down womp rat"));
            var refs = line.Pieces.Select(p => new ComposedPieceRef(p.ItemId, p.StartMs, p.EndMs)).ToList();
            var id = c.Engine.SaveComposedAsync(c.Project, new ComposerMontageRequest(c.Mando, refs, ComposedOrigin.Typed, null), CancellationToken.None)
                .GetAwaiter().GetResult().Produced.Single();
            var duration = c.Engine.GetClips(c.Project).Clips.Single(x => x.Id == id).EndMs;
            c.Engine.SaveClipAsync(c.Project, id, new ClipSaveRequest(0, duration, null, [new ClipFragmentRequest(c.Mando, "insult")], null), CancellationToken.None)
                .GetAwaiter().GetResult();
            var preview = c.Engine.PreviewExport(c.Project, new ExportRequest("wav-48", null));
            Assert.True(preview.Files >= 1 && preview.Blocked is null, $"the composed clip goes out: {preview.Files} {preview.Blocked}");
            c.Engine.StartExport(c.Project, new ExportRequest("wav-48", null));
            c.S.WaitUntil(() => c.Engine.GetExportState(c.Project).Run is { Outcome: not ExportOutcome.Running }, "the export");
            var folder = Path.Combine(c.S.W.Temp.Sub("Exportaciones"), "Mandalorian", "WAV 48 kHz");
            var file = Directory.GetFiles(folder, "*_compuesta.wav").Select(Path.GetFileName).Single();
            Assert.True(file!.StartsWith("Mando_insult1_stay_down_womp_rat", StringComparison.Ordinal), $"numbered as a real clip, marked: {file}");
            using var json = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder, "catalog.json")));
            var entry = json.RootElement.GetProperty("clips").EnumerateArray().Single(e => e.GetProperty("file").GetString() == file);
            Assert.True(entry.GetProperty("composed").GetBoolean(), "composed in the catalog");
            var pieces = entry.GetProperty("pieces").EnumerateArray().ToList();
            Assert.True(pieces.Count == line.Pieces.Count && pieces.All(p => p.GetProperty("source").GetString()!.Length > 0 && p.GetProperty("end").GetDouble() > p.GetProperty("start").GetDouble()),
                "its pieces with their source and times");
            var csv = File.ReadAllText(Path.Combine(folder, "catalog.csv"));
            Assert.True(csv.Contains(";composed;pieces", StringComparison.Ordinal) && csv.Contains(";yes;", StringComparison.Ordinal), "and in the CSV");
            c.Engine.StartExport(c.Project, new ExportRequest("overlay", c.Mando));
            c.S.WaitUntil(() => c.Engine.GetExportState(c.Project).Run is { Outcome: not ExportOutcome.Running, ProfileId: "overlay" }, "the .cvo");
            var cvo = Path.Combine(c.S.W.Temp.Sub("Exportaciones"), "Mandalorian", "CrossVoice Overlay", "Mando.cvo");
            Assert.True(File.Exists(cvo), "the .cvo");
            var profile = System.Text.Encoding.UTF8.GetString(ExportTests.ReadCvo(cvo)["profile.json"]);
            Assert.True(profile.Contains(Path.GetFileNameWithoutExtension(file), StringComparison.Ordinal), "the variant is named after the file, with the mark");
        });

        t.Add("library at scale (D231): with 7,000 clips and 300 composed lines a decision answers only its clip, and the Library is read once per character", () =>
        {
            using var c = new Composing();
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            c.Engine.PauseExtraction(c.Project);
            var folder = c.S.W.ProjectFolder;
            // Futurama's scale (7,290 clips, 448 composed): copies of the extracted clips and composed lines, straight into the store.
            var model = ProjectStore.ReadClips(folder).First(x => x.Kind == ClipKind.Speech);
            var extraction = ProjectStore.ReadExtractions(folder).Single();
            var copies = Enumerable.Range(0, 7000).Select(i => model with
            {
                Id = $"perf{i:D16}", StartMs = 30_000 + i * 80L, EndMs = 31_500 + i * 80L, State = ClipState.Pending, Reasons = [ClipReasons.Category],
                Reviewed = false, CreatedUtc = model.CreatedUtc.AddSeconds(-i),
            }).ToList();
            ProjectStore.SaveExtraction(folder, extraction, copies, _ => { }, _ => false);
            var line = ProjectStore.ReadComposed(folder).First();
            for (var i = 0; i < 300; i++) ProjectStore.SaveComposed(folder, line with { Id = $"k{i:D19}", CreatedUtc = line.CreatedUtc.AddSeconds(-i - 1) });
            c.Engine.GetClips(c.Project);
            var reads = ProjectStore.ClipsReads;
            var library = c.Engine.GetClips(c.Project);
            reads = ProjectStore.ClipsReads - reads;
            Assert.True(library.Clips.Count > 7300 && library.Composed > 300 && library.Clips.Where(x => x.Composed).All(x => x.Pieces is { Count: > 0 }), "the whole Library, pieces and all");
            // Before D231 every clip was read again, and the character's inventory checked, for each composed line (12 s in Futurama).
            Assert.True(reads <= 2, $"the clips are read once per Library read, not once per composed line: {reads}");
            var fullBytes = JsonSerializer.SerializeToUtf8Bytes(library, Engine.Client.HostClient.Json).Length;

            var revisions = new List<long>();
            c.Engine.EventRaised += e => { if (e.Kind == HostEventKinds.ClipsChanged) lock (revisions) revisions.Add(long.Parse(e.Data["revision"])); };
            var pending = library.Clips.First(x => x.Id.StartsWith("perf", StringComparison.Ordinal));
            var category = library.CategoryChoices!.First(x => x.Kind != CategoryKinds.Sound).Id;
            var approved = c.Engine.SaveClipAsync(c.Project, pending.Id, new ClipSaveRequest(pending.StartMs, pending.EndMs, null, [new ClipFragmentRequest(c.Mando, category)], null),
                CancellationToken.None).GetAwaiter().GetResult();
            var answerBytes = JsonSerializer.SerializeToUtf8Bytes(approved, Engine.Client.HostClient.Json).Length;
            Assert.True(approved.Partial && approved.Library.Clips.Single().Id == pending.Id && approved.Library.Clips[0].State == ClipState.Published, "only the approved clip");
            Assert.True(answerBytes * 50 < fullBytes, $"a small answer: {answerBytes} of the Library's {fullBytes} bytes");
            var after = c.Engine.GetClips(c.Project);
            var a = approved.Library;
            Assert.True(a.Total == after.Total && a.Published == after.Published && a.Pending == after.Pending && a.Rejected == after.Rejected && a.Composed == after.Composed
                && a.Due == after.Due && a.Voices.SequenceEqual(after.Voices) && a.Categories.SequenceEqual(after.Categories)
                && a.CharacterChoices!.SequenceEqual(after.CharacterChoices!), "the counters and choices of the whole Library");
            lock (revisions) Assert.True(revisions.Count == 1 && approved.Library.Revision == revisions[0] && after.Revision == revisions[0],
                $"the event's revision is in the answer, so the client does not read the Library again: {string.Join(',', revisions)} / {approved.Library.Revision}");
            var rejected = c.Engine.RejectClip(c.Project, pending.Id);
            Assert.True(rejected.Partial && rejected.Library.Clips.Single().State == ClipState.Rejected && rejected.Library.Rejected == after.Rejected + 1, "a rejection too");
            // The copies overlap one another, so «Deshacer» is tried on a clip of the extraction.
            var own = after.Clips.First(x => !x.Composed && !x.Id.StartsWith("perf", StringComparison.Ordinal) && x.State == ClipState.Published);
            c.Engine.RejectClip(c.Project, own.Id);
            var undone = c.Engine.UndoClip(c.Project, own.Id);
            Assert.True(undone.Partial && undone.Library.Clips.Single() is { State: ClipState.Published } back && back.Id == own.Id, "and an undo");
            var composed = after.Clips.First(x => x.Composed && x.State == ClipState.Pending);
            var published = c.Engine.SaveClipAsync(c.Project, composed.Id, new ClipSaveRequest(0, composed.EndMs, null, [new ClipFragmentRequest(c.Mando, composed.CategoryId)], null),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(published.Partial && published.Library.Clips.Single() is { Composed: true, State: ClipState.Published, Pieces.Count: > 0 }, "a composed line with its pieces");
            // A decision that makes other clips answers the whole Library.
            var split = after.Clips.First(x => !x.Composed && !x.Id.StartsWith("perf", StringComparison.Ordinal) && x.Kind == ClipKind.Speech
                && x.State != ClipState.Rejected && x.EndMs - x.StartMs > 1000);
            var whole = c.Engine.SaveClipAsync(c.Project, split.Id, new ClipSaveRequest(split.StartMs, split.EndMs, [(split.StartMs + split.EndMs) / 2],
                [new ClipFragmentRequest(c.Mando, category), new ClipFragmentRequest(c.Mando, category)], null), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(!whole.Partial && whole.Produced.Count == 2 && whole.Library.Clips.Count > 7000, "a split answers the whole Library");
        });
    }
}
