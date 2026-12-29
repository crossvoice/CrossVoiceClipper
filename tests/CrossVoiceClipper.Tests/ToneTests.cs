using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Export;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Line = CrossVoiceClipper.Tests.VoiceTests.Line;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>D316: one tone for a character's clips. The measurement and the correction on noise of known colours, the pieces of a composed
/// line, and clips heard and exported evened out while the masters stay as they were cut, switched in Ajustes.</summary>
static class ToneTests
{
    /// <summary>Noise with a tilt: 0 is white, positive is thin (less low end), negative is boomy. The same every time.</summary>
    static float[] Noise(double tilt, double seconds, int seed, double amplitude = 0.05)
    {
        var random = new Random(seed);
        var samples = new float[(int)(48000 * seconds)];
        double low = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            var x = random.NextDouble() * 2 - 1;
            low += 0.05 * (x - low);
            samples[i] = (float)(amplitude * (tilt >= 0 ? x - tilt * low : x * (1 + tilt) - tilt * 4 * low));
        }
        return samples;
    }

    /// <summary>How far two tones are, in dB, over the bands.</summary>
    static double Apart(ClipTone.Tone a, ClipTone.Tone b) => Math.Sqrt(a.Bands.Zip(b.Bands, (x, y) => (x - y) * (x - y)).Average());

    static double Apart(float[] a, float[] b) => Apart(ClipTone.Measure(a), ClipTone.Measure(b));

    static float[] Floats(byte[] pcm) => [.. Enumerable.Range(0, pcm.Length / 2).Select(i => BitConverter.ToInt16(pcm, i * 2) / 32768f)];

    static byte[] Pcm(float[] samples)
    {
        var pcm = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++) BitConverter.TryWriteBytes(pcm.AsSpan(i * 2), (short)Math.Round(samples[i] * 32767));
        return pcm;
    }

    /// <summary>Another audio in a master's place, keeping its header and its length.</summary>
    static void Recolour(string master, float[] samples)
    {
        var bytes = File.ReadAllBytes(master);
        Pcm(samples).AsSpan(0, bytes.Length - 44).CopyTo(bytes.AsSpan(44));
        File.WriteAllBytes(master, bytes);
    }

    static string Master(Setup s, ClipDto clip) => Path.Combine(s.W.ProjectFolder, "clips", clip.Id + ".wav");

    /// <summary>Five phrases of Mando extracted, one scene boomy and the others white.</summary>
    static (Setup S, IReadOnlyList<ClipDto> Clips) Extracted(int scenes = 5)
    {
        var s = new Setup();
        s.English();
        List<Line> lines =
        [
            new(5, 7, "Follow me now", "Mando"), new(10, 12, "Follow the plan", "Mando"), new(15, 17, "Thanks for the help friend", "Mando"),
            new(20, 22, "Follow that ship", "Mando"), new(25, 27, "Follow them home", "Mando"),
        ];
        s.MandoFile("ep1", [.. lines.Take(scenes)]);
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        var clips = s.Engine.GetClips(s.Project).Clips.OrderBy(c => c.StartMs).ToList();
        for (var i = 0; i < clips.Count; i++) Recolour(Master(s, clips[i]), Noise(i == 0 ? -0.9 : 0, 6, 10 + i));
        return (s, clips);
    }

    static byte[] Heard(Setup s, ClipDto clip) => s.Engine.ReadClipAudio(s.Project, clip.Id, 0, 30_000);

    static void EvenTone(Setup s, bool on) => s.Engine.SetProcessingSettings(s.Engine.GetProcessingSettings() with { EvenTone = on });

    static void Export(Setup s, string profile, Guid? voice = null)
    {
        s.Engine.StartExport(s.Project, new ExportRequest(profile, voice));
        s.WaitUntil(() => s.Engine.GetExportState(s.Project).Run is { Outcome: not ExportOutcome.Running }, "the export", 20);
        var run = s.Engine.GetExportState(s.Project).Run!;
        Assert.True(run.Outcome == ExportOutcome.Done, $"exported: {run.Outcome} {run.Error}");
    }

    public static void Register(TestRunner t)
    {
        t.Add("clip tone: a tone does not depend on the volume, nor on the silence around the voice; silence has none", () =>
        {
            var white = Noise(0, 2, 1);
            var loud = white.Select(x => x * 8).ToArray();
            Assert.True(Apart(white, loud) < 0.01, $"the same tone eight times louder: {Apart(white, loud)}");
            float[] padded = [.. new float[48000], .. white, .. new float[48000]];
            var alone = ClipTone.Measure(white);
            var around = ClipTone.Measure(padded);
            Assert.True(Apart(alone, around) < 0.3 && Math.Abs(alone.Frames - around.Frames) <= 6, $"silence does not count: {Apart(alone, around)} dB, {alone.Frames} and {around.Frames} frames");
            Assert.True(alone.Bands.Max() - alone.Bands.Min() < 3, $"white noise is flat: {string.Join(" ", alone.Bands.Select(b => b.ToString("0.0")))}");
            var boomy = ClipTone.Measure(Noise(-0.9, 2, 2));
            Assert.True(boomy.Bands[0] - boomy.Bands[^1] > 15, $"a boomy one leans to the low end: {boomy.Bands[0] - boomy.Bands[^1]:0.0} dB");
            Assert.Equal(0, ClipTone.Measure(new float[96000]).Frames, "silence says nothing");
            Assert.True(ClipTone.GainsDb(ClipTone.Measure(new float[96000]), alone.Bands).All(g => g == 0), "and is left as it is");
        });

        t.Add("clip tone: a character's tone is the median of the clips that say enough, and needs five of them", () =>
        {
            var clips = Enumerable.Range(0, 5).Select(i => ClipTone.Measure(Noise(i == 0 ? -0.9 : 0, 2, 20 + i))).ToList();
            var usual = ClipTone.Usual(clips);
            Assert.True(usual is not null && Apart(new ClipTone.Tone(usual, 1), clips[1]) < 1.5, "one odd scene does not move it");
            Assert.True(ClipTone.Usual(clips.Take(4)) is null, "four are too few");
            var brief = ClipTone.Measure(Noise(0, 0.4, 30));
            Assert.True(brief.Frames < ClipTone.MinFrames && ClipTone.Usual([.. clips.Take(4), brief]) is null, "a very short clip does not count");
        });

        t.Add("clip tone: the correction is held to 12 dB and trusts a short clip less", () =>
        {
            var usual = ClipTone.Measure(Noise(0, 3, 40)).Bands;
            var far = ClipTone.GainsDb(ClipTone.Measure(Noise(-0.99, 6, 41)), usual);
            Assert.True(far.All(g => Math.Abs(g) <= ClipTone.MaxDb) && far.Any(g => Math.Abs(g) > 6), $"at most 12 dB: {far.Min():0.0} to {far.Max():0.0}");
            var brief = ClipTone.GainsDb(ClipTone.Measure(Noise(-0.9, 0.5, 42)), usual);
            var full = ClipTone.GainsDb(ClipTone.Measure(Noise(-0.9, 6, 42)), usual);
            Assert.True(Math.Abs(brief[0]) < 0.75 * Math.Abs(full[0]), $"half a second is corrected less than six: {brief[0]:0.0} and {full[0]:0.0} dB");
        });

        t.Add("clip tone: evening out brings two scenes together, in time and as loud as they were; a clip already there does not change", () =>
        {
            var white = Noise(0, 5, 50);
            var boomy = Noise(-0.9, 5, 51);
            var usual = ClipTone.Measure(white).Bands;
            var evened = ClipTone.Even(boomy, usual);
            Assert.Equal(boomy.Length, evened.Length, "as long as it was");
            Assert.True(Apart(evened, white) < 0.45 * Apart(boomy, white), $"closer: {Apart(boomy, white):0.0} dB before, {Apart(evened, white):0.0} after");
            Assert.True(Math.Abs(ClipLevel.IntegratedLufs(evened)!.Value - ClipLevel.IntegratedLufs(boomy)!.Value) < 0.05, "as loud as it was");
            // Corrected to its own tone, nothing moves: no delay, no seams between the filter's blocks.
            var same = ClipTone.Even(boomy, ClipTone.Measure(boomy).Bands);
            Assert.True(same.Zip(boomy, (a, b) => Math.Abs(a - b)).Max() < 1e-5, "its own tone leaves it sample by sample as it was");
            Assert.True(ClipTone.Even([], usual).Length == 0 && ClipTone.Even(new float[100], usual).All(x => x == 0), "an empty clip and a silent one");
        });

        t.Add("clip tone: each piece of a composed line is evened out on its own, where the line was joined", () =>
        {
            (long StartMs, long EndMs)[] cuts = [(1000, 2500), (700, 730), (4000, 5600)];
            float[][] pieces = [Noise(-0.9, 1.5, 60), Noise(0, 0.03, 61), Noise(0.9, 1.6, 62)];
            var line = Composition.Join(pieces, Composition.CrossfadeMs * 48);
            var stretches = ClipperEngine.Stretches(cuts, line.Length);
            Assert.True(stretches is { Count: 3 } && stretches[0].Start == 0 && stretches[^1].End == line.Length, "they add up to the line");
            Assert.True(stretches![0].End - stretches[1].Start == 480 && stretches[1].End - stretches[2].Start == 480, "each over the 10 ms it was faded into the next");
            var usual = ClipTone.Measure(Noise(0, 3, 63)).Bands;
            var evened = ClipTone.Even(line, usual, stretches);
            float[] First(float[] x) => x[..70000];
            float[] Last(float[] x) => x[^70000..];
            double before = Apart(First(line), Last(line)), after = Apart(First(evened), Last(evened)), whole = Apart(First(ClipTone.Even(line, usual)), Last(ClipTone.Even(line, usual)));
            Assert.True(after < 0.6 * before && after < 0.7 * whole, $"its pieces sound alike: {before:0.0} dB before, {after:0.0} after, {whole:0.0} had it been one clip");
            // The joins stay smooth: with nothing to correct, the line comes back as it was.
            var flat = Noise(0, 3.09, 64);
            (long, long)[] halves = [(0, 1550), (0, 1550)];
            var joined = ClipperEngine.Stretches(halves, flat.Length)!;
            Assert.True(ClipperEngine.Stretches([(0, 1550), (0, 2550)], flat.Length) is null, "pieces that do not add up: evened out as one clip");
            Assert.True(ClipperEngine.Stretches([(0, 3090)], flat.Length) is null && ClipperEngine.Stretches(null, 10) is null, "one piece is the whole clip");
            var again = ClipTone.Even(flat, ClipTone.Measure(flat).Bands, joined);
            var seam = joined[1].Start;
            double Energy(float[] x) => x.AsSpan(seam, 480).ToArray().Sum(v => (double)v * v);
            Assert.True(Math.Abs(10 * Math.Log10(Energy(again) / Energy(flat))) < 1, "no dip or bump where they join");
        });

        t.Add("clip tone: off by default; on in Ajustes, the Library hears a character's clips alike, and the masters never change", () =>
        {
            var (s, clips) = Extracted();
            using var _ = s;
            Assert.True(clips.Count == 5 && !s.Engine.GetProcessingSettings().EvenTone, $"off by default: {clips.Count} clips");
            var masters = clips.ToDictionary(c => c.Id, c => File.ReadAllBytes(Master(s, c)));
            var before = clips.Select(c => Heard(s, c)).ToList();
            EvenTone(s, true);
            Assert.True(s.Engine.GetProcessingSettings().EvenTone, "stored");
            var after = clips.Select(c => Heard(s, c)).ToList();
            Assert.True(after.Select(a => a.Length).SequenceEqual(before.Select(b => b.Length)), "as long as they were");
            double far = Apart(Floats(before[0]), Floats(before[1])), near = Apart(Floats(after[0]), Floats(after[1]));
            Assert.True(near < 0.6 * far, $"the boomy scene comes to the others: {far:0.0} dB before, {near:0.0} after");
            var lufs = ClipLevel.IntegratedLufs(Floats(after[0]))!.Value;
            Assert.True(Math.Abs(lufs - ClipLevel.TargetLufs) < 0.3, $"and is levelled as before: {lufs}");
            // Piece by piece, the same audio.
            Assert.True(s.Engine.ReadClipAudio(s.Project, clips[0].Id, 500, 700).SequenceEqual(after[0][(500 * 96)..(1200 * 96)]), "a piece of it");
            Assert.True(s.Engine.ReadClipAudio(s.Project, clips[0].Id, 60_000, 700).Length == 0, "nothing past its end");
            Assert.True(clips.All(c => File.ReadAllBytes(Master(s, c)).SequenceEqual(masters[c.Id])), "the masters did not change");
            // Without levelling, it is as loud as its master.
            s.Engine.SetProjectLevel(s.Project, false);
            var own = ClipLevel.IntegratedLufs(ClipperEngine.ReadWavSamples(Master(s, clips[0])))!.Value;
            Assert.True(Math.Abs(ClipLevel.IntegratedLufs(Floats(Heard(s, clips[0])))!.Value - own) < 0.1, "evened out in tone only");
            s.Engine.SetProjectLevel(s.Project, null);
            EvenTone(s, false);
            Assert.True(clips.Select(c => Heard(s, c)).Zip(before, (a, b) => a.SequenceEqual(b)).All(x => x), "switched off, as before");
        });

        t.Add("clip tone: a character's tone stays while its clips have not doubled, and with fewer than five nothing changes", () =>
        {
            var (s, clips) = Extracted();
            using var _ = s;
            EvenTone(s, true);
            var heard = Heard(s, clips[0]);
            var mando = clips[0].VoiceId!.Value;
            var key = $"tone:{mando:N}";
            var kept = ProjectStore.ReadSetting(s.W.ProjectFolder, key);
            Assert.True(kept is not null, "kept with the project");
            // Every other clip sounds of another scene now, but there are not twice as many.
            foreach (var clip in clips.Skip(1)) Recolour(Master(s, clip), Noise(0.9, 6, 99));
            Assert.True(Heard(s, clips[0]).SequenceEqual(heard) && ProjectStore.ReadSetting(s.W.ProjectFolder, key) == kept, "the same tone");
            var tone = new ClipperEngine.UsualTone(5, new double[ClipTone.Bands]);
            Assert.True(tone.Enough(9) && !tone.Enough(10), "taken again with twice the clips");
            Assert.True((tone with { Clips = ClipTone.MaxClips }).Enough(100_000), "and no more from 200 on");

            var (few, four) = Extracted(4);
            using var __ = few;
            var before = Heard(few, four[0]);
            EvenTone(few, true);
            Assert.True(four.Count == 4 && Heard(few, four[0]).SequenceEqual(before), "four clips are no usual tone");
        });

        t.Add("clip tone: while it is measured, a clip can be deleted and a rename waits; playing does not count the clips each time", () =>
        {
            var (s, clips) = Extracted();
            using var _ = s;
            EvenTone(s, true);
            Task? renamed = null;
            var waited = false;
            var gate = new object();
            var last = clips[4];
            s.Engine.WhileMeasuringTone = path =>
            {
                lock (gate)
                {
                    if (renamed is not null || !path.EndsWith(last.Id + ".wav", StringComparison.Ordinal)) return;
                    // Its master is open here.
                    s.Engine.RejectClip(s.Project, last.Id);
                    s.Engine.DeleteClips(s.Project, new ClipIdsRequest([last.Id]));
                    renamed = Task.Run(() => s.Engine.RenameProject(s.Project, "Otro nombre"));
                    waited = !renamed.Wait(300);
                }
            };
            var heard = Heard(s, clips[0]);
            s.Engine.WhileMeasuringTone = null;
            Assert.True(waited && renamed!.Wait(5000), "the rename waited for the measurement, and was done");
            Assert.True(s.Engine.GetClips(s.Project).Clips.Count == 4 && heard.Length > 0, "the clip was deleted, and the other one heard");

            var counts = ProjectStore.ToneClipCounts;
            for (var i = 0; i < 20; i++) Heard(s, clips[i % 4]);
            Assert.True(ProjectStore.ToneClipCounts - counts <= 1, $"counted {ProjectStore.ToneClipCounts - counts} times in 20 plays");
        });

        t.Add("clip tone: a clip is heard and exported alike though its character's tone cannot be stored", () =>
        {
            var (s, clips) = Extracted();
            using var _ = s;
            var plain = Heard(s, clips[0]);
            EvenTone(s, true);
            var database = ProjectStore.DatabasePath(s.W.ProjectFolder);
            // Nothing can be stored in the project, and everything can be read.
            File.SetAttributes(database, FileAttributes.ReadOnly);
            try
            {
                var heard = Heard(s, clips[0]);
                Assert.True(!heard.SequenceEqual(plain) && heard.Length == plain.Length, "heard with its tone evened out");
                Assert.True(ProjectStore.ReadSetting(s.W.ProjectFolder, $"tone:{clips[0].VoiceId!.Value:N}") is null, "which was not stored");
            }
            finally { File.SetAttributes(database, FileAttributes.Normal); }
            Export(s, "wav-48");
            var follow = clips.Single(c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            Assert.True(File.ReadAllBytes(Path.Combine(s.W.Temp.Sub("Exportaciones"), "Mandalorian", "WAV 48 kHz", "Mando_follow1_follow_me_now.wav"))[48..].SequenceEqual(Heard(s, follow)),
                "and exported so");
        });

        t.Add("clip tone: exports write what the Library plays, and switching it writes the files again (D118)", () =>
        {
            var (s, clips) = Extracted();
            using var _ = s;
            var published = clips.Where(c => c.State == ClipState.Published).ToList();
            Export(s, "wav-48");
            EvenTone(s, true);
            var changed = s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null)).Sync;
            Assert.True(changed is { Same: 0, Added: 0, Removed: 0 } && changed.Changed == published.Count, $"every file again: {changed}");
            Export(s, "wav-48");
            var folder = Path.Combine(s.W.Temp.Sub("Exportaciones"), "Mandalorian", "WAV 48 kHz");
            var follow = published.Single(c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            // The fake encoder writes «wav:» and then the file it was given: a 44-byte header and the samples.
            byte[] Written() => File.ReadAllBytes(Path.Combine(folder, "Mando_follow1_follow_me_now.wav"));
            Assert.True(Written()[48..].SequenceEqual(Heard(s, follow)), "what is exported is what is heard, under the same name");
            var same = s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null)).Sync;
            Assert.True(same is { Changed: 0 } && same.Same == published.Count, $"nothing to write again: {same}");
            // Without levelling a WAV 48 kHz is the master itself, unless its tone is evened out.
            s.Engine.SetProjectLevel(s.Project, false);
            Export(s, "wav-48");
            Assert.True(Written()[48..].SequenceEqual(Heard(s, follow)) && !Written()[48..].SequenceEqual(File.ReadAllBytes(Master(s, follow))[44..]), "not the master's copy");
            EvenTone(s, false);
            Export(s, "wav-48");
            Assert.True(Written().SequenceEqual(File.ReadAllBytes(Master(s, follow))), "the master again");
            // The .cvo too, and nothing is left behind.
            EvenTone(s, true);
            s.W.Encoder.Specs.Clear();
            Export(s, "overlay", follow.VoiceId);
            Assert.True(s.W.Encoder.Specs.Single() == EncodeSpec.OverlayOpus.Key, $"Overlay's Opus: {string.Join(", ", s.W.Encoder.Specs)}");
            var work = Path.Combine(s.W.Temp.Path, "data", "work", "export");
            Assert.True(!Directory.Exists(work) || Directory.GetFileSystemEntries(work).Length == 0, "no temporary files left");
        });
    }
}
