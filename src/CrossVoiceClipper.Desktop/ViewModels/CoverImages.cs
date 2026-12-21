using System.IO;
using System.Net.Http;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>D254 (183 A): the projects' covers read from the Host, kept while their key is the same, so a list that refreshes does not
/// blink. Used on the interface's thread.</summary>
public sealed class CoverImages(Func<Guid, Task<byte[]>> read)
{
    /// <summary>A cover shows at 96 at most, 240 pixels at 250 %.</summary>
    const int Pixels = 256;
    /// <summary>A cover that could not be read (the Host starting again) is asked for again by a later refresh, not by its own answer.</summary>
    static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(3);

    readonly Dictionary<Guid, (string Key, ImageSource? Image, DateTime Read)> _images = [];
    readonly Dictionary<(Guid Id, string Key), Task> _reading = [];

    /// <summary>The project's cover when it is already read. Otherwise it is read now, <paramref name="ready"/> is called when it arrives,
    /// and an older cover of the same project shows meanwhile.</summary>
    public ImageSource? Of(ProjectDto project, Action ready)
    {
        if (project.Cover is not { } key)
        {
            _images.Remove(project.Id);
            return null;
        }
        var known = _images.TryGetValue(project.Id, out var kept);
        if (known && kept.Key == key && (kept.Image is not null || DateTime.UtcNow - kept.Read < RetryAfter)) return kept.Image;
        _ = ReadThenAsync(project.Id, key, ready);
        return known ? kept.Image : null;
    }

    async Task ReadThenAsync(Guid id, string key, Action ready)
    {
        if (!_reading.TryGetValue((id, key), out var running)) running = _reading[(id, key)] = ReadAsync(id, key);
        await running;
        ready();
    }

    async Task ReadAsync(Guid id, string key)
    {
        // Never finished before its caller has it in the table.
        await Task.Yield();
        ImageSource? image = null;
        try
        {
            var png = await read(id);
            image = await Task.Run(() => CoverImaging.Thumbnail(png, Pixels));
        }
        // A cover that cannot be read leaves the initials.
        catch (Exception ex) when (ex is HostApiException or HttpRequestException or IOException) { }
        _images[id] = (key, image, DateTime.UtcNow);
        _reading.Remove((id, key));
    }
}
