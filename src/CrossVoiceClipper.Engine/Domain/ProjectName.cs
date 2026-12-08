using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>Project name rules (D58). Each project's subfolder carries its name, so names are
/// unique in a library and map to a valid Windows folder name.</summary>
public static class ProjectName
{
    public const int MaxLength = 80;

    static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    static readonly char[] InvalidFolderChars = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    /// <summary>Returns the trimmed name, or throws a typed error.</summary>
    public static string Validate(string? raw)
    {
        var name = (raw ?? string.Empty).Trim();
        if (name.Length == 0) throw new ClipperException(ErrorCodes.ProjectNameEmpty);
        if (name.Length > MaxLength)
            throw new ClipperException(ErrorCodes.ProjectNameTooLong, args: ClipperException.Arg("max", MaxLength.ToString()));
        if (name.Any(char.IsControl)) throw new ClipperException(ErrorCodes.ProjectNameInvalid);
        if (ToFolderName(name).Trim('_').Length == 0) throw new ClipperException(ErrorCodes.ProjectNameInvalid);
        return name;
    }

    /// <summary>The folder name for a valid project name: characters Windows does not allow are
    /// replaced with «_», trailing dots and spaces are removed, and reserved device names get a
    /// «_» after their stem. Only the folder name changes; the project keeps the name as typed.</summary>
    public static string ToFolderName(string name)
    {
        var chars = name.Select(c => InvalidFolderChars.Contains(c) || char.IsControl(c) ? '_' : c).ToArray();
        var folder = new string(chars).TrimEnd('.', ' ').Trim();
        if (folder.Length == 0) return "_";
        // «COM1» and «COM1.txt» are both device names: the «_» goes right after the stem.
        var stem = folder.Split('.')[0].TrimEnd(' ');
        if (Reserved.Contains(stem)) folder = stem + "_" + folder[stem.Length..];
        return folder;
    }

    /// <summary>Whether Windows refuses <paramref name="c"/> in a file or folder name: its forbidden characters and the
    /// control characters, the same set <c>Path.GetInvalidFileNameChars()</c> gives on Windows. L1: names follow Windows'
    /// rules on every OS, since exports go to Overlay on Windows (D140); on Linux .NET's list holds only «/» and NUL.</summary>
    public static bool IsInvalidNameChar(char c) => InvalidFolderChars.Contains(c) || char.IsControl(c);

    /// <summary>Whether a name is a Windows device name («CON», «COM1.txt»), which cannot be a
    /// file or folder name.</summary>
    public static bool IsReservedDeviceName(string name) => Reserved.Contains(name.Split('.')[0].TrimEnd(' '));

    /// <summary>Names compare like Windows folder names: ignoring case.</summary>
    public static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
