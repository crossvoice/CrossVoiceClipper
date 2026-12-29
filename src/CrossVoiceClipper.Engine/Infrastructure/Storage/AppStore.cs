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
    /// <summary>D251: one loudness for the clips when they are played and exported, on by default.</summary>
    public const string KeyLevelVolume = "level_volume";
    public const string KeyEvenTone = "even_tone";
    public const string KeyRemoveEcho = "remove_echo";
    /// <summary>N2: automatic composition after extraction (D212), off by default; and the composer's first-use notice, once seen.</summary>
    public const string KeyComposition = "composition";
    public const string KeyComposerNotice = "composer_notice_seen";
    public const string KeyCompositionPerCategory = "composition_per_category";
    public const string KeyVoiceMinSimilarity = "voice_min_similarity";
    public const string KeyVoiceMargin = "voice_margin";
    public const string KeyClipMaxSeconds = "clip_max_seconds";
    /// <summary>«2» once the voice strictness values follow the scale of D88.</summary>
    public const string KeyVoiceScale = "voice_scale";
    /// <summary>The graphics card chosen on a PC with more than one compatible card (S4), by its UUID.</summary>
    public const string KeyGpu = "gpu_uuid";
    /// <summary>M1 (D259): the language model's extra memory in MiB; none saved means <see cref="LlmExtraMemory.DefaultMib"/>.</summary>
    public const string KeyLlmExtraMemory = "llm_extra_memory_mib";
    /// <summary>D283: the assistant's requests to the internet for a search; none saved means <see cref="LlmWebRequests.Default"/>, 0 no limit.</summary>
    public const string KeyWebRequests = "assistant_web_requests";
    public const string KeyLastTemplate = "last_template";
    /// <summary>When yt-dlp's update was last tried (D77), as a round-trip UTC time.</summary>
    public const string KeyLinkToolChecked = "link_tool_checked_utc";
    /// <summary>The export folder (D117); unset until the user chooses one or the first export runs.</summary>
    public const string KeyExportFolder = "export_folder";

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
        // S3, D83: templates have no versions or drafts. Each keeps its current categories, which
        // projects follow at once: a draft's content, otherwise the latest version's. A built-in
        // template the user changed (a draft, or a version Clipper did not publish) is marked edited,
        // so a later Clipper still asks before replacing it (D72).
        new(5, """
               CREATE TABLE templates_live (id TEXT PRIMARY KEY, name TEXT NOT NULL, built_in INTEGER NOT NULL,
                   based_on TEXT NULL, created_utc TEXT NOT NULL, content TEXT NOT NULL, updated_utc TEXT NOT NULL,
                   builtin_version INTEGER NULL, builtin_edited INTEGER NOT NULL DEFAULT 0, builtin_pending INTEGER NULL);
               INSERT INTO templates_live (id, name, built_in, based_on, created_utc, content, updated_utc,
                   builtin_version, builtin_edited, builtin_pending)
               SELECT t.id, t.name, t.built_in, t.based_on, t.created_utc,
                   COALESCE(d.content, v.content, '[]'), COALESCE(d.updated_utc, v.published_utc, t.created_utc),
                   t.builtin_version,
                   CASE WHEN t.built_in = 1 AND (d.template_id IS NOT NULL OR v.version <> COALESCE(t.builtin_base, v.version))
                        THEN 1 ELSE 0 END,
                   t.builtin_pending
               FROM templates t
               LEFT JOIN template_drafts d ON d.template_id = t.id
               LEFT JOIN template_versions v ON v.template_id = t.id
                   AND v.version = (SELECT MAX(x.version) FROM template_versions x WHERE x.template_id = t.id);
               DROP TABLE template_drafts;
               DROP TABLE template_versions;
               DROP TABLE templates;
               ALTER TABLE templates_live RENAME TO templates;
               """),
        // S5 (D104): the English translation of a category text the user wrote, by the hash of its text.
        new(6, "CREATE TABLE category_translations (hash TEXT PRIMARY KEY, content TEXT NOT NULL, translated_utc TEXT NOT NULL);"),
        // S8: export profiles (D17, D29). Built-in ones are written by the Engine at start; bitrate is null for lossless formats.
        new(7, """
               CREATE TABLE export_profiles (id TEXT PRIMARY KEY, name TEXT NOT NULL, built_in INTEGER NOT NULL, target TEXT NOT NULL,
                   format TEXT NOT NULL, bitrate INTEGER NULL, sample_rate INTEGER NOT NULL, position INTEGER NOT NULL,
                   created_utc TEXT NOT NULL, last_used_utc TEXT NULL);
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

    public void Delete(string key) => SqliteStore.Guard("settings delete", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM settings WHERE key = $k;";
        command.Parameters.AddWithValue("$k", key);
        command.ExecuteNonQuery();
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

    // ------------------------------------------------------------------ templates (S2, D83)

    public IReadOnlyList<TemplateRow> ListTemplates() => SqliteStore.Guard("templates read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, built_in, based_on, created_utc, content, builtin_version, builtin_edited, builtin_pending
            FROM templates ORDER BY built_in DESC, created_utc, name;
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
        ContentJson.Read(reader.GetString(5)),
        reader.IsDBNull(6) ? null : reader.GetInt32(6), reader.GetInt64(7) != 0, reader.IsDBNull(8) ? null : reader.GetInt32(8));

    public void InsertTemplate(TemplateRow row, DateTimeOffset utc) => SqliteStore.Guard("template create", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, """
            INSERT INTO templates (id, name, built_in, based_on, created_utc, content, updated_utc, builtin_version, builtin_edited)
            VALUES ($id, $name, $b, $based, $c, $content, $u, $bv, $be);
            """,
            ("$id", row.Id), ("$name", row.Name), ("$b", row.BuiltIn ? 1 : 0), ("$based", row.BasedOn), ("$c", row.CreatedUtc.ToString("O")),
            ("$content", ContentJson.Write(row.Categories)), ("$u", utc.ToString("O")), ("$bv", row.BuiltInVersion), ("$be", row.BuiltInEdited ? 1 : 0));
    });

    /// <summary>The template's categories after an edit; <paramref name="builtInEdited"/> also
    /// records whether a built-in template now differs from Clipper's (D72).</summary>
    public void SaveContent(string id, IReadOnlyList<CategoryDto> content, bool builtInEdited, DateTimeOffset utc) => SqliteStore.Guard("template write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "UPDATE templates SET content = $c, updated_utc = $u, builtin_edited = $e WHERE id = $id;",
            ("$id", id), ("$c", ContentJson.Write(content)), ("$u", utc.ToString("O")), ("$e", builtInEdited ? 1 : 0));
    });

    /// <summary>This Clipper's version of a built-in template (D72): its categories and state in
    /// one statement, so a crash never leaves one without the other.</summary>
    public void ApplyBuiltIn(string id, IReadOnlyList<CategoryDto> content, int builtInVersion, DateTimeOffset utc) => SqliteStore.Guard("built-in template write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, """
            UPDATE templates SET content = $c, updated_utc = $u, builtin_version = $v, builtin_edited = 0, builtin_pending = NULL
            WHERE id = $id;
            """, ("$id", id), ("$c", ContentJson.Write(content)), ("$u", utc.ToString("O")), ("$v", builtInVersion));
    });

    /// <summary>A built-in template's state against this Clipper's version of it (D72): the version
    /// last applied or kept, and a newer one waiting for the user's choice.</summary>
    public void SetBuiltInState(string id, int? builtInVersion, int? pending) => SqliteStore.Guard("built-in template state write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "UPDATE templates SET builtin_version = $v, builtin_pending = $p WHERE id = $id;",
            ("$id", id), ("$v", builtInVersion), ("$p", pending));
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

    static void Execute(SqliteConnection connection, SqliteTransaction? transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    internal SqliteConnection OpenForTests() => SqliteStore.Open(DatabasePath);

    // ------------------------------------------------------------------ export profiles (S8)

    public IReadOnlyList<ExportProfileRow> ListExportProfiles() => SqliteStore.Guard("export profiles read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, built_in, target, format, bitrate, sample_rate, position, created_utc, last_used_utc FROM export_profiles ORDER BY built_in DESC, position, created_utc;";
        using var reader = command.ExecuteReader();
        var result = new List<ExportProfileRow>();
        while (reader.Read())
            result.Add(new ExportProfileRow(reader.GetString(0), reader.GetString(1), reader.GetInt64(2) != 0,
                Enum.Parse<ExportTarget>(reader.GetString(3)), reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetInt32(5),
                reader.GetInt32(6), reader.GetInt32(7), DateTimeOffset.Parse(reader.GetString(8), System.Globalization.CultureInfo.InvariantCulture),
                reader.IsDBNull(9) ? null : DateTimeOffset.Parse(reader.GetString(9), System.Globalization.CultureInfo.InvariantCulture)));
        return result;
    });

    /// <summary>Creates or replaces a profile; its last use is kept.</summary>
    public void SaveExportProfile(ExportProfileRow row) => SqliteStore.Guard("export profile write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, """
            INSERT INTO export_profiles (id, name, built_in, target, format, bitrate, sample_rate, position, created_utc, last_used_utc)
            VALUES ($id, $name, $b, $target, $format, $bitrate, $rate, $position, $created, $used)
            ON CONFLICT(id) DO UPDATE SET name = excluded.name, built_in = excluded.built_in, target = excluded.target,
                format = excluded.format, bitrate = excluded.bitrate, sample_rate = excluded.sample_rate, position = excluded.position;
            """,
            ("$id", row.Id), ("$name", row.Name), ("$b", row.BuiltIn ? 1 : 0), ("$target", row.Target.ToString()), ("$format", row.Format),
            ("$bitrate", row.BitrateKbps), ("$rate", row.SampleRate), ("$position", row.Position), ("$created", row.CreatedUtc.ToString("O")),
            ("$used", row.LastUsedUtc?.ToString("O")));
    });

    public void SetExportProfileUsed(string id, DateTimeOffset utc) => SqliteStore.Guard("export profile write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "UPDATE export_profiles SET last_used_utc = $u WHERE id = $id;", ("$id", id), ("$u", utc.ToString("O")));
    });

    public void DeleteExportProfile(string id) => SqliteStore.Guard("export profile delete", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        Execute(connection, null, "DELETE FROM export_profiles WHERE id = $id;", ("$id", id));
    });

    /// <summary>S5 (D104): a category text's English translation, kept until its text changes.</summary>
    public CategoryTextDto? GetCategoryTranslation(string hash) => SqliteStore.Guard("category translation read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT content FROM category_translations WHERE hash = $h;";
        command.Parameters.AddWithValue("$h", hash);
        return command.ExecuteScalar() is string json ? System.Text.Json.JsonSerializer.Deserialize<CategoryTextDto>(json) : null;
    });

    public void SetCategoryTranslation(string hash, CategoryTextDto text) => SqliteStore.Guard("category translation write", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO category_translations (hash, content, translated_utc) VALUES ($h, $c, $u)
            ON CONFLICT(hash) DO UPDATE SET content = excluded.content, translated_utc = excluded.translated_utc;
            """;
        command.Parameters.AddWithValue("$h", hash);
        command.Parameters.AddWithValue("$c", System.Text.Json.JsonSerializer.Serialize(text));
        command.Parameters.AddWithValue("$u", DateTimeOffset.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
        command.ExecuteNonQuery();
    });
}

/// <summary>A category template (D12, D83) with its current categories: built in (edited, not
/// renamed or deleted, D72) or the user's own. <see cref="BuiltInVersion"/> is the Clipper version of
/// a built-in template last applied or kept, <see cref="BuiltInEdited"/> whether the user changed it
/// since, and <see cref="BuiltInPending"/> a newer Clipper version waiting for the user's choice.</summary>
internal sealed record TemplateRow(string Id, string Name, bool BuiltIn, string? BasedOn, DateTimeOffset CreatedUtc,
    IReadOnlyList<CategoryDto> Categories, int? BuiltInVersion = null, bool BuiltInEdited = false, int? BuiltInPending = null);

/// <summary>An export profile (D17, D29) as stored.</summary>
internal sealed record ExportProfileRow(string Id, string Name, bool BuiltIn, ExportTarget Target, string Format, int? BitrateKbps, int SampleRate,
    int Position, DateTimeOffset CreatedUtc, DateTimeOffset? LastUsedUtc);

/// <summary>An LLM file the user imported (D66), identified by its content hash.</summary>
internal sealed record ImportedLlm(string Id, string Name, string FileName, long SizeBytes, string Sha256, DateTimeOffset AddedUtc);
