using System.Windows;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.Localization;

/// <summary>Localized presentation of numbers, sizes, dates, typed errors and diagnostics.</summary>
public static class Display
{
    public static string Bytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        var format = unit == 0 || value >= 100 ? "N0" : "N1";
        return value.ToString(format, Loc.Instance.Culture) + " " + units[unit];
    }

    public static string Bytes(long? bytes) => bytes is long value ? Bytes(value) : "—";

    /// <summary>A model or download size, always in GB with one decimal so the sizes of a list
    /// line up («0,1 GB», «1,5 GB»), in the same units as <see cref="Bytes(long)"/>.</summary>
    public static string Gigabytes(long bytes) =>
        (bytes / (1024.0 * 1024 * 1024)).ToString("N1", Loc.Instance.Culture) + " GB";

    /// <summary>A graphics card's total memory in whole GB, as cards are sold («32 GB»).</summary>
    public static string GpuMemory(long bytes) =>
        Math.Max(1, Math.Round(bytes / (1024.0 * 1024 * 1024))).ToString("N0", Loc.Instance.Culture) + " GB";

    /// <summary>A whole percentage without its sign («57»), rounded down so a task never
    /// reads 100 before it ends.</summary>
    public static string Percent(double percent) =>
        Math.Clamp(Math.Floor(percent), 0, 100).ToString("N0", Loc.Instance.Culture);

    /// <summary>The brush that goes with a state: the colors of the status pills.</summary>
    public static Brush KindBrush(PillKind kind) => (Brush)Application.Current.FindResource(kind switch
    {
        PillKind.Ok => "Clipper.Active",
        PillKind.Warn => "Clipper.Warning",
        PillKind.Err => "Clipper.Error",
        _ => "Clipper.Accent",
    });

    public static string Relative(DateTimeOffset when)
    {
        var local = when.ToLocalTime();
        var span = DateTimeOffset.Now - local;
        if (span < TimeSpan.FromMinutes(1)) return Loc.Text("Time.JustNow");
        if (span < TimeSpan.FromHours(1)) return Loc.Format("Time.Minutes", ("n", (int)span.TotalMinutes));
        if (local.Date == DateTime.Today) return Loc.Format("Time.Hours", ("n", Math.Max(1, (int)span.TotalHours)));
        if (local.Date == DateTime.Today.AddDays(-1)) return Loc.Text("Time.Yesterday");
        if (span < TimeSpan.FromDays(7)) return Loc.Format("Time.Days", ("n", (int)Math.Ceiling(span.TotalDays)));
        return local.ToString("d", Loc.Instance.Culture);
    }

    /// <summary>«Today, 10:05», «Yesterday, 18:30» or a date with its time.</summary>
    public static string DateAndTime(DateTimeOffset when)
    {
        var local = when.ToLocalTime();
        var time = local.ToString("t", Loc.Instance.Culture);
        if (local.Date == DateTime.Today) return Loc.Format("Time.TodayAt", ("time", time));
        if (local.Date == DateTime.Today.AddDays(-1)) return Loc.Format("Time.YesterdayAt", ("time", time));
        return local.ToString("g", Loc.Instance.Culture);
    }

    /// <summary>«today», «yesterday» or a short date, for running text.</summary>
    public static string Day(DateTimeOffset when)
    {
        var local = when.ToLocalTime();
        if (local.Date == DateTime.Today) return Loc.Text("Time.TodayLower");
        if (local.Date == DateTime.Today.AddDays(-1)) return Loc.Text("Time.YesterdayLower");
        return local.ToString("d", Loc.Instance.Culture);
    }

    public static string Initials(string name)
    {
        var words = name.Split([' ', '-', '_', '·', '.', ':'], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => char.IsLetterOrDigit(w[0])).ToArray();
        if (words.Length == 0) return "?";
        if (words.Length == 1) return new string(words[0].Where(char.IsLetterOrDigit).Take(2).ToArray()).ToUpperInvariant();
        return (char.ToUpperInvariant(words[0][0]).ToString() + char.ToUpperInvariant(words[^1][0])).ToUpperInvariant();
    }

    public static Brush CoverBrush(Guid id) =>
        (Brush)Application.Current.FindResource("Clipper.Cover." + (Math.Abs(id.GetHashCode()) % 4));

    public static Brush CoverBrush(string name) =>
        (Brush)Application.Current.FindResource("Clipper.Cover." + (Math.Abs(StableHash(name)) % 4));

    static int StableHash(string text)
    {
        unchecked
        {
            var hash = 17;
            foreach (var c in text.ToUpperInvariant()) hash = hash * 31 + c;
            return hash == int.MinValue ? 0 : hash;
        }
    }

    // ------------------------------------------------------------------ typed errors

    public static string ErrorTitle(string code) => ErrorTitle(code, null);

    /// <summary>The error title with its arguments, for titles that name something («{file}»).</summary>
    public static string ErrorTitle(string code, IReadOnlyDictionary<string, string>? args) =>
        Loc.Has("Error." + code + ".Title") ? Loc.Format("Error." + code + ".Title", args) : Loc.Text("Error." + ErrorCodes.Unexpected + ".Title");

    /// <summary>The error's help; a code whose «reason» has its own help uses it (s8.1: a language model this
    /// version of Clipper cannot read).</summary>
    public static string ErrorHelp(string code, IReadOnlyDictionary<string, string>? args)
    {
        if (args?.GetValueOrDefault("reason") is { Length: > 0 } reason && Loc.Has("Error." + code + "." + reason + ".Help"))
            return Loc.Format("Error." + code + "." + reason + ".Help", args);
        return Loc.Has("Error." + code + ".Help") ? Loc.Format("Error." + code + ".Help", args) : Loc.Text("Error." + ErrorCodes.Unexpected + ".Help");
    }

    /// <summary>S10: an event's title in <paramref name="language"/>, as a report gives it to its reader.</summary>
    public static string EventTitleIn(string code, IReadOnlyDictionary<string, string>? args, string language)
    {
        if (Loc.HasIn("Event." + code, language)) return Loc.FormatIn("Event." + code, language, args);
        if (Loc.HasIn("Error." + code + ".Title", language)) return Loc.FormatIn("Error." + code + ".Title", language, args);
        return code;
    }

    /// <summary>S10: an error's help in <paramref name="language"/>; an event without help gives an empty text.</summary>
    public static string EventHelpIn(string code, IReadOnlyDictionary<string, string>? args, string language)
    {
        if (args?.GetValueOrDefault("reason") is { Length: > 0 } reason && Loc.HasIn("Error." + code + "." + reason + ".Help", language))
            return Loc.FormatIn("Error." + code + "." + reason + ".Help", language, args);
        return Loc.HasIn("Error." + code + ".Help", language) ? Loc.FormatIn("Error." + code + ".Help", language, args) : "";
    }

    /// <summary>The text of a diagnostics event: its error title, or its event message.</summary>
    public static string EventMessage(DiagnosticEventDto item)
    {
        if (Loc.Has("Event." + item.Code)) return Loc.Format("Event." + item.Code, item.Args);
        if (Loc.Has("Error." + item.Code + ".Title")) return Loc.Format("Error." + item.Code + ".Title", item.Args);
        return item.Code;
    }
}
