using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;

namespace CrossVoiceClipper.Tests;

sealed class TestRunner
{
    readonly List<(string Name, Func<Task> Body, string? Only)> _tests = [];

    public void Add(string name, Action body) => _tests.Add((name, () => { body(); return Task.CompletedTask; }, null));
    public void Add(string name, Func<Task> body) => _tests.Add((name, body, null));

    /// <summary>L1: a test of something only Windows has (its Recycle Bin, its volume identities, a file open in another program
    /// blocking a rename). It runs on Windows and is listed as skipped elsewhere; its body still returns early off Windows.</summary>
    public void AddWindows(string name, Action body) => _tests.Add((name, () => { body(); return Task.CompletedTask; }, "Windows"));
    public void AddWindows(string name, Func<Task> body) => _tests.Add((name, body, "Windows"));

    /// <summary>L1: the Linux form of a Windows-only test, where the same property needs another way to happen.</summary>
    public void AddLinux(string name, Action body) => _tests.Add((name, () => { body(); return Task.CompletedTask; }, "Linux"));

    public async Task<int> RunAsync(string[] args)
    {
        var evidence = Option(args, "--evidence");
        // «--shard 2/4» runs every fourth test from the second, so four processes run the whole suite between them at the same time.
        var shard = Option(args, "--shard");
        var filter = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && a != evidence && a != shard);
        var selected = _tests.Where(t => filter is null || t.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        if (shard?.Split('/') is [var part, var parts] && int.TryParse(part, out var which) && int.TryParse(parts, out var count))
            selected = selected.Where((_, i) => i % count == which - 1).ToList();
        var results = new List<object>();
        var failures = 0;
        var skipped = 0;
        foreach (var (name, body, only) in selected)
        {
            if (only is not null && (only == "Windows") != OperatingSystem.IsWindows())
            {
                skipped++;
                Console.WriteLine($"SKIP {name} ({only} only)");
                results.Add(new { name, result = "skip", reason = only + " only" });
                continue;
            }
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
        var passed = selected.Count - failures - skipped;
        Console.WriteLine(skipped == 0
            ? $"{passed} passed, {failures} failed, {selected.Count} total"
            : $"{passed} passed, {failures} failed, {skipped} skipped (for the other OS), {selected.Count} total");
        if (evidence is not null)
        {
            Directory.CreateDirectory(evidence);
            File.WriteAllText(Path.Combine(evidence, "results.json"),
                JsonSerializer.Serialize(new
                {
                    utc = DateTimeOffset.UtcNow, os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                    passed, failed = failures, skipped, results,
                }, new JsonSerializerOptions { WriteIndented = true }));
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

/// <summary>The PC the tests run as: a compatible card, enough memory for the recommended model and a drive with room. Without it an
/// Engine reads the real ones, and on a PC with no card or with less memory it rightly refuses to extract and chooses the smaller model.</summary>
static class TestPc
{
    public static Engine.Application.ModelsOptions Models(Engine.Infrastructure.Models.IGpuProbe? card = null) => new()
    {
        ResumeOnStart = false, Gpu = card ?? new ModelTests.FakeGpu(Engine.Contracts.GpuStatus.Compatible), SystemMemory = () => 34_000_000_000,
        FreeSpace = () => 500_000_000_000,
    };
}

/// <summary>L1: a Host for the tests on the transport this OS has: a unique current-user named pipe on Windows, as the
/// Desktop uses (and as every test did before L1); the loopback transport elsewhere, where named pipes do not exist.</summary>
static class TestHost
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Microsoft.AspNetCore.Builder.WebApplication, string> Pipes = new();

    /// <summary>The program of this test run, which tests start as a fake child process.</summary>
    public static string Exe => Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "CrossVoiceClipper.Tests.exe" : "CrossVoiceClipper.Tests");

    public static Microsoft.AspNetCore.Builder.WebApplication Build(CrossVoiceClipper.Engine.Application.EngineOptions engine)
    {
        if (!OperatingSystem.IsWindows())
            return CrossVoiceClipper.Host.HostApp.Build(new CrossVoiceClipper.Host.ClipperHostOptions { Loopback = true, Engine = engine });
        var pipe = "CrossVoiceClipper.Tests." + Guid.NewGuid().ToString("N");
        var app = CrossVoiceClipper.Host.HostApp.Build(new CrossVoiceClipper.Host.ClipperHostOptions { PipeName = pipe, Engine = engine });
        Pipes.Add(app, pipe);
        return app;
    }

    /// <summary>The client of a started test Host, as the Desktop (Windows) or a loopback client (elsewhere) connects.</summary>
    public static HostClient Client(Microsoft.AspNetCore.Builder.WebApplication app) =>
        CrossVoiceClipper.Host.LoopbackGate.Endpoint(app) is { } loopback ? new HostClient(loopback.Address, loopback.Key)
        : new HostClient(Pipes.TryGetValue(app, out var pipe) ? pipe : throw new InvalidOperationException("not a test Host"));

    /// <summary>A plain HTTP client on the same transport, for requests the typed client never makes.</summary>
    public static HttpClient Raw(Microsoft.AspNetCore.Builder.WebApplication app)
    {
        if (CrossVoiceClipper.Host.LoopbackGate.Endpoint(app) is { } loopback)
        {
            var http = new HttpClient(new SocketsHttpHandler { UseCookies = false, UseProxy = false }) { BaseAddress = loopback.Address };
            http.DefaultRequestHeaders.Add("Cookie", CrossVoiceClipper.Engine.Contracts.ApiInfo.LoopbackCookie(loopback.Address.Port) + "=" + loopback.Key);
            return http;
        }
        var pipe = Pipes.TryGetValue(app, out var name) ? name : throw new InvalidOperationException("not a test Host");
        return new HttpClient(new SocketsHttpHandler
        {
            ConnectCallback = async (_, ct) =>
            {
                var stream = new System.IO.Pipes.NamedPipeClientStream(".", pipe, System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
                await stream.ConnectAsync(ct);
                return stream;
            },
        }) { BaseAddress = new Uri(CrossVoiceClipper.Engine.Contracts.ApiInfo.BaseAddress) };
    }

    /// <summary>A client of a Host that does not exist: a pipe nobody serves (Windows), or a loopback port nothing listens on.</summary>
    public static HostClient Unreachable()
    {
        if (OperatingSystem.IsWindows()) return new HostClient("CrossVoiceClipper.Tests.nobody." + Guid.NewGuid().ToString("N"));
        using var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        probe.Start();
        var port = ((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return new HostClient(new Uri($"http://127.0.0.1:{port}/"), "nobody");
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
