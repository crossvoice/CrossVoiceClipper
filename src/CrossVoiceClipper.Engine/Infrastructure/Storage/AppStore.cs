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
    /// <summary>"true" once the user started the model download, so it resumes on the next start.</summary>
    public const string KeyModelsWanted = "models_wanted";
    public const string KeyActiveLlm = "active_llm";

    public static readonly IReadOnlyList<Migration> Migrations =
    [
        new(1, "CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);"),
        new(2, "CREATE TABLE imported_llms (id TEXT PRIMARY KEY, name TEXT NOT NULL, file_name TEXT NOT NULL, " +
               "size_bytes INTEGER NOT NULL, sha256 TEXT NOT NULL, added_utc TEXT NOT NULL);"),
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

    public IReadOnlyList<ImportedLlm> ListImportedLlms() => SqliteStore.Guard("imported models read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, file_name, size_bytes, sha256, added_utc FROM imported_llms ORDER BY added_utc;";
        using var reader = command.ExecuteReader();
        var result = new List<ImportedLlm>();
        while (reader.Read())
            result.Add(new ImportedLlm(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3),
                reader.GetString(4), DateTimeOffset.Parse(reader.GetString(5), System.Globalization.CultureInfo.InvariantCulture)));
        return result;
    });

    public void AddImportedLlm(ImportedLlm llm) => SqliteStore.Guard("imported model write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO imported_llms (id, name, file_name, size_bytes, sha256, added_utc) VALUES ($i, $n, $f, $s, $h, $a);";
        command.Parameters.AddWithValue("$i", llm.Id);
        command.Parameters.AddWithValue("$n", llm.Name);
        command.Parameters.AddWithValue("$f", llm.FileName);
        command.Parameters.AddWithValue("$s", llm.SizeBytes);
        command.Parameters.AddWithValue("$h", llm.Sha256);
        command.Parameters.AddWithValue("$a", llm.AddedUtc.ToString("O"));
        command.ExecuteNonQuery();
    });

    public void RemoveImportedLlm(string id) => SqliteStore.Guard("imported model delete", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM imported_llms WHERE id = $i;";
        command.Parameters.AddWithValue("$i", id);
        command.ExecuteNonQuery();
    });

    internal SqliteConnection OpenForTests() => SqliteStore.Open(DatabasePath);
}

/// <summary>An LLM file the user imported (D66), identified by its content hash.</summary>
internal sealed record ImportedLlm(string Id, string Name, string FileName, long SizeBytes, string Sha256, DateTimeOffset AddedUtc);
