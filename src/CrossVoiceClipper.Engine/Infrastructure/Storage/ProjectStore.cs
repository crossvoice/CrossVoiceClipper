using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

internal sealed record ProjectRecord(Guid Id, string Name, DateTimeOffset CreatedUtc, DateTimeOffset? OpenedUtc, ProjectTemplateCopy? Template = null);

/// <summary>The copy of a template version a project keeps (D21, D70), with its switches
/// (D36): a category without a stored switch is on.</summary>
internal sealed record ProjectTemplateCopy(
    string TemplateId,
    string TemplateName,
    int Version,
    IReadOnlyList<CategoryDto> Categories,
    IReadOnlyDictionary<string, bool> Switches)
{
    public bool IsEnabled(string categoryId) => !Switches.TryGetValue(categoryId, out var on) || on;
    public int EnabledCount => Categories.Count(c => IsEnabled(c.Id));
}

/// <summary>Project-scope storage (Technical Architecture §2.4): one database inside each
/// project's subfolder of the library. A subfolder is a project when it holds this file.
/// Every SQLite failure surfaces as a typed storage error.</summary>
internal static class ProjectStore
{
    public const string FileName = "clipper-project.db";
    public const string KeyNoiseReduction = "noise_reduction";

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
        // S2: the template copy, the category switches and the audio override (D14, D21, D36).
        new(2, """
               CREATE TABLE project_template (
                   id INTEGER PRIMARY KEY CHECK (id = 1),
                   template_id TEXT NOT NULL,
                   template_name TEXT NOT NULL,
                   version INTEGER NOT NULL,
                   content TEXT NOT NULL,
                   assigned_utc TEXT NOT NULL
               );
               CREATE TABLE category_switches (category_id TEXT PRIMARY KEY, enabled INTEGER NOT NULL);
               CREATE TABLE project_settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);
               """),
    ];

    public static string DatabasePath(string projectFolder) => Path.Combine(projectFolder, FileName);

    public static bool IsProjectFolder(string folder) => File.Exists(DatabasePath(folder));

    public static void Create(string projectFolder, ProjectRecord record) => SqliteStore.Guard("project create", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder));
        SqliteStore.Migrate(connection, Migrations, "project");
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO project (id, name, created_utc, opened_utc) VALUES ($id, $name, $created, NULL);";
        command.Parameters.AddWithValue("$id", record.Id.ToString("D"));
        command.Parameters.AddWithValue("$name", record.Name);
        command.Parameters.AddWithValue("$created", record.CreatedUtc.ToString("O", CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
        if (record.Template is { } template) WriteTemplate(connection, transaction, template, record.CreatedUtc);
        transaction.Commit();
    });

    /// <summary>Reads the project without changing its data. It opens read-write when it can,
    /// so SQLite can roll back a journal left by an interrupted write; a write-protected file
    /// is read read-only. A database from a newer Clipper is reported, not migrated, and one
    /// from before S2 reads as a project without a template.</summary>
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
                ProjectRecord record;
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT id, name, created_utc, opened_utc FROM project LIMIT 1;";
                    using var reader = command.ExecuteReader();
                    if (!reader.Read()) throw new ClipperException(ErrorCodes.ProjectUnreadable, "project table is empty");
                    record = new ProjectRecord(
                        Guid.Parse(reader.GetString(0)),
                        reader.GetString(1),
                        DateTimeOffset.Parse(reader.GetString(2), CultureInfo.InvariantCulture),
                        reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3), CultureInfo.InvariantCulture));
                }
                return version >= 2 ? record with { Template = ReadTemplate(connection) } : record;
            }
            catch (SqliteException ex)
            {
                throw new ClipperException(ErrorCodes.ProjectUnreadable, ex.Message, inner: ex);
            }
            catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException)
            {
                throw new ClipperException(ErrorCodes.ProjectUnreadable, ex.Message, inner: ex);
            }
        }
    }

    static ProjectTemplateCopy? ReadTemplate(SqliteConnection connection)
    {
        string templateId, templateName, content;
        int version;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT template_id, template_name, version, content FROM project_template WHERE id = 1;";
            using var reader = command.ExecuteReader();
            if (!reader.Read()) return null;
            (templateId, templateName, version, content) = (reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3));
        }
        var switches = new Dictionary<string, bool>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT category_id, enabled FROM category_switches;";
            using var reader = command.ExecuteReader();
            while (reader.Read()) switches[reader.GetString(0)] = reader.GetInt64(1) != 0;
        }
        return new ProjectTemplateCopy(templateId, templateName, version, ContentJson.Read(content), switches);
    }

    /// <summary>The project's audio override (D14): null follows the global setting.</summary>
    public static bool? ReadNoiseReduction(string projectFolder) => SqliteStore.Guard("project settings read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < 2) return (bool?)null;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM project_settings WHERE key = $k;";
        command.Parameters.AddWithValue("$k", KeyNoiseReduction);
        return command.ExecuteScalar() is string value ? value == "true" : null;
    });

    public static void UpdateName(string projectFolder, string name) =>
        Update(projectFolder, "UPDATE project SET name = $value;", name);

    public static void UpdateOpened(string projectFolder, DateTimeOffset openedUtc) =>
        Update(projectFolder, "UPDATE project SET opened_utc = $value;", openedUtc.ToString("O", CultureInfo.InvariantCulture));

    /// <summary>Replaces the template copy, keeping the switches of the categories that remain
    /// and setting the ones given in <paramref name="switches"/>; switches of categories that are
    /// gone are dropped. One transaction.</summary>
    public static void ReplaceTemplate(string projectFolder, ProjectTemplateCopy template, DateTimeOffset utc) => Write(projectFolder, "project template write", (connection, transaction) =>
    {
        WriteTemplate(connection, transaction, template, utc);
        var ids = template.Categories.Select(c => c.Id).ToHashSet();
        foreach (var stale in ReadSwitchIds(connection, transaction).Where(id => !ids.Contains(id)))
            Run(connection, transaction, "DELETE FROM category_switches WHERE category_id = $id;", ("$id", stale));
    });

    public static void SetSwitches(string projectFolder, IReadOnlyDictionary<string, bool> switches) => Write(projectFolder, "category switch write", (connection, transaction) =>
    {
        foreach (var (id, enabled) in switches)
            Run(connection, transaction, """
                INSERT INTO category_switches (category_id, enabled) VALUES ($id, $on)
                ON CONFLICT(category_id) DO UPDATE SET enabled = excluded.enabled;
                """, ("$id", id), ("$on", enabled ? 1 : 0));
    });

    public static void SetNoiseReduction(string projectFolder, bool? value) => Write(projectFolder, "project settings write", (connection, transaction) =>
    {
        if (value is bool on)
            Run(connection, transaction, """
                INSERT INTO project_settings (key, value) VALUES ($k, $v) ON CONFLICT(key) DO UPDATE SET value = excluded.value;
                """, ("$k", KeyNoiseReduction), ("$v", on ? "true" : "false"));
        else Run(connection, transaction, "DELETE FROM project_settings WHERE key = $k;", ("$k", KeyNoiseReduction));
    });

    static void WriteTemplate(SqliteConnection connection, SqliteTransaction transaction, ProjectTemplateCopy template, DateTimeOffset utc)
    {
        Run(connection, transaction, """
            INSERT INTO project_template (id, template_id, template_name, version, content, assigned_utc) VALUES (1, $t, $n, $v, $c, $u)
            ON CONFLICT(id) DO UPDATE SET template_id = excluded.template_id, template_name = excluded.template_name,
                version = excluded.version, content = excluded.content, assigned_utc = excluded.assigned_utc;
            """, ("$t", template.TemplateId), ("$n", template.TemplateName), ("$v", template.Version),
            ("$c", ContentJson.Write(template.Categories)), ("$u", utc.ToString("O", CultureInfo.InvariantCulture)));
        foreach (var (id, enabled) in template.Switches)
            Run(connection, transaction, """
                INSERT INTO category_switches (category_id, enabled) VALUES ($id, $on)
                ON CONFLICT(category_id) DO UPDATE SET enabled = excluded.enabled;
                """, ("$id", id), ("$on", enabled ? 1 : 0));
    }

    static List<string> ReadSwitchIds(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT category_id FROM category_switches;";
        using var reader = command.ExecuteReader();
        var ids = new List<string>();
        while (reader.Read()) ids.Add(reader.GetString(0));
        return ids;
    }

    static void Update(string projectFolder, string sql, string value) => Write(projectFolder, "project update", (connection, transaction) =>
        Run(connection, transaction, sql, ("$value", value)));

    /// <summary>Opens an existing project database, applies its pending migrations and runs the
    /// writes in one transaction.</summary>
    static void Write(string projectFolder, string what, Action<SqliteConnection, SqliteTransaction> body) => SqliteStore.Guard(what, () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        SqliteStore.Migrate(connection, Migrations, "project");
        using var transaction = connection.BeginTransaction();
        body(connection, transaction);
        transaction.Commit();
    });

    static void Run(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    internal static SqliteConnection OpenForTests(string projectFolder) => SqliteStore.Open(DatabasePath(projectFolder));
}
