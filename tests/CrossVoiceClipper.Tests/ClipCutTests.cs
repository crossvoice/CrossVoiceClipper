using System.Diagnostics;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>D322: one cut for every clip somebody speaks in, found in its sound; the doubtful ones heard once more; and the clips there already are,
/// cut again without extracting. The rule itself, on made-up sounds, is tests/inference/test_clip_cuts.py, run here when the PC has its Python.</summary>
static class ClipCutTests
{
    static PhraseWord Word(long start, string text) => new(start, start + 200, " " + text, 0.9);

    static string Master(Setup s, string id) => Path.Combine(s.W.ProjectFolder, "clips", id + ".wav");

    static List<ClipDto> Speech(Setup s) => [.. s.Engine.GetClips(s.Project).Clips.Where(c => c.Kind == ClipKind.Speech && !c.Composed).OrderBy(c => c.StartMs)];

    static ClipDto Said(Setup s, string text) => Speech(s).Single(c => c.Text.Contains(text, StringComparison.Ordinal));

    /// <summary>A later start and an earlier end than the words' margins give.</summary>
    static ClipEdges Tight(ClipWordTimes words) => new(words.FirstStartMs - 40, words.LastEndMs + 120);

    static void Recut(Setup s, Guid? voice = null)
    {
        s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true, voice, OnlyCut: true));
        s.WaitUntil(() => ProjectStore.ReadSetting(s.W.ProjectFolder, "reextract_scope") is null && s.Engine.GetExtraction(s.Project).Items.All(i => i.Stage == ExtractionStage.Done), "cut again");
    }

    static Setup Extracted(out Guid mando, List<Line>? lines = null)
    {
        var s = new Setup();
        s.English();
        (_, _, mando) = s.MandoFile("ep1", lines ?? ExtractionTests.MandoLines());
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        return s;
    }

    public static void Register(TestRunner t)
    {
        t.Add("clip cut rules (D322): a clip stays within its file and the longest clip, its words whole", () =>
        {
            var words = new ClipWordTimes(1000, 1300, 5000, null, null);
            Assert.True(ClipCuts.Within(new(950, 5350), words, 60_000, 10_000) is { StartMs: 950, EndMs: 5350 }, "as found");
            Assert.True(ClipCuts.Within(new(-20, 5350), words, 5200, 10_000) is { StartMs: 0, EndMs: 5200 }, "within the file");
            Assert.True(ClipCuts.Within(new(950, 5350), words, 60_000, 4200) is { StartMs: 950, EndMs: 5150 }, "what is over goes from the end first");
            Assert.True(ClipCuts.Within(new(850, 5350), words, 60_000, 4100) is { StartMs: 900, EndMs: 5000 }, "and then from the start");
            Assert.True(ClipCuts.Within(new(950, 5350), words, 60_000, 3000) is { StartMs: 950, EndMs: 5350 }, "words too long by themselves are not cut into");
            Assert.True(words.From(400) is { FirstStartMs: 600, FirstEndMs: 900, LastEndMs: 4600, PreviousEndMs: null, NextStartMs: null }, "from another moment on");
        });

        t.Add("clip cut rules (D322): a stored clip's words are found again by its text and its place", () =>
        {
            List<PhraseWord> words = [Word(0, "no"), Word(300, "come"), Word(600, "here"), Word(900, "and"), Word(1200, "come"), Word(1500, "here")];
            Assert.True(ClipCuts.Find(words, "come here", 1100, 1800) == (4, 5) && ClipCuts.Find(words, "come here", 200, 900) == (1, 2), "the one the clip is over");
            Assert.True(ClipCuts.Find(words, "no come here and come here", 0, 1800) == (0, 5), "the whole phrase");
            Assert.True(ClipCuts.Find(words, "come home", 200, 900) is null && ClipCuts.Find(words, "come here", 5000, 6000) is null && ClipCuts.Find([], "come", 0, 900) is null,
                "other words, or said somewhere else");
        });

        t.Add("clip cut (D322): extraction cuts where the sound says, never at a fixed distance from the words, and names the clip by it", () =>
        {
            using var s = new Setup();
            s.English();
            s.Audio.Edges = words => words.FirstStartMs < 6000 ? new(words.FirstStartMs + 180, words.LastEndMs + 350) : new(words.FirstStartMs - 330, words.LastEndMs - 20);
            s.MandoFile("ep1", ExtractionTests.MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var clips = Speech(s);
            Assert.True(clips.Count > 3 && clips[0] is { StartMs: 5180, EndMs: 7340 } && clips.Skip(1).All(c => c.StartMs % 5000 == 4670 && c.EndMs % 5000 == 1970),
                string.Join(" ", clips.Select(c => $"{c.StartMs}-{c.EndMs}")));
            Assert.True(clips.All(c => File.Exists(Master(s, c.Id)) && Math.Abs((new FileInfo(Master(s, c.Id)).Length - 44) / 96 - c.DurationMs) <= 1), "each master is as long as its clip");
            Assert.True(clips.Select(c => c.Id).Distinct().Count() == clips.Count && s.Audio.Listened.Count == 0, "none was in doubt");
            Assert.True(s.Audio.Looked.Count == clips.Count && s.Audio.Looked[1].Words.PreviousEndMs == 6990 && s.Audio.Looked[1].Words.NextStartMs == 15_000, "the words beside it are known");
            Assert.True(clips.Single(c => c.Text.StartsWith("Follow", StringComparison.Ordinal)) is { State: ClipState.Published, Reasons.Count: 0 }, "and it is judged as always");
        });

        t.Add("clip cut (D322): only the doubtful clips are heard, with what is said beside them, and end where that leaves them; without it they keep their cut", () =>
        {
            foreach (var fails in new[] { false, true })
            {
                using var s = new Setup();
                s.English();
                s.Audio.Edges = words => ExtractionTests.FakeClipAudio.Margins(words) with { Doubtful = words.FirstStartMs is 10_000 or 20_000 };
                s.Audio.Listens = clip => fails ? throw new ClipperException(ErrorCodes.ExtractionFailed, "no room for one more model")
                    : clip.Text.StartsWith("Thanks", StringComparison.Ordinal) ? new(clip.StartMs + 90, clip.EndMs - 60) : new(clip.StartMs, clip.EndMs);
                s.MandoFile("ep1", ExtractionTests.MandoLines());
                s.Engine.StartExtraction(s.Project);
                s.WaitDone();
                var heard = s.Audio.Listened;
                Assert.True(heard.All(h => h.Language == "en") && heard.Select(h => h.Clip.Text).SequenceEqual(["Thanks for the help friend.", "Maybe follow the river."]),
                    string.Join(" | ", heard.Select(h => $"{h.Language}: {h.Clip.Text}")));
                Assert.True(heard[0].Clip.Before.Trim() == "Follow me now." && heard[0].Clip.After.Trim() == "The weather is", $"{heard[0].Clip.Before} / {heard[0].Clip.After}");
                Assert.True(heard[0].Clip.Words.FirstStartMs - heard[0].Clip.StartMs == ExtractionRules.LeadMs, "its words' times are those of its piece");
                var thanks = Said(s, "Thanks");
                Assert.True(fails ? thanks is { StartMs: 9900, EndMs: 12_240 } : thanks is { StartMs: 9990, EndMs: 12_180 }, $"failing {fails}: {thanks.StartMs}-{thanks.EndMs}");
                Assert.True(s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done && File.Exists(Master(s, thanks.Id)), "the file is extracted either way");
            }
        });

        t.Add("clip cut (D322): a line joined in a scene is heard too when it is doubtful, and loses it from its first and last parts", () =>
        {
            using var c = new ComposerTests.Composing();
            c.S.Audio.Joins = line =>
            {
                var parts = line.Parts.Select((p, i) => (p.Sentence.Words[p.From].StartMs, p.Sentence.Words[Math.Min(p.To, p.Sentence.Words.Count - 1)].EndMs)).ToList();
                return new SceneJoinResult([.. parts.Select(_ => 0.1)], [0.9], false, parts, Doubtful: true);
            };
            c.S.Audio.Listens = clip => new(clip.StartMs + 30, clip.EndMs - 50);
            c.Engine.StartExtraction(c.Project);
            c.S.WaitDone();
            c.WaitComposed();
            var lines = c.Engine.GetClips(c.Project).Clips.Where(x => x.Composed).ToList();
            Assert.True(lines.Count > 0 && c.S.Audio.Listened.Count == c.S.Audio.Joined.Count, $"{lines.Count} lines, {c.S.Audio.Listened.Count} heard of {c.S.Audio.Joined.Count}");
            foreach (var line in lines)
            {
                var heard = c.S.Audio.Listened.First(h => h.Clip.Text == line.Text).Clip;
                var stored = ProjectStore.ReadComposedClip(c.S.W.ProjectFolder, line.Id)!;
                var made = c.S.Audio.Joined.First(j => j.Line.Key == stored.LineKey).Line;
                Assert.True(line.DurationMs == heard.EndMs - 80, $"{line.DurationMs} of {heard.EndMs}");
                Assert.True(stored.Pieces[0].StartMs == made.First.StartMs + 30 && stored.Pieces[^1].EndMs == made.Joins.Last().Second.EndMs - 50, "its outer edges say so");
                Assert.True(heard.Words.FirstStartMs == 0 && heard.Words.LastEndMs == heard.EndMs, "its words' times are those of the line");
            }
        });

        t.Add("«Solo volver a cortar» (D322): the clips keep their name, text, category, translation and decision; those cut by hand and the rejected stay, and no model is asked", () =>
        {
            using var s = Extracted(out var mando);
            ClipSaveRequest Save(ClipDto c, long trim, string category) => new(c.StartMs + trim, c.EndMs, null, [new ClipFragmentRequest(mando, category)], null);
            var follow = Said(s, "me now");
            var maybe = Said(s, "Maybe");
            var crash = Said(s, "crash");
            var thanks = Said(s, "Thanks");
            // One is approved as it is, one is cut by hand and one is rejected.
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Save(maybe, 0, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            s.Engine.SaveClipAsync(s.Project, thanks.Id, Save(thanks, 100, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            s.Engine.RejectClip(s.Project, crash.Id);
            ProjectStore.SaveTranslations(s.W.ProjectFolder, new Dictionary<string, string> { [follow.Id] = "Sígueme" }, "es");
            var before = ProjectStore.ReadClips(s.W.ProjectFolder).ToDictionary(c => c.Id);
            var sound = File.ReadAllBytes(Master(s, maybe.Id));
            var classified = s.Classifier.Classified;

            s.Audio.Edges = Tight;
            Recut(s);
            var after = ProjectStore.ReadClips(s.W.ProjectFolder).ToDictionary(c => c.Id);
            Assert.True(after.Keys.Order().SequenceEqual(before.Keys.Order()) && s.Classifier.Classified == classified, "the same clips, and the language model was not asked");
            var byHand = before.Values.Single(c => c.Text == thanks.Text && c.State != ClipState.Rejected);
            foreach (var (id, was) in before)
            {
                var now = after[id];
                var moved = id != byHand.Id && id != crash.Id;
                Assert.True(moved ? now.StartMs == was.StartMs + 60 && now.EndMs == was.EndMs - 130 && now.Sha256 != was.Sha256 : (now.StartMs, now.EndMs, now.Sha256) == (was.StartMs, was.EndMs, was.Sha256),
                    $"{was.Text}: {was.StartMs}-{was.EndMs} → {now.StartMs}-{now.EndMs}");
                Assert.True((now.Text, now.CategoryId, now.State, now.Reviewed, now.VoiceId, now.Translation, now.Model, now.CategoryHash, now.CreatedUtc)
                    == (was.Text, was.CategoryId, was.State, was.Reviewed, was.VoiceId, was.Translation, was.Model, was.CategoryHash, was.CreatedUtc) && now.Reasons.SequenceEqual(was.Reasons), $"nothing else of «{was.Text}»: {was} → {now}");
                Assert.True(Math.Abs((new FileInfo(Master(s, id)).Length - 44) / 96 - now.DurationMs) <= 1, "its sound is the new one");
            }
            Assert.True(after[follow.Id].Translation == "Sígueme" && s.Engine.GetExtraction(s.Project) is { Run: ExtractionRun.Running } e && e.Items.Single() is { Stage: ExtractionStage.Done } item
                && item.Published + item.Pending == before.Count - 1, "the file is extracted as before");

            // «Deshacer» of the approval brings back the clip as it was then, its sound too.
            s.Engine.UndoClip(s.Project, maybe.Id);
            var undone = ProjectStore.ReadClips(s.W.ProjectFolder).Single(c => c.Id == maybe.Id);
            Assert.True((undone.StartMs, undone.EndMs, undone.State) == (maybe.StartMs, maybe.EndMs, ClipState.Pending) && File.ReadAllBytes(Master(s, maybe.Id)).AsSpan().SequenceEqual(sound), "undone whole");

            // Cut again by the same rule, only the undone one changes.
            var last = ProjectStore.ReadClips(s.W.ProjectFolder).ToDictionary(c => c.Id, c => c.Sha256);
            Recut(s);
            Assert.True(ProjectStore.ReadClips(s.W.ProjectFolder).Where(c => c.Sha256 != last[c.Id]).Select(c => c.Id).SequenceEqual([maybe.Id]), "nothing else to change");
        });

        t.Add("«Solo volver a cortar» (D322): one character's clips alone; a file waits with it across a restart, and what is asked meanwhile is done too", () =>
        {
            using var s = new Setup();
            s.English();
            var lines = new List<Line> { new(5, 7, "Follow me now", "Mando"), new(10, 12, "Follow the stars", "Greef") };
            lines.AddRange(Enumerable.Range(0, 12).Select(i => new Line(60 + i * 3, 61.5 + i * 3, $"reference line {i}", "Mando")));
            lines.AddRange(Enumerable.Range(0, 12).Select(i => new Line(100 + i * 3, 101.5 + i * 3, $"other line {i}", "Greef")));
            var source = s.W.AddFile("ep1", lines);
            s.W.WaitFor(x => x.Sources.First(v => v.Id == source).Items.Single().Preparation == PreparationState.Prepared, "prepared");
            var item = s.W.Item(source).Id;
            var mando = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Mando")).Id;
            var greef = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Greef")).Id;
            foreach (var (text, voice) in new[] { ("reference", mando), ("other line", greef) })
                foreach (var p in ProjectStore.ReadVoices(s.W.ProjectFolder).Phrases.Where(p => p.ItemId == item && p.Text.StartsWith(text, StringComparison.Ordinal)).Take(6))
                    s.Engine.SetPhraseLabel(s.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, voice, null));
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var before = Speech(s).ToDictionary(c => c.Id);
            // The time left counts the clips of who is asked, not everybody's.
            using (var hold = new ManualResetEventSlim())
            {
                s.Audio.Edges = words =>
                {
                    hold.Wait(TimeSpan.FromSeconds(30));
                    return Tight(words);
                };
                s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true, greef, OnlyCut: true));
                var left = s.Engine.GetExtraction(s.Project).SecondsLeft;
                hold.Set();
                Assert.True(left is { } seconds && Math.Abs(seconds - 0.4 * before.Values.Count(c => c.VoiceId == greef)) < 0.01, $"{left} s left for Greef's {before.Values.Count(c => c.VoiceId == greef)} clips");
                s.WaitUntil(() => ProjectStore.ReadSetting(s.W.ProjectFolder, "reextract_scope") is null && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "Greef's cut again");
            }
            s.Audio.Edges = Tight;
            Assert.True(Speech(s).All(c => (c.StartMs != before[c.Id].StartMs) == (c.VoiceId == greef)) && Speech(s).Any(c => c.VoiceId == greef), "Greef's alone");

            // Paused at once, both characters asked and then Mando to be extracted again: all of it is in the project's own file.
            s.Engine.PauseExtraction(s.Project);
            s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true, OnlyCut: true));
            s.Engine.PauseExtraction(s.Project);
            s.WaitUntil(() => s.Engine.GetExtraction(s.Project).Run == ExtractionRun.Paused, "paused");
            var classified = s.Classifier.Classified;
            s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(KeepReviewed: true, mando));
            s.WaitUntil(() => ProjectStore.ReadSetting(s.W.ProjectFolder, "reextract_scope") is null && s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Done, "both done");
            var after = Speech(s);
            Assert.True(s.Classifier.Classified > classified && after.Count == before.Count && after.All(c => c.StartMs % 1000 is 960), "Mando extracted again with the new cut, Greef only cut: "
                + string.Join(" ", after.Select(c => c.StartMs)));
            Assert.Fails(ErrorCodes.VoiceNotFound, () => s.Engine.ReextractLibrary(s.Project, new LibraryReextractRequest(true, Guid.NewGuid(), OnlyCut: true)));
        });

        t.Add("clip cut rule (D322): where a voice starts and ends in made-up sounds, and the second listening (Python)", () =>
        {
            if (Python() is not { } python)
            {
                Console.WriteLine("     not run: no Python with numpy on this PC (CLIPPER_TESTS_PYTHON names one)");
                return;
            }
            var folder = new DirectoryInfo(AppContext.BaseDirectory);
            while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "tests", "inference", "test_clip_cuts.py"))) folder = folder.Parent;
            if (folder is null)
            {
                Console.WriteLine("     not run: these tests are outside the repository");
                return;
            }
            var start = new ProcessStartInfo(python) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
            start.ArgumentList.Add(Path.Combine(folder.FullName, "tests", "inference", "test_clip_cuts.py"));
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEnd();
            process.WaitForExit();
            Assert.True(process.ExitCode == 0 && errors.Contains("OK", StringComparison.Ordinal), errors + output.Result);
        });
    }

    /// <summary>The Python named for the tests, or the one Clipper installed on this PC.</summary>
    static string? Python()
    {
        if (Environment.GetEnvironmentVariable("CLIPPER_TESTS_PYTHON") is { Length: > 0 } named) return named;
        var engine = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrossVoiceClipper", "models", "engine", "python");
        var python = OperatingSystem.IsWindows() ? Path.Combine(engine, "python.exe") : Path.Combine(engine, "bin", "python3");
        return File.Exists(python) ? python : null;
    }
}
