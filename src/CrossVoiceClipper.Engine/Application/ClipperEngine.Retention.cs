using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>S9 retention (Technical Architecture §2 principle 5, §15): what a project, the library and the model store
/// leave behind is removed when nothing uses it any more. Every sweep only removes what Clipper itself wrote and nothing
/// refers to, reads the database first and removes nothing when it cannot, and never fails what called it.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>D127: a stored decision can be undone for 7 days; then its row and its replaced masters go.</summary>
    internal static readonly TimeSpan HistoryKept = TimeSpan.FromDays(7);

    string? _tidiedRoot;

    /// <summary>At a project's open, inside the Engine's lock and before its workers start: the edit history older than
    /// <see cref="HistoryKept"/>, then masters, history folders and audio copies nothing names, folders a removed source
    /// left aside, and a database that is mostly free pages.</summary>
    void TidyProject(string folder)
    {
        try
        {
            var edits = ProjectStore.PruneEdits(folder, _time.GetUtcNow() - HistoryKept);
            DeleteHistory(folder, edits);
            var files = SweepMasters(folder) + SweepSourceCopies(folder) + SweepUploads(folder);
            var aside = 0;
            foreach (var path in Directory.EnumerateDirectories(folder, ".removed-*").ToList())
            {
                // Review of S9: a removal that failed after moving its copies aside left rows that still name them; those
                // copies go back first, and only what nothing names is recycled.
                if (Path.GetFileName(path).StartsWith(ClipsAside, StringComparison.Ordinal) ? ReturnClips(folder, path) : ReturnReferencedCopies(folder, path)) continue;
                RecycleAside(path);
                aside++;
            }
            var compacted = ProjectStore.CompactIfWorthIt(folder);
            if (edits.Count + files + aside > 0 || compacted is not null)
                SafeLog(DiagnosticLevels.Info, EventCodes.RetentionDone, new Dictionary<string, string>
                {
                    ["path"] = folder,
                    ["edits"] = edits.Count.ToString(CultureInfo.InvariantCulture),
                    ["files"] = (files + aside).ToString(CultureInfo.InvariantCulture),
                    ["freed"] = (compacted ?? 0).ToString(CultureInfo.InvariantCulture),
                });
        }
        catch (Exception ex)
        {
            // Never fails the open (review of S9: a busy or damaged database is recorded and the sweep tried again next time).
            SafeLog(DiagnosticLevels.Warning, EventCodes.RetentionFailed, ClipperException.Arg("path", folder), ex.Message);
        }
    }

    /// <summary>Moves back into «sources» the copies of an aside folder that a file's row still names; true when the folder
    /// is then empty (nothing left to recycle).</summary>
    static bool ReturnReferencedCopies(string folder, string aside)
    {
        var used = ProjectStore.ReadSources(folder).Items.Where(i => i.AudioFile is not null)
            .Select(i => Path.GetFileNameWithoutExtension(i.AudioFile!)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sources = Path.Combine(folder, SourcesFolder);
        foreach (var file in Directory.EnumerateFiles(aside).ToList())
        {
            if (!used.Contains(Path.GetFileNameWithoutExtension(file))) continue;
            var target = Path.Combine(sources, Path.GetFileName(file));
            if (File.Exists(target)) continue;
            Directory.CreateDirectory(sources);
            File.Move(file, target);
        }
        if (Directory.EnumerateFileSystemEntries(aside).Any()) return false;
        Directory.Delete(aside);
        return true;
    }

    /// <summary>Folders set aside by Clipper end with its marker and eight hexadecimal characters (review of S9: a project
    /// the user named «x.deleting-later» is not one of them). M5: a project being duplicated is made in a «.copying-» one.</summary>
    static readonly System.Text.RegularExpressions.Regex AsideName =
        new(@"^(?<name>.+)\.(?<kind>deleting|renaming|copying)-[0-9a-f]{8}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    internal static bool IsAside(string folderName) => AsideName.IsMatch(folderName);

    /// <summary>Audio copies in the project's «sources» folder that no file names (a Clipper closed between placing a
    /// copy and storing its row). Called inside the Engine's lock, where copies are placed.</summary>
    static int SweepSourceCopies(string folder)
    {
        var sources = Path.Combine(folder, SourcesFolder);
        if (!Directory.Exists(sources)) return 0;
        var used = ProjectStore.ReadSources(folder).Items.Where(i => i.AudioFile is not null)
            .Select(i => Path.GetFileNameWithoutExtension(i.AudioFile!)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(sources))
        {
            var extension = Path.GetExtension(file);
            if (!extension.Equals(".flac", StringComparison.OrdinalIgnoreCase) && !extension.Equals(".peaks", StringComparison.OrdinalIgnoreCase)) continue;
            if (used.Contains(Path.GetFileNameWithoutExtension(file))) continue;
            try { File.Delete(file); removed++; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return removed;
    }

    /// <summary>Once per library root and run, inside the Engine's lock, before its projects are listed: a project
    /// whose permanent delete was cut short is deleted, and one caught in a rename that only changed its letter case
    /// (a hidden «.renaming-» folder) gets its name back. A duplicate cut short (M5) is deleted.</summary>
    void TidyLibrary(string root)
    {
        if (string.Equals(_tidiedRoot, root, StringComparison.OrdinalIgnoreCase)) return;
        _tidiedRoot = root;
        try
        {
            var doomed = new List<string>();
            foreach (var folder in Directory.EnumerateDirectories(root))
            {
                var match = AsideName.Match(Path.GetFileName(folder));
                if (!match.Success) continue;
                // M5: a copy cut short is only a copy; its original is whole.
                if (match.Groups["kind"].Value is "deleting" or "copying")
                {
                    if (string.Equals(folder, _duplicateStaging, StringComparison.OrdinalIgnoreCase)) continue;
                    doomed.Add(folder);
                    continue;
                }
                if (!ProjectStore.IsProjectFolder(folder)) continue;
                var original = Path.Combine(root, match.Groups["name"].Value);
                if (Directory.Exists(original)) continue;
                try
                {
                    Directory.Move(folder, original);
                    SafeLog(DiagnosticLevels.Warning, EventCodes.ProjectRestored, ClipperException.Arg("name", Path.GetFileName(original)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    SafeLog(DiagnosticLevels.Warning, EventCodes.ProjectLeftover, ClipperException.Arg("path", folder), ex.Message);
                }
            }
            // A permanent delete the user asked for is finished off the Engine's lock: it can be many gigabytes.
            if (doomed.Count > 0)
                _ = Task.Run(() =>
                {
                    foreach (var folder in doomed)
                    {
                        Folders.TryDelete(folder);
                        if (Directory.Exists(folder)) SafeLog(DiagnosticLevels.Warning, EventCodes.ProjectLeftover, ClipperException.Arg("path", folder));
                    }
                });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.RetentionFailed, ClipperException.Arg("path", root), ex.Message);
        }
    }

    /// <summary>At start, before anything is downloaded or installed: folders an install left aside («.old-», «.staging»),
    /// copies of an imported model that was never registered (a Clipper closed during the copy) and their temporary
    /// files, archives of installed packages (a Clipper closed between the install and their removal), and partial
    /// downloads of files the catalog no longer has.</summary>
    void TidyModelStore()
    {
        var removed = 0;
        try
        {
            foreach (var group in new[] { "engine", "tools", "audio" })
            {
                var parent = Path.Combine(_store.Root, group);
                if (!Directory.Exists(parent)) continue;
                foreach (var folder in Directory.EnumerateDirectories(parent))
                {
                    var name = Path.GetFileName(folder);
                    if (!name.Contains(".old-", StringComparison.Ordinal) && !name.EndsWith(".staging", StringComparison.Ordinal)) continue;
                    Folders.TryDelete(folder);
                    if (!Directory.Exists(folder)) removed++;
                }
            }
            var llm = Path.Combine(_store.Root, "llm");
            if (Directory.Exists(llm))
            {
                var registered = _app.ListImportedLlms().Select(l => l.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var folder in Directory.EnumerateDirectories(llm, "imported-*"))
                {
                    var temporaries = Directory.EnumerateFiles(folder, "*.tmp").ToList();
                    if (registered.Contains(Path.GetFileName(folder)))
                    {
                        foreach (var temporary in temporaries)
                            try { File.Delete(temporary); removed++; }
                            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                        continue;
                    }
                    // Only a copy cut short (it holds a «.tmp») is removed: an unregistered folder without one may be the only
                    // copy of a model whose original the user deleted (review of S9: settings recreated). It is recorded instead.
                    if (temporaries.Count == 0)
                    {
                        SafeLog(DiagnosticLevels.Info, EventCodes.ProjectLeftover, ClipperException.Arg("path", folder));
                        continue;
                    }
                    Folders.TryDelete(folder);
                    if (!Directory.Exists(folder)) removed++;
                }
            }
            var archives = new[] { ModelCatalog.PythonPackage, ModelCatalog.LlamaPackage, ModelCatalog.WheelsPackage };
            var engineChecked = EngineChecked();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var package in _catalog.Packages)
            {
                foreach (var file in package.Files) known.Add(_store.FilePath(file));
                var archive = package.Group == ModelGroups.Tools || (archives.Contains(package.Id) && engineChecked);
                if (!archive || !PackageReady(package)) continue;
                foreach (var file in package.Files)
                {
                    var path = _store.FilePath(file);
                    if (!File.Exists(path)) continue;
                    try { File.Delete(path); removed++; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
            foreach (var model in _catalog.Llms)
                foreach (var file in model.Files) known.Add(_store.FilePath(file));
            // Partial downloads sit next to their file: the models, the audio models and the download folders (never the
            // installed Python or llama.cpp, with their thousands of files).
            var places = new[] { "llm", "audio", Path.Combine("engine", "downloads"), Path.Combine("tools", "downloads") }
                .Select(p => Path.Combine(_store.Root, p)).Where(Directory.Exists);
            foreach (var place in places.ToList())
            {
                foreach (var part in Directory.EnumerateFiles(place, "*.part", SearchOption.AllDirectories))
                {
                    if (known.Contains(part[..^".part".Length])) continue;
                    try { File.Delete(part); removed++; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                // A download's verification note goes with its file.
                foreach (var note in Directory.EnumerateFiles(place, "*" + VerifiedSuffix, SearchOption.AllDirectories))
                {
                    if (File.Exists(note[..^VerifiedSuffix.Length])) continue;
                    try { File.Delete(note); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
        }
        catch (Exception ex) when (ex is ClipperException or IOException or UnauthorizedAccessException)
        {
            SafeLog(DiagnosticLevels.Warning, EventCodes.RetentionFailed, ClipperException.Arg("path", _store.Root), ex.Message);
        }
        if (removed > 0)
            SafeLog(DiagnosticLevels.Info, EventCodes.RetentionDone, new Dictionary<string, string>
            {
                ["path"] = _store.Root, ["edits"] = "0", ["files"] = removed.ToString(CultureInfo.InvariantCulture), ["freed"] = "0",
            });
    }
}
