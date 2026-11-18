using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

internal sealed record ProjectRecord(Guid Id, string Name, DateTimeOffset CreatedUtc, DateTimeOffset? OpenedUtc);

/// <summary>Project-scope storage (Technical Architecture §2.4): one database inside each
/// project's subfolder of the library. A subfolder is a project when it holds this file.
/// Every SQLite failure surfaces as a typed storage error.</summary>
internal static class ProjectStore
{
    public const string FileName = "clipper-project.db";

    public static readonly IReadOnlyList<Migration> Migrations =
    [
        new(1, """
               CREATE TABLE project (
                   id TEXT PRIMARY KEY,
                   name TEXT NOT NULL,
                   created_utc TEXT NOT NULL,
                   opened_utc TEXT NULL
               );
               """),
    ];

    public static string DatabasePath(string projectFolder) => Path.Combine(projectFolder, FileName);

    public static bool IsProjectFolder(string folder) => File.Exists(DatabasePath(folder));

    public static void Create(string projectFolder, ProjectRecord record) => SqliteStore.Guard("project create", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder));
        SqliteStore.Migrate(connection, Migrations, "project");
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO project (id, name, created_utc, opened_utc) VALUES ($id, $name, $created, NULL);";
        command.Parameters.AddWithValue("$id", record.Id.ToString("D"));
        command.Parameters.AddWithValue("$name", record.Name);
        command.Parameters.AddWithValue("$created", record.CreatedUtc.ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    });

    /// <summary>Reads the project without changing its data. It opens read-write when it can,
    /// so SQLite can roll back a journal left by an interrupted write; a write-protected file
    /// is read read-only. A database from a newer Clipper is reported, not migrated.</summary>
    public static ProjectRecord Read(string projectFolder)
    {
        SqliteConnection connection;
        try { connection = SqliteStore.Open(DatabasePath(projectFolder), create: false); }
        catch (ClipperException) { connection = SqliteStore.Open(DatabasePath(projectFolder), readOnly: true); }
        using (connection)
        {
            try
            {
                var version = SqliteStore.CurrentVersion(connection);
                var latest = Migrations.Max(m => m.Version);
                if (version > latest)
                    throw new ClipperException(ErrorCodes.StorageNewerVersion, $"project schema version {version} > {latest}",
                        ClipperException.Arg("scope", "project"));
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT id, name, created_utc, opened_utc FROM project LIMIT 1;";
                using var reader = command.ExecuteReader();
                if (!reader.Read()) throw new ClipperException(ErrorCodes.ProjectUnreadable, "project table is empty");
                return new ProjectRecord(
                    Guid.Parse(reader.GetString(0)),
                    reader.GetString(1),
                    DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture),
                    reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3), CultureInfo.InvariantCulture));
            }
            catch (SqliteException ex)
            {
                throw new ClipperException(ErrorCodes.ProjectUnreadable, ex.Message, inner: ex);
            }
            catch (FormatException ex)
            {
                throw new ClipperException(ErrorCodes.ProjectUnreadable, ex.Message, inner: ex);
            }
        }
    }

    public static void UpdateName(string projectFolder, string name) =>
        Update(projectFolder, "UPDATE project SET name = $value;", name);

    public static void UpdateOpened(string projectFolder, DateTimeOffset openedUtc) =>
        Update(projectFolder, "UPDATE project SET opened_utc = $value;", openedUtc.ToString("O", CultureInfo.InvariantCulture));

    static void Update(string projectFolder, string sql, string value) => SqliteStore.Guard("project update", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        SqliteStore.Migrate(connection, Migrations, "project");
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    });

    internal static SqliteConnection OpenForTests(string projectFolder) => SqliteStore.Open(DatabasePath(projectFolder));
}
