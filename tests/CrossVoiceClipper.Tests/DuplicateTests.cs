using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>M5 (D253): a project duplicated with the parts chosen. What each part carries and leaves, the audio shared on disk or copied
/// whole, the original changing meanwhile, «Cancelar», and what a copy cut short leaves.</summary>
static class DuplicateTests
{
    static readonly ProjectDuplicateRequest Usual = new("Mandalorian (copia)", true, true, true, false);

    /// <summary>A project with everything a copy can take: a file of a recognized Mando extracted once, a character's own strictness, a
    /// «No es de la lista», settings of its own, a category off, a cover, a rejected clip and an edited one.</summary>
    static (Setup S, Guid Mando) Full()
    {
        var s = new Setup();
        s.English();
        var (_, mando) = s.MandoWithReferences("ep1", ExtractionTests.MandoLines());
        s.Engine.SetVoiceStrictness(s.Project, mando, new VoiceStrictnessRequest(0.35, 0.05));
        var other = ProjectStore.ReadVoices(s.W.ProjectFolder).Phrases.First(p => p.Text.StartsWith("The weather", StringComparison.Ordinal));
        s.Engine.SetPhraseLabel(s.Project, other.Id, new PhraseLabelRequest(PhraseLabelKind.Other, null, null));
        s.Engine.SetProjectAudio(s.Project, true);
        s.Engine.SetProjectLevel(s.Project, false);
        s.Engine.SetProjectComposition(s.Project, false);
        s.Engine.SetCategoryEnabled(s.Project, s.Engine.GetProjectCategories(s.Project).Categories.Last().Category.Id, false);
        s.Engine.SetProjectCoverAsync(s.Project, new MemoryStream(CoverTests.Png(16, 16))).GetAwaiter().GetResult();
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        var clips = s.Engine.GetClips(s.Project).Clips;
        s.Engine.RejectClip(s.Project, clips.First(c => c.Text.StartsWith("Thanks", StringComparison.Ordinal)).Id);
        return (s, mando);
    }

    static string Folder(Setup s, ProjectDto project) => s.Engine.GetProject(project.Id).FolderPath;
    static string[] Files(string folder, string sub, string pattern = "*") =>
        Directory.Exists(Path.Combine(folder, sub)) ? [.. Directory.EnumerateFiles(Path.Combine(folder, sub), pattern, SearchOption.AllDirectories).Order(StringComparer.Ordinal)] : [];
    static string[] Aside(Setup s) => [.. Directory.EnumerateDirectories(s.W.Library).Where(d => Path.GetFileName(d).Contains(".copying-", StringComparison.Ordinal))];
    static List<HostEventDto> Progress(Setup s)
    {
        lock (s.W.Events) return [.. s.W.Events.Where(e => e.Kind == HostEventKinds.ProjectDuplicateProgress)];
    }

    static long Rows(string folder, string table)
    {
        using var connection = ProjectStore.OpenForTests(folder);
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table};";
        return Convert.ToInt64(command.ExecuteScalar());
    }

    /// <summary>Runs <paramref name="change"/> when the first file is about to be copied; the others wait for it.</summary>
    static Action<string> AtTheFirstFile(Action change)
    {
        var first = 0;
        var done = new ManualResetEventSlim();
        return _ =>
        {
            if (Interlocked.Exchange(ref first, 1) == 1) { done.Wait(TimeSpan.FromSeconds(20)); return; }
            try { change(); }
            finally { done.Set(); }
        };
    }

    public static void Register(TestRunner t)
    {
        t.Add("duplicate (M5): the sources, settings and voices go, ready and without preparing anything again; the clips stay", () =>
        {
            var (s, mando) = Full();
            using var owned = s;
            var info = s.Engine.GetDuplicateInfo(s.Project);
            Assert.True(info is { Name: "Mandalorian", Sources: 1, Folders: 0, Files: 1, Voices: 1, References: 6 } && info.DurationMs == 600_000 && info.Clips > 0
                && info.ClipBytes > 0 && info.DataBytes > 0 && info.AudioBytes > 0 && info.Template?.Name is { Length: > 0 }, $"what each part holds: {info}");
            var before = s.Engine.GetProject(s.Project);
            var original = s.W.ProjectFolder;
            ProjectStore.WriteSetting(original, "extraction_rate_ms", "60000 900000");
            var (copies, transcriptions) = (s.W.Media.Copies, s.W.Preparer.Transcriptions);

            var copy = s.Engine.DuplicateProject(s.Project, Usual);
            Assert.True(copy.Id != s.Project && copy.Name == "Mandalorian (copia)" && copy.OpenedUtc is null && copy.SourceCount == 1 && copy.VoiceCount == 1 && copy.ClipCount == 0,
                $"a project of its own: {copy}");
            Assert.True(s.Engine.ListProjects().Count(p => p.ProblemCode is null) == 2 && Aside(s).Length == 0, "both listed, nothing left aside");
            var folder = Folder(s, copy);

            // The settings.
            var (a, b) = (s.Engine.GetProjectCategories(s.Project), s.Engine.GetProjectCategories(copy.Id));
            Assert.True(b.NoiseReductionOverride == true && b.LevelVolumeOverride == false && b.CompositionOverride == false, "the project's own settings");
            Assert.True(b.Template!.TemplateId == a.Template!.TemplateId && b.Categories.Select(c => (c.Category.Id, c.Enabled)).SequenceEqual(a.Categories.Select(c => (c.Category.Id, c.Enabled)))
                && b.Categories.Any(c => !c.Enabled), "its template with the same categories on");
            Assert.True(s.Engine.GetProjectCover(copy.Id).AsSpan().SequenceEqual(s.Engine.GetProjectCover(s.Project)), "its cover");

            // The sources and the voices, once open: nothing is copied or transcribed again.
            s.Engine.OpenProject(copy.Id);
            Thread.Sleep(300);
            var item = s.Engine.GetSources(copy.Id).Sources.Single().Items.Single();
            Assert.True(item.State == SourceItemState.Ready && item.Preparation == PreparationState.Prepared, $"ready and prepared: {item.State} {item.Preparation}");
            Assert.True(s.W.Media.Copies == copies && s.W.Preparer.Transcriptions == transcriptions, "nothing is prepared again");
            var voice = s.Engine.GetVoice(copy.Id, mando);
            Assert.True(voice.Voice is { Name: "Mando", References: 6, State: VoiceState.Recognized } && !voice.Voice.Strictness.Automatic && voice.References.Count == 6, $"the character: {voice.Voice}");
            Assert.True(ProjectStore.ReadVoices(folder).Labels.Count(l => l.Kind == PhraseLabelKind.Other) == 1, "«No es de la lista» too");
            Assert.Equal("60000 900000", ProjectStore.ReadSetting(folder, "extraction_rate_ms"), "how fast this PC extracts these files");
            var heard = s.Engine.PhraseVoices(copy.Id);
            Assert.True(heard.Count > 0 && s.Engine.PhraseVoices(s.Project).All(p => heard[p.Key] == p.Value), "every phrase recognized as in the original");

            // The clips stay, and nothing starts by itself.
            var extraction = s.Engine.GetExtraction(copy.Id);
            Assert.True(extraction.Run == ExtractionRun.Stopped && extraction.Extracted == 0 && extraction.Items.All(i => i.ModelResponses == 0) && extraction.CanStart,
                $"waiting for its own «Extraer»: {extraction.Run} {extraction.Extracted}");
            Assert.True(Files(folder, "clips").Length == 0 && Rows(folder, "clips") == 0 && Rows(folder, "clip_edits") == 0, "no clips");
            Assert.True(s.Engine.GetProject(s.Project).ClipCount == before.ClipCount, "the original keeps its clips");
            s.Engine.StartExtraction(copy.Id);
            s.WaitUntil(() => s.Engine.GetExtraction(copy.Id).Extracted == 1, "the copy's own extraction");
            Assert.True(s.Engine.GetClips(copy.Id).Clips.Count > 0, "its own clips");
        });

        t.Add("duplicate (M5): both projects share the audio on disk, and deleting either leaves the other's", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            var info = s.Engine.GetDuplicateInfo(s.Project);
            var first = s.Engine.DuplicateProject(s.Project, Usual);
            var second = s.Engine.DuplicateProject(s.Project, Usual with { Name = "Otra" });
            var flac = Files(s.W.ProjectFolder, "sources", "*.flac").Single();
            var shared = Files(Folder(s, first), "sources", "*.flac").Single();
            Assert.True(info.AudioShared && ModelStore.LinkCount(flac) == 3 && ModelStore.LinkCount(shared) == 3, "one file on disk with three names");
            // The peaks beside it are written in place, so each project has its own.
            Assert.True(Files(Folder(s, first), "sources", "*.peaks").Single() is var peaks && ModelStore.LinkCount(peaks) == 1, "its own peaks");
            var bytes = File.ReadAllBytes(flac);
            s.Engine.DeleteProject(first.Id, permanent: true);
            Assert.True(File.ReadAllBytes(flac).AsSpan().SequenceEqual(bytes) && ModelStore.LinkCount(flac) == 2, "the original keeps its audio");
            s.Engine.DeleteProject(s.Project, permanent: true);
            Assert.True(File.ReadAllBytes(Files(Folder(s, second), "sources", "*.flac").Single()).AsSpan().SequenceEqual(bytes), "the copy too, without the original");
            s.Engine.OpenProject(second.Id);
            Assert.Equal(PreparationState.Prepared, s.Engine.GetSources(second.Id).Sources.Single().Items.Single().Preparation, "still prepared");
        });

        t.Add("duplicate (M5): with the clips, the review and its undo go too, on masters of their own; exports never go", () =>
        {
            var (s, mando) = Full();
            using var owned = s;
            s.Engine.StartExport(s.Project, new ExportRequest("wav-48", null));
            s.WaitUntil(() => s.Engine.GetExportState(s.Project).Run is { Outcome: not ExportOutcome.Running }, "an export");
            Assert.True(Rows(s.W.ProjectFolder, "exports") == 1 && Rows(s.W.ProjectFolder, "export_files") > 0, "the original has exported");
            var copy = s.Engine.DuplicateProject(s.Project, Usual with { Clips = true });
            var folder = Folder(s, copy);
            var (a, b) = (s.Engine.GetClips(s.Project), s.Engine.GetClips(copy.Id));
            Assert.True(b.Clips.Count == a.Clips.Count && b.Clips.Select(c => (c.Id, c.Text, c.State, c.Reviewed)).Order().SequenceEqual(a.Clips.Select(c => (c.Id, c.Text, c.State, c.Reviewed)).Order()),
                "the same Library");
            var masters = Files(folder, "clips");
            Assert.True(masters.Length == Files(s.W.ProjectFolder, "clips").Length && masters.All(m => ModelStore.LinkCount(m) == 1), "masters of its own");
            Assert.True(Rows(folder, "exports") == 0 && Rows(folder, "export_files") == 0 && Rows(folder, "export_numbers") == 0
                && s.Engine.GetExportState(copy.Id) is { Run: null, LastProfileId: null }, "nothing of the exports");
            Assert.True(s.Engine.GetExtraction(copy.Id) is { Extracted: 1, Run: ExtractionRun.Running }, "its files count as extracted");

            // A decision undone in the copy changes only the copy.
            var rejected = b.Clips.First(c => c.Text.StartsWith("Thanks", StringComparison.Ordinal));
            Assert.True(rejected.State == ClipState.Rejected && rejected.UndoSteps > 0, "the rejection and its undo");
            s.Engine.UndoClip(copy.Id, rejected.Id);
            Assert.True(s.Engine.GetClips(copy.Id).Clips.Single(c => c.Id == rejected.Id).State != ClipState.Rejected, "undone in the copy");
            Assert.True(s.Engine.GetClips(s.Project).Clips.Single(c => c.Id == rejected.Id).State == ClipState.Rejected, "still rejected in the original");
            Assert.True(s.Engine.GetVoice(copy.Id, mando).Voice.References == 6, "with its voices");
        });

        t.Add("duplicate (M5): clips whose translation failed in the original are translated in the copy, in the same session", () =>
        {
            using var s = new Setup();
            s.Classifier.FailTranslation = true;
            s.English();
            s.MandoFile("ep1", ExtractionTests.MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            // With its file and once more after it: nothing is asked again in the original until Clipper starts again.
            s.WaitUntil(() => s.Classifier.Translations >= 2, "the translations tried");
            var copy = s.Engine.DuplicateProject(s.Project, Usual with { Clips = true });
            s.Classifier.FailTranslation = false;
            s.Engine.OpenProject(copy.Id);
            s.WaitUntil(() => s.Engine.GetClips(copy.Id).Clips.Any(c => c.Translation is { Length: > 0 }), "the copy's own translations");
            Assert.True(s.Engine.GetClips(s.Project).Clips.All(c => c.Translation is null), "the original's stay as they were");
        });

        t.Add("duplicate (M5): without the settings, the template chosen with everything on; without the voices, no character; only the settings, an empty project", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            var other = s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("Otra plantilla", true, false, true, false, "squire-boy"));
            var categories = s.Engine.GetProjectCategories(other.Id);
            Assert.True(categories.Template?.TemplateId == "squire-boy" && categories.Categories.All(c => c.Enabled) && categories.NoiseReductionOverride is null
                && categories.LevelVolumeOverride is null && categories.CompositionOverride is null && other.Cover is null, "the general settings and the template chosen");
            Assert.True(other.SourceCount == 1 && other.VoiceCount == 1, "with its sources and voices");

            var silent = s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("Sin voces", true, true, false, false));
            var folder = Folder(s, silent);
            Assert.True(silent.VoiceCount == 0 && Rows(folder, "phrase_labels") == 0 && Rows(folder, "phrases") == Rows(s.W.ProjectFolder, "phrases"), "every phrase, nobody's");
            s.Engine.OpenProject(silent.Id);
            Assert.True(s.Engine.GetVoices(silent.Id).Voices.Count == 0, "the voices are said again");

            var empty = s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("Solo ajustes", false, true, false, false));
            Assert.True(empty is { SourceCount: 0, VoiceCount: 0, ClipCount: 0, Cover: not null } && empty.SizeBytes < 1024 * 1024 && Files(Folder(s, empty), "sources").Length == 0, $"nothing but settings: {empty}");
            var kept = s.Engine.GetProjectCategories(empty.Id);
            Assert.True(kept.NoiseReductionOverride == true && kept.LevelVolumeOverride == false && kept.CompositionOverride == false && kept.Categories.Any(c => !c.Enabled), "all of them");
        });

        t.Add("duplicate (M5): parts that need others, a taken name and a bad one are refused with nothing left behind", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            Assert.Fails(ErrorCodes.InvalidRequest, () => s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("x", false, true, true, false)));
            Assert.Fails(ErrorCodes.InvalidRequest, () => s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("x", true, false, true, true)));
            Assert.Fails(ErrorCodes.InvalidRequest, () => s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("x", true, true, false, true)));
            Assert.Fails(ErrorCodes.InvalidRequest, () => s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("x", false, false, false, false)));
            Assert.Fails(ErrorCodes.ProjectNameTaken, () => s.Engine.DuplicateProject(s.Project, Usual with { Name = "MANDALORIAN" }));
            Assert.Fails(ErrorCodes.ProjectNameEmpty, () => s.Engine.DuplicateProject(s.Project, Usual with { Name = "  " }));
            Assert.Fails(ErrorCodes.ProjectNotFound, () => s.Engine.DuplicateProject(Guid.NewGuid(), Usual));
            Assert.Fails(ErrorCodes.TemplateNotFound, () => s.Engine.DuplicateProject(s.Project, new ProjectDuplicateRequest("x", true, false, true, false, "none")));
            Assert.True(s.Engine.ListProjects().Count == 1 && Directory.EnumerateFileSystemEntries(s.W.Library).Count() == 1, "only the original in the library");
        });

        t.Add("duplicate (M5): on a drive that cannot share files the audio is copied whole, with its progress; «Cancelar» leaves nothing", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            s.Engine.NeverShareAudio = true;
            Assert.True(!s.Engine.GetDuplicateInfo(s.Project).AudioShared, "the dialog says so");
            var copy = s.Engine.DuplicateProject(s.Project, Usual with { Clips = true });
            Assert.True(Files(Folder(s, copy), "sources", "*.flac").Single() is var flac && ModelStore.LinkCount(flac) == 1, "a file of its own");
            var steps = Progress(s);
            Assert.True(steps.All(e => e.Data["project"] == s.Project.ToString("D")) && steps.Select(e => e.Data["stage"]).Distinct().SequenceEqual(["audio", "clips", "data"]),
                "the audio, the clips and the rest: " + string.Join(" ", steps.Select(e => e.Data["stage"])));
            var last = steps[^1].Data;
            Assert.True(long.Parse(last["totalBytes"]) > 0 && long.Parse(last["doneBytes"]) <= long.Parse(last["totalBytes"]), $"measured in bytes: {last["doneBytes"]} of {last["totalBytes"]}");

            // Cancelled at its first file, from another thread as the dialog does.
            var asked = false;
            s.Engine.BeforeDuplicateFile = AtTheFirstFile(() =>
            {
                Assert.Fails(ErrorCodes.ProjectCopyRunning, () => s.Engine.DuplicateProject(s.Project, Usual with { Name = "A la vez" }));
                s.Engine.CancelDuplicate(Guid.NewGuid());
                s.Engine.CancelDuplicate(s.Project);
                asked = true;
            });
            Assert.Fails(ErrorCodes.ProjectCopyCancelled, () => s.Engine.DuplicateProject(s.Project, Usual with { Name = "Cancelada" }));
            Assert.True(asked && Aside(s).Length == 0 && s.Engine.ListProjects().Count == 2, "nothing of the copy stays");
            s.Engine.BeforeDuplicateFile = null;
            Assert.Equal("Cancelada", s.Engine.DuplicateProject(s.Project, Usual with { Name = "Cancelada" }).Name, "and it can be made after");
        });

        t.Add("duplicate (M5): what changes in the original meanwhile is in the copy as it was at one moment: renamed, reviewed, its files gone or new", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            var published = s.Engine.GetClips(s.Project).Clips.First(c => c.State == ClipState.Published);
            // A master that goes and a file that appears, once the list of files to copy is made.
            s.Engine.BeforeDuplicateFile = AtTheFirstFile(() =>
            {
                s.Engine.RejectClip(s.Project, published.Id);
                File.WriteAllText(Path.Combine(s.W.ProjectFolder, "clips", "stray.wav"), "not named by any row");
                s.Engine.RenameProject(s.Project, "Con otro nombre");
            });
            var copy = s.Engine.DuplicateProject(s.Project, Usual with { Clips = true });
            s.Engine.BeforeDuplicateFile = null;
            Assert.Equal(ClipState.Rejected, s.Engine.GetClips(copy.Id).Clips.Single(c => c.Id == published.Id).State, "the decision made meanwhile");
            string[] Names(string folder) => [.. Files(folder, "clips").Select(f => Path.GetRelativePath(folder, f) + ":" + new FileInfo(f).Length)];
            Assert.True(Names(Folder(s, copy)).SequenceEqual(Names(s.W.ProjectFolder)), "the files of that moment");

            s.Engine.BeforeDuplicateFile = AtTheFirstFile(() => s.Engine.DeleteProject(s.Project, permanent: true));
            var gone = Assert.Fails(ErrorCodes.ProjectNotFound, () => s.Engine.DuplicateProject(s.Project, Usual with { Name = "De uno borrado" }));
            Assert.True(gone is not null && Aside(s).Length == 0 && s.Engine.ListProjects().Count == 1, "a deleted project gives no copy");
        });

        t.Add("duplicate (M5): renamed while its files are copied, the rest is copied from its new folder without holding the Engine", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            s.Engine.NeverShareAudio = true;
            var asked = new List<string>();
            var rename = AtTheFirstFile(() => s.Engine.RenameProject(s.Project, "Con otro nombre"));
            s.Engine.BeforeDuplicateFile = file =>
            {
                lock (asked) asked.Add(file);
                rename(file);
            };
            var copy = s.Engine.DuplicateProject(s.Project, Usual with { Clips = true });
            // Listed and tried once under each name: what is copied inside the Engine's lock is not asked here.
            Assert.True(asked.Count > 3 && asked.GroupBy(f => f).All(f => f.Count() == 2), "every file from the new folder: " + string.Join(" ", asked));
            string[] Names(string folder) => [.. Files(folder, "clips").Concat(Files(folder, "sources")).Select(f => Path.GetRelativePath(folder, f) + ":" + new FileInfo(f).Length)];
            Assert.True(Names(Folder(s, copy)).SequenceEqual(Names(s.W.ProjectFolder)) && copy.Cover is not null, "whole");
        });

        t.Add("duplicate (M5): a master being written meanwhile is copied when that ends, and what is written at the last moment goes too", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            var published = s.Engine.GetClips(s.Project).Clips.First(c => c.State == ClipState.Published);
            var master = Files(s.W.ProjectFolder, "clips")[0];
            FileStream? held = null;
            s.Engine.BeforeDuplicateFile = AtTheFirstFile(() => held = new FileStream(master, FileMode.Open, FileAccess.ReadWrite, FileShare.None));
            s.Engine.BeforeDuplicateEnd = () =>
            {
                s.Engine.RejectClip(s.Project, published.Id);
                _ = Task.Run(() => { Thread.Sleep(200); held!.Dispose(); });
            };
            var copy = s.Engine.DuplicateProject(s.Project, Usual with { Clips = true });
            Assert.Equal(ClipState.Rejected, s.Engine.GetClips(copy.Id).Clips.Single(c => c.Id == published.Id).State, "the decision written after the database was read");
            string[] Names(string folder) => [.. Files(folder, "clips").Select(f => Path.GetRelativePath(folder, f) + ":" + new FileInfo(f).Length)];
            Assert.True(Names(Folder(s, copy)).SequenceEqual(Names(s.W.ProjectFolder)), "every master");
        });

        t.Add("duplicate (M5): a large database is copied a part at a time, starts over when it changes and ends as it is then", () =>
        {
            using var temp = new TempDir();
            var (from, to) = (temp.Sub("from"), temp.Sub("to"));
            Directory.CreateDirectory(from);
            Directory.CreateDirectory(to);
            ProjectStore.Create(from, new ProjectRecord(Guid.NewGuid(), "Grande", DateTimeOffset.UnixEpoch, null, null));
            using (var connection = ProjectStore.OpenForTests(from))
                SqliteStore.Execute(connection, "WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 40) INSERT INTO project_settings SELECT 'big' || i, zeroblob(1000000) FROM n;");
            using (var copy = new DatabaseCopy(from, to))
            {
                Assert.True(copy.Step() && copy.Step() && copy.Fraction is > 0.1 and < 0.9 && copy.Restarts == 0, $"in parts: {copy.Fraction}");
                // The original writes between two steps, without waiting for the copy.
                ProjectStore.WriteSetting(from, "meanwhile", "1");
                Assert.True(copy.Step() && copy.Restarts == 1, "from the beginning again");
                while (copy.Step()) { }
                Assert.True(copy.Restarts == 1 && copy.Fraction < 1, "all but its end");
                ProjectStore.WriteSetting(from, "last", "2");
                copy.Finish();
            }
            Assert.True(ProjectStore.ReadSetting(to, "meanwhile") == "1" && ProjectStore.ReadSetting(to, "last") == "2", "as it is when it ends");
            using (var connection = ProjectStore.OpenForTests(to))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA integrity_check;";
                Assert.Equal("ok", (string)command.ExecuteScalar()!, "a whole database");
            }
        });

        t.Add("duplicate (M5): the original's running work is only the original's, though its copy has the same files", () =>
        {
            using var w = new VoiceTests.World();
            // A folder of one file: only a folder's files are excluded or removed one by one.
            Guid Season(string id)
            {
                w.Preparer.Scripts[id] = [new(5, 7, "Follow me now", "Mando")];
                var folder = Path.Combine(w.Originals, "T" + id);
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, id + ".mkv"), AcquisitionTests.FakeMedia.Content(id, 600_000));
                return w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [folder], null)).Added.Single();
            }
            w.Preparer.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var source = Season("ep1");
            w.WaitFor(x => x.Sources.Single().Items.Single().Preparation == PreparationState.Transcribing, "being transcribed");
            var item = w.Item(source).Id;
            Guid Copy(string name) => w.Engine.DuplicateProject(w.Project, new ProjectDuplicateRequest(name, true, true, true, false)).Id;
            SourceItemDto Of(Guid project) => w.Engine.GetSources(project).Sources.Single().Items.Single();
            var (first, second) = (Copy("Copia"), Copy("Otra"));
            Assert.True(Of(first).Preparation == PreparationState.Queued && Of(first).PreparationPercent is null, $"the copy's waits: {Of(first).Preparation}");
            w.Engine.SetSourceLanguage(first, source, new SourceLanguageRequest("ja", null));
            w.Engine.SetItemsExcluded(first, source, new SourceItemsExcludeRequest([item], true));
            w.Engine.RemoveSource(second, source);
            Assert.Equal(PreparationState.Transcribing, w.Item(source).Preparation, "still being transcribed in the original");
            w.Preparer.Gate.TrySetResult();
            w.Preparer.Gate = null;
            w.WaitPrepared(1);
            Assert.Equal(1, w.Preparer.Transcriptions, "once, never cut");

            // The same while a file is copied.
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Media.Copying = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var next = Season("ep2");
            Assert.True(w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10)), "a file is being copied");
            var copies = w.Media.Copies;
            var third = Copy("Tercera");
            w.Engine.RemoveItems(third, next, new SourceItemsRequest([w.Item(next).Id]));
            w.Media.Gate.TrySetResult();
            w.Media.Gate = null;
            w.WaitPrepared(2);
            Assert.Equal(copies, w.Media.Copies, "copied once, never cut");
        });

        t.Add("duplicate (M5): what an earlier copy could not take away goes with the next one, and a project from an older Clipper is duplicated", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            var left = Path.Combine(s.W.Library, "Mandalorian (copia).copying-0a1b2c3d");
            Directory.CreateDirectory(Path.Combine(left, "sources"));
            File.WriteAllText(Path.Combine(left, "sources", "half.flac"), "half");
            // The S5 schema (version 6), as EditingTests ages it.
            using (var connection = ProjectStore.OpenForTests(s.W.ProjectFolder))
                SqliteStore.Execute(connection, """
                    DROP TABLE deleted_clips; DROP TABLE composed_clips; DROP TABLE extraction_memo; ALTER TABLE sources DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN original_mtime;
                    DROP TABLE export_files; DROP TABLE export_numbers; DROP TABLE exports; DROP TABLE clip_edits; ALTER TABLE clips DROP COLUMN reviewed; ALTER TABLE clips DROP COLUMN category_hash;
                    DROP INDEX phrases_style_missing; ALTER TABLE phrases DROP COLUMN style; ALTER TABLE phrase_labels DROP COLUMN style; ALTER TABLE clips DROP COLUMN model_reason; ALTER TABLE clips DROP COLUMN check_reason; ALTER TABLE voices DROP COLUMN named_on; ALTER TABLE voices DROP COLUMN named_words;
                    DELETE FROM schema_migrations WHERE version >= 7;
                    """);
            var copy = s.Engine.DuplicateProject(s.Project, Usual);
            Assert.True(!Directory.Exists(left) && Aside(s).Length == 0, "nothing of the earlier one");
            Assert.True(copy is { VoiceCount: 1, SourceCount: 1, ClipCount: 0 }, $"with its sources and voices: {copy}");
            using (var connection = ProjectStore.OpenForTests(Folder(s, copy)))
                Assert.Equal(ProjectStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "the copy is today's");
            using (var connection = ProjectStore.OpenForTests(s.W.ProjectFolder))
                Assert.Equal(6, SqliteStore.CurrentVersion(connection), "the original stays as it was");
        });

        t.Add("duplicate (M5): closing Clipper stops a copy and leaves nothing", () =>
        {
            var (s, _) = Full();
            using var owned = s;
            var closing = Task.CompletedTask;
            s.Engine.BeforeDuplicateFile = AtTheFirstFile(() => closing = s.Engine.ShutdownAsync());
            Assert.Fails(ErrorCodes.ProjectCopyCancelled, () => s.Engine.DuplicateProject(s.Project, Usual));
            Assert.True(closing.Wait(TimeSpan.FromSeconds(10)) && Aside(s).Length == 0, "closed, with nothing left");
        });

        t.Add("duplicate (M5): a project at work goes on, and its copy does what was left once it is opened", () =>
        {
            using var w = new AcquisitionTests.LargeWorld(open: true);
            w.Original(Path.Combine("Temporada", "E1.mkv"), "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(w.Originals, "Temporada")], null));
            w.WaitAllReady(1);
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Media.Copying = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            // Dropped in the browser: its original is in the project's own folder until it is copied.
            using var dropped = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(AcquisitionTests.FakeMedia.Content("up1")));
            var upload = w.Engine.ReceiveUploadAsync(w.Project, "soltado.mkv", dropped).GetAwaiter().GetResult();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [upload.Path], null));
            Assert.True(w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10)), "a file is being copied");
            var info = w.Engine.GetDuplicateInfo(w.Project);
            Assert.True(info is { Sources: 2, Folders: 1, Files: 2 }, $"a watched folder and a file: {info}");
            var copy = w.Engine.DuplicateProject(w.Project, new ProjectDuplicateRequest("Copia", true, true, true, false));
            Assert.True(w.Engine.GetSources(copy.Id).Sources.SelectMany(x => x.Items).Count(i => i.State == SourceItemState.Waiting) == 1, "half copied there, waiting here");
            var gate = w.Media.Gate;
            w.Media.Gate = null;
            gate.TrySetResult();
            w.WaitAllReady(2);
            var made = w.Media.Copies;
            w.Engine.OpenProject(copy.Id);
            var until = DateTime.UtcNow.AddSeconds(10);
            while (w.Engine.GetSources(copy.Id).Sources.SelectMany(x => x.Items).Any(i => i.State != SourceItemState.Ready) && DateTime.UtcNow < until) Thread.Sleep(25);
            Assert.True(w.Engine.GetSources(copy.Id).Sources.SelectMany(x => x.Items).All(i => i.State == SourceItemState.Ready) && w.Media.Copies == made + 1, "the copy made the one left, from its own upload");
            // Its watched folder is watched too.
            w.Original(Path.Combine("Temporada", "E2.mkv"), "ep2");
            until = DateTime.UtcNow.AddSeconds(10);
            while (w.Engine.GetSources(copy.Id).Sources.SelectMany(x => x.Items).Count() < 3 && DateTime.UtcNow < until) Thread.Sleep(25);
            Assert.Equal(3, w.Engine.GetSources(copy.Id).Sources.SelectMany(x => x.Items).Count(), "a new episode enters the open copy");
            Assert.Equal(2, w.Engine.GetSources(w.Project).Sources.SelectMany(x => x.Items).Count(), "and the original when it is opened");
        });

        t.Add("duplicate (M5): a copy cut short is not listed and goes at the next start; a paused project's copy stays paused", () =>
        {
            using var w = new AcquisitionTests.LargeWorld(open: true);
            w.Original("ep1.mkv", "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [Path.Combine(w.Originals, "ep1.mkv")], null));
            w.WaitAllReady(1);
            w.Engine.PauseWork(w.Project);
            var copy = w.Engine.DuplicateProject(w.Project, new ProjectDuplicateRequest("Copia", true, true, true, false));
            w.Engine.OpenProject(copy.Id);
            Assert.True(w.Engine.GetExtraction(copy.Id).WorkPaused, "nothing starts by itself");
            // As a Clipper closed in the middle of a copy leaves it.
            var half = Path.Combine(w.Library, "A medias.copying-0a1b2c3d");
            Directory.CreateDirectory(half);
            File.Copy(Path.Combine(copy.FolderPath, ProjectStore.FileName), Path.Combine(half, ProjectStore.FileName));
            Assert.True(w.Engine.ListProjects().All(p => p.ProblemCode is null) && w.Engine.ListProjects().Count == 2, "never listed");
            var engine = w.Engine;
            w.Engine = w.New();
            engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            w.Engine.GetLibrary();
            var until = DateTime.UtcNow.AddSeconds(10);
            while (Directory.Exists(half) && DateTime.UtcNow < until) Thread.Sleep(25);
            Assert.True(!Directory.Exists(half) && w.Engine.ListProjects().Count == 2, "gone at the next start, the projects whole");
        });

        t.Add("duplicate (M5): through the Host, the copy, its long answer, its progress and a cancel", async () =>
        {
            using var temp = new TempDir();
            var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")), Models = new ModelsOptions { ResumeOnStart = false },
            });
            await app.StartAsync();
            try
            {
                using var client = TestHost.Client(app);
                await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
                var project = await client.CreateProjectAsync("Mandalorian", "game-communication");
                var info = await client.DuplicateInfoAsync(project.Id);
                Assert.True(info is { Sources: 0, Files: 0, Voices: 0, Clips: 0 }, $"an empty project: {info}");
                var copy = await client.DuplicateProjectAsync(project.Id, Usual);
                Assert.True(copy.Name == "Mandalorian (copia)" && (await client.ProjectsAsync()).Count == 2, "the typed client");
                await Assert.FailsAsync(ErrorCodes.ProjectNameTaken, () => client.DuplicateProjectAsync(project.Id, Usual));
                await client.CancelDuplicateAsync(project.Id);
                // The web client's long answer: a space at once, then the result or the error in the body.
                using var raw = TestHost.Raw(app);
                using var request = new HttpRequestMessage(HttpMethod.Post, $"api/projects/{project.Id:D}/duplicate")
                {
                    Content = System.Net.Http.Json.JsonContent.Create(Usual with { Name = "Por la web" }, options: Engine.Client.HostClient.Json),
                };
                request.Headers.Add("X-Clipper-Long", "1");
                using var answer = await raw.SendAsync(request);
                var body = await answer.Content.ReadAsStringAsync();
                Assert.True(answer.IsSuccessStatusCode && body.StartsWith(' ') && body.Contains("\"result\"", StringComparison.Ordinal) && body.Contains("Por la web", StringComparison.Ordinal), body);
            }
            finally
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        });
    }
}
