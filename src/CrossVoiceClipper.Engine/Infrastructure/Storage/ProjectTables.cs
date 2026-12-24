using System.Diagnostics;
using System.Globalization;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>What a query found: its columns, the rows kept (at most <see cref="AssistantTables.MostRows"/>), how many there are in all, or an error said in a sentence the
/// model can act on.</summary>
internal sealed record TableRows(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<object?>> Rows, int Total, string? Error = null)
{
    public static TableRows Failed(string why) => new([], [], 0, why);
}

/// <summary>M7.3 (D275, D276): my projects as the assistant's model reads them, every table of the open project's database with the app's attached as <c>app</c>, or another
/// project's when it names it. Every connection is read-only, SQLite's own authorizer lets a statement only read (and the pragmas that describe the tables), one
/// statement goes at a time, and a query stops after <see cref="AssistantTables.QueryTime"/>. Nothing here writes.</summary>
internal sealed class ProjectTables : IDisposable
{
    readonly string _appDatabase;
    readonly IReadOnlyDictionary<string, string> _folders;
    readonly Dictionary<string, SqliteConnection> _dbs = new(StringComparer.OrdinalIgnoreCase);
    long _deadline;

    /// <summary>The open project's name, or null with none open.</summary>
    public string? Name { get; }
    /// <summary>Every project's name, as the model may name one.</summary>
    public IReadOnlyList<string> Projects { get; }

    /// <param name="open">The open project's name, or null.</param>
    /// <param name="folders">Every project's folder, by its name.</param>
    public ProjectTables(string? open, IReadOnlyDictionary<string, string> folders, string appDatabase)
    {
        (Name, _folders, _appDatabase) = (open, folders, appDatabase);
        Projects = [.. folders.Keys.Order(StringComparer.OrdinalIgnoreCase)];
    }

    SqliteConnection? Db(string? project)
    {
        var name = project ?? Name ?? "";
        if (_dbs.TryGetValue(name, out var db)) return db;
        if (name.Length > 0 && !_folders.ContainsKey(name)) return null;
        db = name.Length == 0 ? Memory() : SqliteStore.Open(ProjectStore.DatabasePath(_folders[name]), readOnly: true, create: false);
        db.CreateFunction("says", (string? text, string? words) => Says(text, words) ? 1 : 0, isDeterministic: true);
        db.CreateFunction("clock", (long ms) => Clock(ms), isDeterministic: true);
        using (var attach = db.CreateCommand())
        {
            // Opened as the project's, read-only; and nothing of any database of the connection can change while it is open, whatever the authorizer lets through.
            attach.CommandText = "ATTACH DATABASE $path AS app; PRAGMA query_only = 1;";
            attach.Parameters.AddWithValue("$path", _appDatabase);
            attach.ExecuteNonQuery();
        }
        _dbs[name] = db;
        return db;
    }

    static SqliteConnection Memory()
    {
        var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        return db;
    }

    /// <summary>One query of the model's, guarded: only reading.</summary>
    public TableRows Query(string sql, string? project, CancellationToken cancellation)
    {
        if (project is { Length: > 0 } named && !_folders.ContainsKey(named))
            return TableRows.Failed($"there is no project called '{named}'; the projects are: {string.Join(", ", Projects)}");
        var db = Db(project is { Length: > 0 } ? project : null)!;
        var result = Rows(db, sql, AssistantTables.MostRows, guarded: true, cancellation);
        if (result.Error is { } error && error.Contains("no such table", StringComparison.OrdinalIgnoreCase) && Name is null && project is not { Length: > 0 })
            return result with { Error = error + ": no project is open, so name the project whose database you want to read" };
        return result;
    }

    /// <summary>M9.6 (D303): every value of a query's first column in the open project, for a card about what it finds: its files or its clips, by their ids.</summary>
    public (IReadOnlySet<string> Ids, string? Error) Ids(string sql, CancellationToken cancellation)
    {
        if (Name is null) return (new HashSet<string>(), "no project is open");
        var rows = Rows(Db(null)!, sql, MostIds, guarded: true, cancellation);
        if (rows.Error is { } error) return (new HashSet<string>(), error);
        if (rows.Total > rows.Rows.Count) return (new HashSet<string>(), $"it finds {rows.Total} rows, too many");
        return (rows.Rows.Select(r => Convert.ToString(r[0], CultureInfo.InvariantCulture) ?? "").Where(id => id.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase), null);
    }

    const int MostIds = 100_000;

    TableRows Rows(SqliteConnection db, string sql, int most, bool guarded, CancellationToken cancellation, params (string Name, object? Value)[] values)
    {
        var handle = db.Handle!;
        _deadline = Stopwatch.GetTimestamp() + (long)(AssistantTables.QueryTime.TotalSeconds * Stopwatch.Frequency);
        raw.sqlite3_progress_handler(handle, 20_000, _ => cancellation.IsCancellationRequested || Stopwatch.GetTimestamp() > _deadline ? 1 : 0, null);
        if (guarded) raw.sqlite3_set_authorizer(handle, Allowed, null);
        try
        {
            using var command = db.CreateCommand();
            command.CommandText = sql;
            foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            using var reader = command.ExecuteReader();
            var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
            var rows = new List<IReadOnlyList<object?>>();
            var total = 0;
            while (reader.Read())
            {
                if (++total > most) continue;
                rows.Add([.. Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? null : reader.GetValue(i))]);
            }
            // A second statement after the first is never run.
            return reader.NextResult() ? TableRows.Failed("only one SELECT can be run") : new TableRows(columns, rows, total);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == raw.SQLITE_INTERRUPT)
        {
            return TableRows.Failed(cancellation.IsCancellationRequested ? "stopped" : "it took too long: ask for less");
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == raw.SQLITE_AUTH)
        {
            return TableRows.Failed("only one SELECT can be run");
        }
        catch (SqliteException ex)
        {
            // SQLite's own words (a column that does not exist, a syntax error) tell the model what to change.
            return TableRows.Failed(ex.Message.Replace("SQLite Error " + ex.SqliteErrorCode + ": ", "", StringComparison.Ordinal).Trim('\'', ' ', '.'));
        }
        catch (InvalidOperationException ex)
        {
            return TableRows.Failed(ex.Message);
        }
        finally
        {
            if (guarded) raw.sqlite3_set_authorizer(handle, (delegate_authorizer?)null, null);
            raw.sqlite3_progress_handler(handle, 0, (delegate_progress?)null, null);
        }
    }

    static readonly HashSet<string> Pragmas = ["table_info", "table_xinfo", "table_list", "index_list", "index_info", "foreign_key_list"];

    /// <summary>SQLite asks this for everything a statement would do: it may only read a table or a view, call a function, recurse, and read the pragmas that describe the tables.</summary>
    static int Allowed(object userData, int action, utf8z first, utf8z second, utf8z database, utf8z view) => action switch
    {
        raw.SQLITE_SELECT or raw.SQLITE_READ or raw.SQLITE_FUNCTION or 33 => raw.SQLITE_OK,
        raw.SQLITE_PRAGMA when Pragmas.Contains(first.utf8_to_string() ?? "") => raw.SQLITE_OK,
        _ => raw.SQLITE_DENY,
    };

    // ------------------------------------------------------------------ reading a file

    /// <summary>What is said in a file, in order, from one minute to another, as much as fits in <paramref name="chars"/>; the file whose name has <paramref name="name"/>, the shortest name first.</summary>
    public string Read(string name, double? fromMinute, double? toMinute, int chars)
    {
        if (Name is null) return "No project is open.";
        var db = Db(null)!;
        var file = Rows(db, "SELECT id, name FROM source_items WHERE name LIKE $n AND state <> 'Duplicate' ORDER BY length(name) LIMIT 1", 1, false, CancellationToken.None, ("$n", "%" + name + "%"));
        if (file.Rows.Count == 0) return "No file has that name.";
        var (item, found) = (file.Rows[0][0], (string)file.Rows[0][1]!);
        var from = (long)((fromMinute ?? 0) * 60_000);
        var to = toMinute is { } t ? (long)(t * 60_000) : long.MaxValue;
        var lines = Rows(db, "SELECT start_ms, text FROM phrases WHERE item_id = $i AND start_ms >= $f AND start_ms < $t ORDER BY start_ms", 20_000, false, CancellationToken.None,
            ("$i", item), ("$f", from), ("$t", to)).Rows;
        if (lines.Count == 0) return $"{found}: nothing is said there.";
        var output = new List<string>();
        var used = 0;
        foreach (var line in lines)
        {
            var text = Convert.ToString(line[1], CultureInfo.InvariantCulture) ?? "";
            if (used + text.Length + 7 > chars) break;
            output.Add($"{Clock(Convert.ToInt64(line[0], CultureInfo.InvariantCulture))} {text}");
            used += text.Length + 7;
        }
        var more = output.Count < lines.Count;
        return $"{found}, from {output[0].Split(' ')[0]}:\n" + string.Join('\n', output)
            + (more ? $"\n(it goes on: read from minute {Convert.ToInt64(lines[output.Count][0], CultureInfo.InvariantCulture) / 60_000})" : "\n(end of what was asked)");
    }

    // ------------------------------------------------------------------ the first line

    /// <summary>The open project in one line, every project's name, and today: what the model is told before it looks.</summary>
    public string FirstFacts(DateTimeOffset now, TimeZoneInfo local)
    {
        var offset = local.GetUtcOffset(now);
        var today = $" Today is {TimeZoneInfo.ConvertTime(now, local):yyyy-MM-dd}; local time is UTC{(offset < TimeSpan.Zero ? "-" : "+")}{offset:hh}.";
        var names = string.Join(", ", Projects);
        if (Name is null) return $"No project is open. Every project: {names}." + today;
        var db = Db(null)!;
        IReadOnlyList<object?> One(string sql) => Rows(db, sql, 1, false, CancellationToken.None).Rows.FirstOrDefault() ?? [0L, 0.0];
        var files = One("SELECT count(*), round(sum(duration_ms) / 3600000.0, 1) FROM source_items WHERE state <> 'Duplicate'");
        var states = Rows(db, "SELECT state, count(*) FROM clips GROUP BY state", 10, false, CancellationToken.None).Rows
            .ToDictionary(r => Convert.ToString(r[0], CultureInfo.InvariantCulture) ?? "", r => Convert.ToInt64(r[1], CultureInfo.InvariantCulture));
        var who = string.Join(", ", Rows(db, "SELECT name FROM voices ORDER BY position", 500, false, CancellationToken.None).Rows.Select(r => Convert.ToString(r[0], CultureInfo.InvariantCulture)));
        return $"Open project: \"{Name}\": {AssistantTables.Shown(files[0] ?? 0L)} files, {AssistantTables.Shown(files[1] ?? 0L)} hours; characters: {(who.Length > 0 ? who : "none")}; "
            + $"clips: {states.GetValueOrDefault("Published")} published, {states.GetValueOrDefault("Pending")} doubtful, {states.GetValueOrDefault("Rejected")} rejected. Every project: {names}." + today;
    }

    // ------------------------------------------------------------------ the functions the model may call

    /// <summary>Whole words, whatever the case, the accents or the punctuation.</summary>
    internal static bool Says(string? text, string? words)
    {
        var want = string.Join(' ', TextRepeats.Words(words ?? ""));
        return want.Length > 0 && (" " + string.Join(' ', TextRepeats.Words(text ?? "")) + " ").Contains(" " + want + " ", StringComparison.Ordinal);
    }

    internal static string Clock(long ms)
    {
        var s = ms / 1000;
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
    }

    public void Dispose()
    {
        foreach (var db in _dbs.Values) db.Dispose();
        _dbs.Clear();
    }
}
