using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S3: sources and their acquisition (D25, D76–D78, D80) with fake media, link and
/// language tools: one source per file, folders with their subfolders and watching, links checked
/// before they are added, the audio copy and its identity, duplicates, the language from several
/// pieces, ranges, the waveform, a full disk, restarts, the S2 database upgrade and the API.</summary>
static partial class AcquisitionTests
{
    // ------------------------------------------------------------------ fakes

    /// <summary>Test media files hold «AUDIO id durationMs»; the fake copy writes «FLAC id» and its
    /// identity is the hash of the id, so two files with one id are the same audio.</summary>
    internal sealed class FakeMedia : IMediaTools
    {
        public bool Ready { get; set; } = true;
        public int Copies;
        public string? FailWith;
        /// <summary>An exception to throw instead of copying, such as Windows' «disk full».</summary>
        public Func<Exception?>? Throw;
        /// <summary>When set, copies wait for it, so a test can act while a file is being copied.</summary>
        public TaskCompletionSource? Gate;
        public TaskCompletionSource Copying = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public static string Content(string id, long durationMs = 600_000) => $"AUDIO {id} {durationMs}";

        /// <summary>S9: a file with several audio tracks, «eng,spa*,eng:Commentary» (language, «*» for the default, «:» a
        /// title); track k's audio is «id#k», so each track is other audio.</summary>
        public static string Content(string id, string tracks, long durationMs = 600_000) => $"AUDIO {id} {durationMs} {tracks}";

        /// <summary>The track each copy took, in order.</summary>
        public readonly List<int> Tracks = [];

        public async Task<IReadOnlyList<AudioTrackDto>> ProbeTracksAsync(string input, CancellationToken cancellation)
        {
            var parts = (await File.ReadAllTextAsync(input, cancellation)).Split(' ');
            if (parts[0] != "AUDIO") return [];
            if (parts.Length < 4) return [new AudioTrackDto(0, null, null, 2, true)];
            var tracks = parts[3].Split(',').Select((spec, i) =>
            {
                var main = spec.EndsWith('*');
                var clean = spec.TrimEnd('*');
                var title = clean.Contains(':') ? clean[(clean.IndexOf(':') + 1)..] : null;
                var language = clean.Split(':')[0];
                return new AudioTrackDto(i, language == "-" ? null : language, title, 2, main);
            }).ToList();
            var first = tracks.FindIndex(t => t.Main);
            return tracks.Select((t, i) => t with { Main = i == (first < 0 ? 0 : first) }).ToList();
        }

        public async Task<long> DurationMsAsync(string input, CancellationToken cancellation) =>
            long.Parse((await File.ReadAllTextAsync(input, cancellation)).Split(' ')[2]);

        public Task<byte[]> DecodeTrackAsync(string input, int track, long startMs, long lengthMs, CancellationToken cancellation)
        {
            lock (Tracks) Decoded.Add((input + "#" + track, startMs, lengthMs));
            return Task.FromResult(new byte[lengthMs * 96]);
        }

        public async Task<AudioCopy> CopyAudioAsync(string input, string outputFlac, Action<double>? progress, CancellationToken cancellation, int track = 0)
        {
            Interlocked.Increment(ref Copies);
            lock (Tracks) Tracks.Add(track);
            Copying.TrySetResult();
            if (Gate is { } gate) await gate.Task.WaitAsync(cancellation);
            if (FailWith is { } code) throw new ClipperException(code, "fake failure");
            if (Throw?.Invoke() is { } exception) throw exception;
            var parts = (await File.ReadAllTextAsync(input, cancellation)).Split(' ');
            if (parts[0] != "AUDIO") throw new ClipperException(ErrorCodes.SourceNoAudio, input + " has no audio track");
            progress?.Invoke(0.5);
            var audio = track == 0 ? parts[1] : $"{parts[1]}#{track}";
            await File.WriteAllTextAsync(outputFlac, "FLAC " + audio, cancellation);
            var duration = long.Parse(parts[2]);
            var peaks = Enumerable.Range(0, (int)(duration / 10)).Select(i => (byte)(i % 200 + 10)).ToArray();
            return new AudioCopy(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(audio))), duration, new FileInfo(outputFlac).Length, peaks);
        }

        /// <summary>D234: when set, writes the real WAV of a style window (the worker's «style-…» files) instead of the text.</summary>
        public Action<string, double, double, string>? StyleWav;

        public Task ExtractPieceAsync(string flac, double startSeconds, double seconds, string outputWav, CancellationToken cancellation)
        {
            if (StyleWav is { } style && Path.GetFileName(outputWav).StartsWith("style-", StringComparison.Ordinal))
            {
                style(File.ReadAllText(flac), startSeconds, seconds, outputWav);
                return Task.CompletedTask;
            }
            return File.WriteAllTextAsync(outputWav, $"{File.ReadAllText(flac)} {startSeconds}", cancellation);
        }

        /// <summary>The pieces asked for, as (file, start, length) in milliseconds.</summary>
        public readonly List<(string Flac, long StartMs, long LengthMs)> Decoded = [];

        /// <summary>Each sample holds its own position in the file (sample index modulo 30000), so a
        /// test can tell exactly where a piece starts and whether two pieces join.</summary>
        /// <summary>When set, a decode holds the copy open, as FFmpeg does, until it completes.</summary>
        public TaskCompletionSource? DecodeGate;
        public TaskCompletionSource Decoding = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<byte[]> DecodeAsync(string flac, long startMs, long lengthMs, CancellationToken cancellation)
        {
            lock (Decoded) Decoded.Add((flac, startMs, lengthMs));
            if (!File.Exists(flac)) throw new ClipperException(ErrorCodes.SourceAudioFailed, flac + " is missing");
            if (DecodeGate is { } gate)
            {
                using var open = new FileStream(flac, FileMode.Open, FileAccess.Read, FileShare.Read);
                Decoding.TrySetResult();
                await gate.Task.WaitAsync(cancellation);
            }
            var first = startMs * 48;
            var bytes = new byte[lengthMs * 48 * 2];
            for (long i = 0; i < lengthMs * 48; i++)
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan((int)i * 2), Samples?.Invoke(flac, first + i) ?? Sample(first + i));
            return bytes;
        }

        public static short Sample(long index) => (short)(index % 30000);

        /// <summary>D310: the samples of a copy, by its file and their place in it, for a waveform that looks like speech (the web fixture's «tour»).</summary>
        public Func<string, long, short>? Samples;

        /// <summary>N2 (164 A): a real video every cut copies instead (the web checks' player plays it): Fixtures/moment-video.webm,
        /// 12 s of a slowly moving dark gradient with silence (neutral in the guide's screenshots), which every browser plays; made by
        /// Fixtures/make-moment-video.sh, never kept in Git.</summary>
        public string? VideoFixture;

        /// <summary>N2 (163 A): the moments cut, as (original, track, start, length).</summary>
        public readonly List<(string Input, int Track, long StartMs, long LengthMs)> Cuts = [];
        /// <summary>When set, a cut waits for it with its file half written, as FFmpeg does with a slow original.</summary>
        public TaskCompletionSource? CutGate;

        /// <summary>N2 (163 A): an audio file (.wav, .mp3, .flac, .m4a, .ogg, .opus) has no picture; a cut writes «MP4 id start length».</summary>
        public async Task<bool> CutVideoAsync(string input, int track, long startMs, long lengthMs, string outputMp4, CancellationToken cancellation)
        {
            lock (Cuts) Cuts.Add((input, track, startMs, lengthMs));
            if (CutGate is { } gate)
            {
                await File.WriteAllTextAsync(outputMp4, "half", cancellation);
                await gate.Task.WaitAsync(cancellation);
            }
            if (Path.GetExtension(input).ToLowerInvariant() is ".wav" or ".mp3" or ".flac" or ".m4a" or ".ogg" or ".opus") return false;
            if (VideoFixture is { } fixture)
            {
                File.Copy(fixture, outputMp4, overwrite: true);
                return true;
            }
            var parts = (await File.ReadAllTextAsync(input, cancellation)).Split(' ');
            await File.WriteAllTextAsync(outputMp4, $"MP4 {parts[1]} {startMs} {lengthMs}", cancellation);
            return true;
        }
    }

    internal sealed class FakeLanguage : ILanguageDetector
    {
        public bool Ready { get; set; } = true;
        public int Calls;
        public int PiecesSeen;
        /// <summary>The answer for each piece; by default a clear Spanish.</summary>
        public Func<int, LanguagePiece> Piece = _ => new LanguagePiece("es", 0.98);

        public Task<IReadOnlyList<LanguagePiece>> DetectAsync(IReadOnlyList<string> pieces, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Calls);
            PiecesSeen = pieces.Count;
            Assert.True(pieces.All(File.Exists), "every piece exists when it is detected");
            return Task.FromResult<IReadOnlyList<LanguagePiece>>(pieces.Select((_, i) => Piece(i)).ToList());
        }

        public Task StopAsync() => Task.CompletedTask;
    }

    internal sealed class FakeLinks : ILinkTool
    {
        public bool Ready { get; set; } = true;
        public int Checks, Downloads, Updates;
        public bool UpdateChanges = true;
        /// <summary>Downloads that fail before succeeding (a stale yt-dlp, D77).</summary>
        public int FailDownloads;
        public readonly Dictionary<string, string> Refuse = [];

        public Task<LinkInfo> CheckAsync(string url, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Checks);
            if (Refuse.TryGetValue(url, out var code)) throw new ClipperException(code, url);
            return Task.FromResult(new LinkInfo(url, LinkRules.Parse(url).Site, "Title of " + url[^4..], "Uploader", 1_122_000, 18_000_000));
        }

        public async Task<string> DownloadAudioAsync(string url, string folder, Action<double>? progress, CancellationToken cancellation)
        {
            Interlocked.Increment(ref Downloads);
            if (FailDownloads > 0)
            {
                FailDownloads--;
                throw new ClipperException(ErrorCodes.LinkDownloadFailed, "fake: signature extraction failed");
            }
            Directory.CreateDirectory(folder);
            progress?.Invoke(0.4);
            var file = Path.Combine(folder, "download.webm");
            await File.WriteAllTextAsync(file, FakeMedia.Content("link-" + url[^4..], 1_122_000), cancellation);
            return file;
        }

        public Task<bool?> UpdateAsync(CancellationToken cancellation)
        {
            Interlocked.Increment(ref Updates);
            return Task.FromResult<bool?>(UpdateChanges);
        }
    }

    sealed class World : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly FakeRecycleBin Bin;
        public readonly ManualTime Time = new(new DateTimeOffset(2026, 11, 18, 10, 0, 0, TimeSpan.Zero));
        public readonly FakeMedia Media = new();
        public readonly FakeLanguage Language = new();
        public readonly FakeLinks Links = new();
        public readonly List<HostEventDto> Events = [];
        public ClipperEngine Engine;
        public Guid Project;

        public World(bool open = true)
        {
            Bin = new FakeRecycleBin(Temp.Sub("bin"));
            Engine = New();
            Engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Library));
            Project = Engine.CreateProject("Mandalorian", "game-communication").Id;
            if (open) Engine.OpenProject(Project);
            Directory.CreateDirectory(Originals);
        }

        public string Data => Temp.Sub("data");
        public string Library => Temp.Sub("Biblioteca");
        public string Originals => Temp.Sub("Originales");
        public string ProjectFolder => Engine.GetProject(Project).FolderPath;

        public ClipperEngine New()
        {
            var engine = new ClipperEngine(new EngineOptions
            {
                DataDirectory = Data, Time = Time, RecycleBin = Bin,
                Models = TestPc.Models(),
                Sources = new SourcesOptions
                {
                    Media = Media, Language = Language, Links = Links, WatchSettle = TimeSpan.FromMilliseconds(150),
                    OriginRecheck = TimeSpan.FromMilliseconds(200), DiskRetry = TimeSpan.FromMilliseconds(200),
                },
            });
            engine.EventRaised += e => { lock (Events) Events.Add(e); };
            return engine;
        }

        public string Original(string relative, string id, long durationMs = 600_000)
        {
            var path = Path.Combine(Originals, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, FakeMedia.Content(id, durationMs));
            return path;
        }

        public ProjectSourcesDto Sources() => Engine.GetSources(Project);

        /// <summary>Waits until the sources satisfy <paramref name="done"/>.</summary>
        public ProjectSourcesDto WaitFor(Func<ProjectSourcesDto, bool> done, string what, int seconds = 10)
        {
            var until = DateTime.UtcNow.AddSeconds(seconds);
            while (true)
            {
                var sources = Sources();
                if (done(sources)) return sources;
                if (DateTime.UtcNow > until) throw new Exception($"timed out waiting for {what}: " + Describe(sources));
                Thread.Sleep(25);
            }
        }

        public ProjectSourcesDto WaitAllReady(int count) =>
            WaitFor(s => s.Sources.SelectMany(x => x.Items).Count() == count && s.Sources.SelectMany(x => x.Items).All(i => i.State == SourceItemState.Ready),
                $"{count} ready files");

        public void Dispose()
        {
            Engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
            Temp.Dispose();
        }
    }

    static string Describe(ProjectSourcesDto sources) => string.Join("; ", sources.Sources.Select(s =>
        $"{s.Name}[{string.Join(", ", s.Items.Select(i => $"{i.Name}:{i.State}{(i.ErrorCode is null ? "" : "/" + i.ErrorCode)}"))}]"));

    static SourceItemDto Only(ProjectSourcesDto sources) => sources.Sources.Single().Items.Single();

    // ------------------------------------------------------------------ tests

    public static void Register(TestRunner t)
    {
        RegisterReview(t);
        RegisterWeb(t);
        // D235 (170 C): files that left a watched folder, kept, excluded or removed.
        RegisterGone(t);
        t.Add("sources: the language is decided from several pieces, and weak pieces do not count", () =>
        {
            // The S3 measurement on the Tarkov excerpt: the opening reads English at 0.51 (almost no speech).
            var tarkov = LanguageDetection.Decide([new("en", 0.514), new("ru", 0.976), new("ru", 0.996), new("ru", 0.999), new("ru", 1.0)]);
            Assert.Equal("ru", tarkov.Code, "Russian from the pieces with speech");
            Assert.True(!tarkov.Doubtful && tarkov.Agreeing == 4 && tarkov.Counted == 4, "four clear pieces agree: sure");
            var mixed = LanguageDetection.Decide([new("ru", 0.9), new("en", 0.9), new("ru", 0.95), new("en", 0.92), new("ru", 0.91)]);
            Assert.True(mixed.Code == "ru" && mixed.Doubtful, "three against two is «poco seguro»");
            var silent = LanguageDetection.Decide([new("en", 0.514), new("en", 0.51), new(null, 0)]);
            Assert.True(silent.Code == "en" && silent.Doubtful && silent.Counted == 0, "no clear piece: a doubtful guess");
            // My check (D81): an episode with long music stretches has one or two clear pieces.
            var oneClear = LanguageDetection.Decide([new("en", 0.514), new("en", 0.51), new("en", 0.93), new("en", 0.52), new("en", 0.5)]);
            Assert.True(oneClear.Code == "en" && !oneClear.Doubtful && oneClear.Agreeing == 1 && oneClear.Counted == 1, "one clear piece and nothing against it: sure");
            var twoClear = LanguageDetection.Decide([new("en", 0.97), new("en", 0.51), new("en", 0.88), new("en", 0.51), new("en", 0.51)]);
            Assert.True(!twoClear.Doubtful && twoClear.Counted == 2, "two clear pieces that agree: sure");
            var twoAgainstOne = LanguageDetection.Decide([new("ru", 0.9), new("en", 0.9), new("ru", 0.95), new("en", 0.51), new("en", 0.51)]);
            Assert.True(twoAgainstOne.Code == "ru" && twoAgainstOne.Doubtful, "two against one is «poco seguro»");
            var threeOfFour = LanguageDetection.Decide([new("ru", 0.9), new("en", 0.9), new("ru", 0.95), new("ru", 0.91), new("en", 0.51)]);
            Assert.True(threeOfFour.Code == "ru" && !threeOfFour.Doubtful, "three of four clear pieces agree: sure");
            var shortClip = LanguageDetection.Decide([new("es", 0.95)]);
            Assert.True(shortClip.Code == "es" && !shortClip.Doubtful, "a clip with room for one piece can be sure");
            Assert.Equal(5, LanguageDetection.PieceStarts(2400).Count, "five pieces in a 40-minute episode");
            Assert.True(LanguageDetection.PieceStarts(2400).SequenceEqual([225.0, 705.0, 1185.0, 1665.0, 2145.0]), "spread over the audio, not at the start");
            Assert.True(LanguageDetection.PieceStarts(20).SequenceEqual([0.0]), "a short file is one piece");
            Assert.Equal(2, LanguageDetection.PieceStarts(70).Count, "pieces never overlap");
        });

        t.Add("sources: links are accepted from YouTube and Twitch only", () =>
        {
            Assert.Equal(LinkRules.YouTube, LinkRules.Parse("https://www.youtube.com/watch?v=abc").Site, "youtube.com");
            Assert.Equal(LinkRules.YouTube, LinkRules.Parse("youtu.be/abc").Site, "short link without a scheme");
            Assert.Equal(LinkRules.YouTube, LinkRules.Parse("https://m.youtube.com/watch?v=abc").Site, "mobile");
            Assert.Equal(LinkRules.Twitch, LinkRules.Parse("https://www.twitch.tv/videos/123").Site, "Twitch VOD");
            Assert.Equal(LinkRules.Twitch, LinkRules.Parse("https://clips.twitch.tv/Clip").Site, "Twitch clip");
            Assert.Fails(ErrorCodes.LinkUnsupportedSite, () => LinkRules.Parse("https://vimeo.com/1"));
            Assert.Fails(ErrorCodes.LinkUnsupportedSite, () => LinkRules.Parse("https://notyoutube.com/watch"));
            Assert.Fails(ErrorCodes.LinkInvalid, () => LinkRules.Parse("hola que tal"));
            Assert.Fails(ErrorCodes.LinkInvalid, () => LinkRules.Parse("ftp://youtube.com/x"));
        });

        t.Add("sources: yt-dlp's update accepts only checksums signed by its pinned release key (D77)", () =>
        {
            var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures", "yt-dlp-2026.10.26");
            var sums = File.ReadAllBytes(Path.Combine(fixtures, "SHA2-256SUMS"));
            var signature = File.ReadAllBytes(Path.Combine(fixtures, "SHA2-256SUMS.sig"));
            Assert.Equal(YtDlpUpdater.KeyFingerprint, OpenPgp.Fingerprint(YtDlpUpdater.Key), "the embedded key is the pinned one");
            Assert.True(OpenPgp.Verify(YtDlpUpdater.Key, sums, signature), "release 2026.10.26 verifies");
            var tampered = (byte[])sums.Clone();
            tampered[10] ^= 1;
            Assert.True(!OpenPgp.Verify(YtDlpUpdater.Key, tampered, signature), "one changed byte fails");
            Assert.True(!OpenPgp.Verify(YtDlpUpdater.Key, sums, [1, 2, 3]), "garbage is not a signature");
            Assert.Equal("f5389d3698ecde4ef06f4e6b1ce0294fe9ac1396228c8990b8d3416d6d177a7d", YtDlpUpdater.ExpectedHash(sums), "yt-dlp.exe's line");
        });

        t.Add("sources: folders list their video and audio files in natural order, with subfolders", () =>
        {
            using var temp = new TempDir();
            foreach (var name in new[] { "E10.mkv", "E2.mkv", "E1.mp4", "notes.txt", "Extras/Making of.mp3", "cover.jpg" })
            {
                var path = temp.Sub(name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "x");
            }
            // L1: a hidden file is one with Windows' hidden attribute, or on Linux one whose name starts with a dot (how .NET reads
            // «hidden» there; the attribute does not exist).
            var hidden = temp.Sub(OperatingSystem.IsWindows() ? "hidden.mkv" : ".hidden.mkv");
            File.WriteAllText(hidden, "x");
            File.SetAttributes(hidden, FileAttributes.Hidden);
            var files = MediaFiles.Enumerate(temp.Path).Select(f => Path.GetRelativePath(temp.Path, f)).ToList();
            Assert.True(files.SequenceEqual(["E1.mp4", "E2.mkv", "E10.mkv", Path.Combine("Extras", "Making of.mp3")]), "media only, natural order: " + string.Join(",", files));
        });

        t.Add("sources: a file is copied into the project as its audio, identified by content, with its language", () =>
        {
            using var w = new World();
            var original = w.Original("Detrás de las cámaras.mkv", "behind", 1_440_000);
            var added = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [original], null));
            Assert.Equal(1, added.Added.Count, "one source");
            var item = Only(w.WaitAllReady(1));
            var source = w.Sources().Sources.Single();
            Assert.True(source.Kind == SourceKind.File && source.Name == "Detrás de las cámaras" && source.Origin == original, "file source with its provenance");
            Assert.True(item.Language is { Code: "es", Manual: false, Doubtful: false, Agreeing: 5, Counted: 5 }, "detected from five pieces");
            Assert.Equal(5, w.Language.PiecesSeen, "five pieces of a 24-minute file");
            Assert.Equal(1_440_000L, item.DurationMs ?? 0, "duration");
            var sha = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("behind")));
            Assert.Equal(Path.Combine(w.ProjectFolder, "sources", sha + ".flac"), item.AudioPath, "the copy lives in the project, named by its audio");
            Assert.True(File.Exists(item.AudioPath!) && File.Exists(Path.ChangeExtension(item.AudioPath!, ".peaks")), "copy and loudness written");
            Assert.True(File.ReadAllText(original).StartsWith("AUDIO"), "the original is untouched");
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT audio_file FROM source_items;";
                Assert.Equal("sources/" + sha + ".flac", command.ExecuteScalar() as string, "stored relative to the project");
            }
            // The file is marked ready before the job's last step removes its work folder, so the check waits for that step.
            var workSources = w.Temp.Sub(Path.Combine("data", "work", "sources"));
            Assert.True(SpinWait.SpinUntil(() => Directory.GetFileSystemEntries(workSources).Length == 0, TimeSpan.FromSeconds(5)), "nothing left in the work folder");
            File.Delete(original);
            Assert.Equal(SourceItemState.Ready, Only(w.Sources()).State, "the original can go: the copy is enough (D76)");
        });

        t.Add("sources: several files make one source each; other files are skipped and reported", () =>
        {
            using var w = new World();
            var a = w.Original("a.mp4", "a");
            var b = w.Original("b.wav", "b");
            var text = w.Original("readme.txt", "c");
            var added = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [a, b, text], null));
            Assert.Equal(2, added.Added.Count, "two sources");
            Assert.True(added.Skipped.SequenceEqual([text]), "the text file is skipped");
            w.WaitAllReady(2);
            Assert.Fails(ErrorCodes.SourceFileUnsupported, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [text], null)));
            Assert.Fails(ErrorCodes.SourcePathInvalid, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Temp.Sub("missing.mkv")], null)));
        });

        t.Add("sources: a folder is one source with a file per episode; empty and repeated folders are refused", () =>
        {
            using var w = new World();
            var season = Path.Combine(w.Originals, "Temporada 1");
            foreach (var n in new[] { 1, 2, 10 }) w.Original(Path.Combine("Temporada 1", $"S01E{n:00}.mkv"), $"ep{n}");
            w.Original(Path.Combine("Temporada 1", "Extras", "Trailer.mp4"), "trailer");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            var sources = w.WaitAllReady(4);
            var source = sources.Sources.Single();
            Assert.True(source.Kind == SourceKind.Folder && source.Name == "Temporada 1", "folder source");
            Assert.True(source.Items.Select(i => i.Name).SequenceEqual(["Trailer.mp4", "S01E01.mkv", "S01E02.mkv", "S01E10.mkv"]), "natural order with subfolders: "
                + string.Join(",", source.Items.Select(i => i.RelativePath)));
            Assert.Equal("es", source.Language, "the language its files share");
            Assert.Fails(ErrorCodes.SourceDuplicate, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null)));
            Directory.CreateDirectory(Path.Combine(w.Originals, "Vacía"));
            File.WriteAllText(Path.Combine(w.Originals, "Vacía", "notas.txt"), "x");
            Assert.Fails(ErrorCodes.SourceFolderEmpty, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [Path.Combine(w.Originals, "Vacía")], null)));
        });

        t.Add("sources: the same audio is never added twice, whatever its name (sheet case 3)", () =>
        {
            using var w = new World();
            var first = w.Original("S01E03.mkv", "ep3");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [first], null));
            w.WaitAllReady(1);
            // Another container: other bytes, the same decoded audio.
            var copy = Path.Combine(w.Originals, "S01E03 copia.mp4");
            File.WriteAllText(copy, FakeMedia.Content("ep3") + " remuxed");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [copy], null));
            var sources = w.WaitFor(s => s.Sources.Count == 1 && w.Media.Copies == 2, "the copy dropped");
            Assert.Equal("S01E03", sources.Sources.Single().Name, "only the first source stays");
            HostEventDto duplicate;
            lock (w.Events) duplicate = w.Events.Last(e => e.Kind == HostEventKinds.SourcesDuplicate);
            Assert.True(duplicate.Data["name"] == "S01E03 copia.mp4" && duplicate.Data["source"] == "S01E03" && duplicate.Data["item"] == "S01E03.mkv",
                "the user is told where the audio already is");
            // The very same file again is recognized from its bytes, before it is copied.
            File.Copy(first, Path.Combine(w.Originals, "otra vez.mkv"));
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [Path.Combine(w.Originals, "otra vez.mkv")], null));
            w.WaitFor(s => s.Sources.Count == 1 && w.Events.Count(e => e.Kind == HostEventKinds.SourcesDuplicate) == 2, "the identical file dropped");
            Assert.Equal(2, w.Media.Copies, "an identical file is not even copied");
        });

        t.Add("sources: without the audio models a copied file waits for its language, and goes on when they arrive (sheet case 4)", () =>
        {
            using var w = new World();
            w.Language.Ready = false;
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            var waiting = w.WaitFor(s => Only(s).State == SourceItemState.WaitingForModels, "waiting for the models");
            Assert.True(!waiting.LanguageModelsReady && Only(waiting).Language.Code is null && Only(waiting).AudioPath is not null, "copied, language unknown");
            w.Language.Ready = true;
            w.Engine.OpenProject(w.Project); // any kick, as provisioning ending does
            var item = Only(w.WaitAllReady(1));
            Assert.Equal("es", item.Language.Code, "detected once the models are there");
        });

        t.Add("sources: a language chosen by hand is never replaced, and a source's choice applies to all its files", () =>
        {
            using var w = new World();
            w.Language.Ready = false;
            var season = Path.Combine(w.Originals, "T1");
            w.Original(Path.Combine("T1", "E1.mkv"), "e1");
            w.Original(Path.Combine("T1", "E2.mkv"), "e2");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            var sources = w.WaitFor(s => s.Sources.Single().Items.All(i => i.State == SourceItemState.WaitingForModels), "both waiting");
            var source = sources.Sources.Single();
            sources = w.Engine.SetSourceLanguage(w.Project, source.Id, new SourceLanguageRequest("en", source.Items[0].Id));
            Assert.True(sources.Sources.Single().Items[0] is { State: SourceItemState.Ready, Language: { Code: "en", Manual: true } }, "a hand choice makes it ready");
            Assert.True(sources.Sources.Single().LanguageMixed == false && sources.Sources.Single().Language == "en", "one known language so far");
            sources = w.Engine.SetSourceLanguage(w.Project, source.Id, new SourceLanguageRequest("ru", null));
            Assert.True(sources.Sources.Single().Items.All(i => i.Language is { Code: "ru", Manual: true } && i.State == SourceItemState.Ready), "the source's choice applies to all");
            w.Language.Ready = true;
            w.Engine.OpenProject(w.Project);
            Thread.Sleep(300);
            Assert.Equal(0, w.Language.Calls, "no detection runs over a hand choice");
            sources = w.Engine.SetSourceLanguage(w.Project, source.Id, new SourceLanguageRequest(null, null));
            sources = w.WaitFor(s => s.Sources.Single().Items.All(i => i.State == SourceItemState.Ready && i.Language is { Code: "es", Manual: false }), "back to detected");
            Assert.Fails(ErrorCodes.SourceLanguageUnsupported, () => w.Engine.SetSourceLanguage(w.Project, source.Id, new SourceLanguageRequest("xx", null)));
        });

        t.Add("sources: a doubtful detection is marked «poco seguro» and does not block", () =>
        {
            using var w = new World();
            w.Language.Piece = i => i < 3 ? new LanguagePiece("ru", 0.95) : new LanguagePiece("en", 0.93);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("t.mkv", "t")], null));
            var item = Only(w.WaitAllReady(1));
            Assert.True(item.Language is { Code: "ru", Doubtful: true, Agreeing: 3, Counted: 5 }, "three of five: doubtful");
        });

        t.Add("sources: files detected under the first rule follow the current one without listening again (D81)", () =>
        {
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("b.mkv", "b")], null));
            w.WaitAllReady(2);
            var calls = w.Language.Calls;
            // As the first S3 candidate stored them: two clear pieces that agree, marked doubtful; and
            // two clear pieces that disagree, which stay doubtful.
            var items = ProjectStore.ReadSources(w.ProjectFolder).Items.OrderBy(i => i.Name).ToList();
            ProjectStore.UpdateItem(w.ProjectFolder, items[0] with { DetectedLanguage = "en", LanguageDoubtful = true, LanguageAgreeing = 2, LanguageCounted = 2 });
            ProjectStore.UpdateItem(w.ProjectFolder, items[1] with { DetectedLanguage = "en", LanguageDoubtful = true, LanguageAgreeing = 1, LanguageCounted = 2 });
            var shown = w.Sources().Sources.SelectMany(s => s.Items).OrderBy(i => i.Name).ToList();
            Assert.True(shown[0].Language is { Code: "en", Doubtful: false, Agreeing: 2, Counted: 2 }, "agreeing pieces: no longer «poco seguro»");
            Assert.True(shown[1].Language is { Code: "en", Doubtful: true }, "disagreeing pieces: still «poco seguro»");
            Thread.Sleep(300);
            Assert.Equal(calls, w.Language.Calls, "nothing is listened to again");
        });

        t.Add("sources: only the open project is acquired; closing it puts the file back to wait", () =>
        {
            using var w = new World(open: false);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            Thread.Sleep(300);
            Assert.True(Only(w.Sources()).State == SourceItemState.Waiting && w.Media.Copies == 0, "a closed project waits");
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            w.Engine.OpenProject(w.Project);
            w.Media.Copying.Task.Wait(TimeSpan.FromSeconds(10));
            w.Engine.CloseProject(w.Project);
            w.WaitFor(s => Only(s).State == SourceItemState.Waiting, "back to waiting");
            w.Media.Gate = null;
            w.Engine.OpenProject(w.Project);
            w.WaitAllReady(1);
            Assert.Equal(2, w.Media.Copies, "it starts again from the beginning");
        });

        t.Add("sources: removing a source stops its copy and sends its audio to the Recycle Bin", () =>
        {
            using var w = new World();
            var kept = w.Original("kept.mkv", "kept");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [kept], null));
            var ready = Only(w.WaitAllReady(1));
            var keptSource = w.Sources().Sources.Single();
            w.Media.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var copying = w.Original("slow.mkv", "slow");
            var added = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [copying], null));
            w.WaitFor(s => s.Sources.Any(x => x.Items.Any(i => i.State == SourceItemState.Copying)), "copying");
            var after = w.Engine.RemoveSource(w.Project, added.Added.Single());
            Assert.Equal(1, after.Sources.Count, "removed while copying");
            w.Media.Gate.TrySetResult();
            Thread.Sleep(200);
            Assert.True(Directory.GetFiles(Path.Combine(w.ProjectFolder, "sources"), "*.flac").Length == 1, "the stopped copy is never placed");
            w.Engine.RemoveSource(w.Project, keptSource.Id);
            Assert.True(w.Sources().Sources.Count == 0 && !File.Exists(ready.AudioPath!), "the copy is gone from the project");
            Assert.True(w.Bin.Recycled.Count == 1 && Directory.EnumerateFiles(w.Temp.Sub("bin"), "*.flac", SearchOption.AllDirectories).Any(), "and is in the Recycle Bin");
            Assert.True(File.Exists(kept) && File.Exists(copying), "originals are never touched");
            Assert.Fails(ErrorCodes.SourceNotFound, () => w.Engine.RemoveSource(w.Project, keptSource.Id));
        });

        t.Add("sources: a file without audio or an unreachable original fails alone, and can be retried", () =>
        {
            using var w = new World();
            var silent = Path.Combine(w.Originals, "Extras.mkv");
            File.WriteAllText(silent, "VIDEO ONLY");
            var later = w.Original("later.mkv", "later");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [silent, later], null));
            File.Move(later, later + ".away");
            var sources = w.WaitFor(s => s.Sources.All(x => x.Items.All(i => i.State == SourceItemState.Failed)), "both failed");
            Assert.Equal(ErrorCodes.SourceNoAudio, sources.Sources[0].Items[0].ErrorCode, "sheet case 6");
            Assert.Equal(ErrorCodes.SourceOriginUnavailable, sources.Sources[1].Items[0].ErrorCode, "the original is not there");
            File.Move(later + ".away", later);
            w.Engine.RetrySource(w.Project, sources.Sources[1].Id);
            w.WaitFor(s => s.Sources[1].Items[0].State == SourceItemState.Ready, "retried");
        });

        t.Add("sources: a full disk is a page banner; the copy goes on by itself once there is room (sheet case 7)", () =>
        {
            using var w = new World();
            w.Media.FailWith = ErrorCodes.SourceDiskFull;
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            var blocked = w.WaitFor(s => s.BlockingCode == ErrorCodes.SourceDiskFull, "the banner");
            Assert.True(blocked.BlockingArgs.ContainsKey("drive") && Only(blocked).State == SourceItemState.Waiting, "the file waits, not failed");
            w.Media.FailWith = null;
            w.Time.Now += TimeSpan.FromSeconds(1);
            var done = w.WaitAllReady(1);
            Assert.True(done.BlockingCode is null, "the banner goes once it works");
        });

        t.Add("sources: a link is checked first, named by its title and only its audio downloaded", async () =>
        {
            using var w = new World();
            var url = "https://www.youtube.com/watch?v=Qx7b";
            var check = await w.Engine.CheckLinkAsync(url);
            Assert.True(check is { Accepted: true, Site: "youtube", Title: "Title of Qx7b", DurationMs: 1_122_000 }, "accepted with its title");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Link, null, url));
            var source = w.WaitAllReady(1).Sources.Single();
            Assert.True(source.Kind == SourceKind.Link && source.Name == "Title of Qx7b" && source.Origin == url, "named by its title");
            Assert.Equal(1, w.Links.Downloads, "downloaded once");
            Assert.Fails(ErrorCodes.SourceDuplicate, () => w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Link, null, url)));
            w.Links.Refuse["https://www.youtube.com/playlist?list=PL9x"] = ErrorCodes.LinkPlaylist;
            var playlist = await w.Engine.CheckLinkAsync("https://www.youtube.com/playlist?list=PL9x");
            Assert.True(!playlist.Accepted && playlist.RefusalCode == ErrorCodes.LinkPlaylist, "a playlist is refused with its reason");
            var vimeo = await w.Engine.CheckLinkAsync("https://vimeo.com/123");
            Assert.True(!vimeo.Accepted && vimeo.RefusalCode == ErrorCodes.LinkUnsupportedSite, "another site is refused before yt-dlp runs");
        });

        t.Add("sources: a failing link updates yt-dlp once and tries again; updates are rationed (D77)", async () =>
        {
            using var w = new World();
            await w.Engine.CheckLinkAsync("https://youtu.be/aaaa");
            Assert.Equal(1, w.Links.Updates, "the first use of the day checks for an update");
            await w.Engine.CheckLinkAsync("https://youtu.be/bbbb");
            Assert.Equal(1, w.Links.Updates, "not again the same day");
            w.Time.Now += TimeSpan.FromHours(2);
            w.Links.FailDownloads = 1;
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Link, null, "https://youtu.be/cccc"));
            w.WaitAllReady(1);
            Assert.True(w.Links.Updates == 2 && w.Links.Downloads == 2, "a failure updates once and retries");
            w.Links.FailDownloads = 2;
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Link, null, "https://youtu.be/dddd"));
            var failed = w.WaitFor(s => s.Sources.Any(x => x.Items.Any(i => i.State == SourceItemState.Failed)), "a link that keeps failing");
            Assert.Equal(2, w.Links.Updates, "after a failure, at most one update an hour");
            Assert.Equal(ErrorCodes.LinkDownloadFailed, failed.Sources.Last().Items[0].ErrorCode, "the failure is shown on the link");
        });

        t.Add("sources: a range is for a single file or link, at least 2 s inside it; the whole content clears it", () =>
        {
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("t.mkv", "t", 1_122_000)], null));
            var source = w.WaitAllReady(1).Sources.Single();
            var ranged = w.Engine.SetSourceRange(w.Project, source.Id, new SourceRangeRequest(65_000, 1_050_000));
            Assert.Equal(new SourceRangeDto(65_000, 1_050_000), ranged.Sources.Single().Range, "stored");
            Assert.Fails(ErrorCodes.SourceRangeInvalid, () => w.Engine.SetSourceRange(w.Project, source.Id, new SourceRangeRequest(10_000, 11_000)));
            Assert.Fails(ErrorCodes.SourceRangeInvalid, () => w.Engine.SetSourceRange(w.Project, source.Id, new SourceRangeRequest(0, 2_000_000)));
            Assert.True(w.Engine.SetSourceRange(w.Project, source.Id, new SourceRangeRequest(0, 1_122_000)).Sources.Single().Range is null, "the whole content is no range");
            Assert.True(w.Engine.SetSourceRange(w.Project, source.Id, new SourceRangeRequest(null, null)).Sources.Single().Range is null, "cleared");
            var season = Path.Combine(w.Originals, "T1");
            w.Original(Path.Combine("T1", "E1.mkv"), "e1");
            var folder = w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null)).Added.Single();
            Assert.Fails(ErrorCodes.SourceRangeNotAllowed, () => w.Engine.SetSourceRange(w.Project, folder, new SourceRangeRequest(0, 5000)));
        });

        t.Add("sources: the waveform is the copy's loudness in bins between 0 and 1", () =>
        {
            using var w = new World();
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("t.mkv", "t", 60_000)], null));
            var item = Only(w.WaitAllReady(1));
            var wave = w.Engine.GetWaveform(w.Project, item.Id, 300);
            Assert.True(wave.DurationMs == 60_000 && wave.Peaks.Count == 300, "duration and bins");
            Assert.True(wave.Peaks.All(p => p is >= 0 and <= 1) && Math.Abs(wave.Peaks.Max() - 1) < 0.001, "normalized");
        });

        t.Add("sources: a watched folder adds files once they stop changing, and never deletes anything (D78)", () =>
        {
            using var w = new World();
            var season = Path.Combine(w.Originals, "Temporada 1");
            w.Original(Path.Combine("Temporada 1", "S01E01.mkv"), "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            w.WaitAllReady(1);
            w.Original(Path.Combine("Temporada 1", "S01E02.mkv"), "ep2");
            var sources = w.WaitAllReady(2);
            var added = sources.Sources.Single().Items.Single(i => i.Name == "S01E02.mkv");
            Assert.True(added.AddedByWatch, "marked as found by watching");
            // A file moved inside the folder is recognized by content and keeps its row.
            Directory.CreateDirectory(Path.Combine(season, "Vistos"));
            File.Move(Path.Combine(season, "S01E01.mkv"), Path.Combine(season, "Vistos", "S01E01.mkv"));
            sources = w.WaitFor(s => s.Sources.Single().Items.Count == 2
                && s.Sources.Single().Items.Any(i => i.RelativePath == Path.Combine("Vistos", "S01E01.mkv") && i.State == SourceItemState.Ready),
                "the moved file keeps its row at its new place, with no duplicate");
            Assert.Equal(2, w.Media.Copies, "a moved file is not copied again");
            // A deleted file keeps its copy.
            File.Delete(Path.Combine(season, "S01E02.mkv"));
            Thread.Sleep(500);
            Assert.True(w.Sources().Sources.Single().Items.Count == 2 && w.Sources().Sources.Single().Items.All(i => i.State == SourceItemState.Ready), "nothing deleted on its own");
        });

        t.Add("sources: a watched folder that goes away shows it, and is caught up with when it comes back (sheet case 5)", () =>
        {
            using var w = new World();
            var season = Path.Combine(w.Originals, "Temporada 1");
            w.Original(Path.Combine("Temporada 1", "S01E01.mkv"), "ep1");
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.Folder, [season], null));
            w.WaitAllReady(1);
            Directory.Move(season, season + " (desconectada)");
            w.WaitFor(s => s.Sources.Single().OriginUnavailable, "the folder unavailable");
            Assert.Equal(SourceItemState.Ready, Only(w.Sources()).State, "what was copied stays ready");
            File.WriteAllText(Path.Combine(season + " (desconectada)", "S01E02.mkv"), FakeMedia.Content("ep2"));
            Directory.Move(season + " (desconectada)", season);
            var back = w.WaitAllReady(2);
            Assert.True(!back.Sources.Single().OriginUnavailable, "available again, with the new file");
        });

        t.Add("sources: a restart acquires again what was half done and empties the work folder", () =>
        {
            using var w = new World(open: false);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            w.Engine.ShutdownAsync().Wait();
            // The Host died in the middle of the copy: its state stays «Copying», with a staged file.
            var folder = w.ProjectFolder;
            var item = ProjectStore.ReadSources(folder).Items.Single();
            ProjectStore.UpdateItem(folder, item with { State = SourceItemState.Copying });
            var stray = Path.Combine(w.Data, "work", "sources", item.Id.ToString("N"));
            Directory.CreateDirectory(stray);
            File.WriteAllText(Path.Combine(stray, "audio.flac"), "half");
            w.Engine = w.New();
            Assert.True(!Directory.Exists(stray), "the work folder is emptied at start");
            w.Engine.OpenProject(w.Project);
            w.WaitAllReady(1);
            Assert.Equal(1, w.Media.Copies, "copied again from the beginning");
        });

        t.Add("sources: an S2 project gains sources and keeps its template; S2's own reader is unchanged", () =>
        {
            using var w = new World(open: false);
            // The S2 schema: version 2, with its template copy and without the S3, S4 and S5 tables.
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                SqliteStore.Execute(connection, """
                    DROP TABLE deleted_clips; DROP TABLE composed_clips; DROP TABLE extraction_memo;
                    DROP TABLE export_files; DROP TABLE export_numbers; DROP TABLE exports; DROP TABLE clip_edits; DROP TABLE clips; DROP TABLE extractions; DROP TABLE sound_windows;
                    DROP TABLE item_flags; DROP TABLE source_answers; DROP TABLE phrase_labels; DROP TABLE voices;
                    DROP TABLE phrases; DROP TABLE preparations;
                    DROP TABLE source_items; DROP TABLE sources;
                    CREATE TABLE copy (id INTEGER PRIMARY KEY CHECK (id = 1), template_id TEXT NOT NULL, template_name TEXT NOT NULL,
                        version INTEGER NOT NULL, content TEXT NOT NULL, assigned_utc TEXT NOT NULL);
                    INSERT INTO copy SELECT id, template_id, template_name, 1, '[]', assigned_utc FROM project_template;
                    DROP TABLE project_template; ALTER TABLE copy RENAME TO project_template;
                    DELETE FROM schema_migrations WHERE version >= 3;
                    """);
            Assert.Equal(0, w.Sources().Sources.Count, "an S2 project reads with no sources");
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
                Assert.Equal(2, SqliteStore.CurrentVersion(connection), "reading does not migrate it");
            w.Engine.OpenProject(w.Project);
            w.Engine.AddSources(w.Project, new SourceAddRequest(SourceKind.File, [w.Original("a.mkv", "a")], null));
            using (var connection = ProjectStore.OpenForTests(w.ProjectFolder))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT MAX(version) FROM schema_migrations;";
                Assert.Equal((long)ProjectStore.Migrations.Max(m => m.Version), (long)command.ExecuteScalar()!, "upgraded to the current version");
            }
            var categories = w.Engine.GetProjectCategories(w.Project);
            Assert.True(categories.Template is { TemplateId: "game-communication", TemplateDeleted: false, CategoryCount: 18 }, "it keeps its template, as it is now (D83)");
        });

        t.Add("sources: the API adds, lists, changes and removes sources, and streams their events", async () =>
        {
            using var temp = new TempDir();
            var media = new FakeMedia();
            await using var app = TestHost.Build(new EngineOptions
            {
                DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")),
                Models = TestPc.Models(),
                Sources = new SourcesOptions { Media = media, Language = new FakeLanguage(), Links = new FakeLinks() },
            });
            await app.StartAsync();
            using var client = TestHost.Client(app);
            await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, temp.Sub("Library")));
            var project = await client.CreateProjectAsync("Tarkov", "squire-boy");
            await client.OpenProjectAsync(project.Id);
            var events = new List<HostEventDto>();
            using var stop = new CancellationTokenSource();
            var listening = Task.Run(async () =>
            {
                try { await foreach (var e in client.EventsAsync(stop.Token)) lock (events) events.Add(e); }
                catch (OperationCanceledException) { }
            });
            var file = temp.Sub("raid.mp4");
            File.WriteAllText(file, FakeMedia.Content("raid", 1_860_000));
            var added = await client.AddSourcesAsync(project.Id, new SourceAddRequest(SourceKind.File, [file], null));
            var sourceId = added.Added.Single();
            ProjectSourcesDto sources;
            var until = DateTime.UtcNow.AddSeconds(10);
            do
            {
                sources = await client.SourcesAsync(project.Id);
                await Task.Delay(25);
            } while (sources.Sources.Single().Items.Single().State != SourceItemState.Ready && DateTime.UtcNow < until);
            Assert.Equal(SourceItemState.Ready, sources.Sources.Single().Items.Single().State, "acquired through the Host");
            var item = sources.Sources.Single().Items.Single();
            Assert.Equal(100, (await client.WaveformAsync(project.Id, item.Id, 100)).Peaks.Count, "waveform");
            Assert.Equal("ru", (await client.SetSourceLanguageAsync(project.Id, sourceId, new SourceLanguageRequest("ru", null))).Sources.Single().Language, "language");
            Assert.True((await client.SetSourceRangeAsync(project.Id, sourceId, new SourceRangeRequest(5_000, 60_000))).Sources.Single().Range is not null, "range");
            await Assert.FailsAsync(ErrorCodes.SourceRangeInvalid, () => client.SetSourceRangeAsync(project.Id, sourceId, new SourceRangeRequest(5_000, 5_500)));
            var link = await client.CheckLinkAsync("https://www.twitch.tv/videos/1234");
            Assert.True(link.Accepted && link.Site == "twitch", "a link is checked through the Host");
            Assert.Equal(0, (await client.RemoveSourceAsync(project.Id, sourceId)).Sources.Count, "removed");
            await Assert.FailsAsync(ErrorCodes.SourceNotFound, () => client.RemoveSourceAsync(project.Id, sourceId));
            await client.CloseProjectAsync(project.Id);
            await Task.Delay(200);
            stop.Cancel();
            await listening;
            lock (events)
            {
                Assert.True(events.Any(e => e.Kind == HostEventKinds.SourcesChanged && e.Data["project"] == project.Id.ToString("D")), "sources.changed streamed");
                Assert.True(events.Any(e => e.Kind == HostEventKinds.SourcesProgress), "sources.progress streamed");
            }
            await app.StopAsync();
        });
    }
}
