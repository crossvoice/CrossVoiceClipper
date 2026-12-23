using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>L2 (D141): the web client's generated files. Its TypeScript types come from the Engine's Contracts by reflection, with
/// the JSON rules of <c>HostClient.Json</c> (camelCase names, enums as their names, nullable fields as «| null»); its catalogs come
/// from the Desktop's <c>.resx</c> files with the same keys. <c>--generate-web</c> writes them; maintained tests fail when a
/// checked-in file is stale, when the web code uses a key the catalogs lack, or when it has public text outside the catalogs.</summary>
static partial class WebGeneration
{
    const string Header = "// Generated from CrossVoiceClipper.Engine.Contracts by «CrossVoiceClipper.Tests --generate-web». Do not edit.\n";

    static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CrossVoiceClipper.slnx"))) directory = directory.Parent;
            return directory?.FullName ?? throw new Exception("repository root not found");
        }
    }

    static string Web => Path.Combine(Root, "src", "CrossVoiceClipper.Web");
    static string Generated => Path.Combine(Web, "src", "generated");
    static string Resx(string file) => Path.Combine(Root, "src", "CrossVoiceClipper.Desktop", "Localization", file);

    /// <summary>I1: English's and every other language's catalog, by its code (Strings.de.resx is strings.de.json).</summary>
    static IReadOnlyList<(string File, string Resx)> Catalogs =>
    [
        ("strings.en.json", "Strings.resx"),
        .. Directory.EnumerateFiles(Path.Combine(Root, "src", "CrossVoiceClipper.Desktop", "Localization"), "Strings.*.resx")
            .Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)
            .Select(f => ("strings." + f["Strings.".Length..^".resx".Length] + ".json", f)),
    ];

    /// <summary>Writes the generated files into the web client's source. Returns the process exit code.</summary>
    public static int Run()
    {
        Directory.CreateDirectory(Generated);
        File.WriteAllText(Path.Combine(Generated, "contracts.ts"), Contracts(), new UTF8Encoding(false));
        foreach (var (file, resx) in Catalogs) File.WriteAllText(Path.Combine(Generated, file), Strings(Resx(resx)), new UTF8Encoding(false));
        Console.WriteLine("written: " + Generated);
        // S11.1 (D175, D176): THIRD-PARTY-NOTICES.txt, shipped beside the program, from the same data as Ajustes' «Licencias».
        File.WriteAllText(NoticesFile, Notices(), new UTF8Encoding(false));
        Console.WriteLine("written: " + NoticesFile);
        return 0;
    }

    static string NoticesFile => Path.Combine(Root, "src", "CrossVoiceClipper.Desktop", "THIRD-PARTY-NOTICES.txt");
    static string Notices() => CrossVoiceClipper.Engine.Infrastructure.Licenses.Licenses.Read().Notices;

    // ------------------------------------------------------------------ the contracts

    public static string Contracts()
    {
        var types = typeof(ApiInfo).Assembly.GetExportedTypes()
            .Where(t => t.Namespace == typeof(ApiInfo).Namespace && !t.IsNested)
            .OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
        var text = new StringBuilder(Header);
        var nullability = new NullabilityInfoContext();
        foreach (var type in types)
        {
            if (type.IsEnum)
            {
                text.Append('\n').Append("export type ").Append(type.Name).Append(" = ")
                    .Append(string.Join(" | ", Enum.GetNames(type).Select(n => "\"" + n + "\""))).Append(";\n");
                continue;
            }
            var constants = type.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && (f.FieldType == typeof(string) || f.FieldType == typeof(int) || f.FieldType == typeof(double) || f.FieldType == typeof(bool))).ToList();
            // L3.1: a static list of the class's own records (VoiceStrictness.Steps), as JSON with the Host's rules; L3.2: and a static
            // list of strings (SourceLanguages.Codes, MediaExtensions), except a code class's list of all its constants.
            var lists = type.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsInitOnly && f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)
                    && (f.FieldType.GetGenericArguments()[0].DeclaringType == type || f.FieldType.GetGenericArguments()[0] == typeof(string) && f.Name != "All")).ToList();
            var isStatic = type.IsAbstract && type.IsSealed;
            if (!isStatic)
            {
                text.Append('\n').Append("export interface ").Append(type.Name).Append(" {\n");
                foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetMethod is not null && p.Name != "EqualityContract"))
                {
                    if (property.GetCustomAttribute<JsonIgnoreAttribute>() is { Condition: JsonIgnoreCondition.Always }) continue;
                    var optional = property.GetCustomAttribute<JsonIgnoreAttribute>() is { Condition: JsonIgnoreCondition.WhenWritingDefault or JsonIgnoreCondition.WhenWritingNull };
                    var name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.CamelCase.ConvertName(property.Name);
                    text.Append("  ").Append(name).Append(optional ? "?: " : ": ").Append(TypeOf(property.PropertyType, nullability.Create(property))).Append(";\n");
                }
                text.Append("}\n");
            }
            if (constants.Count > 0)
            {
                var name = isStatic ? type.Name : type.Name + "Values";
                text.Append('\n').Append("export const ").Append(name).Append(" = {\n");
                foreach (var field in constants.OrderBy(f => f.MetadataToken))
                {
                    var value = field.GetRawConstantValue();
                    text.Append("  ").Append(field.Name).Append(": ").Append(value switch
                    {
                        string s => JsonSerializer.Serialize(s),
                        bool b => b ? "true" : "false",
                        double d => d.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                        _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
                    }).Append(",\n");
                }
                text.Append("} as const;\n");
            }
            foreach (var list in lists)
                text.Append('\n').Append("export const ").Append(type.Name).Append(list.Name).Append(" = ")
                    .Append(JsonSerializer.Serialize(list.GetValue(null), HostClient.Json)).Append(" as const;\n");
            // A static class's list of every code (ErrorCodes.All, EventCodes.All) is the constants above.
        }
        return text.ToString();
    }

    static string TypeOf(Type type, NullabilityInfo? info)
    {
        if (Nullable.GetUnderlyingType(type) is { } inner) return Plain(inner, info) + " | null";
        var plain = Plain(type, info);
        return info?.ReadState == NullabilityState.Nullable ? plain + " | null" : plain;
    }

    static string Plain(Type type, NullabilityInfo? info)
    {
        if (type == typeof(string) || type == typeof(Guid) || type == typeof(DateTimeOffset) || type == typeof(DateTime) || type == typeof(DateOnly) || type == typeof(TimeSpan) || type == typeof(Uri))
            return "string";
        if (type == typeof(bool)) return "boolean";
        if (type == typeof(int) || type == typeof(long) || type == typeof(double) || type == typeof(float) || type == typeof(decimal)
            || type == typeof(short) || type == typeof(byte) || type == typeof(uint) || type == typeof(ulong))
            return "number";
        if (type == typeof(object)) return "unknown";
        if (type.IsArray) return Element(type.GetElementType()!, info?.ElementType) + "[]";
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            var arguments = type.GetGenericArguments();
            if (definition == typeof(IReadOnlyDictionary<,>) || definition == typeof(Dictionary<,>) || definition == typeof(IDictionary<,>))
                return "Record<string, " + Element(arguments[1], info?.GenericTypeArguments.ElementAtOrDefault(1)) + ">";
            if (definition == typeof(IReadOnlyList<>) || definition == typeof(List<>) || definition == typeof(IEnumerable<>) || definition == typeof(IReadOnlyCollection<>)
                || definition == typeof(IList<>) || definition == typeof(ICollection<>))
                return Element(arguments[0], info?.GenericTypeArguments.ElementAtOrDefault(0)) + "[]";
        }
        if (type.Namespace == typeof(ApiInfo).Namespace) return type.Name;
        throw new InvalidOperationException("no TypeScript type for " + type);
    }

    static string Element(Type type, NullabilityInfo? info)
    {
        var text = TypeOf(type, info);
        return text.Contains(' ') ? "(" + text + ")" : text;
    }

    // ------------------------------------------------------------------ the catalogs

    static readonly JsonSerializerOptions CatalogJson = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Strings(string resx)
    {
        var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var data in XDocument.Load(resx).Root!.Elements("data"))
            entries[(string)data.Attribute("name")!] = ((string?)data.Element("value") ?? "").Replace("\r\n", "\n");
        return JsonSerializer.Serialize(entries, CatalogJson).Replace("\r\n", "\n") + "\n";
    }

    // ------------------------------------------------------------------ checks

    static IEnumerable<string> Sources() =>
        Directory.EnumerateFiles(Path.Combine(Web, "src"), "*.ts*", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "generated" + Path.DirectorySeparatorChar));

    public static void Register(TestRunner t)
    {
        t.AddWindows("web: the generated contracts match the Engine's contracts (L2)", () =>
        {
            var written = File.ReadAllText(Path.Combine(Generated, "contracts.ts")).Replace("\r\n", "\n");
            Assert.True(written == Contracts(), "src/CrossVoiceClipper.Web/src/generated/contracts.ts is stale: run «CrossVoiceClipper.Tests --generate-web»");
            Assert.True(written.Contains("export interface ProjectDto {", StringComparison.Ordinal) && written.Contains("  folderPath: string;", StringComparison.Ordinal)
                && written.Contains("export type LibraryChangeMode = \"Move\" | \"Switch\";", StringComparison.Ordinal)
                && written.Contains("  openedUtc: string | null;", StringComparison.Ordinal) && written.Contains("  args: Record<string, string>;", StringComparison.Ordinal),
                "camelCase names, enums by name, nullable fields and dictionaries");
        });

        t.AddWindows("licenses: THIRD-PARTY-NOTICES.txt is the licenses' data, which names every component and ships its texts (S11.1)", () =>
        {
            var written = File.ReadAllText(NoticesFile).Replace("\r\n", "\n");
            Assert.True(written == Notices(), "src/CrossVoiceClipper.Desktop/THIRD-PARTY-NOTICES.txt is stale: run «CrossVoiceClipper.Tests --generate-web»");
            var licenses = CrossVoiceClipper.Engine.Infrastructure.Licenses.Licenses.Read();
            Assert.Equal("Apache-2.0", licenses.License, "Clipper's license (D175)");
            Assert.True(licenses.LicenseText.Contains("Apache License", StringComparison.Ordinal) && licenses.LicenseText.Contains("Version 2.0, January 2004", StringComparison.Ordinal), "the full Apache-2.0 text");
            Assert.True(licenses.Notice.StartsWith("CrossVoice Clipper\nCopyright 2026 CrossVoice", StringComparison.Ordinal), "the NOTICE");
            Assert.True(licenses.Included.All(i => i.Text is not null || i.License == "Public domain"), "every included component ships its license text");
            Assert.True(licenses.Downloaded.All(i => i.Url is not null && i.Text is null), "every downloaded component points to its upstream");
            foreach (var name in new[] { "SharpCompress", "Bouncy Castle", "React", "MossFormer2", "FFmpeg", "yt-dlp", "Qwen4 35B A3B", "Qwen 3.5 4B", "llama.cpp", "PyTorch", "Deno" })
                Assert.True(licenses.Included.Concat(licenses.Downloaded).Any(i => i.Name.Contains(name, StringComparison.Ordinal)), "listed: " + name);
            Assert.True(!(written.Contains("laughter-detection", StringComparison.Ordinal)), "the removed laughter ResNet is not listed");
        });

        t.AddWindows("web: the generated catalogs match the .resx catalogs, with the same keys (L2)", () =>
        {
            foreach (var (file, resx) in Catalogs)
            {
                var written = File.ReadAllText(Path.Combine(Generated, file)).Replace("\r\n", "\n");
                Assert.True(written == Strings(Resx(resx)), $"src/CrossVoiceClipper.Web/src/generated/{file} is stale: run «CrossVoiceClipper.Tests --generate-web»");
            }
        });

        t.AddWindows("web: every key the web client uses exists, and its code has no public literal text (L2)", () =>
        {
            // The scan itself: text between tags is found; TypeScript generics and arrows are not text.
            Assert.True(JsxText().IsMatch("<span>Hola</span>") && JsxText().IsMatch("<div>Texto <b>x</b></div>"), "the scan finds text between tags");
            Assert.True(!JsxText().IsMatch("useState<Card[] | null>(null);") && !JsxText().IsMatch("(path) => Promise<FolderFacts | null>;")
                && !JsxText().IsMatch("const a = useState<X>(null);\n  const b = useState<Y>(0);"), "and not TypeScript's generics or arrows");
            var catalog = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Generated, "strings.en.json")))!;
            var used = new HashSet<string>();
            var literals = new List<string>();
            foreach (var file in Sources())
            {
                var source = File.ReadAllText(file);
                foreach (Match m in KeyCall().Matches(source)) used.Add(m.Groups[1].Value);
                if (!file.EndsWith(".tsx", StringComparison.Ordinal)) continue;
                // Text between tags, and the attributes a person reads, come from the catalogs.
                foreach (Match m in JsxText().Matches(source))
                {
                    var text = m.Groups[1].Value.Trim();
                    if (text.Any(char.IsLetter) && !InvariantText.Contains(text)) literals.Add($"{Path.GetFileName(file)}: «{text}»");
                }
                foreach (Match m in JsxAttribute().Matches(source))
                    if (m.Groups[2].Value.Any(char.IsLetter) && !InvariantText.Contains(m.Groups[2].Value)) literals.Add($"{Path.GetFileName(file)}: {m.Groups[1].Value}=\"{m.Groups[2].Value}\"");
            }
            var missing = used.Where(k => !catalog.ContainsKey(k) && !(catalog.ContainsKey(k + ".One") && catalog.ContainsKey(k + ".Other"))).ToList();
            Assert.True(used.Count > 50, $"keys found in the web client ({used.Count})");
            Assert.True(missing.Count == 0, "keys missing from the catalogs: " + string.Join(", ", missing));
            Assert.True(literals.Count == 0, "literal text: " + string.Join("; ", literals));
        });
    }

    // Brand words that are the same in every language.
    static readonly HashSet<string> InvariantText = ["Cross", "Voice", "Clipper", "CrossVoice Clipper", "×", "·", "/", "%", "GB", "MB", "KB"];

    /// <summary>t("Key.Path"), plural("Key.Path", …) and the like: a catalog key as the first argument of the text functions.</summary>
    [GeneratedRegex(@"\b(?:t|tf|plural)\(\s*['""]([A-Z][A-Za-z0-9]*(?:\.[A-Za-z0-9_]+)+)['""]")]
    private static partial Regex KeyCall();

    /// <summary>Text right after a tag's «>» and before the next tag («&lt;/…» or «&lt;x…»), on one line, without the characters of
    /// code («=», «;», «(», «)»), so TypeScript generics such as «useState&lt;X&gt;(null)» are not taken for text.</summary>
    [GeneratedRegex(@"(?<![=\-])>([^<>{}=;()\n]*\p{L}[^<>{}=;()\n]*)(?=</|<[A-Za-z])")]
    private static partial Regex JsxText();

    [GeneratedRegex(@"\b(title|placeholder|aria-label|alt)=""([^""]*)""")]
    private static partial Regex JsxAttribute();
}
