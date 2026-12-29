using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using static CrossVoiceClipper.Tests.ExtractionTests;
using static CrossVoiceClipper.Tests.VoiceTests;

namespace CrossVoiceClipper.Tests;

/// <summary>D312: what the first transcription left without words is transcribed again, only what passes the rules is kept, and a file
/// prepared before gets it when it is extracted again, without losing or repeating anything it had.</summary>
static class SecondPassTests
{
    static TranscriptWord W(double start, double end, string text, double probability = 0.9) => new(start, end, " " + text, probability);
    static string Texts(IEnumerable<SplitPhrase> phrases) => string.Join("|", phrases.Select(p => p.Text));

    /// <summary>The project as an earlier Clipper left it a day ago: prepared, without knowing of a second pass.</summary>
    static void Before(Setup s)
    {
        ProjectStore.WriteSetting(s.W.ProjectFolder, "second_pass", null);
        s.W.Time.Now = s.W.Time.Now.AddDays(1);
    }

    static List<PhraseRecord> Phrases(Setup s, Guid item) => ProjectStore.ReadPhrases(s.W.ProjectFolder, [item])[item];

    public static void Register(TestRunner t)
    {
        t.Add("second pass (D312): the windows cover every stretch without words of a second or more, are cut inside them and last at most 25 s", () =>
        {
            Assert.Equal(0, SecondPass.Windows([W(0.2, 5, "a"), W(5.5, 10, "b")], 10.5).Count, "nothing to look at");
            var all = SecondPass.Windows([], 60);
            Assert.True(all[0].Start == 0 && all[^1].End == 60 && all.Zip(all.Skip(1)).All(p => p.First.End == p.Second.Start), "a file without words, whole");
            var words = Enumerable.Range(0, 200).Where(i => i % 10 < 7).Select(i => W(i, i + 0.9, "w")).ToList();
            var windows = SecondPass.Windows(words, 200);
            Assert.True(windows.All(w => w.End - w.Start is > 0 and <= SecondPass.MaxWindow), "at most 25 s");
            for (var gap = 0; gap < 20; gap++)
                for (var at = gap * 10 + 7.0; at < gap * 10 + 9.9; at += 0.5)
                    Assert.True(windows.Any(w => w.Start <= at && at <= w.End), $"second {at} is looked at");
            Assert.True(windows.Where(w => w.End < 200).All(w => words.All(x => w.End <= x.Start || w.End >= x.End)), "no window cuts a word");
            // Speech without a pause for 60 s: only the windows with something missing are looked at.
            var dense = Enumerable.Range(0, 60).Select(i => W(i, i + 0.95, "w")).ToList();
            Assert.True(SecondPass.Windows(dense, 63).All(w => w.End > 60), "only the end");
        });

        t.Add("second pass (D312): words already there, doubtful ones and scraps of a sentence are left out", () =>
        {
            List<TranscriptWord> first = [W(10, 10.5, "Get"), W(10.5, 11, "off."), W(20, 20.5, "and")];
            Transcript Heard(double quality, params TranscriptWord[] words) => new("en", 60, [new TranscriptSegment(0, 25, "", quality, words)]);
            Assert.Equal("Thank you, Padre.", Texts(SecondPass.Phrases(Heard(-0.3, W(5, 5.4, "Thank"), W(5.4, 5.6, "you,"), W(5.6, 6, "Padre."),
                W(10.05, 10.5, "Get"), W(10.5, 11.05, "off.")), first)), "the line that was missing, and not the one that was there");
            Assert.Equal("", Texts(SecondPass.Phrases(Heard(-0.3, W(5, 5.4, "Thank", 0.5), W(5.4, 5.6, "you.", 0.6)), first)), "words it is not sure of");
            Assert.Equal("", Texts(SecondPass.Phrases(Heard(-0.8, W(5, 5.4, "Thank"), W(5.4, 5.6, "you.")), first)), "a window it is not sure of");
            Assert.Equal("", Texts(SecondPass.Phrases(Heard(-0.3, W(19.6, 19.95, "bread"), W(20, 20.5, "and"), W(20.55, 20.9, "butter")), first)),
                "one or two words of a sentence that was there");
            Assert.Equal("Yes.", Texts(SecondPass.Phrases(Heard(-0.3, W(19.6, 19.95, "Yes."), W(20, 20.5, "and")), first)), "a whole sentence of one word");
            Assert.Equal("I like my bread", Texts(SecondPass.Phrases(Heard(-0.3, W(18.8, 19, "I"), W(19, 19.3, "like"), W(19.3, 19.6, "my"), W(19.6, 19.95, "bread"),
                W(20, 20.5, "and")), first)), "a longer piece says something");
            Assert.Equal(0, SecondPass.Phrases(Heard(-0.3), first).Count, "nothing heard");
        });

        t.Add("second pass (D312): a phrase counts where the sound model hears speech, in any window that touches it", () =>
        {
            var rows = Enumerable.Range(0, 10).Select(i => new[] { i == 4 ? 0.5f : 0.1f }).ToList();
            SplitPhrase P(double start, double end) => new(start, end, "x", -0.2);
            Assert.True(SecondPass.Spoken(P(4.5, 5), 2, 1, 0, rows) && SecondPass.Spoken(P(5.5, 5.9), 2, 1, 0, rows) && SecondPass.Spoken(P(3.8, 4.2), 2, 1, 0, rows), "the window at 4–6 s");
            Assert.True(!SecondPass.Spoken(P(1, 2), 2, 1, 0, rows) && !SecondPass.Spoken(P(6.5, 7), 2, 1, 0, rows), "elsewhere, nobody speaks");
            Assert.True(!SecondPass.Spoken(P(30, 31), 2, 1, 0, rows), "past the last window, that one counts");
            Assert.True(SecondPass.Spoken(P(1, 2), 2, 1, -1, rows) && SecondPass.Spoken(P(1, 2), 2, 1, 0, []), "without the sound model nothing is left out");
        });

        t.Add("second pass (D312): a file prepared now has the lines that were missed, and never what was made up over music", () =>
        {
            using var s = new Setup(new FakeSounds((29, 34, "speech", 0.8f), (39, 44, "music", 0.8f)));
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando"), new Line(40, 42, "Thanks for watching", "Mando")];
            var (_, item, _) = s.MandoFile("ep1", MandoLines());
            var phrases = Phrases(s, item);
            Assert.Equal(MandoLines().Count + 1, phrases.Count, "one more line: " + string.Join("|", phrases.Select(p => p.Text)));
            var found = phrases.Single(p => p.Text == "Follow me padre.");
            Assert.True(found.Vector is not null && found.StartMs == 30_000 && ProjectStore.ReadPhraseWords(s.W.ProjectFolder, item)[found.Id].Count == 3, "with its voice and its words");
            Assert.True(phrases.Zip(phrases.Skip(1)).All(p => p.First.StartMs < p.Second.StartMs), "in its place");
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Assert.True(s.Engine.GetClips(s.Project).Clips.Any(c => c.Text.Contains("padre")), "and it gives a clip");
            s.Engine.Reextract(s.Project, item);
            s.WaitDone();
            Assert.Equal(1, s.W.Preparer.SecondPasses, "extracted again, it is not looked at twice");
        });

        t.Add("second pass (D312): a file from before waits for «Volver a extraer», which only adds what was missed", () =>
        {
            using var s = new Setup(new FakeSounds((29, 34, "speech", 0.8f)));
            var (_, item, mando) = s.MandoFile("ep1", MandoLines());
            var label = Phrases(s, item)[0].Id;
            s.Engine.SetPhraseLabel(s.Project, label, new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project).Clips;
            var published = clips.Where(c => c.State == ClipState.Published).Select(c => c.Id).ToList();
            Assert.True(published.Count > 0, "something published");
            Before(s);
            var before = Phrases(s, item);
            var (transcribed, passes, embedded) = (s.W.Preparer.Transcriptions, s.W.Preparer.SecondPasses, s.W.Preparer.SpansEmbedded);
            s.W.Preparer.Missed["ep1"] = [new Line(30, 31, "Follow me padre", "Mando")];

            // Opened by this Clipper, nothing is done again by itself.
            s.Engine.CloseProject(s.Project);
            s.Engine.OpenProject(s.Project);
            Thread.Sleep(300);
            Assert.True(s.W.Preparer.SecondPasses == passes && s.W.Item(s.W.Sources().Sources.Single().Id).Preparation == PreparationState.Prepared, "left as it was");

            // The style of a phrase is worked out while the second pass runs: it stays too.
            var (words, sounds) = (ProjectStore.ReadPhraseWords(s.W.ProjectFolder, item), ProjectStore.ReadSoundWindows(s.W.ProjectFolder, item)!);
            s.W.Preparer.SecondGate = new TaskCompletionSource();
            s.Engine.Reextract(s.Project, item);
            s.WaitUntil(() => s.W.Preparer.SecondPasses == passes + 1, "the second pass at work");
            ProjectStore.SaveStyles(s.W.ProjectFolder, [(before[1].Id, [0.6f, 0.8f])]);
            s.W.Preparer.SecondGate.SetResult();
            s.WaitUntil(() => Phrases(s, item).Count == before.Count + 1, "the second pass");
            s.WaitDone();
            Assert.Equal(transcribed, s.W.Preparer.Transcriptions, "what was heard is not transcribed again");
            Assert.Equal(embedded + 1, s.W.Preparer.SpansEmbedded, "and only the new line's voice is looked at");
            var after = Phrases(s, item);
            Assert.True(before.All(b => after.Any(a => a.Id == b.Id && a.Text == b.Text && a.Quality == b.Quality && a.Unstable == b.Unstable
                && a.Vector!.AsSpan().SequenceEqual(b.Vector))), "every phrase it had is the same");
            var wordsNow = ProjectStore.ReadPhraseWords(s.W.ProjectFolder, item);
            Assert.True(wordsNow.Count == after.Count && words.All(w => wordsNow[w.Key].SequenceEqual(w.Value)), "with its words");
            var soundsNow = ProjectStore.ReadSoundWindows(s.W.ProjectFolder, item)!;
            Assert.True(soundsNow.Rows.Count == sounds.Rows.Count && soundsNow.Rows.Zip(sounds.Rows).All(x => x.First.SequenceEqual(x.Second)), "and its sounds");
            Assert.True(after.Single(a => a.Id == before[1].Id).Style is [0.6f, 0.8f], "and its style");
            Assert.True(ProjectStore.ReadVoices(s.W.ProjectFolder).Labels.Any(l => l.PhraseId == label), "and my answers");
            var now = s.Engine.GetClips(s.Project).Clips;
            Assert.True(published.All(id => now.Any(c => c.Id == id)) && now.Any(c => c.Text.Contains("padre")), "the published clips stay and the line has its clip");
        });

        t.Add("second pass (D312): «Volver a extraer» of the whole Library gives it to every file that lacks it", () =>
        {
            using var s = new Setup();
            s.MandoFile("ep1", MandoLines());
            s.MandoFile("ep2", [new Line(5, 7, "Follow the stars", "Mando")]);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone(2);
            Before(s);
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando")];
            s.W.Preparer.Missed["ep2"] = [new Line(40, 42, "Thanks for that", "Mando")];
            var passes = s.W.Preparer.SecondPasses;
            s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(false, null));
            s.WaitClips(c => c.Any(x => x.Text.Contains("padre")) && c.Any(x => x.Text.Contains("Thanks for that")), "both lines");
            Assert.Equal(passes + 2, s.W.Preparer.SecondPasses, "once per file");
        });

        t.Add("second pass (D312): one character's «Volver a extraer» finds its missed lines and leaves the other clips", () =>
        {
            using var s = new Setup();
            var (source, mando) = s.MandoWithReferences("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Before(s);
            var item = s.W.Item(source).Id;
            var published = s.Engine.GetClips(s.Project).Clips.Where(c => c.State == ClipState.Published).Select(c => c.Id).ToList();
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando"), new Line(40, 42, "Thanks for watching", "Greef")];
            s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(true, mando));
            var clips = s.WaitClips(c => c.Any(x => x.Text.Contains("padre")), "its line");
            s.WaitDone();
            Assert.True(clips.Single(c => c.Text.Contains("padre")).VoiceId == mando && published.All(id => clips.Any(c => c.Id == id)), "its clip, beside the ones it had");
            Assert.True(clips.All(c => !c.Text.Contains("watching")) && Phrases(s, item).Any(x => x.Text.Contains("watching")), "a line of someone else is only a phrase");
        });

        t.Add("second pass (D312): paused, the file waits for it and shows it; a copy of the project waits for it too", () =>
        {
            using var s = new Setup();
            var (source, item, _) = s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Before(s);
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando")];
            var passes = s.W.Preparer.SecondPasses;
            s.Engine.PauseWork(s.Project);
            s.Engine.Reextract(s.Project, item);
            Thread.Sleep(200);
            var waiting = s.Engine.GetExtraction(s.Project);
            Assert.True(waiting.Items.Single() is { Stage: ExtractionStage.Preparing, Percent: null } && s.W.Item(source).Preparation == PreparationState.Queued
                && waiting.Extracted == 0 && s.W.Preparer.SecondPasses == passes, $"in the queue: {waiting.Items.Single().Stage} {s.W.Item(source).Preparation}");
            var copy = s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("Copia", true, true, true, false));
            var setting = ProjectStore.ReadSetting(s.Engine.GetProject(copy.Id).FolderPath, "second_pass");
            Assert.True(setting is not null && setting == ProjectStore.ReadSetting(s.W.ProjectFolder, "second_pass"), "the copy knows it");
            s.Engine.ResumeWork(s.Project);
            s.WaitClips(c => c.Any(x => x.Text.Contains("padre")), "the line, once resumed");
            Assert.Equal(PreparationState.Prepared, s.W.Item(source).Preparation, "prepared again");
        });

        t.Add("second pass (D312): «Volver a extraer» of the whole Library of a paused project goes on, as «Extraer»", () =>
        {
            using var s = new Setup();
            s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Before(s);
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando")];
            s.Engine.PauseWork(s.Project);
            s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(true, null));
            s.WaitClips(c => c.Any(x => x.Text.Contains("padre")), "the line");
            Assert.True(!s.Engine.GetExtraction(s.Project).WorkPaused, "no longer paused");
        });

        t.Add("second pass (D312): «Cancelar» stops it and leaves the file as it was; «Extraer» goes on with it, also after a pause", () =>
        {
            using var s = new Setup();
            var (source, item, _) = s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Before(s);
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando")];
            var (passes, phrases) = (s.W.Preparer.SecondPasses, Phrases(s, item).Count);
            s.W.Preparer.SecondGate = new TaskCompletionSource();
            s.Engine.Reextract(s.Project, item);
            s.WaitUntil(() => s.W.Preparer.SecondPasses == passes + 1, "at work");
            s.Engine.CancelExtraction(s.Project);
            s.WaitUntil(() => s.W.Item(source).Preparation == PreparationState.Prepared, "stopped");
            Thread.Sleep(200);
            var cancelled = s.Engine.GetExtraction(s.Project);
            Assert.True(s.W.Preparer.SecondPasses == passes + 1 && Phrases(s, item).Count == phrases && cancelled.Prepared == 1 && !cancelled.SourcesBusy, "nothing goes on by itself");
            s.Engine.PauseWork(s.Project);
            s.W.Preparer.SecondGate.SetResult();
            s.Engine.StartExtraction(s.Project);
            s.WaitClips(c => c.Any(x => x.Text.Contains("padre")), "the line");
        });

        t.Add("second pass (D312): asked while the file is being extracted, or extracted meanwhile by an earlier Clipper, its lines are extracted", () =>
        {
            using var s = new Setup();
            var (_, item, _) = s.MandoFile("ep1", MandoLines());
            Before(s);
            s.Classifier.Gate = new TaskCompletionSource();
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Classifier.Classified > 0, "classifying");
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando")];
            s.Engine.Reextract(s.Project, item);
            s.Classifier.Gate.SetResult();
            s.WaitClips(c => c.Any(x => x.Text.Contains("padre")), "asked while it ran");

            s.WaitDone();
            Before(s);
            s.W.Preparer.Missed["ep1"].Add(new Line(40, 42, "Thanks for that", "Mando"));
            var extracted = ProjectStore.ReadExtractions(s.W.ProjectFolder).Single(e => e.ItemId == item);
            s.Engine.PauseWork(s.Project);
            s.Engine.Reextract(s.Project, item);
            ProjectStore.SaveExtractionFailure(s.W.ProjectFolder, extracted);
            s.Engine.ResumeWork(s.Project);
            s.WaitClips(c => c.Any(x => x.Text.Contains("Thanks for that")), "extracted by an earlier Clipper");
        });

        t.Add("second pass (D312): in a source with a range, the new lines have the times of the whole file and the others stay", () =>
        {
            using var s = new Setup();
            var lines = Enumerable.Range(0, 6).Select(i => new Line(65.3 + i * 5, 67.1 + i * 5, $"Follow line {i}", "Mando")).ToList();
            var source = s.W.AddFile("ep1", lines);
            s.W.WaitPrepared(1);
            s.Engine.SetSourceRange(s.Project, source, new SourceRangeRequest(60_123, 300_000));
            s.W.WaitPrepared(1);
            var item = s.W.Item(source).Id;
            s.WaitUntil(() => Phrases(s, item).Count == lines.Count, "its lines");
            var before = Phrases(s, item);
            s.Engine.AnswerSource(s.Project, item, new SourceAnswerRequest(s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Mando")).Id, null));
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            Before(s);
            s.W.Preparer.Missed["ep1"] = [new Line(120, 122, "Follow me padre", "Mando"), new Line(20, 22, "Follow me before", "Mando")];
            s.Engine.Reextract(s.Project, item);
            s.WaitUntil(() => Phrases(s, item).Count == before.Count + 1, "the second pass");
            var after = Phrases(s, item);
            Assert.True(before.All(b => after.Any(a => a.Id == b.Id && a.StartMs == b.StartMs && a.EndMs == b.EndMs)), "the ones it had");
            Assert.Equal(120_000L, after.Single(a => a.Text.Contains("padre")).StartMs, "in the time of the file; what is before the range is not there");
        });

        t.Add("second pass (D312): in a file where nothing was heard, it finds the language by itself", () =>
        {
            using var s = new Setup();
            s.W.Language.Piece = _ => new LanguagePiece(null, 0);
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Hasta luego amigo", "Mando")];
            var source = s.W.AddFile("ep1", []);
            s.W.WaitPrepared(1);
            Assert.True(s.W.Preparer.SecondLanguages is [null], "not the language guessed on silence");
            var preparation = ProjectStore.ReadPreparations(s.W.ProjectFolder).Single();
            Assert.True(preparation.Language == "es" && Phrases(s, s.W.Item(source).Id).Count == 1, $"its own: {preparation.Language}");
        });

        t.Add("second pass (D312): a new file where it fails twice is prepared without it, and gets it with «Volver a extraer»", () =>
        {
            using var s = new Setup();
            s.W.Preparer.FailSecondPass = 2;
            s.W.Preparer.Missed["ep1"] = [new Line(30, 32, "Follow me padre", "Mando")];
            var (_, item, _) = s.MandoFile("ep1", MandoLines());
            Assert.True(Phrases(s, item).Count == MandoLines().Count && s.W.Preparer.SecondPasses == 2, "prepared with what was heard");
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            s.W.Time.Now = s.W.Time.Now.AddDays(1);
            s.Engine.Reextract(s.Project, item);
            s.WaitClips(c => c.Any(x => x.Text.Contains("padre")), "the line, later");
        });

        t.Add("second pass (D312): when it fails twice, the file is extracted as it was", () =>
        {
            using var s = new Setup();
            var (source, item, _) = s.MandoFile("ep1", MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project).Clips.Count;
            Before(s);
            var phrases = Phrases(s, item).Count;
            var passes = s.W.Preparer.SecondPasses;
            s.W.Preparer.FailSecondPass = 2;
            s.Engine.Reextract(s.Project, item);
            s.WaitUntil(() => s.W.Preparer.SecondPasses == passes + 2, "two tries");
            s.WaitDone();
            Assert.Equal(ExtractionStage.Done, s.Engine.GetExtraction(s.Project).Items.Single().Stage, "extracted");
            Assert.True(s.W.Item(source).Preparation == PreparationState.Prepared && Phrases(s, item).Count == phrases, "still prepared, with its phrases");
            Assert.Equal(clips, s.Engine.GetClips(s.Project).Clips.Count, "and its clips");
        });
    }
}
