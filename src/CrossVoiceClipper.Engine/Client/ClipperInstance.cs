using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Client;

/// <summary>L2 (D147, D148): one Clipper per data folder, whichever client opens it. Its Host holds <c>host.lock</c> in the data
/// folder and writes <c>host.json</c> (<see cref="InstanceNoteDto"/>) beside it. The desktop and the web launcher read the note
/// to say «already open in the other client» (122 A), and a launcher asks a running web Host for a one-time launch address
/// instead of starting a second one.</summary>
public static class ClipperInstance
{
    public const string LockFile = "host.lock";
    public const string NoteFile = "host.json";
    /// <summary>The header with which a launcher proves it read the note (a browser cannot read the user's files).</summary>
    public const string LauncherHeader = "X-Clipper-Launcher";

    public static string NotePath(string dataDirectory) => Path.Combine(dataDirectory, NoteFile);

    public static InstanceNoteDto? ReadNote(string dataDirectory)
    {
        try
        {
            var path = NotePath(dataDirectory);
            if (!File.Exists(path)) return null;
            // Shared for writing and deleting, so the Host can replace the note while it is read.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<InstanceNoteDto>(stream, HostClient.Json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>The Clipper that has the data folder open, when its note is current: a web Host that answers its launcher, or the
    /// desktop's Host process. Null when nothing has it open (a note left by a Clipper that ended does not count).</summary>
    public static async Task<InstanceNoteDto?> FindAsync(string dataDirectory, CancellationToken ct = default)
    {
        var note = ReadNote(dataDirectory);
        if (note is null) return null;
        // Review of L2: a web note counts only while its own process runs and answers its launcher, so a later program on the same
        // port is never taken for Clipper.
        if (!ProcessAlive(note)) return null;
        if (note.Client == InstanceClients.Web) return await AnswersAsync(note, ct).ConfigureAwait(false) ? note : null;
        return note;
    }

    static bool ProcessAlive(InstanceNoteDto note)
    {
        try
        {
            using var process = Process.GetProcessById(note.ProcessId);
            if (process.HasExited) return false;
            // A process with the same number that started at another time is not the Host that wrote the note.
            return Math.Abs((process.StartTime.ToUniversalTime() - note.StartedUtc.UtcDateTime).TotalSeconds) < 5;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return false;
        }
    }

    static HttpClient Control(InstanceNoteDto note)
    {
        var http = new HttpClient(new SocketsHttpHandler { UseProxy = false, UseCookies = false, AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(note.Address!),
            Timeout = TimeSpan.FromSeconds(5),
        };
        http.DefaultRequestHeaders.Add(LauncherHeader, note.Launcher);
        return http;
    }

    /// <summary>Whether the web Host of the note answers its launcher.</summary>
    public static async Task<bool> AnswersAsync(InstanceNoteDto note, CancellationToken ct = default)
    {
        if (note.Address is null || note.Launcher is null) return false;
        try
        {
            using var http = Control(note);
            using var response = await http.GetAsync("control/status", ct).ConfigureAwait(false);
            return response.StatusCode == System.Net.HttpStatusCode.NoContent;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException) { return false; }
    }

    /// <summary>S11.2 (D182): asks the web Host of the note to hand the data folder over to the desktop app, and waits until its process
    /// has ended. False when it keeps it (a tab is open), does not answer, or is still running after <paramref name="limit"/>.</summary>
    public static async Task<bool> HandOverAsync(InstanceNoteDto note, TimeSpan limit, CancellationToken ct = default)
    {
        if (note.Address is null || note.Launcher is null) return false;
        try
        {
            using var http = Control(note);
            using var response = await http.PostAsync("control/handover", null, ct).ConfigureAwait(false);
            if (response.StatusCode != System.Net.HttpStatusCode.Accepted) return false;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException) { return false; }
        var until = DateTime.UtcNow + limit;
        while (ProcessAlive(note))
        {
            if (DateTime.UtcNow > until) return false;
            await Task.Delay(200, ct).ConfigureAwait(false);
        }
        return true;
    }

    /// <summary>A one-time launch address from the web Host of the note.</summary>
    public static async Task<Uri> RequestLaunchAsync(InstanceNoteDto note, CancellationToken ct = default)
    {
        if (note.Address is null || note.Launcher is null)
            throw new HostApiException(new ApiErrorDto(ErrorCodes.HostUnreachable, new Dictionary<string, string>(), "not a web Host's note"));
        try
        {
            using var http = Control(note);
            using var response = await http.PostAsync("control/launch", null, ct).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var launch = await response.Content.ReadFromJsonAsync<LaunchDto>(HostClient.Json, ct).ConfigureAwait(false);
            var address = new Uri(launch!.Launch);
            // Only a launch address of this Host is ever opened (review of L2): never another scheme, host, port or path.
            var host = new Uri(note.Address);
            if (address.Scheme != Uri.UriSchemeHttp || address.Host != "127.0.0.1" || address.Port != host.Port || address.AbsolutePath != "/launch"
                || !address.Query.StartsWith("?code=", StringComparison.Ordinal))
                throw new HttpRequestException("not a launch address of this Host: " + address);
            return address;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or UriFormatException or NullReferenceException)
        {
            throw new HostApiException(new ApiErrorDto(ErrorCodes.HostUnreachable, new Dictionary<string, string>(), ex.Message), ex);
        }
    }

    /// <summary>Opens an address in the user's default browser: the shell on Windows, xdg-open on Linux. False when it could not
    /// be started (no desktop session, no browser).</summary>
    public static bool OpenBrowser(Uri address)
    {
        // For checks: «CROSSVOICE_CLIPPER_NO_BROWSER=1» opens nothing, as a PC without a desktop session does.
        if (Environment.GetEnvironmentVariable("CROSSVOICE_CLIPPER_NO_BROWSER") == "1") return false;
        try
        {
            var info = OperatingSystem.IsWindows()
                ? new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true }
                : new ProcessStartInfo("xdg-open") { UseShellExecute = false, ArgumentList = { address.AbsoluteUri } };
            using var process = Process.Start(info);
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }
}
