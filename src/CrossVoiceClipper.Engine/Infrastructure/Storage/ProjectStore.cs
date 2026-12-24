using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

internal sealed record ProjectRecord(Guid Id, string Name, DateTimeOffset CreatedUtc, DateTimeOffset? OpenedUtc, ProjectTemplateLink? Template = null);

/// <summary>The template a project uses (D83) and its switches (D36). The project follows the
/// template as it is now; <see cref="TemplateName"/> is kept to name a template that was deleted.
/// A category without a stored switch is on.</summary>
internal sealed record ProjectTemplateLink(string TemplateId, string TemplateName, IReadOnlyDictionary<string, bool> Switches);

/// <summary>Project-scope storage (Technical Architecture §2.4): one database inside each
/// project's subfolder of the library. A subfolder is a project when it holds this file.
/// Every SQLite failure surfaces as a typed storage error.</summary>
internal static partial class ProjectStore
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
        // Version 4 drops the copy (D83).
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
        // S3: sources and their files (D25, D76–D78). Paths of audio copies are relative to the
        // project folder; the origin is provenance only. A file's identity is the hash of its
        // decoded audio, so the same audio is never added twice.
        new(3, """
               CREATE TABLE sources (
                   id TEXT PRIMARY KEY,
                   kind TEXT NOT NULL,
                   name TEXT NOT NULL,
                   origin TEXT NOT NULL,
                   added_utc TEXT NOT NULL,
                   position INTEGER NOT NULL,
                   manual_language TEXT NULL,
                   range_start_ms INTEGER NULL,
                   range_end_ms INTEGER NULL
               );
               CREATE TABLE source_items (
                   id TEXT PRIMARY KEY,
                   source_id TEXT NOT NULL REFERENCES sources(id) ON DELETE CASCADE,
                   name TEXT NOT NULL,
                   relative_path TEXT NULL,
                   position INTEGER NOT NULL,
                   added_utc TEXT NOT NULL,
                   added_by_watch INTEGER NOT NULL DEFAULT 0,
                   original_size INTEGER NULL,
                   original_sha256 TEXT NULL,
                   audio_sha256 TEXT NULL,
                   audio_file TEXT NULL,
                   duration_ms INTEGER NULL,
                   audio_bytes INTEGER NULL,
                   state TEXT NOT NULL,
                   error_code TEXT NULL,
                   error_args TEXT NULL,
                   detected_language TEXT NULL,
                   language_doubtful INTEGER NOT NULL DEFAULT 0,
                   language_agreeing INTEGER NOT NULL DEFAULT 0,
                   language_counted INTEGER NOT NULL DEFAULT 0,
                   manual_language TEXT NULL
               );
               CREATE UNIQUE INDEX source_items_audio ON source_items(audio_sha256) WHERE audio_sha256 IS NOT NULL;
               CREATE INDEX source_items_original ON source_items(original_sha256);
               CREATE INDEX source_items_source ON source_items(source_id);
               """),
        // S3, D83: a project follows its template as it is now, so it keeps which template it uses
        // and the name it had. The copy of a template version stays, unread, in legacy_version and
        // legacy_content: a project whose template was deleted in S2 has its categories nowhere else.
        new(4, """
               CREATE TABLE project_template_link (
                   id INTEGER PRIMARY KEY CHECK (id = 1),
                   template_id TEXT NOT NULL,
                   template_name TEXT NOT NULL,
                   assigned_utc TEXT NOT NULL,
                   legacy_version INTEGER NULL,
                   legacy_content TEXT NULL
               );
               INSERT INTO project_template_link (id, template_id, template_name, assigned_utc, legacy_version, legacy_content)
                   SELECT id, template_id, template_name, assigned_utc, version, content FROM project_template;
               DROP TABLE project_template;
               ALTER TABLE project_template_link RENAME TO project_template;
               """),
        // S4: preparation and voices (D13, D15, D85–D87). A file's preparation records what it
        // depended on (its identity); its phrases carry their text, voice fingerprint, voice group and
        // sample order. Labels are what the user confirmed about a phrase, kept with their own span,
        // text and fingerprint, so a reference survives a file being prepared again. An answer is
        // «todo el audio de esta fuente es de X» (D85). Everything about a file goes with it.
        new(5, """
               CREATE TABLE preparations (
                   item_id TEXT PRIMARY KEY REFERENCES source_items(id) ON DELETE CASCADE,
                   identity TEXT NOT NULL,
                   state TEXT NOT NULL,
                   error_code TEXT NULL,
                   error_args TEXT NULL,
                   language TEXT NULL,
                   speech_ms INTEGER NOT NULL DEFAULT 0,
                   largest_share REAL NOT NULL DEFAULT 0,
                   prepared_utc TEXT NOT NULL
               );
               CREATE TABLE phrases (
                   id TEXT PRIMARY KEY,
                   item_id TEXT NOT NULL REFERENCES source_items(id) ON DELETE CASCADE,
                   start_ms INTEGER NOT NULL,
                   end_ms INTEGER NOT NULL,
                   text TEXT NOT NULL,
                   quality REAL NOT NULL,
                   embedding BLOB NULL,
                   unstable INTEGER NOT NULL DEFAULT 0,
                   voice_group INTEGER NULL,
                   sample_rank INTEGER NULL
               );
               CREATE INDEX phrases_item ON phrases(item_id);
               CREATE TABLE voices (
                   id TEXT PRIMARY KEY,
                   name TEXT NOT NULL,
                   position INTEGER NOT NULL,
                   created_utc TEXT NOT NULL,
                   min_similarity REAL NULL,
                   margin REAL NULL
               );
               CREATE UNIQUE INDEX voices_name ON voices(name COLLATE NOCASE);
               CREATE TABLE phrase_labels (
                   phrase_id TEXT PRIMARY KEY,
                   item_id TEXT NOT NULL REFERENCES source_items(id) ON DELETE CASCADE,
                   kind TEXT NOT NULL,
                   voice_id TEXT NULL REFERENCES voices(id) ON DELETE CASCADE,
                   start_ms INTEGER NOT NULL,
                   end_ms INTEGER NOT NULL,
                   text TEXT NOT NULL,
                   embedding BLOB NULL,
                   labeled_utc TEXT NOT NULL
               );
               CREATE INDEX phrase_labels_voice ON phrase_labels(voice_id);
               CREATE TABLE source_answers (
                   item_id TEXT PRIMARY KEY REFERENCES source_items(id) ON DELETE CASCADE,
                   voice_id TEXT NOT NULL REFERENCES voices(id) ON DELETE CASCADE,
                   answered_utc TEXT NOT NULL
               );
               CREATE TABLE item_flags (
                   item_id TEXT NOT NULL REFERENCES source_items(id) ON DELETE CASCADE,
                   flag TEXT NOT NULL,
                   flagged_utc TEXT NOT NULL,
                   PRIMARY KEY (item_id, flag)
               );
               """),
        // S5: extraction (D96–D106). A phrase keeps its words; a file keeps its special-sound windows, its
        // extraction (what it depended on) and its clips. Everything about a file goes with it; a clip whose
        // character is removed keeps no character.
        new(6, """
               ALTER TABLE phrases ADD COLUMN words TEXT NULL;
               CREATE TABLE sound_windows (
                   item_id TEXT PRIMARY KEY REFERENCES source_items(id) ON DELETE CASCADE,
                   window_s REAL NOT NULL,
                   hop_s REAL NOT NULL,
                   offset_ms INTEGER NOT NULL,
                   columns TEXT NOT NULL,
                   data BLOB NOT NULL
               );
               CREATE TABLE extractions (
                   item_id TEXT PRIMARY KEY REFERENCES source_items(id) ON DELETE CASCADE,
                   identity TEXT NOT NULL,
                   stage TEXT NOT NULL,
                   error_code TEXT NULL,
                   published INTEGER NOT NULL DEFAULT 0,
                   pending INTEGER NOT NULL DEFAULT 0,
                   extracted_utc TEXT NOT NULL
               );
               CREATE TABLE clips (
                   id TEXT PRIMARY KEY,
                   item_id TEXT NOT NULL REFERENCES source_items(id) ON DELETE CASCADE,
                   kind TEXT NOT NULL,
                   start_ms INTEGER NOT NULL,
                   end_ms INTEGER NOT NULL,
                   text TEXT NOT NULL,
                   translation TEXT NULL,
                   translation_language TEXT NULL,
                   voice_id TEXT NULL REFERENCES voices(id) ON DELETE SET NULL,
                   voice_proposed INTEGER NOT NULL DEFAULT 0,
                   category_id TEXT NULL,
                   sound_group TEXT NULL,
                   state TEXT NOT NULL,
                   reasons TEXT NOT NULL,
                   model TEXT NOT NULL,
                   cleaned INTEGER NOT NULL DEFAULT 0,
                   master_file TEXT NOT NULL,
                   sha256 TEXT NOT NULL,
                   phrase_ids TEXT NOT NULL,
                   created_utc TEXT NOT NULL
               );
               CREATE INDEX clips_item ON clips(item_id);
               """),
        // S7: editing in the Library (D106, D108–D112). A clip the user approved, edited or rejected is reviewed;
        // a speech clip remembers its category's text at classification, so a changed category marks it (D70, D83);
        // every stored decision keeps the rows it replaced, so it can be undone (D112 point 10).
        new(7, """
               ALTER TABLE clips ADD COLUMN reviewed INTEGER NOT NULL DEFAULT 0;
               ALTER TABLE clips ADD COLUMN category_hash TEXT NULL;
               CREATE TABLE clip_edits (
                   id INTEGER PRIMARY KEY AUTOINCREMENT,
                   item_id TEXT NOT NULL REFERENCES source_items(id) ON DELETE CASCADE,
                   kind TEXT NOT NULL,
                   before TEXT NOT NULL,
                   after TEXT NOT NULL,
                   created_utc TEXT NOT NULL
               );
               CREATE INDEX clip_edits_item ON clip_edits(item_id);
               """),
        // S8: exports (D118). Per destination folder (its normalized path), each exported clip's number, file and what it
        // was written from with its catalog entry, the last number of each character and category, and the project's finished exports.
        new(8, """
               CREATE TABLE export_files (
                   folder_key TEXT NOT NULL,
                   clip_id TEXT NOT NULL,
                   voice_id TEXT NOT NULL,
                   category_id TEXT NOT NULL,
                   number INTEGER NOT NULL,
                   file TEXT NOT NULL,
                   source_sha256 TEXT NOT NULL,
                   encoding TEXT NOT NULL,
                   file_sha256 TEXT NOT NULL,
                   entry TEXT NOT NULL,
                   PRIMARY KEY (folder_key, clip_id)
               );
               CREATE TABLE export_numbers (folder_key TEXT NOT NULL, series TEXT NOT NULL, last INTEGER NOT NULL, PRIMARY KEY (folder_key, series));
               CREATE TABLE exports (
                   id INTEGER PRIMARY KEY AUTOINCREMENT,
                   folder_key TEXT NOT NULL,
                   profile_id TEXT NOT NULL,
                   profile_name TEXT NOT NULL,
                   target TEXT NOT NULL,
                   voice_name TEXT NULL,
                   path TEXT NOT NULL,
                   files INTEGER NOT NULL,
                   voicelines INTEGER NOT NULL,
                   utc TEXT NOT NULL
               );
               """),
        // S9: what the language model answered for a file not stored yet and its «Modelo local» box, kept across a
        // restart (§15); the audio track a source chose and the one each file used (D129).
        new(9, """
               CREATE TABLE extraction_memo (
                   item_id TEXT PRIMARY KEY REFERENCES source_items(id) ON DELETE CASCADE,
                   memo_key TEXT NOT NULL,
                   units TEXT NOT NULL,
                   console TEXT NOT NULL,
                   updated_utc TEXT NOT NULL
               );
               ALTER TABLE sources ADD COLUMN audio_track TEXT NULL;
               ALTER TABLE source_items ADD COLUMN audio_track TEXT NULL;
               ALTER TABLE source_items ADD COLUMN original_mtime INTEGER NULL;
               """),
        // N2: composed clips (D212), kept apart from clips: their character and category, the line and its key, how they were made,
        // their rendered master and their pieces (file, edges, words) as JSON. A piece's file can go; the clip keeps its master.
        new(10, """
               CREATE TABLE composed_clips (
                   id TEXT PRIMARY KEY,
                   voice_id TEXT NULL REFERENCES voices(id) ON DELETE SET NULL,
                   category_id TEXT NULL,
                   text TEXT NOT NULL,
                   line_key TEXT NOT NULL,
                   translation TEXT NULL,
                   translation_language TEXT NULL,
                   state TEXT NOT NULL,
                   origin TEXT NOT NULL,
                   model TEXT NOT NULL,
                   cleaned INTEGER NOT NULL DEFAULT 0,
                   master_file TEXT NOT NULL,
                   sha256 TEXT NOT NULL,
                   duration_ms INTEGER NOT NULL,
                   pieces TEXT NOT NULL,
                   reviewed INTEGER NOT NULL DEFAULT 0,
                   created_utc TEXT NOT NULL
               );
               CREATE INDEX composed_clips_voice ON composed_clips(voice_id);
               """),
        // D234: how each phrase sounds beyond its fingerprint (pitch, roughness, brightness, timbre), worked out in the
        // background from the audio copy; a label keeps its own, like its fingerprint. The partial index finds what is left.
        new(11, """
               ALTER TABLE phrases ADD COLUMN style BLOB NULL;
               ALTER TABLE phrase_labels ADD COLUMN style BLOB NULL;
               CREATE INDEX phrases_style_missing ON phrases(item_id) WHERE style IS NULL AND embedding IS NOT NULL;
               """),
        // D241: the language model's own words for a clip: why it chose the category, and why its check confirmed it or not; null for
        // clips classified before, sounds and composed lines.
        new(12, """
               ALTER TABLE clips ADD COLUMN model_reason TEXT NULL;
               ALTER TABLE clips ADD COLUMN check_reason TEXT NULL;
               """),
        // M9.5 (D302): where the clips deleted by hand were (a file and its moment, or a character and its composed line), so they do not come back.
        new(13, """
               CREATE TABLE deleted_clips (
                   id INTEGER PRIMARY KEY AUTOINCREMENT,
                   item_id TEXT NULL REFERENCES source_items(id) ON DELETE CASCADE,
                   start_ms INTEGER NULL,
                   end_ms INTEGER NULL,
                   voice_id TEXT NULL,
                   line_key TEXT NULL,
                   deleted_utc TEXT NOT NULL
               );
               CREATE INDEX deleted_clips_item ON deleted_clips(item_id);
               """),
        // D307: «Buscar donde dicen su nombre» as I set it (null: by itself, until the voice is recognized), and the names I look for as a
        // JSON list (null: the character's own).
        new(14, """
               ALTER TABLE voices ADD COLUMN named_on INTEGER NULL;
               ALTER TABLE voices ADD COLUMN named_words TEXT NULL;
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

    static ProjectTemplateLink? ReadTemplate(SqliteConnection connection)
    {
        string templateId, templateName;
        using (var command = connection.CreateCommand())
        {
            // The same columns in the version 2 and 3 table, which a read does not migrate.
            command.CommandText = "SELECT template_id, template_name FROM project_template WHERE id = 1;";
            using var reader = command.ExecuteReader();
            if (!reader.Read()) return null;
            (templateId, templateName) = (reader.GetString(0), reader.GetString(1));
        }
        var switches = new Dictionary<string, bool>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT category_id, enabled FROM category_switches;";
            using var reader = command.ExecuteReader();
            while (reader.Read()) switches[reader.GetString(0)] = reader.GetInt64(1) != 0;
        }
        return new ProjectTemplateLink(templateId, templateName, switches);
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

    /// <summary>Makes the project use another template (D82): its switches start over, so all its
    /// categories are on. One transaction; an old copy of a template version goes with the change.</summary>
    public static void SetTemplate(string projectFolder, ProjectTemplateLink template, DateTimeOffset utc) => Write(projectFolder, "project template write", (connection, transaction) =>
    {
        Run(connection, transaction, "DELETE FROM category_switches;");
        Run(connection, transaction, "DELETE FROM project_template;");
        WriteTemplate(connection, transaction, template, utc);
    });

    /// <summary>The name of the project's template, kept to name it once it is deleted (D83).</summary>
    public static void SetTemplateName(string projectFolder, string name) => Write(projectFolder, "project template write", (connection, transaction) =>
        Run(connection, transaction, "UPDATE project_template SET template_name = $n;", ("$n", name)));

    /// <summary>After a template's categories changed: the switches of categories it no longer has
    /// go, and with <paramref name="startOver"/> all of them go, so every category is on (D83). One
    /// transaction.</summary>
    public static void TidySwitches(string projectFolder, IReadOnlyCollection<string> categoryIds, bool startOver) => Write(projectFolder, "category switch write", (connection, transaction) =>
    {
        if (startOver)
        {
            Run(connection, transaction, "DELETE FROM category_switches;");
            return;
        }
        foreach (var stale in ReadSwitchIds(connection, transaction).Where(id => !categoryIds.Contains(id)))
            Run(connection, transaction, "DELETE FROM category_switches WHERE category_id = $id;", ("$id", stale));
    });

    /// <summary>Writes switches; with <paramref name="startOver"/>, the stored ones go first, in the
    /// same transaction.</summary>
    public static void SetSwitches(string projectFolder, IReadOnlyDictionary<string, bool> switches, bool startOver) => Write(projectFolder, "category switch write", (connection, transaction) =>
    {
        if (startOver) Run(connection, transaction, "DELETE FROM category_switches;");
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

    static void WriteTemplate(SqliteConnection connection, SqliteTransaction transaction, ProjectTemplateLink template, DateTimeOffset utc)
    {
        Run(connection, transaction, """
            INSERT INTO project_template (id, template_id, template_name, assigned_utc) VALUES (1, $t, $n, $u)
            ON CONFLICT(id) DO UPDATE SET template_id = excluded.template_id, template_name = excluded.template_name,
                assigned_utc = excluded.assigned_utc;
            """, ("$t", template.TemplateId), ("$n", template.TemplateName), ("$u", utc.ToString("O", CultureInfo.InvariantCulture)));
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

    /// <summary>S9 retention: SQLite never gives back the pages of deleted rows (a removed source's phrases, a whole
    /// Library extracted again), so a database whose free pages are at least <see cref="CompactFreeBytes"/> and a
    /// quarter of the file is rewritten whole. Gives the bytes freed, or null when nothing was done. Called at the
    /// project's open, when nothing else uses it.</summary>
    public static long? CompactIfWorthIt(string projectFolder) => SqliteStore.Guard("project compact", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        long Pragma(string name)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA {name};";
            return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        var pageSize = Pragma("page_size");
        var pages = Pragma("page_count");
        var free = Pragma("freelist_count");
        if (free * pageSize < CompactFreeBytes || free * 4 < pages) return (long?)null;
        SqliteStore.Execute(connection, "VACUUM;");
        return free * pageSize;
    });

    /// <summary>S9: the free space that makes a project database worth compacting.</summary>
    internal static long CompactFreeBytes { get; set; } = 16L * 1024 * 1024;

    internal static SqliteConnection OpenForTests(string projectFolder) => SqliteStore.Open(DatabasePath(projectFolder));
}
