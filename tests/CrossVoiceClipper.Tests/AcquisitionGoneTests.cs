using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>D235 (170 C): a watched folder's files that left it. A scan that listed the folder marks them; an unreachable folder or an
/// empty listing marks nothing. «Mantener y no avisar más» keeps them without a notice; «Excluir del proyecto» stops every use of a
/// file (and its copy again) and is undone by «Incluir de nuevo»; «Quitar del proyecto» removes files with everything they hold and only
/// that; the selection's counts come from one query.</summary>
static partial class AcquisitionTests
{
    static string Season(World w, int files, string name = "Temporada 7")
    {
        var season = Path.Combine(w.Originals, name);
        for (var i = 1; i <= files; i++) w.Original(Path.Combine(name, $"S07E0{i}.mkv"), $"rm{i}");
        w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
        w.WaitAllReady(files);
        return season;
    }

    static SourceDto Folder(ProjectSourcesDto sources) => sources.Sources.Single(s => s.Kind == SourceKind.Folder);
    static SourceItemDto Episode(ProjectSourcesDto sources, string name) => Folder(sources).Items.Single(i => i.Name == name);

    /// <summary>Gives the folder's scans time to run (the watcher's settle is 150 ms in these tests) when nothing should change.</summary>
    static void LetScansRun(World w)
    {
        w.Engine.OpenProject(w.Project);
        Thread.Sleep(700);
    }

    static void RegisterGone(TestRunner t)
    {
        t.Add("sources (D235): a file moved out of a watched folder is marked gone and keeps its copy; back in, the mark goes", () =>
        {
            using var w = new World();
            var season = Season(w, 3);
            var outside = w.Temp.Sub("Fuera");
            Directory.CreateDirectory(outside);
            int changes;
            lock (w.Events) changes = w.Events.Count(e => e.Kind == HostEventKinds.SourcesChanged);
            File.Move(Path.Combine(season, "S07E02.mkv"), Path.Combine(outside, "S07E02.mkv"));
            var gone = w.WaitFor(s => Folder(s).Items.Any(i => i.Gone), "the moved file marked gone");
            Assert.True(Folder(gone).Items.Where(i => i.Gone).Select(i => i.Name).SequenceEqual(["S07E02.mkv"]), "only the moved file");
            Assert.Equal(1, Folder(gone).GoneNotice, "«● 1 ya no está en la carpeta»");
            Assert.True(Folder(gone).Items.All(i => i.State == SourceItemState.Ready && i.AudioPath is not null && File.Exists(i.AudioPath)),
                "its copy stays and is still used: nothing is deleted on its own");
            lock (w.Events) Assert.True(w.Events.Count(e => e.Kind == HostEventKinds.SourcesChanged) > changes, "the clients are told");
            File.Move(Path.Combine(outside, "S07E02.mkv"), Path.Combine(season, "S07E02.mkv"));
            var back = w.WaitFor(s => Folder(s).Items.All(i => !i.Gone), "the mark gone when the file is back");
            Assert.Equal(0, Folder(back).GoneNotice, "no notice");
            Assert.Equal(3, w.Media.Copies, "nothing copied again");
        });

        t.Add("sources (D235): a folder that cannot be reached, or lists nothing, marks no file as gone", () =>
        {
            using var w = new World();
            var season = Season(w, 2);
            // The whole folder goes (a drive unplugged, a share down): its files are not gone, the folder is unreachable.
            Directory.Move(season, season + " (desconectada)");
            LetScansRun(w);
            Assert.True(Folder(w.Sources()).Items.All(i => !i.Gone), "an unreachable folder marks nothing");
            Directory.Move(season + " (desconectada)", season);
            w.WaitFor(s => !Folder(s).OriginUnavailable, "the folder back");
            // A listing with no file at all (a drive coming back can show an empty folder for a moment) marks nothing either.
            var outside = w.Temp.Sub("Fuera");
            Directory.CreateDirectory(outside);
            foreach (var file in Directory.GetFiles(season)) File.Move(file, Path.Combine(outside, Path.GetFileName(file)));
            LetScansRun(w);
            Assert.True(Folder(w.Sources()).Items.All(i => !i.Gone), "an empty listing marks nothing");
            // One file back: the folder lists something, so the other one is gone.
            File.Move(Path.Combine(outside, "S07E01.mkv"), Path.Combine(season, "S07E01.mkv"));
            var one = w.WaitFor(s => Folder(s).Items.Any(i => i.Gone), "the other file marked gone");
            Assert.True(Episode(one, "S07E02.mkv").Gone && !Episode(one, "S07E01.mkv").Gone, "only the file not listed");
        });

        t.Add("sources (D235): «Mantener y no avisar más» keeps the gone files listed without a notice; a file back and gone again tells again", () =>
        {
            using var w = new World();
            var season = Season(w, 3);
            var outside = w.Temp.Sub("Fuera");
            Directory.CreateDirectory(outside);
            foreach (var n in new[] { 2, 3 }) File.Move(Path.Combine(season, $"S07E0{n}.mkv"), Path.Combine(outside, $"S07E0{n}.mkv"));
            var gone = w.WaitFor(s => Folder(s).GoneNotice == 2, "two gone");
            var source = Folder(gone);
            var ids = source.Items.Select(i => i.Id).ToList();
            var kept = Folder(w.Engine.KeepGoneItems(w.Project, source.Id, new SourceItemsRequest(ids)));
            Assert.Equal(0, kept.GoneNotice, "no notice any more");
            Assert.True(kept.Items.Count(i => i.Gone && i.GoneKept) == 2 && kept.Items.Single(i => !i.Gone).GoneKept == false,
                "still listed as gone, kept; the file in the folder had nothing to keep");
            Assert.True(kept.Items.All(i => i.State == SourceItemState.Ready && !i.Excluded), "kept as they were");
            File.Move(Path.Combine(outside, "S07E03.mkv"), Path.Combine(season, "S07E03.mkv"));
            w.WaitFor(s => !Episode(s, "S07E03.mkv").Gone, "back");
            File.Move(Path.Combine(season, "S07E03.mkv"), Path.Combine(outside, "S07E03.mkv"));
            var again = w.WaitFor(s => Folder(s).GoneNotice == 1, "gone again, told again");
            Assert.True(Episode(again, "S07E02.mkv").GoneKept && !Episode(again, "S07E03.mkv").GoneKept, "the choice is for the time it left");
            Assert.Fails(ErrorCodes.SourceNotFound, () => w.Engine.KeepGoneItems(w.Project, source.Id, new SourceItemsRequest([Guid.NewGuid()])));
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.KeepGoneItems(w.Project, source.Id, new SourceItemsRequest([])));
        });

        t.Add("sources (D235): an excluded file is not copied, nor copied again when it comes back; «Incluir de nuevo» undoes it", () =>
        {
            using var w = new World();
            var season = Path.Combine(w.Originals, "Temporada 7");
            for (var i = 1; i <= 2; i++) w.Original(Path.Combine("Temporada 7", $"S07E0{i}.mkv"), $"rm{i}");
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var source = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null)).Added.Single();
            Assert.True(w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10)), "the first file is being copied");
            var second = Episode(w.Sources(), "S07E02.mkv");
            var excluded = Folder(w.Engine.SetItemsExcluded(w.Project, source, new SourceItemsExcludeRequest([second.Id], true)));
            Assert.True(excluded.Items.Single(i => i.Id == second.Id).Excluded, "listed as excluded");
            w.Media.Gate.SetResult();
            w.WaitFor(s => Episode(s, "S07E01.mkv").State == SourceItemState.Ready, "the first file copied");
            LetScansRun(w);
            Assert.True(Episode(w.Sources(), "S07E02.mkv") is { State: SourceItemState.Waiting, AudioPath: null }, "the excluded file is never copied");
            Assert.Equal(1, w.Media.Copies, "one copy");
            w.Engine.SetItemsExcluded(w.Project, source, new SourceItemsExcludeRequest([second.Id], false));
            w.WaitAllReady(2);
            Assert.Equal(2, w.Media.Copies, "included again, it is copied");

            // Excluded once copied: leaving and coming back to the folder, or a copy under another name, copies nothing again.
            w.Engine.SetItemsExcluded(w.Project, source, new SourceItemsExcludeRequest([second.Id], true));
            var outside = w.Temp.Sub("Fuera");
            Directory.CreateDirectory(outside);
            File.Move(Path.Combine(season, "S07E02.mkv"), Path.Combine(outside, "S07E02.mkv"));
            var gone = w.WaitFor(s => Episode(s, "S07E02.mkv").Gone, "the excluded file gone");
            Assert.Equal(0, Folder(gone).GoneNotice, "an excluded file is no notice");
            File.Move(Path.Combine(outside, "S07E02.mkv"), Path.Combine(season, "S07E02.mkv"));
            w.WaitFor(s => !Episode(s, "S07E02.mkv").Gone, "back in the folder");
            File.Copy(Path.Combine(season, "S07E02.mkv"), Path.Combine(season, "S07E02 copia.mkv"));
            LetScansRun(w);
            w.WaitFor(s => Folder(s).Items.Count == 2, "the copy hidden as a duplicate");
            var after = Folder(w.Sources());
            Assert.True(after.Items.Count == 2 && after.Items.Single(i => i.Id == second.Id).Excluded, "the excluded row stays, still excluded");
            Assert.Equal(2, w.Media.Copies, "nothing copied again");
        });

        t.Add("sources (D235): excluding a prepared, extracted file takes it out of recognition, extraction and the inventory, and keeps its phrases and clips", () =>
        {
            using var s = new ExtractionTests.Setup();
            var (source, ep1, ep2, mando) = MandoSeason(s);
            var folder = s.W.ProjectFolder;
            var clipsBefore = s.Engine.GetClips(s.Project).Clips.Where(c => c.ItemId == ep2).Select(c => c.Id).Order().ToList();
            var phrasesBefore = ProjectStore.ReadVoices(folder).Phrases.Count(p => p.ItemId == ep2);
            var inventoryBefore = s.Engine.GetInventory(s.Project, mando);
            Assert.True(clipsBefore.Count > 0 && phrasesBefore > 0 && (inventoryBefore.Phrases ?? []).Count > 0, "the file is used everywhere first");
            // Both files say the same lines, so a run's best take may be either file's: with ep1 left out, the runs come from ep2.
            s.Engine.SetItemsExcluded(s.Project, source, new SourceItemsExcludeRequest([ep1], true));
            Assert.True((s.Engine.GetInventory(s.Project, mando).Phrases ?? []).Any(p => p.ItemId == ep2), "its phrases are pieces of the inventory");
            s.Engine.SetItemsExcluded(s.Project, source, new SourceItemsExcludeRequest([ep1], false));
            var dto = s.Engine.SetItemsExcluded(s.Project, source, new SourceItemsExcludeRequest([ep2], true));
            Assert.True(Folder(dto).Items.Single(i => i.Id == ep2) is { Excluded: true, Preparation: PreparationState.NotReady, Voices: null }, "listed as excluded, without preparation");
            Assert.Equal(1, s.Engine.GetVoices(s.Project, 24, null).ItemsPrepared, "recognition counts the other file only");
            Assert.True(s.Engine.GetExtraction(s.Project).Items.All(i => i.ItemId != ep2), "not in the extraction");
            Assert.True((s.Engine.GetInventory(s.Project, mando).Phrases ?? []).All(p => p.ItemId != ep2), "its phrases are no pieces");
            Assert.True(s.Engine.GetClips(s.Project).Clips.Where(c => c.ItemId == ep2).Select(c => c.Id).Order().SequenceEqual(clipsBefore), "its clips are kept");
            Assert.Equal(phrasesBefore, ProjectStore.ReadVoices(folder).Phrases.Count(p => p.ItemId == ep2), "its phrases are kept");
            var back = s.Engine.SetItemsExcluded(s.Project, source, new SourceItemsExcludeRequest([ep2], false));
            Assert.True(!Folder(back).Items.Single(i => i.Id == ep2).Excluded, "included again");
            Assert.Equal(2, s.Engine.GetVoices(s.Project, 24, null).ItemsPrepared, "and recognized again, from its kept preparation");
            Assert.True(s.Engine.GetExtraction(s.Project).Items.Any(i => i.ItemId == ep2), "back in the extraction");
            Assert.True(ep1 != ep2, "two files");
        });

        t.Add("sources (D235): «Quitar del proyecto» removes the files with their phrases, clips and composed lines, and nothing else", () =>
        {
            using var s = new ExtractionTests.Setup();
            var (source, ep1, ep2, mando) = MandoSeason(s);
            var folder = s.W.ProjectFolder;
            // A reference in each file, and three composed lines: one of ep2's pieces, one of ep1's, one of both.
            var phrases = ProjectStore.ReadVoices(folder).Phrases;
            var p1 = phrases.First(p => p.ItemId == ep1);
            var p2 = phrases.First(p => p.ItemId == ep2);
            s.Engine.SetPhraseLabel(s.Project, p1.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
            s.Engine.SetPhraseLabel(s.Project, p2.Id, new PhraseLabelRequest(PhraseLabelKind.Voice, mando, null));
            ComposedPieceRecord Piece(PhraseRecord p) => new(p.ItemId, p.StartMs, p.EndMs, p.Text, p.Text.ToLowerInvariant(), p.Id, p.Text, "S07E0x.mkv", "Temporada 7", "");
            var composedFolder = Path.Combine(folder, "composed");
            Directory.CreateDirectory(composedFolder);
            ComposedRecord Line(string id, params PhraseRecord[] pieces)
            {
                File.WriteAllText(Path.Combine(composedFolder, id + ".wav"), "RIFF");
                return new ComposedRecord(id, mando, null, string.Join(" ", pieces.Select(p => p.Text)), id, null, null, ClipState.Published, ComposedOrigin.Typed, "",
                    false, "composed/" + id + ".wav", "sha", 2000, pieces.Select(Piece).ToList(), true, DateTimeOffset.UtcNow);
            }
            ProjectStore.SaveComposed(folder, Line("k0000000000000000001", p2));
            ProjectStore.SaveComposed(folder, Line("k0000000000000000002", p1));
            ProjectStore.SaveComposed(folder, Line("k0000000000000000003", p1, p2));
            var clips = ProjectStore.ReadClips(folder);
            var ep1Clips = clips.Where(c => c.ItemId == ep1).Select(c => c.Id).Order().ToList();
            var ep2Clips = clips.Count(c => c.ItemId == ep2);
            var ep2Published = clips.Count(c => c.ItemId == ep2 && c.State == ClipState.Published);
            var ep2Phrases = phrases.Count(p => p.ItemId == ep2);
            var ep1Phrases = phrases.Count(p => p.ItemId == ep1);

            // The bar's and the dialog's counts, from one query.
            var impact = s.Engine.GetItemsImpact(s.Project, source, new SourceItemsRequest([ep2]));
            Assert.True(impact == new SourceItemsImpactDto(1, ep2Phrases, ep2Clips, ep2Published, 2, 1), $"ep2's counts: {impact}");
            var both = s.Engine.GetItemsImpact(s.Project, source, new SourceItemsRequest([ep1, ep2]));
            Assert.True(both.Items == 2 && both.Phrases == ep1Phrases + ep2Phrases && both.Composed == 3 && both.Samples == 2, "a line of both files counts once, and the voice samples of each");

            var copy = Folder(s.W.Sources()).Items.Single(i => i.Id == ep2).AudioPath!;
            var recycled = s.W.Bin.Recycled.Count;
            int[] before;
            lock (s.W.Events) before = [.. new[] { HostEventKinds.SourcesChanged, HostEventKinds.VoicesChanged, HostEventKinds.ClipsChanged }.Select(k => s.W.Events.Count(e => e.Kind == k))];
            var after = s.Engine.RemoveItems(s.Project, source, new SourceItemsRequest([ep2]));
            Assert.True(Folder(after).Items.Select(i => i.Id).SequenceEqual([ep1]), "the other file stays");
            using (var connection = ProjectStore.OpenForTests(folder))
                foreach (var table in new[] { "source_items WHERE id", "preparations WHERE item_id", "phrases WHERE item_id", "phrase_labels WHERE item_id",
                             "source_answers WHERE item_id", "clips WHERE item_id", "extractions WHERE item_id", "item_flags WHERE item_id" })
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = $"SELECT COUNT(*) FROM {table} = $id;";
                    command.Parameters.AddWithValue("$id", ep2.ToString("D"));
                    Assert.Equal(0L, (long)command.ExecuteScalar()!, $"nothing of the removed file left in {table.Split(' ')[0]}");
                }
            var voices = ProjectStore.ReadVoices(folder);
            Assert.True(voices.Labels.Any(l => l.PhraseId == p1.Id && l.VoiceId == mando), "the other file's reference stays");
            Assert.Equal(ep1Phrases, voices.Phrases.Count(p => p.ItemId == ep1), "the other file's phrases stay");
            Assert.True(ProjectStore.ReadClips(folder).Select(c => c.Id).Order().SequenceEqual(ep1Clips), "the other file's clips stay, the removed file's go (published too)");
            Assert.True(ProjectStore.ReadComposed(folder).Select(c => c.Id).SequenceEqual(["k0000000000000000002"]), "the composed lines using its pieces go");
            Assert.True(!File.Exists(Path.Combine(composedFolder, "k0000000000000000001.wav")) && !File.Exists(Path.Combine(composedFolder, "k0000000000000000003.wav"))
                && File.Exists(Path.Combine(composedFolder, "k0000000000000000002.wav")), "and their masters");
            Assert.True(!File.Exists(copy) && !File.Exists(Path.ChangeExtension(copy, ".peaks")), "its audio copy left the project");
            Assert.Equal(recycled + 1, s.W.Bin.Recycled.Count, "to the Recycle Bin");
            lock (s.W.Events)
            {
                var now = new[] { HostEventKinds.SourcesChanged, HostEventKinds.VoicesChanged, HostEventKinds.ClipsChanged }.Select(k => s.W.Events.Count(e => e.Kind == k)).ToList();
                Assert.True(now.Zip(before).All(p => p.First > p.Second), "sources, voices and clips told");
            }
            Assert.Equal(1, s.Engine.GetVoices(s.Project, 24, null).ItemsPrepared, "recognition built again without it");
            Assert.True(s.Engine.GetExtraction(s.Project).Items.Select(i => i.ItemId).SequenceEqual([ep1]), "the extraction lists the other file");
            Assert.Fails(ErrorCodes.SourceNotFound, () => s.Engine.RemoveItems(s.Project, source, new SourceItemsRequest([ep2])));
        });

        t.Add("sources (D299): a file removed from a watched folder that still has it stays out; one that leaves the folder and comes back is new", () =>
        {
            using var w = new World();
            var season = Season(w, 3);
            var source = Folder(w.Sources()).Id;
            w.Engine.RemoveItems(w.Project, source, new SourceItemsRequest([Episode(w.Sources(), "S07E02.mkv").Id]));
            LetScansRun(w);
            Assert.True(Folder(w.Sources()).Items.Select(i => i.Name).SequenceEqual(["S07E01.mkv", "S07E03.mkv"]), "not added again by the folder's scan");
            Assert.Equal(3, w.Media.Copies, "nothing copied again");
            // The scan still takes the folder's new files, and a restart remembers.
            w.Original(Path.Combine("Temporada 7", "S07E04.mkv"), "rm4");
            w.WaitFor(s => Folder(s).Items.Count == 3 && Folder(s).Items.All(i => i.State == SourceItemState.Ready), "the new file added");
            Assert.True(Folder(w.Sources()).Items.All(i => i.Name != "S07E02.mkv"), "the removed one is still out");
            // Out of the folder and back: as any file that appears in it.
            var outside = w.Temp.Sub("Fuera");
            Directory.CreateDirectory(outside);
            File.Move(Path.Combine(season, "S07E02.mkv"), Path.Combine(outside, "S07E02.mkv"));
            LetScansRun(w);
            File.Move(Path.Combine(outside, "S07E02.mkv"), Path.Combine(season, "S07E02.mkv"));
            w.WaitFor(s => Folder(s).Items.Any(i => i.Name == "S07E02.mkv"), "back in the folder, it comes in again");
        });

        t.Add("sources (D235): the actions take only files of a folder source, through the Host too", async () =>
        {
            using var w = new World();
            Season(w, 1);
            var file = w.Original("Película.mkv", "film");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [file], null));
            var sources = w.WaitAllReady(2);
            var single = sources.Sources.Single(s => s.Kind == SourceKind.File);
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.RemoveItems(w.Project, single.Id, new SourceItemsRequest([single.Items[0].Id])));
            Assert.Equal(new SourceItemsImpactDto(1, 0, 0, 0, 0, 0), w.Engine.GetItemsImpact(w.Project, single.Id, new SourceItemsRequest([single.Items[0].Id])), "D299: a source of any kind says what it holds");
            var folder = Folder(sources);
            Assert.Fails(ErrorCodes.SourceNotFound, () => w.Engine.SetItemsExcluded(w.Project, folder.Id, new SourceItemsExcludeRequest([single.Items[0].Id], true)));
            await using var app = TestHost.Build(new CrossVoiceClipper.Engine.Application.EngineOptions
            {
                DataDirectory = w.Temp.Sub("host"), RecycleBin = w.Bin, Models = new CrossVoiceClipper.Engine.Application.ModelsOptions { ResumeOnStart = false },
                Sources = new CrossVoiceClipper.Engine.Application.SourcesOptions { Media = new FakeMedia(), Language = new FakeLanguage(), Links = new FakeLinks() },
            });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            var engine = (CrossVoiceClipper.Engine.Application.ClipperEngine)app.Services.GetService(typeof(CrossVoiceClipper.Engine.Application.ClipperEngine))!;
            engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, w.Temp.Sub("host-library")));
            var project = engine.CreateProject("Host", "game-communication").Id;
            var season = Path.Combine(w.Originals, "Host");
            Directory.CreateDirectory(season);
            File.WriteAllText(Path.Combine(season, "E1.mkv"), FakeMedia.Content("h1"));
            var added = engine.AddSources(project, new SourceAddRequest(SourceKind.Folder, [season], null));
            var source = added.Sources.Sources.Single();
            var ids = source.Items.Select(i => i.Id).ToList();
            var impact = await client.ItemsImpactAsync(project, source.Id, new SourceItemsRequest(ids));
            Assert.True(impact == new SourceItemsImpactDto(1, 0, 0, 0, 0, 0), "counts over HTTP");
            var excluded = await client.SetItemsExcludedAsync(project, source.Id, new SourceItemsExcludeRequest(ids, true));
            Assert.True(excluded.Sources.Single().Items.Single().Excluded, "excluded over HTTP");
            var kept = await client.KeepGoneItemsAsync(project, source.Id, new SourceItemsRequest(ids));
            Assert.True(kept.Sources.Single().Items.Single() is { Excluded: true, GoneKept: false }, "nothing gone to keep");
            var removed = await client.RemoveItemsAsync(project, source.Id, new SourceItemsRequest(ids));
            Assert.Equal(0, removed.Sources.Single().Items.Count, "removed over HTTP");
            await Assert.FailsAsync(ErrorCodes.InvalidRequest, () => client.RemoveItemsAsync(project, source.Id, new SourceItemsRequest([])));
            await app.StopAsync();
        });
    }

    /// <summary>A folder of two files of Mando's lines, prepared, answered as Mando's and extracted, with peaks quiet between its lines
    /// so whole lines can be pieces.</summary>
    static (Guid Source, Guid Ep1, Guid Ep2, Guid Mando) MandoSeason(ExtractionTests.Setup s)
    {
        s.English();
        var season = Path.Combine(s.W.Originals, "Temporada 7");
        Directory.CreateDirectory(season);
        var lines = ExtractionTests.MandoLines();
        foreach (var n in new[] { 1, 2 })
        {
            s.W.Preparer.Scripts["rm" + n] = lines;
            File.WriteAllText(Path.Combine(season, $"S07E0{n}.mkv"), FakeMedia.Content("rm" + n));
        }
        var source = s.Engine.AddSources(s.Project, new SourceAddRequest(SourceKind.Folder, [season], null)).Added.Single();
        s.W.WaitPrepared(2);
        var peaks = new byte[60_000];
        foreach (var line in lines)
            for (var f = (int)(line.Start * 100) + 10; f < (int)(line.End * 100) - 10; f++) peaks[f] = 200;
        foreach (var file in Directory.GetFiles(Path.Combine(s.W.ProjectFolder, "sources"), "*.peaks")) File.WriteAllBytes(file, peaks);
        var items = s.W.Sources().Sources.Single().Items;
        var mando = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Mando")).Id;
        foreach (var item in items) s.Engine.AnswerSource(s.Project, item.Id, new SourceAnswerRequest(mando, null));
        s.Engine.StartExtraction(s.Project);
        s.WaitDone(2);
        return (source, items[0].Id, items[1].Id, mando);
    }
}
