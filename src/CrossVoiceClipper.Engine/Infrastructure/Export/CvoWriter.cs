using System.Security.Cryptography;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using SharpCompress.Archives;
using SharpCompress.Archives.SevenZip;
using SharpCompress.Common;
using SharpCompress.Compressors.LZMA;
using SharpCompress.Readers;
using SharpCompress.Writers.SevenZip;

namespace CrossVoiceClipper.Engine.Infrastructure.Export;

/// <summary>A variant of a Voiceline: its label (the exported file's name without extension, D121 point 6) and its
/// Ogg Opus file.</summary>
internal sealed record CvoVariant(string Label, string OpusFile);

/// <summary>A Voiceline (Overlay's command, D23): a category's name and its clips; it may be empty (D121 point 3).</summary>
internal sealed record CvoVoiceline(string Label, IReadOnlyList<CvoVariant> Variants);

/// <summary>Writes a CrossVoice Overlay Profile package as Overlay's current import reads it (the S8 contract check,
/// reports/S8-CVO-CONTRACT-20261120.md): a non-solid 7z with LZMA2 and an uncompressed header, holding
/// <c>manifest.json</c> (format 7, Profile format 8), <c>profile.json</c>, each variant as
/// <c>audio/&lt;asset id&gt;.opus</c> and, for a project with a cover, the cover as <c>images/&lt;id&gt;.png</c> (D254). The Profile has one
/// page with the Voicelines (D27, D116), the Classic style with Overlay's default appearance, no shortcuts or description (D46).</summary>
internal static class CvoWriter
{
    public const int ManifestFormat = 7;
    public const int ProfileFormat = 8;

    static readonly JsonWriterOptions Indented = new() { Indented = true, NewLine = "\n" };

    /// <summary>Writes the package to <paramref name="output"/> (a new file) and checks it by reading it back: every entry
    /// must have the length and SHA-256 the manifest declares. Returns the number of audio entries.</summary>
    public static async Task<int> WriteAsync(string output, string profileName, string pageName, IReadOnlyList<CvoVoiceline> voicelines, CoverPng? cover,
        CancellationToken cancellation)
    {
        var assets = new List<(string Path, string File)>();
        var coverId = Guid.NewGuid();
        var profile = ProfileJson(profileName, pageName, voicelines, assets, cover, coverId);
        var entries = new List<(string Path, byte[]? Bytes, string? File)> { ("profile.json", profile, null) };
        entries.AddRange(assets.Select(a => (a.Path, (byte[]?)null, (string?)a.File)));
        if (cover is not null) entries.Add((CoverPath(coverId), cover.Bytes, null));
        var declared = new List<(string Path, long Length, string Sha256, string Role)>();
        foreach (var (path, bytes, file) in entries)
        {
            cancellation.ThrowIfCancellationRequested();
            var data = bytes ?? await File.ReadAllBytesAsync(file!, cancellation).ConfigureAwait(false);
            declared.Add((path, data.Length, Convert.ToHexString(SHA256.HashData(data)), path == "profile.json" ? "Profile" : path == CoverPath(coverId) ? "Cover" : "Audio"));
        }
        var manifest = ManifestJson(declared);

        await using (var stream = new FileStream(output, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        {
            await using (var writer = new SevenZipWriter(stream, new SevenZipWriterOptions(CompressionType.LZMA2)
            {
                CompressHeader = false, LeaveStreamOpen = true, LzmaProperties = new LzmaEncoderProperties(false, 1 << 20, 32),
            }))
            {
                await Add(writer, "manifest.json", manifest, cancellation).ConfigureAwait(false);
                foreach (var (path, bytes, file) in entries)
                {
                    cancellation.ThrowIfCancellationRequested();
                    if (bytes is not null) await Add(writer, path, bytes, cancellation).ConfigureAwait(false);
                    else
                    {
                        await using var input = File.OpenRead(file!);
                        await writer.WriteAsync(path, input, null, cancellation).ConfigureAwait(false);
                    }
                }
            }
            await stream.FlushAsync(cancellation).ConfigureAwait(false);
            stream.Flush(flushToDisk: true);
        }
        Verify(output, declared.Append(("manifest.json", manifest.Length, Convert.ToHexString(SHA256.HashData(manifest)), "Manifest")).ToList(), cancellation);
        return assets.Count;
    }

    static async Task Add(SevenZipWriter writer, string path, byte[] bytes, CancellationToken cancellation)
    {
        using var input = new MemoryStream(bytes, writable: false);
        await writer.WriteAsync(path, input, null, cancellation).ConfigureAwait(false);
    }

    /// <summary>Reads the package back: the same entries, each with its declared length and hash.</summary>
    static void Verify(string output, IReadOnlyList<(string Path, long Length, string Sha256, string Role)> declared, CancellationToken cancellation)
    {
        using var stream = File.OpenRead(output);
        using var archive = SevenZipArchive.OpenArchive(stream, new ReaderOptions { LeaveStreamOpen = true, LookForHeader = false });
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries)
        {
            cancellation.ThrowIfCancellationRequested();
            if (entry.IsDirectory || entry.Key is null) throw new ClipperException(ErrorCodes.ExportFailed, $"unexpected entry in {output}");
            using var data = entry.OpenEntryStream();
            found[entry.Key] = Convert.ToHexString(SHA256.HashData(data));
        }
        if (found.Count != declared.Count || declared.Any(d => !found.TryGetValue(d.Path, out var sha) || sha != d.Sha256))
            throw new ClipperException(ErrorCodes.ExportFailed, $"{output} does not read back as written");
    }

    static byte[] ManifestJson(IReadOnlyList<(string Path, long Length, string Sha256, string Role)> files)
    {
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer, Indented))
        {
            w.WriteStartObject();
            w.WriteString("packageType", "CrossVoice.Profile");
            w.WriteNumber("formatVersion", ManifestFormat);
            w.WriteNumber("profileFormatVersion", ProfileFormat);
            w.WriteString("packageId", Guid.NewGuid().ToString("D"));
            w.WriteString("container", "7z");
            w.WriteString("compression", "LZMA2");
            w.WriteStartArray("files");
            foreach (var (path, length, sha, role) in files)
            {
                w.WriteStartObject();
                w.WriteString("path", path);
                w.WriteNumber("length", length);
                w.WriteString("sha256", sha);
                // Overlay imports a Profile whose cover it cannot use, without it.
                w.WriteBoolean("required", role != "Cover");
                w.WriteString("role", role);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return buffer.ToArray();
    }

    /// <summary>The Profile (format 8) with every member Overlay's codec requires, at Overlay's default values: a new
    /// Profile's processing, appearance (AppearancePresets.CreateDefault: Classic, Noto Sans) and behavior.</summary>
    static byte[] ProfileJson(string profileName, string pageName, IReadOnlyList<CvoVoiceline> voicelines, List<(string Path, string File)> assets,
        CoverPng? cover, Guid coverId)
    {
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer, Indented))
        {
            w.WriteStartObject();
            w.WriteNumber("formatVersion", ProfileFormat);
            w.WriteString("id", NewId());
            w.WriteNumber("revision", 1);
            w.WriteString("name", profileName);
            w.WriteStartObject("processing");
            w.WriteNumber("pitchSemitones", 0);
            w.WriteNumber("speed", 1);
            w.WriteEndObject();
            w.WriteStartArray("pages");
            w.WriteStartObject();
            w.WriteString("id", NewId());
            w.WriteString("name", pageName);
            w.WriteStartArray("slots");
            foreach (var line in voicelines)
            {
                w.WriteStartObject();
                w.WriteString("id", NewId());
                w.WriteString("label", line.Label);
                w.WriteString("selectionMode", "Random");
                w.WriteStartObject("defaults");
                w.WriteNumber("gain", 1);
                w.WriteEndObject();
                w.WriteStartArray("variants");
                foreach (var variant in line.Variants)
                {
                    var asset = Guid.NewGuid();
                    var path = $"audio/{asset:N}.opus";
                    assets.Add((path, variant.OpusFile));
                    w.WriteStartObject();
                    w.WriteString("id", NewId());
                    w.WriteString("label", variant.Label);
                    w.WriteStartObject("asset");
                    w.WriteString("assetId", asset.ToString("D"));
                    w.WriteString("path", path);
                    w.WriteNumber("revision", 1);
                    w.WriteEndObject();
                    w.WriteStartObject("settings");
                    w.WriteNull("gain");
                    w.WriteEndObject();
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
            w.WriteEndArray();
            w.WriteStartArray("independentSlots");
            w.WriteEndArray();
            w.WriteStartArray("positionBindings");
            w.WriteEndArray();
            w.WriteNull("nextPageBinding");
            w.WriteString("playbackPolicy", "IgnoreWhilePlaying");
            WriteAppearance(w);
            WriteCover(w, cover, coverId);
            w.WriteStartObject("behavior");
            w.WriteString("visibility", "AlwaysVisible");
            w.WriteNumber("onDemandTimeoutMilliseconds", 3000);
            w.WriteBoolean("tacticalMouseEnabled", false);
            w.WriteEndObject();
            w.WriteEndObject();
        }
        return buffer.ToArray();
    }

    static string NewId() => Guid.NewGuid().ToString("D");

    static string CoverPath(Guid id) => $"images/{id:N}.png";

    /// <summary>The Profile's cover as Overlay describes it (its Profile codec): the same length and hash the manifest declares.</summary>
    static void WriteCover(Utf8JsonWriter w, CoverPng? cover, Guid id)
    {
        if (cover is null)
        {
            w.WriteNull("cover");
            return;
        }
        w.WriteStartObject("cover");
        w.WriteString("assetId", id.ToString("D"));
        w.WriteString("path", CoverPath(id));
        w.WriteNumber("revision", 1);
        w.WriteString("mediaType", "image/png");
        w.WriteNumber("length", cover.Bytes.Length);
        w.WriteString("sha256", Convert.ToHexString(SHA256.HashData(cover.Bytes)));
        w.WriteNumber("pixelWidth", cover.Width);
        w.WriteNumber("pixelHeight", cover.Height);
        w.WriteEndObject();
    }

    /// <summary>Overlay's default appearance with the Classic style selected (D116).</summary>
    static void WriteAppearance(Utf8JsonWriter w)
    {
        w.WriteStartObject("appearance");
        w.WriteString("selectedStyle", "Classic");
        w.WriteNumber("scale", 1);
        w.WriteString("orientation", "Vertical");
        w.WriteStartObject("position");
        w.WriteNumber("x", 0.5);
        w.WriteNumber("y", 0.5);
        w.WriteEndObject();
        Style(w, "classic", "Normal", "#F4F6FA", "#D3DBE5", "#16191D", 0.76, "#8793A1", 0.35, 2);
        Style(w, "modern", "Normal", "#F4F6FA", "#D3DBE5", "#252A31", 0.94, "#677281", 0.65, 12);
        Style(w, "glass", "Normal", "#FFFFFF", "#E2EFF8", "#385368", 0.30, "#B9D4EA", 0.60, 12);
        Style(w, "tactical", "SemiBold", "#F7FAFC", "#D3DBE5", "#24292E", 0.82, "#6A7682", 1, 3);
        w.WriteEndObject();
    }

    static void Style(Utf8JsonWriter w, string name, string weight, string text, string secondary, string background, double backgroundOpacity,
        string border, double borderOpacity, int corner)
    {
        w.WriteStartObject(name);
        w.WriteNumber("presetVersion", 1);
        w.WriteString("fontFamily", "Noto Sans");
        w.WriteNumber("fontSizeDip", 14);
        w.WriteString("fontWeight", weight);
        w.WriteString("textRgb", text);
        w.WriteString("secondaryTextRgb", secondary);
        w.WriteString("backgroundRgb", background);
        w.WriteNumber("backgroundOpacity", backgroundOpacity);
        w.WriteString("accentRgb", "#B6F55C");
        w.WriteString("borderRgb", border);
        w.WriteNumber("borderOpacity", borderOpacity);
        w.WriteNumber("borderWidthDip", 1);
        w.WriteNumber("cornerRadiusDip", corner);
        w.WriteEndObject();
    }

    /// <summary>The Profile's name inside Overlay: «Character · Project» (D121 point 2).</summary>
    public static string ProfileName(string character, string project) => $"{character} · {project}";
}
