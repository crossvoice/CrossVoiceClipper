// S8 research tool: checks a .cvo written by Clipper with the import code of the CrossVoice Overlay installed on this PC
// (its own DLLs in C:\Program Files\CrossVoice, loaded read-only in an isolated load context; nothing is installed,
// changed or imported). It runs the same steps Overlay's Desktop import runs before staging a Profile:
//   1. CvoArchive.Open: the 7z container's grammar, CRCs, names and LZMA2 framing;
//   2. CvoProfile7Package.IdentifyManifestVersion: the manifest version Overlay routes the package by;
//   3. CvoProfile7Package.InspectRequired (Profile format 8): manifest grammar, membership, hashes and the Profile's
//      strict decoding;
//   4. CvoProfile7Package.EvaluateCover (D254), without its image decoder: a cover that passes every check of its bytes stops only at
//      «CodecUnavailable». The decoder is a process of the installed Overlay, which this tool does not start.
//   5. OggAudioCodec.Decode on every audio entry: what Overlay plays.
// The candidate review that follows in Overlay (blocking items such as clips over 10 s) is not run here.
// usage: dotnet run -- <file.cvo> [<Overlay folder>] [<report.json>]

using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var cvo = Path.GetFullPath(args[0]);
var overlay = args.Length > 1 ? args[1] : @"C:\Program Files\CrossVoice";
var reportPath = args.Length > 2 ? args[2] : null;
var report = new Dictionary<string, object?> { ["cvo"] = cvo, ["overlay"] = overlay };
const BindingFlags Internal = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
var code = 0;
try
{
    var context = new AssemblyLoadContext("overlay");
    context.Resolving += (ctx, name) =>
    {
        var path = Path.Combine(overlay, name.Name + ".dll");
        return File.Exists(path) ? ctx.LoadFromAssemblyPath(path) : null;
    };
    var persistence = context.LoadFromAssemblyPath(Path.Combine(overlay, "CrossVoice.Persistence.dll"));
    var audio = context.LoadFromAssemblyPath(Path.Combine(overlay, "CrossVoice.Audio.dll"));
    report["persistenceVersion"] = persistence.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

    var archiveType = persistence.GetType("CrossVoice.Persistence.CvoArchive", throwOnError: true)!;
    var packageType = persistence.GetType("CrossVoice.Persistence.CvoProfile7Package", throwOnError: true)!;
    var oggType = audio.GetType("CrossVoice.Audio.OggAudioCodec", throwOnError: true)!;

    using var stream = File.OpenRead(cvo);
    var reader = archiveType.GetMethod("Open", Internal)!.Invoke(null, [stream, CancellationToken.None])!;
    report["containerOpened"] = true;
    try
    {
        var version = await (Task<int>)packageType.GetMethod("IdentifyManifestVersion", Internal)!.Invoke(null, [reader, CancellationToken.None, true])!;
        report["manifestVersion"] = version;
        var inspection = packageType.GetMethod("InspectRequired", Internal)!.Invoke(null, [reader, CancellationToken.None, 8])!;
        await (Task)inspection;
        var result = inspection.GetType().GetProperty("Result")!.GetValue(inspection)!;
        var manifest = result.GetType().GetProperty("Manifest")!.GetValue(result)!;
        report["manifest"] = new
        {
            formatVersion = manifest.GetType().GetProperty("FormatVersion")!.GetValue(manifest),
            profileFormatVersion = manifest.GetType().GetProperty("ProfileFormatVersion")!.GetValue(manifest),
        };
        var files = ((System.Collections.IEnumerable)manifest.GetType().GetProperty("Files")!.GetValue(manifest)!).Cast<object>().ToList();
        var complete = result.GetType().GetProperty("CompleteProfile")!.GetValue(result)!;
        report["profileType"] = complete.GetType().FullName;
        report["profile"] = Describe(complete);
        var evaluation = packageType.GetMethod("EvaluateCover", Internal)!.Invoke(null, [reader, result, null, CancellationToken.None])!;
        await (Task)evaluation;
        var evaluated = evaluation.GetType().GetProperty("Result")!.GetValue(evaluation)!;
        var omission = evaluated.GetType().GetProperty("CoverOmission")!.GetValue(evaluated);
        var described = complete.GetType().GetProperty("Profile8")?.GetValue(complete);
        var cover = described?.GetType().GetProperty("Cover")?.GetValue(described);
        report["cover"] = cover is null ? "none" : new
        {
            described = cover.ToString(),
            bytes = omission?.GetType().GetProperty("Reason")!.GetValue(omission)?.ToString() == "CodecUnavailable" ? "accepted, up to the image decoder" : "refused: " + omission,
        };
        var decoded = new List<object>();
        var openEntry = reader.GetType().GetMethod("OpenEntry", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
        var decode = oggType.GetMethod("Decode", Internal)!;
        foreach (var file in files)
        {
            var path = (string)file.GetType().GetProperty("Path")!.GetValue(file)!;
            if (!path.StartsWith("audio/", StringComparison.Ordinal)) continue;
            using var entry = (Stream)openEntry.Invoke(reader, [path, CancellationToken.None])!;
            using var copy = new MemoryStream();
            entry.CopyTo(copy);
            copy.Position = 0;
            var pcm = decode.Invoke(null, [copy, CancellationToken.None])!;
            var channels = (int)pcm.GetType().GetProperty("Channels")!.GetValue(pcm)!;
            var rate = (int)pcm.GetType().GetProperty("SampleRate")!.GetValue(pcm)!;
            var frames = (long)pcm.GetType().GetProperty("Frames")!.GetValue(pcm)!;
            decoded.Add(new { path, bytes = copy.Length, channels, rate, seconds = Math.Round(frames / (double)rate, 3) });
        }
        report["audioDecoded"] = decoded.Count;
        report["audio"] = decoded;
        report["longest"] = decoded.Count == 0 ? 0 : decoded.Max(d => (double)d.GetType().GetProperty("seconds")!.GetValue(d)!);
        report["result"] = "accepted";
    }
    finally { ((IDisposable)reader).Dispose(); }
}
catch (Exception ex)
{
    var inner = ex is TargetInvocationException { InnerException: { } i } ? i : ex;
    report["result"] = "refused";
    report["error"] = inner.GetType().FullName + ": " + inner.Message;
    report["detail"] = inner.ToString();
    code = 1;
}
var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
if (reportPath is not null) File.WriteAllText(reportPath, json);
Console.WriteLine(json);
return code;

// A compact view of the decoded Profile: its name, pages, slots and variants, read by reflection.
static object Describe(object complete)
{
    object? Find(object value, string name) => value.GetType().GetProperty(name)?.GetValue(value);
    var profile8 = Find(complete, "Profile8");
    var content = profile8 is null ? Find(complete, "Document") : Find(profile8, "Content");
    if (content is null) return new { note = "profile shape not recognized" };
    var pages = ((System.Collections.IEnumerable)Find(content, "Pages")!).Cast<object>().Select(p => new
    {
        name = Find(p, "Name"),
        slots = ((System.Collections.IEnumerable)Find(p, "Slots")!).Cast<object>().Select(s => new
        {
            label = Find(s, "Label"),
            variants = ((System.Collections.IEnumerable)Find(s, "Variants")!).Cast<object>().Count(),
        }).ToList(),
    }).ToList();
    var appearance = profile8 is null ? null : Find(profile8, "Appearance");
    return new { name = Find(content, "Name"), style = appearance is null ? null : Find(appearance, "SelectedStyle")?.ToString(), pages };
}
