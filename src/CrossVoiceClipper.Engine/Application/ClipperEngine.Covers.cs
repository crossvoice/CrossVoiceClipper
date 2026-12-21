using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Media;

namespace CrossVoiceClipper.Engine.Application;

// D254 (183 A, 184 A): an image as a project's cover, one PNG in the project's folder, so it goes with the project when that is renamed,
// moved, copied or deleted. The clients frame and scale the image; the Engine keeps only its pixels. Without the file, a project shows
// its initials.
public sealed partial class ClipperEngine
{
    internal const string CoverFile = "cover.png";

    /// <summary>A key that changes whenever the project's cover does, for the clients to read it again; null without a cover.</summary>
    static string? CoverKey(string folder)
    {
        try
        {
            var file = new FileInfo(Path.Combine(folder, CoverFile));
            return file.Exists ? FormattableString.Invariant($"{file.LastWriteTimeUtc.Ticks:x}-{file.Length:x}") : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The project's cover as a PNG.</summary>
    public byte[] GetProjectCover(Guid id)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            try { return File.ReadAllBytes(Path.Combine(project.Folder, CoverFile)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ClipperException(ErrorCodes.ProjectCoverMissing, ex.Message, ClipperException.Arg("name", project.Record!.Name), ex);
            }
        }
    }

    /// <summary>«Guardar portada»: the image as the client framed it, a PNG of at most <see cref="CoverPng.MaxSide"/> per side.</summary>
    public async Task<ProjectDto> SetProjectCoverAsync(Guid id, Stream content, CancellationToken cancellation = default)
    {
        using var buffer = new MemoryStream();
        var piece = new byte[81920];
        for (int read; (read = await content.ReadAsync(piece, cancellation).ConfigureAwait(false)) > 0;)
        {
            if (buffer.Length + read > CoverPng.MaxBytes) throw new ClipperException(ErrorCodes.ProjectCoverInvalid, "more than 8 MiB");
            buffer.Write(piece, 0, read);
        }
        var cover = CoverPng.Read(buffer.GetBuffer().AsSpan(0, (int)buffer.Length))
            ?? throw new ClipperException(ErrorCodes.ProjectCoverInvalid, FormattableString.Invariant($"{buffer.Length} bytes are not a cover"));
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var name = project.Record!.Name;
            var target = Path.Combine(project.Folder, CoverFile);
            // Written beside it and put in place whole, so a cover is never half an image.
            var temporary = target + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, cover.Bytes);
                File.Move(temporary, target, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                try { File.Delete(temporary); }
                catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
                throw new ClipperException(ErrorCodes.ProjectCoverFailed, $"{target}: {ex.Message}", ClipperException.Arg("name", name), ex);
            }
            Log(DiagnosticLevels.Info, EventCodes.ProjectCoverSet, new Dictionary<string, string>
            {
                ["name"] = name, ["size"] = string.Create(CultureInfo.InvariantCulture, $"{cover.Width} × {cover.Height}"),
            });
            Raise(HostEventKinds.ProjectsChanged);
            return ToDto(project);
        }
    }

    /// <summary>«Quitar portada»: the project shows its initials again.</summary>
    public ProjectDto RemoveProjectCover(Guid id)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            var name = project.Record!.Name;
            var path = Path.Combine(project.Folder, CoverFile);
            if (!File.Exists(path)) return ToDto(project);
            try { File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ClipperException(ErrorCodes.ProjectCoverFailed, $"{path}: {ex.Message}", ClipperException.Arg("name", name), ex);
            }
            Log(DiagnosticLevels.Info, EventCodes.ProjectCoverRemoved, ClipperException.Arg("name", name));
            Raise(HostEventKinds.ProjectsChanged);
            return ToDto(project);
        }
    }

    /// <summary>The cover a .cvo takes (184 A): none without one. A file that is no longer a cover (changed outside Clipper) stays out of
    /// the export, as Overlay leaves out a cover it cannot use, and the diagnostics say so.</summary>
    CoverPng? CoverForExport(string projectFolder)
    {
        var path = Path.Combine(projectFolder, CoverFile);
        try
        {
            if (!File.Exists(path)) return null;
            if (CoverPng.Read(File.ReadAllBytes(path)) is { } cover) return cover;
            SafeLog(DiagnosticLevels.Warning, ErrorCodes.ProjectCoverInvalid, null, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SafeLog(DiagnosticLevels.Warning, ErrorCodes.ProjectCoverMissing, null, $"{path}: {ex.Message}");
        }
        return null;
    }
}
