using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>Downloads one pinned file into the model store: to «name.part» with HTTP Range resume,
/// then verifies its size and SHA-256 before renaming it into place. A wrong file is deleted
/// (D38).
/// <list type="bullet">
/// <item>Network failures, including a connection that goes silent for <c>readTimeout</c>, are
/// <see cref="ErrorCodes.ModelsDownloadInterrupted"/>, which the caller retries.</item>
/// <item>A full disk is <see cref="ErrorCodes.ModelsDiskSpaceInsufficient"/>.</item>
/// <item>Any other failure is <see cref="ErrorCodes.ModelsDownloadFailed"/>.</item>
/// </list></summary>
internal sealed class Downloader(HttpClient http, TimeSpan readTimeout)
{
    public const string PartSuffix = ".part";

    /// <summary>Downloads and verifies <paramref name="file"/> to <paramref name="target"/>.
    /// <paramref name="progress"/> receives the bytes added since the last call.</summary>
    public async Task DownloadAsync(CatalogFile file, string target, Action<long> progress, CancellationToken cancellation)
    {
        var partial = target + PartSuffix;
        var name = ClipperException.Arg("file", Path.GetFileName(file.Path));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var have = File.Exists(partial) ? new FileInfo(partial).Length : 0;
        if (have > file.Size)
        {
            File.Delete(partial);
            have = 0;
        }
        if (have < file.Size)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, file.Url);
            if (have > 0) request.Headers.Range = new RangeHeaderValue(have, null);
            HttpResponseMessage response;
            try
            {
                response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException && !cancellation.IsCancellationRequested)
            {
                throw new ClipperException(ErrorCodes.ModelsDownloadInterrupted, $"{file.Url}: {ex.Message}", name, ex);
            }
            using (response)
            {
                if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
                {
                    // The partial file no longer matches what the server has: start it again.
                    File.Delete(partial);
                    throw new ClipperException(ErrorCodes.ModelsDownloadInterrupted, $"{file.Url}: HTTP 416, restarting the file", name);
                }
                if (!response.IsSuccessStatusCode)
                {
                    var retryable = response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
                        || (int)response.StatusCode >= 500;
                    throw new ClipperException(retryable ? ErrorCodes.ModelsDownloadInterrupted : ErrorCodes.ModelsDownloadFailed,
                        $"{file.Url}: HTTP {(int)response.StatusCode}", name);
                }
                var append = have > 0 && response.StatusCode == HttpStatusCode.PartialContent;
                await CopyAsync(file, response, partial, append, name, progress, cancellation).ConfigureAwait(false);
            }
        }
        await VerifyAndPlaceAsync(file, partial, target, name, cancellation).ConfigureAwait(false);
    }

    async Task CopyAsync(CatalogFile file, HttpResponseMessage response, string partial, bool append,
        IReadOnlyDictionary<string, string> name, Action<long> progress, CancellationToken cancellation)
    {
        FileStream output;
        try
        {
            output = new FileStream(partial, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, useAsync: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw DiskError(file, ex, name);
        }
        await using (output)
        {
            Stream input;
            try { input = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false); }
            catch (Exception ex) when (ex is HttpRequestException or IOException && !cancellation.IsCancellationRequested)
            {
                throw new ClipperException(ErrorCodes.ModelsDownloadInterrupted, $"{file.Url}: {ex.Message}", name, ex);
            }
            await using (input)
            {
                var buffer = new byte[1 << 20];
                while (true)
                {
                    int read;
                    using (var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                    {
                        idle.CancelAfter(readTimeout);
                        try
                        {
                            read = await input.ReadAsync(buffer, idle.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException ex) when (!cancellation.IsCancellationRequested)
                        {
                            throw new ClipperException(ErrorCodes.ModelsDownloadInterrupted,
                                $"{file.Url}: no data for {readTimeout.TotalSeconds:0} s", name, ex);
                        }
                        catch (Exception ex) when (ex is HttpRequestException or IOException && !cancellation.IsCancellationRequested)
                        {
                            throw new ClipperException(ErrorCodes.ModelsDownloadInterrupted, $"{file.Url}: {ex.Message}", name, ex);
                        }
                    }
                    if (read == 0) break;
                    try
                    {
                        await output.WriteAsync(buffer.AsMemory(0, read), cancellation).ConfigureAwait(false);
                    }
                    catch (IOException ex) when (!cancellation.IsCancellationRequested)
                    {
                        throw DiskError(file, ex, name);
                    }
                    progress(read);
                }
            }
        }
    }

    static ClipperException DiskError(CatalogFile file, Exception ex, IReadOnlyDictionary<string, string> name)
    {
        const int DiskFull = 0x70, HandleDiskFull = 0x27;
        var win32 = ex.HResult & 0xFFFF;
        return win32 is DiskFull or HandleDiskFull
            ? new ClipperException(ErrorCodes.ModelsDiskSpaceInsufficient, $"{file.Path}: {ex.Message}", name, ex)
            : new ClipperException(ErrorCodes.ModelsDownloadFailed, $"{file.Path}: {ex.Message}", name, ex);
    }

    static async Task VerifyAndPlaceAsync(CatalogFile file, string partial, string target, IReadOnlyDictionary<string, string> name, CancellationToken cancellation)
    {
        var size = new FileInfo(partial).Length;
        var sha = await HashAsync(partial, cancellation).ConfigureAwait(false);
        if (size != file.Size || !string.Equals(sha, file.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(partial);
            throw new ClipperException(ErrorCodes.ModelsVerificationFailed,
                $"{file.Path}: expected {file.Size} bytes sha256 {file.Sha256}, got {size} bytes sha256 {sha}", name);
        }
        try { File.Move(partial, target, overwrite: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { throw DiskError(file, ex, name); }
    }

    public static async Task<string> HashAsync(string path, CancellationToken cancellation)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, useAsync: true);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellation).ConfigureAwait(false));
    }

    /// <summary>Bytes already on disk for <paramref name="target"/>, complete or partial.</summary>
    public static long BytesPresent(string target, long size)
    {
        // The download may rename «.part» at any moment: each FileInfo reads its attributes once,
        // and the final name is checked again last.
        foreach (var path in new[] { target, target + PartSuffix, target })
        {
            try
            {
                var info = new FileInfo(path);
                if (info.Exists) return Math.Min(info.Length, size);
            }
            catch (IOException) { }
        }
        return 0;
    }
}
