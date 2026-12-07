using System.Globalization;
using System.Text.RegularExpressions;

namespace CrossVoiceClipper.Engine.Infrastructure.Models;

/// <summary>A GGUF model split into several files, «name-00001-of-00003.gguf» and so on.
/// llama.cpp opens the first part and finds the others next to it by those exact names, so
/// the parts are imported, kept and checked together.</summary>
internal static partial class GgufParts
{
    [GeneratedRegex(@"^(?<prefix>.+)-(?<no>\d{5})-of-(?<count>\d{5})\.gguf$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SplitName();

    /// <summary>The file names of every part, in order, from the name of any of them. A model
    /// in one file is its own only part.</summary>
    public static IReadOnlyList<string> Names(string fileName)
    {
        var match = SplitName().Match(fileName);
        if (!match.Success) return [fileName];
        var number = int.Parse(match.Groups["no"].Value, CultureInfo.InvariantCulture);
        var count = int.Parse(match.Groups["count"].Value, CultureInfo.InvariantCulture);
        if (count < 2 || number < 1 || number > count) return [fileName];
        var prefix = match.Groups["prefix"].Value;
        return Enumerable.Range(1, count).Select(i => string.Create(CultureInfo.InvariantCulture, $"{prefix}-{i:D5}-of-{count:D5}.gguf")).ToList();
    }

    /// <summary>The model's name: the file name without its extension and part suffix.</summary>
    public static string ModelName(string fileName)
    {
        var match = SplitName().Match(fileName);
        return match.Success && Names(fileName).Count > 1 ? match.Groups["prefix"].Value : Path.GetFileNameWithoutExtension(fileName);
    }
}
