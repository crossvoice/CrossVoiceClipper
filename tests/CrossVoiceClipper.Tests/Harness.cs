using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;

namespace CrossVoiceClipper.Tests;

sealed class TestRunner
{
    readonly List<(string Name, Func<Task> Body)> _tests = [];

    public void Add(string name, Action body) => _tests.Add((name, () => { body(); return Task.CompletedTask; }));
    public void Add(string name, Func<Task> body) => _tests.Add((name, body));

    public async Task<int> RunAsync(string[] args)
    {
        var evidence = Option(args, "--evidence");
        var filter = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && a != evidence);
        var selected = _tests.Where(t => filter is null || t.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        var results = new List<object>();
        var failures = 0;
        foreach (var (name, body) in selected)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                await body();
                Console.WriteLine($"PASS {name} ({watch.ElapsedMilliseconds} ms)");
                results.Add(new { name, result = "pass", ms = watch.ElapsedMilliseconds });
            }
            catch (Exception ex)
            {
                failures++;
                Console.WriteLine($"FAIL {name}: {ex.GetType().Name}: {ex.Message}");
                results.Add(new { name, result = "fail", ms = watch.ElapsedMilliseconds, error = ex.ToString() });
            }
        }
        Console.WriteLine($"{selected.Count - failures} passed, {failures} failed, {selected.Count} total");
        if (evidence is not null)
        {
            Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence, "results.json"),
                JsonSerializer.Serialize(new { utc = DateTimeOffset.UtcNow, passed = selected.Count - failures, failed = failures, results },
                    new JsonSerializerOptions { WriteIndented = true }));
        }
        return failures == 0 ? 0 : 1;
    }

    static string? Option(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}

static class Assert
{
    public static void True(bool condition, string message)
    {
        if (!condition) throw new Exception("Expected: " + message);
    }

    public static void Equal<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{what}: expected «{expected}», got «{actual}»");
    }

    public static ClipperException Fails(string code, Action action)
    {
        try { action(); }
        catch (ClipperException ex)
        {
            if (ex.Code != code) throw new Exception($"Expected error {code}, got {ex.Code} ({ex.Detail})");
            return ex;
        }
        throw new Exception($"Expected error {code}, but the call succeeded");
    }

    public static async Task<ClipperException> FailsAsyncCore(string code, Func<Task> action)
    {
        try { await action(); }
        catch (ClipperException ex)
        {
            if (ex.Code != code) throw new Exception($"Expected error {code}, got {ex.Code} ({ex.Detail})");
            return ex;
        }
        throw new Exception($"Expected error {code}, but the call succeeded");
    }

    public static async Task<HostApiException> FailsAsync(string code, Func<Task> action)
    {
        try { await action(); }
        catch (HostApiException ex)
        {
            if (ex.Code != code) throw new Exception($"Expected API error {code}, got {ex.Code} ({ex.Error.Detail})");
            return ex;
        }
        throw new Exception($"Expected API error {code}, but the call succeeded");
    }
}

/// <summary>A temporary folder deleted at the end of the test.</summary>
sealed class TempDir : IDisposable
{
    public TempDir()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "crossvoice-clipper-tests", Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }
    public string Sub(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
                return;
            }
            catch (IOException) { Thread.Sleep(100); }
            catch (UnauthorizedAccessException) { Thread.Sleep(100); }
        }
    }
}

sealed class ManualTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>A Recycle Bin that moves folders into a «bin» folder of the test, so tests never
/// touch the real Windows Recycle Bin.</summary>
sealed class FakeRecycleBin(string bin) : IRecycleBin
{
    public RecycleCapacity Capacity { get; set; } = new(true, null, null);
    public List<string> Recycled { get; } = [];

    public RecycleCapacity Check(string folder, long sizeBytes) => Capacity;

    public void Recycle(string folder)
    {
        Directory.CreateDirectory(bin);
        Directory.Move(folder, System.IO.Path.Combine(bin, System.IO.Path.GetFileName(folder) + "-" + Recycled.Count));
        Recycled.Add(folder);
    }

    public void RecycleFiles(IReadOnlyList<string> files)
    {
        Directory.CreateDirectory(bin);
        foreach (var file in files)
        {
            File.Move(file, System.IO.Path.Combine(bin, System.IO.Path.GetFileName(file) + "-" + Recycled.Count));
            Recycled.Add(file);
        }
    }
}
