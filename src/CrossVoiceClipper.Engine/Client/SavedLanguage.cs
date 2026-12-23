using Microsoft.Data.Sqlite;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Client;

/// <summary>S11.1 (NEXT_STEPS, L2): the interface language the user saved, read before any Host runs, so the Windows launcher, its
/// loading screen and the «already open» notices (122 A) speak it instead of Windows' language. The application database is opened
/// read-only and never created or changed here; a database that is missing, locked or unreadable gives null (the caller falls back
/// to the system's language).</summary>
public static class SavedLanguage
{
    public static string? Read(string dataDirectory)
    {
        var path = Path.Combine(dataDirectory, AppStore.FileName);
        if (!File.Exists(path)) return null;
        try
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false, DefaultTimeout = 1,
            }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT value FROM settings WHERE key = $key";
            command.Parameters.AddWithValue("$key", AppStore.KeyLanguage);
            var language = command.ExecuteScalar() as string;
            return Languages.IsSupported(language) ? language : null;
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return null;
        }
    }
}
