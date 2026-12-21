using System.Buffers.Binary;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Export;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>D251 (180 A): one loudness for the clips. The measurement against BS.1770-4's own reference, the gain rule, and a clip
/// heard and exported levelled while the masters stay as they were cut, switched in Ajustes and per project.</summary>
static class LevelTests
{
    static float[] Sine(double amplitude, double hz, double seconds) =>
        [.. Enumerable.Range(0, (int)(48000 * seconds)).Select(i => (float)(amplitude * Math.Sin(2 * Math.PI * hz * i / 48000)))];

    static short Sample(byte[] pcm, int i) => BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i * 2));

    /// <summary>A Mando file extracted once: «Follow me now» and «Thanks for the help friend» are published (as ExportTests).</summary>
    static Setup Extracted()
    {
        var s = new Setup();
        s.English();
        s.MandoFile("ep1", ExtractionTests.MandoLines());
        s.Engine.StartExtraction(s.Project);
        s.WaitDone();
        return s;
    }

    static string Master(Setup s, ClipDto clip) => Path.Combine(s.W.ProjectFolder, "clips", clip.Id + ".wav");

    static ExportRunDto Export(Setup s, string profile)
    {
        s.Engine.StartExport(s.Project, new ExportRequest(profile, null));
        var until = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var run = s.Engine.GetExportState(s.Project).Run;
            if (run is not null && run.Outcome != ExportOutcome.Running) return run;
            if (DateTime.UtcNow > until) throw new Exception("timed out waiting for the export");
            Thread.Sleep(20);
        }
    }

    public static void Register(TestRunner t)
    {
        t.Add("clip level: BS.1770-4 reads a 1 kHz sine at its level, a short clip as one block, silence as nothing", () =>
        {
            // A full-scale 1 kHz sine reads −3.01 LUFS in mono; at amplitude 0.1 it is 20 dB less.
            var lufs = ClipLevel.IntegratedLufs(Sine(0.1, 1000, 3));
            Assert.True(lufs is double l && Math.Abs(l - -23.0) < 0.1, $"−23 LUFS: {lufs}");
            // Both K-weighting filters: the high-pass takes the low tones down and the shelf lifts the high ones, as research/clip-loudness
            // measures them with filters it designs from their frequencies and Q, not from these coefficients.
            foreach (var (hz, expected) in new[] { (50.0, -27.638), (100.0, -24.836), (5000.0, -19.688) })
            {
                var tone = ClipLevel.IntegratedLufs(Sine(0.1, hz, 3));
                Assert.True(tone is double t && Math.Abs(t - expected) < 0.05, $"{hz} Hz reads {expected} LUFS: {tone}");
            }
            var shortClip = ClipLevel.IntegratedLufs(Sine(0.1, 1000, 0.3));
            Assert.True(shortClip is double sh && Math.Abs(sh - -23.0) < 0.3, $"under 400 ms, one block: {shortClip}");
            // The gates: a second of tone and two of near silence read near the tone (the blocks across the edge count, as BS.1770-4
            // says), not as the average of the three seconds (−27.8).
            var gated = ClipLevel.IntegratedLufs([.. Sine(0.1, 1000, 1), .. Sine(0.00001, 1000, 2)]);
            Assert.True(gated is double g && g > -24.0 && g < -22.9, $"the quiet part is gated out: {gated}");
            Assert.True(ClipLevel.IntegratedLufs(new float[48000]) is null, "silence has no loudness");
            Assert.Equal(0.0, ClipLevel.GainDb(new float[48000]), "silence keeps its level");
            Assert.True(Math.Abs(ClipLevel.PeakDb(Sine(0.5, 1000, 1)) - 20 * Math.Log10(0.5)) < 0.01, "the sample peak");
        });

        t.Add("clip level: to −20 LUFS, at most +24 dB up, never past −1 dBFS, down without limit (sheet 181)", () =>
        {
            Assert.Equal(21.0, ClipLevel.GainDb(-41, -24), "quiet speech is raised to the target");
            Assert.Equal(24.0, ClipLevel.GainDb(-52, -33), "a near-silent sound is raised at most 24 dB");
            Assert.Equal(1.0, ClipLevel.GainDb(-24, -2), "a scream stops where its peak reaches −1 dBFS");
            Assert.Equal(-8.0, ClipLevel.GainDb(-12, -0.5), "a loud clip is taken down");
            Assert.Equal(0.0, ClipLevel.GainDb(null, -20), "silence keeps its level");
            Assert.Equal(0.0, ClipLevel.GainDb(-30, -10, frames: 4000), "a clip under 100 ms keeps its level");
            // Levelled, a quiet tone reaches the target and its peak stays under the ceiling.
            var tone = Sine(0.01, 1000, 2);
            var gain = ClipLevel.GainDb(tone);
            ClipLevel.Apply(tone.AsSpan(), gain);
            Assert.True(ClipLevel.IntegratedLufs(tone) is double after && Math.Abs(after - ClipLevel.TargetLufs) < 0.1, $"at −20 LUFS after {gain} dB");
            Assert.True(ClipLevel.PeakDb(tone) <= ClipLevel.PeakCeilingDb + 0.01, "under −1 dBFS");
        });

        t.Add("clip level: a gain on 16-bit samples is held inside their range", () =>
        {
            var pcm = new byte[6];
            BinaryPrimitives.WriteInt16LittleEndian(pcm, 1000);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(2), -20000);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(4), 30000);
            ClipLevel.Apply(pcm, 6.0206);
            Assert.True(Sample(pcm, 0) == 2000 && Sample(pcm, 1) == short.MinValue && Sample(pcm, 2) == short.MaxValue, "doubled, and held at the ends");
            var same = new byte[] { 1, 2, 3, 4 };
            ClipLevel.Apply(same, 0);
            Assert.True(same.SequenceEqual(new byte[] { 1, 2, 3, 4 }), "0 dB leaves them as they are");
        });

        t.Add("clip level: the Library hears each clip levelled, as Ajustes and the project say, and the master never changes", () =>
        {
            using var s = Extracted();
            var follow = s.Engine.GetClips(s.Project).Clips.Single(c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            var master = Master(s, follow);
            var masterBytes = File.ReadAllBytes(master);
            var expected = ClipLevel.GainDb(ClipperEngine.ReadWavSamples(master));
            Assert.True(expected > 1, $"the test master is quiet, so it is raised: {expected} dB");
            Assert.True(s.Engine.GetProcessingSettings().LevelVolume, "on by default");
            var categories = s.Engine.GetProjectCategories(s.Project);
            Assert.True(categories.LevelVolumeOverride is null && categories.LevelVolumeDefault, "the project follows Ajustes");
            var level = s.Engine.ReadClipLevel(s.Project, follow.Id);
            Assert.True(level.Levelled && level.GainDb == expected, $"the clip's level: {level}");
            var raw = masterBytes[44..];
            var heard = s.Engine.ReadClipAudio(s.Project, follow.Id, 0, 30_000);
            Assert.Equal(raw.Length, heard.Length, "the whole master");
            var factor = ClipLevel.Factor(expected);
            var loud = Enumerable.Range(0, raw.Length / 2).Where(i => Math.Abs(Sample(raw, i)) > 500).Take(50).ToList();
            Assert.True(loud.Count > 0 && loud.All(i => Math.Abs(Sample(heard, i) - Sample(raw, i) * factor) <= 1), "every sample raised by the clip's gain");
            Assert.True(File.ReadAllBytes(master).SequenceEqual(masterBytes), "the master did not change");

            // The project switches it off: the master as it is.
            categories = s.Engine.SetProjectLevel(s.Project, false);
            Assert.True(categories.LevelVolumeOverride == false && categories.LevelVolumeDefault, "the project's own choice");
            Assert.True(s.Engine.ReadClipAudio(s.Project, follow.Id, 0, 30_000).SequenceEqual(raw), "not levelled in this project");
            Assert.True(s.Engine.ReadClipLevel(s.Project, follow.Id) is { Levelled: false, GainDb: 0 }, "no level");
            // It follows Ajustes again, and Ajustes switches it off.
            s.Engine.SetProjectLevel(s.Project, null);
            Assert.True(s.Engine.ReadClipLevel(s.Project, follow.Id).Levelled, "following Ajustes, on");
            s.Engine.SetProcessingSettings(s.Engine.GetProcessingSettings() with { LevelVolume = false });
            Assert.True(!s.Engine.GetProcessingSettings().LevelVolume && !s.Engine.GetProjectCategories(s.Project).LevelVolumeDefault, "Ajustes off");
            Assert.True(s.Engine.ReadClipAudio(s.Project, follow.Id, 0, 30_000).SequenceEqual(raw), "not levelled with Ajustes off");
            // A project can still turn it on for itself.
            s.Engine.SetProjectLevel(s.Project, true);
            Assert.True(s.Engine.ReadClipLevel(s.Project, follow.Id) is { Levelled: true } on && on.GainDb == expected, "on in this project");
            Assert.True(s.Engine.ReadClipAudio(s.Project, follow.Id, 0, 30_000).SequenceEqual(heard), "levelled again, the same as before");
        });

        t.Add("clip level: exports write the clips levelled, a WAV too, and switching it writes the files again (D118)", () =>
        {
            using var s = Extracted();
            var clips = s.Engine.GetClips(s.Project).Clips.Where(c => c.State == ClipState.Published).ToList();
            var gains = clips.Select(c => ClipLevel.GainDb(ClipperEngine.ReadWavSamples(Master(s, c)))).ToList();
            var run = Export(s, "wav-48");
            Assert.True(run.Outcome == ExportOutcome.Done && run.Done == 2, $"done: {run.Outcome} {run.Error}");
            Assert.True(s.W.Encoder.Specs.Single() == "wav:-:48000:" + ClipLevel.Revision, $"a levelled WAV is encoded, not copied: {string.Join(", ", s.W.Encoder.Specs)}");
            Assert.True(s.W.Encoder.Gains.Order().SequenceEqual(gains.Order()) && gains.All(g => g > 1), $"each clip with its own gain: {string.Join(", ", s.W.Encoder.Gains)}");
            var same = s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null)).Sync;
            Assert.True(same is { Changed: 0, Same: 2 }, $"nothing to write again: {same}");

            // Switched off in the project: every file is written again, as the master.
            s.Engine.SetProjectLevel(s.Project, false);
            var changed = s.Engine.PreviewExport(s.Project, new ExportRequest("wav-48", null)).Sync;
            Assert.True(changed is { Changed: 2, Same: 0, Added: 0, Removed: 0 }, $"both files written again: {changed}");
            var encoded = s.W.Encoder.Encoded;
            Assert.True(Export(s, "wav-48").Outcome == ExportOutcome.Done, "exported again");
            Assert.Equal(encoded, s.W.Encoder.Encoded, "WAV 48 kHz is the master again");
            var folder = Path.Combine(s.W.Temp.Sub("Exportaciones"), "Mandalorian", "WAV 48 kHz");
            var follow = clips.Single(c => c.Text.StartsWith("Follow me", StringComparison.Ordinal));
            Assert.True(File.ReadAllBytes(Path.Combine(folder, "Mando_follow1_follow_me_now.wav")).SequenceEqual(File.ReadAllBytes(Master(s, follow))), "the master itself, its name kept");

            // A .cvo carries the gains too.
            s.Engine.SetProjectLevel(s.Project, null);
            s.W.Encoder.Gains.Clear();
            var mando = s.Engine.GetClips(s.Project).Clips.First(c => c.State == ClipState.Published).VoiceId;
            s.Engine.StartExport(s.Project, new ExportRequest("overlay", mando));
            var until = DateTime.UtcNow.AddSeconds(15);
            while (s.Engine.GetExportState(s.Project).Run is not { Outcome: not ExportOutcome.Running } && DateTime.UtcNow < until) Thread.Sleep(20);
            Assert.True(s.Engine.GetExportState(s.Project).Run?.Outcome == ExportOutcome.Done, "the .cvo is written");
            Assert.True(s.W.Encoder.Specs.Last() == EncodeSpec.OverlayOpus.Key + ":" + ClipLevel.Revision && s.W.Encoder.Gains.Order().SequenceEqual(gains.Order()),
                "Overlay's Opus, levelled");
        });
    }
}
