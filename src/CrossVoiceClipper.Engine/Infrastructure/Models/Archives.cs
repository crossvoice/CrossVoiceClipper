using System.Formats.Tar;
using System.IO.Compression;
using SharpCompress.Compressors.Xz;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>L1: the archives the engine's downloads come in. Windows' are zip files; Linux's are tar files compressed with
/// gzip (python-build-standalone, llama.cpp) or xz (BtbN's FFmpeg). The kind is read from the file's first bytes, so it
/// does not depend on a name.</summary>
internal static class Archives
{
    internal enum Kind { Unknown, Zip, TarGz, TarXz }

    public static Kind Detect(string archive)
    {
        Span<byte> head = stackalloc byte[6];
        using var file = File.OpenRead(archive);
        var read = file.Read(head);
        if (read >= 4 && head[0] == 'P' && head[1] == 'K' && head[2] == 3 && head[3] == 4) return Kind.Zip;
        if (read >= 2 && head[0] == 0x1F && head[1] == 0x8B) return Kind.TarGz;
        if (read >= 6 && head[0] == 0xFD && head[1] == '7' && head[2] == 'z' && head[3] == 'X' && head[4] == 'Z' && head[5] == 0) return Kind.TarXz;
        return Kind.Unknown;
    }

    /// <summary>Extracts a whole archive into <paramref name="folder"/>, links and file modes included on Linux.</summary>
    public static void ExtractAll(string archive, string folder)
    {
        Directory.CreateDirectory(folder);
        var kind = Detect(archive);
        if (kind == Kind.Zip)
        {
            ZipFile.ExtractToDirectory(archive, folder, overwriteFiles: true);
            return;
        }
        using var tar = OpenTar(archive, kind);
        TarFile.ExtractToDirectory(tar, folder, overwriteFiles: true);
    }

    /// <summary>Extracts only the files <paramref name="destination"/> names a place for (null skips the entry). The first
    /// entry for a destination wins. <paramref name="destination"/> gets the entry's path inside the archive, with «/».</summary>
    public static void ExtractSelected(string archive, Func<string, string?> destination)
    {
        var kind = Detect(archive);
        var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (kind == Kind.Zip)
        {
            using var zip = ZipFile.OpenRead(archive);
            foreach (var entry in zip.Entries)
            {
                if (entry.FullName.EndsWith('/') || destination(entry.FullName.Replace('\\', '/')) is not { } target || !written.Add(target)) continue;
                entry.ExtractToFile(target, overwrite: true);
            }
            return;
        }
        using var tar = OpenTar(archive, kind);
        using var reader = new TarReader(tar);
        while (reader.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)) continue;
            if (destination(entry.Name.Replace('\\', '/')) is not { } target || !written.Add(target)) continue;
            entry.ExtractToFile(target, overwrite: true);
        }
    }

    static Stream OpenTar(string archive, Kind kind)
    {
        var file = File.OpenRead(archive);
        try
        {
            return kind switch
            {
                Kind.TarGz => new GZipStream(file, CompressionMode.Decompress),
                Kind.TarXz => new XZStream(file),
                _ => throw new InvalidDataException($"{Path.GetFileName(archive)} is not a zip, tar.gz or tar.xz archive"),
            };
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    /// <summary>The last part of an entry's path: «ffmpeg» for «ffmpeg-n9.0.2/bin/ffmpeg».</summary>
    public static string FileName(string entry) => entry[(entry.LastIndexOf('/') + 1)..];
}
