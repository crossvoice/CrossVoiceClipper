using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>M5 (186 A): a step of a project being duplicated, as the Host tells it.</summary>
public sealed record DuplicateProgress(Guid Project, string Stage, int DoneFiles, int TotalFiles, long DoneBytes, long TotalBytes)
{
    public static DuplicateProgress? Of(HostEventDto item)
    {
        long Number(string key) => long.TryParse(item.Data.GetValueOrDefault(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
        return Guid.TryParse(item.Data.GetValueOrDefault("project"), out var project)
            ? new DuplicateProgress(project, item.Data.GetValueOrDefault("stage") ?? "data", (int)Number("done"), (int)Number("total"), Number("doneBytes"), Number("totalBytes"))
            : null;
    }
}
