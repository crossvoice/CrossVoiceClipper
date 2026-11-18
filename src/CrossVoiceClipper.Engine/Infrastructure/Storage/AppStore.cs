using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>Application-scope storage (Technical Architecture §2.4): one database in the
/// application data folder. In S0 it holds the language, the library root and whether the
/// first start is complete; later slices add their own tables through new migrations.</summary>
internal sealed class AppStore(string dataDirectory)
{
    public const string FileName = "clipper.db";
    public const string KeyLanguage = "language";
    public const string KeyLibraryRoot = "library_root";
    public const string KeyFirstStartCompleted = "first_start_completed";

    public static readonly IReadOnlyList<Migration> Migrations =
    [
        new(1, "CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);"),
    ];

    public string DatabasePath { get; } = Path.Combine(dataDirectory, FileName);

    public void Initialize() => SqliteStore.Guard("application database", () =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        using var connection = SqliteStore.Open(DatabasePath);
        SqliteStore.Migrate(connection, Migrations, "application");
    });

    public string? Get(string key) => SqliteStore.Guard("settings read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $k;";
        command.Parameters.AddWithValue("$k", key);
        return command.ExecuteScalar() as string;
    });

    /// <summary>Writes several settings in one transaction.</summary>
    public void Set(params (string Key, string Value)[] values) => SqliteStore.Guard("settings write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var transaction = connection.BeginTransaction();
        foreach (var (key, value) in values)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO settings (key, value) VALUES ($k, $v) ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
            command.Parameters.AddWithValue("$k", key);
            command.Parameters.AddWithValue("$v", value);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    });

    internal SqliteConnection OpenForTests() => SqliteStore.Open(DatabasePath);
}
