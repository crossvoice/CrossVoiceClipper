using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D278: what my answers already say about the phrases I have not answered: the nearest answers' rule, the order of «Muestras
/// por asignar» (voices not known yet first, never one voice twice in a row, answered samples outside the cards' count), a voice I keep
/// saying «No» to offered as a possible new character (named, undone, set aside), and a character's suggestions after a few «No» to one
/// other voice (the Nixon case).</summary>
static partial class VoiceTests
{
    /// <summary>A two-dimensional fingerprint at <paramref name="similarity"/> to (1, 0).</summary>
    static float[] At(double similarity) => [(float)similarity, (float)Math.Sqrt(1 - similarity * similarity)];

    static LabelRecord Answer(PhraseLabelKind kind, Guid? voice, float[] vector) =>
        new(Guid.NewGuid().ToString("N")[..20], Guid.Empty, kind, voice, 0, 1000, "", vector, DateTimeOffset.UnixEpoch);

    static bool Says(PhraseDto phrase, string voice) => phrase.Text.TrimEnd('.').EndsWith("said by " + voice, StringComparison.Ordinal);

    public static void RegisterAnswers(TestRunner t)
    {
        t.Add("voices (D278): my nearest answer at 0.5 names a phrase's voice; otherwise 4 of the 5 nearest when the nearest is at 0.35", () =>
        {
            var x = Guid.NewGuid();
            var phrase = At(1);
            var near = new NearestAnswers([Answer(PhraseLabelKind.Voice, x, At(0.6)), Answer(PhraseLabelKind.Other, null, At(0.55))]);
            Assert.True(near.Nearest(phrase) == (true, x), "the nearest at 0.5 or more names it");
            var rejected = new NearestAnswers([Answer(PhraseLabelKind.Other, x, At(0.52)), Answer(PhraseLabelKind.Voice, x, At(0.3))]);
            Assert.True(rejected.Nearest(phrase) == (true, null), "a «No» names it a voice I turned away, whoever's suggestion it was");
            var agree = new NearestAnswers([.. new[] { 0.45, 0.44, 0.43, 0.2 }.Select(s => Answer(PhraseLabelKind.Voice, x, At(s))),
                Answer(PhraseLabelKind.Other, null, At(0.42))]);
            Assert.True(agree.Nearest(phrase) == (true, x), "4 of the 5 nearest agree, the nearest at 0.35 or more");
            var split = new NearestAnswers([.. new[] { 0.45, 0.44, 0.43 }.Select(s => Answer(PhraseLabelKind.Voice, x, At(s))),
                Answer(PhraseLabelKind.Other, null, At(0.42)), Answer(PhraseLabelKind.Other, null, At(0.41))]);
            Assert.True(split.Nearest(phrase) == (false, null), "3 of 5 say nothing");
            var far = new NearestAnswers([.. new[] { 0.34, 0.33, 0.32, 0.31, 0.3 }.Select(s => Answer(PhraseLabelKind.Noisy, x, At(s)))]);
            Assert.True(far.Nearest(phrase) == (false, null), "five that agree, the nearest under 0.35, say nothing");
            var mixed = new NearestAnswers([Answer(PhraseLabelKind.Mixed, null, At(0.9))]);
            Assert.True(mixed.Nearest(phrase) == (false, null) && mixed.Count == 0, "«Varias voces» says nothing");
        });

        t.Add("voices (D278): the spread never puts one voice twice in a row when another can come between", () =>
        {
            static bool Same(string a, string b) => a[0] == b[0];
            var items = new[] { "a1", "a2", "b1", "a3", "a4", "c1", "c2", "b2" };
            var spread = VoiceSpread.Spread(items, Same).ToList();
            Assert.True(spread.Order().SequenceEqual(items.Order()), "every item, once: " + string.Join(" ", spread));
            Assert.True(spread.Zip(spread.Skip(1)).All(p => !Same(p.First, p.Second)), "never twice in a row: " + string.Join(" ", spread));
            Assert.True(spread.Take(2).SequenceEqual(["a1", "b1"]), "the rest keeps its order: " + string.Join(" ", spread));
            Assert.True(VoiceSpread.Spread(items, Same).Take(4).SequenceEqual(spread.Take(4)), "a shorter read begins as a longer one");
            var alone = VoiceSpread.Spread(new[] { "a1", "a2", "a3" }, Same).ToList();
            Assert.True(alone.SequenceEqual(["a1", "a2", "a3"]), "one voice alone still comes whole");
        });

        t.Add("voices (D278): «Muestras por asignar» brings first the voices my answers do not know; a voice I said «No» to goes last", () =>
        {
            using var w = new World();
            w.AddFile("e1", Script(18, 14, ("Mando", 1), ("Cara", 1), ("Greef", 1)));
            w.AddFile("e2", Script(18, 14, ("Kuiil", 1), ("Cara", 1), ("Greef", 1)));
            w.WaitPrepared(2);
            var cara = w.Voices(500).Pool.First(p => Says(p, "Cara"));
            w.Engine.SetPhraseLabel(w.Project, cara.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            var cards = w.Voices(500).Pool.Where(p => p.Label is null).ToList();
            var firstCara = cards.FindIndex(p => Says(p, "Cara"));
            Assert.True(firstCara > 0 && cards.Skip(firstCara).All(p => Says(p, "Cara")),
                "every Cara card after the others: " + string.Join(", ", cards.Select(Speaker)));
            // Never one voice twice in a row while another voice is still to come.
            var unknown = cards.Take(firstCara).ToList();
            Assert.True(Enumerable.Range(0, unknown.Count - 1).All(i => Speaker(unknown[i]) != Speaker(unknown[i + 1])
                    || unknown.Skip(i + 1).All(p => Speaker(p) == Speaker(unknown[i]))),
                "never one voice twice in a row: " + string.Join(", ", unknown.Select(Speaker)));
            // Answered samples do not take the cards' places: a tab opened after many answers still has its cards.
            var few = w.Voices(5);
            Assert.True(few.PoolAssigned == 1 && few.Pool.Count(p => p.Label is null) == 5 && few.Pool.Count == 6, $"5 cards and the answered one: {few.Pool.Count}");
            Assert.True(few.Pool.Where(p => p.Label is null).Select(p => p.Id).SequenceEqual(cards.Take(5).Select(p => p.Id)), "«Otras 10» goes on where the first read stopped");
        });

        t.Add("voices (D278): three «No» to one voice in two files offer a possible new character; named, undone, set aside", () =>
        {
            using var w = new World();
            w.AddFile("f1", Script(20, 14, ("Mando", 1), ("Greef", 1)));
            w.AddFile("f2", Script(20, 14, ("Mando", 1), ("Greef", 1)));
            w.WaitPrepared(2);
            var greefs = w.Voices(500).Pool.Where(p => Says(p, "Greef")).ToList();
            var first = greefs.Where(p => p.ItemId == greefs[0].ItemId).Take(2).ToList();
            var other = greefs.First(p => p.ItemId != greefs[0].ItemId);
            foreach (var p in first) w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            Assert.Equal(0, w.Voices().NewVoices!.Count, "two «No» offer nothing");
            w.Engine.SetPhraseLabel(w.Project, other.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            var offered = w.Voices().NewVoices!.Single();
            Assert.True(offered.PhraseIds.Count == 3 && offered.Items == 2 && offered.Listed == 3 && offered.Phrases.Count == 3 && offered.NotOf.Count == 0,
                $"three «No» in two files: {offered.PhraseIds.Count}, {offered.Items}");
            Assert.True(offered.Phrases.All(p => Says(p, "Greef") && p.Label == PhraseLabelKind.Other), "its phrases are the «No»");

            // Named: its «No» become the new character's references, and it is recognized at once.
            var greef = w.Engine.NameNewVoice(w.Project, new NewVoiceNameRequest(offered.PhraseIds, null, "Greef"));
            var voices = w.Voices();
            Assert.True(greef.Name == "Greef" && greef.References == 3 && greef.State == VoiceState.Recognized, $"Greef with 3 references: {greef.References}");
            Assert.True(voices.NewVoices!.Count == 0 && voices.Voices.Any(v => v.Id == greef.Id), "no longer offered");
            Assert.True(ProjectStore.ReadVoices(w.ProjectFolder).Labels.Where(l => offered.PhraseIds.Contains(l.PhraseId))
                .All(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == greef.Id), "stored as Greef's references");

            // «Deshacer»: the «No» come back and the character it created goes.
            w.Engine.UndoNewVoice(w.Project, greef.Id);
            voices = w.Voices();
            Assert.True(voices.Voices.All(v => v.Id != greef.Id) && voices.NewVoices!.Single().PhraseIds.Order().SequenceEqual(offered.PhraseIds.Order()),
                "Greef gone, the voice offered again");
            Assert.True(ProjectStore.ReadVoices(w.ProjectFolder).Labels.Where(l => offered.PhraseIds.Contains(l.PhraseId))
                .All(l => l.Kind == PhraseLabelKind.Other && l.VoiceId is null), "«No es de la lista» again");
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.UndoNewVoice(w.Project, greef.Id));

            // A name that is already a character's adds the phrases to it, and «Deshacer» keeps that character.
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            var added = w.Engine.NameNewVoice(w.Project, new NewVoiceNameRequest(offered.PhraseIds, null, "mando"));
            Assert.True(added.Id == mando.Id && added.References == 3, "added to Mando");
            w.Engine.UndoNewVoice(w.Project, mando.Id);
            Assert.True(w.Voices().Voices.Any(v => v.Id == mando.Id) && w.Voices().NewVoices!.Count == 1, "Mando stays, the voice is offered again");

            // «No me interesa»: not offered again, until three more «No» of that voice.
            w.Engine.SetAsideNewVoice(w.Project, new NewVoiceSetAsideRequest(offered.PhraseIds));
            Assert.Equal(0, w.Voices().NewVoices!.Count, "set aside");
            var more = w.Voices(500).Pool.Where(p => p.Label is null && Says(p, "Greef")).ToList();
            foreach (var p in more.Take(2)) w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            Assert.Equal(0, w.Voices().NewVoices!.Count, "two more «No» offer nothing");
            w.Engine.SetPhraseLabel(w.Project, more[2].Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            Assert.Equal(6, w.Voices().NewVoices!.Single().PhraseIds.Count, "three more offer it again, whole");
            Assert.Fails(ErrorCodes.PhraseNotFound, () => w.Engine.SetAsideNewVoice(w.Project, new NewVoiceSetAsideRequest(["nothing"])));
        });

        t.Add("voices (D278): after a «No» to one actor's other voice on a character's suggestions, that voice is not suggested to it again", () =>
        {
            using var w = new World();
            w.Preparer.Noise = 0.6;
            // Cara keeps the files from sounding like one voice (D85's question).
            w.AddFile("n1", Script(60, 14, ("Mando", 2), ("Mando*Nixon", 1), ("Cara", 1)));
            w.AddFile("n2", Script(60, 14, ("Mando", 2), ("Mando*Nixon", 1), ("Cara", 1)));
            w.WaitPrepared(2);
            var mando = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Mando"));
            Confirm(w, mando.Id, "Mando", 6);
            // A strictness fixed by hand, so a «No» does not move it (as D237's fixed threshold left Zoiberg's).
            w.Engine.SetVoiceStrictness(w.Project, mando.Id, new VoiceStrictnessRequest(0.35, 0.10));
            var suggestions = w.Engine.GetVoice(w.Project, mando.Id).Suggestions.Where(s => !s.Attributed).ToList();
            Assert.True(suggestions.Count(s => Says(s, "Mando*Nixon")) >= 2, "the other voice fills the suggestions at first: " + string.Join(", ", suggestions.Select(Speaker)));
            var nixon = suggestions.First(s => Says(s, "Mando*Nixon"));
            w.Engine.SetPhraseLabel(w.Project, nixon.Id, new PhraseLabelRequest(PhraseLabelKind.Other, mando.Id, null));
            suggestions = w.Engine.GetVoice(w.Project, mando.Id).Suggestions.Where(s => !s.Attributed).ToList();
            Assert.True(suggestions.All(s => !Says(s, "Mando*Nixon")), "after one «No» its voice is left out: " + string.Join(", ", suggestions.Select(Speaker)));
            // It is still doubtful for Mando, so nothing of it is recognized as his; only his suggestions leave it.
            Assert.True(w.Engine.GetVoice(w.Project, mando.Id).Count.Doubtful > 0, "its phrases stay doubtful for Mando");
        });
    }
}
