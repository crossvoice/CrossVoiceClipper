using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Categories;
using CrossVoiceClipper.Engine.Infrastructure.Storage;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Slice S2 with D82 and D83: global category templates without versions, whose edits
/// reach their projects at once (D12, D70, D83), the built-in templates (D28, D71, D72), each
/// project's template and switches (D36), changing a project's template (D82), the audio override
/// (D14) and the processing defaults (D15, D19).</summary>
static class CategoryTests
{
    sealed class World : IDisposable
    {
        public readonly TempDir Temp = new();
        public readonly FakeRecycleBin Bin;
        public readonly ManualTime Time = new(new DateTimeOffset(2026, 11, 18, 10, 0, 0, TimeSpan.Zero));
        public ClipperEngine Engine;

        public World()
        {
            Bin = new FakeRecycleBin(Temp.Sub("bin"));
            Engine = New();
            Engine.CompleteFirstStart(new FirstStartRequest(Languages.Spanish, Library));
        }

        public string Data => Temp.Sub("data");
        public string Library => Temp.Sub("Biblioteca");
        public ClipperEngine New() => new(new EngineOptions { DataDirectory = Data, Time = Time, RecycleBin = Bin });

        /// <summary>A restart with another Clipper's built-in templates (D72).</summary>
        public ClipperEngine NewWith(params BuiltInTemplate[] builtIns) =>
            new(new EngineOptions { DataDirectory = Data, Time = Time, RecycleBin = Bin, BuiltInTemplates = builtIns });
        public void Dispose() => Temp.Dispose();

        /// <summary>A user template copied from Squire Boy.</summary>
        public TemplateDetailDto CopyOfSquireBoy(string name = "Tarkov PMC") =>
            Engine.CreateTemplate(new TemplateCreateRequest(name, BuiltInTemplates.SquireBoy));
    }

    const string GameCommunication = BuiltInTemplates.GameCommunication;
    const string SquireBoy = BuiltInTemplates.SquireBoy;

    static CategoryDto ByName(IEnumerable<CategoryDto> categories, string name) =>
        categories.FirstOrDefault(c => c.Name == name) ?? throw new Exception("category not found: " + name);

    static string Def(CategoryDto category) => TemplateContent.TextFor(category, Languages.Spanish).Definition;

    /// <summary>The built-in template <paramref name="id"/> as a later Clipper would ship it: its
    /// first category redefined, at <paramref name="version"/> counted from this Clipper's (2 is the next one,
    /// 3 the one after: I2 raised the shipped versions to 2).</summary>
    internal static BuiltInTemplate Bumped(string id, int version)
    {
        var builtIn = BuiltInTemplates.All.Single(b => b.Id == id);
        var actual = Shipped(id) + version - 1;
        var categories = builtIn.Categories.ToList();
        categories[0] = categories[0] with
        {
            Texts = new Dictionary<string, CategoryTextDto>
            {
                [Languages.Spanish] = new("Definición " + version, ["uno", "dos", "tres"], "Nada más."),
                [Languages.English] = new("Definition " + version, ["one", "two", "three"], "Nothing else."),
            },
        };
        return builtIn with { Version = actual, Categories = categories };
    }

    /// <summary>The version of a built-in template this Clipper ships.</summary>
    internal static int Shipped(string id) => BuiltInTemplates.All.Single(b => b.Id == id).Version;

    static BuiltInTemplate Unchanged(string id) => BuiltInTemplates.All.Single(b => b.Id == id);

    static int Count(ClipperEngine engine, string code) => engine.ReadDiagnostics().Count(e => e.Code == code);

    static IReadOnlyList<CategoryDto> Content(string data, string id) => new AppStore(data).GetTemplate(id)!.Categories;

    public static void Register(TestRunner t)
    {
        t.Add("templates: the built-in templates are complete and bilingual (D28, D43, D71)", () =>
        {
            var all = BuiltInTemplates.All;
            Assert.Equal(2, all.Count, "built-in templates");
            var game = all.Single(x => x.Id == GameCommunication);
            var squire = all.Single(x => x.Id == SquireBoy);
            Assert.Equal(18, game.Categories.Count, "Game communication categories");
            Assert.Equal(29, squire.Categories.Count, "Squire Boy categories");
            Assert.Equal("yes,no,help,insult,intimidate,sorry,laugh,thanks,friendl,retreat,hold,hello,follow,battle,respect,cry,scream,effort",
                string.Join(",", game.Categories.Select(c => c.Name)), "Game communication names and order (D28, D71)");
            Assert.Equal("Yes,No,Sorry,Thanks,Hello,Laugh,Welcome,Help,Confused", string.Join(",", squire.Categories.Where(c => c.Group == "Personal").Select(c => c.Name)), "Personal");
            Assert.Equal("Battlecry", string.Join(",", squire.Categories.Where(c => c.Group == "Independent").Select(c => c.Name)), "Independent");
            foreach (var template in all)
            {
                var names = template.Categories.Select(c => c.Name).ToList();
                Assert.True(names.Distinct(StringComparer.OrdinalIgnoreCase).Count() == names.Count, template.Name + ": unique names");
                foreach (var c in template.Categories)
                {
                    CategoryNames.ValidateCategory(c.Name);
                    Assert.True(CategoryKinds.All.Contains(c.Kind), $"{c.Name}: known kind");
                    Assert.True(c.Kind == CategoryKinds.Speech ? c.SoundGroups.Count == 0 : c.SoundGroups.Count > 0, $"{c.Name}: sound groups match the kind");
                    foreach (var language in new[] { Languages.Spanish, Languages.English })
                    {
                        Assert.True(c.Texts.TryGetValue(language, out var text), $"{c.Name}: {language} text");
                        Assert.True(text!.Definition.Length > 0 && text.Exclude.Length > 0 && text.Examples.Count == 3, $"{c.Name} ({language}): definition, exclusion and three examples");
                        // Exclusions describe; they never name another category (D70).
                        var named = names.Where(n => !(n == "no" && language == Languages.Spanish))
                            .Where(n => Regex.IsMatch(text.Exclude, @"(?<!\w)" + Regex.Escape(n) + @"(?!\w)", RegexOptions.IgnoreCase)).ToList();
                        Assert.True(named.Count == 0, $"{c.Name} ({language}): exclusion names {string.Join(", ", named)}");
                    }
                }
                // Every special sound group has a category (D71).
                foreach (var group in SoundGroups.All)
                    Assert.True(template.Categories.Any(c => c.SoundGroups.Contains(group)), $"{template.Name}: a category for {group}");
            }
        });

        t.Add("templates: the built-in templates are added once, and lost categories come back", () =>
        {
            using var w = new World();
            var list = w.Engine.ListTemplates();
            Assert.Equal("Game communication,Squire Boy", string.Join(",", list.Select(x => x.Name)), "built-in templates first");
            Assert.True(list.All(x => x is { BuiltIn: true, BuiltInUpdate: null, ProjectCount: 0 }), "built in, nothing waiting");
            Assert.Equal(18, list[0].CategoryCount, "Game communication count");
            w.Engine = w.New();
            Assert.Equal(1, w.Engine.ListTemplates().Count(x => x.Id == SquireBoy), "a restart adds nothing");
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "UPDATE templates SET content = '[]' WHERE id = 'squire-boy';");
            w.Engine = w.New();
            Assert.Equal(29, w.Engine.GetTemplate(SquireBoy).Categories.Count, "this Clipper's categories come back");
            Assert.True(w.Engine.ReadDiagnostics().Any(e => e.Code == EventCodes.BuiltInTemplateUpdated), "recorded in diagnostics");
        });

        t.Add("templates: an S1 application database upgrades with its settings and models", () =>
        {
            using var w = new World();
            var data = w.Temp.Sub("s1-data");
            Directory.CreateDirectory(data);
            using (var connection = new AppStore(data).OpenForTests())
            {
                SqliteStore.Migrate(connection, AppStore.Migrations.Where(m => m.Version <= 2).ToList(), "application");
                SqliteStore.Execute(connection, "INSERT INTO settings (key, value) VALUES ('language', 'es'), ('first_start_completed', 'true'), ('active_llm', 'imported-abc');");
                SqliteStore.Execute(connection, "INSERT INTO imported_llms (id, name, file_name, size_bytes, sha256, added_utc) VALUES ('imported-abc', 'Mío', 'm.gguf', 10, 'ab', '2026-11-18T10:00:00.0000000+00:00');");
            }
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = data, Time = w.Time, RecycleBin = w.Bin });
            using (var connection = new AppStore(data).OpenForTests())
                Assert.Equal(AppStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "migrated to the current schema");
            Assert.True(engine.GetSettings() is { Language: Languages.Spanish, FirstStartCompleted: true }, "settings kept");
            Assert.Equal(1, new AppStore(data).ListImportedLlms().Count, "imported model kept");
            Assert.Equal(2, engine.ListTemplates().Count, "built-in templates added");
        });

        t.Add("templates: a stored built-in name follows this Clipper's", () =>
        {
            using var w = new World();
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "UPDATE templates SET name = 'Old name' WHERE id = 'squire-boy';");
            w.Engine = w.New();
            Assert.Equal("Squire Boy", w.Engine.GetTemplate(SquireBoy).Summary.Name, "renamed back");
            Assert.Equal(29, w.Engine.GetTemplate(SquireBoy).Categories.Count, "its categories untouched");
        });

        t.Add("templates: built-in templates are edited, not renamed or deleted (D72)", () =>
        {
            using var w = new World();
            Assert.Fails(ErrorCodes.TemplateReadOnly, () => w.Engine.RenameTemplate(GameCommunication, "Otra"));
            Assert.Fails(ErrorCodes.TemplateReadOnly, () => w.Engine.DeleteTemplate(SquireBoy));
            var added = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", "Tactical"));
            Assert.True(added.Template.Summary.BuiltIn && added.Template.Categories.Any(c => c.Id == added.CategoryId), "the category is in the template at once (D83)");
            var defined = w.Engine.UpdateCategory(SquireBoy, added.CategoryId, new CategoryUpdateRequest(Definition: "Avisar de un scav.", Language: Languages.Spanish));
            Assert.Equal("Avisar de un scav.", Def(defined.Categories.Single(c => c.Id == added.CategoryId)), "and so is its definition");
            Assert.True(new AppStore(w.Data).GetTemplate(SquireBoy)!.BuiltInEdited, "marked as edited by the user");
            Assert.True(!new AppStore(w.Data).GetTemplate(GameCommunication)!.BuiltInEdited, "the other one is not");
            Assert.Fails(ErrorCodes.TemplateNotFound, () => w.Engine.GetTemplate("nope"));
        });

        t.Add("templates: a later Clipper's version applies on its own unless the user edited it (D72)", () =>
        {
            using var w = new World();
            // The user edits Squire Boy; Game communication stays untouched. A project follows Squire Boy.
            var scav = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", null));
            w.Engine.UpdateCategory(SquireBoy, scav.CategoryId, new CategoryUpdateRequest(Definition: "Avisar de un scav.", Language: Languages.Spanish));
            var project = w.Engine.CreateProject("Collin", SquireBoy);

            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 2));
            var game = w.Engine.GetTemplate(GameCommunication);
            Assert.True(game.Summary.BuiltInUpdate is null, "unedited: applied on its own");
            Assert.Equal("Definición 2", Def(game.Categories[0]), "with the new content");
            var squire = w.Engine.GetTemplate(SquireBoy);
            Assert.Equal(Bumped(SquireBoy, 2).Version, squire.Summary.BuiltInUpdate, "edited: waits for the user's choice");
            Assert.True(squire.Categories.Any(c => c.Name == "Scav"), "the user's categories stay");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateAvailable), "recorded once");
            var applied = Count(w.Engine, EventCodes.BuiltInTemplateUpdated);

            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 2));
            Assert.Equal(Bumped(SquireBoy, 2).Version, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "still waiting after a restart");
            Assert.Equal(applied, Count(w.Engine, EventCodes.BuiltInTemplateUpdated), "the same Clipper version is not applied twice");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateAvailable), "not recorded again");

            // «Usar la de Clipper»: Clipper's categories replace the user's, in the project too.
            var accepted = w.Engine.AcceptBuiltInUpdate(SquireBoy);
            Assert.True(accepted.Summary.BuiltInUpdate is null, "nothing waits");
            Assert.True(accepted.Categories.All(c => c.Name != "Scav"), "Clipper's categories");
            Assert.Equal("Definición 2", Def(accepted.Categories[0]), "Clipper's new content");
            Assert.True(w.Engine.GetProjectCategories(project.Id).Categories.All(c => c.Category.Name != "Scav"), "the project follows (D83)");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateAccepted), "accepted recorded");

            // Accepted and not edited again: Clipper's next version applies on its own.
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 3));
            var third = w.Engine.GetTemplate(SquireBoy);
            Assert.True(third.Summary.BuiltInUpdate is null && Def(third.Categories[0]) == "Definición 3", "version 3 of Clipper applied");

            // «Mantener la mía»: the user's edits stay, and the next Clipper version asks again.
            var yes = third.Categories[0].Id;
            w.Engine.UpdateCategory(SquireBoy, yes, new CategoryUpdateRequest(Definition: "La mía.", Language: Languages.Spanish));
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 4));
            Assert.Equal(Bumped(SquireBoy, 4).Version, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "an edit makes it wait");
            var kept = w.Engine.KeepBuiltInEdits(SquireBoy);
            Assert.True(kept.Summary.BuiltInUpdate is null, "kept");
            Assert.Equal("La mía.", Def(kept.Categories[0]), "the user's text");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateKept), "kept recorded");
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 4));
            Assert.Equal(null, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "the same Clipper version does not ask again");
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 5));
            Assert.Equal(Bumped(SquireBoy, 5).Version, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "a later one asks again");
            var nothing = w.Engine.AcceptBuiltInUpdate(GameCommunication);
            Assert.True(nothing.Summary.BuiltInUpdate is null && Def(nothing.Categories[0]) == "Definición 2", "accepting with nothing pending changes nothing");
        });

        t.Add("templates: a built-in template changed back to Clipper's is unedited again (D72)", () =>
        {
            using var w = new World();
            // An added category, then removed: the content is Clipper's again.
            var scav = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", null)).CategoryId;
            Assert.True(new AppStore(w.Data).GetTemplate(SquireBoy)!.BuiltInEdited, "edited while it differs");
            w.Engine.RemoveCategory(SquireBoy, scav);
            Assert.True(!new AppStore(w.Data).GetTemplate(SquireBoy)!.BuiltInEdited, "unedited once it is Clipper's again");
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 2));
            Assert.Equal("Definición 2", Def(w.Engine.GetTemplate(SquireBoy).Categories[0]), "a later version applies on its own");

            // Waiting, then the edits go: the content of the version applied before is not kept, so
            // Clipper cannot tell, and the user still chooses.
            scav = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", null)).CategoryId;
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 3));
            Assert.Equal(Bumped(SquireBoy, 3).Version, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "waiting for version 3");
            w.Engine.RemoveCategory(SquireBoy, scav);
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 3));
            Assert.Equal(Bumped(SquireBoy, 3).Version, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "still the user's choice after a restart");
            var applied = w.Engine.AcceptBuiltInUpdate(SquireBoy);
            Assert.True(applied.Summary.BuiltInUpdate is null && Def(applied.Categories[0]) == "Definición 3", "taken when the user chooses it");
            Assert.True(!new AppStore(w.Data).GetTemplate(SquireBoy)!.BuiltInEdited, "and unedited from then on");
        });

        t.Add("templates: a built-in version and its state are written in one statement (review of D72)", () =>
        {
            using var w = new World();
            // The state write fails: the categories may not change without it.
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "CREATE TRIGGER refuse_state BEFORE UPDATE OF builtin_version ON templates BEGIN SELECT RAISE(ABORT, 'refused'); END;");
            var failed = false;
            try { new AppStore(w.Data).ApplyBuiltIn(SquireBoy, Bumped(SquireBoy, 2).Categories, Bumped(SquireBoy, 2).Version, w.Time.GetUtcNow()); }
            catch (ClipperException) { failed = true; }
            Assert.True(failed, "the write fails");
            var row = new AppStore(w.Data).GetTemplate(SquireBoy)!;
            Assert.True(row.BuiltInVersion == Shipped(SquireBoy) && row is { BuiltInPending: null, BuiltInEdited: false } && Def(row.Categories[0]) != "Definición 2", "categories and state unchanged");
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "DROP TRIGGER refuse_state;");
            new AppStore(w.Data).ApplyBuiltIn(SquireBoy, Bumped(SquireBoy, 2).Categories, Bumped(SquireBoy, 2).Version, w.Time.GetUtcNow());
            var written = new AppStore(w.Data).GetTemplate(SquireBoy)!;
            Assert.True(written.BuiltInVersion == Shipped(SquireBoy) + 1 && Def(written.Categories[0]) == "Definición 2", "written whole once allowed");
        });

        t.Add("templates: a group alone is not a change (D74)", () =>
        {
            var squire = Unchanged(SquireBoy).Categories;
            var regrouped = squire.Select(c => c with { Group = null }).ToList();
            Assert.True(TemplateContent.SameContent(squire, regrouped), "same content without groups");
            Assert.True(TemplateContent.SameContent(squire, squire.Reverse().ToList()), "order alone is not a change");
            Assert.True(!TemplateContent.SameContent(squire, squire.Skip(1).ToList()), "a missing category is");
        });

        t.Add("templates: built-in content never changes without a new version (D72)", () =>
        {
            // Sync compares versions only: changed content under the same version would never reach
            // existing databases. Raise the version in tools/categories/build_builtin.py and pin the
            // new hash here.
            var pins = new Dictionary<string, string>
            {
                ["game-communication@1"] = "310B4CE6499E9D16E6F866C0EC0F0720FD5793C75E1547CA01BE36F4B168B6F2",
                ["squire-boy@1"] = "6C048F06A413C03184F9AB161A14FC5E8641705C5536B586BC31F97F83386EC3",
                // I2: every one of the 30 languages.
                ["game-communication@2"] = "168E71234C2D4C1425B4000ED6FD56645EB239C2FC4180B13341322A8DA3F9EC",
                ["squire-boy@2"] = "20B157C19CD92A042C1B027EC1D41D6655B438EC2178CB8F09CD654F7BF202D2",
            };
            foreach (var b in BuiltInTemplates.All)
            {
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ContentJson.Write(b.Categories))));
                Assert.True(pins.TryGetValue($"{b.Id}@{b.Version}", out var pinned), $"{b.Id}@{b.Version}: no pinned hash; pin {hash}");
                Assert.Equal(pinned, hash, $"{b.Id}@{b.Version}: content changed without a new version");
            }
        });

        t.Add("templates: an S2 database before D72 keeps its built-in templates current", () =>
        {
            using var w = new World();
            var data = w.Temp.Sub("s2-data");
            Directory.CreateDirectory(data);
            using (var connection = new AppStore(data).OpenForTests())
            {
                SqliteStore.Migrate(connection, AppStore.Migrations.Where(m => m.Version <= 3).ToList(), "application");
                foreach (var b in BuiltInTemplates.All)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = "INSERT INTO templates (id, name, built_in, based_on, created_utc) VALUES ($id, $name, 1, NULL, '2026-11-18T10:00:00.0000000+00:00');" +
                        "INSERT INTO template_versions (template_id, version, content, published_utc) VALUES ($id, 1, $content, '2026-11-18T10:00:00.0000000+00:00');";
                    command.Parameters.AddWithValue("$id", b.Id);
                    command.Parameters.AddWithValue("$name", b.Name);
                    command.Parameters.AddWithValue("$content", ContentJson.Write(b.Categories));
                    command.ExecuteNonQuery();
                }
            }
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = data, Time = w.Time, RecycleBin = w.Bin });
            using (var connection = new AppStore(data).OpenForTests())
                Assert.Equal(AppStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "migrated");
            Assert.True(engine.ListTemplates().All(x => x is { BuiltIn: true, BuiltInUpdate: null }), "nothing to choose");
            engine = new ClipperEngine(new EngineOptions { DataDirectory = data, Time = w.Time, RecycleBin = w.Bin, BuiltInTemplates = [Bumped(SquireBoy, 2), Unchanged(GameCommunication)] });
            var squire = engine.GetTemplate(SquireBoy);
            Assert.True(squire.Summary.BuiltInUpdate is null && Def(squire.Categories[0]) == "Definición 2", "unedited: the later version applies on its own");
        });

        t.Add("templates: versions and drafts become each template's current categories (D83)", () =>
        {
            using var w = new World();
            var data = w.Temp.Sub("s3-data");
            Directory.CreateDirectory(data);
            static string Json(IEnumerable<CategoryDto> categories) => ContentJson.Write(categories.ToList());
            var game = Unchanged(GameCommunication).Categories;
            var squire = Unchanged(SquireBoy).Categories;
            var mine = squire.Take(3).ToList();
            var draft = squire.Take(4).ToList();
            using (var connection = new AppStore(data).OpenForTests())
            {
                SqliteStore.Migrate(connection, AppStore.Migrations.Where(m => m.Version <= 4).ToList(), "application");
                using var command = connection.CreateCommand();
                // Game communication: the user published version 2 over Clipper's 1. Squire Boy: Clipper's
                // only. A user template: versions 1 and 2, and a draft over version 2.
                command.CommandText = """
                    INSERT INTO templates (id, name, built_in, based_on, created_utc, builtin_version, builtin_base, builtin_pending) VALUES
                        ('game-communication', 'Game communication', 1, NULL, '2026-11-18T10:00:00.0000000+00:00', 1, 1, 2),
                        ('squire-boy', 'Squire Boy', 1, NULL, '2026-11-18T10:00:00.0000000+00:00', 1, 1, NULL),
                        ('mine', 'Mía', 0, 'Squire Boy', '2026-11-18T11:00:00.0000000+00:00', NULL, NULL, NULL);
                    INSERT INTO template_versions (template_id, version, content, published_utc) VALUES
                        ('game-communication', 1, $game, '2026-11-18T10:00:00.0000000+00:00'),
                        ('game-communication', 2, $game2, '2026-11-18T12:00:00.0000000+00:00'),
                        ('squire-boy', 1, $squire, '2026-11-18T10:00:00.0000000+00:00'),
                        ('mine', 1, $mine1, '2026-11-18T11:00:00.0000000+00:00'),
                        ('mine', 2, $mine, '2026-11-18T11:30:00.0000000+00:00');
                    INSERT INTO template_drafts (template_id, base_version, content, updated_utc) VALUES
                        ('mine', 2, $draft, '2026-11-18T13:00:00.0000000+00:00'),
                        ('squire-boy', 1, $squireDraft, '2026-11-18T14:00:00.0000000+00:00');
                    """;
                command.Parameters.AddWithValue("$game", Json(game));
                command.Parameters.AddWithValue("$game2", Json(game.Skip(1)));
                command.Parameters.AddWithValue("$squire", Json(squire));
                command.Parameters.AddWithValue("$mine1", Json(squire.Take(2)));
                command.Parameters.AddWithValue("$mine", Json(mine));
                command.Parameters.AddWithValue("$draft", Json(draft));
                command.Parameters.AddWithValue("$squireDraft", Json(squire.Skip(1)));
                command.ExecuteNonQuery();
            }
            var engine = new ClipperEngine(new EngineOptions { DataDirectory = data, Time = w.Time, RecycleBin = w.Bin });
            using (var connection = new AppStore(data).OpenForTests())
            {
                Assert.Equal(AppStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "migrated");
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('template_versions', 'template_drafts');";
                Assert.Equal(0L, (long)command.ExecuteScalar()!, "no versions or drafts left");
            }
            Assert.Equal(4, engine.GetTemplate("mine").Categories.Count, "a draft's content is the template's");
            Assert.Equal("Squire Boy", engine.GetTemplate("mine").Summary.BasedOn, "with its origin");
            Assert.Equal(17, engine.GetTemplate(GameCommunication).Categories.Count, "the user's latest version");
            Assert.True(new AppStore(data).GetTemplate(GameCommunication)!.BuiltInEdited, "a version the user published is an edit");
            Assert.Equal(2, engine.GetTemplate(GameCommunication).Summary.BuiltInUpdate, "a waiting Clipper version is carried");
            Assert.True(new AppStore(data).GetTemplate(SquireBoy)!.BuiltInEdited, "a draft is an edit");
            Assert.Equal(28, engine.GetTemplate(SquireBoy).Categories.Count, "and its content is the template's");
            engine = new ClipperEngine(new EngineOptions { DataDirectory = data, Time = w.Time, RecycleBin = w.Bin, BuiltInTemplates = [Bumped(GameCommunication, 2), Bumped(SquireBoy, 2)] });
            Assert.Equal(Bumped(SquireBoy, 2).Version, engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "an edited one waits for the user");
        });

        t.Add("suggestions: the prototype's 50 suggestions, bilingual and valid (D73)", () =>
        {
            var all = CategorySuggestions.All;
            Assert.Equal(6, all.Groups.Count, "groups");
            Assert.Equal(50, all.Suggestions.Count, "suggestions");
            Assert.True(all.Suggestions.Select(x => x.Id).Distinct().Count() == 50, "unique ids");
            Assert.True(all.Suggestions.Select(x => x.Name.ToLowerInvariant()).Distinct().Count() == 50, "unique names");
            foreach (var x in all.Suggestions)
            {
                CategoryNames.ValidateCategory(x.Name);
                Assert.True(all.Groups.Any(g => g.Id == x.Group), $"{x.Id}: known group");
                Assert.True(CategoryKinds.All.Contains(x.Kind) && (x.Kind == CategoryKinds.Speech ? x.SoundGroups.Count == 0 : x.SoundGroups.Count > 0), $"{x.Id}: kind and sounds");
                Assert.True(x.SoundGroups.All(g => SoundGroups.All.Contains(g)), $"{x.Id}: known sounds");
                foreach (var language in new[] { Languages.Spanish, Languages.English })
                {
                    Assert.True(x.Label.TryGetValue(language, out var label) && label.Length > 0, $"{x.Id}: {language} label");
                    Assert.True(x.Texts.TryGetValue(language, out var text) && text.Definition.Length > 0 && text.Exclude.Length > 0 && text.Examples.Count == 3, $"{x.Id}: {language} texts");
                }
            }
            Assert.True(all.Suggestions.Single(x => x.Id == "laugh") is { Kind: CategoryKinds.Sound } laugh && laugh.SoundGroups.SequenceEqual([SoundGroups.Laughter]), "laugh is a laughter sound");
        });

        t.Add("suggestions: «Usar» fills a category with both languages; names stay unique (D73)", () =>
        {
            using var w = new World();
            var mine = w.Engine.CreateTemplate(new TemplateCreateRequest("Mía", null)).Summary.Id;
            var added = w.Engine.AddCategory(mine, new CategoryAddRequest("Nueva", null));
            var suggestion = CategorySuggestions.All.Suggestions.Single(x => x.Id == "laugh");
            var filled = w.Engine.ApplySuggestion(mine, added.CategoryId, suggestion.Id);
            var category = filled.Categories.Single(c => c.Id == added.CategoryId);
            Assert.True(category is { Name: "Laugh", Kind: CategoryKinds.Sound }, "name and kind from the suggestion");
            Assert.True(category.Texts.ContainsKey(Languages.Spanish) && category.Texts.ContainsKey(Languages.English), "bilingual texts");
            Assert.Equal(suggestion.Texts[Languages.English].Definition, category.Texts[Languages.English].Definition, "English definition");
            var other = w.Engine.AddCategory(mine, new CategoryAddRequest("Otra", null));
            Assert.Fails(ErrorCodes.CategoryNameTaken, () => w.Engine.ApplySuggestion(mine, other.CategoryId, suggestion.Id));
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.ApplySuggestion(mine, other.CategoryId, "nope"));
            Assert.Fails(ErrorCodes.CategoryNotFound, () => w.Engine.ApplySuggestion(mine, "nope", "yes"));
            // A built-in template takes suggestions too (D72).
            var game = w.Engine.AddCategory(GameCommunication, new CategoryAddRequest("Nueva", null));
            Assert.True(w.Engine.ApplySuggestion(GameCommunication, game.CategoryId, "goodbye").Categories.Any(c => c.Name == "Goodbye"), "in a built-in template");
        });

        t.Add("templates: a copy has its own name and the same categories; names are unique", () =>
        {
            using var w = new World();
            var copy = w.CopyOfSquireBoy();
            Assert.True(!copy.Summary.BuiltIn && copy.Summary.BuiltInUpdate is null, "a user template");
            Assert.Equal("Squire Boy", copy.Summary.BasedOn, "based on");
            Assert.Equal(29, copy.Categories.Count, "categories copied");
            Assert.True(copy.Categories.Select(c => c.Id).SequenceEqual(w.Engine.GetTemplate(SquireBoy).Categories.Select(c => c.Id)), "same category identities");
            Assert.Fails(ErrorCodes.TemplateNameTaken, () => w.Engine.CreateTemplate(new TemplateCreateRequest("squire boy", null)));
            var other = w.Engine.CreateTemplate(new TemplateCreateRequest("Otra", null)).Summary.Id;
            Assert.Fails(ErrorCodes.TemplateNameTaken, () => w.Engine.RenameTemplate(other, "TARKOV pmc "));
            Assert.Fails(ErrorCodes.TemplateNameEmpty, () => w.Engine.CreateTemplate(new TemplateCreateRequest("  ", null)));
            Assert.Fails(ErrorCodes.TemplateNameTooLong, () => w.Engine.CreateTemplate(new TemplateCreateRequest(new string('a', 61), null)));
            var renamed = w.Engine.RenameTemplate(copy.Summary.Id, "Tarkov · PMC");
            Assert.Equal("Tarkov · PMC", renamed.Summary.Name, "renamed");
            Assert.Equal(0, w.Engine.ListTemplates().Single(x => x.Id == copy.Summary.Id).ProjectCount, "no project yet");
            var project = w.Engine.CreateProject("Uno", copy.Summary.Id);
            Assert.Equal(1, w.Engine.ListTemplates().Single(x => x.Id == copy.Summary.Id).ProjectCount, "the new project is counted");
            Assert.Equal("Tarkov · PMC", w.Engine.GetProject(project.Id).Template!.Name, "the project shows the template's name");
            w.Engine.RenameTemplate(copy.Summary.Id, "Tarkov");
            Assert.Equal("Tarkov", w.Engine.GetProject(project.Id).Template!.Name, "and follows a rename");
        });

        t.Add("templates: an empty template is used by no project until it has a category", () =>
        {
            using var w = new World();
            var empty = w.Engine.CreateTemplate(new TemplateCreateRequest("Mía", null));
            Assert.True(empty.Categories.Count == 0 && empty.Summary.BasedOn is null, "no categories");
            var failure = Assert.Fails(ErrorCodes.TemplateEmpty, () => w.Engine.CreateProject("P", empty.Summary.Id));
            Assert.Equal("Mía", failure.Args["name"], "names the template");
            var old = w.Engine.CreateProject("Antiguo");
            Assert.Fails(ErrorCodes.TemplateEmpty, () => w.Engine.SetProjectTemplate(old.Id, empty.Summary.Id));
            // A category still being written counts: classification leaves it out until it is complete.
            var added = w.Engine.AddCategory(empty.Summary.Id, new CategoryAddRequest("Grito", null));
            Assert.Equal(CategoryTexts.Own, added.Template.Categories[0].Texts.Keys.Single(), "the user's own text");
            var project = w.Engine.CreateProject("P", empty.Summary.Id);
            Assert.True(project.Template is { CategoryCount: 1, EnabledCount: 1 }, "usable with one category");
            Assert.Equal(empty.Summary.Id, w.Engine.SuggestedTemplateId(), "proposed next once it has categories");
        });

        t.Add("templates: edits apply at once, to the template and its projects (D83)", () =>
        {
            using var w = new World();
            var id = w.CopyOfSquireBoy().Summary.Id;
            var project = w.Engine.CreateProject("Escape from Tarkov", id);
            var yes = ByName(w.Engine.GetTemplate(id).Categories, "Yes");
            var changed = w.Engine.UpdateCategory(id, yes.Id, new CategoryUpdateRequest(Exclude: "Nada más.", Language: Languages.Spanish));
            var newYes = ByName(changed.Categories, "Yes");
            Assert.Equal(CategoryTexts.Own, newYes.Texts.Keys.Single(), "an edited built-in text becomes the user's own (D70)");
            Assert.Equal(yes.Texts[Languages.Spanish].Definition, newYes.Texts[CategoryTexts.Own].Definition, "starting from the language the user sees");
            var inProject = w.Engine.GetProjectCategories(project.Id).Categories.Single(c => c.Category.Id == yes.Id).Category;
            Assert.Equal("Nada más.", TemplateContent.TextFor(inProject, Languages.Spanish).Exclude, "the project sees the edit at once");
            w.Engine.UpdateCategory(id, yes.Id, new CategoryUpdateRequest(Name: "Aye"));
            Assert.True(w.Engine.GetProjectCategories(project.Id).Categories.Any(c => c.Category.Name == "Aye"), "and the rename");

            var stamp = new AppStore(w.Data).GetTemplate(id)!;
            var bye = ByName(changed.Categories, "Bye");
            var sameText = w.Engine.UpdateCategory(id, bye.Id, new CategoryUpdateRequest(Definition: bye.Texts[Languages.Spanish].Definition, Language: Languages.Spanish));
            Assert.True(ByName(sameText.Categories, "Bye").Texts.ContainsKey(Languages.English), "retyping the same text keeps it bilingual");
            w.Engine.UpdateCategory(id, bye.Id, new CategoryUpdateRequest(Group: "Personal"));
            var back = w.Engine.UpdateCategory(id, bye.Id, new CategoryUpdateRequest(Group: "Emote"));
            Assert.True(TemplateContent.SameContent(stamp.Categories, back.Categories), "a move to another group and back changes no content");

            var removed = w.Engine.RemoveCategory(id, bye.Id);
            Assert.True(removed.Categories.All(c => c.Id != bye.Id), "Bye removed from the template");
            var after = w.Engine.GetProjectCategories(project.Id);
            Assert.True(after.Categories.All(c => c.Category.Id != bye.Id) && after.Template is { CategoryCount: 28, EnabledCount: 28 }, "and from the project");
            Assert.Fails(ErrorCodes.CategoryNotFound, () => w.Engine.RemoveCategory(id, bye.Id));
        });

        t.Add("templates: a template that projects use keeps one category; removals are recorded (review of D83, M1, L7)", () =>
        {
            using var w = new World();
            var id = w.Engine.CreateTemplate(new TemplateCreateRequest("Una", null)).Summary.Id;
            var uno = w.Engine.AddCategory(id, new CategoryAddRequest("uno", null)).CategoryId;
            var project = w.Engine.CreateProject("P", id);
            var failure = Assert.Fails(ErrorCodes.TemplateLastCategory, () => w.Engine.RemoveCategory(id, uno));
            Assert.Equal("Una", failure.Args["name"], "names the template");
            Assert.True(w.Engine.GetProject(project.Id).Template is { CategoryCount: 1, EnabledCount: 1 }, "the project keeps it");
            var dos = w.Engine.AddCategory(id, new CategoryAddRequest("dos", null)).CategoryId;
            w.Engine.RemoveCategory(id, uno);
            Assert.True(w.Engine.ReadDiagnostics().Any(e => e.Code == EventCodes.TemplateCategoryRemoved && e.Args["name"] == "uno" && e.Args["template"] == "Una"), "the removal recorded");
            w.Engine.SetProjectTemplate(project.Id, GameCommunication);
            Assert.Equal(0, w.Engine.RemoveCategory(id, dos).Categories.Count, "unused, a template can be emptied");
        });

        t.Add("templates: category names and groups follow their rules", () =>
        {
            using var w = new World();
            var id = w.CopyOfSquireBoy().Summary.Id;
            Assert.Fails(ErrorCodes.CategoryNameTaken, () => w.Engine.AddCategory(id, new CategoryAddRequest("enemy", "Tactical")));
            Assert.Fails(ErrorCodes.CategoryNameInvalid, () => w.Engine.AddCategory(id, new CategoryAddRequest("a/b", null)));
            Assert.Fails(ErrorCodes.CategoryNameInvalid, () => w.Engine.AddCategory(id, new CategoryAddRequest("Fin.", null)));
            Assert.Fails(ErrorCodes.CategoryNameEmpty, () => w.Engine.AddCategory(id, new CategoryAddRequest(" ", null)));
            Assert.Fails(ErrorCodes.CategoryNameTooLong, () => w.Engine.AddCategory(id, new CategoryAddRequest(new string('x', 41), null)));
            var scav = w.Engine.AddCategory(id, new CategoryAddRequest("Scav", "tactical"));
            var list = scav.Template.Categories.ToList();
            var at = list.FindIndex(c => c.Id == scav.CategoryId);
            Assert.Equal("Tactical", list[at].Group, "joins the group as it is spelled");
            Assert.Equal("Someone died", list[at - 1].Name, "at the end of its group");
            var sit = ByName(list, "Sit");
            var moved = w.Engine.UpdateCategory(id, sit.Id, new CategoryUpdateRequest(Group: "Personal")).Categories.ToList();
            Assert.Equal("Sit", moved[moved.FindLastIndex(c => c.Group == "Personal")].Name, "a category that changes group goes to its end");
            var own = w.Engine.UpdateCategory(id, sit.Id, new CategoryUpdateRequest(Group: "Descanso")).Categories;
            Assert.Equal("Descanso", ByName(own, "Sit").Group, "a new group is just a name");
            var none = w.Engine.UpdateCategory(id, sit.Id, new CategoryUpdateRequest(Group: "", Kind: CategoryKinds.SpeechOrSound, SoundGroups: [SoundGroups.SighsEffort, "laughter"])).Categories;
            var item = ByName(none, "Sit");
            Assert.True(item.Group is null && item.Kind == CategoryKinds.SpeechOrSound, "no group, phrase or sound");
            Assert.Equal("laughter,sighsEffort", string.Join(",", item.SoundGroups), "sound groups in their fixed order");
            Assert.Equal(0, ByName(w.Engine.UpdateCategory(id, sit.Id, new CategoryUpdateRequest(Kind: CategoryKinds.Speech)).Categories, "Sit").SoundGroups.Count, "a phrase has no sounds");
            Assert.Equal(0, ByName(w.Engine.UpdateCategory(id, sit.Id, new CategoryUpdateRequest(Kind: CategoryKinds.Speech, SoundGroups: [SoundGroups.Laughter])).Categories, "Sit").SoundGroups.Count, "not even sent together with sounds");
            Assert.Fails(ErrorCodes.CategoryNameInvalid, () => w.Engine.AddCategory(id, new CategoryAddRequest("CON", null)));
            Assert.Fails(ErrorCodes.CategoryNameInvalid, () => w.Engine.AddCategory(id, new CategoryAddRequest("com1.x", null)));
            Assert.Fails(ErrorCodes.CategoryNotFound, () => w.Engine.UpdateCategory(id, "nope", new CategoryUpdateRequest(Name: "x")));
            Assert.Fails(ErrorCodes.InvalidRequest, () => w.Engine.UpdateCategory(id, sit.Id, new CategoryUpdateRequest(Kind: "music")));
        });

        t.Add("projects: a project follows its template with its own switches (D36, D83)", () =>
        {
            using var w = new World();
            Assert.Equal(GameCommunication, w.Engine.SuggestedTemplateId(), "Game communication is proposed first");
            var project = w.Engine.CreateProject("Collinfurze", SquireBoy);
            Assert.True(project.Template is { TemplateId: SquireBoy, CategoryCount: 29, EnabledCount: 29, TemplateDeleted: false }, "the template, all on");
            Assert.Equal("Squire Boy", project.Template!.Name, "template name");
            Assert.Equal(SquireBoy, w.Engine.SuggestedTemplateId(), "the last template used is proposed next");
            var categories = w.Engine.GetProjectCategories(project.Id);
            Assert.True(categories.Categories.Count == 29 && categories.Categories.All(c => c.Enabled), "29 switches on");
            var sit = ByName(categories.Categories.Select(c => c.Category), "Sit");
            var off = w.Engine.SetCategoryEnabled(project.Id, sit.Id, false);
            Assert.Equal(28, off.Template!.EnabledCount, "one off");
            var renamed = w.Engine.RenameProject(project.Id, "Collin");
            Assert.Equal(28, renamed.Template!.EnabledCount, "the switches move with the folder");
            Assert.Equal(28, w.Engine.ListProjects().Single().Template!.EnabledCount, "listed with its template");

            // A category added to the template starts on; one removed goes; the switches stay.
            var scav = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", null)).CategoryId;
            var grown = w.Engine.GetProjectCategories(project.Id);
            Assert.True(grown.Categories.Single(c => c.Category.Id == scav).Enabled && grown.Template is { CategoryCount: 30, EnabledCount: 29 }, "Scav on, Sit still off");
            var whinging = ByName(grown.Categories.Select(c => c.Category), "Whinging");
            w.Engine.RemoveCategory(SquireBoy, whinging.Id);
            Assert.True(w.Engine.GetProject(project.Id).Template is { CategoryCount: 29, EnabledCount: 28 }, "Whinging gone");

            Assert.Equal(29, w.Engine.EnableAllCategories(project.Id).Template!.EnabledCount, "all on again");
            Assert.Fails(ErrorCodes.CategoryNotFound, () => w.Engine.SetCategoryEnabled(project.Id, "nope", true));
            Assert.Fails(ErrorCodes.TemplateNotFound, () => w.Engine.CreateProject("Otro", "nope"));
        });

        t.Add("projects: at least one category stays on", () =>
        {
            using var w = new World();
            var id = w.Engine.CreateTemplate(new TemplateCreateRequest("Dos", null)).Summary.Id;
            foreach (var name in new[] { "uno", "dos" })
            {
                var added = w.Engine.AddCategory(id, new CategoryAddRequest(name, null));
                w.Engine.UpdateCategory(id, added.CategoryId, new CategoryUpdateRequest(Definition: "Algo."));
            }
            var project = w.Engine.CreateProject("P", id);
            var ids = w.Engine.GetProjectCategories(project.Id).Categories.Select(c => c.Category.Id).ToList();
            w.Engine.SetCategoryEnabled(project.Id, ids[0], false);
            Assert.Fails(ErrorCodes.ProjectLastCategory, () => w.Engine.SetCategoryEnabled(project.Id, ids[1], false));
            Assert.True(w.Engine.GetProjectCategories(project.Id).Categories[1].Enabled, "the last one is still on");
            Assert.Equal(1, w.Engine.SetCategoryEnabled(project.Id, ids[0], false).Template!.EnabledCount, "switching off an off category changes nothing");
        });

        t.Add("projects: a project left with none of its categories on gets all of them on (D83)", () =>
        {
            using var w = new World();
            var id = w.Engine.CreateTemplate(new TemplateCreateRequest("Dos", null)).Summary.Id;
            var uno = w.Engine.AddCategory(id, new CategoryAddRequest("uno", null)).CategoryId;
            var dos = w.Engine.AddCategory(id, new CategoryAddRequest("dos", null)).CategoryId;
            var project = w.Engine.CreateProject("P", id);
            w.Engine.SetCategoryEnabled(project.Id, dos, false);
            w.Engine.RemoveCategory(id, uno);
            var left = w.Engine.GetProjectCategories(project.Id);
            Assert.True(left.Categories.Single().Enabled && left.Template is { EnabledCount: 1 }, "the only category left is on");
            var tres = w.Engine.AddCategory(id, new CategoryAddRequest("tres", null)).CategoryId;
            var grown = w.Engine.GetProjectCategories(project.Id);
            Assert.True(grown.Categories.All(c => c.Enabled), "a category added later does not switch it off again");
            Assert.Equal(1, w.Engine.SetCategoryEnabled(project.Id, tres, false).Template!.EnabledCount, "the switches work as before");
        });

        t.Add("projects: switches that leave none on are stored as all on, before an added category too (review of D83, M2)", () =>
        {
            using var w = new World();
            var folder = Path.Combine(w.Library, "Desde S3");
            Directory.CreateDirectory(folder);
            var game = w.Engine.GetTemplate(GameCommunication).Categories;
            // A copy of a version that had every category but «yes» off, and only «yes» was then removed
            // from the template: every switch the project stores is off.
            var yes = game[0].Id;
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                SqliteStore.Migrate(connection, ProjectStore.Migrations.Where(m => m.Version <= 3).ToList(), "project");
                var offs = string.Join(" ", game.Skip(1).Select(c => $"INSERT INTO category_switches (category_id, enabled) VALUES ('{c.Id}', 0);"));
                SqliteStore.Execute(connection, $"""
                    INSERT INTO project (id, name, created_utc) VALUES ('{Guid.NewGuid():D}', 'Desde S3', '2026-11-18T10:00:00.0000000+00:00');
                    INSERT INTO project_template (id, template_id, template_name, version, content, assigned_utc)
                        VALUES (1, 'game-communication', 'Game communication', 1, '[]', '2026-11-18T10:00:00.0000000+00:00');
                    {offs}
                    """);
            }
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, $"UPDATE templates SET content = '{ContentJson.Write(game.Skip(1).ToList()).Replace("'", "''")}' WHERE id = 'game-communication';");
            var project = w.Engine.ListProjects().Single(p => p.Name == "Desde S3");
            Assert.Equal(17, project.Template!.EnabledCount, "read as all on");
            w.Engine.AddCategory(GameCommunication, new CategoryAddRequest("Scav", null));
            Assert.True(w.Engine.GetProjectCategories(project.Id).Categories.All(c => c.Enabled), "an added category does not switch the others off");

            // A project that could not be written when its template changed is tidied when it opens.
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                var all = w.Engine.GetTemplate(GameCommunication).Categories;
                SqliteStore.Execute(connection, string.Join(" ", all.Select(c => $"INSERT INTO category_switches (category_id, enabled) VALUES ('{c.Id}', 0) ON CONFLICT(category_id) DO UPDATE SET enabled = 0;")));
            }
            w.Engine.OpenProject(project.Id);
            using (var connection = ProjectStore.OpenForTests(folder))
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT COUNT(*) FROM category_switches;";
                Assert.Equal(0L, (long)command.ExecuteScalar()!, "stored as all on when it opens");
            }
        });

        t.Add("projects: a category that comes back to a template starts on (review of D83, L3)", () =>
        {
            using var w = new World();
            var project = w.Engine.CreateProject("P", GameCommunication);
            var insult = ByName(w.Engine.GetTemplate(GameCommunication).Categories, "insult").Id;
            w.Engine.SetCategoryEnabled(project.Id, insult, false);
            w.Engine.RemoveCategory(GameCommunication, insult);
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Unchanged(SquireBoy));
            w.Engine.AcceptBuiltInUpdate(GameCommunication);
            var back = w.Engine.GetProjectCategories(project.Id).Categories.Single(c => c.Category.Id == insult);
            Assert.True(back.Enabled, "Clipper's version brings it back, on");
        });

        t.Add("projects: a project chooses a template, and changes to another with all on (D82)", () =>
        {
            using var w = new World();
            var project = w.Engine.CreateProject("Antiguo");
            Assert.True(project.Template is null, "no template");
            Assert.Fails(ErrorCodes.ProjectTemplateMissing, () => w.Engine.EnableAllCategories(project.Id));
            var chosen = w.Engine.SetProjectTemplate(project.Id, GameCommunication);
            Assert.True(chosen.Template is { TemplateId: GameCommunication, CategoryCount: 18, EnabledCount: 18 }, "Game communication, all on");
            Assert.Equal(1, Count(w.Engine, EventCodes.ProjectTemplateChosen), "the first choice recorded");
            var first = chosen.Categories[0].Category.Id;
            w.Engine.SetCategoryEnabled(project.Id, first, false);
            var same = w.Engine.SetProjectTemplate(project.Id, GameCommunication);
            Assert.Equal(17, same.Template!.EnabledCount, "choosing the same template changes nothing");
            var changed = w.Engine.SetProjectTemplate(project.Id, SquireBoy);
            Assert.True(changed.Template is { TemplateId: SquireBoy, CategoryCount: 29, EnabledCount: 29 }, "Squire Boy, all on");
            Assert.Equal(1, Count(w.Engine, EventCodes.ProjectTemplateChanged), "the change recorded");
            Assert.Equal(SquireBoy, w.Engine.SuggestedTemplateId(), "proposed for the next project");
            Assert.Equal(1, w.Engine.ListTemplates().Single(x => x.Id == SquireBoy).ProjectCount, "counted for its new template");
            Assert.Equal(0, w.Engine.ListTemplates().Single(x => x.Id == GameCommunication).ProjectCount, "and no longer for the old one");
            var back = w.Engine.SetProjectTemplate(project.Id, GameCommunication);
            Assert.Equal(18, back.Template!.EnabledCount, "switches start over on every change");
            Assert.Fails(ErrorCodes.TemplateNotFound, () => w.Engine.SetProjectTemplate(project.Id, "nope"));
        });

        t.Add("projects: a project database from S1 reads without a template and migrates on its first change", () =>
        {
            using var w = new World();
            var folder = Path.Combine(w.Library, "Desde S1");
            Directory.CreateDirectory(folder);
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                SqliteStore.Migrate(connection, ProjectStore.Migrations.Where(m => m.Version == 1).ToList(), "project");
                SqliteStore.Execute(connection, $"INSERT INTO project (id, name, created_utc) VALUES ('{Guid.NewGuid():D}', 'Desde S1', '2026-11-17T10:00:00.0000000+00:00');");
            }
            var listed = w.Engine.ListProjects().Single();
            Assert.True(listed.ProblemCode is null && listed.Template is null, "readable, without a template");
            Assert.True(w.Engine.GetProjectCategories(listed.Id) is { Template: null, NoiseReductionOverride: null }, "no categories, follows the global audio");
            w.Engine.OpenProject(listed.Id);
            using (var connection = ProjectStore.OpenForTests(folder))
                Assert.Equal(ProjectStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "an open migrates it to the current schema");
            Assert.True(w.Engine.GetProject(listed.Id).Template is null, "still without a template");
            w.Engine.SetProjectTemplate(listed.Id, SquireBoy);
            Assert.Equal("Desde S1", w.Engine.GetProject(listed.Id).Name, "name kept");
        });

        t.Add("projects: a project's template copy becomes its template as it is now (D83)", () =>
        {
            using var w = new World();
            var folder = Path.Combine(w.Library, "Desde S3");
            Directory.CreateDirectory(folder);
            var squire = w.Engine.GetTemplate(SquireBoy).Categories;
            var sit = ByName(squire, "Sit").Id;
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                SqliteStore.Migrate(connection, ProjectStore.Migrations.Where(m => m.Version <= 3).ToList(), "project");
                using var command = connection.CreateCommand();
                // A copy of an older version, with three categories only, and Sit off.
                command.CommandText = $"""
                    INSERT INTO project (id, name, created_utc) VALUES ('{Guid.NewGuid():D}', 'Desde S3', '2026-11-18T10:00:00.0000000+00:00');
                    INSERT INTO project_template (id, template_id, template_name, version, content, assigned_utc)
                        VALUES (1, 'squire-boy', 'Squire Boy', 1, $content, '2026-11-18T10:00:00.0000000+00:00');
                    INSERT INTO category_switches (category_id, enabled) VALUES ('{sit}', 0);
                    """;
                command.Parameters.AddWithValue("$content", ContentJson.Write(squire.Take(3).ToList()));
                command.ExecuteNonQuery();
            }
            var listed = w.Engine.ListProjects().Single();
            Assert.True(listed.Template is { TemplateId: SquireBoy, CategoryCount: 29, EnabledCount: 28, TemplateDeleted: false }, "the template as it is now, Sit still off");
            using (var connection = ProjectStore.OpenForTests(folder))
                Assert.Equal(3, SqliteStore.CurrentVersion(connection), "reading does not migrate it");
            w.Engine.OpenProject(listed.Id);
            using (var connection = ProjectStore.OpenForTests(folder))
            {
                Assert.Equal(ProjectStore.Migrations.Max(m => m.Version), SqliteStore.CurrentVersion(connection), "an open migrates it");
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT group_concat(name) FROM pragma_table_info('project_template');";
                Assert.Equal("id,template_id,template_name,assigned_utc,legacy_version,legacy_content", command.ExecuteScalar() as string, "the copy kept aside");
                command.CommandText = "SELECT legacy_content FROM project_template;";
                Assert.Equal(3, ContentJson.Read((string)command.ExecuteScalar()!).Count, "with its categories, which nothing reads (review of D83, M3)");
            }
            Assert.Equal(28, w.Engine.GetProject(listed.Id).Template!.EnabledCount, "switches kept");
        });

        t.Add("projects: a project whose template is deleted chooses another (D83)", () =>
        {
            using var w = new World();
            var id = w.CopyOfSquireBoy().Summary.Id;
            var project = w.Engine.CreateProject("P", id);
            var sit = ByName(w.Engine.GetProjectCategories(project.Id).Categories.Select(c => c.Category), "Sit");
            w.Engine.SetCategoryEnabled(project.Id, sit.Id, false);
            w.Engine.RenameTemplate(id, "Tarkov");
            w.Engine.DeleteTemplate(id);
            var info = w.Engine.GetProject(project.Id).Template!;
            Assert.True(info is { TemplateDeleted: true, CategoryCount: 0, EnabledCount: 0 }, "marked deleted, no categories");
            Assert.Equal("Tarkov", info.Name, "the name it last had (review of D83, L2)");
            Assert.Equal(0, w.Engine.GetProjectCategories(project.Id).Categories.Count, "nothing to switch");
            Assert.Fails(ErrorCodes.ProjectTemplateMissing, () => w.Engine.SetCategoryEnabled(project.Id, sit.Id, true));
            Assert.Fails(ErrorCodes.ProjectTemplateMissing, () => w.Engine.EnableAllCategories(project.Id));
            Assert.Equal(GameCommunication, w.Engine.SuggestedTemplateId(), "a deleted template is not proposed");
            var chosen = w.Engine.SetProjectTemplate(project.Id, GameCommunication);
            Assert.True(chosen.Template is { TemplateDeleted: false, TemplateId: GameCommunication, EnabledCount: 18 }, "another template, all on");
            Assert.Equal(1, Count(w.Engine, EventCodes.ProjectTemplateChanged), "recorded as a change");
        });

        t.Add("projects: the audio override follows or replaces the global setting (D14)", () =>
        {
            using var w = new World();
            var project = w.Engine.CreateProject("P", GameCommunication);
            var start = w.Engine.GetProjectCategories(project.Id);
            Assert.True(start is { NoiseReductionOverride: null, NoiseReductionDefault: true }, "follows the global default, on");
            Assert.Equal(false, w.Engine.SetProjectAudio(project.Id, false).NoiseReductionOverride, "off in this project");
            w.Engine.SetProcessingSettings(ProcessingLimits.Defaults with { NoiseReduction = false });
            Assert.True(w.Engine.GetProjectCategories(project.Id) is { NoiseReductionOverride: false, NoiseReductionDefault: false }, "global off");
            Assert.True(w.Engine.SetProjectAudio(project.Id, null).NoiseReductionOverride is null, "follows again");
        });

        t.Add("settings: processing defaults, their ranges and persistence (D14, D15, D19)", () =>
        {
            using var w = new World();
            Assert.Equal(ProcessingLimits.Defaults, w.Engine.GetProcessingSettings(), "defaults: on, 0.35, 0.10 (D88), 10 s");
            Assert.Equal("normal", VoiceStrictness.Match(0.35, 0.10)?.Key, "the defaults are the «Normal» step");
            var set = w.Engine.SetProcessingSettings(new ProcessingSettingsDto(false, 0.25, 0.05, 30));
            Assert.Equal(new ProcessingSettingsDto(false, 0.25, 0.05, 30), set, "stored");
            Assert.Equal("veryLenient", VoiceStrictness.Match(set.VoiceMinSimilarity, set.VoiceMargin)?.Key, "«Muy permisiva»");
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { ClipMaxSeconds = 1 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { ClipMaxSeconds = 31 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { VoiceMinSimilarity = 0.71 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { VoiceMinSimilarity = 0.09 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { VoiceMargin = -0.1 }));
            w.Engine = w.New();
            Assert.Equal(new ProcessingSettingsDto(false, 0.25, 0.05, 30), w.Engine.GetProcessingSettings(), "kept across a restart");
        });

        t.Add("api: «Usar la de Clipper» through the Host with a waiting version (D72)", async () =>
        {
            using var temp = new TempDir();
            var data = temp.Sub("data");
            async Task WithHost(IReadOnlyList<BuiltInTemplate>? builtIns, Func<HostClient, Task> body)
            {
                var app = TestHost.Build(new EngineOptions { DataDirectory = data, RecycleBin = new FakeRecycleBin(temp.Sub("bin")), BuiltInTemplates = builtIns });
                await app.StartAsync();
                try
                {
                    using var client = TestHost.Client(app);
                    await body(client);
                }
                finally
                {
                    await app.StopAsync();
                    await app.DisposeAsync();
                }
            }
            await WithHost(null, async client =>
            {
                await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, temp.Sub("Library")));
                var added = await client.AddCategoryAsync(SquireBoy, new CategoryAddRequest("Scav", null));
                await client.UpdateCategoryAsync(SquireBoy, added.CategoryId, new CategoryUpdateRequest(Definition: "Scavs.", Language: Languages.English));
            });
            await WithHost([Unchanged(GameCommunication), Bumped(SquireBoy, 2)], async client =>
            {
                var waiting = (await client.TemplatesAsync()).Single(x => x.Id == SquireBoy);
                Assert.Equal(Bumped(SquireBoy, 2).Version, waiting.BuiltInUpdate, "waiting through the Host");
                var accepted = await client.AcceptBuiltInUpdateAsync(SquireBoy);
                Assert.True(accepted.Summary.BuiltInUpdate is null, "Clipper's version taken");
                Assert.True(accepted.Categories.All(c => c.Name != "Scav"), "Clipper's categories");
            });
        });

        t.Add("api: templates, a project's categories and its template through the Host", async () =>
        {
            using var temp = new TempDir();
            var app = TestHost.Build(new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")) });
            await app.StartAsync();
            try
            {
                using var client = TestHost.Client(app);
                await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, temp.Sub("Library")));
                var templates = await client.TemplatesAsync();
                Assert.Equal(2, templates.Count, "two built-in templates");
                Assert.Equal(GameCommunication, await client.SuggestedTemplateAsync(), "suggested template");
                await Assert.FailsAsync(ErrorCodes.TemplateReadOnly, () => client.RenameTemplateAsync(SquireBoy, "x"));
                Assert.Equal(50, (await client.CategorySuggestionsAsync()).Suggestions.Count, "suggestions");
                var builtIn = await client.AddCategoryAsync(SquireBoy, new CategoryAddRequest("Nueva", null));
                var suggested = await client.ApplySuggestionAsync(SquireBoy, builtIn.CategoryId, "goodbye");
                Assert.True(suggested.Categories.Any(c => c.Name == "Goodbye"), "a built-in template edited through the Host (D72)");
                Assert.Equal(null, (await client.KeepBuiltInEditsAsync(SquireBoy)).Summary.BuiltInUpdate, "keep with nothing pending");
                Assert.Equal(null, (await client.AcceptBuiltInUpdateAsync(SquireBoy)).Summary.BuiltInUpdate, "accept with nothing pending");
                await client.RemoveCategoryAsync(SquireBoy, builtIn.CategoryId);
                var copy = await client.CreateTemplateAsync(new TemplateCreateRequest("Mine", SquireBoy));
                Assert.Equal(29, copy.Categories.Count, "a copy of Clipper's categories");
                var project = await client.CreateProjectAsync("Tarkov", copy.Summary.Id);
                Assert.Equal(29, project.Template!.EnabledCount, "created with the copy");
                var yes = ByName(copy.Categories, "Yes");
                await client.UpdateCategoryAsync(copy.Summary.Id, yes.Id, new CategoryUpdateRequest(Name: "Aye"));
                await Assert.FailsAsync(ErrorCodes.CategoryNameTaken, () => client.AddCategoryAsync(copy.Summary.Id, new CategoryAddRequest("no", null)));
                var categories = await client.ProjectCategoriesAsync(project.Id);
                Assert.True(categories.Categories.Any(c => c.Category.Name == "Aye"), "the project follows the rename (D83)");
                var off = await client.SetCategoryEnabledAsync(project.Id, yes.Id, false);
                Assert.Equal(28, off.Template!.EnabledCount, "switched off");
                var changed = await client.SetProjectTemplateAsync(project.Id, GameCommunication);
                Assert.True(changed.Template is { TemplateId: GameCommunication, EnabledCount: 18 }, "changed template, all on (D82)");
                await client.SetProjectTemplateAsync(project.Id, copy.Summary.Id);
                var audio = await client.SetProjectAudioAsync(project.Id, true);
                Assert.Equal(true, audio.NoiseReductionOverride, "audio override");
                var settings = await client.SetProcessingSettingsAsync(new ProcessingSettingsDto(true, 0.40, 0.13, 8));
                Assert.Equal(8, (await client.ProcessingSettingsAsync()).ClipMaxSeconds, "processing settings");
                await Assert.FailsAsync(ErrorCodes.SettingsOutOfRange, () => client.SetProcessingSettingsAsync(settings with { ClipMaxSeconds = 50 }));
                await client.DeleteTemplateAsync(copy.Summary.Id);
                Assert.True((await client.ProjectAsync(project.Id)).Template!.TemplateDeleted, "the project's template is gone");
                await Assert.FailsAsync(ErrorCodes.ProjectTemplateMissing, () => client.EnableAllCategoriesAsync(project.Id));
            }
            finally
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        });
    }
}
