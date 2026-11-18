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

/// <summary>Slice S2: global category templates with versions and drafts (D12, D21, D70),
/// the built-in templates (D28, D71), each project's template copy and switches (D36), the
/// template update with its preview, the audio override (D14) and the processing defaults
/// (D15, D19).</summary>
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
    /// first category redefined, at <paramref name="version"/>.</summary>
    static BuiltInTemplate Bumped(string id, int version)
    {
        var builtIn = BuiltInTemplates.All.Single(b => b.Id == id);
        var categories = builtIn.Categories.ToList();
        categories[0] = categories[0] with
        {
            Texts = new Dictionary<string, CategoryTextDto>
            {
                [Languages.Spanish] = new("Definición " + version, ["uno", "dos", "tres"], "Nada más."),
                [Languages.English] = new("Definition " + version, ["one", "two", "three"], "Nothing else."),
            },
        };
        return builtIn with { Version = version, Categories = categories };
    }

    static BuiltInTemplate Unchanged(string id) => BuiltInTemplates.All.Single(b => b.Id == id);

    static int Count(ClipperEngine engine, string code) => engine.ReadDiagnostics().Count(e => e.Code == code);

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

        t.Add("templates: the built-in templates are published once, and a missing version comes back", () =>
        {
            using var w = new World();
            var list = w.Engine.ListTemplates();
            Assert.Equal("Game communication,Squire Boy", string.Join(",", list.Select(x => x.Name)), "built-in templates first");
            Assert.True(list.All(x => x.BuiltIn && x.LatestVersion == 1 && !x.HasDraft), "version 1, read-only, no draft");
            Assert.Equal(18, list[0].CategoryCount, "Game communication count");
            w.Engine = w.New();
            Assert.Equal(1, w.Engine.ListTemplates().Count(x => x.Id == SquireBoy), "a restart adds nothing");
            using (var connection = new AppStore(w.Data).OpenForTests())
            {
                using var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM template_versions WHERE template_id = 'squire-boy';";
                command.ExecuteNonQuery();
            }
            w.Engine = w.New();
            Assert.Equal(1, w.Engine.GetTemplate(SquireBoy).Summary.LatestVersion, "the version of this Clipper is published again");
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
                Assert.Equal(4, SqliteStore.CurrentVersion(connection), "migrated to the S2 schema");
            Assert.True(engine.GetSettings() is { Language: Languages.Spanish, FirstStartCompleted: true }, "settings kept");
            Assert.Equal(1, new AppStore(data).ListImportedLlms().Count, "imported model kept");
            Assert.Equal(2, engine.ListTemplates().Count, "built-in templates published");
        });

        t.Add("templates: a stored built-in name follows this Clipper's", () =>
        {
            using var w = new World();
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "UPDATE templates SET name = 'Old name' WHERE id = 'squire-boy';");
            w.Engine = w.New();
            Assert.Equal("Squire Boy", w.Engine.GetTemplate(SquireBoy).Summary.Name, "renamed back");
            Assert.Equal(1, w.Engine.GetTemplate(SquireBoy).Summary.LatestVersion, "no new version for a rename");
        });

        t.Add("templates: built-in templates are edited, not renamed or deleted (D72)", () =>
        {
            using var w = new World();
            var yes = w.Engine.GetTemplate(GameCommunication).Categories[0].Id;
            Assert.Fails(ErrorCodes.TemplateReadOnly, () => w.Engine.RenameTemplate(GameCommunication, "Otra"));
            Assert.Fails(ErrorCodes.TemplateReadOnly, () => w.Engine.DeleteTemplate(SquireBoy));
            var added = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", "Tactical"));
            Assert.True(added.Template.Summary is { BuiltIn: true, HasDraft: true, LatestVersion: 1 }, "a draft over version 1");
            w.Engine.UpdateCategory(SquireBoy, added.CategoryId, new CategoryUpdateRequest(Definition: "Avisar de un scav.", Language: Languages.Spanish));
            var published = w.Engine.PublishTemplate(SquireBoy);
            Assert.True(published.Summary is { LatestVersion: 2, HasDraft: false }, "published as version 2");
            Assert.True(published.Categories.Any(c => c.Name == "Scav"), "the new category is in version 2");
            w.Engine.UpdateCategory(GameCommunication, yes, new CategoryUpdateRequest(Definition: "x", Language: Languages.Spanish));
            Assert.True(w.Engine.GetTemplate(GameCommunication).Summary.HasDraft, "a draft of the other one");
            var discarded = w.Engine.DiscardDraft(GameCommunication);
            Assert.True(discarded.Summary is { HasDraft: false, LatestVersion: 1 }, "discarded");
            Assert.Fails(ErrorCodes.TemplateNotFound, () => w.Engine.GetTemplate("nope"));
        });

        t.Add("templates: a later Clipper's version applies on its own unless the user edited it (D72)", () =>
        {
            using var w = new World();
            // The user edits Squire Boy and publishes version 2; Game communication stays untouched.
            var scav = w.Engine.AddCategory(SquireBoy, new CategoryAddRequest("Scav", null));
            w.Engine.UpdateCategory(SquireBoy, scav.CategoryId, new CategoryUpdateRequest(Definition: "Avisar de un scav.", Language: Languages.Spanish));
            w.Engine.PublishTemplate(SquireBoy);

            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 2));
            var game = w.Engine.GetTemplate(GameCommunication);
            Assert.True(game.Summary is { LatestVersion: 2, BuiltInUpdate: null, HasDraft: false }, "unedited: published on its own as version 2");
            Assert.Equal("Definición 2", Def(game.Categories[0]), "with the new content");
            var squire = w.Engine.GetTemplate(SquireBoy);
            Assert.True(squire.Summary is { LatestVersion: 2, BuiltInUpdate: 2 }, "edited: waits for the user's choice");
            Assert.True(squire.Categories.Any(c => c.Name == "Scav"), "the user's version stays");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateAvailable), "recorded once");

            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 2));
            Assert.Equal(2, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "still waiting after a restart");
            Assert.Equal(2, w.Engine.GetTemplate(GameCommunication).Summary.LatestVersion, "no second version for the same Clipper version");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateAvailable), "not recorded again");

            // «Usar la de Clipper»: Clipper's content becomes the next version, and the draft goes.
            w.Engine.UpdateCategory(SquireBoy, scav.CategoryId, new CategoryUpdateRequest(Name: "Scavenger"));
            var accepted = w.Engine.AcceptBuiltInUpdate(SquireBoy);
            Assert.True(accepted.Summary is { LatestVersion: 3, BuiltInUpdate: null, HasDraft: false }, "published as version 3, draft dropped");
            Assert.True(accepted.Categories.All(c => c.Name != "Scav" && c.Name != "Scavenger"), "Clipper's categories");
            Assert.Equal("Definición 2", Def(accepted.Categories[0]), "Clipper's new content");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateAccepted), "accepted recorded");

            // Accepted and not edited again: Clipper's next version applies on its own.
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 3));
            Assert.True(w.Engine.GetTemplate(SquireBoy).Summary is { LatestVersion: 4, BuiltInUpdate: null }, "version 3 of Clipper applied as version 4");

            // «Mantener la mía»: the user's edits stay, and the next Clipper version asks again.
            var yes = w.Engine.GetTemplate(SquireBoy).Categories[0].Id;
            w.Engine.UpdateCategory(SquireBoy, yes, new CategoryUpdateRequest(Definition: "La mía.", Language: Languages.Spanish));
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 4));
            Assert.Equal(4, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "a draft counts as an edit");
            var kept = w.Engine.KeepBuiltInEdits(SquireBoy);
            Assert.True(kept.Summary is { LatestVersion: 4, BuiltInUpdate: null, HasDraft: true }, "kept with its draft");
            Assert.Equal("La mía.", Def(kept.Categories[0]), "the user's text");
            Assert.Equal(1, Count(w.Engine, EventCodes.BuiltInTemplateUpdateKept), "kept recorded");
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 4));
            Assert.Equal(null, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "the same Clipper version does not ask again");
            w.Engine = w.NewWith(Bumped(GameCommunication, 2), Bumped(SquireBoy, 5));
            Assert.Equal(5, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "a later one asks again");
            Assert.True(w.Engine.AcceptBuiltInUpdate(GameCommunication).Summary is { LatestVersion: 2, BuiltInUpdate: null }, "accepting with nothing pending changes nothing");
        });

        t.Add("templates: a waiting Clipper version applies once the user's edits are gone (review of D72)", () =>
        {
            using var w = new World();
            var yes = w.Engine.GetTemplate(SquireBoy).Categories[0].Id;
            // Only a draft: the update waits; discarding the draft lets it apply.
            w.Engine.UpdateCategory(SquireBoy, yes, new CategoryUpdateRequest(Definition: "Borrador.", Language: Languages.Spanish));
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 2));
            Assert.True(w.Engine.GetTemplate(SquireBoy).Summary is { LatestVersion: 1, BuiltInUpdate: 2, HasDraft: true }, "waiting while the draft exists");
            var discarded = w.Engine.DiscardDraft(SquireBoy);
            Assert.True(discarded.Summary is { LatestVersion: 2, BuiltInUpdate: null, HasDraft: false }, "applied once the draft is discarded");
            Assert.Equal("Definición 2", Def(discarded.Categories[0]), "Clipper's content");

            // Waiting, then the draft goes while Clipper is closed: the next start applies it.
            w.Engine.UpdateCategory(SquireBoy, yes, new CategoryUpdateRequest(Definition: "Otro borrador.", Language: Languages.Spanish));
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 3));
            Assert.Equal(3, w.Engine.GetTemplate(SquireBoy).Summary.BuiltInUpdate, "waiting for version 3");
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "DELETE FROM template_drafts WHERE template_id = 'squire-boy';");
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 3));
            Assert.True(w.Engine.GetTemplate(SquireBoy).Summary is { LatestVersion: 3, BuiltInUpdate: null }, "applied at the next start");

            // «Mantener la mía», then discard: nothing waits, so nothing is published.
            w.Engine.UpdateCategory(SquireBoy, yes, new CategoryUpdateRequest(Definition: "Mía.", Language: Languages.Spanish));
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 4));
            w.Engine.KeepBuiltInEdits(SquireBoy);
            Assert.True(w.Engine.DiscardDraft(SquireBoy).Summary is { LatestVersion: 3, BuiltInUpdate: null }, "kept version 4 is not applied by a discard");
            w.Engine = w.NewWith(Unchanged(GameCommunication), Bumped(SquireBoy, 5));
            Assert.True(w.Engine.GetTemplate(SquireBoy).Summary is { LatestVersion: 4, BuiltInUpdate: null }, "unedited again: version 5 applies on its own");
        });

        t.Add("templates: a built-in version and its state are written in one transaction (review of D72)", () =>
        {
            using var w = new World();
            var yes = w.Engine.GetTemplate(SquireBoy).Categories[0].Id;
            w.Engine.UpdateCategory(SquireBoy, yes, new CategoryUpdateRequest(Definition: "Borrador.", Language: Languages.Spanish));
            // The state write fails after version 2 is written: nothing of it may stay.
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "CREATE TRIGGER refuse_state BEFORE UPDATE OF builtin_version ON templates BEGIN SELECT RAISE(ABORT, 'refused'); END;");
            var failed = false;
            try { new AppStore(w.Data).PublishBuiltIn(SquireBoy, 2, Bumped(SquireBoy, 2).Categories, w.Time.GetUtcNow(), 2, dropDraft: true); }
            catch (ClipperException) { failed = true; }
            Assert.True(failed, "the write fails");
            var row = new AppStore(w.Data).GetTemplate(SquireBoy)!;
            Assert.True(row is { BuiltInVersion: 1, BuiltInBase: 1, BuiltInPending: null, HasDraft: true, LatestVersion: 1 }, "no version 2, state and draft unchanged");
            using (var connection = new AppStore(w.Data).OpenForTests())
                SqliteStore.Execute(connection, "DROP TRIGGER refuse_state;");
            new AppStore(w.Data).PublishBuiltIn(SquireBoy, 2, Bumped(SquireBoy, 2).Categories, w.Time.GetUtcNow(), 2, dropDraft: true);
            Assert.True(new AppStore(w.Data).GetTemplate(SquireBoy) is { BuiltInVersion: 2, BuiltInBase: 2, HasDraft: false, LatestVersion: 2 }, "written whole once allowed");
        });

        t.Add("templates: a group alone is not a change (D74)", () =>
        {
            var squire = Unchanged(SquireBoy).Categories;
            var regrouped = squire.Select(c => c with { Group = null }).ToList();
            Assert.Equal(0, TemplateContent.Diff(squire, regrouped).Count, "no change for groups");
            Assert.True(TemplateContent.SameContent(squire, regrouped), "same content");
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
                Assert.Equal(4, SqliteStore.CurrentVersion(connection), "migrated");
            Assert.True(engine.ListTemplates().All(x => x is { BuiltIn: true, LatestVersion: 1, BuiltInUpdate: null }), "nothing to choose");
            engine = new ClipperEngine(new EngineOptions { DataDirectory = data, Time = w.Time, RecycleBin = w.Bin, BuiltInTemplates = [Bumped(SquireBoy, 2), Unchanged(GameCommunication)] });
            Assert.True(engine.GetTemplate(SquireBoy).Summary is { LatestVersion: 2, BuiltInUpdate: null }, "unedited: the later version applies on its own");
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
            Assert.True(w.Engine.ApplySuggestion(GameCommunication, game.CategoryId, "goodbye").Categories.Any(c => c.Name == "Goodbye"), "in a built-in draft");
        });

        t.Add("templates: a copy is published at once with its own name; names are unique", () =>
        {
            using var w = new World();
            var copy = w.CopyOfSquireBoy();
            Assert.True(!copy.Summary.BuiltIn && copy.Summary.LatestVersion == 1 && !copy.Summary.HasDraft, "published version 1, no draft");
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
            w.Engine.CreateProject("Uno", copy.Summary.Id);
            Assert.Equal(1, w.Engine.ListTemplates().Single(x => x.Id == copy.Summary.Id).ProjectCount, "the new project is counted");
        });

        t.Add("templates: an empty template needs categories with definitions and sounds before publishing", () =>
        {
            using var w = new World();
            var empty = w.Engine.CreateTemplate(new TemplateCreateRequest("Mía", null));
            Assert.True(empty.Summary.LatestVersion is null && empty.Summary.HasDraft && empty.Categories.Count == 0, "a draft with no categories");
            Assert.Fails(ErrorCodes.TemplateEmpty, () => w.Engine.PublishTemplate(empty.Summary.Id));
            var added = w.Engine.AddCategory(empty.Summary.Id, new CategoryAddRequest("Grito", null));
            Assert.Equal(CategoryChanges.Added, added.Template.Changes[added.CategoryId], "marked as added");
            Assert.Fails(ErrorCodes.CategoryDefinitionEmpty, () => w.Engine.PublishTemplate(empty.Summary.Id));
            w.Engine.UpdateCategory(empty.Summary.Id, added.CategoryId, new CategoryUpdateRequest(Definition: "Un grito sin palabras.", Kind: CategoryKinds.Sound));
            var failure = Assert.Fails(ErrorCodes.CategorySoundGroupsRequired, () => w.Engine.PublishTemplate(empty.Summary.Id));
            Assert.Equal("Grito", failure.Args["name"], "names the category");
            w.Engine.UpdateCategory(empty.Summary.Id, added.CategoryId, new CategoryUpdateRequest(SoundGroups: [SoundGroups.Screams]));
            var published = w.Engine.PublishTemplate(empty.Summary.Id);
            Assert.True(published.Summary.LatestVersion == 1 && !published.Summary.HasDraft && published.ChangeCount == 0, "version 1, draft gone");
            Assert.Equal(CategoryTexts.Own, published.Categories[0].Texts.Keys.Single(), "the user's own text");
        });

        t.Add("templates: the draft marks changes, restores and discards (D21)", () =>
        {
            using var w = new World();
            var id = w.CopyOfSquireBoy().Summary.Id;
            var yes = ByName(w.Engine.GetTemplate(id).Categories, "Yes");
            var changed = w.Engine.UpdateCategory(id, yes.Id, new CategoryUpdateRequest(Exclude: "Nada más.", Language: Languages.Spanish));
            var newYes = ByName(changed.Categories, "Yes");
            Assert.Equal(CategoryTexts.Own, newYes.Texts.Keys.Single(), "an edited built-in text becomes the user's own (D70)");
            Assert.Equal(yes.Texts[Languages.Spanish].Definition, newYes.Texts[CategoryTexts.Own].Definition, "starting from the language the user sees");
            Assert.Equal(CategoryChanges.Changed, changed.Changes[yes.Id], "marked as changed");
            var bye = ByName(changed.Categories, "Bye");
            var byeIndex = changed.Categories.ToList().IndexOf(bye);
            var removed = w.Engine.RemoveCategory(id, bye.Id);
            Assert.True(removed.Removed.Any(c => c.Id == bye.Id) && removed.Categories.All(c => c.Id != bye.Id), "Bye removed in the draft");
            Assert.Equal(2, removed.ChangeCount, "two changes");
            Assert.True(removed.Summary.HasDraft && removed.Summary.LatestVersion == 1, "still version 1 with a draft");
            var restored = w.Engine.RestoreCategory(id, bye.Id);
            Assert.Equal(byeIndex, restored.Categories.ToList().FindIndex(c => c.Id == bye.Id), "Bye back in its place");
            Assert.Equal(0, restored.Removed.Count, "nothing removed");
            var discarded = w.Engine.DiscardDraft(id);
            Assert.True(!discarded.Summary.HasDraft && discarded.ChangeCount == 0, "draft discarded");
            Assert.Equal(yes.Texts[Languages.English].Definition, ByName(discarded.Categories, "Yes").Texts[Languages.English].Definition, "back to version 1");
            var unchanged = w.Engine.UpdateCategory(id, yes.Id, new CategoryUpdateRequest(Name: "Yes"));
            Assert.Equal(0, unchanged.ChangeCount, "an edit that changes nothing marks nothing");
            Assert.True(!unchanged.Summary.HasDraft, "and leaves no draft");
            var sameText = w.Engine.UpdateCategory(id, yes.Id, new CategoryUpdateRequest(Definition: yes.Texts[Languages.Spanish].Definition, Language: Languages.Spanish));
            Assert.True(sameText.ChangeCount == 0 && ByName(sameText.Categories, "Yes").Texts.ContainsKey(Languages.English), "retyping the same text keeps it bilingual");
            var bye2 = ByName(sameText.Categories, "Bye");
            w.Engine.UpdateCategory(id, bye2.Id, new CategoryUpdateRequest(Group: "Personal"));
            var back = w.Engine.UpdateCategory(id, bye2.Id, new CategoryUpdateRequest(Group: "Emote"));
            Assert.True(back.ChangeCount == 0 && !back.Summary.HasDraft, "a move to another group and back leaves no draft");
            var published = w.Engine.PublishTemplate(id);
            Assert.True(published.Summary.LatestVersion == 1 && !published.Summary.HasDraft, "an unchanged draft is dropped, not published");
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

        t.Add("projects: a project keeps a copy of its template and its switches (D21, D36)", () =>
        {
            using var w = new World();
            Assert.Equal(GameCommunication, w.Engine.SuggestedTemplateId(), "Game communication is proposed first");
            var project = w.Engine.CreateProject("Collinfurze", SquireBoy);
            Assert.True(project.Template is { Version: 1, CategoryCount: 29, EnabledCount: 29, UpdateAvailable: false, TemplateDeleted: false }, "copy of version 1, all on");
            Assert.Equal("Squire Boy", project.Template!.Name, "template name");
            Assert.Equal(SquireBoy, w.Engine.SuggestedTemplateId(), "the last template used is proposed next");
            var categories = w.Engine.GetProjectCategories(project.Id);
            Assert.True(categories.Categories.Count == 29 && categories.Categories.All(c => c.Enabled), "29 switches on");
            var sit = ByName(categories.Categories.Select(c => c.Category), "Sit");
            var off = w.Engine.SetCategoryEnabled(project.Id, sit.Id, false);
            Assert.Equal(28, off.Template!.EnabledCount, "one off");
            var renamed = w.Engine.RenameProject(project.Id, "Collin");
            Assert.Equal(28, renamed.Template!.EnabledCount, "the copy moves with the folder");
            Assert.Equal(28, w.Engine.ListProjects().Single().Template!.EnabledCount, "listed with its template");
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
            w.Engine.PublishTemplate(id);
            var project = w.Engine.CreateProject("P", id);
            var ids = w.Engine.GetProjectCategories(project.Id).Categories.Select(c => c.Category.Id).ToList();
            w.Engine.SetCategoryEnabled(project.Id, ids[0], false);
            Assert.Fails(ErrorCodes.ProjectLastCategory, () => w.Engine.SetCategoryEnabled(project.Id, ids[1], false));
            Assert.True(w.Engine.GetProjectCategories(project.Id).Categories[1].Enabled, "the last one is still on");
            Assert.Equal(1, w.Engine.SetCategoryEnabled(project.Id, ids[0], false).Template!.EnabledCount, "switching off an off category changes nothing");
        });

        t.Add("projects: a project without a template chooses one once", () =>
        {
            using var w = new World();
            var project = w.Engine.CreateProject("Antiguo");
            Assert.True(project.Template is null, "no template");
            Assert.Fails(ErrorCodes.ProjectTemplateMissing, () => w.Engine.EnableAllCategories(project.Id));
            var chosen = w.Engine.ChooseProjectTemplate(project.Id, GameCommunication);
            Assert.True(chosen.Template is { Version: 1, CategoryCount: 18 }, "Game communication version 1");
            Assert.Fails(ErrorCodes.ProjectTemplateAssigned, () => w.Engine.ChooseProjectTemplate(project.Id, SquireBoy));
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
                Assert.Equal(2, SqliteStore.CurrentVersion(connection), "an open migrates it to the S2 schema");
            Assert.True(w.Engine.GetProject(listed.Id).Template is null, "still without a template");
            w.Engine.ChooseProjectTemplate(listed.Id, SquireBoy);
            Assert.Equal("Desde S1", w.Engine.GetProject(listed.Id).Name, "name kept");
        });

        t.Add("projects: a template update shows its impact and keeps the switches (D21, D70)", () =>
        {
            using var w = new World();
            var id = w.CopyOfSquireBoy().Summary.Id;
            var project = w.Engine.CreateProject("Escape from Tarkov", id);
            var v1 = w.Engine.GetTemplate(id).Categories;
            var whinging = ByName(v1, "Whinging");
            w.Engine.SetCategoryEnabled(project.Id, whinging.Id, false);
            Assert.Fails(ErrorCodes.ProjectUpToDate, () => w.Engine.PreviewTemplateUpdate(project.Id));

            var reviving = ByName(v1, "Reviving");
            var enemy = ByName(v1, "Enemy");
            var sit = ByName(v1, "Sit");
            w.Engine.UpdateCategory(id, reviving.Id, new CategoryUpdateRequest(Name: "Healing"));
            w.Engine.UpdateCategory(id, enemy.Id, new CategoryUpdateRequest(Definition: "El hablante avisa de jugadores enemigos.", Language: Languages.Spanish));
            w.Engine.RemoveCategory(id, sit.Id);
            var grenade = w.Engine.AddCategory(id, new CategoryAddRequest("Grenade", "Tactical")).CategoryId;
            var extract = w.Engine.AddCategory(id, new CategoryAddRequest("Extract", "Tactical")).CategoryId;
            w.Engine.UpdateCategory(id, grenade, new CategoryUpdateRequest(Definition: "Granada."));
            w.Engine.UpdateCategory(id, extract, new CategoryUpdateRequest(Definition: "Extracción."));
            Assert.Equal(1, w.Engine.GetProject(project.Id).Template!.Version, "a draft changes no project");
            var published = w.Engine.PublishTemplate(id);
            Assert.True(published.Summary is { LatestVersion: 2, ProjectCount: 1, ProjectsBehind: 1 }, "version 2; one project behind");
            Assert.True(w.Engine.GetProject(project.Id).Template is { Version: 1, LatestVersion: 2, UpdateAvailable: true }, "the project shows the new version");

            var preview = w.Engine.PreviewTemplateUpdate(project.Id);
            Assert.True(preview is { FromVersion: 1, ToVersion: 2, UnchangedCount: 26 }, $"from 1 to 2, 26 unchanged ({preview.UnchangedCount})");
            var kinds = preview.Changes.Select(c => c.Change + ":" + (c.After ?? c.Before)!.Name).OrderBy(x => x, StringComparer.Ordinal);
            Assert.Equal("added:Extract,added:Grenade,changed:Enemy,changed:Healing,removed:Sit", string.Join(",", kinds), "changes");
            var rename = preview.Changes.Single(c => c.CategoryId == reviving.Id);
            Assert.True(rename is { NameChanged: true, TextChanged: false, EnabledBefore: true }, "Reviving renamed");
            Assert.True(preview.Changes.Single(c => c.CategoryId == enemy.Id) is { TextChanged: true, NameChanged: false }, "Enemy redefined");
            Assert.True(preview.Changes.Single(c => c.CategoryId == sit.Id).EnabledBefore == true, "Sit was on");

            Assert.Fails(ErrorCodes.ProjectUpdateStale, () => w.Engine.ApplyTemplateUpdate(project.Id, new TemplateUpdateRequest(3, [])));
            var updated = w.Engine.ApplyTemplateUpdate(project.Id, new TemplateUpdateRequest(2, [grenade]));
            Assert.True(updated.Template is { Version: 2, LatestVersion: 2, UpdateAvailable: false, CategoryCount: 30 }, "version 2 with 30 categories");
            Assert.True(updated.Categories.Single(c => c.Category.Id == grenade).Enabled, "Grenade switched on");
            Assert.True(!updated.Categories.Single(c => c.Category.Id == extract).Enabled, "Extract left off");
            Assert.True(!updated.Categories.Single(c => c.Category.Id == whinging.Id).Enabled, "Whinging still off");
            Assert.Equal("Healing", updated.Categories.Single(c => c.Category.Id == reviving.Id).Category.Name, "renamed in the project");
            Assert.True(updated.Categories.All(c => c.Category.Id != sit.Id), "Sit gone");
            Assert.Equal(28, updated.Template!.EnabledCount, "28 on");
            Assert.Equal(0, w.Engine.GetTemplate(id).Summary.ProjectsBehind, "no project behind");
        });

        t.Add("projects: a deleted template leaves the project its copy", () =>
        {
            using var w = new World();
            var id = w.CopyOfSquireBoy().Summary.Id;
            var project = w.Engine.CreateProject("P", id);
            w.Engine.DeleteTemplate(id);
            var info = w.Engine.GetProject(project.Id).Template!;
            Assert.True(info is { TemplateDeleted: true, Version: 1, CategoryCount: 29, LatestVersion: null }, "copy kept, no versions");
            Assert.Equal("Tarkov PMC", info.Name, "the name it had");
            Assert.Fails(ErrorCodes.ProjectTemplateMissing, () => w.Engine.PreviewTemplateUpdate(project.Id));
            var sit = ByName(w.Engine.GetProjectCategories(project.Id).Categories.Select(c => c.Category), "Sit");
            Assert.Equal(28, w.Engine.SetCategoryEnabled(project.Id, sit.Id, false).Template!.EnabledCount, "switches still work");
            Assert.Equal(GameCommunication, w.Engine.SuggestedTemplateId(), "a deleted template is not proposed");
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
            Assert.Equal(ProcessingLimits.Defaults, w.Engine.GetProcessingSettings(), "prototype defaults: on, 0.65, 0.10, 10 s");
            Assert.Equal("normal", VoiceStrictness.Match(0.65, 0.10)?.Key, "the defaults are the «Normal» step");
            var set = w.Engine.SetProcessingSettings(new ProcessingSettingsDto(false, 0.5, 0.05, 30));
            Assert.Equal(new ProcessingSettingsDto(false, 0.5, 0.05, 30), set, "stored");
            Assert.Equal("veryLenient", VoiceStrictness.Match(set.VoiceMinSimilarity, set.VoiceMargin)?.Key, "«Muy permisiva»");
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { ClipMaxSeconds = 1 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { ClipMaxSeconds = 31 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { VoiceMinSimilarity = 0.99 }));
            Assert.Fails(ErrorCodes.SettingsOutOfRange, () => w.Engine.SetProcessingSettings(set with { VoiceMargin = -0.1 }));
            w.Engine = w.New();
            Assert.Equal(new ProcessingSettingsDto(false, 0.5, 0.05, 30), w.Engine.GetProcessingSettings(), "kept across a restart");
        });

        t.Add("api: «Usar la de Clipper» through the Host with a waiting version (D72)", async () =>
        {
            using var temp = new TempDir();
            var pipe = "clipper-test-" + Guid.NewGuid().ToString("N");
            var data = temp.Sub("data");
            async Task WithHost(IReadOnlyList<BuiltInTemplate>? builtIns, Func<HostClient, Task> body)
            {
                var app = HostApp.Build(new ClipperHostOptions
                {
                    PipeName = pipe,
                    Engine = new EngineOptions { DataDirectory = data, RecycleBin = new FakeRecycleBin(temp.Sub("bin")), BuiltInTemplates = builtIns },
                });
                await app.StartAsync();
                try
                {
                    using var client = new HostClient(pipe);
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
                Assert.Equal(2, waiting.BuiltInUpdate, "waiting through the Host");
                var accepted = await client.AcceptBuiltInUpdateAsync(SquireBoy);
                Assert.True(accepted.Summary is { LatestVersion: 2, BuiltInUpdate: null, HasDraft: false }, "Clipper's version published, the draft dropped");
                Assert.True(accepted.Categories.All(c => c.Name != "Scav"), "Clipper's categories");
            });
        });

        t.Add("api: templates, a project's categories and its update through the Host", async () =>
        {
            using var temp = new TempDir();
            var pipe = "CrossVoiceClipper.Tests." + Guid.NewGuid().ToString("N");
            var app = HostApp.Build(new ClipperHostOptions
            {
                PipeName = pipe,
                Engine = new EngineOptions { DataDirectory = temp.Sub("data"), RecycleBin = new FakeRecycleBin(temp.Sub("bin")) },
            });
            await app.StartAsync();
            try
            {
                using var client = new HostClient(pipe);
                await client.CompleteFirstStartAsync(new FirstStartRequest(Languages.English, temp.Sub("Library")));
                var templates = await client.TemplatesAsync();
                Assert.Equal(2, templates.Count, "two built-in templates");
                Assert.Equal(GameCommunication, await client.SuggestedTemplateAsync(), "suggested template");
                await Assert.FailsAsync(ErrorCodes.TemplateReadOnly, () => client.RenameTemplateAsync(SquireBoy, "x"));
                Assert.Equal(50, (await client.CategorySuggestionsAsync()).Suggestions.Count, "suggestions");
                var builtInDraft = await client.AddCategoryAsync(SquireBoy, new CategoryAddRequest("Nueva", null));
                var suggested = await client.ApplySuggestionAsync(SquireBoy, builtInDraft.CategoryId, "goodbye");
                Assert.True(suggested.Summary.HasDraft && suggested.Categories.Any(c => c.Name == "Goodbye"), "a built-in template edited through the Host (D72)");
                Assert.Equal(null, (await client.KeepBuiltInEditsAsync(SquireBoy)).Summary.BuiltInUpdate, "keep with nothing pending");
                Assert.Equal(1, (await client.AcceptBuiltInUpdateAsync(SquireBoy)).Summary.LatestVersion, "accept with nothing pending");
                await client.DiscardDraftAsync(SquireBoy);
                var copy = await client.CreateTemplateAsync(new TemplateCreateRequest("Mine", SquireBoy));
                var project = await client.CreateProjectAsync("Tarkov", copy.Summary.Id);
                Assert.Equal(29, project.Template!.EnabledCount, "created with the copy");
                var yes = ByName(copy.Categories, "Yes");
                var draft = await client.UpdateCategoryAsync(copy.Summary.Id, yes.Id, new CategoryUpdateRequest(Name: "Aye"));
                Assert.Equal(1, draft.ChangeCount, "one change in the draft");
                await Assert.FailsAsync(ErrorCodes.CategoryNameTaken, () => client.AddCategoryAsync(copy.Summary.Id, new CategoryAddRequest("no", null)));
                await client.PublishTemplateAsync(copy.Summary.Id);
                var preview = await client.PreviewTemplateUpdateAsync(project.Id);
                Assert.True(preview.Changes.Single() is { NameChanged: true }, "the rename");
                var categories = await client.ApplyTemplateUpdateAsync(project.Id, new TemplateUpdateRequest(preview.ToVersion, null!));
                Assert.True(categories.Categories.Any(c => c.Category.Name == "Aye"), "updated");
                var off = await client.SetCategoryEnabledAsync(project.Id, yes.Id, false);
                Assert.Equal(28, off.Template!.EnabledCount, "switched off");
                var audio = await client.SetProjectAudioAsync(project.Id, true);
                Assert.Equal(true, audio.NoiseReductionOverride, "audio override");
                var settings = await client.SetProcessingSettingsAsync(new ProcessingSettingsDto(true, 0.72, 0.13, 8));
                Assert.Equal(8, (await client.ProcessingSettingsAsync()).ClipMaxSeconds, "processing settings");
                await Assert.FailsAsync(ErrorCodes.SettingsOutOfRange, () => client.SetProcessingSettingsAsync(settings with { ClipMaxSeconds = 50 }));
                await client.DeleteTemplateAsync(copy.Summary.Id);
                Assert.True((await client.ProjectAsync(project.Id)).Template!.TemplateDeleted, "the project keeps its copy");
            }
            finally
            {
                await app.StopAsync();
                await app.DisposeAsync();
            }
        });
    }
}
