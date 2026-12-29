using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Export;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Readers;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S8: exports (D17, D26, D29, D30, D45–D48, D116–D121) with S5's fakes and a fake encoder: file names, the
/// built-in and user profiles, the export folder, an audio folder with its catalog, synchronizing it again (D118), a
/// .cvo as Overlay reads it (the S8 contract check), and cancelling.</summary>
static class ExportTests
{
    /// <summary>An encoder that copies each master to its output, so tests need no FFmpeg; it can wait on a gate.</summary>
    internal sealed class FakeEncoder : IExportEncoder
    {
        public bool Ready { get; set; } = true;
        public TaskCompletionSource? Gate { get; set; }
        /// <summary>L3.6: how many files are encoded before the gate holds (0: before the first), so a held export has progress.</summary>
        public int GateAfterFiles { get; set; }
        public Exception? Throw { get; set; }
        public List<string> Specs { get; } = [];
        /// <summary>D251: the gain of every job, in the order they came.</summary>
        public List<double> Gains { get; } = [];
        public int Encoded;

        public async Task EncodeAsync(IReadOnlyList<EncodeJob> jobs, EncodeSpec spec, Action<int>? done, CancellationToken cancellation)
        {
            lock (Specs) Specs.Add(spec.Key);
            lock (Gains) Gains.AddRange(jobs.Select(j => j.GainDb));
            if (Throw is { } failure) throw failure;
            if (Gate is { } gate && GateAfterFiles == 0) await gate.Task.WaitAsync(cancellation);
            for (var i = 0; i < jobs.Count; i++)
            {
                if (i > 0 && i == GateAfterFiles && Gate is { } later) await later.Task.WaitAsync(cancellation);
                cancellation.ThrowIfCancellationRequested();
                // D316: a clip evened out is read from the file written for it, which goes away as FFmpeg's encoder does it.
                var input = jobs[i].Evened?.Invoke() ?? jobs[i].Input;
                var bytes = await File.ReadAllBytesAsync(input, cancellation);
                if (input != jobs[i].Input) File.Delete(input);
                await File.WriteAllBytesAsync(jobs[i].Output, [.. Encoding.ASCII.GetBytes(spec.Format + ":"), .. bytes], cancellation);
                Interlocked.Increment(ref Encoded);
                done?.Invoke(i + 1);
            }
        }
    }

    /// <summary>A Mando file extracted once with S5's lines (no sound detector): «Follow me now» and «Thanks for the help
    /// friend» are published; «Maybe follow the river» and the crash line wait.</summary>
    static (Setup S, Guid Item, Guid Mando) Extracted()
    {
        var s = new Setup();
        s.English();
        var (_, item, mando) = s.MandoFile("ep1", ExtractionTests.MandoLines());
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        return (s, item, mando);
    }

    static ExportRunDto Export(Setup s, string profile, Guid? voice)
    {
        s.Engine.StartExport(s.Project, new ExportRequest(profile, voice));
        var until = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var run = s.Engine.GetExportState(s.Project).Run;
            if (run is not null && run.Outcome != ExportOutcome.Running) return run;
            if (DateTime.UtcNow > until) throw new Exception("timed out waiting for the export");
            Thread.Sleep(20);
        }
    }

    static string Folder(Setup s, string profile) => Path.Combine(s.W.Temp.Sub("Exportaciones"), "Mandalorian", profile);

    static ClipDto Clip(Setup s, Func<ClipDto, bool> which) => s.Engine.GetClips(s.Project).Clips.Single(which);

    static ClipSaveRequest Keep(ClipDto clip, Guid voice, string category, long trimStart = 0) =>
        new(clip.StartMs + trimStart, clip.EndMs, null, [new ClipFragmentRequest(voice, category)], null);

    static List<string> Audio(string folder) => Directory.GetFiles(folder).Select(Path.GetFileName).Where(n => !n!.StartsWith("catalog", StringComparison.Ordinal)).Select(n => n!).Order().ToList();

    public static void Register(TestRunner t)
    {
        // ------------------------------------------------------------------ names (D26, D119)
        t.Add("export names: words joined without accents, the text as a lowercase slug of at most 80 characters", () =>
        {
            Assert.Equal("SenorNu", ExportNames.JoinWords("Señor Ñu", "Character"), "accents dropped, words joined");
            Assert.Equal("NoAmmo", ExportNames.JoinWords("No ammo", "Category"), "each word after the first in capitals");
            Assert.Equal("follow", ExportNames.JoinWords("follow", "Category"), "a lowercase name keeps its case");
            Assert.Equal("FollowMe", ExportNames.JoinWords("Follow Me", "Category"), "my example (D119)");
            Assert.Equal("Bjorn", ExportNames.JoinWords("Bjørn", "Character"), "Latin letters without a decomposition");
            // I2 (D289): another script's letters stay, its marks with them.
            Assert.Equal("ジョン", ExportNames.JoinWords("ジョン", "Character"), "a Japanese name, its voiced kana whole");
            Assert.Equal("МандоДжарин", ExportNames.JoinWords("Мандо Джарин", "Character"), "Cyrillic words joined, «й» and the others whole");
            Assert.Equal("ЙожикSenorNu", ExportNames.JoinWords("Йожик Señor Ñu", "Character"), "a Latin part as D119 says");
            Assert.Equal("हिंदीनाम", ExportNames.JoinWords("हिंदी नाम", "Character"), "Devanagari keeps its vowel signs");
            Assert.Equal("Character", ExportNames.JoinWords("«…» !?", "Character"), "nothing of a name left, its fallback");
            Assert.Equal("ใช่_ฉันไปเอง", ExportNames.TextSlug("ใช่ ฉันไปเอง!"), "a Thai text with its marks");
            Assert.Equal("пошли_быстрее", ExportNames.TextSlug("Пошли, быстрее!"), "a Cyrillic text in lower case");
            Assert.Equal(new string('ก', 79), ExportNames.TextSlug(new string('ก', 79) + "ลี่"), "a text without spaces is cut within the limit, never before a mark");
            Assert.Equal("im_out", ExportNames.TextSlug("I'm out!"), "apostrophes and punctuation go");
            Assert.Equal("stay_close_and_keep_your_head_down", ExportNames.TextSlug("Stay close, and keep your head down."), "words joined by «_»");
            var slug = ExportNames.TextSlug(string.Join(' ', Enumerable.Repeat("supercalifragilistic", 10)));
            Assert.True(slug.Length <= 80 && !slug.EndsWith('_') && slug.Split('_').All(w => w == "supercalifragilistic"), "cut at a whole word");
            Assert.Equal("SenorNu_FollowMe3_follow_me", ExportNames.Stem("Señor Ñu", "Follow Me", 3, "Follow me!"), "the stem");
            Assert.Equal("Mando_laugh2", ExportNames.Stem("Mando", "laugh", 2, null), "a special sound has no text");
            Assert.Equal("Opus OGG", ExportNames.FolderName("Opus / OGG"), "a profile's folder");
        });

        // ------------------------------------------------------------------ profiles (D17, D29) and the folder (D117)
        t.Add("export profiles: four built-in ones, read-only; the user's own are created, checked, edited and deleted", () =>
        {
            using var w = new VoiceTests.World();
            var profiles = w.Engine.ListExportProfiles();
            Assert.True(profiles.Select(p => p.Id).SequenceEqual(["overlay", "wav-48", "flac", "opus-ogg"]) && profiles.All(p => p.BuiltIn), "the four of D29, in order");
            var overlay = profiles[0];
            Assert.True(overlay.Target == ExportTarget.Cvo && overlay.Format == ExportFormats.Opus && overlay.BitrateKbps == 96 && overlay.SampleRate == 48000, "Overlay's Opus (D45)");
            Assert.True(profiles[1].Format == ExportFormats.Wav && profiles[1].BitrateKbps is null && profiles[2].Format == ExportFormats.Flac, "lossless WAV and FLAC");
            Assert.Equal("Opus OGG", profiles[3].FolderName, "a folder name a file system takes");
            Assert.Fails(ErrorCodes.ExportProfileReadOnly, () => w.Engine.UpdateExportProfile("wav-48", new ExportProfileRequest("WAV", ExportTarget.AudioFolder, ExportFormats.Wav, null, 44100)));
            Assert.Fails(ErrorCodes.ExportProfileReadOnly, () => w.Engine.DeleteExportProfile("overlay"));
            var mp3 = w.Engine.CreateExportProfile(new ExportProfileRequest("  MP3 para Discord ", ExportTarget.AudioFolder, ExportFormats.Mp3, 192, 48000));
            Assert.True(mp3.Name == "MP3 para Discord" && !mp3.BuiltIn && mp3.BitrateKbps == 192, "created, trimmed");
            Assert.Fails(ErrorCodes.ExportProfileNameTaken, () => w.Engine.CreateExportProfile(new ExportProfileRequest("mp3 PARA discord", ExportTarget.AudioFolder, ExportFormats.Mp3, 128, 48000)));
            Assert.Fails(ErrorCodes.ExportProfileNameTaken, () => w.Engine.CreateExportProfile(new ExportProfileRequest("Opus  OGG", ExportTarget.AudioFolder, ExportFormats.Flac, null, 48000)));
            Assert.Fails(ErrorCodes.ExportProfileInvalid, () => w.Engine.CreateExportProfile(new ExportProfileRequest("Bad", ExportTarget.AudioFolder, ExportFormats.Mp3, null, 48000)));
            Assert.Fails(ErrorCodes.ExportProfileInvalid, () => w.Engine.CreateExportProfile(new ExportProfileRequest("Bad", ExportTarget.AudioFolder, ExportFormats.Aac, 900, 48000)));
            Assert.Fails(ErrorCodes.ExportProfileInvalid, () => w.Engine.CreateExportProfile(new ExportProfileRequest("Bad", ExportTarget.AudioFolder, "wma", null, 48000)));
            Assert.Fails(ErrorCodes.ExportProfileNameEmpty, () => w.Engine.CreateExportProfile(new ExportProfileRequest("  ", ExportTarget.AudioFolder, ExportFormats.Wav, null, 48000)));
            var opus = w.Engine.CreateExportProfile(new ExportProfileRequest("Opus 44", ExportTarget.AudioFolder, ExportFormats.Opus, 64, 44100));
            Assert.Equal(48000, opus.SampleRate, "Opus is always 48 kHz");
            var cvo = w.Engine.CreateExportProfile(new ExportProfileRequest("Overlay copia", ExportTarget.Cvo, ExportFormats.Mp3, 320, 44100));
            Assert.True(cvo.Format == ExportFormats.Opus && cvo.BitrateKbps == 96 && cvo.SampleRate == 48000, "a .cvo always uses Overlay's Opus");
            var flac = w.Engine.UpdateExportProfile(mp3.Id, new ExportProfileRequest("FLAC 44", ExportTarget.AudioFolder, ExportFormats.Flac, 192, 44100));
            Assert.True(flac.Format == ExportFormats.Flac && flac.BitrateKbps is null && flac.SampleRate == 44100, "edited; lossless takes no bitrate");
            w.Engine.DeleteExportProfile(flac.Id);
            Assert.True(w.Engine.ListExportProfiles().All(p => p.Id != flac.Id), "deleted");
            Assert.Fails(ErrorCodes.ExportProfileNotFound, () => w.Engine.DeleteExportProfile(flac.Id));
            // A later start keeps the user's profiles and writes the built-in ones again.
            var again = w.New();
            Assert.Equal(6, again.ListExportProfiles().Count, "4 built-in and 2 of the user's own after a restart");
        });

        t.Add("export folder: the default until one is set; setting it creates it", () =>
        {
            using var w = new VoiceTests.World();
            var folder = w.Engine.GetExportFolder();
            Assert.True(folder.IsDefault && folder.Folder == w.Temp.Sub("Exportaciones") && !Directory.Exists(folder.Folder), "the default, not created yet");
            var chosen = w.Engine.SetExportFolder(w.Temp.Sub("Mis exportaciones"));
            Assert.True(!chosen.IsDefault && Directory.Exists(chosen.Folder), "set and created");
        });

        // ------------------------------------------------------------------ an audio folder (D29, D30, D48, D118)
        t.Add("export: a WAV folder holds each published clip as its master, named and numbered in source order, with the catalog", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            // D251: the master itself while the project does not level its clips; LevelTests covers a levelled WAV.
            s.Engine.SetProjectLevel(s.Project, false);
            var preview = s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null));
            Assert.True(preview.Blocked is null && preview.Files == 2 && preview.Pending == 2 && preview.Sync is null && preview.Destination == Folder(s, "WAV 48 kHz"),
                $"two published, two pending stay out: {preview.Files} {preview.Pending} {preview.Blocked}");
            Assert.True(preview.Characters.Single().Name == "Mando" && preview.Characters.Single().Published == 2, "the characters with their counts");
            var run = Export(s, "wav-48", null);
            Assert.True(run.Outcome == ExportOutcome.Done && run.Done == 2 && run.Total == 2, $"done: {run.Outcome} {run.Error}");
            var folder = Folder(s, "WAV 48 kHz");
            var files = Audio(folder);
            Assert.True(files.SequenceEqual(["Mando_follow1_follow_me_now.wav", "Mando_thanks1_thanks_for_the_help_friend.wav"]),
                "the fixed names: " + string.Join(", ", files));
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            Assert.True(File.ReadAllBytes(Path.Combine(folder, files[0])).SequenceEqual(File.ReadAllBytes(Path.Combine(s.W.ProjectFolder, "clips", follow.Id + ".wav"))),
                "WAV 48 kHz is the master itself (D45)");
            Assert.Equal(0, s.W.Encoder.Encoded, "no encoding for a master copy");
            using var json = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder, "catalog.json")));
            var root = json.RootElement;
            Assert.True(root.GetProperty("format").GetString() == "crossvoice-clipper-catalog" && root.GetProperty("version").GetInt32() == 1, "versioned");
            var entry = root.GetProperty("clips").EnumerateArray().Single(e => e.GetProperty("file").GetString() == files[0]);
            foreach (var field in new[] { "file", "character", "category", "text", "translation", "source", "start", "end", "duration", "approval", "model", "date", "sha256" })
                Assert.True(entry.TryGetProperty(field, out _), $"the catalog has «{field}» (D48)");
            Assert.True(entry.GetProperty("character").GetString() == "Mando" && entry.GetProperty("category").GetString() == "follow" && entry.GetProperty("approval").GetString() == "system"
                && Math.Abs(entry.GetProperty("start").GetDouble() - follow.StartMs / 1000.0) < 0.001, "its values");
            var csv = File.ReadAllBytes(Path.Combine(folder, "catalog.csv"));
            Assert.True(csv.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble()), "CSV with a byte order mark");
            var lines = Encoding.UTF8.GetString(csv[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            Assert.True(lines[0].StartsWith("file;character;category", StringComparison.Ordinal) && lines.Length == 3 && lines[1].Contains(','), "«;» and a decimal comma with the interface in Spanish");
            var history = s.Engine.GetExportState(s.Project).History.Single();
            Assert.True(history.ProfileName == "WAV 48 kHz" && history.Files == 2 && history.Path == folder, "the history");
            Assert.True(s.Engine.ListExportProfiles().Single(p => p.Id == "wav-48").LastUsedUtc is not null, "the profile's last use");
            var state = s.Engine.GetExportState(s.Project);
            Assert.True(state.LastProfileId == "wav-48" && state.LastAllCharacters, "the project remembers its choice");
            Assert.True(!s.Engine.GetExportFolder().IsDefault, "the first export keeps the folder it used");
        });

        t.Add("export again: the folder follows the Library (D118): new, edited and gone clips, numbers that never change", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            Export(s, "flac", null);
            var folder = Folder(s, "FLAC");
            Assert.True(Audio(folder).SequenceEqual(["Mando_follow1_follow_me_now.flac", "Mando_thanks1_thanks_for_the_help_friend.flac"]), "first export");
            Assert.True(s.W.Encoder.Specs.Single() == "flac:-:48000:" + ClipLevel.Revision, "FLAC at 48 kHz, levelled (D251)");
            var sameBefore = s.Engine.PreviewExport(s.Project, new ExportRequest("flac", null)).Sync;
            Assert.True(sameBefore is { Added: 0, Changed: 0, Removed: 0, Same: 2, Untouched: 0 }, $"nothing changed yet: {sameBefore}");
            // Approve «Maybe…» as follow: a new file, number 2. Trim «Follow me now»: it keeps number 1. Reject the thanks clip.
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, follow.Id, Keep(follow, mando, "follow", trimStart: 100), CancellationToken.None).GetAwaiter().GetResult();
            var thanks = Clip(s, c => c.CategoryId == "thanks");
            s.Engine.RejectClip(s.Project, thanks.Id);
            var preview = s.Engine.PreviewExport(s.Project, new ExportRequest("flac", null));
            Assert.True(preview.Sync is { Added: 1, Changed: 1, Removed: 1, Same: 0, Untouched: 0 }, $"the summary: {preview.Sync}");
            var encodedBefore = s.W.Encoder.Encoded;
            var run = Export(s, "flac", null);
            Assert.True(run.Outcome == ExportOutcome.Done && s.W.Encoder.Encoded - encodedBefore == 2, "only the new and edited clips are encoded");
            Assert.True(Audio(folder).SequenceEqual(["Mando_follow1_follow_me_now.flac", "Mando_follow2_maybe_follow_the_river.flac"]),
                "the edited clip keeps its number, the new one takes the next: " + string.Join(", ", Audio(folder)));
            Assert.True(s.W.Bin.Recycled.Any(p => p.EndsWith("Mando_thanks1_thanks_for_the_help_friend.flac", StringComparison.Ordinal)), "the rejected clip's file went to the Recycle Bin");
            var catalog = File.ReadAllText(Path.Combine(folder, "catalog.json"));
            Assert.True(!catalog.Contains("thanks_for", StringComparison.Ordinal) && catalog.Contains("maybe_follow", StringComparison.Ordinal)
                && catalog.Contains("\"approval\": \"person\"", StringComparison.Ordinal), "the catalog follows");
            Assert.Equal(0, s.Engine.PreviewExport(s.Project, new ExportRequest("flac", null)).Sync!.Changed, "nothing to write again right after");
            // A file changed outside Clipper is never touched: change follow2's file, then reject its clip.
            File.AppendAllText(Path.Combine(folder, "Mando_follow2_maybe_follow_the_river.flac"), "edited by the user");
            s.Engine.RejectClip(s.Project, Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal)).Id);
            var touched = s.Engine.PreviewExport(s.Project, new ExportRequest("flac", null)).Sync;
            Assert.True(touched is { Removed: 0, Untouched: 1 }, $"changed outside Clipper: {touched}");
            Export(s, "flac", null);
            Assert.True(File.Exists(Path.Combine(folder, "Mando_follow2_maybe_follow_the_river.flac")), "left where it is");
            // The thanks clip comes back: its old number was given away when its file went, so it takes the next one.
            var recovered = s.Engine.RecoverClip(s.Project, thanks.Id).Library.Clips.Single(c => c.Id == thanks.Id);
            s.Engine.SaveClipAsync(s.Project, recovered.Id, Keep(recovered, mando, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            Export(s, "flac", null);
            Assert.True(Audio(folder).Contains("Mando_thanks2_thanks_for_the_help_friend.flac"), "a number is never used twice: " + string.Join(", ", Audio(folder)));
            // A changed profile writes every file again.
            var mine = s.Engine.CreateExportProfile(new ExportProfileRequest("Mío", ExportTarget.AudioFolder, ExportFormats.Mp3, 128, 48000));
            Export(s, mine.Id, null);
            s.Engine.UpdateExportProfile(mine.Id, new ExportProfileRequest("Mío", ExportTarget.AudioFolder, ExportFormats.Mp3, 192, 48000));
            Assert.True(s.Engine.PreviewExport(s.Project, new ExportRequest(mine.Id, null)).Sync is { Changed: 2, Same: 0 }, "a new bitrate rewrites them");
        });

        t.Add("export: one character's export leaves the other characters' files; a file Clipper did not write blocks its name", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var greef = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Greef Karga")).Id;
            var thanks = Clip(s, c => c.CategoryId == "thanks");
            s.Engine.SaveClipAsync(s.Project, thanks.Id, Keep(thanks, greef, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            Export(s, "wav-48", null);
            var folder = Folder(s, "WAV 48 kHz");
            Assert.True(Audio(folder).SequenceEqual(["GreefKarga_thanks1_thanks_for_the_help_friend.wav", "Mando_follow1_follow_me_now.wav"]), "Greef's file, words joined (D119)");
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            s.Engine.RejectClip(s.Project, follow.Id);
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            Export(s, "wav-48", greef);
            Assert.True(Audio(folder).Contains("Mando_follow1_follow_me_now.wav") && !Audio(folder).Contains("Mando_follow2_maybe_follow_the_river.wav"), "a Greef-only export never touches Mando's files");
            Assert.True(File.ReadAllText(Path.Combine(folder, "catalog.json")).Contains("Mando_follow1", StringComparison.Ordinal), "and the catalog still lists them");
            Export(s, "wav-48", mando);
            Assert.True(Audio(folder).SequenceEqual(["GreefKarga_thanks1_thanks_for_the_help_friend.wav", "Mando_follow2_maybe_follow_the_river.wav"]), "Mando's own export syncs his files");
            // A file the user put there with the name a clip needs: the export stops before changing anything.
            s.Engine.RecoverClip(s.Project, follow.Id);
            s.Engine.SaveClipAsync(s.Project, follow.Id, Keep(Clip(s, c => c.Id == follow.Id), mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            File.WriteAllText(Path.Combine(folder, "Mando_follow3_follow_me_now.wav"), "the user's own file");
            var failed = Export(s, "wav-48", null);
            Assert.True(failed.Outcome == ExportOutcome.Failed && failed.Error == ErrorCodes.ExportNameTaken, $"the name is taken: {failed.Error}");
            Assert.Equal("the user's own file", File.ReadAllText(Path.Combine(folder, "Mando_follow3_follow_me_now.wav")), "never written over");
            Assert.True(Directory.GetFiles(folder).All(f => !f.EndsWith(".clipper-tmp", StringComparison.Ordinal)), "no temporary file left");
        });

        // ------------------------------------------------------------------ a .cvo (D23, D27, D46, D116, D121)
        t.Add("export: a .cvo has one Classic page with every active category as a Voiceline and Overlay's manifest 7 and Profile 8", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            Assert.Equal("noCharacter", s.Engine.PreviewExport(s.Project, new ExportRequest("overlay", null)).Blocked, "a .cvo needs a character");
            var preview = s.Engine.PreviewExport(s.Project, new ExportRequest("overlay", mando));
            var active = s.Engine.GetProjectCategories(s.Project).Categories.Count(c => c.Enabled);
            Assert.True(active > 2, "Game communication has more active categories than clips");
            Assert.True(preview.FileName == "Mando.cvo" && preview.Voicelines.Count == active && preview.Voicelines.Sum(v => v.Variants) == 2
                && preview.Voicelines.Count(v => v.Variants == 0) == active - 2, $"every active category, empty ones too (D121 point 3): {preview.Voicelines.Count} of {active}");
            var run = Export(s, "overlay", mando);
            Assert.True(run.Outcome == ExportOutcome.Done && run.Path == Path.Combine(Folder(s, "CrossVoice Overlay"), "Mando.cvo"), $"done: {run.Error}");
            Assert.True(s.W.Encoder.Specs.Single() == "opus:96:48000:" + ClipLevel.Revision, "Overlay's Opus (D45), levelled (D251)");
            var entries = ReadCvo(run.Path);
            Assert.True(entries.Keys.First() == "manifest.json" && entries.ContainsKey("profile.json") && entries.Count == 4, "manifest, profile and two Opus files");
            using var manifest = JsonDocument.Parse(entries["manifest.json"]);
            var m = manifest.RootElement;
            Assert.True(m.GetProperty("packageType").GetString() == "CrossVoice.Profile" && m.GetProperty("formatVersion").GetInt32() == 7
                && m.GetProperty("profileFormatVersion").GetInt32() == 8 && m.GetProperty("container").GetString() == "7z" && m.GetProperty("compression").GetString() == "LZMA2", "the manifest's markers");
            var files = m.GetProperty("files").EnumerateArray().ToList();
            Assert.True(files.All(f => f.EnumerateObject().Select(p => p.Name).SequenceEqual(["path", "length", "sha256", "required", "role"])), "exactly the five members");
            Assert.True(files.All(f => entries.TryGetValue(f.GetProperty("path").GetString()!, out var bytes) && bytes.Length == f.GetProperty("length").GetInt64()
                && Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) == f.GetProperty("sha256").GetString()), "lengths and uppercase SHA-256 match");
            Assert.True(files.Where(f => f.GetProperty("role").GetString() == "Audio").All(f => f.GetProperty("path").GetString()!.Length == 43
                && f.GetProperty("path").GetString()!.StartsWith("audio/", StringComparison.Ordinal) && f.GetProperty("path").GetString()!.EndsWith(".opus", StringComparison.Ordinal)), "audio/<32 hex>.opus");
            using var profile = JsonDocument.Parse(entries["profile.json"]);
            var p = profile.RootElement;
            Assert.True(p.EnumerateObject().Select(x => x.Name).SequenceEqual(["formatVersion", "id", "revision", "name", "processing", "pages", "independentSlots",
                "positionBindings", "nextPageBinding", "playbackPolicy", "appearance", "cover", "behavior"]), "Profile 8's members, without description, trims or keys");
            Assert.True(p.GetProperty("name").GetString() == "Mando · Mandalorian" && p.GetProperty("cover").ValueKind == JsonValueKind.Null
                && p.GetProperty("appearance").GetProperty("selectedStyle").GetString() == "Classic", "named, no cover, Classic (D116)");
            var page = p.GetProperty("pages").EnumerateArray().Single();
            Assert.Equal("Mando", page.GetProperty("name").GetString(), "one page named after the character");
            var slots = page.GetProperty("slots").EnumerateArray().ToList();
            Assert.Equal(active, slots.Count, "one Voiceline per active category");
            var followSlot = slots.Single(x => x.GetProperty("label").GetString() == "follow");
            var variant = followSlot.GetProperty("variants").EnumerateArray().Single();
            Assert.True(variant.GetProperty("label").GetString() == "Mando_follow1_follow_me_now" && variant.GetProperty("settings").GetProperty("gain").ValueKind == JsonValueKind.Null
                && followSlot.GetProperty("selectionMode").GetString() == "Random", "variants named after their files (D121 point 6)");
            var assetPath = variant.GetProperty("asset").GetProperty("path").GetString()!;
            Assert.True(assetPath == $"audio/{Guid.Parse(variant.GetProperty("asset").GetProperty("assetId").GetString()!):N}.opus" && entries[assetPath].AsSpan(0, 5).SequenceEqual("opus:"u8), "the asset's canonical path, with its Opus");
            var ids = new List<string> { p.GetProperty("id").GetString()!, page.GetProperty("id").GetString()! };
            foreach (var slot in slots) { ids.Add(slot.GetProperty("id").GetString()!); ids.AddRange(slot.GetProperty("variants").EnumerateArray().Select(v => v.GetProperty("id").GetString()!)); }
            Assert.True(ids.Distinct().Count() == ids.Count && ids.All(i => Guid.TryParseExact(i, "D", out var g) && g != Guid.Empty), "unique, hyphenated ids");
            // Exporting again replaces the file, keeps the numbers, and sends the old one to the Recycle Bin (D121 point 11).
            var again = Export(s, "overlay", mando);
            Assert.True(again.Outcome == ExportOutcome.Done && s.W.Bin.Recycled.Any(x => Path.GetFileName(x).StartsWith(".Mando.cvo.old-", StringComparison.Ordinal)),
                "the old .cvo was set aside, then went to the Recycle Bin");
            Assert.True(Directory.GetFiles(Folder(s, "CrossVoice Overlay")).Select(Path.GetFileName).SequenceEqual(["Mando.cvo"]), "only the new .cvo is left");
            Assert.True(Encoding.UTF8.GetString(ReadCvo(again.Path)["profile.json"]).Contains("Mando_follow1_follow_me_now", StringComparison.Ordinal), "the same numbers");
        });

        t.Add("export: a long clip goes into the .cvo too (D121 point 4), not counted under Overlay's 10 minutes (D167); a character without clips cannot export", () =>
        {
            using var s = new Setup();
            s.English();
            var settings = s.Engine.GetProcessingSettings();
            s.Engine.SetProcessingSettings(settings with { ClipMaxSeconds = 20 });
            var lines = ExtractionTests.MandoLines();
            lines.Add(new VoiceTests.Line(40, 52.5, "Follow me through the canyon and over the ridge before the storm", "Mando"));
            var (_, _, mando) = s.MandoFile("ep1", lines);
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var longClip = s.Engine.GetClips(s.Project).Clips.Single(c => c.Text.Contains("canyon", StringComparison.Ordinal));
            Assert.True(longClip.State == ClipState.Published && longClip.DurationMs > 10_000, $"a published clip over 10 s: {longClip.State} {longClip.DurationMs}");
            var preview = s.Engine.PreviewExport(s.Project, new ExportRequest("overlay", mando));
            Assert.True(preview.LongClips == 0 && preview.Voicelines.Single(v => v.Name == "follow").Variants == 2, "kept as a variant, and not over Overlay's 10 minutes (D167)");
            var run = Export(s, "overlay", mando);
            Assert.True(run.Outcome == ExportOutcome.Done && Encoding.UTF8.GetString(ReadCvo(run.Path)["profile.json"]).Contains("canyon", StringComparison.Ordinal), "in the .cvo");
            var greef = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Greef Karga")).Id;
            Assert.Equal("noClips", s.Engine.PreviewExport(s.Project, new ExportRequest("overlay", greef)).Blocked, "Greef has no published clip");
            Assert.FailsAsyncCore(ErrorCodes.ExportBlocked, () => Task.Run(() => s.Engine.StartExport(s.Project, new ExportRequest("overlay", greef)))).GetAwaiter().GetResult();
            Assert.Equal("unknownProfile", s.Engine.PreviewExport(s.Project, new ExportRequest("nope", null)).Blocked, "an unknown profile");
        });

        t.Add("export: an S7 project gains S8's tables on its first export and keeps its clips", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            var before = s.Engine.GetClips(s.Project).Clips.Select(c => (c.Id, c.State)).OrderBy(c => c.Id).ToList();
            using (var connection = Engine.Infrastructure.Storage.ProjectStore.OpenForTests(s.W.ProjectFolder))
                Engine.Infrastructure.Storage.SqliteStore.Execute(connection, """
                    DROP TABLE deleted_clips; DROP TABLE composed_clips; DROP TABLE extraction_memo; ALTER TABLE sources DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN audio_track; ALTER TABLE source_items DROP COLUMN original_mtime;
                    DROP TABLE export_files; DROP TABLE export_numbers; DROP TABLE exports;
                    DROP INDEX phrases_style_missing; ALTER TABLE phrases DROP COLUMN style; ALTER TABLE phrase_labels DROP COLUMN style; ALTER TABLE clips DROP COLUMN model_reason; ALTER TABLE clips DROP COLUMN check_reason; ALTER TABLE voices DROP COLUMN named_on; ALTER TABLE voices DROP COLUMN named_words;
                    DELETE FROM schema_migrations WHERE version >= 8;
                    """);
            Assert.Equal(0, s.Engine.GetExportState(s.Project).History.Count, "an S7 project reads with no exports");
            var run = Export(s, "wav-48", null);
            Assert.True(run.Outcome == ExportOutcome.Done && s.Engine.GetExportState(s.Project).History.Count == 1, "exported, with its history");
            Assert.True(s.Engine.GetClips(s.Project).Clips.Select(c => (c.Id, c.State)).OrderBy(c => c.Id).SequenceEqual(before), "the clips as they were");
        });

        // ------------------------------------------------------------------ the review's cases (S8)
        t.Add("export review 1: a clip given to another character, and a removed character, leave their old files", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            Export(s, "wav-48", null);
            var folder = Folder(s, "WAV 48 kHz");
            var greef = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Greef Karga")).Id;
            var thanks = Clip(s, c => c.CategoryId == "thanks");
            s.Engine.SaveClipAsync(s.Project, thanks.Id, Keep(thanks, greef, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.True(Clip(s, c => c.CategoryId == "thanks").Id == thanks.Id, "only its character changed, so the same clip");
            var run = Export(s, "wav-48", greef);
            Assert.True(run.Outcome == ExportOutcome.Done, $"Greef's export with a clip that was Mando's: {run.Outcome} {run.Error}");
            Assert.True(Audio(folder).SequenceEqual(["GreefKarga_thanks1_thanks_for_the_help_friend.wav", "Mando_follow1_follow_me_now.wav"]),
                "the clip's old file under Mando went: " + string.Join(", ", Audio(folder)));
            // Greef is removed: his clip goes back to no character, so his file goes with the next export of everyone.
            s.Engine.RemoveVoice(s.Project, greef);
            Assert.Equal(ExportOutcome.Done, Export(s, "wav-48", null).Outcome, "exported again");
            Assert.True(Audio(folder).SequenceEqual(["Mando_follow1_follow_me_now.wav"]), "a removed character's file goes: " + string.Join(", ", Audio(folder)));
            Assert.True(!File.ReadAllText(Path.Combine(folder, "catalog.json")).Contains("GreefKarga", StringComparison.Ordinal), "and leaves the catalog");
            _ = mando;
        });

        t.Add("export review 2: a catalog open in another program stops the export before anything changes", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            Export(s, "wav-48", null);
            var folder = Folder(s, "WAV 48 kHz");
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            var before = Directory.GetFiles(folder).Select(Path.GetFileName).Order().ToList();
            ExportRunDto run;
            using (new FileStream(Path.Combine(folder, "catalog.csv"), FileMode.Open, FileAccess.Read, FileShare.Read))
                run = Export(s, "wav-48", null);
            Assert.True(run.Outcome == ExportOutcome.Failed && run.Error == ErrorCodes.ExportFileInUse && run.ErrorArgs?["name"] == "catalog.csv", $"in use: {run.Error}");
            Assert.True(Directory.GetFiles(folder).Select(Path.GetFileName).Order().SequenceEqual(before), "nothing changed, no temporary file");
            Assert.Equal(ExportOutcome.Done, Export(s, "wav-48", null).Outcome, "closed: it exports");
            Assert.True(Audio(folder).Contains("Mando_follow2_maybe_follow_the_river.wav"), "the new clip is there");
        });

        t.Add("export review 2: an export that stops halfway is «incomplete», and the next one finishes the folder", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            Export(s, "wav-48", null);
            var folder = Folder(s, "WAV 48 kHz");
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            // A folder where the catalog's temporary file must go makes the catalog fail after the clips were moved.
            var blocker = Path.Combine(folder, "catalog.json.clipper-tmp");
            Directory.CreateDirectory(blocker);
            var failed = Export(s, "wav-48", null);
            Assert.True(failed.Outcome == ExportOutcome.Failed && failed.Error == ErrorCodes.ExportIncomplete, $"incomplete: {failed.Error}");
            Assert.True(Audio(folder).Contains("Mando_follow2_maybe_follow_the_river.wav"), "the new file was already in place");
            Directory.Delete(blocker);
            var again = Export(s, "wav-48", null);
            Assert.True(again.Outcome == ExportOutcome.Done, $"the next export finishes it, never «name taken» on Clipper's own file: {again.Error}");
            Assert.True(File.ReadAllText(Path.Combine(folder, "catalog.json")).Contains("maybe_follow", StringComparison.Ordinal), "the catalog lists it");
            Assert.True(s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null)).Sync is { Added: 0, Changed: 0, Removed: 0, Same: 3 }, "and the folder is whole");
        });

        t.Add("export review 3: an unexpected failure ends the export as failed, and the next one can start", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            s.W.Encoder.Throw = new InvalidOperationException("an encoder failure no one expected");
            var run = Export(s, "flac", null);
            Assert.True(run.Outcome == ExportOutcome.Failed && run.Error == ErrorCodes.ExportFailed, $"failed: {run.Outcome} {run.Error}");
            Assert.True(s.Engine.PreviewExport(s.Project, new ExportRequest("flac", null)).Blocked is null, "not left «exporting»");
            s.W.Encoder.Throw = null;
            Assert.Equal(ExportOutcome.Done, Export(s, "flac", null).Outcome, "the next export runs");
            s.W.Encoder.Ready = false;
            var missing = Export(s, "opus-ogg", null);
            Assert.True(missing.Outcome == ExportOutcome.Failed && missing.Error == ErrorCodes.ExportToolsMissing, $"FFmpeg missing has its own code: {missing.Error}");
            Assert.True(Export(s, "wav-48", null) is { Outcome: ExportOutcome.Failed, Error: ErrorCodes.ExportToolsMissing }, "a levelled WAV needs FFmpeg too (D251)");
            s.Engine.SetProjectLevel(s.Project, false);
            Assert.Equal(ExportOutcome.Done, Export(s, "wav-48", null).Outcome, "a WAV at 48 kHz that is not levelled needs no FFmpeg");
        });

        t.Add("export review 4: names that come out the same get their position; a name in another script keeps its letters (I2)", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            var senor = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Señor Ñu")).Id;
            var senor2 = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("Senor Nu")).Id;
            var john = s.Engine.AddVoice(s.Project, new VoiceCreateRequest("ジョン")).Id;
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, follow.Id, Keep(follow, senor, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            var thanks = Clip(s, c => c.CategoryId == "thanks");
            s.Engine.SaveClipAsync(s.Project, thanks.Id, Keep(thanks, senor2, "thanks"), CancellationToken.None).GetAwaiter().GetResult();
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, john, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            var voices = s.Engine.GetVoices(s.Project, 24, null).Voices.Select(v => v.Name).ToList();
            Assert.Equal(ExportOutcome.Done, Export(s, "wav-48", null).Outcome, "exported");
            var files = Audio(Folder(s, "WAV 48 kHz"));
            var position = voices.IndexOf("ジョン") + 1;
            Assert.True(files.Count == 3 && files.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3, "three files, three names: " + string.Join(", ", files));
            Assert.True(files.Contains($"SenorNu{voices.IndexOf("Señor Ñu") + 1}_follow1_follow_me_now.wav") && files.Contains($"SenorNu{voices.IndexOf("Senor Nu") + 1}_thanks1_thanks_for_the_help_friend.wav"),
                "the same joined name gets each one's position: " + string.Join(", ", files));
            Assert.True(files.Contains("ジョン_follow1_maybe_follow_the_river.wav") && position > 0, "no Latin letters: its own (D289): " + string.Join(", ", files));
            _ = mando;
        });

        t.Add("export review: a clip whose text changes is renamed, and its old file goes", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            Export(s, "wav-48", null);
            var folder = Folder(s, "WAV 48 kHz");
            var follow = Clip(s, c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            var trimmed = s.Engine.SaveClipAsync(s.Project, follow.Id, Keep(follow, mando, "follow", trimStart: 900), CancellationToken.None).GetAwaiter().GetResult();
            var now = trimmed.Library.Clips.Single(c => c.Id == trimmed.Produced.Single());
            Assert.True(now.Text != follow.Text, $"the trim dropped a word: «{now.Text}»");
            Assert.Equal(ExportOutcome.Done, Export(s, "wav-48", null).Outcome, "exported");
            var expected = "Mando_follow1_" + ExportNames.TextSlug(now.Text) + ".wav";
            Assert.True(Audio(folder).Contains(expected) && !Audio(folder).Contains("Mando_follow1_follow_me_now.wav"), "renamed, same number: " + string.Join(", ", Audio(folder)));
            Assert.True(s.W.Bin.Recycled.Any(p => p.EndsWith("Mando_follow1_follow_me_now.wav", StringComparison.Ordinal)), "the old name went to the Recycle Bin");
        });

        t.Add("export review: the CSV in English uses commas and points; a value Excel would read as a formula keeps an apostrophe", () =>
        {
            var csv = CatalogWriter.Csv([new CatalogEntry("id", "a.wav", "Mando", "hold", 1, "speech", "-Get down, now!", null, null, "ep1.mkv", 1.5, 2.25, 0.75, "system", "m", DateTimeOffset.UnixEpoch, "ab")],
                Languages.English);
            var lines = Encoding.UTF8.GetString(csv[3..]).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            Assert.True(lines[0].StartsWith("file,character,category", StringComparison.Ordinal), "commas in English");
            Assert.True(lines[1].Contains("\"'-Get down, now!\"", StringComparison.Ordinal) && lines[1].Contains(",1.500,2.250,0.750,", StringComparison.Ordinal), "quoted, apostrophe, decimal points: " + lines[1]);
            var spanish = Encoding.UTF8.GetString(CatalogWriter.Csv([new CatalogEntry("id", "a.wav", "Mando", "hold", 1, "speech", "Hola; adiós", null, null, "e", 1.5, 2, 0.5, "person", "m", DateTimeOffset.UnixEpoch, "ab")], Languages.Spanish)[3..]);
            Assert.True(spanish.Contains("\"Hola; adiós\"", StringComparison.Ordinal) && spanish.Contains(";1,500;", StringComparison.Ordinal), "«;» and a decimal comma in Spanish");
        });

        t.Add("export review: cancelling a .cvo leaves no .cvo and no temporary file", () =>
        {
            var (s, _, mando) = Extracted();
            using var _s = s;
            s.W.Encoder.Gate = new TaskCompletionSource();
            s.Engine.StartExport(s.Project, new ExportRequest("overlay", mando));
            s.Engine.CancelExport(s.Project);
            var until = DateTime.UtcNow.AddSeconds(10);
            ExportRunDto? run;
            while ((run = s.Engine.GetExportState(s.Project).Run) is null || run.Outcome == ExportOutcome.Running)
            {
                if (DateTime.UtcNow > until) throw new Exception("timed out");
                Thread.Sleep(20);
            }
            Assert.Equal(ExportOutcome.Cancelled, run.Outcome, "cancelled");
            var folder = Folder(s, "CrossVoice Overlay");
            Assert.True(!Directory.Exists(folder) || Directory.GetFiles(folder).Length == 0, "nothing in the destination");
        });

        t.Add("export review 13: the export folder can't be the library or inside it; a profile can't take a reserved name", () =>
        {
            using var w = new VoiceTests.World();
            Assert.Fails(ErrorCodes.ExportFolderInLibrary, () => w.Engine.SetExportFolder(w.Library));
            Assert.Fails(ErrorCodes.ExportFolderInLibrary, () => w.Engine.SetExportFolder(Path.Combine(w.Library, "Exports")));
            Assert.True(!w.Engine.SetExportFolder(w.Temp.Path).IsDefault, "a folder that holds the library is fine: exports go to their own subfolders");
            Assert.Fails(ErrorCodes.ExportProfileNameInvalid, () => w.Engine.CreateExportProfile(new ExportProfileRequest("CON", ExportTarget.AudioFolder, ExportFormats.Wav, null, 48000)));
            Assert.Fails(ErrorCodes.ExportProfileNameInvalid, () => w.Engine.CreateExportProfile(new ExportProfileRequest("nul", ExportTarget.AudioFolder, ExportFormats.Wav, null, 48000)));
        });

        t.Add("export: cancelling leaves the folder as it was; one export runs at a time", () =>
        {
            var (s, _, _) = Extracted();
            using var _s = s;
            Export(s, "flac", null);
            var folder = Folder(s, "FLAC");
            var before = Directory.GetFiles(folder).Select(f => (Path.GetFileName(f), File.ReadAllBytes(f).Length)).Order().ToList();
            var maybe = Clip(s, c => c.Text.StartsWith("Maybe", StringComparison.Ordinal));
            var mando = maybe.VoiceId!.Value;
            s.Engine.SaveClipAsync(s.Project, maybe.Id, Keep(maybe, mando, "follow"), CancellationToken.None).GetAwaiter().GetResult();
            s.W.Encoder.Gate = new TaskCompletionSource();
            s.Engine.StartExport(s.Project, new ExportRequest("flac", null));
            Assert.Equal("exporting", s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null)).Blocked, "one at a time");
            s.Engine.CancelExport(s.Project);
            var until = DateTime.UtcNow.AddSeconds(10);
            ExportRunDto? run;
            while ((run = s.Engine.GetExportState(s.Project).Run) is null || run.Outcome == ExportOutcome.Running)
            {
                if (DateTime.UtcNow > until) throw new Exception("timed out");
                Thread.Sleep(20);
            }
            Assert.Equal(ExportOutcome.Cancelled, run.Outcome, "cancelled");
            var after = Directory.GetFiles(folder).Select(f => (Path.GetFileName(f), File.ReadAllBytes(f).Length)).Order().ToList();
            Assert.True(before.SequenceEqual(after), "the folder as it was, no temporary file");
            Assert.Equal(1, s.Engine.GetExportState(s.Project).History.Count, "a cancelled export is not in the history");
        });
    }

    /// <summary>A .cvo's entries in archive order, read with the same library Overlay reads it with.</summary>
    internal static Dictionary<string, byte[]> ReadCvo(string path)
    {
        using var stream = File.OpenRead(path);
        using var archive = SevenZipArchive.OpenArchive(stream, new ReaderOptions { LeaveStreamOpen = true, LookForHeader = false });
        var result = new Dictionary<string, byte[]>();
        foreach (var entry in archive.Entries)
        {
            using var data = entry.OpenEntryStream();
            using var copy = new MemoryStream();
            data.CopyTo(copy);
            result[entry.Key!] = copy.ToArray();
        }
        return result;
    }
}
