using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using CrossVoiceClipper.Engine.Infrastructure.Guide;

namespace CrossVoiceClipper.Tests;

/// <summary>M9.1 (D301): the installed version's own code and documents, packed when a release is built (<c>--pack-source</c>) and checked here on every run of the suite: only what Git
/// tracks, only the folders and kinds of <see cref="SourceBook"/>, and only the documents it names.</summary>
static class SourcePackage
{
    /// <summary><c>--pack-source &lt;repository&gt; &lt;output&gt;</c>.</summary>
    public static int Run(string repository, string output)
    {
        try
        {
            var root = Path.GetFullPath(repository);
            var (files, bytes) = SourceBook.Pack(root, Tracked(root), Path.GetFullPath(output), CommitOf(root));
            Console.WriteLine($"source package: {output} ({files} files, {bytes / 1024.0 / 1024:0.0} MB)");
            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    static (int Code, string Out) Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
        foreach (var argument in (string[])["-C", repository, .. arguments]) start.ArgumentList.Add(argument);
        using var git = Process.Start(start)!;
        var error = git.StandardError.ReadToEndAsync();
        var said = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        _ = error.Result;
        return (git.ExitCode, said);
    }

    static IReadOnlyList<string> Paths(string said) => said.Split('\0', StringSplitOptions.RemoveEmptyEntries);

    public static IReadOnlyList<string> Tracked(string repository) => Git(repository, "ls-files", "-z") is (0, var said) && Paths(said) is { Count: > 0 } paths ? paths
        : throw new InvalidOperationException($"Git does not list the files of {repository}");

    /// <summary>The commit that has each file as it is packed, so an answer links it on GitHub (259 A): the last one shared with GitHub when it has not changed since, this version's own
    /// when it has, which is there once it is pushed, and none for a file changed and not committed.</summary>
    static Func<string, string> CommitOf(string repository)
    {
        string? One(params string[] arguments) => Git(repository, arguments) is (0, var said) && said.Trim() is { Length: 40 } commit ? commit : null;
        var head = One("rev-parse", "HEAD") ?? throw new InvalidOperationException("the repository has no commit");
        var shared = One("merge-base", "HEAD", "origin/main") ?? head;
        var changed = Paths(Git(repository, "diff", "--name-only", "-z", "--no-renames", shared, head).Out).ToHashSet(StringComparer.Ordinal);
        var dirty = Paths(Git(repository, "diff", "--name-only", "-z", "--no-renames", "HEAD").Out).ToHashSet(StringComparer.Ordinal);
        return path => dirty.Contains(path) ? "" : changed.Contains(path) ? head : shared;
    }

    static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CrossVoiceClipper.slnx"))) directory = directory.Parent;
            return directory?.FullName ?? throw new Exception("repository root not found");
        }
    }

    public static void Register(TestRunner t)
    {
        t.Add("source package (D301): of what Git tracks here, only the code, the documents it names and the guide go in; a note of mine never does, nor anything Git does not track", () =>
        {
            var tracked = Tracked(Root);
            var chosen = SourceBook.Of(tracked);
            Assert.True(chosen.Count > 300, "the code and the documents: " + chosen.Count);
            Assert.Equal("", string.Join('\n', SourceBook.Problems(chosen, tracked.ToHashSet(StringComparer.Ordinal))), "nothing wrong with this repository's list");
            foreach (var bad in new[] { "NOTES.md", "src/NOTES.md", "src/a/NOTES.md", "docs/crossvoice-clipper/MY_NOTES.md", "docs/crossvoice-clipper/notes.md", "docs/source/NOTES.md", "docs/wiki/NOTES.md", ".notes/settings.json", "src/.notes/x.md", ".local/m9/x.md", "docs/wiki/.local/x.md",
                "docs/other/README.md", "docs/source/other/x.md", "docs/source/x.txt", "src/../NOTES.md", "docs/design/x/README.md", "research/x/README.md", "src/a/Strings.es.resx", "src/a/third-party.json", "docs/wiki/images/x.png",
                "src/a/node_modules/x.ts", "/src/a.cs", "src\\a.cs", "C:/src/a.cs", ".env", "src/.env", "" })
            {
                Assert.True(SourceBook.Refused(bad) is not null, "refused: " + bad);
                Assert.True(!SourceBook.Of([.. tracked, bad]).Contains(bad), "left out even if Git tracked it: " + bad);
                Assert.True(SourceBook.Problems([.. chosen, bad]).Count > 0, "a package with it is not shipped: " + bad);
            }
            Assert.Equal("src/Mine.cs: not tracked by Git", string.Join('\n', SourceBook.Problems([.. chosen, "src/Mine.cs"], tracked.ToHashSet(StringComparer.Ordinal))), "a file of mine that Git does not track");
            Assert.True(SourceBook.Problems([.. chosen.Where(c => c != "LICENSE")]).SequenceEqual(["LICENSE: missing"]), "a part missing stops it too");
        });

        t.Add("source package (D301): packed, searched and read, each piece with its file, its lines and the commit that has it; what may not be in it is not read even if someone puts it there", () =>
        {
            using var temp = new TempDir();
            var zip = temp.Sub("clipper-source.zip");
            var commit = new string('a', 40);
            var (files, _) = SourceBook.Pack(Root, Tracked(Root), zip, path => path.EndsWith("TextRepeats.cs", StringComparison.Ordinal) ? commit : "");
            using (var written = ZipFile.OpenRead(zip)) Assert.Equal(files, written.Entries.Count, "every file, once");
            // Written in two halves: this file goes in the package too.
            var words = "zeb" + "ra quok" + "ka";
            using (var added = ZipFile.Open(zip, ZipArchiveMode.Update))
            {
                using var writer = new StreamWriter(added.CreateEntry("docs/crossvoice-clipper/MY_NOTES.md").Open());
                writer.Write(words + " notes that are nobody's business");
            }
            var book = SourceBook.At(zip)!;
            Assert.Equal(0, book.Search(words, 4000).Found, "my notes are not read");
            Assert.True(book.Read("MY_NOTES.md", 1, 4000) is { Lines: null, Place: null }, "nor by their name");
            var (text, found, places) = book.Search("how two files are told to say the same words, TextRepeats Run Alike", 9000);
            Assert.True(found > 0 && text.Contains("TextRepeats.cs, from line ", StringComparison.Ordinal), "found by its names: " + string.Join(", ", places.Select(p => p.Path)));
            Assert.True(places.First(p => p.Path.EndsWith("TextRepeats.cs", StringComparison.Ordinal)) is { Commit: var known, From: >= 1 } place && known == commit && place.To > place.From, "with its commit and lines");
            Assert.True(places.Where(p => !p.Path.EndsWith("TextRepeats.cs", StringComparison.Ordinal)).All(p => p.Commit.Length == 0), "a file no commit has links nowhere");
            var (read, lines, at) = book.Read("TextRepeats.cs", 1, 3000);
            Assert.True(lines > 0 && at is { From: 1, Read: true } && at.Path == "src/CrossVoiceClipper.Engine/Domain/TextRepeats.cs" && read.Contains("TextRepeats", StringComparison.Ordinal), "read by the end of its path: " + at?.Path);
            Assert.True(book.Read("NoSuchFile.cs", 1, 3000) is { Lines: null, Place: null }, "a file that is not there");

            // A name of the code is looked up where it says what it is, before the many places that use it.
            foreach (var (name, file) in new[] { ("enum ClipState", "ExtractionContracts.cs"), ("ClipState", "ExtractionContracts.cs"), ("MinReferences", "VoiceRules.cs"), ("FindDuplicate", "ClipperEngine.Sources.cs") })
            {
                var first = book.Search(name, 9000);
                var last = name.Split(' ')[^1];
                Assert.True(first.Places[0].Path.EndsWith(file, StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(first.Text[..Math.Min(first.Text.Length, 1500)], $@"(enum|const \w+|SourceItemRecord\?) {last}\b"), $"{name}: {first.Places[0].Path} {first.Text[..300]}");
            }

            // The files shown under an answer: the ones it names, and otherwise only the ones that say what it says (M9.1, measured: a search also finds what has nothing to do with it).
            const string rules = "src/CrossVoiceClipper.Engine/Domain/ExtractionRules.cs";
            IReadOnlyList<SourcePlace> given = [new("README.md", 1, 60, ""), new(rules, 60, 100, "")];
            string Files(string answer) => string.Join(' ', book.Behind(answer, given).Select(p => p.Path));
            Assert.Equal(rules, Files("Lo dice ExtractionRules.cs: hay fondo desde 0,20 de música."), "the one it names");
            Assert.Equal(rules, Files("Hay fondo si la música pasa de 0,20 o los efectos de 0,30."), "with no name, the one that says its figures");
            Assert.True(book.Behind("Hay fondo si la música pasa de 0,20 o los efectos de 0,30.", given)[0] is { From: > 60 } where && where.To - where.From <= 12, "at the lines that say them");
            Assert.Equal("", Files("Es de código abierto, versión 1.1.0 con licencia Apache-2.0: https://github.com/CrossVoice/CrossVoiceClipper, en GitHub."), "an answer that comes from none of them shows none");
        });
    }
}
