using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Infrastructure.Reports;

/// <summary>S10 (D135, D138 point 4): replaces, in what a report carries, the names a user gave or chose (projects,
/// sources, files, folders, characters, templates, categories, export profiles, links) and the paths of the PC with
/// numbered words such as «‹archivo 3›», the same value with the same word across the whole report. Known folders become
/// «%USERPROFILE%», «%LOCALAPPDATA%»… or the library and export words; a detail a tool wrote is removed. One instance serves
/// one report.</summary>
internal sealed partial class ReportRedactor
{
    public const string Open = "‹";
    public const string Close = "›";

    readonly IReadOnlyDictionary<string, string> _words;
    readonly List<(string Prefix, string Replacement)> _roots = [];
    readonly List<(string Value, string Kind)> _names = [];
    readonly Dictionary<(string Kind, string Value), string> _tokens = [];
    readonly Dictionary<string, int> _counters = new(StringComparer.Ordinal);
    readonly string? _user;
    readonly string? _computer;
    readonly bool _unix;

    /// <param name="words">The word of each <see cref="Contracts.ReportCatalog.TokenKinds"/> kind.</param>
    /// <param name="roots">Known folders and what replaces them («%USERPROFILE%», or a kind such as "library").</param>
    /// <param name="names">Names known to this Clipper (projects, sources, files, voices…) with their kind, replaced wherever
    /// they appear in a text.</param>
    /// <param name="unixPaths">L1: whether Linux paths («/home/…», «~/…», «file:///…») are recognized too; by default on Linux
    /// only, so a Windows report reads exactly as before.</param>
    public ReportRedactor(IReadOnlyDictionary<string, string> words, IEnumerable<(string Path, string Replacement)> roots,
        IEnumerable<(string Value, string Kind)> names, string? user, string? computer, bool? unixPaths = null)
    {
        _words = words;
        _unix = unixPaths ?? !OperatingSystem.IsWindows();
        foreach (var (path, replacement) in roots)
        {
            if (string.IsNullOrWhiteSpace(path)) continue;
            var trimmed = path.TrimEnd('\\', '/');
            if (trimmed.Length < 3) continue;
            // «%USERPROFILE%» (Windows) and «$HOME» (Linux, L1) stand as they are; another replacement is a word's kind.
            _roots.Add((trimmed, replacement.StartsWith('%') || replacement.StartsWith('$') ? replacement : Token(replacement, trimmed)));
        }
        // Longest first, so «%LOCALAPPDATA%\CrossVoiceClipper» wins over «%LOCALAPPDATA%».
        _roots.Sort((a, b) => b.Prefix.Length.CompareTo(a.Prefix.Length));
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (value, kind) in names)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v) || v.Length < 3 || !seen.Add(v)) continue;
            _names.Add((v, kind));
        }
        _names.Sort((a, b) => b.Value.Length.CompareTo(a.Value.Length));
        _user = user is { Length: >= 3 } ? user : null;
        _computer = computer is { Length: >= 3 } ? computer : null;
    }

    /// <summary>The word for one value: «‹archivo 3›». The same kind and value always get the same number.</summary>
    public string Token(string kind, string value)
    {
        var key = (kind, value.Trim().ToUpperInvariant());
        if (_tokens.TryGetValue(key, out var token)) return token;
        var n = _counters.GetValueOrDefault(kind) + 1;
        _counters[kind] = n;
        var word = _words.GetValueOrDefault(kind) is { Length: > 0 } w ? w : kind;
        token = kind is "user" or "computer" or "library" or "export" ? Open + word + Close : Open + word + " " + n + Close;
        _tokens[key] = token;
        return token;
    }

    /// <summary>The word that says a tool's text was removed.</summary>
    public string Removed => Open + (_words.GetValueOrDefault("removed") is { Length: > 0 } w ? w : "removed") + Close;

    // ------------------------------------------------------------------ arguments

    // Arguments that never hold a name or a path: reasons, ids, counts, languages, stages.
    static readonly HashSet<string> Keep = new(StringComparer.Ordinal)
    {
        "reason", "id", "item", "max", "language", "field", "drive", "scope", "package", "files", "count", "total", "percent",
        "done", "stage", "kind", "freed", "edits", "version", "start", "share", "removed", "published", "pending", "phrases",
        "code", "status", "site", "level", "bytes", "seconds", "attempt", "days", "projects", "clips", "value", "from_version",
        "to_version", "uuid", "format", "target", "quality", "rate", "track",
    };

    /// <summary>A diagnostic event's arguments with names and paths replaced. <paramref name="code"/> says which kind a
    /// «name» is (a project's, a source's, a file's…).</summary>
    public IReadOnlyDictionary<string, string> Args(string code, IReadOnlyDictionary<string, string> args)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in args.OrderBy(a => a.Key, StringComparer.Ordinal))
            result[key] = Arg(code, key, value ?? "");
        return result;
    }

    string Arg(string code, string key, string value)
    {
        if (value.Length == 0) return value;
        // An identity (a project's or a file's GUID) names nothing of the user's.
        if (Guid.TryParse(value, out _)) return value;
        if (LooksLikePath(value)) return Path(value);
        if (key is "path" or "root" or "dir") return RelativePath(value);
        if (NameKind(code, key) is { } kind) return Token(kind, value);
        if (Keep.Contains(key)) return Text(value);
        // An argument this list does not know: technical values stay, anything else is replaced.
        return Technical().IsMatch(value) ? value : Token("value", value);
    }

    static string? NameKind(string code, string key) => key switch
    {
        "project" => "project",
        "template" => "template",
        "voice" => "character",
        "profile" => "profile",
        "source" or "twin" => "source",
        "file" => "file",
        "folder" => "folder",
        "url" or "link" => "link",
        "names" or "title" => "name",
        "category" => "category",
        "name" or "from" or "to" => code switch
        {
            _ when code.StartsWith("project.", StringComparison.Ordinal) || code.StartsWith("library.", StringComparison.Ordinal) => "project",
            _ when code.StartsWith("template.", StringComparison.Ordinal) => "template",
            _ when code.StartsWith("category.", StringComparison.Ordinal) => "category",
            _ when code.StartsWith("voice.prepare", StringComparison.Ordinal) || code.StartsWith("voice.item", StringComparison.Ordinal) => "file",
            _ when code.StartsWith("voice.", StringComparison.Ordinal) => "character",
            _ when code.StartsWith("export.profile", StringComparison.Ordinal) => "profile",
            _ when code.StartsWith("export.", StringComparison.Ordinal) => "file",
            _ when code.StartsWith("source.", StringComparison.Ordinal) || code.StartsWith("link.", StringComparison.Ordinal) => "source",
            _ when code.StartsWith("extraction.", StringComparison.Ordinal) || code.StartsWith("clip.", StringComparison.Ordinal) => "file",
            // A model's name is the model's (Qwen…), never the user's.
            _ when code.StartsWith("models.", StringComparison.Ordinal) => null,
            _ => "name",
        },
        _ => null,
    };

    // ------------------------------------------------------------------ details

    /// <summary>Codes whose detail can hold what a tool wrote: the local model's answers and errors (which can quote the
    /// lines it was given, so transcripts), FFmpeg's and yt-dlp's output (titles and tags of the user's media). Their
    /// detail never goes (D33).</summary>
    public static bool ToolDetail(string code) =>
        code.StartsWith("extraction.", StringComparison.Ordinal) || code.StartsWith("clip.", StringComparison.Ordinal)
        || code.StartsWith("voice.", StringComparison.Ordinal) || code.StartsWith("link.", StringComparison.Ordinal)
        || code.StartsWith("composer.", StringComparison.Ordinal)
        || code is "source.audio_failed" or "source.language_failed" or "source.no_audio" or "source.copy_failed" or "source.disk_full"
            or "export.failed" or "models.llm_load_failed";

    /// <summary>An event's detail as a report carries it: null with <paramref name="removed"/> for a tool's text, otherwise
    /// its text with names and paths replaced, at most <paramref name="max"/> characters.</summary>
    public string? Detail(string code, string? detail, IReadOnlyDictionary<string, string> rawArgs, out bool removed, int max = 1500)
    {
        removed = false;
        if (string.IsNullOrWhiteSpace(detail)) return null;
        if (ToolDetail(code) || MentionsTool(detail))
        {
            removed = true;
            return null;
        }
        var text = detail;
        // The event's own values first: a detail usually repeats them.
        foreach (var (key, value) in rawArgs.OrderByDescending(a => a.Value?.Length ?? 0))
        {
            if (string.IsNullOrEmpty(value) || value.Length < 3 || Keep.Contains(key)) continue;
            if (LooksLikePath(value) || NameKind(code, key) is not null)
                text = text.Replace(value, Arg(code, key, value), StringComparison.OrdinalIgnoreCase);
        }
        return Cut(Text(text), max);
    }

    // A detail that names a tool, quotes the inference process's reply (which carries transcript segments for a transcription)
    // or holds JSON with text fields is a tool's, whatever its code (review of S10: an «unexpected» could wrap one).
    static readonly string[] ToolMarks =
    [
        "llama-server", "yt-dlp", "ffmpeg", "ffprobe", "Traceback (most recent call last)", "inference process", "inference engine",
        "reply to «", "another request", "\"text\"", "\"segments\"", "\"words\"", "\"content\"", "\"choices\"", "stderr",
    ];

    static bool MentionsTool(string detail) => ToolMarks.Any(m => detail.Contains(m, StringComparison.OrdinalIgnoreCase));

    // ------------------------------------------------------------------ free text and paths

    /// <summary>A free text with its known folders, known names, the Windows user and computer, and any other absolute path
    /// replaced.</summary>
    public string Text(string text)
    {
        if (text.Length == 0) return text;
        text = Clean(text);
        // A quoted path, as .NET's exceptions write them ('C:\…\The Child.mkv'), is one whole path, spaces and all.
        text = QuotedPath().Replace(text, m => m.Groups["open"].Value + Path(m.Groups["path"].Value) + m.Groups["close"].Value);
        text = AbsolutePath().Replace(text, m => Path(m.Value));
        if (_unix)
        {
            // L1: a Linux path («/home/ana/Vídeos/ep 1.mkv», «~/Vídeos/…», «file:///home/…»), quoted or not.
            text = UnixQuotedPath().Replace(text, m => m.Groups["open"].Value + Path(m.Groups["path"].Value) + m.Groups["close"].Value);
            text = UnixAbsolutePath().Replace(text, m => Path(m.Value));
        }
        foreach (var (value, kind) in _names)
            text = Replace(text, value, () => Token(kind, value));
        // The computer's name first: it can hold the user's («PC-DE-ANA»).
        if (_computer is not null) text = Replace(text, _computer, () => Token("computer", _computer));
        if (_user is not null) text = Replace(text, _user, () => Token("user", _user));
        return text;
    }

    // A known name is replaced only as a whole word, never inside another word.
    static string Replace(string text, string value, Func<string> token)
    {
        var index = text.IndexOf(value, StringComparison.OrdinalIgnoreCase);
        if (index < 0) return text;
        var builder = new StringBuilder();
        var from = 0;
        while (index >= 0)
        {
            var end = index + value.Length;
            var whole = (index == 0 || !char.IsLetterOrDigit(text[index - 1])) && (end >= text.Length || !char.IsLetterOrDigit(text[end]))
                // never inside a word already put in («‹proyecto 1›» for a project named «proyecto»)
                && text.LastIndexOf(Open, index, StringComparison.Ordinal) <= text.LastIndexOf(Close, index, StringComparison.Ordinal);
            builder.Append(text, from, index - from).Append(whole ? token() : text.Substring(index, value.Length));
            from = end;
            index = text.IndexOf(value, from, StringComparison.OrdinalIgnoreCase);
        }
        return builder.Append(text, from, text.Length - from).ToString();
    }

    bool LooksLikePath(string value) => DrivePath().IsMatch(value) || value.StartsWith(@"\\", StringComparison.Ordinal) || (_unix && IsUnixPath(value));

    /// <summary>L1: an absolute Linux path: «/» followed by a name (not a second «/» or a space), the same after «~», or a
    /// «file://» address of one.</summary>
    static bool IsUnixPath(string value)
    {
        if (value.StartsWith("file://", StringComparison.Ordinal)) value = value[7..];
        else if (value.StartsWith("~/", StringComparison.Ordinal)) value = value[1..];
        return value.Length > 1 && value[0] == '/' && value[1] is not ('/' or ' ' or '\t');
    }

    /// <summary>A path with its known folder replaced and every other part that is not Windows' or Clipper's own replaced by a
    /// folder or file word.</summary>
    public string Path(string path)
    {
        string head, rest;
        var root = _roots.FirstOrDefault(r => path.StartsWith(r.Prefix, StringComparison.OrdinalIgnoreCase)
            && (path.Length == r.Prefix.Length || path[r.Prefix.Length] is '\\' or '/'));
        // L1: a Linux path keeps «/» between its parts; a Windows path keeps «\», as before.
        if (_unix && path.StartsWith("file://", StringComparison.Ordinal)) return "file://" + Path(path[7..]);
        var separator = (path.StartsWith('/') || path.StartsWith('~')) && !path.Contains('\\') ? '/' : '\\';
        if (root.Prefix is not null)
        {
            head = root.Replacement;
            rest = path[root.Prefix.Length..];
        }
        else if (_unix && path.StartsWith("~/", StringComparison.Ordinal))
        {
            head = "~";
            rest = path[1..];
        }
        else if (_unix && IsUnixPath(path))
        {
            head = "";
            rest = path;
        }
        else if (DrivePath().IsMatch(path))
        {
            head = path[..2];
            rest = path[2..];
        }
        else if (path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            // A share: the computer and the share are names of their own.
            var parts = path[2..].Split('\\', 3);
            head = @"\\" + Token("computer", parts[0]) + (parts.Length > 1 ? @"\" + Token("folder", parts[1]) : "");
            rest = parts.Length > 2 ? @"\" + parts[2] : "";
        }
        else return Text(path);
        return head + Segments(rest, separator);
    }

    /// <summary>A path relative to a folder of the project or the library: its parts that are not Clipper's own replaced.</summary>
    public string RelativePath(string path) => Segments(path, _unix ? '/' : '\\');

    string Segments(string rest, char separator)
    {
        var segments = rest.Split('\\', '/');
        var builder = new StringBuilder();
        for (var i = 0; i < segments.Length; i++)
        {
            if (i > 0) builder.Append(separator);
            var segment = segments[i];
            if (segment.Length == 0) continue;
            var last = i == segments.Length - 1;
            // A part that is a known name (a source's folder, a file) keeps that name's word, so it reads the same everywhere.
            var known = _names.FirstOrDefault(n => string.Equals(n.Value, segment, StringComparison.OrdinalIgnoreCase));
            // A part already replaced elsewhere in the report (the event's own «name») keeps that word too.
            var given = _tokens.FirstOrDefault(t => t.Key.Value == segment.Trim().ToUpperInvariant()).Value;
            builder.Append(KeepSegment(segment) ? segment
                : known.Value is not null ? Token(known.Kind, known.Value)
                : given is not null ? given
                : Token(last && System.IO.Path.HasExtension(segment) ? "file" : "folder", segment));
        }
        return builder.ToString();
    }

    // Folders and files that are Windows' or Clipper's own, never the user's.
    static readonly HashSet<string> Own = new(StringComparer.OrdinalIgnoreCase)
    {
        "Users", "AppData", "Local", "LocalLow", "Roaming", "Temp", "Videos", "Vídeos", "Music", "Música", "Documents",
        "Documentos", "Downloads", "Descargas", "Desktop", "Escritorio", "Pictures", "Imágenes", "OneDrive", "Program Files",
        "Program Files (x86)", "ProgramData", "Windows", "System32", "Microsoft", "CrossVoiceClipper", "CrossVoice Clipper",
        "CrossVoice", "clips", "history", "sources", "work", "prepare", "extract", "export", "diagnostics", "models", "llm",
        "engine", "tools", "python", "wheels", "packages", "audio", "inference", "bin", "clipper.db", "clipper-project.db",
        "desktop.json", "library-move.json", "inference.log", "engine-check.log", "llama-server.exe", "python.exe",
        "ffmpeg.exe", "ffprobe.exe", "yt-dlp.exe", "deno.exe", "host-startup-error.json", "desktop-errors.log",
    };

    // L1: Linux's own folders and Clipper's programs there, kept only in a Linux report.
    static readonly HashSet<string> OwnOnLinux = new(StringComparer.Ordinal)
    {
        "home", "media", "mnt", "run", "tmp", "var", "opt", "srv", "usr", "lib", ".local", "share", ".config", ".cache",
        "Trash", "files", "llama-server", "python3", "ffmpeg", "ffprobe", "yt-dlp", "deno",
    };

    bool KeepSegment(string segment) =>
        Own.Contains(segment) || (_unix && OwnOnLinux.Contains(segment)) || Hashlike().IsMatch(segment) || segment.StartsWith("events-", StringComparison.Ordinal)
        // a word already put in («‹fuente 1›»)
        || segment.StartsWith(Open, StringComparison.Ordinal) && segment.EndsWith(Close, StringComparison.Ordinal) && segment.IndexOf(Open, 1, StringComparison.Ordinal) < 0;

    static string Clean(string text)
    {
        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            // Left out: control characters other than tab and line ends, direction marks (which can make a text read in another
            // order) and a half of a character (a lone surrogate).
            if (c is '\t' or '\n' or '\r') builder.Append(c);
            else if (char.IsHighSurrogate(c))
            {
                if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) builder.Append(c).Append(text[++i]);
            }
            else if (char.IsLowSurrogate(c) || char.IsControl(c) || c is >= '‪' and <= '‮' or >= '⁦' and <= '⁩') continue;
            else builder.Append(c);
        }
        return builder.ToString();
    }

    /// <summary>A text without control characters (other than tab and line ends), direction marks or half characters.</summary>
    public static string Sanitize(string text) => Clean(text);

    /// <summary>A text cut to at most <paramref name="max"/> UTF-16 units, with «…» at the end when cut.
    /// The cut falls between whole characters (text elements), never inside an emoji or an accented letter.</summary>
    public static string Cut(string text, int max)
    {
        if (text.Length <= max) return text;
        var end = 0;
        while (end < text.Length)
        {
            var next = StringInfo.GetNextTextElementLength(text, end);
            if (end + next > max - 1) break;
            end += next;
        }
        return text[..end].TrimEnd() + "…";
    }

    [GeneratedRegex(@"^[A-Za-z]:[\\/]")]
    private static partial Regex DrivePath();

    // A path between quotes: '…', "…" or «…».
    [GeneratedRegex(@"(?<open>['""«])(?<path>(?:[A-Za-z]:[\\/]|\\\\)[^'""«»\r\n]*)(?<close>['""»])")]
    private static partial Regex QuotedPath();

    // L1: a Linux path between quotes ('/home/…', '~/…', 'file:///home/…').
    [GeneratedRegex(@"(?<open>['""«])(?<path>(?:file://|~)?/(?=[^\s/'""«»])[^'""«»\r\n]*)(?<close>['""»])")]
    private static partial Regex UnixQuotedPath();

    // L1: an unquoted absolute Linux path inside a text, with the same rules as a Windows one below: folders may hold spaces,
    // the last part is a file up to its extension or a folder up to the end of the line or a punctuation mark. It starts at a
    // «/» that follows no letter, digit, «/», «:», «.», «~» or «‹» (so not «and/or», «1/2», «https://…» or a word already
    // put in) and is followed by a name; «~/…» and «file:///…» start one too.
    [GeneratedRegex(@"(?<![\w%‹/:.~\\-])(?:file://|~)?/(?=[^\s/])(?:(?:(?!\.[A-Za-z0-9]{1,5}\s)[^/\r\n\t""'<>|*?])+/)*(?:[^/\r\n\t""'<>|*?]*?\.[A-Za-z0-9]{1,5}(?=$|[\s""'<>|*?,;:)\].])|[^/\r\n\t""'<>|*?,;)\]]*)", RegexOptions.Multiline)]
    private static partial Regex UnixAbsolutePath();

    // An unquoted absolute path inside a text. Its folders may hold spaces («Program Files (x86)», «Temporada 2»), but a folder
    // never holds a file name followed by a space, so a sentence after a file («…\clip.wav is used by…») is not taken for one.
    // Its last part is a file up to its extension (spaces included: «The Child.mkv»), or a folder up to the end of the line or
    // a punctuation mark: a sentence after a folder is replaced with it, never left half-named.
    [GeneratedRegex(@"(?<![\w%‹])(?:[A-Za-z]:[\\/]|\\\\[^\\\s]+\\)(?:(?:(?!\.[A-Za-z0-9]{1,5}\s)[^\\/\r\n\t""'<>|*?])+[\\/])*(?:[^\\/\r\n\t""'<>|*?]*?\.[A-Za-z0-9]{1,5}(?=$|[\s""'<>|*?,;:)\].])|[^\\/\r\n\t""'<>|*?,;)\]]*)", RegexOptions.Multiline)]
    private static partial Regex AbsolutePath();

    // A content hash or an identity: 16 or more hexadecimal characters or a GUID, with an optional extension.
    [GeneratedRegex(@"^(?:[0-9A-Fa-f]{16,}|[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12})(?:\.[A-Za-z0-9]{1,8})?$")]
    private static partial Regex Hashlike();

    // A value that is technical by its shape: a number, a GUID, a hash, a short identifier without spaces.
    [GeneratedRegex(@"^(?:-?[0-9]+(?:[.,][0-9]+)?|[0-9A-Fa-f-]{8,}|[A-Za-z0-9_.:+-]{1,24}|true|false)$")]
    private static partial Regex Technical();
}
