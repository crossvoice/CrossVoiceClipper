using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>The parts of a project its copy takes (M5, D253). The voices need the sources and the clips need the other three.</summary>
internal sealed record DuplicateParts(bool Sources, bool Settings, bool Voices, bool Clips);

/// <summary>A project's database copied into another folder with SQLite's own backup, a few megabytes at a time: between two steps the
/// original is free to read and write (a plain file copy would also drop this process's other locks on it on Linux). What another
/// connection writes meanwhile makes SQLite start over by itself. <see cref="Finish"/>, inside the Engine's lock, copies what is left and
/// so gives the database of that moment. The copy is not durable until <see cref="ProjectStore.KeepParts"/> writes it.</summary>
internal sealed class DatabaseCopy : IDisposable
{
    const int StepPages = 2048;

    readonly SqliteConnection _source, _target;
    sqlite3_backup? _backup;
    int _remaining = int.MaxValue;

    public DatabaseCopy(string projectFolder, string targetFolder)
    {
        _source = SqliteStore.Open(ProjectStore.DatabasePath(projectFolder), create: false);
        try
        {
            _target = SqliteStore.Open(ProjectStore.DatabasePath(targetFolder));
            SqliteStore.Execute(_target, "PRAGMA synchronous = OFF;");
        }
        catch
        {
            _target?.Dispose();
            _source.Dispose();
            throw;
        }
    }

    /// <summary>How many times it started over.</summary>
    public int Restarts { get; private set; }
    public double Fraction { get; private set; }

    /// <summary>Copies some more; false when only the end is left, which <see cref="Finish"/> copies.</summary>
    public bool Step() => SqliteStore.Guard("project copy", () =>
    {
        // The first step only counts the pages: one that copied them all would leave nothing that tells whether they changed since.
        var rc = Copy(_backup is null ? 1 : StepPages);
        if (rc is raw.SQLITE_BUSY or raw.SQLITE_LOCKED)
        {
            Restarts++;
            return true;
        }
        var (before, total) = (_remaining, raw.sqlite3_backup_pagecount(_backup));
        _remaining = raw.sqlite3_backup_remaining(_backup);
        if (_remaining > before) Restarts++;
        Fraction = total == 0 ? 0 : 1 - (double)_remaining / total;
        if (rc != raw.SQLITE_DONE) return _remaining > StepPages;
        // It shrank meanwhile and was copied whole: once more from the beginning, since nothing tells whether it changes after this.
        End();
        return false;
    });

    /// <summary>The rest, or everything again when the original changed since the last step. Called inside the Engine's lock.</summary>
    public void Finish() => SqliteStore.Guard("project copy", () =>
    {
        if (Copy(-1) is var rc && rc != raw.SQLITE_DONE) SqliteException.ThrowExceptionForRC(rc, _target.Handle);
        End();
    });

    int Copy(int pages)
    {
        _backup ??= raw.sqlite3_backup_init(_target.Handle, "main", _source.Handle, "main");
        if (_backup is null || _backup.IsInvalid) SqliteException.ThrowExceptionForRC(raw.sqlite3_errcode(_target.Handle), _target.Handle);
        var rc = raw.sqlite3_backup_step(_backup, pages);
        if (rc is not (raw.SQLITE_OK or raw.SQLITE_DONE or raw.SQLITE_BUSY or raw.SQLITE_LOCKED)) SqliteException.ThrowExceptionForRC(rc, _target.Handle);
        return rc;
    }

    void End()
    {
        _backup?.Dispose();
        _backup = null;
    }

    public void Dispose()
    {
        End();
        _target.Dispose();
        _source.Dispose();
    }
}

internal static partial class ProjectStore
{
    /// <summary>Turns a copied database into a project of its own: its identity, its name and only the parts chosen, in one transaction.
    /// The exports and their numbers never go. Files, phrases, characters and clips keep their ids: they name content (a phrase's comes
    /// from its audio), never a folder.</summary>
    public static void KeepParts(string projectFolder, ProjectRecord record, DuplicateParts parts, Func<string, bool> keepSetting) =>
        Write(projectFolder, "project copy", (connection, transaction) =>
        {
            void Clear(params string[] tables)
            {
                foreach (var table in tables) Run(connection, transaction, $"DELETE FROM {table};");
            }
            Run(connection, transaction, "UPDATE project SET id = $id, name = $name, created_utc = $created, opened_utc = NULL;",
                ("$id", record.Id.ToString("D")), ("$name", record.Name), ("$created", record.CreatedUtc.ToString("O", CultureInfo.InvariantCulture)));
            Clear("export_files", "export_numbers", "exports");
            // The clips go before the characters, which would otherwise be taken off each clip one by one.
            if (!parts.Clips) Clear("clip_edits", "clips", "composed_clips", "extractions", "extraction_memo", "deleted_clips");
            if (!parts.Voices)
            {
                Clear("phrase_labels", "source_answers", "voices");
                Run(connection, transaction, "DELETE FROM item_flags WHERE flag = $flag;", ("$flag", ItemFlags.SingleVoiceDeclined));
            }
            if (!parts.Settings)
            {
                Clear("category_switches", "project_template");
                if (record.Template is { } template) WriteTemplate(connection, transaction, template, record.CreatedUtc);
            }
            foreach (var key in QueryIn(connection, transaction, "SELECT key FROM project_settings;", r => r.GetString(0)).Where(k => !keepSetting(k)))
                Run(connection, transaction, "DELETE FROM project_settings WHERE key = $key;", ("$key", key));
            // A file the original was copying or downloading starts from the beginning in the copy.
            Run(connection, transaction, "UPDATE source_items SET state = $waiting WHERE state IN ($downloading, $copying);",
                ("$waiting", nameof(SourceItemState.Waiting)), ("$downloading", nameof(SourceItemState.Downloading)), ("$copying", nameof(SourceItemState.Copying)));
        });
}
