using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Host;

/// <summary>The Host's command line (Program.cs only calls this; the tests run it in their own process, review of L2).
/// <list type="bullet">
/// <item>The Windows desktop starts it with <c>--pipe &lt;name&gt; --data &lt;application data folder&gt; [--parent-pid &lt;pid&gt;]</c>, and it
/// serves the local API until the parent process exits or it is stopped.</item>
/// <item>L1 (D140): with <c>--web</c>, and always on Linux, it serves the API on loopback HTTP instead (127.0.0.1, a port the system
/// picks, a per-start key) and writes one JSON line on its output with the address and a launch address for a browser:
/// <c>{"web":"http://127.0.0.1:41234/","launch":"http://127.0.0.1:41234/launch?code=…"}</c>.</item>
/// <item>L2 (D141, D144, D148): a web Host serves the web client from «web» beside it (<c>--web-root</c> names another build), and
/// stops by itself after 10 seconds without a tab and without work (D154, D168) (<c>--stay</c> keeps it running). The launch address works once, for
/// 60 s. <c>--open</c> is the launcher: when a web Host already has the data folder, it opens a new tab of it and exits; when the
/// desktop has it, it says so and exits with code 4; otherwise it becomes the Host and opens the default browser.</item>
/// </list></summary>
public static class HostProgram
{
    public static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter error, TimeSpan? idleOverride = null)
    {
        var web = args.Contains("--web") || !OperatingSystem.IsWindows();
        var open = args.Contains("--open");
        var pipe = web ? null : Argument(args, "--pipe") ?? "CrossVoiceClipper.Host";
        var data = Path.GetFullPath(Argument(args, "--data") ?? DefaultDataDirectory());
        var parent = int.TryParse(Argument(args, "--parent-pid"), out var pid) ? pid : (int?)null;

        if (args.Contains("--saved-language"))
        {
            // S11.3 (D185): the Linux package's install.sh and uninstall.sh speak Clipper's saved language; the shell has no sqlite3, so
            // the package's own Host reads it, read-only, and prints «es», «en» or an empty line. It starts nothing.
            output.WriteLine(SavedLanguage.Read(data) ?? "");
            output.Flush();
            return 0;
        }

        if (open && web && await OpenRunningAsync(data, output, error) is { } handled) return handled;

        WebApplication app;
        try
        {
            app = HostApp.Build(new ClipperHostOptions
            {
                PipeName = pipe,
                Loopback = web,
                Engine = new EngineOptions { DataDirectory = data, Reports = ReportsOptions() },
                WebRoot = Argument(args, "--web-root") ?? Path.Combine(AppContext.BaseDirectory, "web"),
                IdleStop = web && !args.Contains("--stay") ? idleOverride ?? IdleStop() : null,
            });
        }
        catch (ClipperException ex) when (ex.Code == ErrorCodes.HostDataInUse && open && web)
        {
            // Another Host took the data folder while this one was starting: open that one instead, once its note is written (two
            // quick clicks on the shortcut, review of L2).
            for (var attempt = 0; attempt < 25; attempt++)
            {
                if (await OpenRunningAsync(data, output, error) is { } opened) return opened;
                await Task.Delay(200);
            }
            WriteStartupError(data, new ApiErrorDto(ex.Code, ex.Args, ex.Detail));
            error.WriteLine(InUseMessage(ex.Args.GetValueOrDefault("client")));
            return HostExitCodes.StartupError;
        }
        catch (ClipperException ex)
        {
            // The Engine could not start (for example a database from a newer Clipper, or the data folder in use). Leave the typed
            // error where the Desktop looks for it, since there is no API to report it.
            WriteStartupError(data, new ApiErrorDto(ex.Code, ex.Args, ex.Detail));
            if (ex.Code == ErrorCodes.HostDataInUse) error.WriteLine(InUseMessage(ex.Args.GetValueOrDefault("client")));
            return HostExitCodes.StartupError;
        }

        // Disposed at the end, so the data folder's lock and note go with the Host (review of L2).
        await using var running = app;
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
        var gate = app.Services.GetRequiredService<LoopbackGate>();
        // S11.2 (my check of 0.21.1): one launch address, printed and, with --open, opened. A second one nobody used kept the Host
        // «waiting for a browser» for 60 s, so it refused the desktop's hand-over (D182) and its own idle stop for that long.
        var launch = gate.NewLaunch(endpoint.Address);
        output.WriteLine(JsonSerializer.Serialize(new { web = endpoint.Address.ToString(), launch = launch.ToString() }));
        output.Flush();
        if (open && !ClipperInstance.OpenBrowser(launch))
            error.WriteLine("No browser could be opened; use the launch address above within 60 seconds.");
        await app.WaitForShutdownAsync();
        return 0;
    }

    /// <summary>L2: the launcher's part when a Clipper already has the data folder. Null when none has it.</summary>
    static async Task<int?> OpenRunningAsync(string data, TextWriter output, TextWriter error)
    {
        var note = await ClipperInstance.FindAsync(data);
        if (note is null) return null;
        if (note.Client == InstanceClients.Desktop)
        {
            error.WriteLine(InUseMessage(InstanceClients.Desktop));
            return HostExitCodes.DataInUse;
        }
        try
        {
            var launch = await ClipperInstance.RequestLaunchAsync(note);
            output.WriteLine(JsonSerializer.Serialize(new { web = note.Address, launch = launch.ToString() }));
            output.Flush();
            if (!ClipperInstance.OpenBrowser(launch)) error.WriteLine("No browser could be opened; use the launch address above within 60 seconds.");
            return 0;
        }
        catch (HostApiException ex)
        {
            error.WriteLine(ex.Message);
            return HostExitCodes.StartupError;
        }
    }

    /// <summary>D144, D148 point 5, D154, D168: 10 seconds (5 minutes until L3.1, 30 s until L3.6); for checks, «CROSSVOICE_CLIPPER_IDLE_SECONDS» gives another time.</summary>
    static TimeSpan IdleStop() =>
        int.TryParse(Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_IDLE_SECONDS"), out var seconds) && seconds > 0
            ? TimeSpan.FromSeconds(seconds) : TimeSpan.FromSeconds(10);

    static string InUseMessage(string? client) => client == InstanceClients.Desktop
        ? "CrossVoice Clipper is already open in the desktop app with this data folder."
        : "CrossVoice Clipper is already open with this data folder.";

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

    /// <summary>S10: reports go to CrossVoice Overlay's reporting service; «CROSSVOICE_CLIPPER_REPORTS_ADDRESS» names another one (an http or
    /// https address) for fixtures and my checks.</summary>
    static ReportsOptions ReportsOptions() =>
        Uri.TryCreate(Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_REPORTS_ADDRESS"), UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? new ReportsOptions { Endpoint = uri }
            : new ReportsOptions();

    static string? Argument(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    /// <summary>On Linux .NET's local application data is XDG's data folder (~/.local/share), which a new user may not have yet.</summary>
    static string DefaultDataDirectory() =>
        Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_DATA") is { Length: > 0 } chosen ? chosen
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "CrossVoiceClipper");
}
