namespace CrossVoiceClipper.Engine.Infrastructure.FileSystem;

/// <summary>The watched folders of the open project (D78): one watcher per folder source, with its
/// subfolders. Changes are reported once they have been quiet for a moment; a folder that cannot be
/// reached is checked again until it comes back. Folder access (which can take long on a network
/// drive) happens outside the lock, so asking whether a folder is available never waits for it.</summary>
internal sealed class FolderWatchSet : IDisposable
{
    readonly object _sync = new();
    readonly Dictionary<Guid, Entry> _entries = [];
    readonly TimeSpan _quiet;
    readonly Timer _recheck;
    int _rechecking;
    bool _disposed;

    sealed class Entry(string path)
    {
        public string Path { get; } = path;
        public FileSystemWatcher? Watcher { get; set; }
        public bool Available { get; set; } = true;
        public Timer? Debounce { get; set; }
    }

    public FolderWatchSet(TimeSpan quiet, TimeSpan recheck)
    {
        _quiet = quiet;
        _recheck = new Timer(_ => Recheck(), null, recheck, recheck);
    }

    /// <summary>Something changed in a watched folder (or it came back): its source id.</summary>
    public event Action<Guid>? Changed;

    /// <summary>A folder became unreachable or reachable again: its source id and whether it is
    /// available now.</summary>
    public event Action<Guid, bool>? AvailabilityChanged;

    /// <summary>Watches exactly these folders; others stop being watched.</summary>
    public void Set(IReadOnlyDictionary<Guid, string> folders)
    {
        List<Entry> stopped;
        List<(Guid Id, Entry Entry)> started = [];
        lock (_sync)
        {
            if (_disposed) return;
            stopped = _entries.Where(e => !folders.TryGetValue(e.Key, out var path) || !string.Equals(path, e.Value.Path, StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Value).ToList();
            foreach (var key in _entries.Where(e => stopped.Contains(e.Value)).Select(e => e.Key).ToList()) _entries.Remove(key);
            foreach (var (id, path) in folders)
            {
                if (_entries.ContainsKey(id)) continue;
                var entry = new Entry(path);
                _entries[id] = entry;
                started.Add((id, entry));
            }
        }
        foreach (var entry in stopped) Disarm(entry);
        foreach (var (id, entry) in started) Arm(id, entry);
    }

    public bool IsAvailable(Guid id)
    {
        lock (_sync) return !_entries.TryGetValue(id, out var entry) || entry.Available;
    }

    /// <summary>Creates the folder's watcher, outside the lock, and attaches it if the folder is still
    /// watched.</summary>
    void Arm(Guid id, Entry entry)
    {
        FileSystemWatcher? watcher = null;
        if (Directory.Exists(entry.Path))
        {
            try
            {
                watcher = new FileSystemWatcher(entry.Path)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite,
                    InternalBufferSize = 64 * 1024,
                };
                watcher.Created += (_, _) => Touch(id);
                watcher.Changed += (_, _) => Touch(id);
                watcher.Renamed += (_, _) => Touch(id);
                watcher.Deleted += (_, _) => Touch(id);
                watcher.Error += (_, e) => OnError(id, e.GetException());
                watcher.EnableRaisingEvents = true;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                watcher?.Dispose();
                watcher = null;
            }
        }
        lock (_sync)
        {
            if (!_disposed && _entries.TryGetValue(id, out var current) && ReferenceEquals(current, entry))
            {
                entry.Watcher?.Dispose();
                entry.Watcher = watcher;
                entry.Available = watcher is not null;
                return;
            }
        }
        watcher?.Dispose();
    }

    static void Disarm(Entry entry)
    {
        entry.Debounce?.Dispose();
        entry.Watcher?.Dispose();
        entry.Watcher = null;
    }

    void Touch(Guid id)
    {
        lock (_sync)
        {
            if (_disposed || !_entries.TryGetValue(id, out var entry)) return;
            entry.Debounce ??= new Timer(_ => Changed?.Invoke(id));
            entry.Debounce.Change(_quiet, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>A burst of changes can overflow the watcher's buffer: the folder is simply scanned
    /// again. Any other error means the folder is gone only if it really is.</summary>
    void OnError(Guid id, Exception error)
    {
        if (error is InternalBufferOverflowException)
        {
            Touch(id);
            return;
        }
        string path;
        lock (_sync)
        {
            if (!_entries.TryGetValue(id, out var entry)) return;
            path = entry.Path;
        }
        if (Directory.Exists(path))
        {
            Touch(id);
            return;
        }
        Entry? lost;
        lock (_sync)
        {
            if (!_entries.TryGetValue(id, out lost) || !lost.Available) return;
            lost.Available = false;
            lost.Watcher?.Dispose();
            lost.Watcher = null;
        }
        AvailabilityChanged?.Invoke(id, false);
    }

    void Recheck()
    {
        if (Interlocked.Exchange(ref _rechecking, 1) == 1) return;
        try
        {
            List<(Guid Id, Entry Entry)> entries;
            lock (_sync)
            {
                if (_disposed) return;
                entries = [.. _entries.Select(e => (e.Key, e.Value))];
            }
            foreach (var (id, entry) in entries)
            {
                var exists = Directory.Exists(entry.Path);
                bool wasAvailable;
                lock (_sync) wasAvailable = entry.Available;
                if (!wasAvailable && exists)
                {
                    Arm(id, entry);
                    bool back;
                    lock (_sync) back = entry.Available;
                    if (back)
                    {
                        AvailabilityChanged?.Invoke(id, true);
                        Changed?.Invoke(id);
                    }
                }
                else if (wasAvailable && !exists)
                {
                    lock (_sync)
                    {
                        entry.Available = false;
                        entry.Watcher?.Dispose();
                        entry.Watcher = null;
                    }
                    AvailabilityChanged?.Invoke(id, false);
                }
            }
        }
        finally
        {
            Interlocked.Exchange(ref _rechecking, 0);
        }
    }

    public void Dispose()
    {
        List<Entry> entries;
        lock (_sync)
        {
            _disposed = true;
            entries = [.. _entries.Values];
            _entries.Clear();
        }
        _recheck.Dispose();
        foreach (var entry in entries) Disarm(entry);
    }
}
