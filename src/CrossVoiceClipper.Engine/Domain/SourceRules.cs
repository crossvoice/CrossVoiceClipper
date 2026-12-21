using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>One piece of audio's language, as the transcription model detected it.</summary>
internal sealed record LanguagePiece(string? Code, double Probability);

/// <summary>A file's detected language (D18): <see cref="Doubtful"/> when the pieces that count
/// do not agree, or when none counts (D81).</summary>
internal sealed record LanguageDecision(string? Code, bool Doubtful, int Agreeing, int Counted);

/// <summary>Per-file language detection from several pieces spread over the audio, never from the
/// beginning alone (S1 report, finding 7). Measured in S3 on the S1 excerpts: the first 30 s of the
/// Russian Tarkov excerpt read as English (0.51), five spread pieces read Russian in 4 of 5; a
/// piece with almost no speech reads about 0.51, so pieces under 0.7 do not count.</summary>
internal static class LanguageDetection
{
    public const int MaxPieces = 5;
    public const double PieceSeconds = 30;
    public const double MinProbability = 0.7;
    public const double MinShare = 0.75;

    /// <summary>How many pieces fit in <paramref name="seconds"/> of audio without overlapping, from
    /// one to <see cref="MaxPieces"/>.</summary>
    public static int PieceCount(double seconds) => Math.Clamp((int)Math.Floor(seconds / PieceSeconds), 1, MaxPieces);

    /// <summary>Start times of the pieces: windows of <see cref="PieceSeconds"/> centered on evenly
    /// spread points.</summary>
    public static IReadOnlyList<double> PieceStarts(double seconds)
    {
        if (seconds <= PieceSeconds) return [0];
        var count = PieceCount(seconds);
        var starts = new List<double>(count);
        for (var index = 0; index < count; index++)
        {
            var center = seconds * (index + 0.5) / count;
            starts.Add(Math.Round(Math.Clamp(center - PieceSeconds / 2, 0, seconds - PieceSeconds), 2));
        }
        return starts;
    }

    public static LanguageDecision Decide(IReadOnlyList<LanguagePiece> pieces)
    {
        var counted = pieces.Where(p => p.Code is not null && p.Probability >= MinProbability).ToList();
        if (counted.Count == 0)
        {
            // No piece is clear (little or no speech): the likeliest guess, doubtful.
            var guess = pieces.Where(p => p.Code is not null).OrderByDescending(p => p.Probability).FirstOrDefault();
            return new LanguageDecision(guess?.Code, true, 0, 0);
        }
        var top = counted.GroupBy(p => p.Code!)
            .Select(g => (Code: g.Key, Count: g.Count(), Sum: g.Sum(p => p.Probability)))
            .OrderByDescending(g => g.Count).ThenByDescending(g => g.Sum).First();
        return new LanguageDecision(top.Code, IsDoubtful(top.Count, counted.Count), top.Count, counted.Count);
    }

    /// <summary>«Poco seguro» (D81): no piece is clear, or the clear pieces disagree. A single clear
    /// piece is enough when nothing contradicts it: files with long music or action stretches have
    /// only one or two. Shown from the stored counts, so files detected under an earlier rule follow
    /// this one.</summary>
    public static bool IsDoubtful(int agreeing, int counted) => counted == 0 || agreeing < counted * MinShare;
}

/// <summary>The files a source accepts (D25): video and audio that FFmpeg reads. A file with no audio
/// track is found when it is copied.</summary>
internal static class MediaFiles
{
    static readonly HashSet<string> Extensions = new(MediaExtensions.Video.Concat(MediaExtensions.Audio).Select(e => "." + e), StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyCollection<string> AcceptedExtensions => Extensions;

    public static bool IsMedia(string path) => Extensions.Contains(Path.GetExtension(path));

    /// <summary>The media files of a folder and its subfolders, in a stable order; hidden and
    /// system files are left out.</summary>
    public static IReadOnlyList<string> Enumerate(string folder, string? skip = null)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };
        // M2 (177 A): a folder that holds Clipper's library never lists the library's own files.
        var below = skip is null ? null : Path.EndsInDirectorySeparator(skip) ? skip : skip + Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(folder, "*", options).Where(IsMedia)
            .Where(f => below is null || !f.StartsWith(below, StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => Path.GetRelativePath(folder, f), NaturalComparer.Instance).ToList();
    }

    /// <summary>File names compared with their numbers as numbers, so «E2» comes before «E10».</summary>
    sealed class NaturalComparer : IComparer<string>
    {
        public static readonly NaturalComparer Instance = new();

        public int Compare(string? x, string? y)
        {
            if (x is null || y is null) return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
            int i = 0, j = 0;
            while (i < x.Length && j < y.Length)
            {
                if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
                {
                    int si = i, sj = j;
                    while (i < x.Length && char.IsDigit(x[i])) i++;
                    while (j < y.Length && char.IsDigit(y[j])) j++;
                    var a = x[si..i].TrimStart('0');
                    var b = y[sj..j].TrimStart('0');
                    var order = a.Length != b.Length ? a.Length.CompareTo(b.Length) : string.CompareOrdinal(a, b);
                    if (order != 0) return order;
                }
                else
                {
                    var order = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                    if (order != 0) return order;
                    i++;
                    j++;
                }
            }
            return (x.Length - i).CompareTo(y.Length - j);
        }
    }
}

/// <summary>Links a source accepts before anything is asked of the downloader (D25): http or https,
/// on YouTube or Twitch. Playlists, live streams and protected or private videos are refused once
/// the downloader has read the link.</summary>
internal static class LinkRules
{
    static readonly string[] YouTubeHosts = ["youtube.com", "youtu.be", "youtube-nocookie.com"];
    static readonly string[] TwitchHosts = ["twitch.tv"];

    public const string YouTube = "youtube";
    public const string Twitch = "twitch";

    /// <summary>The site of a link, or a typed refusal: <see cref="ErrorCodes.LinkInvalid"/> for text
    /// that is not a web address, <see cref="ErrorCodes.LinkUnsupportedSite"/> for another site.</summary>
    public static (string Url, string Site) Parse(string? text)
    {
        var trimmed = (text ?? "").Trim();
        if (!trimmed.Contains("://", StringComparison.Ordinal)) trimmed = "https://" + trimmed;
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || string.IsNullOrEmpty(uri.Host))
            throw new ClipperException(ErrorCodes.LinkInvalid, text);
        var host = uri.Host.ToLowerInvariant();
        if (Matches(host, YouTubeHosts)) return (uri.AbsoluteUri, YouTube);
        if (Matches(host, TwitchHosts)) return (uri.AbsoluteUri, Twitch);
        throw new ClipperException(ErrorCodes.LinkUnsupportedSite, host, ClipperException.Arg("site", host));
    }

    static bool Matches(string host, string[] domains) =>
        domains.Any(d => host == d || host.EndsWith("." + d, StringComparison.Ordinal));
}
