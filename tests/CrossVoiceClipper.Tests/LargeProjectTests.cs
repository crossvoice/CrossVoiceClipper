using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>M2 «Large projects» (D248, D249): folders of at most 1,000 files and never one of Clipper's library (176 D, 177 A), one
/// pause for a project's sources and extraction (178 B), a project closed before it is deleted, the Library read since a revision,
/// and recognition that gives the same answers faster.</summary>
static class LargeProjectTests
{
    public static void Register(TestRunner t)
    {
        t.Add("sources (M2, 176 D): a folder of more than 1,000 audio and video files is refused, counted first; 1,000 are added", () =>
        {
            using var w = new AcquisitionTests.LargeWorld();
            var folder = Path.Combine(w.Originals, "Archivo de audio");
            for (var i = 0; i < 1001; i++) w.Original(Path.Combine("Archivo de audio", $"S01E01_{i:0000}.ogg"), $"clip{i}", 1000);
            File.WriteAllText(Path.Combine(folder, "notes.txt"), "not audio");
            var check = w.Engine.CheckSourceFolder(w.Project, folder);
            Assert.True(check.Files == 1001 && check.Limit == 1000 && check.Problem == ErrorCodes.SourceFolderTooLarge && check.Project is null && check.Bytes > 0,
                $"counted and refused: {check}");
            var refused = Assert.Fails(ErrorCodes.SourceFolderTooLarge, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [folder], null)));
            Assert.True(refused.Args["count"] == "1001" && refused.Args["limit"] == "1000" && refused.Args["name"] == "Archivo de audio", "the refusal says how many");
            Assert.Equal(0, w.Engine.GetSources(w.Project).Sources.Count, "nothing was added");
            File.Delete(Path.Combine(folder, "S01E01_1000.ogg"));
            check = w.Engine.CheckSourceFolder(w.Project, folder);
            Assert.True(check.Files == 1000 && check.Problem is null, $"1,000 files are fine: {check}");
            var added = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [folder], null));
            Assert.Equal(1000, added.Sources.Sources.Single().Items.Count, "the folder is added whole");
        });

        t.Add("sources (M2, 177 A): a folder of Clipper's library is refused with its project; a folder holding the library leaves it out", () =>
        {
            using var w = new AcquisitionTests.LargeWorld();
            var other = w.Engine.CreateProject("Rick and Mory");
            var clips = Path.Combine(other.FolderPath, "clips");
            Directory.CreateDirectory(clips);
            File.WriteAllText(Path.Combine(clips, "Rick_hello1_hi.wav"), AcquisitionTests.FakeMedia.Content("rick1"));
            var check = w.Engine.CheckSourceFolder(w.Project, clips);
            Assert.True(check.Problem == ErrorCodes.SourceFolderInLibrary && check.Project == "Rick and Mory" && check.Files == 0, $"another project's clips: {check}");
            var refused = Assert.Fails(ErrorCodes.SourceFolderInLibrary, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [clips], null)));
            Assert.Equal("Rick and Mory", refused.Args["project"], "the refusal names the project");
            check = w.Engine.CheckSourceFolder(w.Project, w.Library);
            Assert.True(check.Problem == ErrorCodes.SourceFolderInLibrary && check.Project is null, $"the library's own folder: {check}");
            check = w.Engine.CheckSourceFolder(w.Project, w.Engine.GetProject(w.Project).FolderPath);
            Assert.True(check.Problem == ErrorCodes.SourceFolderInLibrary && check.Project == "Mandalorian", "the project's own folder");
            // A folder that holds the library (here, the test's own folder) lists everything but the library.
            w.Original("ep1.mkv", "ep1");
            check = w.Engine.CheckSourceFolder(w.Project, w.Temp.Path);
            Assert.True(check.Problem is null && check.Files == 1, $"only the episode, not the library's clip: {check}");
        });

        t.Add("sources (M2, 178 B): «Pausar» stops copying where it is and keeps the files waiting; «Reanudar» goes on", () =>
        {
            using var w = new AcquisitionTests.LargeWorld(open: true);
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            for (var i = 0; i < 3; i++) w.Original(Path.Combine("Temporada", $"E{i + 1}.mkv"), $"ep{i}");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(w.Originals, "Temporada")], null));
            Assert.True(w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10)), "the first file is being copied");
            var working = w.Engine.GetExtraction(w.Project);
            Assert.True(!working.WorkPaused && working.SourcesBusy && working.Files == 3 && working.Prepared == 0, $"the banner's preparation: {working}");
            var paused = w.Engine.PauseWork(w.Project);
            Assert.True(paused.WorkPaused && paused.SourcesBusy, "paused, with work left");
            w.Media.Gate.TrySetResult();
            var sources = w.WaitFor(s => s.Sources.Single().Items.All(i => i.State == SourceItemState.Waiting), "the copy stopped and its file waiting again");
            Assert.True(sources.Sources.Single().Items.All(i => i.Paused), "every file still to copy says «En pausa»");
            var copies = w.Media.Copies;
            Thread.Sleep(600);
            Assert.Equal(copies, w.Media.Copies, "nothing is copied while paused");
            // A restart keeps the pause.
            var engine = w.Engine;
            w.Engine = w.New();
            engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            w.Engine.OpenProject(w.Project);
            Thread.Sleep(400);
            Assert.Equal(copies, w.Media.Copies, "still paused after a restart");
            Assert.True(w.Engine.GetExtraction(w.Project).WorkPaused, "the banner says so");
            var resumed = w.Engine.ResumeWork(w.Project);
            Assert.True(!resumed.WorkPaused, "«Reanudar»");
            w.WaitAllReady(3);
            var after = w.Engine.GetSources(w.Project).Sources.Single().Items;
            Assert.True(after.All(i => !i.Paused), "no file says «En pausa» any more");
            Assert.True(w.Events.Any(e => e.Kind == HostEventKinds.ExtractionChanged), "the banner is told");
        });

        t.Add("projects (M2): deleting the open project closes it first, stopping its work", () =>
        {
            using var w = new AcquisitionTests.LargeWorld(open: true);
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Original("ep1.mkv", "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [Path.Combine(w.Originals, "ep1.mkv")], null));
            Assert.True(w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10)), "a file is being copied");
            var folder = w.Engine.GetProject(w.Project).FolderPath;
            w.Engine.DeleteProject(w.Project, permanent: false);
            Assert.True(!Directory.Exists(folder), "the project's folder went to the bin");
            Assert.True(w.Events.Any(e => e.Kind == HostEventKinds.ProjectOpenChanged && e.Data.GetValueOrDefault("project") == ""), "the project was closed first");
            Assert.True(w.Engine.ListProjects().All(p => p.Id != w.Project), "gone from Proyectos");
        });

        t.Add("voices (M2): the rejections laid out for speed give the plain loop's answer to the last digit", () =>
        {
            var random = new Random(7);
            float[] Vector(int size, bool normalized = true)
            {
                var v = Enumerable.Range(0, size).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();
                return normalized ? VoiceMath.Normalize(v) : v;
            }
            foreach (var count in new[] { 0, 1, 7, 8, 9, 33, 64, 250 })
            {
                var rejections = Enumerable.Range(0, count).Select(_ => Vector(192)).ToList();
                // Ties, an older model's length and a value that is not a number are compared one by one.
                if (count > 2) rejections[1] = rejections[0].ToArray();
                if (count > 5) rejections[4] = Vector(128);
                if (count > 6) { rejections[5] = Vector(192); rejections[5][3] = float.NaN; }
                var set = new FingerprintSet(rejections);
                var scratch = new float[Math.Max(1, set.ScratchLength)];
                for (var k = 0; k < 200; k++)
                {
                    var phrase = k % 50 == 0 && count > 0 ? rejections[random.Next(count)].ToArray() : Vector(k % 37 == 0 ? 128 : 192, normalized: k % 3 != 0);
                    var expected = count == 0 ? double.NegativeInfinity : rejections.Max(r => VoiceMath.Dot(phrase, r));
                    var actual = set.Max(phrase, scratch);
                    Assert.True(expected.Equals(actual), $"{count} rejections, phrase {k}: {expected:R} vs {actual:R}");
                }
            }
            // Whole matches, with a character's own rejections (D237).
            var a = Guid.NewGuid();
            var b = Guid.NewGuid();
            var voices = new List<VoiceModel>
            {
                new(a, Enumerable.Range(0, 5).Select(i => VoiceTests.FakePreparer.Voice("Rick", i)).ToList(), 0.35, 0.10),
                new(b, Enumerable.Range(0, 5).Select(i => VoiceTests.FakePreparer.Voice("Morty", i)).ToList(), 0.30, 0.05),
            };
            var others = Enumerable.Range(0, 40).Select(i => VoiceTests.FakePreparer.Voice("Other" + i % 4, i, 0.6)).ToList();
            var against = new Dictionary<Guid, IReadOnlyList<float[]>> { [a] = Enumerable.Range(0, 12).Select(i => VoiceTests.FakePreparer.Voice("Morty", 50 + i, 0.6)).ToList() };
            var fastOthers = new FingerprintSet(others);
            var fastAgainst = against.ToDictionary(x => x.Key, x => new FingerprintSet(x.Value));
            var buffer = new float[64];
            for (var i = 0; i < 300; i++)
            {
                var phrase = VoiceTests.FakePreparer.Voice(i % 3 == 0 ? "Rick" : i % 3 == 1 ? "Morty" : "Other" + i % 4, 1000 + i, 0.5);
                var plain = VoiceMatcher.Match(phrase, voices, others, against: against);
                var fast = VoiceMatcher.Match(phrase, voices, fastOthers, fastAgainst, buffer);
                Assert.Equal(plain, fast, $"phrase {i}");
            }
        });

        t.Add("voices (M2): a file prepared after recognition was built is recognized as a fresh build recognizes it", () =>
        {
            using var w = new VoiceTests.World();
            var lines = Enumerable.Range(0, 30).Select(i => new VoiceTests.Line(5 + i * 4, 7 + i * 4, $"line {i}", i % 3 == 0 ? "Rick" : i % 3 == 1 ? "Morty" : "Stranger")).ToList();
            w.AddFile("ep1", lines);
            w.AddFile("ep2", lines.Select(l => l with { Start = l.Start + 1, End = l.End + 1 }).ToList());
            w.WaitPrepared(2);
            var rick = w.Engine.AddVoice(w.Project, new VoiceCreateRequest("Rick")).Id;
            var phrases = ProjectStore.ReadVoices(w.ProjectFolder).Phrases;
            int Number(PhraseRecord p) => int.Parse(p.Text.TrimEnd('.').Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
            foreach (var p in phrases.Where(p => Number(p) % 3 == 0).Take(6))
                w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, rick, null));
            foreach (var p in phrases.Where(p => Number(p) % 3 == 2).Take(3))
                w.Engine.SetPhraseLabel(w.Project, p.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
            var before = w.Engine.RecognitionSnapshot(w.Project);
            Assert.True(before.Any(p => p.Voice == rick), "Rick is recognized: " + string.Join(" | ", phrases.Take(12).Select(p => p.Text)));
            w.AddFile("ep3", lines.Select(l => l with { Start = l.Start + 2, End = l.End + 2 }).ToList());
            w.WaitPrepared(3);
            var kept = w.Engine.RecognitionSnapshot(w.Project);
            w.Engine.ForgetRecognition();
            var fresh = w.Engine.RecognitionSnapshot(w.Project);
            Assert.True(kept.Count > before.Count, "the new file's phrases are in");
            Assert.True(kept.SequenceEqual(fresh), "the same answers as a recognition built from nothing");
        });

        t.Add("library (M2): a read since a revision answers what changed after it; an unknown change or an old revision, the whole Library", () =>
        {
            using var s = new ExtractionTests.Setup();
            s.English();
            s.MandoFile("ep1", ExtractionTests.MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var whole = s.Engine.GetClips(s.Project);
            Assert.True(whole.Clips.Count >= 3 && !whole.Partial, "a whole read");
            var nothing = s.Engine.GetClipsSince(s.Project, whole.Revision);
            Assert.True(nothing.Partial && nothing.Clips.Count == 0 && nothing.Total == whole.Total, "nothing changed since");
            var target = whole.Clips.First(c => c.State != ClipState.Rejected);
            s.Engine.RejectClip(s.Project, target.Id);
            var since = s.Engine.GetClipsSince(s.Project, whole.Revision);
            Assert.True(since.Partial && since.Clips.Count == 1 && since.Clips[0].Id == target.Id && since.Clips[0].State == ClipState.Rejected
                && since.ChangedClips!.Contains(target.Id), "only the rejected clip");
            var now = s.Engine.GetClips(s.Project);
            Assert.True(since.Total == now.Total && since.Rejected == now.Rejected && since.Pending == now.Pending && since.Revision == now.Revision
                && since.Voices.SequenceEqual(now.Voices) && since.Categories.SequenceEqual(now.Categories), "the whole Library's counters and choices");
            // A second file's extraction answers that file's clips.
            s.MandoFile("ep2", ExtractionTests.MandoLines().Select(l => l with { Start = l.Start + 100, End = l.End + 100 }).ToList());
            s.WaitDone(files: 2);
            var file = s.Engine.GetClipsSince(s.Project, now.Revision);
            var second = s.Engine.GetExtraction(s.Project).Items.Single(i => i.Name.StartsWith("ep2", StringComparison.Ordinal)).ItemId;
            var wholeNow = s.Engine.GetClips(s.Project);
            Assert.True(file.Partial && file.ChangedItems!.Contains(second) && file.Clips.All(c => c.ItemId == second)
                && file.Clips.Select(c => c.Id).Order().SequenceEqual(wholeNow.Clips.Where(c => c.ItemId == second && !c.Composed).Select(c => c.Id).Order())
                && file.Total == wholeNow.Total, $"the new file's clips: partial {file.Partial}, {file.Clips.Count} clips");
            Assert.True(!s.Engine.GetClipsSince(s.Project, 1).Partial, "a revision the Engine no longer remembers reads the whole Library");
            var source = s.Engine.GetSources(s.Project).Sources.First().Id;
            var latest = s.Engine.GetClips(s.Project).Revision;
            s.Engine.RemoveSource(s.Project, source);
            Assert.True(!s.Engine.GetClipsSince(s.Project, latest).Partial, "a change that cannot say which clips reads the whole Library");
        });
    }
}

static partial class AcquisitionTests
{
    /// <summary>M2: the acquisition tests' world, for the large-project checks.</summary>
    internal sealed class LargeWorld(bool open = false) : IDisposable
    {
        readonly World _world = new(open);
        public ClipperEngine Engine { get => _world.Engine; set => _world.Engine = value; }
        public Guid Project => _world.Project;
        public FakeMedia Media => _world.Media;
        public List<HostEventDto> Events => _world.Events;
        public TempDir Temp => _world.Temp;
        public string Library => _world.Library;
        public string Originals => _world.Originals;
        public string Original(string relative, string id, long durationMs = 600_000) => _world.Original(relative, id, durationMs);
        public ClipperEngine New() => _world.New();
        public ProjectSourcesDto WaitFor(Func<ProjectSourcesDto, bool> done, string what) => _world.WaitFor(done, what);
        public ProjectSourcesDto WaitAllReady(int count) => _world.WaitAllReady(count);
        public void Dispose() => _world.Dispose();
    }
}
