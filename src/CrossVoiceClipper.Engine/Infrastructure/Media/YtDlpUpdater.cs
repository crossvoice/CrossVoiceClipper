using System.Security.Cryptography;
using System.Text;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Org.BouncyCastle.Bcpg.OpenPgp;

namespace CrossVoiceClipper.Engine.Infrastructure.Media;

/// <summary>Detached OpenPGP signatures, as yt-dlp signs its release checksums.</summary>
internal static class OpenPgp
{
    /// <summary>The primary key's fingerprint, upper-case hex.</summary>
    public static string Fingerprint(string armoredKey)
    {
        var key = Keys(armoredKey).GetKeyRings().Cast<PgpPublicKeyRing>().First().GetPublicKey();
        return Convert.ToHexString(key.GetFingerprint());
    }

    /// <summary>True when <paramref name="signature"/> (binary or armored) is a valid signature of
    /// <paramref name="data"/> by a key of <paramref name="armoredKey"/>.</summary>
    public static bool Verify(string armoredKey, byte[] data, byte[] signature)
    {
        try
        {
            var keys = Keys(armoredKey);
            using var input = PgpUtilities.GetDecoderStream(new MemoryStream(signature));
            var factory = new PgpObjectFactory(input);
            var item = factory.NextPgpObject();
            if (item is PgpCompressedData compressed) item = new PgpObjectFactory(compressed.GetDataStream()).NextPgpObject();
            if (item is not PgpSignatureList { Count: > 0 } list) return false;
            for (var i = 0; i < list.Count; i++)
            {
                var candidate = list[i];
                var key = keys.GetPublicKey(candidate.KeyId);
                if (key is null) continue;
                candidate.InitVerify(key);
                candidate.Update(data);
                if (candidate.Verify()) return true;
            }
            return false;
        }
        catch (Exception)
        {
            // Whatever the input is, a signature that cannot be read is not a valid one.
            return false;
        }
    }

    static PgpPublicKeyRingBundle Keys(string armoredKey)
    {
        using var input = PgpUtilities.GetDecoderStream(new MemoryStream(Encoding.ASCII.GetBytes(armoredKey)));
        return new PgpPublicKeyRingBundle(input);
    }
}

/// <summary>yt-dlp's own update, verified (D77). yt-dlp's «-U» only compares the file with the
/// release's checksums, without checking their signature, so Clipper updates it itself: the latest
/// stable release's SHA2-256SUMS must carry a valid signature by yt-dlp's release key, pinned in the
/// Engine, and the new yt-dlp.exe must match it before it replaces the old one.</summary>
internal sealed class YtDlpUpdater(HttpClient http, Func<string> exePath)
{
    public const string ReleaseBase = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/";
    /// <summary>The fingerprint of the embedded key, checked when the S3 catalog was built: the key in
    /// yt-dlp's repository, published on keys.openpgp.org, verifies release 2026.10.26.</summary>
    public const string KeyFingerprint = "AC0CBBE6848D6A873464AF4E57CF65933B5A7581";
    /// <summary>L1: the release's program for this OS: «yt-dlp.exe» on Windows, «yt-dlp_linux» (x86-64) on Linux. The same
    /// signed SHA2-256SUMS covers both.</summary>
    public static string Asset => OperatingSystem.IsWindows() ? "yt-dlp.exe" : "yt-dlp_linux";

    static readonly Lazy<string> EmbeddedKey = new(() =>
    {
        using var stream = typeof(YtDlpUpdater).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.yt-dlp-public.key")
            ?? throw new InvalidOperationException("The embedded yt-dlp key is missing.");
        using var reader = new StreamReader(stream, Encoding.ASCII);
        var key = reader.ReadToEnd();
        if (OpenPgp.Fingerprint(key) != KeyFingerprint) throw new InvalidOperationException("The embedded yt-dlp key is not the pinned one.");
        return key;
    });

    public static string Key => EmbeddedKey.Value;

    /// <summary>True when yt-dlp changed. A missing or wrong signature, or a file that does not match
    /// its checksum, leaves the current yt-dlp in place and fails.</summary>
    public async Task<bool> UpdateAsync(CancellationToken cancellation)
    {
        var sums = await http.GetByteArrayAsync(ReleaseBase + "SHA2-256SUMS", cancellation).ConfigureAwait(false);
        var signature = await http.GetByteArrayAsync(ReleaseBase + "SHA2-256SUMS.sig", cancellation).ConfigureAwait(false);
        if (!OpenPgp.Verify(Key, sums, signature))
            throw new ClipperException(ErrorCodes.LinkDownloadFailed, "yt-dlp's SHA2-256SUMS has no valid signature by its release key");
        var expected = ExpectedHash(sums, Asset) ?? throw new ClipperException(ErrorCodes.LinkDownloadFailed, $"{Asset} is not in SHA2-256SUMS");
        var exe = exePath();
        if (File.Exists(exe) && Hash(await File.ReadAllBytesAsync(exe, cancellation).ConfigureAwait(false)) == expected) return false;
        var bytes = await http.GetByteArrayAsync(ReleaseBase + Asset, cancellation).ConfigureAwait(false);
        if (Hash(bytes) != expected)
            throw new ClipperException(ErrorCodes.LinkDownloadFailed, $"the downloaded {Asset} does not match its signed checksum");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        var part = exe + ".part";
        await File.WriteAllBytesAsync(part, bytes, cancellation).ConfigureAwait(false);
        // L1: a downloaded program needs its execute bit on Linux.
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(part, Executable);
        File.Move(part, exe, overwrite: true);
        return true;
    }

    /// <summary>rwxr-xr-x, for a program Clipper writes on Linux.</summary>
    internal const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    /// <summary>The line of <paramref name="asset"/> («yt-dlp.exe» by default) in a GNU-style checksum file.</summary>
    internal static string? ExpectedHash(byte[] sums, string asset = "yt-dlp.exe") =>
        Encoding.ASCII.GetString(sums).Split('\n').Select(l => l.Trim().Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries))
            .Where(p => p.Length == 2 && p[1].TrimStart('*') == asset && p[0].Length == 64)
            .Select(p => p[0].ToLowerInvariant()).FirstOrDefault();

    static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
