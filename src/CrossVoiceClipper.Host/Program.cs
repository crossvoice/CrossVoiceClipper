using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Host;

// CrossVoice Clipper Host. The Windows desktop starts it with
//   --pipe <name> --data <application data folder> [--parent-pid <pid>]
// and it serves the local API until the parent process exits or it is stopped.
// L1 (D140): with --web, and always on Linux, it serves the API on loopback HTTP instead (127.0.0.1, a port the system
// picks, a per-start key) and writes one JSON line on its output with the address and the launch address that hands the key
// to a browser once: {"web":"http://127.0.0.1:41234/","launch":"http://127.0.0.1:41234/launch?key=…"}.
var web = args.Contains("--web") || !OperatingSystem.IsWindows();
var pipe = web ? null : Argument(args, "--pipe") ?? "CrossVoiceClipper.Host";
var data = Path.GetFullPath(Argument(args, "--data") ?? DefaultDataDirectory());
var parent = int.TryParse(Argument(args, "--parent-pid"), out var pid) ? pid : (int?)null;

WebApplication app;
try
{
    app = HostApp.Build(new ClipperHostOptions
    {
        PipeName = pipe,
        Loopback = web,
        Engine = new EngineOptions { DataDirectory = data, Reports = ReportsOptions() },
    });
}
catch (ClipperException ex)
{
    // The Engine could not start (for example a database from a newer Clipper). Leave the
    // typed error where the Desktop looks for it, since there is no API to report it.
    WriteStartupError(data, new ApiErrorDto(ex.Code, ex.Args, ex.Detail));
    return HostExitCodes.StartupError;
}

if (parent is not null)
{
    // The Host lives as long as the Desktop that started it.
    _ = Task.Run(async () =>
    {
        try
        {
            using var process = Process.GetProcessById(parent.Value);
            await process.WaitForExitAsync();
        }
        catch (ArgumentException)
        {
            // The parent is already gone.
        }
        await app.StopAsync();
    });
}

if (!web)
{
    await app.RunAsync();
    return 0;
}
await app.StartAsync();
var endpoint = LoopbackGate.Endpoint(app)!;
Console.Out.WriteLine(JsonSerializer.Serialize(new { web = endpoint.Address.ToString(), launch = endpoint.Launch.ToString() }));
Console.Out.Flush();
await app.WaitForShutdownAsync();
return 0;

static void WriteStartupError(string data, ApiErrorDto error)
{
    try
    {
        var folder = Path.Combine(data, "diagnostics");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, HostExitCodes.StartupErrorFile), JsonSerializer.Serialize(error, HostClient.Json));
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
}

// S10: reports go to CrossVoice Overlay's reporting service; «CROSSVOICE_CLIPPER_REPORTS_ADDRESS» names another one (an http or
// https address) for fixtures and my checks.
static ReportsOptions ReportsOptions() =>
    Uri.TryCreate(Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_REPORTS_ADDRESS"), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
        ? new ReportsOptions { Endpoint = uri }
        : new ReportsOptions();

static string? Argument(string[] args, string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

// On Linux .NET's local application data is XDG's data folder (~/.local/share), which a new user may not have yet.
static string DefaultDataDirectory() =>
    Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "CrossVoiceClipper");
