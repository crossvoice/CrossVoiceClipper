using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

/// <summary>M5: a copy of a real project duplicated by the Engine, never part of the normal run: <c>--live-duplicate data evidence project
/// [clips]</c>. The project is only read and never opened, so no worker runs. It writes to <c>evidence/duplicate.txt</c> how long the copy
/// takes, how much disk, the longest a trivial call waits meanwhile, whether recognition answers every phrase as in the original and,
/// with <c>clips</c>, whether the Library is the same; then it deletes the copy it made and checks that the original did not change.</summary>
static class LiveDuplicate
{
    public static int Run(string data, string evidence, string projectName, bool clips)
    {
        Directory.CreateDirectory(evidence);
        var log = new StringBuilder();
        void Say(FormattableString line)
        {
            var text = line.ToString(CultureInfo.InvariantCulture);
            Console.WriteLine(text);
            log.AppendLine(text);
        }
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            RecycleBin = new FakeRecycleBin(Path.Combine(data, "..", "bin")),
            Models = new ModelsOptions
            {
                StoreFolder = Path.Combine(data, "store"), ResumeOnStart = false,
                Gpu = new ModelTests.FakeGpu(GpuStatus.Compatible), Installer = new ModelTests.FakeInstaller(), LlmLauncher = new ModelTests.FakeLauncher(),
            },
            Voices = new VoicesOptions { Preparer = new VoiceTests.FakePreparer() },
        });
        var project = engine.ListProjects().Single(p => p.Name == projectName);
        var database = ProjectStore.DatabasePath(project.FolderPath);
        string Sha()
        {
            using var file = File.OpenRead(database);
            return Convert.ToHexString(SHA256.HashData(file));
        }
        string Tree() => string.Join('\n', Directory.EnumerateFiles(project.FolderPath, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(f => new FileInfo(f)).Select(f => FormattableString.Invariant($"{f.FullName} {f.Length} {f.LastWriteTimeUtc.Ticks}")));
        var (sha, tree) = (Sha(), Tree());
        var problems = 0;
        void Check(bool ok, string what)
        {
            if (!ok) problems++;
            Say($"{(ok ? "ok" : "PROBLEM")}: {what}");
        }

        var watch = Stopwatch.StartNew();
        var info = engine.GetDuplicateInfo(project.Id);
        Say($"what it holds, {watch.ElapsedMilliseconds} ms: {info}");
        var drive = new DriveInfo(Path.GetPathRoot(project.FolderPath)!);
        var free = drive.AvailableFreeSpace;
        double longest = 0;
        var stop = false;
        var waiting = new Thread(() =>
        {
            while (!Volatile.Read(ref stop))
            {
                var call = Stopwatch.StartNew();
                engine.GetSettings();
                longest = Math.Max(longest, call.Elapsed.TotalMilliseconds);
                Thread.Sleep(2);
            }
        });
        waiting.Start();
        watch.Restart();
        var copy = engine.DuplicateProject(project.Id, new ProjectDuplicateRequest(projectName + " (live)", true, true, true, clips));
        var took = watch.Elapsed.TotalSeconds;
        Volatile.Write(ref stop, true);
        waiting.Join();
        Say($"duplicated in {took:0.00} s, {(free - drive.AvailableFreeSpace) / 1e6:0} MB less free; a trivial call waited {longest:0} ms at most");
        try
        {
            Say($"the copy: {copy}");
            var before = engine.RecognitionSnapshot(project.Id);
            var after = engine.RecognitionSnapshot(copy.Id);
            Check(before.Count > 0 && before.SequenceEqual(after), $"recognition answers {before.Count} phrases as in the original, {before.Count(p => p.Voice is not null)} of them someone's");
            var (a, b) = (engine.GetClips(project.Id), engine.GetClips(copy.Id));
            if (clips) Check(a.Clips.Count > 0 && a.Clips.Select(c => (c.Id, c.Text, c.State, c.CategoryId, c.VoiceId, c.UndoSteps)).SequenceEqual(b.Clips.Select(c => (c.Id, c.Text, c.State, c.CategoryId, c.VoiceId, c.UndoSteps))),
                $"the same Library of {a.Clips.Count} clips");
            else Check(b.Clips.Count == 0, $"no clips, against {a.Clips.Count}");
            var audio = Directory.EnumerateFiles(Path.Combine(copy.FolderPath, "sources"), "*.flac").ToList();
            Check(audio.All(f => ModelStore.LinkCount(f) > 1) == info.AudioShared, $"{audio.Count} audio copies, shared: {info.AudioShared}");
        }
        finally
        {
            engine.DeleteProject(copy.Id, permanent: true);
        }
        Check(!Directory.Exists(copy.FolderPath) && Sha() == sha && Tree() == tree, "the copy deleted, and the original as it was, file by file");
        File.WriteAllText(Path.Combine(evidence, clips ? "duplicate-clips.txt" : "duplicate.txt"), log.ToString());
        engine.ShutdownAsync().Wait(TimeSpan.FromSeconds(10));
        return problems == 0 ? 0 : 1;
    }
}
