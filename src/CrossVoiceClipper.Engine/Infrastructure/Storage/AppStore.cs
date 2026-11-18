using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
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
    // Processing defaults (S2: D14, D15, D19) and the template proposed for the next project.
    public const string KeyNoiseReduction = "noise_reduction";
    public const string KeyVoiceMinSimilarity = "voice_min_similarity";
    public const string KeyVoiceMargin = "voice_margin";
    public const string KeyClipMaxSeconds = "clip_max_seconds";
    public const string KeyLastTemplate = "last_template";

    public static readonly IReadOnlyList<Migration> Migrations =
    [
        new(1, "CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);"),
        new(2, "CREATE TABLE imported_llms (id TEXT PRIMARY KEY, name TEXT NOT NULL, file_name TEXT NOT NULL, " +
               "size_bytes INTEGER NOT NULL, sha256 TEXT NOT NULL, added_utc TEXT NOT NULL);"),
        // S2: category templates (D12, D21). A version never changes once published; a draft
        // holds the edits of a user template until it is published or discarded.
        new(3, """
               CREATE TABLE templates (id TEXT PRIMARY KEY, name TEXT NOT NULL, built_in INTEGER NOT NULL,
                   based_on TEXT NULL, created_utc TEXT NOT NULL);
               CREATE TABLE template_versions (template_id TEXT NOT NULL REFERENCES templates(id) ON DELETE CASCADE,
                   version INTEGER NOT NULL, content TEXT NOT NULL, published_utc TEXT NOT NULL,
                   PRIMARY KEY (template_id, version));
               CREATE TABLE template_drafts (template_id TEXT PRIMARY KEY REFERENCES templates(id) ON DELETE CASCADE,
                   base_version INTEGER NULL, content TEXT NOT NULL, updated_utc TEXT NOT NULL);
               """),
        // S2, D72: built-in templates become editable. builtin_version is the Clipper version of the
        // template last applied, builtin_base the template version it created, builtin_pending a
        // newer Clipper version waiting for the user's choice because the user edited the template.
        new(4, """
               ALTER TABLE templates ADD COLUMN builtin_version INTEGER NULL;
               ALTER TABLE templates ADD COLUMN builtin_base INTEGER NULL;
               ALTER TABLE templates ADD COLUMN builtin_pending INTEGER NULL;
               UPDATE templates SET
                   builtin_version = (SELECT MAX(version) FROM template_versions v WHERE v.template_id = templates.id),
                   builtin_base = (SELECT MAX(version) FROM template_versions v WHERE v.template_id = templates.id)
               WHERE built_in = 1;
               """),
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

    // ------------------------------------------------------------------ templates (S2)

    public IReadOnlyList<TemplateRow> ListTemplates() => SqliteStore.Guard("templates read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.id, t.name, t.built_in, t.based_on, t.created_utc,
                   (SELECT MAX(version) FROM template_versions v WHERE v.template_id = t.id),
                   (SELECT COUNT(*) FROM template_drafts d WHERE d.template_id = t.id),
                   t.builtin_version, t.builtin_base, t.builtin_pending
            FROM templates t ORDER BY t.built_in DESC, t.created_utc, t.name;
            """;
        using var reader = command.ExecuteReader();
        var result = new List<TemplateRow>();
        while (reader.Read()) result.Add(ReadTemplate(reader));
        return result;
    });

    public TemplateRow? GetTemplate(string id) => ListTemplates().FirstOrDefault(t => t.Id == id);

    static TemplateRow ReadTemplate(SqliteDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetInt64(2) != 0, reader.IsDBNull(3) ? null : reader.GetString(3),
        DateTimeOffset.Parse(reader.GetString(4), System.Globalization.CultureInfo.InvariantCulture),
        reader.IsDBNull(5) ? null : reader.GetInt32(5), reader.GetInt64(6) > 0,
        reader.IsDBNull(7) ? null : reader.GetInt32(7), reader.IsDBNull(8) ? null : reader.GetInt32(8), reader.IsDBNull(9) ? null : reader.GetInt32(9));

    /// <summary>A template and, when given, its first version, in one transaction.</summary>
    public void InsertTemplate(TemplateRow row, int? version, IReadOnlyList<CategoryDto>? content, DateTimeOffset utc) => SqliteStore.Guard("template create", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "INSERT INTO templates (id, name, built_in, based_on, created_utc, builtin_version, builtin_base) VALUES ($id, $name, $b, $based, $c, $bv, $bb);",
            ("$id", row.Id), ("$name", row.Name), ("$b", row.BuiltIn ? 1 : 0), ("$based", row.BasedOn), ("$c", row.CreatedUtc.ToString("O")),
            ("$bv", row.BuiltInVersion), ("$bb", row.BuiltInBase));
        if (version is int v && content is not null) InsertVersion(connection, transaction, row.Id, v, content, utc);
        transaction.Commit();
    });

    /// <summary>A built-in template's state against this Clipper's version of it (D72).</summary>
    public void SetBuiltInState(string id, int? builtInVersion, int? builtInBase, int? pending) => SqliteStore.Guard("built-in template state write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "UPDATE templates SET builtin_version = $v, builtin_base = $b, builtin_pending = $p WHERE id = $id;",
            ("$id", id), ("$v", builtInVersion), ("$b", builtInBase), ("$p", pending));
    });

    public void RenameTemplate(string id, string name) => SqliteStore.Guard("template rename", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "UPDATE templates SET name = $name WHERE id = $id;", ("$id", id), ("$name", name));
    });

    public void DeleteTemplate(string id) => SqliteStore.Guard("template delete", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "DELETE FROM templates WHERE id = $id;", ("$id", id));
    });

    public (int Version, IReadOnlyList<CategoryDto> Categories)? LatestVersion(string id) => SqliteStore.Guard("template version read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT version, content FROM template_versions WHERE template_id = $id ORDER BY version DESC LIMIT 1;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return ((int, IReadOnlyList<CategoryDto>)?)null;
        return (reader.GetInt32(0), ContentJson.Read(reader.GetString(1)));
    });

    /// <summary>Publishes this Clipper's version of a built-in template (D72): the version, the
    /// built-in state and, when asked, the draft's removal in one transaction, so a crash never
    /// leaves the version without its state (review of D72–D74, finding 5).</summary>
    public void PublishBuiltIn(string id, int version, IReadOnlyList<CategoryDto> content, DateTimeOffset utc, int builtInVersion, bool dropDraft) =>
        SqliteStore.Guard("built-in template publish", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var transaction = connection.BeginTransaction();
        InsertVersion(connection, transaction, id, version, content, utc);
        Execute(connection, transaction, "UPDATE templates SET builtin_version = $v, builtin_base = $b, builtin_pending = NULL WHERE id = $id;",
            ("$id", id), ("$v", builtInVersion), ("$b", version));
        if (dropDraft) Execute(connection, transaction, "DELETE FROM template_drafts WHERE template_id = $id;", ("$id", id));
        transaction.Commit();
    });

    /// <summary>Publishes a draft: the new version and the draft's removal in one transaction.</summary>
    public void Publish(string id, int version, IReadOnlyList<CategoryDto> content, DateTimeOffset utc) => SqliteStore.Guard("template publish", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var transaction = connection.BeginTransaction();
        InsertVersion(connection, transaction, id, version, content, utc);
        Execute(connection, transaction, "DELETE FROM template_drafts WHERE template_id = $id;", ("$id", id));
        transaction.Commit();
    });

    public TemplateDraft? GetDraft(string id) => SqliteStore.Guard("template draft read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT base_version, content FROM template_drafts WHERE template_id = $id;";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? new TemplateDraft(reader.IsDBNull(0) ? null : reader.GetInt32(0), ContentJson.Read(reader.GetString(1))) : null;
    });

    public void SaveDraft(string id, int? baseVersion, IReadOnlyList<CategoryDto> content, DateTimeOffset utc) => SqliteStore.Guard("template draft write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, """
            INSERT INTO template_drafts (template_id, base_version, content, updated_utc) VALUES ($id, $b, $c, $u)
            ON CONFLICT(template_id) DO UPDATE SET base_version = excluded.base_version, content = excluded.content, updated_utc = excluded.updated_utc;
            """, ("$id", id), ("$b", baseVersion), ("$c", ContentJson.Write(content)), ("$u", utc.ToString("O")));
    });

    public void DeleteDraft(string id) => SqliteStore.Guard("template draft delete", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "DELETE FROM template_drafts WHERE template_id = $id;", ("$id", id));
    });

    static void InsertVersion(SqliteConnection connection, SqliteTransaction transaction, string id, int version, IReadOnlyList<CategoryDto> content, DateTimeOffset utc) =>
        Execute(connection, transaction, "INSERT INTO template_versions (template_id, version, content, published_utc) VALUES ($id, $v, $c, $u);",
            ("$id", id), ("$v", version), ("$c", ContentJson.Write(content)), ("$u", utc.ToString("O")));

    static void Execute(SqliteConnection connection, SqliteTransaction? transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    internal SqliteConnection OpenForTests() => SqliteStore.Open(DatabasePath);
}

/// <summary>A category template (D12): built in (edited, not renamed or deleted, D72) or the
/// user's own.</summary>
internal sealed record TemplateRow(string Id, string Name, bool BuiltIn, string? BasedOn, DateTimeOffset CreatedUtc, int? LatestVersion = null, bool HasDraft = false,
    int? BuiltInVersion = null, int? BuiltInBase = null, int? BuiltInPending = null);

internal sealed record TemplateDraft(int? BaseVersion, IReadOnlyList<CategoryDto> Categories);

/// <summary>An LLM file the user imported (D66), identified by its content hash.</summary>
internal sealed record ImportedLlm(string Id, string Name, string FileName, long SizeBytes, string Sha256, DateTimeOffset AddedUtc);
