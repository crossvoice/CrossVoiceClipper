using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S7: editing in the Library (D106, D108–D113) with S5's fakes: approving, trimming, splitting and
/// joining with their masters and history, undo, rejecting and recovering, an extraction that keeps what the user
/// decided, extracting a whole Library again with both choices (D109), and reclassification (D22, D70, D83).</summary>
static class EditingTests
{
    /// <summary>A Mando file extracted once with S5's lines, English so nothing is translated.</summary>
    static (Setup S, Guid Item, Guid Mando) Extracted(List<Line>? lines = null)
    {
        var s = new Setup();
        s.English();
        var (_, item, mando) = s.MandoFile("ep1", lines ?? ExtractionTests.MandoLines());
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        return (s, item, mando);
    }

    static ClipDto Clip(Setup s, Func<ClipDto, bool> which) => s.Engine.GetClips(s.Project).Clips.Single(which);

    static ClipSaveRequest Keep(ClipDto clip, Guid voice, string category) =>
        new(clip.StartMs, clip.EndMs, null, [new ClipFragmentRequest(voice, category)], null);

    static string ClipsFolder(Setup s) => Path.Combine(s.W.ProjectFolder, "clips");

    static void ExpectCode(Action action, string code, string what)
    {
        try
        {
            action();
        }
        catch (ClipperException ex) when (ex.Code == code)
        {
            return;
        }
        catch (AggregateException ex) when (ex.InnerException is ClipperException typed && typed.Code == code)
        {
            return;
        }
        throw new Exception($"{what}: expected {code}");
    }

    public static void Register(TestRunner t)
    {
        t.Add("editing: approving a pending clip publishes it as reviewed with no reasons, and «Deshacer» brings it back", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            Assert.True(maybe.State == ClipState.Pending && maybe.Reasons.Contains(ClipReasons.Category) && !maybe.Reviewed, "pending before");
            var change = s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(change.Produced.SequenceEqual([maybe.Id]), "the same clip: only its decision changed");
            var approved = change.Library.Clips.Single(c => c.Id == maybe.Id);
            Assert.True(approved.State == ClipState.Published && approved.Reviewed && approved.Reasons.Count == 0 && approved.UndoSteps == 1, "published, reviewed, undoable");
            Assert.True(File.Exists(Path.Combine(ClipsFolder(s), $"{maybe.Id}.wav")), "its master stays");
            var undone = s.Engine.UndoClip(s.Project, maybe.Id).Library.Clips.Single(c => c.Id == maybe.Id);
            Assert.True(undone.State == ClipState.Pending && !undone.Reviewed && undone.Reasons.SequenceEqual(maybe.Reasons) && undone.UndoSteps == 0, "back as it was");
            ExpectCode(() => s.Engine.UndoClip(s.Project, maybe.Id), ErrorCodes.ClipUndoUnavailable, "nothing left to undo");
        });

        t.Add("editing: trimming cuts a new master from the copy, keeps the old one in the history, and undo puts it back", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            var request = new ClipSaveRequest(follow.StartMs + 150, follow.EndMs - 100, null, [new ClipFragmentRequest(mando, "follow")], null);
            var change = s.Engine.SaveClipAsync(s.Project, follow.Id, request, CancellationToken.None).GetAwaiter().GetResult();
            var trimmed = change.Library.Clips.Single(c => c.Id == change.Produced.Single());
            Assert.True(trimmed.Id != follow.Id && trimmed.StartMs == follow.StartMs + 150 && trimmed.EndMs == follow.EndMs - 100 && trimmed.Reviewed, "a new clip of the new span");
            Assert.Equal(follow.Text, trimmed.Text, "the same words, so the same text");
            var newMaster = Path.Combine(ClipsFolder(s), $"{trimmed.Id}.wav");
            Assert.True(File.Exists(newMaster) && new FileInfo(newMaster).Length > 44 + (trimmed.DurationMs - 5) * 96, "the new master has its length");
            Assert.True(!File.Exists(Path.Combine(ClipsFolder(s), $"{follow.Id}.wav")), "the old master left «clips»");
            var history = Directory.GetDirectories(Path.Combine(ClipsFolder(s), "history")).Single();
            Assert.True(File.Exists(Path.Combine(history, $"{follow.Id}.wav")), "and is kept in the history");
            var back = s.Engine.UndoClip(s.Project, trimmed.Id);
            Assert.True(back.Produced.SequenceEqual([follow.Id]) && back.Library.Clips.Any(c => c.Id == follow.Id && c.StartMs == follow.StartMs) && back.Library.Clips.All(c => c.Id != trimmed.Id), "the old clip back");
            Assert.True(File.Exists(Path.Combine(ClipsFolder(s), $"{follow.Id}.wav")) && !File.Exists(newMaster) && !Directory.Exists(history), "masters back and the history step gone");
            // A clip can be lengthened into its context: the words there join its text (D112 point 2).
            var longer = new ClipSaveRequest(Math.Max(0, follow.StartMs - 3000), follow.EndMs, null, [new ClipFragmentRequest(mando, "follow")], null);
            var grown = s.Engine.SaveClipAsync(s.Project, follow.Id, longer, CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(grown.Library.Clips.Single(c => c.Id == grown.Produced.Single()).DurationMs == follow.EndMs - Math.Max(0, follow.StartMs - 3000), "lengthened");
        });

        t.Add("editing: a cleaned clip is heard with its context cleaned as its save cleans it, in one piece; a clip not cleaned is heard as the copy is", () =>
        {
            using var s = new Setup(new ExtractionTests.FakeSounds((4, 8, "music", 0.6f)));
            s.MandoWithReferences("ep1", [new Line(5, 7, "Follow me now", "Mando")]);
            s.Audio.CleanedVoice = VoiceTests.FakePreparer.Voice("Mando", 50);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project).Clips;
            var follow = clips.Single(c => c.CategoryId == "follow");
            Assert.True(follow.Cleaned, "cleaned at extraction");
            var denoised = s.Audio.Denoised;
            // From 3 s before the clip, 40 s: more than a raw piece of the copy (30 s), and still one piece.
            var from = follow.StartMs - 3000;
            var pcm = s.Engine.GetAudioAsync(s.Project, follow.ItemId, from, 40_000, CancellationToken.None, clean: true).GetAwaiter().GetResult();
            Assert.Equal(denoised + 1, s.Audio.Denoised, "cleaned once");
            Assert.Equal(40_000 * 96, pcm.Length, "the whole stretch in one piece");
            Assert.True(s.Audio.RawCuts[^1] == (from - ExtractionRules.CleanContextMs, 40_000 + 2 * ExtractionRules.CleanContextMs),
                $"cut with the save's half second on each side: {s.Audio.RawCuts[^1]}");
            var copy = s.Engine.GetAudioAsync(s.Project, follow.ItemId, from, 10_000, CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(copy.Length == 10_000 * 96 && !copy.AsSpan().SequenceEqual(pcm.AsSpan(0, copy.Length)), "the cleaned audio, not the copy as it is");
            Assert.Equal(denoised + 1, s.Audio.Denoised, "the copy as it is is not cleaned");
            // At the start of the file there is no half second before it.
            s.Engine.GetAudioAsync(s.Project, follow.ItemId, 200, 3000, CancellationToken.None, clean: true).GetAwaiter().GetResult();
            Assert.True(s.Audio.RawCuts[^1] == (0, 3000 + 200 + ExtractionRules.CleanContextMs), $"from the file's start: {s.Audio.RawCuts[^1]}");
            // Without the audio work it says so, as a save does.
            s.Audio.Ready = false;
            ExpectCode(() => s.Engine.GetAudioAsync(s.Project, follow.ItemId, from, 5000, CancellationToken.None, clean: true).GetAwaiter().GetResult(),
                ErrorCodes.ModelsNotReady, "cleaning without the audio work");
            Assert.Equal(denoised + 2, s.Audio.Denoised, "nothing cleaned without it");
        });

        t.Add("editing: the cleaning is made ready while a cleaned clip is shown, so its save does not wait for it to start; never without the audio work", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            // Not while the queue still works (it keeps the process busy): once it has finished.
            s.WaitUntil(() =>
            {
                s.Engine.ReadyCleaningAsync(CancellationToken.None).GetAwaiter().GetResult();
                return s.Audio.Readied > 0;
            }, "made ready once the queue is idle");
            Assert.Equal(1, s.Audio.Readied, "made ready once");
            s.Audio.Ready = false;
            s.Engine.ReadyCleaningAsync(CancellationToken.None).GetAwaiter().GetResult();
            Assert.Equal(1, s.Audio.Readied, "not without the audio work");
        });

        t.Add("editing: splitting gives fragments with their own words, character and category, and undo joins them again", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var thanks = Clip(s, c => c.Text.StartsWith("Thanks", StringComparison.Ordinal));
            var cut = (thanks.StartMs + thanks.EndMs) / 2 + 100;
            var request = new ClipSaveRequest(thanks.StartMs, thanks.EndMs, [cut], [new ClipFragmentRequest(mando, "thanks"), new ClipFragmentRequest(mando, "follow")], null);
            var change = s.Engine.SaveClipAsync(s.Project, thanks.Id, request, CancellationToken.None).GetAwaiter().GetResult();
            Assert.Equal(2, change.Produced.Count, "two fragments");
            var parts = change.Produced.Select(id => change.Library.Clips.Single(c => c.Id == id)).OrderBy(c => c.StartMs).ToList();
            Assert.True(parts[0].EndMs == cut && parts[1].StartMs == cut && parts[0].CategoryId == "thanks" && parts[1].CategoryId == "follow", "split at the mark, each with its category");
            Assert.True(parts[0].Text.StartsWith("Thanks", StringComparison.Ordinal) && parts[1].Text.EndsWith("friend.", StringComparison.Ordinal)
                && !parts[0].Text.Contains("friend") && parts.All(p => p.Reviewed && p.State == ClipState.Published), $"the words split: «{parts[0].Text}» | «{parts[1].Text}»");
            Assert.True(change.Library.Clips.All(c => c.Id != thanks.Id), "the original went to the history");
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, parts[0].Id, new ClipSaveRequest(parts[0].StartMs, parts[0].EndMs, [parts[0].StartMs + 50],
                [new ClipFragmentRequest(mando, "thanks"), new ClipFragmentRequest(mando, "thanks")], null), CancellationToken.None).GetAwaiter().GetResult(),
                ErrorCodes.ClipEditInvalid, "a fragment shorter than 0.12 s");
            var back = s.Engine.UndoClip(s.Project, parts[1].Id);
            Assert.True(back.Library.Clips.Any(c => c.Id == thanks.Id) && back.Library.Clips.All(c => !change.Produced.Contains(c.Id)), "the whole clip back, both fragments gone");
        });

        t.Add("editing: joining takes the next clip of the same file and character within 1.5 s; a farther one is refused", () =>
        {
            var lines = new List<Line> { new(5, 6.5, "Follow me now", "Mando"), new(7.2, 8.5, "Follow the light", "Mando"), new(20, 22, "Thanks for the help friend", "Mando") };
            var (s, _, mando) = Extracted(lines);
            using var _s = s;
            var first = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            var second = Clip(s, c => c.Text.StartsWith("Follow the", StringComparison.Ordinal));
            var change = s.Engine.SaveClipAsync(s.Project, first.Id, new ClipSaveRequest(first.StartMs, second.EndMs, null, [new ClipFragmentRequest(mando, "follow")], second.Id),
                CancellationToken.None).GetAwaiter().GetResult();
            var joined = change.Library.Clips.Single(c => c.Id == change.Produced.Single());
            Assert.True(joined.StartMs == first.StartMs && joined.EndMs == second.EndMs && joined.Text.Contains("me now") && joined.Text.Contains("the light"), $"one clip: «{joined.Text}»");
            Assert.True(change.Library.Clips.All(c => c.Id != first.Id && c.Id != second.Id), "both went to the history");
            var thanks = Clip(s, c => c.Text.StartsWith("Thanks", StringComparison.Ordinal));
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, joined.Id, new ClipSaveRequest(joined.StartMs, thanks.EndMs, null, [new ClipFragmentRequest(mando, "follow")], thanks.Id),
                CancellationToken.None).GetAwaiter().GetResult(), ErrorCodes.ClipEditInvalid, "the next clip starts far later");
            var back = s.Engine.UndoClip(s.Project, joined.Id).Library.Clips;
            Assert.True(back.Any(c => c.Id == first.Id) && back.Any(c => c.Id == second.Id), "both back");
        });

        t.Add("editing: a rejected clip goes to «Rechazados», never comes back with an extraction, and «Recuperar» makes it pending", () =>
        {
            var (s, item, _) = Extracted();
            using var _s = s;
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            var library = s.Engine.RejectClip(s.Project, maybe.Id).Library;
            var rejected = library.Clips.Single(c => c.Id == maybe.Id);
            Assert.True(rejected.State == ClipState.Rejected && rejected.Reviewed && rejected.Reasons.SequenceEqual(maybe.Reasons), "rejected with its reasons");
            // D231: the answer holds the rejected clip and the whole Library's counts.
            var whole = s.Engine.GetClips(s.Project);
            Assert.True(library.Clips.Count == 1 && library.Rejected == 1 && library.Total == whole.Clips.Count - 1 && library.Total == whole.Total
                && library.Pending == whole.Clips.Count(c => c.State == ClipState.Pending), "counted apart (D108)");
            Assert.True(File.Exists(Path.Combine(ClipsFolder(s), $"{maybe.Id}.wav")), "its audio stays");
            var classified = s.Classifier.Classified;
            s.Engine.Reextract(s.Project, item);
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
            var after = s.Engine.GetClips(s.Project).Clips;
            Assert.True(after.Single(c => c.Id == maybe.Id).State == ClipState.Rejected, "still rejected");
            Assert.True(after.Count(c => c.Text.StartsWith("Maybe", StringComparison.Ordinal)) == 1, "no new clip over the same words (D108)");
            var recovered = s.Engine.RecoverClip(s.Project, maybe.Id).Library.Clips.Single(c => c.Id == maybe.Id);
            Assert.True(recovered.State == ClipState.Pending && !recovered.Reviewed, "pending again");
        });

        t.Add("editing: «Volver a extraer toda la Biblioteca» keeps what the user reviewed, or deletes everything (D109)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            var crash = Clip(s, c => c.Text.Contains("crash"));
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            s.Engine.RejectClip(s.Project, crash.Id);
            var before = s.Engine.GetClips(s.Project).Clips.Count;
            var classified = s.Classifier.Classified;
            var reset = s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true));
            Assert.True(reset.Clips.Count == 2 && reset.Clips.All(c => c.Reviewed), "only the reviewed clips stay at once");
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
            var kept = s.Engine.GetClips(s.Project).Clips;
            Assert.True(kept.Single(c => c.Id == maybe.Id).State == ClipState.Published && kept.Single(c => c.Id == crash.Id).State == ClipState.Rejected, "the decisions stay");
            Assert.Equal(before, kept.Count, "the automatic clips are made again around them");
            Assert.True(ProjectStore.ReadEdits(s.W.ProjectFolder).Count == 2, "their history stays");
            classified = s.Classifier.Classified;
            var wiped = s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: false));
            Assert.True(wiped.Clips.Count == 0 && ProjectStore.ReadEdits(s.W.ProjectFolder).Count == 0, "everything and its history go");
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
            var fresh = s.Engine.GetClips(s.Project).Clips;
            Assert.True(fresh.All(c => !c.Reviewed) && fresh.Single(c => c.Text.StartsWith("Maybe", StringComparison.Ordinal)).State == ClipState.Pending, "as a first extraction");
            Assert.True(!Directory.Exists(Path.Combine(ClipsFolder(s), "history")) || Directory.GetDirectories(Path.Combine(ClipsFolder(s), "history")).Length == 0, "no history files");
        });

        t.Add("editing: «Volver a extraer» for one character redoes only its automatic clips, keeps the others' and the reviewed ones, and takes a phrase newly its (D226)", () =>
        {
            using var s = new Setup();
            s.English();
            var lines = new List<Line>
            {
                new(5, 7, "Follow me now", "Mando"), new(10, 12, "Maybe follow the river", "Mando"),
                new(15, 17, "Follow the stars", "Greef"), new(20, 22, "Maybe follow the money", "Greef"), new(25, 27, "Thanks for the help friend", "Greef"),
                new(30, 32, "Follow the stranger", "Zed"),
            };
            lines.AddRange(Enumerable.Range(0, 12).Select(i => new Line(60 + i * 3, 61.5 + i * 3, $"reference line {i}", "Mando")));
            lines.AddRange(Enumerable.Range(0, 12).Select(i => new Line(100 + i * 3, 101.5 + i * 3, $"other line {i}", "Greef")));
            var source = s.W.AddFile("ep1", lines);
            s.W.WaitFor(x => x.Sources.First(v => v.Id == source).Items.Single().Preparation == PreparationState.Prepared, "prepared");
            var item = s.W.Item(source).Id;
            var mando = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Mando")).Id;
            var greef = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Greef")).Id;
            var phrases = ProjectStore.ReadVoices(s.W.ProjectFolder).Phrases.Where(p => p.ItemId == item).ToList();
            foreach (var p in phrases.Where(x => x.Text.Contains("reference", StringComparison.Ordinal)).Take(6))
                s.Engine.SetPhraseLabel(s.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
            foreach (var p in phrases.Where(x => x.Text.Contains("other line", StringComparison.Ordinal)).Take(6))
                s.Engine.SetPhraseLabel(s.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, greef, null));
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var first = s.Engine.GetClips(s.Project).Clips;
            ClipDto Said(IReadOnlyList<ClipDto> clips, string text) => clips.Single(c => c.Text.Contains(text, StringComparison.Ordinal));
            var mandoMaybe = Said(first, "the river");
            var greefMaybe = Said(first, "the money");
            Assert.True(Said(first, "me now").VoiceId == mando && mandoMaybe.VoiceId == mando && mandoMaybe.State == ClipState.Pending, "Mando's clips");
            Assert.True(greefMaybe.VoiceId == greef && greefMaybe.State == ClipState.Pending && Said(first, "the stars").VoiceId == greef, "Greef's clips");
            Assert.True(first.All(c => !c.Text.Contains("stranger", StringComparison.Ordinal)), "nobody's phrase gives no clip");
            // I review one of Greef's clips, and Zed's phrase becomes Greef's.
            var thanks = Said(first, "Thanks");
            s.Engine.SaveClipAsync(s.Project, thanks.Id, Keep(thanks, greef, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            var stranger = phrases.Single(p => p.Text.Contains("stranger", StringComparison.Ordinal));
            s.Engine.SetPhraseLabel(s.Project, stranger.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, greef, null));
            ExpectCode(() => s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: false, VoiceId: greef)), ErrorCodes.InvalidRequest,
                "«Borrar todo» is for the whole Library");
            Assert.Equal(first.Count, s.Engine.GetClips(s.Project).Clips.Count, "a refused request changes nothing");
            // The verification now confirms «maybe»: a clip made again publishes, one left alone stays pending.
            s.Classifier.VerifyAll = true;
            int units;
            lock (s.Classifier.Units) units = s.Classifier.Units.Count;
            var classified = s.Classifier.Classified;
            var library = s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true, VoiceId: greef));
            Assert.Equal(first.Count, library.Clips.Count, "nothing is deleted up front");
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
            var after = s.Engine.GetClips(s.Project).Clips;
            List<string> asked;
            lock (s.Classifier.Units) asked = s.Classifier.Units.Skip(units).ToList();
            Assert.True(asked.Count > 0 && asked.All(u => !u.Contains("reference", StringComparison.Ordinal) && !u.Contains("river", StringComparison.Ordinal)
                && !u.Contains("me now", StringComparison.Ordinal)), "only Greef's phrases go to the model: " + string.Join(" | ", asked));
            var river = Said(after, "the river");
            Assert.True(river.Id == mandoMaybe.Id && river.State == ClipState.Pending && Said(after, "me now").VoiceId == mando, "Mando's clips are untouched");
            Assert.True(Said(after, "the money").State == ClipState.Published, "Greef's automatic clip is made again");
            var kept = Said(after, "Thanks");
            Assert.True(kept.Id == thanks.Id && kept.Reviewed && kept.State == ClipState.Published, "the reviewed clip stays, once");
            Assert.True(Said(after, "stranger").VoiceId == greef, "the phrase newly Greef's gives Greef a clip");
            Assert.Equal(first.Count + 1, after.Count, "one clip more");
            Assert.True(ProjectStore.ReadSetting(s.W.ProjectFolder, "reextract_scope") is null, "nothing left to go through");
            Assert.True(after.All(c => File.Exists(Path.Combine(ClipsFolder(s), $"{c.Id}.wav"))), "every clip has its master");
        });

        t.Add("editing: «Volver a extraer toda la Biblioteca» loads the language model first; one that does not load deletes nothing (s8.1)", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            var before = s.Engine.GetClips(s.Project).Clips.Count;
            var masters = Directory.GetFiles(ClipsFolder(s), "*.wav").Length;
            Assert.True(before > 0 && masters == before, "an extracted Library");
            s.Classifier.LoadFailure = "unsupported";
            var error = Assert.Fails(ErrorCodes.ModelsLlmLoadFailed, () => s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: false)));
            Assert.Equal("unsupported", error.Args["reason"], "the reason reaches the dialog");
            Assert.Equal(before, s.Engine.GetClips(s.Project).Clips.Count, "no clip deleted");
            Assert.Equal(masters, Directory.GetFiles(ClipsFolder(s), "*.wav").Length, "no master deleted");
            Assert.True(s.Engine.GetExtraction(s.Project).Items.All(i => i.Stage == ExtractionStage.Done), "every file stays extracted");
            s.Classifier.LoadFailure = null;
            var prepared = s.Classifier.Prepared;
            var classified = s.Classifier.Classified;
            var wiped = s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: false));
            Assert.True(wiped.Clips.Count == 0 && s.Classifier.Prepared == prepared + 1, "a model that loads lets it go ahead");
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
        });

        t.Add("editing: reclassification asks the active model again for due clips, publishes what now passes and keeps reviewed ones (D22)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            var crash = Clip(s, c => c.Text.Contains("crash"));
            Assert.True(s.Engine.GetClips(s.Project).Due == 0, "nothing due after a fresh extraction");
            // Both were classified by an older model; the crash clip is then approved by the user.
            using (var connection = ProjectStore.OpenForTests(s.W.ProjectFolder))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE clips SET model = 'Old model' WHERE state = 'Pending' AND kind = 'Speech';";
                command.ExecuteNonQuery();
            }
            var library = s.Engine.GetClips(s.Project);
            Assert.True(library.Due >= 2 && library.Clips.Single(c => c.Id == maybe.Id).Due && library.DueModels!.SequenceEqual(["Old model"]), "marked by model (D22)");
            s.Engine.SaveClipAsync(s.Project, crash.Id, Keep(crash, mando, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(!s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == crash.Id).Due, "a reviewed clip is never due");
            s.Classifier.VerifyAll = true;
            var units = s.Classifier.UnitsClassified;
            s.Engine.RequestReclassify(s.Project);
            s.WaitUntil(() => s.Engine.GetClips(s.Project) is { Due: 0, Reclassifying: null }, "reclassified");
            var now = s.Engine.GetClips(s.Project).Clips;
            var again = now.Single(c => c.Id == maybe.Id);
            Assert.True(again.State == ClipState.Published && again.Model == "Qwen4 35B A3B" && again.Reasons.Count == 0 && !again.Reviewed, "it now passes and publishes (D112 point 12)");
            Assert.True(now.Single(c => c.Id == crash.Id) is { Reviewed: true, CategoryId: "thanks" }, "the user's decision stays");
            Assert.True(s.Classifier.UnitsClassified > units, "the model was asked");
            // A category whose text changed marks its pending clips (D70, D83).
            var pendingSpeech = now.Where(c => c.State == ClipState.Pending && c.Kind == ClipKind.Speech && c.CategoryId is not null).ToList();
            if (pendingSpeech.Count > 0)
            {
                using (var connection = ProjectStore.OpenForTests(s.W.ProjectFolder))
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = $"UPDATE clips SET category_hash = 'older' WHERE id = '{pendingSpeech[0].Id}';";
                    command.ExecuteNonQuery();
                }
                Assert.True(s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == pendingSpeech[0].Id).Due, "marked by its category's text");
            }
        });

        t.Add("editing: a save checks its choices, and a clip that changed meanwhile is refused", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "laugh"), CancellationToken.None).GetAwaiter().GetResult(),
                ErrorCodes.ClipEditInvalid, "a sound category on a phrase");
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, Guid.NewGuid(), "follow"), CancellationToken.None).GetAwaiter().GetResult(),
                ErrorCodes.ClipEditInvalid, "an unknown character");
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, maybe.Id, new ClipSaveRequest(maybe.StartMs, maybe.StartMs + 11_000, null, [new ClipFragmentRequest(mando, "follow")], null),
                CancellationToken.None).GetAwaiter().GetResult(), ErrorCodes.ClipEditInvalid, "longer than the duration limit");
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, "missing", Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult(),
                ErrorCodes.ClipNotFound, "a clip that does not exist");
            s.Engine.RejectClip(s.Project, maybe.Id);
            ExpectCode(() => s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult(),
                ErrorCodes.ClipEditInvalid, "a rejected clip is recovered first");
        });

        t.Add("editing: an S5 project reads its clips and gains S7's fields on its first write", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var before = s.Engine.GetClips(s.Project).Clips.OrderBy(c => c.Id).ToList();
            // The S5 schema: version 6, without «reviewed», «category_hash», the history and S8's export tables.
            using (var connection = ProjectStore.OpenForTests(s.W.ProjectFolder))
                SqliteStore.Execute(connection, """
                    DROP TABLE deleted_clips; DROP TABLE composed_clips; DROP TABLE extraction_memo; ALTER TABLE sources DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN original_mtime;
                    DROP TABLE export_files; DROP TABLE export_numbers; DROP TABLE exports; DROP TABLE clip_edits; ALTER TABLE clips DROP COLUMN reviewed; ALTER TABLE clips DROP COLUMN category_hash;
                    DROP INDEX phrases_style_missing; ALTER TABLE phrases DROP COLUMN style; ALTER TABLE phrase_labels DROP COLUMN style; ALTER TABLE clips DROP COLUMN model_reason; ALTER TABLE clips DROP COLUMN check_reason; ALTER TABLE voices DROP COLUMN named_on; ALTER TABLE voices DROP COLUMN named_words;
                    DELETE FROM schema_migrations WHERE version >= 7;
                    """);
            var read = s.Engine.GetClips(s.Project).Clips.OrderBy(c => c.Id).ToList();
            Assert.True(read.Select(c => (c.Id, c.State, c.StartMs)).SequenceEqual(before.Select(c => (c.Id, c.State, c.StartMs))) && read.All(c => !c.Reviewed && c.UndoSteps == 0),
                "S5's clips read as they were, none reviewed");
            var maybe = read.Single(c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            var approved = s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult()
                .Library.Clips.Single(c => c.Id == maybe.Id);
            Assert.True(approved is { Reviewed: true, State: ClipState.Published, UndoSteps: 1 }, "the first write migrates and stores the decision");
            Assert.Equal(before.Count, s.Engine.GetClips(s.Project).Clips.Count, "no clip lost");
        });

        // ------------------------------------------------------------------ the review's confirmed risks
        t.Add("editing: «Volver a extraer» keeping what was reviewed keeps every step of its undo, masters included (review 1)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            var first = s.Engine.SaveClipAsync(s.Project, follow.Id, new ClipSaveRequest(follow.StartMs + 100, follow.EndMs, null, [new ClipFragmentRequest(mando, "follow")], null),
                CancellationToken.None).GetAwaiter().GetResult();
            var middle = first.Library.Clips.Single(c => c.Id == first.Produced.Single());
            var second = s.Engine.SaveClipAsync(s.Project, middle.Id, new ClipSaveRequest(middle.StartMs, middle.EndMs - 100, null, [new ClipFragmentRequest(mando, "follow")], null),
                CancellationToken.None).GetAwaiter().GetResult();
            var last = second.Produced.Single();
            var classified = s.Classifier.Classified;
            s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true));
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
            Assert.Equal(2, s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == last).UndoSteps, "both steps stay");
            s.Engine.UndoClip(s.Project, last);
            var back = s.Engine.UndoClip(s.Project, middle.Id).Library.Clips;
            Assert.True(back.Any(c => c.Id == follow.Id && c.StartMs == follow.StartMs), "back to the extracted clip");
            Assert.True(File.Exists(Path.Combine(ClipsFolder(s), $"{follow.Id}.wav")), "with its master");
        });

        t.Add("editing: undoing a split is refused while one of its fragments has a later change, and a stale save is refused (review)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var thanks = Clip(s, c => c.Text.StartsWith("Thanks", StringComparison.Ordinal));
            var cut = (thanks.StartMs + thanks.EndMs) / 2 + 100;
            var split = s.Engine.SaveClipAsync(s.Project, thanks.Id, new ClipSaveRequest(thanks.StartMs, thanks.EndMs, [cut],
                [new ClipFragmentRequest(mando, "thanks"), new ClipFragmentRequest(mando, "thanks")], null), CancellationToken.None).GetAwaiter().GetResult();
            var parts = split.Produced.Select(id => split.Library.Clips.Single(c => c.Id == id)).OrderBy(c => c.StartMs).ToList();
            s.Engine.SaveClipAsync(s.Project, parts[0].Id, Keep(parts[0], mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.Equal(1, s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == parts[1].Id).UndoSteps, "the other fragment can only undo the split");
            ExpectCode(() => s.Engine.UndoClip(s.Project, parts[1].Id), ErrorCodes.ClipUndoUnavailable, "the split, while a fragment changed after it");
            var record = ProjectStore.ReadClip(s.W.ProjectFolder, parts[1].Id)!;
            ExpectCode(() => ProjectStore.ApplyEdit(s.W.ProjectFolder, record.ItemId, ClipEditKinds.Reject, [record with { CategoryId = "follow" }],
                [record with { State = ClipState.Rejected }], DateTimeOffset.UtcNow, _ => { }), ErrorCodes.ClipChanged, "a row that is not as read");
        });

        t.Add("editing: a file extracted again after «Recuperar» gives clips with nothing to undo (review 9)", () =>
        {
            var (s, item, _) = Extracted();
            using var _s = s;
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            s.Engine.RejectClip(s.Project, maybe.Id);
            Assert.Equal(2, s.Engine.RecoverClip(s.Project, maybe.Id).Library.Clips.Single(c => c.Id == maybe.Id).UndoSteps, "reject and recover");
            var classified = s.Classifier.Classified;
            s.Engine.Reextract(s.Project, item);
            s.WaitUntil(() => s.Classifier.Classified > classified && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "extracted again");
            var fresh = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            Assert.True(fresh.UndoSteps == 0 && !fresh.Reviewed, "a fresh clip");
            Assert.True(ProjectStore.ReadEdits(s.W.ProjectFolder).Count == 0, "the old history went with the clip it produced");
        });

        t.Add("editing: a join is judged by the saved span, and an approval without new audio keeps the clip's text (reviews 5 and 6)", () =>
        {
            var lines = new List<Line> { new(5, 6.5, "Follow me now", "Mando"), new(7.2, 8.5, "Follow the light", "Mando") };
            var (s, _, mando) = Extracted(lines);
            using var _s = s;
            s.Engine.SetProcessingSettings(s.Engine.GetProcessingSettings() with { ClipMaxSeconds = 3 });
            var first = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            var second = Clip(s, c => c.Text.StartsWith("Follow the", StringComparison.Ordinal));
            Assert.True(second.EndMs - first.StartMs > 3000, "both clips together pass the limit");
            var end = first.StartMs + 2900;
            Assert.True(end > second.StartMs, "the trimmed end is inside the next clip");
            var joined = s.Engine.SaveClipAsync(s.Project, first.Id, new ClipSaveRequest(first.StartMs, end, null, [new ClipFragmentRequest(mando, "follow")], second.Id),
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(joined.Library.Clips.Single(c => c.Id == joined.Produced.Single()).DurationMs == 2900, "a joined clip trimmed within the limit is stored");
            // A phrase without word times (as before S5's words) keeps the clip's text when nothing in its audio changes.
            var maybeLines = ExtractionTests.MandoLines();
            var (t2, _, mando2) = Extracted(maybeLines);
            using var _t2 = t2;
            var maybe = Clip(t2, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            using (var connection = ProjectStore.OpenForTests(t2.W.ProjectFolder))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE phrases SET words = NULL;";
                command.ExecuteNonQuery();
            }
            var approved = t2.Engine.SaveClipAsync(t2.Project, maybe.Id, Keep(maybe, mando2, "follow"), CancellationToken.None).GetAwaiter().GetResult()
                .Library.Clips.Single(c => c.Id == maybe.Id);
            Assert.Equal(maybe.Text, approved.Text, "the text stays");
        });

        // ------------------------------------------------------------------ my check of s7 (s7.1)
        t.Add("s7.1 rules: a part that stops mid-sentence is widened to whole sentences", () =>
        {
            string[] words = ["I", "have", "never", "understood", "why,", "but", "not", "greed", "to", "take", "money."];
            Assert.True(ExtractionRules.SnapToSentences(words, 0, 8) == (0, 10), "the miscounted end goes to the sentence end");
            string[] two = ["Hold", "the", "line!", "Hold", "it!"];
            Assert.True(ExtractionRules.SnapToSentences(two, 3, 4) == (3, 4), "a whole second sentence stays as chosen");
            Assert.True(ExtractionRules.SnapToSentences(two, 0, 2) == (0, 2), "a whole first sentence stays as chosen");
            Assert.True(ExtractionRules.SnapToSentences(two, 1, 1) == (0, 2), "a word inside a sentence becomes that sentence");
            Assert.True(ExtractionRules.SnapToSentences(["no", "punctuation", "here"], 0, 1) == (0, 2), "without sentence ends, the whole line");
            Assert.True(ExtractionRules.EndsSentence("hear.\u201D") && ExtractionRules.EndsSentence("why?") && !ExtractionRules.EndsSentence("Mr"), "sentence ends");
        });

        t.Add("s7.1 rules: a category that spans sentences gets consecutive sentences of one character with short pauses (D114)", () =>
        {
            var mando = Guid.NewGuid();
            var greef = Guid.NewGuid();
            ExtractionPhrase Ph(string id, long start, long end, string text, Guid? voice) =>
                new(id, start, end, text, -0.2, [new PhraseWord(start, end, text, 0.9)], voice, false, false);
            var phrases = new List<ExtractionPhrase>
            {
                Ph("a", 0, 2000, "When you want to help people, you tell them the truth.", mando),
                Ph("b", 2300, 4000, "When you want to help yourself,", mando),
                Ph("c", 4500, 6000, "you tell them what they want to hear.", mando),
                Ph("d", 9000, 10_000, "Intellect is not wisdom.", mando),
                Ph("e", 10_300, 11_000, "Not mine.", greef),
                Ph("f", 11_200, 18_000, "A long line that will not fit with the next one.", greef),
                Ph("g", 18_200, 23_000, "Another long line after a short pause.", greef),
            };
            var units = ExtractionRules.SpanningUnits(phrases, 10_000);
            Assert.True(units[0].Phrases.Select(p => p.Id).SequenceEqual(["a", "b", "c"]), "the three sentences of one quote");
            Assert.True(units[1].Phrases.Select(p => p.Id).SequenceEqual(["d"]), "a pause of 3 s starts another");
            Assert.True(units[2].Phrases.Select(p => p.Id).SequenceEqual(["e", "f"]), "another character starts another");
            Assert.True(units[3].Phrases.Select(p => p.Id).SequenceEqual(["g"]), "the duration limit starts another");
            Assert.Equal(4, ExtractionRules.Units(phrases, 10_000).Count(u => u.Phrases.Count == 1 && u.Phrases[0].Id is "a" or "d" or "e" or "g"),
                "one sentence per unit for the other categories, as before");
        });

        t.Add("s7.1: «Puede ocupar varias oraciones» is kept in the category, never for a sound category, and changes its template's content (D114)", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            var templateId = s.Engine.GetProject(s.Project).Template!.TemplateId;
            var detail = s.Engine.UpdateCategory(templateId, "follow", new CategoryUpdateRequest(MultiSentence: true));
            Assert.True(detail.Categories.Single(c => c.Id == "follow").MultiSentence, "kept");
            Assert.True(s.Engine.GetTemplate(templateId).Categories.Single(c => c.Id == "follow").MultiSentence, "read back");
            var sound = s.Engine.UpdateCategory(templateId, "laugh", new CategoryUpdateRequest(MultiSentence: true));
            Assert.True(!sound.Categories.Single(c => c.Id == "laugh").MultiSentence, "not for a sound category");
            var off = s.Engine.UpdateCategory(templateId, "follow", new CategoryUpdateRequest(MultiSentence: false));
            Assert.True(!off.Categories.Single(c => c.Id == "follow").MultiSentence, "switched off");
        });

        t.Add("s7.1: a category that spans sentences gets one clip for consecutive sentences; the others keep one sentence each (D114)", () =>
        {
            var lines = new List<Line>
            {
                new(5, 6.5, "Follow me now", "Mando"), new(6.8, 8.2, "Stay close behind", "Mando"),
                new(12, 13.5, "Thanks for the help", "Mando"), new(13.8, 15, "You saved us", "Mando"),
            };
            var s = new Setup();
            using var _s = s;
            s.English();
            var templateId = s.Engine.GetProject(s.Project).Template!.TemplateId;
            s.Engine.UpdateCategory(templateId, "follow", new CategoryUpdateRequest(MultiSentence: true));
            s.MandoFile("ep1", lines);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = s.Engine.GetClips(s.Project).Clips;
            var follow = clips.Single(c => c.CategoryId == "follow");
            Assert.True(follow.Text.Contains("me now") && follow.Text.Contains("close behind"), $"both sentences in one follow clip: «{follow.Text}»");
            var thanks = clips.Single(c => c.CategoryId == "thanks");
            Assert.True(thanks.Text.StartsWith("Thanks", StringComparison.Ordinal) && !thanks.Text.Contains("saved"), $"thanks keeps one sentence: «{thanks.Text}»");
            Assert.True(s.Classifier.Categories.Any(c => c.Count == 1 && c[0].Id == "follow") && s.Classifier.Categories.Any(c => c.All(x => x.Id != "follow")),
                "the spanning category is asked apart from the others");
        });

        t.Add("editing: the Projects card counts voices, and the Library offers every character and the categories that fit", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            Assert.Equal(1, s.Engine.GetProject(s.Project).VoiceCount, "Mando");
            var library = s.Engine.GetClips(s.Project);
            Assert.True(library.CharacterChoices!.Any(c => c.Name == "Mando"), "the characters");
            Assert.True(library.CategoryChoices!.Any(c => c.Id == "follow" && c.Kind == CategoryKinds.Speech) && library.CategoryChoices!.Any(c => c.Id == "laugh" && c.Kind == CategoryKinds.Sound),
                "the active categories with their kind");
            Assert.Equal("Qwen4 35B A3B", library.ActiveModel, "the model reclassification would use (the recommended one, D244)");
        });
    }
}
