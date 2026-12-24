using System.Reflection;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Infrastructure.Licenses;

/// <summary>M9.1 (D301): a component as the assistant tells it: what Clipper uses it for, and the part of the model catalog that brings it, when one does.</summary>
internal sealed record ClipperPart(string Name, string? Version, string License, string Does, string? Package, bool Included);

/// <summary>S11.1 (D175, D176 112 A): Clipper's licenses from the embedded <c>third-party.json</c>, the repository's LICENSE and NOTICE
/// and the full texts Clipper ships. The same data gives the clients' list and THIRD-PARTY-NOTICES.txt.</summary>
internal static class Licenses
{
    sealed record Entry(string Name, string? Version, string License, string Notice, string? Text, string? Url, string? Does, string? Package);
    sealed record Source(List<Entry> Included, List<Entry> Downloaded);

    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    static string Resource(string name)
    {
        using var stream = typeof(Licenses).Assembly.GetManifestResourceStream("CrossVoiceClipper.Engine.licenses." + name)
            ?? throw new InvalidOperationException($"missing license resource {name}");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }

    /// <summary>The Engine's version, which every project of the solution shares (Directory.Build.props).</summary>
    public static string Version => typeof(Licenses).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        .Split('+')[0] ?? "0.0.0";

    static Source List => JsonSerializer.Deserialize<Source>(Resource("third-party.json"), Json) ?? throw new InvalidOperationException("third-party.json");

    static readonly Lazy<IReadOnlyList<ClipperPart>> Listed = new(() =>
    {
        var source = List;
        ClipperPart Part(Entry e, bool included) => new(e.Name, e.Version, e.License, e.Does ?? throw new InvalidOperationException("third-party.json: what " + e.Name + " does"), e.Package, included);
        return [.. source.Included.Select(e => Part(e, true)), .. source.Downloaded.Select(e => Part(e, false))];
    });

    /// <summary>What Clipper is made of, from the same list.</summary>
    public static IReadOnlyList<ClipperPart> Parts => Listed.Value;

    public static LicensesDto Read()
    {
        var source = List;
        LicenseItemDto Item(Entry e) => new(e.Name, e.Version, e.License, e.Notice, e.Text is { } text ? Resource(text + ".txt") : null, e.Url);
        var included = source.Included.Select(Item).ToList();
        var downloaded = source.Downloaded.Select(Item).ToList();
        var notice = Resource("NOTICE.txt").TrimEnd();
        return new LicensesDto(Version, "Apache-2.0", Resource("Apache-2.0.txt"), notice, included, downloaded, NoticesText(notice, included, downloaded));
    }

    /// <summary>THIRD-PARTY-NOTICES.txt: Clipper's NOTICE, then each component with its notice, then each full text Clipper ships, once.</summary>
    static string NoticesText(string notice, IReadOnlyList<LicenseItemDto> included, IReadOnlyList<LicenseItemDto> downloaded)
    {
        var text = new StringBuilder();
        text.Append(notice).Append("\n\n");
        text.Append("CrossVoice Clipper is licensed under the Apache License, Version 2.0; its full text is in LICENSE next to this file.\n\n");
        void Title(string title) => text.Append(title).Append('\n').Append(new string('=', Math.Min(title.Length, 100))).Append("\n\n");
        void Section(string title, IEnumerable<LicenseItemDto> items)
        {
            Title(title);
            foreach (var item in items)
            {
                text.Append(item.Name).Append(item.Version is null ? "" : " " + item.Version).Append(" · ").Append(item.License).Append('\n');
                text.Append("  ").Append(item.Notice).Append('\n');
                if (item.Url is not null) text.Append("  ").Append(item.Url).Append('\n');
                text.Append('\n');
            }
        }
        Section("Included with CrossVoice Clipper", included);
        Section("Downloaded at first start from their sources", downloaded);
        foreach (var group in included.Where(i => i.Text is not null).GroupBy(i => i.License))
        {
            Title(group.Key + " (" + string.Join(", ", group.Select(i => i.Name)) + ")");
            text.Append(group.First().Text!.TrimEnd()).Append("\n\n");
        }
        return text.ToString().TrimEnd() + "\n";
    }
}
