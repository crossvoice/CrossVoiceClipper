using System.Diagnostics;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Diagnostics;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Tests;

static class EngineTests
{
    sealed class World : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly FakeRecycleBin Bin;
        public readonly ManualTime Time = new(new DateTimeOffset(2026, 11, 18, 10, 0, 0, TimeSpan.Zero));
        public ClipperEngine Engine;

        public World(bool configure = true, bool forceCopy = false)
        {
            Bin = new FakeRecycleBin(Temp.Sub("bin"));
            Engine = New(forceCopy);
            if (configure) Engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Library));
        }

        public string Data => Temp.Sub("data");
        public string Library => Temp.Sub("Biblioteca");
        public ClipperEngine New(bool forceCopy = false) =>
            new(new EngineOptions { DataDirectory = Data, Time = Time, RecycleBin = Bin, ForceCopyOnMove = forceCopy });
        public string Folder(string name) => Path.Combine(Library, name);
        public void Dispose() => Temp.Dispose();
    }

    /// <summary>D305: the argument that starts this program as a Clipper that stops halfway through a project's update.</summary>
    public const string StopsHalfwayArgument = "--update-stops-halfway";

    /// <summary>Updates the project's database with one more step, which changes every setting and then waits to be killed. With so small
    /// a cache SQLite has already written part of it to the database.</summary>
    public static int StopsHalfway(string folder, string ready)
    {
        using var connection = ProjectStore.OpenForTests(folder);
        SqliteStore.Execute(connection, "PRAGMA cache_size = 10;");
        connection.CreateFunction("stop_here", () =>
        {
            File.WriteAllText(ready, "");
            Thread.Sleep(Timeout.Infinite);
            return 0;
        });
        SqliteStore.Migrate(connection, [.. ProjectStore.Migrations, new(1000, "UPDATE project_settings SET value = 'halfway'; SELECT stop_here();")], "project");
        return 0;
    }

    public static void Register(TestRunner t)
    {
        t.Add("name: valid names are trimmed", () =>
        {
            Assert.Equal("Mandalorian", ProjectName.Validate("  Mandalorian "), "trimmed name");
            Assert.Fails(ErrorCodes.ProjectNameEmpty, () => ProjectName.Validate("   "));
            Assert.Fails(ErrorCodes.ProjectNameTooLong, () => ProjectName.Validate(new string('a', ProjectName.MaxLength + 1)));
            Assert.Fails(ErrorCodes.ProjectNameInvalid, () => ProjectName.Validate("bad\tname"));
            Assert.Fails(ErrorCodes.ProjectNameInvalid, () => ProjectName.Validate("???"));
        });

        t.Add("name: folder names are valid for Windows", () =>
        {
            Assert.Equal("A_B_ C_", ProjectName.ToFolderName("A/B: C?"), "invalid characters");
            Assert.Equal("con_", ProjectName.ToFolderName("con"), "reserved device name");
            Assert.Equal("COM1_.txt", ProjectName.ToFolderName("COM1.txt"), "reserved stem");
            Assert.Equal("Season 1", ProjectName.ToFolderName("Season 1. "), "trailing dot and space");
            Assert.Equal("Chivalry · Squire Boy", ProjectName.ToFolderName("Chivalry · Squire Boy"), "unicode kept");
        });

        t.Add("storage: migrations are applied once and versioned", () =>
        {
            using var temp = new TempDir();
            var store = new AppStore(temp.Path);
            store.Initialize();
            store.Initialize();
            using var connection = store.OpenForTests();
            Assert.Equal(AppStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "application schema version");
        });

        t.Add("storage: a database from a newer Clipper is refused", () =>
        {
            using var temp = new TempDir();
            var store = new AppStore(temp.Path);
            store.Initialize();
            using (var connection = store.OpenForTests())
                SqliteStore.Execute(connection, "INSERT INTO schema_migrations (version, applied_utc) VALUES (99, 'x');");
            Assert.Fails(ErrorCodes.StorageNewerVersion, store.Initialize);
        });

        t.Add("storage: a failed migration rolls back, with the ones before it in the same update (D305)", () =>
        {
            using var temp = new TempDir();
            using var connection = SqliteStore.Open(Path.Combine(temp.Path, "x.db"));
            Migration[] migrations = [new(1, "CREATE TABLE a (x INTEGER);"), new(2, "CREATE TABLE b (y INTEGER); THIS IS NOT SQL;")];
            Assert.Fails(ErrorCodes.StorageFailed, () => SqliteStore.Migrate(connection, migrations, "test"));
            Assert.Equal(0, SqliteStore.CurrentVersion(connection), "version after the failed step");
            using var check = connection.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('a', 'b');";
            Assert.Equal(0L, (long)check.ExecuteScalar()!, "tables of the failed step and of the one before");
        });

        t.Add("storage: a project of 1.0 whose update stops halfway, by a failure or with its process killed, is again as it was, and the next one ends it (D305)", () =>
        {
            using var temp = new TempDir();
            var folder = temp.Sub("Patrulla");
            Directory.CreateDirectory(folder);
            const int before = 9;
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                SqliteStore.Migrate(connection, [.. ProjectStore.Migrations.Where(m => m.Version <= before)], "project");
                SqliteStore.Execute(connection, $"""
                    INSERT INTO project (id, name, created_utc) VALUES ('{Guid.NewGuid():D}', 'Patrulla', '2026-12-10T10:00:00.0000000+00:00');
                    WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 20000) INSERT INTO project_settings (key, value) SELECT 'k' || i, hex(i * 7919) FROM n;
                    """);
            }
            string Dump()
            {
                using var connection = ProjectStore.OpenForTests(folder);
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT (SELECT group_concat(name || sql, '|') FROM (SELECT name, sql FROM sqlite_master ORDER BY name)) || (SELECT COUNT(*) || group_concat(key || value) FROM (SELECT key, value FROM project_settings ORDER BY key));";
                return SqliteStore.CurrentVersion(connection) + (string)command.ExecuteScalar()!;
            }
            var was = Dump();
            using (var connection = ProjectStore.OpenForTests(folder))
                Assert.Fails(ErrorCodes.StorageFailed, () => SqliteStore.Migrate(connection, [.. ProjectStore.Migrations, new(1000, "THIS IS NOT SQL;")], "project"));
            Assert.True(was == Dump(), "as it was after a step that fails");

            var whole = File.ReadAllBytes(ProjectStore.DatabasePath(folder));
            var ready = temp.Sub("ready");
            using (var helper = Process.Start(new ProcessStartInfo(TestHost.Exe) { UseShellExecute = false, ArgumentList = { StopsHalfwayArgument, folder, ready } })!)
            {
                try
                {
                    for (var watch = Stopwatch.StartNew(); !File.Exists(ready) && !helper.HasExited && watch.Elapsed < TimeSpan.FromSeconds(30);) Thread.Sleep(20);
                    Assert.True(File.Exists(ready), "the other process is halfway");
                }
                finally
                {
                    if (!helper.HasExited) helper.Kill();
                    helper.WaitForExit();
                }
            }
            var journal = ProjectStore.DatabasePath(folder) + "-journal";
            Assert.True(new FileInfo(journal) is { Exists: true, Length: > 0 }, "what it was changing is kept beside it");
            Assert.True(!File.ReadAllBytes(ProjectStore.DatabasePath(folder)).AsSpan().SequenceEqual(whole), "and the database is half written");
            Assert.True(was == Dump(), "as it was after the process is killed");
            Assert.True(!File.Exists(journal), "and what was kept is gone");

            ProjectStore.UpdateOpened(folder, DateTimeOffset.UnixEpoch);
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                Assert.Equal(ProjectStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "the next opening ends it");
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM project_settings WHERE key LIKE 'k%' AND value = hex(CAST(substr(key, 2) AS INTEGER) * 7919);";
                Assert.Equal(20000L, (long)command.ExecuteScalar()!, "with everything it had");
            }
            Assert.Equal(ProjectStore.FileName, string.Join(' ', Directory.GetFiles(folder).Select(Path.GetFileName)), "and no other file is left");
        });

        t.Add("first start: saves language and library and creates the folder", () =>
        {
            using var w = new World(configure: false);
            Assert.Equal(false, w.Engine.GetSettings().FirstStartCompleted, "first start before");
            Assert.Equal(false, w.Engine.GetLibrary().Configured, "library configured before");
            Assert.Fails(ErrorCodes.LibraryNotConfigured, () => w.Engine.ListProjects());
            Assert.Fails(ErrorCodes.LanguageUnsupported, () => w.Engine.CompleteFirstStart(new FirstStartRequest("xx", w.Library)));
            var settings = w.Engine.CompleteFirstStart(new FirstStartRequest(Languages.English, w.Library));
            Assert.True(settings.FirstStartCompleted && settings.Language == "en", "settings saved");
            Assert.True(Directory.Exists(w.Library), "library folder created");
            Assert.Equal(true, w.New().GetSettings().FirstStartCompleted, "settings persist across restarts");
        });

        t.Add("projects: create, list and open an empty project", () =>
        {
            using var w = new World();
            var created = w.Engine.CreateProject(" Mandalorian ");
            Assert.Equal("Mandalorian", created.Name, "name");
            Assert.True(File.Exists(Path.Combine(w.Folder("Mandalorian"), ProjectStore.FileName)), "project database in its subfolder");
            var list = w.New().ListProjects();
            Assert.Equal(1, list.Count, "projects listed after restart");
            Assert.Equal(created.Id, list[0].Id, "identity kept");
            Assert.Equal(null, list[0].OpenedUtc, "not opened yet");
            w.Time.Now = w.Time.Now.AddMinutes(5);
            Assert.Equal(w.Time.Now, w.Engine.OpenProject(created.Id).OpenedUtc, "opened time");
        });

        t.Add("projects: names are unique, also by folder name", () =>
        {
            using var w = new World();
            w.Engine.CreateProject("Mandalorian");
            Assert.Fails(ErrorCodes.ProjectNameTaken, () => w.Engine.CreateProject("MANDALORIAN"));
            w.Engine.CreateProject("Man/dalorian");
            Assert.Fails(ErrorCodes.ProjectNameTaken, () => w.Engine.CreateProject("Man_dalorian"));
            Directory.CreateDirectory(w.Folder("Collinfurze"));
            Assert.Fails(ErrorCodes.ProjectFolderExists, () => w.Engine.CreateProject("Collinfurze"));
            Assert.Equal(2, w.Engine.ListProjects().Count, "projects");
        });

        t.Add("projects: rename renames the subfolder", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            var renamed = w.Engine.RenameProject(p.Id, "The Mandalorian");
            Assert.Equal("The Mandalorian", renamed.Name, "new name");
            Assert.True(Directory.Exists(w.Folder("The Mandalorian")) && !Directory.Exists(w.Folder("Mandalorian")), "folder renamed");
            Assert.Equal(p.Id, w.Engine.ListProjects().Single().Id, "identity kept");
        });

        t.Add("projects: rename that only changes letter case", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            w.Engine.RenameProject(p.Id, "MANDALORIAN");
            var folder = Path.GetFileName(Directory.GetDirectories(w.Library).Single());
            Assert.Equal("MANDALORIAN", folder, "folder name on disk");
            Assert.Equal("MANDALORIAN", w.Engine.GetProject(p.Id).Name, "name");
        });

        t.AddWindows("projects: rename blocked by an open file changes nothing", () =>
        {
            // L1: Windows refuses to rename or move a file another program holds open; Linux does not.
            if (!OperatingSystem.IsWindows()) return;
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            var file = Path.Combine(w.Folder("Mandalorian"), "video.txt");
            File.WriteAllText(file, "x");
            using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Fails(ErrorCodes.ProjectRenameBlocked, () => w.Engine.RenameProject(p.Id, "Mando"));
            Assert.Equal("Mandalorian", w.Engine.GetProject(p.Id).Name, "name unchanged");
            Assert.True(Directory.Exists(w.Folder("Mandalorian")) && !Directory.Exists(w.Folder("Mando")), "folder unchanged");
        });

        t.Add("projects: rename to another project's name is refused", () =>
        {
            using var w = new World();
            var a = w.Engine.CreateProject("Mandalorian");
            w.Engine.CreateProject("Collinfurze");
            Assert.Fails(ErrorCodes.ProjectNameTaken, () => w.Engine.RenameProject(a.Id, "collinfurze"));
        });

        t.Add("projects: delete sends the folder to the Recycle Bin", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Collinfurze");
            var check = w.Engine.CheckDelete(p.Id);
            Assert.True(check.FitsRecycleBin && check.SizeBytes > 0, "fits the Recycle Bin");
            w.Engine.DeleteProject(p.Id, permanent: false);
            Assert.Equal(1, w.Bin.Recycled.Count, "recycled");
            Assert.True(!Directory.Exists(w.Folder("Collinfurze")), "folder gone from the library");
            Assert.Equal(0, w.Engine.ListProjects().Count, "projects");
        });

        t.Add("projects: a folder too large for the Recycle Bin needs an explicit permanent delete", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Collinfurze");
            w.Bin.Capacity = new RecycleCapacity(false, ErrorCodes.RecycleBinTooLarge, 10);
            var check = w.Engine.CheckDelete(p.Id);
            Assert.True(!check.FitsRecycleBin && check.ReasonCode == ErrorCodes.RecycleBinTooLarge, "check reports the reason");
            Assert.Fails(ErrorCodes.RecycleBinTooLarge, () => w.Engine.DeleteProject(p.Id, permanent: false));
            Assert.True(Directory.Exists(w.Folder("Collinfurze")), "nothing deleted without the explicit choice");
            w.Engine.DeleteProject(p.Id, permanent: true);
            Assert.True(!Directory.Exists(w.Folder("Collinfurze")) && w.Bin.Recycled.Count == 0, "deleted permanently, not recycled");
        });

        t.Add("projects: unreadable and duplicated projects are listed with a problem", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            Directory.CreateDirectory(w.Folder("Broken"));
            File.WriteAllText(Path.Combine(w.Folder("Broken"), ProjectStore.FileName), "not a database");
            CopyFolder(w.Folder("Mandalorian"), w.Folder("Mandalorian copy"));
            var list = w.Engine.ListProjects();
            Assert.Equal(3, list.Count, "every project folder listed");
            Assert.Equal(ErrorCodes.ProjectUnreadable, list.Single(x => x.FolderName == "Broken").ProblemCode, "unreadable");
            Assert.Equal(ErrorCodes.ProjectDuplicate, list.Single(x => x.FolderName == "Mandalorian copy").ProblemCode, "duplicate");
            Assert.Equal(null, list.Single(x => x.Id == p.Id).ProblemCode, "original fine");
            var broken = list.Single(x => x.FolderName == "Broken");
            Assert.Fails(ErrorCodes.ProjectUnreadable, () => w.Engine.RenameProject(broken.Id, "Fixed"));
        });

        t.Add("library: an unreachable root is reported, not hidden", () =>
        {
            using var w = new World();
            w.Engine.CreateProject("Mandalorian");
            var moved = w.Temp.Sub("unplugged");
            Directory.Move(w.Library, moved);
            var library = w.Engine.GetLibrary();
            Assert.True(library.Configured && !library.Available, "unavailable");
            Assert.Fails(ErrorCodes.LibraryRootUnavailable, () => w.Engine.ListProjects());
            Directory.Move(moved, w.Library);
            Assert.Equal(1, w.Engine.ListProjects().Count, "back when the folder returns");
        });

        t.Add("library: losing and regaining the root is recorded once per change", () =>
        {
            using var w = new World();
            w.Engine.GetLibrary();
            var moved = w.Temp.Sub("unplugged");
            Directory.Move(w.Library, moved);
            w.Engine.GetLibrary();
            w.Engine.GetLibrary();
            Directory.Move(moved, w.Library);
            w.Engine.GetLibrary();
            w.Engine.GetLibrary();
            var events = w.Engine.ReadDiagnostics();
            Assert.Equal(1, events.Count(e => e.Code == ErrorCodes.LibraryRootUnavailable && e.Level == DiagnosticLevels.Error), "one error when it disappears");
            Assert.Equal(1, events.Count(e => e.Code == EventCodes.LibraryOpened), "one note when it returns");
        });

        t.Add("library: switching uses the new folder as it is", () =>
        {
            using var w = new World();
            w.Engine.CreateProject("Mandalorian");
            var other = w.Temp.Sub("Other");
            Directory.CreateDirectory(other);
            var otherEngine = new ClipperEngine(new EngineOptions { DataDirectory = w.Temp.Sub("data2"), RecycleBin = w.Bin });
            otherEngine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, other));
            otherEngine.CreateProject("Escape from Tarkov");
            var check = w.Engine.CheckLibrary(other);
            Assert.Equal(1, check.ProjectsFound, "projects found in the new folder");
            w.Engine.ChangeLibrary(new LibraryChangeRequest(other, LibraryChangeMode.Switch));
            Assert.Equal("Escape from Tarkov", w.Engine.ListProjects().Single().Name, "projects of the new folder");
            Assert.True(Directory.Exists(w.Folder("Mandalorian")), "old projects stay where they were");
        });

        t.Add("library: moving within a volume moves every project", () =>
        {
            using var w = new World();
            w.Engine.CreateProject("Mandalorian");
            w.Engine.CreateProject("Collinfurze");
            var target = w.Temp.Sub("Nueva");
            var progress = new List<HostEventDto>();
            w.Engine.EventRaised += e => { if (e.Kind == HostEventKinds.LibraryMoveProgress) progress.Add(e); };
            w.Engine.ChangeLibrary(new LibraryChangeRequest(target, LibraryChangeMode.Move));
            Assert.Equal(target, w.Engine.GetSettings().LibraryRoot, "root changed");
            Assert.Equal(2, w.Engine.ListProjects().Count, "projects in the new root");
            Assert.True(!Directory.Exists(w.Folder("Mandalorian")) && !Directory.Exists(w.Folder("Collinfurze")), "nothing left behind");
            Assert.True(progress.Count == 3 && progress[^1].Data["done"] == "2", "progress events");
        });

        t.Add("library: moving across volumes copies, verifies and removes the old copies", () =>
        {
            using var w = new World(forceCopy: true);
            var p = w.Engine.CreateProject("Mandalorian");
            File.WriteAllText(Path.Combine(w.Folder("Mandalorian"), "notes.txt"), "datos");
            var target = w.Temp.Sub("Nueva");
            w.Engine.ChangeLibrary(new LibraryChangeRequest(target, LibraryChangeMode.Move));
            Assert.Equal("datos", File.ReadAllText(Path.Combine(target, "Mandalorian", "notes.txt")), "copied content");
            Assert.Equal(p.Id, w.Engine.ListProjects().Single().Id, "same project");
            Assert.True(!Directory.Exists(w.Folder("Mandalorian")), "old copy removed");
        });

        t.Add("library: a move with a name conflict changes nothing", () =>
        {
            using var w = new World();
            w.Engine.CreateProject("Mandalorian");
            var target = w.Temp.Sub("Nueva");
            Directory.CreateDirectory(Path.Combine(target, "Mandalorian"));
            Assert.Equal(1, w.Engine.CheckLibrary(target).MoveConflicts.Count, "conflict reported by the check");
            Assert.Fails(ErrorCodes.LibraryMoveConflict, () => w.Engine.ChangeLibrary(new LibraryChangeRequest(target, LibraryChangeMode.Move)));
            Assert.Equal(w.Library, w.Engine.GetSettings().LibraryRoot, "root unchanged");
            Assert.True(Directory.Exists(w.Folder("Mandalorian")), "project untouched");
        });

        t.Add("library: a failed copy is undone and the library stays", () =>
        {
            using var w = new World(forceCopy: true);
            w.Engine.CreateProject("Alpha");
            w.Engine.CreateProject("Beta");
            var locked = Path.Combine(w.Folder("Beta"), "locked.bin");
            File.WriteAllText(locked, "x");
            var target = w.Temp.Sub("Nueva");
            using (new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Fails(ErrorCodes.LibraryMoveFailed, () => w.Engine.ChangeLibrary(new LibraryChangeRequest(target, LibraryChangeMode.Move)));
            Assert.Equal(w.Library, w.Engine.GetSettings().LibraryRoot, "root unchanged");
            Assert.True(!Directory.Exists(Path.Combine(target, "Alpha")) && !Directory.Exists(Path.Combine(target, "Beta")), "partial copies removed");
            Assert.Equal(2, w.Engine.ListProjects().Count, "projects intact");
        });

        t.Add("library: nested folders are refused", () =>
        {
            using var w = new World();
            var inside = Path.Combine(w.Library, "Sub");
            Assert.Equal(ErrorCodes.LibraryNested, w.Engine.CheckLibrary(inside).ProblemCode, "check problem");
            Assert.Fails(ErrorCodes.LibraryNested, () => w.Engine.ChangeLibrary(new LibraryChangeRequest(inside, LibraryChangeMode.Switch)));
            Assert.Fails(ErrorCodes.LibraryNested, () => w.Engine.ChangeLibrary(new LibraryChangeRequest(w.Temp.Path, LibraryChangeMode.Move)));
        });

        t.Add("diagnostics: events are kept for 7 days", () =>
        {
            using var temp = new TempDir();
            var time = new ManualTime(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero));
            var store = new DiagnosticsStore(temp.Path, time);
            File.WriteAllText(Path.Combine(store.FolderPath, "events-2026-11-01.jsonl"), "{}\n");
            store.Append(DiagnosticLevels.Error, ErrorCodes.LibraryRootUnavailable, ClipperException.Arg("path", "D:\\x"), "detail");
            Assert.True(!File.Exists(Path.Combine(store.FolderPath, "events-2026-11-01.jsonl")), "old file pruned");
            time.Now = time.Now.AddDays(3);
            store.Append(DiagnosticLevels.Info, EventCodes.ProjectCreated);
            var items = store.Read();
            Assert.Equal(2, items.Count, "events in the period");
            Assert.Equal(EventCodes.ProjectCreated, items[0].Code, "newest first");
            time.Now = time.Now.AddDays(5);
            Assert.Equal(1, store.Read().Count, "events older than 7 days are not read");
        });

        t.AddWindows("recycle bin: the real capacity check reads the volume settings", () =>
        {
            if (!OperatingSystem.IsWindows()) return;
            // The temporary folder is on a fixed drive: a small folder fits unless the user
            // set that drive to delete immediately (capacity 0).
            using var temp = new TempDir();
            var bin = new WindowsRecycleBin();
            var small = bin.Check(temp.Path, 1024);
            Assert.True(small.Fits || small.CapacityBytes == 0, $"a small folder fits on a fixed drive (got {small.ReasonCode})");
            if (small.Fits && small.CapacityBytes is long capacity)
                Assert.Equal(ErrorCodes.RecycleBinTooLarge, bin.Check(temp.Path, capacity + 1).ReasonCode, "larger than the maximum size");
        });

        t.Add("projects: a rename whose name cannot be stored puts the folder back", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            var database = new FileInfo(Path.Combine(w.Folder("Mandalorian"), ProjectStore.FileName));
            database.IsReadOnly = true;
            try
            {
                Assert.Fails(ErrorCodes.StorageFailed, () => w.Engine.RenameProject(p.Id, "Mando"));
                Assert.True(Directory.Exists(w.Folder("Mandalorian")) && !Directory.Exists(w.Folder("Mando")), "folder back under its old name");
                Assert.Equal("Mandalorian", w.Engine.GetProject(p.Id).Name, "name unchanged and still readable");
            }
            finally
            {
                new FileInfo(Path.Combine(w.Folder("Mandalorian"), ProjectStore.FileName)).IsReadOnly = false;
            }
        });

        t.AddWindows("projects: a permanent delete blocked by an open file leaves the project whole", () =>
        {
            // L1: Windows refuses to rename or move a file another program holds open; Linux does not.
            if (!OperatingSystem.IsWindows()) return;
            using var w = new World();
            var p = w.Engine.CreateProject("Collinfurze");
            var file = Path.Combine(w.Folder("Collinfurze"), "video.txt");
            File.WriteAllText(file, "x");
            using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Fails(ErrorCodes.ProjectDeleteBlocked, () => w.Engine.DeleteProject(p.Id, permanent: true));
            Assert.True(File.Exists(Path.Combine(w.Folder("Collinfurze"), ProjectStore.FileName)), "project database still there");
            Assert.Equal(p.Id, w.Engine.ListProjects().Single().Id, "still listed");
            Assert.Equal(1, Directory.GetDirectories(w.Library).Length, "no folder set aside");
        });

        t.Add("projects: copies keep the original's identity after it is renamed", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            CopyFolder(w.Folder("Mandalorian"), w.Folder("Mandalorian copy"));
            Assert.Equal(ErrorCodes.ProjectDuplicate, w.Engine.ListProjects().Single(x => x.FolderName == "Mandalorian copy").ProblemCode, "copy flagged");
            w.Engine.RenameProject(p.Id, "The Mandalorian");
            var list = w.Engine.ListProjects();
            Assert.Equal("The Mandalorian", list.Single(x => x.Id == p.Id).FolderName, "the original keeps the identity");
            Assert.Equal(ErrorCodes.ProjectDuplicate, list.Single(x => x.FolderName == "Mandalorian copy").ProblemCode, "the copy is still the copy");
        });

        t.Add("projects: a project from a newer Clipper is listed but not changed", () =>
        {
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            using (var connection = ProjectStore.OpenForTests(w.Folder("Mandalorian")))
                SqliteStore.Execute(connection, "INSERT INTO schema_migrations (version, applied_utc) VALUES (99, 'x');");
            var item = w.Engine.ListProjects().Single();
            Assert.Equal(ErrorCodes.StorageNewerVersion, item.ProblemCode, "problem shown");
            Assert.Fails(ErrorCodes.StorageNewerVersion, () => w.Engine.RenameProject(item.Id, "Mando"));
            Assert.True(Directory.Exists(w.Folder("Mandalorian")), "folder untouched");
        });

        t.AddWindows("library: a failed move within a volume puts every project back", () =>
        {
            // L1: Windows refuses to rename or move a file another program holds open; Linux does not.
            if (!OperatingSystem.IsWindows()) return;
            using var w = new World();
            w.Engine.CreateProject("Alpha");
            w.Engine.CreateProject("Beta");
            var locked = Path.Combine(w.Folder("Beta"), "locked.bin");
            File.WriteAllText(locked, "x");
            var target = w.Temp.Sub("Nueva");
            using (new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Fails(ErrorCodes.LibraryMoveFailed, () => w.Engine.ChangeLibrary(new LibraryChangeRequest(target, LibraryChangeMode.Move)));
            Assert.Equal(w.Library, w.Engine.GetSettings().LibraryRoot, "root unchanged");
            Assert.True(Directory.Exists(w.Folder("Alpha")) && Directory.Exists(w.Folder("Beta")), "both projects back in the old root");
            Assert.True(!Directory.Exists(Path.Combine(target, "Alpha")), "nothing left in the new folder");
        });

        t.AddLinux("projects: a rename the system refuses changes nothing (Linux: a library folder without write permission, L1)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            using var w = new World();
            var p = w.Engine.CreateProject("Mandalorian");
            File.SetUnixFileMode(w.Library, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try { Assert.Fails(ErrorCodes.ProjectRenameBlocked, () => w.Engine.RenameProject(p.Id, "Mando")); }
            finally { File.SetUnixFileMode(w.Library, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
            Assert.Equal("Mandalorian", w.Engine.GetProject(p.Id).Name, "name unchanged");
            Assert.True(Directory.Exists(w.Folder("Mandalorian")) && !Directory.Exists(w.Folder("Mando")), "folder unchanged");
        });

        t.AddLinux("projects: a permanent delete the system refuses leaves the project whole (Linux: a library folder without write permission, L1)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            using var w = new World();
            var p = w.Engine.CreateProject("Collinfurze");
            File.SetUnixFileMode(w.Library, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try { Assert.Fails(ErrorCodes.ProjectDeleteBlocked, () => w.Engine.DeleteProject(p.Id, permanent: true)); }
            finally { File.SetUnixFileMode(w.Library, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
            Assert.True(File.Exists(Path.Combine(w.Folder("Collinfurze"), ProjectStore.FileName)), "project database still there");
            Assert.Equal(p.Id, w.Engine.ListProjects().Single().Id, "still listed");
            Assert.Equal(1, Directory.GetDirectories(w.Library).Length, "no folder set aside");
        });

        t.AddLinux("library: a failed move within a volume puts every project back (Linux: a folder that cannot move, L1)", () =>
        {
            if (OperatingSystem.IsWindows()) return;
            using var w = new World();
            w.Engine.CreateProject("Alpha");
            w.Engine.CreateProject("Beta");
            var target = w.Temp.Sub("Nueva");
            // Linux moves a folder whose files are open, but not a folder without write permission to another parent (rename
            // must update its «..»), so Beta's move fails.
            var beta = w.Folder("Beta");
            File.SetUnixFileMode(beta, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                Assert.Fails(ErrorCodes.LibraryMoveFailed, () => w.Engine.ChangeLibrary(new LibraryChangeRequest(target, LibraryChangeMode.Move)));
            }
            finally
            {
                File.SetUnixFileMode(beta, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            Assert.Equal(w.Library, w.Engine.GetSettings().LibraryRoot, "root unchanged");
            Assert.True(Directory.Exists(w.Folder("Alpha")) && Directory.Exists(w.Folder("Beta")), "both projects back in the old root");
            Assert.True(!Directory.Exists(Path.Combine(target, "Alpha")), "nothing left in the new folder");
        });

        t.Add("folders: nesting is detected from a drive root", () =>
        {
            // L1: the same cases with Linux paths there («/» is the root of every path).
            var (root, clipper, library, a, ab) = OperatingSystem.IsWindows()
                ? (@"D:\", @"D:\Clipper", @"D:\Clipper\Biblioteca", @"D:\A", @"D:\AB")
                : ("/", "/media/Clipper", "/media/Clipper/Biblioteca", "/media/A", "/media/AB");
            Assert.True(Folders.Nested(root, clipper), "a folder inside a drive root");
            Assert.True(Folders.Nested(library, clipper), "a parent folder");
            Assert.True(!Folders.Nested(a, ab), "a sibling with a longer name is not nested");
        });
    }

    static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from)) File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
    }
}
