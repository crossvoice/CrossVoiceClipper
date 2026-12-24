using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>One versioned schema step. Versions start at 1 and never change once released.</summary>
internal sealed record Migration(int Version, string Sql);

/// <summary>SQLite access shared by the application store and the project stores. Connections
/// are never pooled, so no file stays open after an operation and project folders can be
/// renamed, moved or deleted.</summary>
internal static class SqliteStore
{
    public static SqliteConnection Open(string path, bool readOnly = false, bool create = true)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = readOnly ? SqliteOpenMode.ReadOnly : create ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite,
            Pooling = false,
        };
        var connection = new SqliteConnection(builder.ToString());
        try
        {
            connection.Open();
            using var pragma = connection.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
            pragma.ExecuteNonQuery();
            return connection;
        }
        catch (SqliteException ex)
        {
            connection.Dispose();
            throw new ClipperException(ErrorCodes.StorageFailed, $"{path}: {ex.Message}", inner: ex);
        }
    }

    /// <summary>M2: a connection for a burst of reads over a large project (its phrases, its inventories' words): SQLite reads the file
    /// through a memory map and keeps more pages, instead of copying every page it visits. Closed right after, so the map never outlives
    /// the reads (a mapped file cannot be moved or deleted on Windows).</summary>
    public static SqliteConnection OpenForReading(string path)
    {
        var connection = Open(path, create: false);
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA mmap_size = 2147483648; PRAGMA cache_size = -32768;";
        pragma.ExecuteNonQuery();
        return connection;
    }

    /// <summary>Applies the pending migrations in order, all of them or none (D305): one transaction,
    /// so SQLite keeps beside the database what it changes until the last one is done, and then deletes
    /// it. When one fails, or Clipper or the PC stops halfway, the database is again as the earlier
    /// Clipper left it. A database written by a newer Clipper is refused rather than silently
    /// downgraded.</summary>
    public static int Migrate(SqliteConnection connection, IReadOnlyList<Migration> migrations, string scope)
    {
        Execute(connection, "CREATE TABLE IF NOT EXISTS schema_migrations (version INTEGER PRIMARY KEY, applied_utc TEXT NOT NULL);");
        var current = CurrentVersion(connection);
        var latest = migrations.Count == 0 ? 0 : migrations.Max(m => m.Version);
        if (current > latest)
            throw new ClipperException(ErrorCodes.StorageNewerVersion,
                $"{scope} schema version {current} is newer than the supported version {latest}.",
                ClipperException.Arg("scope", scope));
        if (current == latest) return current;
        using var transaction = connection.BeginTransaction();
        // Another connection may have done it while this one waited to write.
        var from = current = CurrentVersion(connection);
        var step = current;
        try
        {
            foreach (var migration in migrations.Where(m => m.Version > from).OrderBy(m => m.Version))
            {
                step = migration.Version;
                Execute(connection, migration.Sql, transaction);
                using var record = connection.CreateCommand();
                record.Transaction = transaction;
                record.CommandText = "INSERT INTO schema_migrations (version, applied_utc) VALUES ($v, $t);";
                record.Parameters.AddWithValue("$v", migration.Version);
                record.Parameters.AddWithValue("$t", DateTimeOffset.UtcNow.ToString("O"));
                record.ExecuteNonQuery();
                current = migration.Version;
            }
            transaction.Commit();
        }
        catch (SqliteException ex)
        {
            transaction.Rollback();
            throw new ClipperException(ErrorCodes.StorageFailed, $"{scope} migration {step} failed, and the database stays at version {from}: {ex.Message}", inner: ex);
        }
        return current;
    }

    /// <summary>Runs a storage operation and turns any SQLite failure (read-only file, full
    /// disk, busy database) into a typed <see cref="ErrorCodes.StorageFailed"/>, so callers
    /// can undo what they already changed.</summary>
    public static T Guard<T>(string what, Func<T> body)
    {
        try { return body(); }
        catch (SqliteException ex) { throw new ClipperException(ErrorCodes.StorageFailed, $"{what}: {ex.Message}", inner: ex); }
    }

    public static void Guard(string what, Action body) => Guard<object?>(what, () => { body(); return null; });

    /// <summary>Inside a transaction too: a new command takes its connection's.</summary>
    public static int CurrentVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public static void Execute(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
