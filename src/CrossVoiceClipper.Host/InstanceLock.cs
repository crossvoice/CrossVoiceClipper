using System.Text.Json;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Host;

/// <summary>L2 (D147, D148 point 2): one Clipper per data folder, whichever client opens it. The Host holds <c>host.lock</c> open
/// with no sharing for its whole life (Windows refuses a second open; on Linux .NET takes an exclusive flock), so the system frees
/// it with the process however it ends. Beside it, <c>host.json</c> says who holds it (<see cref="InstanceNoteDto"/>), written only
/// for the user (0600 on Linux; the user's own data folder on Windows), since a web Host's note carries its launcher secret. The
/// lock file is never deleted: a second Host could otherwise lock a new file while the first still holds the old one.</summary>
public sealed class InstanceLock : IDisposable
{
    readonly FileStream _lock;
    readonly string _dataDirectory;
    bool _published;

    InstanceLock(FileStream held, string dataDirectory)
    {
        _lock = held;
        _dataDirectory = dataDirectory;
    }

    /// <summary>Takes the data folder's lock, waiting up to <paramref name="wait"/> for a Host that is ending (the desktop restarts
    /// its Host after killing the old one). Otherwise <see cref="ErrorCodes.HostDataInUse"/>, with the holder's client in "client"
    /// when its note says.</summary>
    public static InstanceLock Acquire(string dataDirectory, TimeSpan wait)
    {
        Directory.CreateDirectory(dataDirectory);
        var path = Path.Combine(dataDirectory, ClipperInstance.LockFile);
        var deadline = DateTime.UtcNow + wait;
        while (true)
        {
            try
            {
                // Only the user may open it on Linux, so nobody else can hold its lock (review of L2).
                var options = new FileStreamOptions { Mode = FileMode.OpenOrCreate, Access = FileAccess.ReadWrite, Share = FileShare.None };
                if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                return new InstanceLock(new FileStream(path, options), dataDirectory);
            }
            catch (IOException) when (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(100);
            }
            catch (IOException ex)
            {
                var holder = ClipperInstance.ReadNote(dataDirectory)?.Client ?? "";
                throw new ClipperException(ErrorCodes.HostDataInUse, ex.Message, ClipperException.Arg("client", holder), ex);
            }
        }
    }

    /// <summary>Writes who holds the lock, replacing the note in one step.</summary>
    public void Publish(InstanceNoteDto note)
    {
        var target = ClipperInstance.NotePath(_dataDirectory);
        var temporary = target + "." + Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".tmp";
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        if (File.Exists(temporary)) File.Delete(temporary);
        using (var stream = new FileStream(temporary, options))
            JsonSerializer.Serialize(stream, note, HostClient.Json);
        // A launcher reading the old note can hold it for a moment on Windows: a few tries (review of L2).
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                File.Move(temporary, target, overwrite: true);
                break;
            }
            catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && attempt < 20)
            {
                Thread.Sleep(50);
            }
        }
        _published = true;
    }

    public void Dispose()
    {
        try
        {
            // Only this Host's own note goes; a note another Host wrote after a crash stays.
            if (_published && ClipperInstance.ReadNote(_dataDirectory) is { } note && note.ProcessId == Environment.ProcessId)
                File.Delete(ClipperInstance.NotePath(_dataDirectory));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        _lock.Dispose();
    }
}
