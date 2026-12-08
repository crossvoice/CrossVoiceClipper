using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Diagnostics;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;
using World = CrossVoiceClipper.Tests.VoiceTests.World;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S9: retention (D127), the recovery paths of the prototype audit, hashing that is not repeated, the
/// classifier's memory across a restart, and audio tracks chosen when a file is added (D129, D131). The S9 audit
/// (reports/S9-AUDIT-20261207.md) lists what each drill covers.</summary>
static class RobustnessTests
{
    static (Setup S, Guid Item, Guid Mando) Extracted()
    {
        var s = new Setup();
        s.English();
        var (_, item, mando) = s.MandoFile("ep1", ExtractionTests.MandoLines());
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        return (s, item, mando);
    }

    static string Clips(Setup s) => Path.Combine(s.W.ProjectFolder, "clips");

    /// <summary>Trims a clip by 50 ms at its start, which writes a new master and keeps the old one in the history.</summary>
    static ClipChangeDto Trim(Setup s, ClipDto clip, Guid voice, string category) =>
        s.Engine.SaveClipAsync(s.Project, clip.Id, new ClipSaveRequest(clip.StartMs + 50, clip.EndMs, null, [new ClipFragmentRequest(voice, category)], null),
            CancellationToken.None).GetAwaiter().GetResult();

    public static void Register(TestRunner t)
    {
        // ------------------------------------------------------------------ retention (D127, §15)

        t.Add("retention: an edit older than 7 days can no longer be undone, and its history goes at the project's open (D127)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var clip = s.Engine.GetClips(s.Project).Clips.First(c => c.Kind == ClipKind.Speech && c.CategoryId is not null);
            var change = Trim(s, clip, mando, clip.CategoryId!);
            var trimmed = change.Library.Clips.Single(c => c.Id == change.Produced.Single());
            Assert.True(trimmed.UndoSteps == 1 && Directory.EnumerateDirectories(Path.Combine(Clips(s), "history")).Count() == 1, "one undo step with its history");
            s.W.Time.Now += TimeSpan.FromDays(6);
            s.Engine.OpenProject(s.Project);
            Assert.Equal(1, s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == trimmed.Id).UndoSteps, "kept at 6 days");
            s.W.Time.Now += TimeSpan.FromDays(2);
            s.Engine.OpenProject(s.Project);
            var after = s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == trimmed.Id);
            Assert.True(after.UndoSteps == 0 && after.StartMs == trimmed.StartMs, "past 7 days: the clip stays as it is, with nothing to undo");
            Assert.Equal(0, Directory.EnumerateDirectories(Path.Combine(Clips(s), "history")).Count(), "its history folder went");
            Assert.Equal(0, ProjectStore.ReadEdits(s.W.ProjectFolder).Count, "and its row");
        });

        t.Add("retention: masters, audio copies and folders a removed source left that nothing names go at the project's open", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            var folder = s.W.ProjectFolder;
            var masters = Directory.EnumerateFiles(Clips(s), "*.wav").Count();
            File.WriteAllText(Path.Combine(Clips(s), "0000orphan.wav"), "x");
            Directory.CreateDirectory(Path.Combine(Clips(s), "history", "999"));
            File.WriteAllText(Path.Combine(folder, "sources", "deadbeef.flac"), "x");
            File.WriteAllText(Path.Combine(folder, "sources", "deadbeef.peaks"), "x");
            var aside = Directory.CreateDirectory(Path.Combine(folder, ".removed-Old episode-1234abcd")).FullName;
            File.WriteAllText(Path.Combine(aside, "copy.flac"), "x");
            var copies = Directory.EnumerateFiles(Path.Combine(folder, "sources")).Count();
            s.Engine.OpenProject(s.Project);
            Assert.Equal(masters, Directory.EnumerateFiles(Clips(s), "*.wav").Count(), "only the orphan master went");
            Assert.True(!Directory.Exists(Path.Combine(Clips(s), "history", "999")), "the history folder of no edit went");
            Assert.Equal(copies - 2, Directory.EnumerateFiles(Path.Combine(folder, "sources")).Count(), "only the copy nothing names went");
            Assert.True(!Directory.Exists(aside) && s.W.Bin.Recycled.Contains(aside), "the aside folder went to the Recycle Bin");
            Assert.True(s.Engine.GetClips(s.Project).Clips.All(c => File.Exists(Path.Combine(folder, "clips", c.Id + ".wav"))), "every clip keeps its master");
            Assert.True(s.Engine.GetSources(s.Project).Sources.SelectMany(x => x.Items).All(i => i.AudioPath is null || File.Exists(i.AudioPath)), "every file keeps its copy");
        });

        t.Add("retention: a project database that is mostly free pages is compacted at its open", () =>
        {
            using var w = new World(open: false);
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
            {
                SqliteStore.Execute(connection, "CREATE TABLE filler (data BLOB);");
                for (var i = 0; i < 40; i++) SqliteStore.Execute(connection, "INSERT INTO filler VALUES (randomblob(100000));");
                SqliteStore.Execute(connection, "DROP TABLE filler;");
            }
            var before = new FileInfo(ProjectStore.DatabasePath(w.ProjectFolder)).Length;
            var previous = ProjectStore.CompactFreeBytes;
            ProjectStore.CompactFreeBytes = 1_000_000;
            try { w.Engine.OpenProject(w.Project); }
            finally { ProjectStore.CompactFreeBytes = previous; }
            var after = new FileInfo(ProjectStore.DatabasePath(w.ProjectFolder)).Length;
            Assert.True(after < before / 4, $"compacted: {before} → {after} bytes");
        });

        t.Add("retention: a project keeps its latest 20 exports", () =>
        {
            using var w = new World(open: false);
            for (var i = 0; i < 25; i++)
                ProjectStore.SaveExport(w.ProjectFolder, "k", [], new Dictionary<string, int>(),
                    new ExportHistoryRecord(0, "k", "wav", "WAV", ExportTarget.AudioFolder, null, "C:\\x", i, 0, w.Time.Now.AddMinutes(i)));
            var history = ProjectStore.ReadExportHistory(w.ProjectFolder, 100);
            Assert.True(history.Count == 20 && history[0].Files == 24 && history[^1].Files == 5, $"the latest 20: {history.Count}");
        });

        t.Add("retention: a permanent delete cut short is finished, and a project caught in a case-only rename gets its name back", () =>
        {
            using var w = new World(open: false);
            var folder = w.ProjectFolder;
            var renaming = folder + ".renaming-1234abcd";
            Directory.Move(folder, renaming);
            var doomed = Directory.CreateDirectory(Path.Combine(w.Library, "Viejo.deleting-1234abcd")).FullName;
            File.WriteAllText(Path.Combine(doomed, "clipper-project.db"), "x");
            w.Engine.ShutdownAsync().Wait();
            w.Engine = w.New();
            w.Engine.GetLibrary();
            Assert.True(Directory.Exists(folder) && !Directory.Exists(renaming), "the project got its folder back");
            // L1: the delete is finished off the Engine's lock, in the background (TidyLibrary), so it is waited for: under a full
            // run's load it could still be running at the next line (first seen failing in L1's candidate run, 1 of 285).
            var finishing = System.Diagnostics.Stopwatch.StartNew();
            while (Directory.Exists(doomed) && finishing.Elapsed < TimeSpan.FromSeconds(10)) Thread.Sleep(20);
            Assert.True(!Directory.Exists(doomed), "the permanent delete was finished");
            Assert.True(w.Engine.ListProjects().Any(p => p.Id == w.Project), "and it is listed");
        });

        t.Add("retention: a day's diagnostics stop at their limit with one line that says so; a large tool log is set aside", () =>
        {
            using var temp = new TempDir();
            var time = new ManualTime(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));
            var previous = DiagnosticsStore.DailyLimitBytes;
            DiagnosticsStore.DailyLimitBytes = 4_000;
            try
            {
                var store = new DiagnosticsStore(temp.Path, time);
                for (var i = 0; i < 200; i++) store.Append(DiagnosticLevels.Error, ErrorCodes.Unexpected, null, new string('x', 100));
                var events = store.Read();
                Assert.True(events.Count < 40 && events.Count(e => e.Code == EventCodes.DiagnosticsDayFull) == 1, $"stopped with one line: {events.Count}");
                Assert.True(new FileInfo(Directory.EnumerateFiles(store.FolderPath, "events-*.jsonl").Single()).Length < 4_500, "the file stays near its limit");
                var models = Directory.CreateDirectory(Path.Combine(store.FolderPath, "models")).FullName;
                File.WriteAllBytes(Path.Combine(models, "inference.log"), new byte[(int)DiagnosticsStore.ToolLogLimitBytes + 1]);
                store.Prune();
                Assert.True(!File.Exists(Path.Combine(models, "inference.log")) && File.Exists(Path.Combine(models, "inference.old")), "set aside as .old");
            }
            finally { DiagnosticsStore.DailyLimitBytes = previous; }
        });

        // ------------------------------------------------------------------ library and files

        t.Add("library: a move a closed Clipper interrupted is undone on one drive, and finished after the switch (S9)", () =>
        {
            using var w = new World(open: false);
            var other = Directory.CreateDirectory(w.Temp.Sub("Nueva")).FullName;
            var second = w.Engine.CreateProject("Segundo", null).Id;
            var first = w.Engine.GetProject(w.Project);
            // Killed after moving the first project: it is in the new folder, the root is still the old one.
            Directory.Move(first.FolderPath, Path.Combine(other, Path.GetFileName(first.FolderPath)));
            w.Engine.ShutdownAsync().Wait();
            File.WriteAllText(Path.Combine(w.Data, "library-move.json"), JsonSerializer.Serialize(new
            {
                From = w.Library, To = other, Copy = false, Projects = new[] { Path.GetFileName(first.FolderPath), "Segundo" },
            }));
            w.Engine = w.New();
            var library = w.Engine.GetLibrary();
            Assert.True(library.Recovery is { Kind: LibraryRecoveryDto.Undone, Projects: 1 } && library.Root == w.Library, "undone, told once");
            Assert.True(w.Engine.ListProjects().Select(p => p.Id).ToHashSet().SetEquals([w.Project, second]), "both projects are in the library again");
            Assert.True(!File.Exists(Path.Combine(w.Data, "library-move.json")), "the journal went");
            Assert.True(w.Engine.DismissLibraryRecovery().Recovery is null, "«Entendido» dismisses the notice");

            // Across drives, killed while the old copies were being removed: the root is already the new folder.
            var copy = Path.Combine(other, "Segundo");
            Folders.CopyVerified(Path.Combine(w.Library, "Segundo"), copy);
            w.Engine.ChangeLibrary(new LibraryChangeRequest(other, LibraryChangeMode.Switch));
            w.Engine.ShutdownAsync().Wait();
            File.WriteAllText(Path.Combine(w.Data, "library-move.json"), JsonSerializer.Serialize(new
            {
                From = w.Library, To = other, Copy = true, Projects = new[] { "Segundo" },
            }));
            w.Engine = w.New();
            w.Engine.MoveRecovery.Wait(TimeSpan.FromSeconds(10));
            Assert.True(w.Engine.GetLibrary().Recovery is { Kind: LibraryRecoveryDto.Finished }, "finished");
            Assert.True(!Directory.Exists(Path.Combine(w.Library, "Segundo")) && Directory.Exists(copy), "the old copy went, the new one stays");
        });

        t.Add("library: a move whose folder cannot be reached keeps its journal and touches nothing (review of S9)", () =>
        {
            using var w = new World(open: false);
            w.Engine.ShutdownAsync().Wait();
            var journal = Path.Combine(w.Data, "library-move.json");
            File.WriteAllText(journal, JsonSerializer.Serialize(new { From = w.Library, To = w.Temp.Sub("Unplugged"), Copy = true, Projects = new[] { "Mandalorian" } }));
            w.Engine = w.New();
            Assert.True(File.Exists(journal) && w.Engine.GetLibrary().Recovery is null, "kept for the next start, no notice");
            Assert.True(w.Engine.ListProjects().Any(p => p.Id == w.Project), "the library is as it was");
            File.WriteAllText(journal, "{\"From\": null}");
            w.Engine.ShutdownAsync().Wait();
            w.Engine = w.New();
            Assert.True(!File.Exists(journal), "an unreadable journal never stops the start, and goes");
        });

        t.Add("retention: a folder the user named with a marker is never taken for one Clipper set aside (review of S9)", () =>
        {
            using var w = new World(open: false);
            var odd = w.Engine.CreateProject("Escenas.deleting-luego", null);
            w.Engine.ShutdownAsync().Wait();
            w.Engine = w.New();
            w.Engine.GetLibrary();
            Thread.Sleep(300);
            Assert.True(Directory.Exists(odd.FolderPath) && w.Engine.ListProjects().Any(p => p.Id == odd.Id), "kept and listed");
        });

        t.Add("retention: copies a source's rows still name come back from an aside folder instead of being recycled (review of S9)", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            var folder = s.W.ProjectFolder;
            var copy = Directory.EnumerateFiles(Path.Combine(folder, "sources"), "*.flac").First();
            var aside = Directory.CreateDirectory(Path.Combine(folder, ".removed-ep1-1234abcd")).FullName;
            File.Move(copy, Path.Combine(aside, Path.GetFileName(copy)));
            s.Engine.OpenProject(s.Project);
            Assert.True(File.Exists(copy) && !Directory.Exists(aside) && !s.W.Bin.Recycled.Contains(aside), "the copy went back, nothing was recycled");
        });

        t.AddWindows("folders: a volume is told by its identity, not by its drive letter (S9)", () =>
        {
            if (!OperatingSystem.IsWindows()) return;
            using var temp = new TempDir();
            Assert.True(Folders.VolumeOf(temp.Path) is { } volume && volume.StartsWith("Volume{", StringComparison.Ordinal), "a volume identity");
            Assert.True(Folders.SameVolume(temp.Path, Path.Combine(temp.Path, "not", "yet")), "a folder that does not exist yet is on its parent's volume");
            Assert.True(!Folders.SameVolume(temp.Path, @"\\?\nowhere\none"), "unknown: never the same, so a copy is made");
            Assert.True(Folders.Space(Path.Combine(temp.Path, "new")).Free is > 0, "free space of the volume that holds it");
        });

        t.Add("sources: an original already hashed is not read again when its copy is tried again (S9)", () =>
        {
            using var w = new World();
            w.Media.FailWith = ErrorCodes.SourceCopyFailed;
            var before = ClipperEngine.OriginalHashes;
            var source = w.AddFile("big", [new Line(1, 2, "hello", "Mando")]);
            w.WaitFor(x => x.Sources.Single().Items.Single().State == SourceItemState.Failed, "failed once");
            w.Media.FailWith = null;
            w.Engine.RetrySource(w.Project, source);
            w.WaitFor(x => x.Sources.Single().Items.Single().State == SourceItemState.Ready, "copied on retry");
            Assert.Equal(1, ClipperEngine.OriginalHashes - before, "the original was hashed once");
        });

        t.Add("models: a download verified once is not verified again while it stays as it was (S9)", () =>
        {
            using var temp = new TempDir();
            var path = Path.Combine(temp.Path, "wheel.whl");
            File.WriteAllText(path, "wheel");
            var file = new CatalogFile("https://example.invalid/wheel.whl", "engine/downloads/wheel.whl", 5, new string('a', 64));
            Assert.True(!ClipperEngine.Verified(path, file), "not verified yet");
            ClipperEngine.MarkVerified(path, file);
            Assert.True(ClipperEngine.Verified(path, file), "verified");
            File.WriteAllText(path, "other");
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
            Assert.True(!ClipperEngine.Verified(path, file), "a changed file is verified again");
        });

        t.Add("models: an install marker can be replaced while the Models page reads it (the intermittent test, S9)", () =>
        {
            using var temp = new TempDir();
            var store = new ModelStore(temp.Path);
            store.MarkInstalled("engine.python", "one");
            var marker = Directory.EnumerateFiles(Path.Combine(temp.Path, "installed")).Single();
            // A reader that has it open for a moment, as the Models page's polling does: the replacement waits for it.
            var reader = new FileStream(marker, FileMode.Open, FileAccess.Read, FileShare.Read);
            var released = Task.Run(async () => { await Task.Delay(100); reader.Dispose(); });
            store.MarkInstalled("engine.python", "two");
            released.Wait();
            Assert.True(store.IsInstalled("engine.python", "two"), "replaced once the reader let go");
        });

        // ------------------------------------------------------------------ editing and extraction

        t.Add("editing: a master that cannot be written stores nothing and is a storage error, not an unexpected one (S9)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var clip = s.Engine.GetClips(s.Project).Clips.First(c => c.Kind == ClipKind.Speech && c.CategoryId is not null);
            var master = Path.Combine(Clips(s), clip.Id + ".wav");
            ClipperException? error = null;
            using (new FileStream(master, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                try { Trim(s, clip, mando, clip.CategoryId!); }
                catch (ClipperException ex) { error = ex; }
            }
            Assert.True(error?.Code == ErrorCodes.StorageFailed, $"storage.failed: {error?.Code}");
            var after = s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == clip.Id);
            Assert.True(after.StartMs == clip.StartMs && after.UndoSteps == 0, "nothing was stored");
        });

        t.Add("extraction: what the model answered for a paused file and its box survive a restart (S9)", () =>
        {
            using var s = new Setup(chunk: 2);
            s.Classifier.GateAfter = 1;
            s.Classifier.Gate = new TaskCompletionSource();
            var (_, item, _) = s.MandoFile("ep1", ExtractionTests.MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitUntil(() => s.Classifier.Classified >= 2, "the second call to the classifier");
            s.Engine.PauseExtraction(s.Project);
            s.WaitUntil(() => s.Engine.GetExtraction(s.Project).Items.Single().Stage == ExtractionStage.Queued, "paused");
            var answered = s.Classifier.UnitsClassified;
            s.W.Engine.ShutdownAsync().Wait();
            s.Classifier.Gate = null;
            s.W.Engine = s.W.New();
            s.Engine.OpenProject(s.Project);
            var box = s.Engine.GetExtractionConsole(s.Project, item);
            Assert.True(box.Restored > 0 && box.Responses.Count == box.Restored, $"the box came back: {box.Restored} of {box.Responses.Count}");
            s.Engine.ResumeExtraction(s.Project);
            s.WaitDone();
            Assert.Equal(5, s.Classifier.UnitsClassified, $"only the rest was asked after the restart ({answered} before)");
            Assert.True(ProjectStore.ReadMemo(s.W.ProjectFolder, item) is null, "the stored answers went once the file was stored");
        });

        // ------------------------------------------------------------------ audio tracks (D129, D131)

        t.Add("tracks: the track a file is copied from follows the choice, its language first, or the main one (D131)", () =>
        {
            List<AudioTrackDto> tracks = [new(0, "eng", null, 6, true), new(1, "spa", "Castellano", 6, false), new(2, "eng", "Commentary", 2, false)];
            Assert.True(AudioTracks.Resolve(tracks, null) is { Index: 0, Count: 3, Fallback: false }, "no choice: the first, as before S9");
            Assert.True(AudioTracks.Resolve(tracks, new SourceTrackChoice(1, "spa")) is { Index: 1, Language: "spa", Title: "Castellano" }, "by language");
            Assert.True(AudioTracks.Resolve(tracks, new SourceTrackChoice(2, "eng")) is { Index: 2 }, "the chosen number among tracks of that language");
            List<AudioTrackDto> other = [new(0, "jpn", null, 2, false), new(1, "eng", null, 2, true)];
            Assert.True(AudioTracks.Resolve(other, new SourceTrackChoice(1, "spa")) is { Index: 1, Fallback: true, Wanted: "spa" }, "without it: the main track, said");
            List<AudioTrackDto> unnamed = [new(0, null, null, 2, true), new(1, null, null, 2, false)];
            Assert.True(AudioTracks.Resolve(unnamed, new SourceTrackChoice(1, null)) is { Index: 1, Fallback: false }, "by number when none is named");
            Assert.True(AudioTracks.Resolve(unnamed, new SourceTrackChoice(4, null)) is { Index: 0, Fallback: true, WantedIndex: 4 }, "a number past the end: the main one, said");
        });

        t.Add("tracks: probing lists the shared tracks, or the languages when files differ, and plays a piece of one (91 A)", () =>
        {
            using var w = new World();
            var a = Path.Combine(w.Originals, "a.mkv");
            var b = Path.Combine(w.Originals, "b.mkv");
            var c = Path.Combine(w.Originals, "c.mkv");
            var single = Path.Combine(w.Originals, "single.mkv");
            File.WriteAllText(a, AcquisitionTests.FakeMedia.Content("a", "eng*,spa"));
            File.WriteAllText(b, AcquisitionTests.FakeMedia.Content("b", "eng*,spa"));
            File.WriteAllText(c, AcquisitionTests.FakeMedia.Content("c", "jpn,eng*"));
            File.WriteAllText(single, AcquisitionTests.FakeMedia.Content("single"));
            var none = w.Engine.ProbeTracksAsync(w.Project, new TrackProbeRequest(SourceKind.File, [single])).GetAwaiter().GetResult();
            Assert.True(none.WithTracks == 0, "one track: nothing to ask");
            var same = w.Engine.ProbeTracksAsync(w.Project, new TrackProbeRequest(SourceKind.File, [a, b, single])).GetAwaiter().GetResult();
            Assert.True(same is { Files: 3, WithTracks: 2, Languages.Count: 0 } && same.Tracks.Select(x => x.Language).SequenceEqual(["eng", "spa"]) && same.Sample == a,
                "the same tracks: listed by number");
            Assert.True(same.SampleDurationMs == 600_000, "the sample's length, to listen from its middle");
            var mixed = w.Engine.ProbeTracksAsync(w.Project, new TrackProbeRequest(SourceKind.Folder, [w.Originals])).GetAwaiter().GetResult();
            Assert.True(mixed is { WithTracks: 3, Tracks.Count: 0 } && mixed.Languages[0] is { Language: "eng", Files: 3 }
                && mixed.Languages.Any(l => l is { Language: "spa", Files: 2, SampleIndex: 1 }) && mixed.Languages.Any(l => l is { Language: "jpn", Files: 1, SampleIndex: null }),
                "different tracks: by language, with how many bring each: " + string.Join(", ", mixed.Languages));
            var piece = w.Engine.TrackAudioAsync(new TrackAudioRequest(a, 1, 295_000, 10_000)).GetAwaiter().GetResult();
            Assert.True(piece.Length == 10_000 * 96 && w.Media.Decoded.Any(d => d.Flac == a + "#1"), "10 s of the second track");
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.TrackAudioAsync(new TrackAudioRequest(a, 0, 0, 60_000)).GetAwaiter().GetResult());
        });

        t.Add("tracks: a file is copied from the chosen track; the same file with another track is other audio (D129, D131)", () =>
        {
            using var w = new World();
            var path = Path.Combine(w.Originals, "ep.mkv");
            File.WriteAllText(path, AcquisitionTests.FakeMedia.Content("ep", "eng*,spa"));
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [path], null, new SourceTrackChoice(1, "spa")));
            w.WaitFor(x => x.Sources.Single().Items.Single().State == SourceItemState.Ready, "copied");
            var item = w.Sources().Sources.Single().Items.Single();
            Assert.True(item.Track is { Index: 1, Count: 2, Language: "spa", Fallback: false } && w.Media.Tracks.Last() == 1, "from the Spanish track");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [path], null, new SourceTrackChoice(0, "eng")));
            w.WaitFor(x => x.Sources.Count == 2 && x.Sources.All(s => s.Items.Single().State == SourceItemState.Ready), "the English track as another source");
            Assert.True(w.Sources().Sources.Select(s => s.Items.Single().Track?.Index).OrderBy(i => i).SequenceEqual([0, 1]), "two sources, one per track");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [path], null, new SourceTrackChoice(1, "spa")));
            w.WaitFor(x => x.Sources.Count == 2, "the same track again is a duplicate");
        });

        t.Add("tracks: a folder chooses by language, and a file without it uses its main track and says so (D131 point 6)", () =>
        {
            using var w = new World();
            var folder = Directory.CreateDirectory(Path.Combine(w.Originals, "Temporada 2")).FullName;
            File.WriteAllText(Path.Combine(folder, "S02E01.mkv"), AcquisitionTests.FakeMedia.Content("e1", "eng*,spa"));
            File.WriteAllText(Path.Combine(folder, "S02E02.mkv"), AcquisitionTests.FakeMedia.Content("e2", "spa,eng*"));
            File.WriteAllText(Path.Combine(folder, "S02E03.mkv"), AcquisitionTests.FakeMedia.Content("e3", "eng*,jpn"));
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [folder], null, new SourceTrackChoice(1, "spa")));
            w.WaitFor(x => x.Sources.Single().Items.Count == 3 && x.Sources.Single().Items.All(i => i.State == SourceItemState.Ready), "copied");
            var items = w.Sources().Sources.Single().Items.ToDictionary(i => i.Name);
            Assert.True(items["S02E01.mkv"].Track is { Index: 1, Language: "spa" }, "its Spanish track");
            Assert.True(items["S02E02.mkv"].Track is { Index: 0, Language: "spa" }, "Spanish is its first track here");
            Assert.True(items["S02E03.mkv"].Track is { Index: 0, Language: "eng", Fallback: true, Wanted: "spa" }, "no Spanish: its main track, said");
        });
    }
}
