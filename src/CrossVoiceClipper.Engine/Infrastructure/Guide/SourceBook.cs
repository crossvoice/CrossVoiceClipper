using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Infrastructure.Guide;

/// <summary>Some lines of a file of the package, with the commit that has it so; <see cref="Read"/>, when the file was read and not only found.</summary>
internal sealed record SourcePlace(string Path, int From, int To, string Commit, bool Read = false);

/// <summary>M9.1 (D301; Technical Architecture §51): the installed version's own code and documents, so the assistant answers how Clipper works from what this copy runs, without
/// the internet and each time with its file. A zip beside the program (<see cref="Place"/>), written when a release is built (the test program's «--pack-source»), with what Git
/// tracks of the folders below and nothing else: <see cref="Refused"/> is the one rule the packer, this reader and the suite share. Each file keeps the commit it was packed from, so an
/// answer links it on GitHub at the very lines it read (259 A).</summary>
internal sealed partial class SourceBook
{
    /// <summary>Where the package is, from the program's folder.</summary>
    public static readonly string Place = Path.Combine("source", "clipper-source.zip");
    /// <summary>Another place for it, for a build that is not an installation.</summary>
    public const string OverrideVariable = "CROSSVOICE_CLIPPER_SOURCE";

    /// <summary>What goes in: Clipper's code and tests, what it is built to do, how it was built and the guide. Nothing outside them, whatever Git tracks.</summary>
    public static readonly IReadOnlyList<string> Folders = ["src/", "tests/", "docs/source/", "docs/crossvoice-clipper/", "docs/wiki/"];
    public static readonly IReadOnlyList<string> Files = ["README.md", "LICENSE", "NOTICE"];
    /// <summary>Text a person reads: no image, no catalog of the 30 languages, no data.</summary>
    static readonly HashSet<string> Kinds = new([".cs", ".xaml", ".csproj", ".manifest", ".ts", ".tsx", ".css", ".html", ".py", ".sh", ".md", ".txt", ".in"], StringComparer.OrdinalIgnoreCase);
    /// <summary>The documents that go in, one by one or by how they are named: a new one of another name stays out until it is written here. All of them are files that Git tracks, so what is private is kept out of Git in the first place.</summary>
    static readonly Regex Documents = new(@"^(?:docs/wiki/(?:FAQ|README|[A-Z_][^/]*[a-z][^/]*)|docs/source/(?:product/product-design|technical/technical-architecture)" +
        @"|docs/crossvoice-clipper/(?:DECISIONS|EXPERIMENT_LOG|NEXT_STEPS|PROJECT_STATE|ROADMAP|reports/(?:[^/]+-\d{8}|[^/]+/REVIEW))|(?:src|tests)/.+/(?:README|NOTICE))\.md$", RegexOptions.CultureInvariant);
    static readonly HashSet<string> NeverFolders = new(["node_modules", "bin", "obj"], StringComparer.OrdinalIgnoreCase);
    /// <summary>What a package without them is not one of: a part of the code each, and each kind of document.</summary>
    static readonly IReadOnlyList<string> Needed = ["README.md", "LICENSE", "NOTICE", "docs/source/technical/technical-architecture.md", "docs/crossvoice-clipper/DECISIONS.md",
        "docs/wiki/The-assistant.md", "src/CrossVoiceClipper.Engine/Application/ClipperEngine.cs", "src/CrossVoiceClipper.Host/HostApp.cs", "src/inference/clipper_inference.py"];

    /// <summary>Why a file may not be in the package, or null when it may. Paths as Git writes them, with «/».</summary>
    public static string? Refused(string path)
    {
        var parts = path.Split('/');
        if (path.Length == 0 || path.Contains('\\') || path[0] == '/' || path.Contains(':') || parts.Any(p => p is "" or "." or "..")) return "not a path of the repository";
        if (parts.Any(p => p[0] == '.') || parts[..^1].Any(NeverFolders.Contains)) return "never published with the program";
        if (Files.Contains(path)) return null;
        if (!Folders.Any(f => path.StartsWith(f, StringComparison.Ordinal))) return "outside the folders that go in";
        if (path.StartsWith("docs/", StringComparison.Ordinal) || path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) return Documents.IsMatch(path) ? null : "not one of the documents that go in";
        return Kinds.Contains(Path.GetExtension(path)) || parts[^1] is "LICENSE" ? null : "not text to read";
    }

    /// <summary>What goes in of the files Git tracks, in order.</summary>
    public static IReadOnlyList<string> Of(IEnumerable<string> tracked) => [.. tracked.Where(p => Refused(p) is null).Distinct().Order(StringComparer.Ordinal)];

    /// <summary>What is wrong with a package's list: a file that may not be in it, one Git does not track (when <paramref name="tracked"/> is known), or a part missing. A release
    /// with one of these is not built, and the suite fails.</summary>
    public static IReadOnlyList<string> Problems(IReadOnlyCollection<string> entries, IReadOnlySet<string>? tracked = null) =>
    [
        .. entries.Select(e => (Entry: e, Why: Refused(e) ?? (tracked?.Contains(e) == false ? "not tracked by Git" : null))).Where(e => e.Why is not null).Select(e => $"{e.Entry}: {e.Why}"),
        .. Needed.Where(n => !entries.Contains(n)).Select(n => $"{n}: missing"),
    ];

    /// <summary>Writes the package of a repository, and reads it again: any problem stops the release.</summary>
    /// <param name="commitOf">The commit that has a file as it is packed, kept with it; empty when none has.</param>
    public static (int Files, long Bytes) Pack(string repository, IReadOnlyList<string> tracked, string output, Func<string, string>? commitOf = null)
    {
        var known = tracked.ToHashSet(StringComparer.Ordinal);
        var chosen = Of(tracked);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        using (var zip = new ZipArchive(File.Create(output), ZipArchiveMode.Create))
            foreach (var path in chosen)
            {
                var entry = zip.CreateEntry(path, CompressionLevel.SmallestSize);
                // The same bytes for the same files, whenever it is built.
                entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
                entry.Comment = commitOf?.Invoke(path) ?? "";
                using var to = entry.Open();
                using var from = File.OpenRead(Path.Combine(repository, path));
                from.CopyTo(to);
            }
        using var written = ZipFile.OpenRead(output);
        var problems = Problems([.. written.Entries.Select(e => e.FullName)], known);
        if (problems.Count > 0)
        {
            written.Dispose();
            File.Delete(output);
            throw new InvalidOperationException("the source package cannot be shipped:\n" + string.Join('\n', problems));
        }
        return (chosen.Count, new FileInfo(output).Length);
    }

    // ------------------------------------------------------------------ reading it

    readonly string _path;
    /// <summary>Its text, some 11 MB: kept only while somebody is asking.</summary>
    readonly WeakReference<IReadOnlyList<Page>> _pages = new(null!);

    /// <summary>A file of it: its path, its lines, and its text in pieces of <see cref="PieceLines"/> lines, which is what a search finds.</summary>
    sealed record Page(string Path, string[] Lines, string[] Pieces, string Commit);
    const int PieceLines = 40;

    SourceBook(string path) => _path = path;

    /// <summary>This installation's package, or null when it has none (a build of my own).</summary>
    public static SourceBook? Open()
    {
        var path = Environment.GetEnvironmentVariable(OverrideVariable) is { Length: > 0 } other ? other : Path.Combine(AppContext.BaseDirectory, Place);
        return At(path);
    }

    public static SourceBook? At(string path) => File.Exists(path) ? new SourceBook(path) : null;

    IReadOnlyList<Page> Pages()
    {
        lock (_pages)
        {
            if (_pages.TryGetTarget(out var kept)) return kept;
            using var zip = ZipFile.OpenRead(_path);
            var pages = new List<Page>();
            // What may not be in it is not read either, whoever put it there.
            foreach (var entry in zip.Entries.Where(e => Refused(e.FullName) is null))
            {
                using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
                var lines = reader.ReadToEnd().Replace("\r", "").Split('\n');
                pages.Add(new Page(entry.FullName, lines, [.. lines.Chunk(PieceLines).Select(c => string.Join('\n', c))], Commit().IsMatch(entry.Comment) ? entry.Comment : ""));
            }
            _pages.SetTarget(pages);
            return pages;
        }
    }

    [GeneratedRegex("^[0-9a-f]{40}$")]
    private static partial Regex Commit();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
    [GeneratedRegex(@"(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex Hump();

    static readonly HashSet<string> Empty = new(["the", "a", "an", "of", "in", "on", "to", "is", "are", "and", "or", "for", "it", "its", "how", "what", "where", "which", "when", "does", "do", "with", "by",
        "from", "that", "this", "clipper", "crossvoice", "code", "file", "function", "class", "method"], StringComparer.OrdinalIgnoreCase);

    /// <summary>A search's words with their weight: each one, the parts of a name written together, and two in a row as the code would join them.</summary>
    static Dictionary<string, double> Terms(string search)
    {
        var terms = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        void Add(string word, double weight)
        {
            // «clips» finds «clip» too.
            if (word.Length > 4 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal)) word = word[..^1];
            if (word.Length >= 2) terms[word] = Math.Max(terms.GetValueOrDefault(word), weight);
        }
        var words = Word().Matches(search).Select(m => m.Value).Where(w => !Empty.Contains(w)).Take(12).ToList();
        foreach (var word in words)
        {
            Add(word, 1);
            var parts = Hump().Split(word);
            if (parts.Length > 1) foreach (var part in parts.Where(p => p.Length > 2 && !Empty.Contains(p))) Add(part, 0.4);
        }
        foreach (var (one, two) in words.Zip(words.Skip(1))) Add(one + two, 1.2);
        return terms;
    }

    static int Count(string text, string term)
    {
        var n = 0;
        for (var at = text.IndexOf(term, StringComparison.OrdinalIgnoreCase); at >= 0 && n < 8; at = text.IndexOf(term, at + term.Length, StringComparison.OrdinalIgnoreCase)) n++;
        return n;
    }

    /// <summary>What tells how something was on its date, tried or left for later: it may not be so now.</summary>
    static bool Dated(string path) => path is "docs/crossvoice-clipper/EXPERIMENT_LOG.md" or "docs/crossvoice-clipper/PROJECT_STATE.md" or "docs/crossvoice-clipper/NEXT_STEPS.md";

    /// <summary>The code itself before what tests it or tells how it was measured.</summary>
    static double Weight(string path) => path.StartsWith("tests/", StringComparison.Ordinal) ? 0.6
        : path.Contains("/generated/", StringComparison.Ordinal) ? 0.3
        : Dated(path) ? 0.5
        : path.StartsWith("docs/crossvoice-clipper/reports/", StringComparison.Ordinal) || path.EndsWith("/ROADMAP.md", StringComparison.Ordinal) ? 0.7 : 1;

    /// <summary>The pieces nearest some words, best first, each with its file and its lines, within <paramref name="chars"/>; how many files they are from, and which lines of each were given.</summary>
    public (string Text, int Found, IReadOnlyList<SourcePlace> Places) Search(string search, int chars, int most = 8)
    {
        var terms = Terms(search);
        if (terms.Count == 0) return ("Write some words to search for: a name of the code, or what it does.", 0, []);
        var places = new List<SourcePlace>();
        var pages = Pages();
        var pieces = pages.SelectMany(p => p.Pieces.Select((text, n) => (Page: p, N: n, Text: text))).ToArray();
        var counts = new int[pieces.Length][];
        Parallel.For(0, pieces.Length, i => counts[i] = [.. terms.Keys.Select(t => Count(pieces[i].Text, t))]);
        var weights = terms.Select((t, k) => t.Value * Math.Log(1 + pieces.Length / (1.0 + counts.Count(c => c[k] > 0)))).ToArray();
        var names = terms.Keys.ToArray();
        // Where a name is written down for the first time: «ClipState» is asked for to know what it is, and dozens of files only use it.
        var written = Word().Matches(search).Select(m => m.Value).Where(w => w.Length > 3 && !Empty.Contains(w)).Distinct().Take(12)
            .Select(w => (Word: w, Term: Array.FindIndex(names, n => w.StartsWith(n, StringComparison.OrdinalIgnoreCase) && w.Length - n.Length <= 1), Form: Declares(w))).Where(w => w.Term >= 0).ToList();
        bool Declared(string line) => written.Any(w => line.Contains(w.Word, StringComparison.Ordinal) && w.Form.IsMatch(line));
        var ranked = pieces.Select((p, i) =>
        {
            double score = 0;
            var file = p.Page.Path[(p.Page.Path.LastIndexOf('/') + 1)..];
            for (var k = 0; k < names.Length; k++)
            {
                if (counts[i][k] > 0) score += weights[k] * counts[i][k] / (counts[i][k] + 1.0) * 2;
                // A file named after it is about it.
                if (counts[i][k] > 0 && file.Contains(names[k], StringComparison.OrdinalIgnoreCase)) score += weights[k] * 0.5;
            }
            foreach (var w in written) if (counts[i][w.Term] > 0 && p.Text.Contains(w.Word, StringComparison.Ordinal) && w.Form.IsMatch(p.Text)) score += weights[w.Term] * 2;
            return (p.Page, p.N, Score: score * Weight(p.Page.Path));
        }).Where(r => r.Score > 0).OrderByDescending(r => r.Score).ToList();
        var output = new StringBuilder();
        var taken = new Dictionary<string, int>();
        var shown = 0;
        foreach (var (page, n, _) in ranked)
        {
            if (taken.GetValueOrDefault(page.Path) >= 2) continue;
            // The lines around the ones with most of the words.
            var (from, to) = (n * PieceLines, Math.Min(page.Lines.Length, (n + 1) * PieceLines));
            double At(int line) => names.Select((t, k) => page.Lines[line].Contains(t, StringComparison.OrdinalIgnoreCase) ? weights[k] : 0).Sum();
            var said = Enumerable.Range(from, to - from).Where(l => Declared(page.Lines[l])).DefaultIfEmpty(-1).MaxBy(l => l < 0 ? 0 : At(l));
            var best = said >= 0 ? said : Enumerable.Range(from, to - from).MaxBy(l => Enumerable.Range(l, Math.Min(8, to - l)).Sum(At));
            var text = $"[{page.Path}, from line {Math.Max(from, best - 3) + 1}{(Dated(page.Path) ? "; a log of how it was on its date: it may not be so now" : "")}]\n" + string.Join('\n', page.Lines[Math.Max(from, best - 3)..Math.Min(page.Lines.Length, best + 12)].Select(Short)) + "\n\n";
            if (output.Length + text.Length > chars) break;
            output.Append(text);
            places.Add(new SourcePlace(page.Path, Math.Max(from, best - 3) + 1, Math.Min(page.Lines.Length, best + 12), page.Commit));
            taken[page.Path] = taken.GetValueOrDefault(page.Path) + 1;
            if (++shown == most) break;
        }
        return shown == 0 ? ("Nothing of the program's code or documents has those words. Try the names the code would use, in English.", 0, []) : (output.ToString().TrimEnd(), taken.Count, places);
    }

    /// <summary>A line that says what a name of the code is, in C#, TypeScript or Python: a type, a constant, a field or a method.</summary>
    static Regex Declares(string name) => new($@"^[ \t]*(?:(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|async|export|default|const|override|virtual)[ \t]+)+[^=;(\r\n]*?\b{Regex.Escape(name)}\b[ \t]*(?:[<({{=;:]|\r?$)|(?:enum|class|record|struct|interface|type|function|const|def)[ \t]+{Regex.Escape(name)}\b|(?:[A-Z]|void|bool|int|long|double|string|\()[\w<>?\[\],.() ]*[ \t]{Regex.Escape(name)}\((?=[^;\r\n]*(?:=>|\r?$)))", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    static string Short(string line) => line.Length <= 400 ? line : line[..399] + "…";

    /// <summary>A file from a line, numbered, as much as fits in <paramref name="chars"/>: by its path, or by the end of it when only one file has it.</summary>
    public (string Text, int? Lines, SourcePlace? Place) Read(string file, int from, int chars)
    {
        var name = file.Trim().Replace('\\', '/').TrimStart('/');
        if (name.Length == 0) return ("Error: name the file, by its path.", null, null);
        var pages = Pages();
        var found = pages.Where(p => p.Path.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (found.Count == 0) found = [.. pages.Where(p => p.Path.EndsWith("/" + name, StringComparison.OrdinalIgnoreCase))];
        if (found.Count == 0) return ($"There is no file «{name}» in this version. Search for what you need first.", null, null);
        if (found.Count > 1) return ("Error: several files are called so; name one by its path: " + string.Join(", ", found.Take(12).Select(p => p.Path)), null, null);
        var page = found[0];
        var start = Math.Clamp(from, 1, page.Lines.Length) - 1;
        var text = new StringBuilder($"{page.Path}, {page.Lines.Length} lines:\n");
        var line = start;
        for (; line < page.Lines.Length; line++)
        {
            var next = $"{line + 1}: {Short(page.Lines[line])}\n";
            if (text.Length + next.Length > chars) break;
            text.Append(next);
        }
        text.Append(line < page.Lines.Length ? $"(it goes on: read from line {line + 1})" : "(end of the file)");
        return (text.ToString(), line - start, new SourcePlace(page.Path, start + 1, Math.Max(start + 1, line), page.Commit, Read: true));
    }

    /// <summary>Names of the code and figures of an answer: what tells which of the lines read it comes from.</summary>
    [GeneratedRegex(@"`([^`]{2,60})`|(?<![\w.-])(\d+(?:[.,]\d+)?)(?![\w.]*\w)|\b([A-Za-z]+(?:[A-Z_][A-Za-z0-9]*)+)\b")]
    private static partial Regex Told();

    /// <summary>259 A: the files an answer about how Clipper works comes from, the ones it names first, or, when it names none, the last ones it read; each at the lines that hold most of what the
    /// answer tells, among the ones the model was given.</summary>
    public IReadOnlyList<SourcePlace> Behind(string answer, IReadOnlyList<SourcePlace> given, int most = 5)
    {
        var named = Named().Matches(answer).Select(m => m.Value.Replace('\\', '/')).ToList();
        bool Says(string path) => named.Any(n => path.Equals(n, StringComparison.OrdinalIgnoreCase) || path.EndsWith("/" + n, StringComparison.OrdinalIgnoreCase));
        var chosen = given.Select(g => g.Path).Distinct().Where(Says).ToList();
        // Named by nobody, a file is behind the answer only when what the answer says is written in it: a search also finds what has nothing to do with the question.
        var byName = chosen.Count > 0;
        if (!byName) chosen = [.. given.OrderByDescending(g => g.Read).Select(g => g.Path).Distinct()];
        var told = Told().Matches(answer).Select(m => m.Groups.Cast<Group>().Skip(1).First(g => g.Success).Value.Trim()).Where(t => t.Length > 1 && t is not ("GitHub" or "CrossVoice" or "CrossVoiceClipper" or "YouTube") && !Named().IsMatch(t)).Distinct().Take(30).ToList();
        var places = new List<SourcePlace>();
        foreach (var path in byName ? chosen.Take(most) : chosen)
        {
            var lines = Pages().First(p => p.Path == path).Lines;
            const int window = 12;
            // A figure is written with a point in the code, and with a comma in many languages.
            bool Holds(int line, string t) => lines[line].Contains(t, StringComparison.OrdinalIgnoreCase) || lines[line].Contains(t.Replace(',', '.'), StringComparison.Ordinal);
            var best = (Place: (SourcePlace?)null, Score: -1.0);
            foreach (var place in given.Where(g => g.Path == path))
            {
                var (from, to) = (place.From - 1, Math.Min(lines.Length, place.To));
                for (var start = from; start < to; start++)
                {
                    var end = Math.Min(to, start + window);
                    var score = told.Count(t => Enumerable.Range(start, end - start).Any(l => Holds(l, t)));
                    // The first window with the most of them, begun where the first one is.
                    if (score > best.Score && (score == 0 || told.Any(t => Holds(start, t)))) best = (place with { From = start + 1, To = end }, score);
                    if (to - start <= window) break;
                }
            }
            if (byName || best.Score >= (given.Any(g => g.Path == path && g.Read) ? 1 : 2)) places.Add(best.Place ?? given.First(g => g.Path == path));
            if (!byName && places.Count == 2) break;
        }
        return places;
    }

    [GeneratedRegex(@"(?<![\w./\\-])(?:[\w.-]+[/\\])*[\w-]+(?:\.[\w-]+)*\.(?:cs|xaml|csproj|tsx?|css|py|sh|md)\b(?![\w-])")]
    private static partial Regex Named();

    /// <summary>The files of the code an answer names that are not in this version: one it made up.</summary>
    public IReadOnlyList<string> NotThere(string answer) =>
        [.. Named().Matches(answer).Select(m => m.Value.Replace('\\', '/')).Distinct().Where(n => !Pages().Any(p => p.Path.Equals(n, StringComparison.OrdinalIgnoreCase) || p.Path.EndsWith("/" + n, StringComparison.OrdinalIgnoreCase)))];

    /// <summary>Whether a text names a file of the code at all.</summary>
    public static bool Names(string answer) => Named().IsMatch(answer);
}
