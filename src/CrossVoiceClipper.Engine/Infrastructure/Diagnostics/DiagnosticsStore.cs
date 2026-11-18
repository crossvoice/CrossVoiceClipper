using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Infrastructure.Diagnostics;

/// <summary>Local diagnostics (Technical Architecture §2.6, D58): one JSON line per event in a
/// daily file under the application data folder. Files older than the retention period are
/// removed at start and once a day. Nothing here leaves the PC.</summary>
internal sealed class DiagnosticsStore
{
    public const int RetentionDays = 7;
    const string Prefix = "events-";

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    readonly string _directory;
    readonly TimeProvider _time;
    readonly object _sync = new();
    DateOnly _lastPrune;

    public DiagnosticsStore(string dataDirectory, TimeProvider time)
    {
        _directory = Path.Combine(dataDirectory, "diagnostics");
        _time = time;
        Directory.CreateDirectory(_directory);
    }

    public string FolderPath => _directory;

    public DiagnosticEventDto Append(string level, string code, IReadOnlyDictionary<string, string>? args = null, string? detail = null, string source = "host")
    {
        var item = new DiagnosticEventDto(_time.GetUtcNow(), level, code, args ?? new Dictionary<string, string>(), detail, source);
        Append(item);
        return item;
    }

    public void Append(DiagnosticEventDto item)
    {
        lock (_sync)
        {
            PruneIfNewDay();
            var file = Path.Combine(_directory, Prefix + DateOnly.FromDateTime(item.Time.UtcDateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".jsonl");
            File.AppendAllText(file, JsonSerializer.Serialize(item, Json) + Environment.NewLine);
        }
    }

    /// <summary>Events of the retention period, newest first.</summary>
    public IReadOnlyList<DiagnosticEventDto> Read(int max = 500)
    {
        lock (_sync)
        {
            var cutoff = _time.GetUtcNow().AddDays(-RetentionDays);
            var items = new List<DiagnosticEventDto>();
            foreach (var file in System.IO.Directory.EnumerateFiles(_directory, Prefix + "*.jsonl"))
            {
                foreach (var line in File.ReadLines(file))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        var item = JsonSerializer.Deserialize<DiagnosticEventDto>(line, Json);
                        if (item is not null && item.Time >= cutoff) items.Add(item);
                    }
                    catch (JsonException)
                    {
                        // A torn line from an interrupted write is skipped, not fatal.
                    }
                }
            }
            return items.OrderByDescending(i => i.Time).Take(max).ToList();
        }
    }

    /// <summary>Removes daily files older than the retention period. Returns how many.</summary>
    public int Prune()
    {
        lock (_sync)
        {
            _lastPrune = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
            var oldest = _lastPrune.AddDays(-RetentionDays);
            var removed = 0;
            foreach (var file in System.IO.Directory.EnumerateFiles(_directory, Prefix + "*.jsonl"))
            {
                var stem = Path.GetFileNameWithoutExtension(file)[Prefix.Length..];
                if (DateOnly.TryParseExact(stem, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) && day < oldest)
                {
                    try { File.Delete(file); removed++; }
                    catch (IOException) { }
                }
            }
            return removed;
        }
    }

    // Called under _sync; Prune takes the same (reentrant) lock.
    void PruneIfNewDay()
    {
        if (DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime) != _lastPrune) Prune();
    }
}
