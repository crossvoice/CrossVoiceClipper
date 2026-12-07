using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>An exported clip in one destination folder (S8, D118): its number in its character and category, the file
/// written, the master and encoding it came from, and the written file's hash, so a later export knows what Clipper
/// wrote and what changed. <see cref="Entry"/> is its catalog entry as JSON (empty for a .cvo's variants).</summary>
internal sealed record ExportFileRecord(string ClipId, Guid VoiceId, string CategoryId, int Number, string File, string SourceSha256,
    string Encoding, string FileSha256, string Entry)
{
    public string Series => ExportSeries(VoiceId, CategoryId);
    public static string ExportSeries(Guid voice, string category) => voice.ToString("D") + "|" + category;
}

/// <summary>A finished export of the project (81 B's history).</summary>
internal sealed record ExportHistoryRecord(long Id, string FolderKey, string ProfileId, string ProfileName, ExportTarget Target, string? VoiceName,
    string Path, int Files, int Voicelines, DateTimeOffset Utc);

internal static partial class ProjectStore
{
    const int ExportsVersion = 8;

    public static (IReadOnlyList<ExportFileRecord> Files, IReadOnlyDictionary<string, int> Numbers) ReadExportState(string projectFolder, string folderKey) =>
        SqliteStore.Guard("export state read", () =>
        {
            using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
            if (SqliteStore.CurrentVersion(connection) < ExportsVersion)
                return ((IReadOnlyList<ExportFileRecord>)[], (IReadOnlyDictionary<string, int>)new Dictionary<string, int>());
            using var files = connection.CreateCommand();
            files.CommandText = "SELECT clip_id, voice_id, category_id, number, file, source_sha256, encoding, file_sha256, entry FROM export_files WHERE folder_key = $k;";
            files.Parameters.AddWithValue("$k", folderKey);
            var list = new List<ExportFileRecord>();
            using (var reader = files.ExecuteReader())
                while (reader.Read())
                    list.Add(new ExportFileRecord(reader.GetString(0), Guid.Parse(reader.GetString(1)), reader.GetString(2), reader.GetInt32(3),
                        reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8)));
            using var numbers = connection.CreateCommand();
            numbers.CommandText = "SELECT series, last FROM export_numbers WHERE folder_key = $k;";
            numbers.Parameters.AddWithValue("$k", folderKey);
            var last = new Dictionary<string, int>();
            using (var reader = numbers.ExecuteReader())
                while (reader.Read()) last[reader.GetString(0)] = reader.GetInt32(1);
            return ((IReadOnlyList<ExportFileRecord>)list, (IReadOnlyDictionary<string, int>)last);
        });

    /// <summary>Records a finished export in one transaction: the folder's files and numbers as they are now, and a row of
    /// history.</summary>
    public static void SaveExport(string projectFolder, string folderKey, IReadOnlyList<ExportFileRecord> files, IReadOnlyDictionary<string, int> numbers,
        ExportHistoryRecord history) => Write(projectFolder, "export write", (connection, transaction) =>
    {
        Run(connection, transaction, "DELETE FROM export_files WHERE folder_key = $k;", ("$k", folderKey));
        foreach (var f in files)
            Run(connection, transaction, """
                INSERT INTO export_files (folder_key, clip_id, voice_id, category_id, number, file, source_sha256, encoding, file_sha256, entry)
                VALUES ($k, $clip, $voice, $category, $number, $file, $source, $encoding, $sha, $entry);
                """, ("$k", folderKey), ("$clip", f.ClipId), ("$voice", f.VoiceId.ToString("D")), ("$category", f.CategoryId), ("$number", f.Number),
                ("$file", f.File), ("$source", f.SourceSha256), ("$encoding", f.Encoding), ("$sha", f.FileSha256), ("$entry", f.Entry));
        foreach (var (series, last) in numbers)
            Run(connection, transaction, """
                INSERT INTO export_numbers (folder_key, series, last) VALUES ($k, $s, $l)
                ON CONFLICT(folder_key, series) DO UPDATE SET last = excluded.last;
                """, ("$k", folderKey), ("$s", series), ("$l", last));
        Run(connection, transaction, """
            INSERT INTO exports (folder_key, profile_id, profile_name, target, voice_name, path, files, voicelines, utc)
            VALUES ($k, $profile, $name, $target, $voice, $path, $files, $voicelines, $utc);
            """, ("$k", folderKey), ("$profile", history.ProfileId), ("$name", history.ProfileName), ("$target", history.Target.ToString()),
            ("$voice", history.VoiceName), ("$path", history.Path), ("$files", history.Files), ("$voicelines", history.Voicelines),
            ("$utc", history.Utc.ToString("O", CultureInfo.InvariantCulture)));
        // S9 retention: only the latest exports are kept, the ones the Exportación tab reads.
        Run(connection, transaction, "DELETE FROM exports WHERE id NOT IN (SELECT id FROM exports ORDER BY id DESC LIMIT $n);", ("$n", ExportHistoryKept));
    });

    /// <summary>S9: how many finished exports a project keeps.</summary>
    public const int ExportHistoryKept = 20;

    /// <summary>The project's finished exports, newest first.</summary>
    public static IReadOnlyList<ExportHistoryRecord> ReadExportHistory(string projectFolder, int limit = 20) => SqliteStore.Guard("export history read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < ExportsVersion) return (IReadOnlyList<ExportHistoryRecord>)[];
        return Query(connection, $"SELECT id, folder_key, profile_id, profile_name, target, voice_name, path, files, voicelines, utc FROM exports ORDER BY id DESC LIMIT {limit};",
            r => new ExportHistoryRecord(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), Enum.Parse<ExportTarget>(r.GetString(4)),
                NullableString(r, 5), r.GetString(6), r.GetInt32(7), r.GetInt32(8), Utc(r.GetString(9))));
    });
}
