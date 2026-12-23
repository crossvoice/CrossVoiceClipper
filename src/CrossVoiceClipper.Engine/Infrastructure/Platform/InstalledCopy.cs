using CrossVoiceClipper.Engine.Contracts;
using Microsoft.Win32;

namespace CrossVoiceClipper.Engine.Infrastructure.Platform;

/// <summary>S11.2 (D179): the installer speaks Clipper's saved language. Inno Setup picks its language before any script runs, from the
/// value <c>Inno Setup: Language</c> of the installed copy's per-user uninstall key (<c>UsePreviousLanguage</c>), so Clipper keeps that
/// value equal to its saved language. Only a program that runs from the installed folder writes it, so a candidate folder or the tests
/// never change an installed copy's key. Never throws: the installer's language is a convenience.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal static class InstalledCopy
{
    /// <summary>The installer's <c>AppId</c> (tools/release/clipper.iss); it must not change between versions.</summary>
    public const string AppId = "{6821DCAD-1E58-4B86-A0DE-D49FF912B425}";

    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppId + "_is1";
    const string LanguageValue = "Inno Setup: Language";
    const string AppPathValue = "Inno Setup: App Path";

    /// <summary>Writes the saved language for the next update when this program is the installed copy. Returns whether it wrote.</summary>
    public static bool SyncLanguage(string? language) => SyncLanguage(language, AppContext.BaseDirectory, UninstallKey);

    internal static bool SyncLanguage(string? language, string programFolder, string keyPath)
    {
        // I2: every language Clipper ships, by its name in the installer; one it does not ship is never written.
        if (language is null || !Languages.IsSupported(language)) return false;
        language = InnoName(language);
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
            if (key?.GetValue(AppPathValue) is not string installed || !SameFolder(installed, programFolder)) return false;
            if (key.GetValue(LanguageValue) as string == language) return false;
            key.SetValue(LanguageValue, language, RegistryValueKind.String);
            return true;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>A language's name in the installer (tools/release/clipper.iss): Inno Setup's names take no hyphen, so «pt-BR» is «ptBR».</summary>
    public static string InnoName(string code) => code.Replace("-", "", StringComparison.Ordinal);

    static bool SameFolder(string a, string b)
    {
        static string Normal(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return string.Equals(Normal(a), Normal(b), StringComparison.OrdinalIgnoreCase);
    }
}
