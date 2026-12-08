using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Host;

// CrossVoice Clipper Host: started by the Desktop with
//   --pipe <name> --data <application data folder> [--parent-pid <pid>]
// It serves the local API until the parent process exits or it is stopped.
var pipe = Argument(args, "--pipe") ?? "CrossVoiceClipper.Host";
var data = Path.GetFullPath(Argument(args, "--data") ?? DefaultDataDirectory());
var parent = int.TryParse(Argument(args, "--parent-pid"), out var pid) ? pid : (int?)null;

WebApplication app;
try
{
    app = HostApp.Build(new ClipperHostOptions { PipeName = pipe, Engine = new EngineOptions { DataDirectory = data, Reports = ReportsOptions() } });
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

await app.RunAsync();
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

static string DefaultDataDirectory() =>
    Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrossVoiceClipper");
