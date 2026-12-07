using System.Globalization;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>S9: what the language model answered for a file whose extraction is not stored yet, by the units' content
/// (<see cref="Units"/>, JSON), under the model and categories it was asked with (<see cref="Key"/>), and the file's
/// «Modelo local» box (<see cref="Console"/>, JSON).</summary>
internal sealed record ExtractionMemoRecord(Guid ItemId, string Key, string Units, string Console);

internal static partial class ProjectStore
{
    const int MemoVersion = 9;

    /// <summary>The stored answers of a file, or null (also for a project from before S9, which a read does not migrate).</summary>
    public static ExtractionMemoRecord? ReadMemo(string projectFolder, Guid itemId) => SqliteStore.Guard("extraction memo read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < MemoVersion) return null;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT memo_key, units, console FROM extraction_memo WHERE item_id = $id;";
        command.Parameters.AddWithValue("$id", Id(itemId));
        using var reader = command.ExecuteReader();
        return reader.Read() ? new ExtractionMemoRecord(itemId, reader.GetString(0), reader.GetString(1), reader.GetString(2)) : null;
    });

    /// <summary>Stores a file's answers and box, replacing what was there; nothing when the file is gone.</summary>
    public static void WriteMemo(string projectFolder, ExtractionMemoRecord memo, DateTimeOffset utc) => Write(projectFolder, "extraction memo write", (connection, transaction) =>
    {
        if (!Exists(connection, transaction, "SELECT 1 FROM source_items WHERE id = $id;", Id(memo.ItemId))) return;
        Run(connection, transaction, """
            INSERT INTO extraction_memo (item_id, memo_key, units, console, updated_utc) VALUES ($id, $key, $units, $console, $utc)
            ON CONFLICT(item_id) DO UPDATE SET memo_key = excluded.memo_key, units = excluded.units, console = excluded.console,
                updated_utc = excluded.updated_utc;
            """, ("$id", Id(memo.ItemId)), ("$key", memo.Key), ("$units", memo.Units), ("$console", memo.Console),
            ("$utc", utc.ToString("O", CultureInfo.InvariantCulture)));
    });

    static void DeleteMemoIn(Microsoft.Data.Sqlite.SqliteConnection connection, Microsoft.Data.Sqlite.SqliteTransaction transaction, Guid? itemId)
    {
        if (itemId is { } id) Run(connection, transaction, "DELETE FROM extraction_memo WHERE item_id = $id;", ("$id", Id(id)));
        else Run(connection, transaction, "DELETE FROM extraction_memo;");
    }
}
