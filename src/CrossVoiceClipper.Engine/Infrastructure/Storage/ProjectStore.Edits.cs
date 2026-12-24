using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using Microsoft.Data.Sqlite;

namespace CrossVoiceClipper.Engine.Infrastructure.Storage;

/// <summary>A stored decision in the Library (S7, D112 point 10): the rows it replaced and the clips it produced,
/// so «Deshacer» can put them back.</summary>
internal sealed record ClipEditRecord(long Id, Guid ItemId, string Kind, IReadOnlyList<ClipRecord> Before, IReadOnlyList<string> After,
    DateTimeOffset CreatedUtc);

/// <summary>The kinds of stored decision.</summary>
internal static class ClipEditKinds
{
    public const string Save = "save";
    public const string Reject = "reject";
    public const string Recover = "recover";
}

internal static partial class ProjectStore
{
    static readonly JsonSerializerOptions EditJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>Every stored decision of the project, oldest first.</summary>
    public static IReadOnlyList<ClipEditRecord> ReadEdits(string projectFolder) => SqliteStore.Guard("clip edits read", () =>
    {
        using var connection = SqliteStore.Open(DatabasePath(projectFolder), create: false);
        if (SqliteStore.CurrentVersion(connection) < EditsVersion) return (IReadOnlyList<ClipEditRecord>)[];
        return Query(connection, "SELECT id, item_id, kind, before, after, created_utc FROM clip_edits ORDER BY id;", ReadEdit);
    });

    /// <summary>S9 retention (D127): the stored decisions older than <paramref name="cutoff"/> go in one transaction;
    /// gives their ids, so their history folders can be removed. A clip they produced stays as it is; it only can no
    /// longer be undone that far.</summary>
    public static IReadOnlyList<long> PruneEdits(string projectFolder, DateTimeOffset cutoff)
    {
        var dropped = new List<long>();
        var version = SqliteStore.Guard("clip edits prune", () =>
        {
            using var probe = SqliteStore.Open(DatabasePath(projectFolder), create: false);
            return SqliteStore.CurrentVersion(probe);
        });
        if (version < EditsVersion) return dropped;
        Write(projectFolder, "clip edits prune", (connection, transaction) =>
        {
            foreach (var (id, utc) in QueryIn(connection, transaction, "SELECT id, created_utc FROM clip_edits;", r => (r.GetInt64(0), r.GetString(1))))
                if (Utc(utc) < cutoff) dropped.Add(id);
            foreach (var id in dropped) Run(connection, transaction, "DELETE FROM clip_edits WHERE id = $id;", ("$id", id));
        });
        return dropped;
    }

    static ClipEditRecord ReadEdit(SqliteDataReader r)
    {
        try
        {
            return new ClipEditRecord(r.GetInt64(0), Guid.Parse(r.GetString(1)), r.GetString(2),
                JsonSerializer.Deserialize<List<ClipRecord>>(r.GetString(3), EditJson) ?? [],
                JsonSerializer.Deserialize<List<string>>(r.GetString(4), EditJson) ?? [], Utc(r.GetString(5)));
        }
        catch (JsonException ex)
        {
            throw new ClipperException(ErrorCodes.ProjectUnreadable, $"clip edit {r.GetInt64(0)}: {ex.Message}", inner: ex);
        }
    }

    /// <summary>Stores a decision in one transaction: each replaced row must still be as the caller read it (or the
    /// clip changed meanwhile, <see cref="ErrorCodes.ClipChanged"/>), the produced ids must not belong to another clip,
    /// the replaced rows go to the history and the produced ones are stored. <paramref name="beforeCommit"/> runs with
    /// the new edit's id inside the transaction (it keeps the replaced masters), so a failure there stores nothing.</summary>
    public static long ApplyEdit(string projectFolder, Guid itemId, string kind, IReadOnlyList<ClipRecord> before, IReadOnlyList<ClipRecord> after,
        DateTimeOffset utc, Action<long> beforeCommit)
    {
        long editId = 0;
        Write(projectFolder, "clip edit write", (connection, transaction) =>
        {
            foreach (var old in before)
            {
                var now = ReadClipIn(connection, transaction, old.Id);
                if (now is null || !SameDecision(now, old))
                    throw new ClipperException(ErrorCodes.ClipChanged, old.Id, ClipperException.Arg("id", old.Id));
            }
            var replacing = before.Select(b => b.Id).ToHashSet();
            foreach (var produced in after)
                if (!replacing.Contains(produced.Id) && ReadClipIn(connection, transaction, produced.Id) is not null)
                    throw new ClipperException(ErrorCodes.ClipEditInvalid, $"{produced.Id} already exists", ClipperException.Arg("reason", "duplicate"));
            Run(connection, transaction, """
                INSERT INTO clip_edits (item_id, kind, before, after, created_utc) VALUES ($item, $kind, $before, $after, $utc);
                """, ("$item", Id(itemId)), ("$kind", kind), ("$before", JsonSerializer.Serialize(before, EditJson)),
                ("$after", JsonSerializer.Serialize(after.Select(a => a.Id).ToList(), EditJson)),
                ("$utc", utc.ToString("O", CultureInfo.InvariantCulture)));
            editId = LastId(connection, transaction);
            foreach (var old in before) Run(connection, transaction, "DELETE FROM clips WHERE id = $id;", ("$id", old.Id));
            foreach (var clip in after) InsertClip(connection, transaction, clip);
            beforeCommit(editId);
        });
        return editId;
    }

    /// <summary>Undoes a decision: its products go and the rows it replaced come back, in one transaction. Refused
    /// (<see cref="ErrorCodes.ClipUndoUnavailable"/>) when a product was changed again later or another clip now holds a
    /// replaced row's id. <paramref name="beforeCommit"/> runs inside the transaction (it puts the masters back).
    /// Returns the products that were removed.</summary>
    public static IReadOnlyList<ClipRecord> UndoEdit(string projectFolder, long editId, Action beforeCommit)
    {
        var removed = new List<ClipRecord>();
        Write(projectFolder, "clip edit undo", (connection, transaction) =>
        {
            var edits = QueryIn(connection, transaction, $"SELECT id, item_id, kind, before, after, created_utc FROM clip_edits WHERE id >= {editId} ORDER BY id;", ReadEdit);
            var edit = edits.FirstOrDefault(e => e.Id == editId)
                ?? throw new ClipperException(ErrorCodes.ClipUndoUnavailable, $"edit {editId} not found", ClipperException.Arg("reason", "none"));
            if (edits.Any(e => e.Id > editId && e.Before.Any(b => edit.After.Contains(b.Id))))
                throw new ClipperException(ErrorCodes.ClipUndoUnavailable, $"edit {editId} was followed by another", ClipperException.Arg("reason", "later"));
            foreach (var id in edit.After)
            {
                var product = ReadClipIn(connection, transaction, id)
                    ?? throw new ClipperException(ErrorCodes.ClipUndoUnavailable, $"{id} is gone", ClipperException.Arg("reason", "later"));
                removed.Add(product);
            }
            var products = edit.After.ToHashSet();
            foreach (var old in edit.Before)
                if (!products.Contains(old.Id) && ReadClipIn(connection, transaction, old.Id) is not null)
                    throw new ClipperException(ErrorCodes.ClipUndoUnavailable, $"{old.Id} exists again", ClipperException.Arg("reason", "later"));
            foreach (var id in edit.After) Run(connection, transaction, "DELETE FROM clips WHERE id = $id;", ("$id", id));
            // A clip made since over the same words (an extraction of the file) keeps them: bringing the old one back
            // would give the same words twice (review 9).
            var others = QueryIn(connection, transaction, $"SELECT {Columns(connection)} FROM clips WHERE item_id = '{Id(edit.ItemId)}';", ReadClip);
            if (edit.Before.Any(old => others.Any(o => Overlap(o, old) > 0.5 * Math.Min(o.DurationMs, old.DurationMs))))
                throw new ClipperException(ErrorCodes.ClipUndoUnavailable, $"edit {editId}: its clips overlap newer ones", ClipperException.Arg("reason", "later"));
            foreach (var old in edit.Before) InsertClip(connection, transaction, old);
            Run(connection, transaction, "DELETE FROM clip_edits WHERE id = $id;", ("$id", editId));
            beforeCommit();
        });
        return removed;
    }

    /// <summary>«Volver a extraer toda la Biblioteca» (D109): removes every clip the user did not review (or every
    /// clip, with <paramref name="keepReviewed"/> false), every extraction record, and the history that no longer
    /// leads to a clip (all of it without <paramref name="keepReviewed"/>). Returns the clips removed and the edits
    /// dropped, whose files the caller deletes.</summary>
    public static (IReadOnlyList<ClipRecord> Removed, IReadOnlyList<long> DroppedEdits) ResetLibrary(string projectFolder, bool keepReviewed)
    {
        var removed = new List<ClipRecord>();
        var dropped = new List<long>();
        Write(projectFolder, "library reset", (connection, transaction) =>
        {
            var clips = QueryIn(connection, transaction, $"SELECT {Columns(connection)} FROM clips;", ReadClip);
            removed.AddRange(clips.Where(c => !keepReviewed || !c.Reviewed));
            // S9: every file is extracted again from the start.
            DeleteMemoIn(connection, transaction, null);
            foreach (var clip in removed) Run(connection, transaction, "DELETE FROM clips WHERE id = $id;", ("$id", clip.Id));
            Run(connection, transaction, "DELETE FROM extractions;");
            // M9.5: starting from nothing forgets what I had deleted too.
            if (!keepReviewed) Run(connection, transaction, "DELETE FROM deleted_clips;");
            var edits = QueryIn(connection, transaction, "SELECT id, item_id, kind, before, after, created_utc FROM clip_edits ORDER BY id;", ReadEdit);
            // Every edit a remaining clip can be undone through stays, the whole chain back (review 1); the rest goes.
            var kept = keepReviewed ? Reachable(edits, clips.Except(removed).Select(c => c.Id)) : [];
            foreach (var edit in edits.Where(e => !kept.Contains(e.Id)))
            {
                Run(connection, transaction, "DELETE FROM clip_edits WHERE id = $id;", ("$id", edit.Id));
                dropped.Add(edit.Id);
            }
        });
        return (removed, dropped);
    }

    /// <summary>Stores reclassified clips (D22): only rows still pending, unreviewed and as they were read change, so a
    /// clip the user decided on meanwhile keeps the user's decision. Returns how many changed.</summary>
    public static int SaveReclassified(string projectFolder, IReadOnlyList<(ClipRecord Read, ClipRecord Now)> clips)
    {
        var changed = 0;
        Write(projectFolder, "reclassify write", (connection, transaction) =>
        {
            foreach (var (read, now) in clips)
            {
                var current = ReadClipIn(connection, transaction, read.Id);
                if (current is null || current.State != ClipState.Pending || current.Reviewed || !SameDecision(current, read)) continue;
                Run(connection, transaction, """
                    UPDATE clips SET category_id = $category, category_hash = $hash, state = $state, reasons = $reasons, model = $model,
                        model_reason = $mreason, check_reason = $creason
                    WHERE id = $id;
                    """, ("$mreason", now.ModelReason), ("$creason", now.CheckReason), ("$id", now.Id), ("$category", now.CategoryId), ("$hash", now.CategoryHash), ("$state", now.State.ToString()),
                    ("$reasons", string.Join(',', now.Reasons)), ("$model", now.Model));
                changed++;
            }
        });
        return changed;
    }

    /// <summary>The edits that lead to the given clips: for each, the latest edit that produced it, then, through the
    /// rows that edit replaced, the older edits that produced those, and so on (a split or a join follows every row).</summary>
    public static HashSet<long> Reachable(IReadOnlyList<ClipEditRecord> edits, IEnumerable<string> clipIds)
    {
        var byProduct = new Dictionary<string, List<ClipEditRecord>>();
        foreach (var e in edits)
            foreach (var id in e.After)
                (byProduct.TryGetValue(id, out var list) ? list : byProduct[id] = []).Add(e);
        var kept = new HashSet<long>();
        var stack = new Stack<(string Id, long Below)>(clipIds.Select(id => (id, long.MaxValue)));
        while (stack.Count > 0)
        {
            var (id, below) = stack.Pop();
            if (!byProduct.TryGetValue(id, out var candidates)) continue;
            var edit = candidates.LastOrDefault(e => e.Id < below);
            if (edit is null || !kept.Add(edit.Id)) continue;
            foreach (var old in edit.Before) stack.Push((old.Id, edit.Id));
        }
        return kept;
    }

    /// <summary>Whether a row is still the decision the caller read: same span, state, review, character and category.</summary>
    static bool SameDecision(ClipRecord a, ClipRecord b) =>
        a.StartMs == b.StartMs && a.EndMs == b.EndMs && a.State == b.State && a.Reviewed == b.Reviewed && a.VoiceId == b.VoiceId
        && a.CategoryId == b.CategoryId && a.Sha256 == b.Sha256 && a.Reasons.SequenceEqual(b.Reasons);

    static ClipRecord? ReadClipIn(SqliteConnection connection, SqliteTransaction transaction, string clipId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT {Columns(connection)} FROM clips WHERE id = $id;";
        command.Parameters.AddWithValue("$id", clipId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadClip(reader) : null;
    }

    static long LastId(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT last_insert_rowid();";
        return (long)command.ExecuteScalar()!;
    }
}
