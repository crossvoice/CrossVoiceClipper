using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using Setup = CrossVoiceClipper.Tests.ExtractionTests.Setup;

namespace CrossVoiceClipper.Tests;

/// <summary>227 A: the Library ordered by a header. The rule each client orders with (Client/LibraryOrdering, which the web client's
/// library/order.ts copies), the project keeping its order through the Engine and the Host, and every read carrying it.</summary>
static class LibraryOrderTests
{
    static int _next;

    static ClipDto Clip(string text, string? voice = null, string? category = null, ClipState state = ClipState.Published, string[]? reasons = null,
        string? group = null, bool composed = false, string? categoryId = null) =>
        new($"c{++_next:000}", Guid.Empty, "", "", group is null ? ClipKind.Speech : ClipKind.Sound, 0, 1000, text, null,
            voice is null ? null : Guid.NewGuid(), voice, false, categoryId ?? category, category, group, state, reasons ?? [], "m", false, 1000,
            DateTimeOffset.UnixEpoch, Composed: composed);

    /// <summary>The texts of <paramref name="clips"/> ordered by <paramref name="column"/>, sounds named by their group.</summary>
    static List<string> Order(IReadOnlyList<ClipDto> clips, string column, bool descending) =>
        LibraryOrdering.Sort(clips, clips.Select(c => LibraryOrdering.KeyOf(c, column, c.SoundGroup ?? "")).ToList(), descending)
            .Select(c => c.Text.Length > 0 ? c.Text : c.SoundGroup!).ToList();

    public static void Register(TestRunner t)
    {
        t.Add("library order: a click goes from A to Z, from Z to A and back, and a project keeps only what it knows", () =>
        {
            var none = new LibraryOrderDto();
            var up = LibraryOrdering.Next(none, LibraryColumns.Character);
            Assert.True(up == new LibraryOrderDto(LibraryColumns.Character, false), $"first click: {up}");
            var down = LibraryOrdering.Next(up, LibraryColumns.Character);
            Assert.True(down == new LibraryOrderDto(LibraryColumns.Character, true), $"second click: {down}");
            Assert.True(LibraryOrdering.Next(down, LibraryColumns.Character) == none, "third click: «Más recientes primero»");
            Assert.True(LibraryOrdering.Next(down, LibraryColumns.State) == new LibraryOrderDto(LibraryColumns.State, false), "another column starts from A to Z");

            Assert.Equal("category:desc", ClipperEngine.WriteLibraryOrder(new LibraryOrderDto(LibraryColumns.Category, true)), "written");
            Assert.Equal("clip", ClipperEngine.WriteLibraryOrder(new LibraryOrderDto(LibraryColumns.Clip)), "written from A to Z");
            Assert.True(ClipperEngine.WriteLibraryOrder(new LibraryOrderDto()) is null && ClipperEngine.WriteLibraryOrder(new LibraryOrderDto("duration", true)) is null, "none, and an unknown column");
            Assert.True(ClipperEngine.ReadLibraryOrder("category:desc") == new LibraryOrderDto(LibraryColumns.Category, true), "read");
            Assert.True(ClipperEngine.ReadLibraryOrder("state") == new LibraryOrderDto(LibraryColumns.State, false), "read from A to Z");
            foreach (var stored in new[] { null, "", "duration", "duration:desc", ":desc", "Clip" })
                Assert.True(ClipperEngine.ReadLibraryOrder(stored) == none, $"«{stored}» is «Más recientes primero»");
        });

        t.Add("library order: Clip by its words without case, accents or what opens them, sounds after, ties as they were", () =>
        {
            Assert.Equal("aqui, rapido!", LibraryOrdering.Fold("¡Aquí, rápido!"), "folded");
            Assert.Equal("esta bien?»", LibraryOrdering.Fold("«¿Está bien?»"), "what opens it goes");
            Assert.Equal("40 seconds", LibraryOrdering.Fold("...40 seconds"), "a digit starts it");
            var clips = new List<ClipDto>
            {
                Clip("Yes, captain."), Clip("", group: "Risa"), Clip("¡Aquí, rápido!"), Clip("absolutely not."), Clip("", group: "Grito"),
                Clip("«Ábrelo ya»"), Clip("Yes, captain."), Clip("back to the shuttle"),
            };
            var up = Order(clips, LibraryColumns.Clip, false);
            Assert.True(up.SequenceEqual(["«Ábrelo ya»", "absolutely not.", "¡Aquí, rápido!", "back to the shuttle", "Yes, captain.", "Yes, captain.", "Grito", "Risa"]),
                "A to Z: " + string.Join(" | ", up));
            var down = Order(clips, LibraryColumns.Clip, true);
            Assert.True(down.SequenceEqual(["Yes, captain.", "Yes, captain.", "back to the shuttle", "¡Aquí, rápido!", "absolutely not.", "«Ábrelo ya»", "Risa", "Grito"]),
                "Z to A, the sounds still after: " + string.Join(" | ", down));
            // Two clips with the same words keep the order they had, in both directions.
            var same = LibraryOrdering.Sort(clips, clips.Select(c => LibraryOrdering.KeyOf(c, LibraryColumns.Clip, c.SoundGroup ?? "")).ToList(), true)
                .Where(c => c.Text == "Yes, captain.").Select(c => c.Id).ToList();
            Assert.True(same.SequenceEqual([clips[0].Id, clips[6].Id]), "ties keep their order");
        });

        t.Add("library order: Personaje and Categoría by name, what has none last in both directions", () =>
        {
            var clips = new List<ClipDto>
            {
                Clip("one", "Kael", "follow"), Clip("two", null, "effort"), Clip("three", "bix", null), Clip("four", "Capitana Vega", "hold"),
                Clip("five", "Doc Ruiz", null, categoryId: "retired"), Clip("six", "Álex", "yes"),
            };
            Assert.True(Order(clips, LibraryColumns.Character, false).SequenceEqual(["six", "three", "four", "five", "one", "two"]), "characters A to Z, «—» last");
            Assert.True(Order(clips, LibraryColumns.Character, true).SequenceEqual(["one", "five", "four", "three", "six", "two"]), "characters Z to A, «—» still last");
            // «Sin categoría» and «Categoría retirada» go last.
            Assert.True(Order(clips, LibraryColumns.Category, false).SequenceEqual(["two", "one", "four", "six", "three", "five"]), "categories A to Z");
            Assert.True(Order(clips, LibraryColumns.Category, true).SequenceEqual(["six", "four", "one", "two", "three", "five"]), "categories Z to A");
        });

        t.Add("library order: Estado puts the doubtful clips first, together by their reason, then the published and the rejected", () =>
        {
            var clips = new List<ClipDto>
            {
                Clip("published"), Clip("sound group", state: ClipState.Pending, reasons: [ClipReasons.SoundGroup]),
                Clip("rejected", state: ClipState.Rejected, reasons: [ClipReasons.Category]),
                Clip("category", state: ClipState.Pending, reasons: [ClipReasons.Category, ClipReasons.Voice]),
                Clip("no reason", state: ClipState.Pending), Clip("voice", state: ClipState.Pending, reasons: [ClipReasons.Voice]),
                Clip("composed", state: ClipState.Pending, composed: true), Clip("published too"),
                Clip("category too", state: ClipState.Pending, reasons: [ClipReasons.Category]),
            };
            var up = Order(clips, LibraryColumns.State, false);
            Assert.True(up.SequenceEqual(["voice", "category", "category too", "sound group", "composed", "no reason", "published", "published too", "rejected"]),
                "doubtful first, by the reason shown: " + string.Join(" | ", up));
            var down = Order(clips, LibraryColumns.State, true);
            Assert.True(down.SequenceEqual(["rejected", "published", "published too", "no reason", "composed", "sound group", "category", "category too", "voice"]),
                "published first, ties as they were: " + string.Join(" | ", down));
        });

        t.Add("library order: 70,000 clips are ordered by each column in well under a second", () =>
        {
            var random = new Random(225);
            string[] names = ["Kael", "Bix", "Capitana Vega", "Doc Ruiz", "Zoiberg", "Álex"];
            string[] categories = ["yes", "no", "help", "follow", "thanks", "hold", "retreat", "insult"];
            var clips = Enumerable.Range(0, 70_000).Select(i => Clip(
                i % 9 == 0 ? "" : $"«{(char)('a' + random.Next(26))}ínea {random.Next(100_000)} de prueba»", random.Next(10) == 0 ? null : names[random.Next(names.Length)],
                random.Next(12) == 0 ? null : categories[random.Next(categories.Length)], random.Next(4) == 0 ? ClipState.Pending : ClipState.Published,
                [ClipReasons.All[random.Next(ClipReasons.All.Count)]], i % 9 == 0 ? SoundGroups.All[random.Next(4)] : null)).ToList();
            foreach (var column in LibraryColumns.All)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var keys = clips.Select(c => LibraryOrdering.KeyOf(c, column, c.SoundGroup ?? "")).ToList();
                var keysMs = watch.Elapsed.TotalMilliseconds;
                var sorted = LibraryOrdering.Sort(clips, keys, descending: false);
                var sortMs = watch.Elapsed.TotalMilliseconds - keysMs;
                watch.Restart();
                LibraryOrdering.Sort(clips, keys, descending: true);
                var againMs = watch.Elapsed.TotalMilliseconds;
                Console.WriteLine($"    {column}: keys {keysMs:0} ms, ordered {sortMs:0} ms, the other way {againMs:0} ms");
                Assert.Equal(clips.Count, sorted.Count, "every clip");
                Assert.True(keysMs + sortMs < 1000 && againMs < 1000, $"{column}: {keysMs:0} + {sortMs:0} ms");
            }
        });

        t.Add("library order: the project keeps its order, every read of the Library carries it, and it stays after a restart", () =>
        {
            using var s = new Setup();
            s.English();
            s.MandoFile("ep1", ExtractionTests.MandoLines());
            s.Engine.StartExtraction(s.Project);
            s.WaitDone();
            var library = s.Engine.GetClips(s.Project);
            Assert.True(library.Clips.Count > 1 && library.Order == new LibraryOrderDto(), $"a new project is «Más recientes primero»: {library.Order}");
            var kept = s.Engine.SetLibraryOrder(s.Project, new LibraryOrderDto(LibraryColumns.Category, true));
            Assert.True(kept == new LibraryOrderDto(LibraryColumns.Category, true), $"kept: {kept}");
            Assert.Equal("category:desc", ProjectStore.ReadSetting(s.W.ProjectFolder, "library_order"), "in the project's settings");
            // The Engine's own order of the clips does not change: each client orders what it shows.
            var after = s.Engine.GetClips(s.Project);
            Assert.True(after.Order == kept && after.Clips.Select(c => c.Id).SequenceEqual(library.Clips.Select(c => c.Id)), "a whole read carries it");
            Assert.True(s.Engine.GetClipsSince(s.Project, after.Revision).Order == kept, "a read since a revision too");
            // A column the Library does not know is kept as none.
            Assert.True(s.Engine.SetLibraryOrder(s.Project, new LibraryOrderDto("duration", false)) == new LibraryOrderDto(), "unknown column");
            Assert.True(ProjectStore.ReadSetting(s.W.ProjectFolder, "library_order") is null, "nothing kept");
            s.Engine.SetLibraryOrder(s.Project, new LibraryOrderDto(LibraryColumns.State));
            s.W.Engine.ShutdownAsync().Wait();
            s.W.Engine = s.W.New();
            s.Engine.OpenProject(s.Project);
            Assert.True(s.Engine.GetClips(s.Project).Order == new LibraryOrderDto(LibraryColumns.State), "after a restart");
            Assert.True(s.Engine.SetLibraryOrder(s.Project, new LibraryOrderDto()) == new LibraryOrderDto(), "back to «Más recientes primero»");
            Assert.True(s.Engine.GetClips(s.Project).Order == new LibraryOrderDto(), "read back");
        });

        t.Add("host: the project's Library order over the named pipe (227 A)", async () =>
        {
            using var temp = new TempDir();
            var app = TestHost.Build(new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")) });
            await app.StartAsync();
            try
            {
                using var client = TestHost.Client(app);
                await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, temp.Sub("Biblioteca")));
                var project = await client.CreateProjectAsync("Mandalorian");
                Assert.True((await client.ClipsAsync(project.Id)).Order == new LibraryOrderDto(), "none yet");
                var kept = await client.SetLibraryOrderAsync(project.Id, new LibraryOrderDto(LibraryColumns.Character, true));
                Assert.True(kept == new LibraryOrderDto(LibraryColumns.Character, true), $"kept: {kept}");
                Assert.True((await client.ClipsAsync(project.Id)).Order == kept, "read with the Library");
                await Assert.FailsAsync(ErrorCodes.ProjectNotFound, () => client.SetLibraryOrderAsync(Guid.NewGuid(), new LibraryOrderDto(LibraryColumns.Clip)));
            }
            finally
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        });
    }
}
