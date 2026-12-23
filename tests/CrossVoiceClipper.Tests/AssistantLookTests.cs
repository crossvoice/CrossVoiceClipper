using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>M7.3 (D275, D276): the assistant that looks at my projects by itself. Its pure parts (the check that can only take words out, a result as the model reads it, nearly
/// the same look), and the whole question through the Engine with a fake model: the tools read only, the check takes a sentence out, Clipper's check of each sentence does not
/// run (D277), and «Parar» keeps the looks.</summary>
static class AssistantLookTests
{
    /// <summary>A model that calls these tools, one step each, then answers, and checks its answer with <paramref name="check"/>.</summary>
    static Func<AssistantToolsPrompt, AssistantToolAnswer> Script(string answer, string check, params (string Name, string Arguments)[][] steps) => prompt =>
    {
        var last = (string?)prompt.Messages[^1]["content"] ?? "";
        if (prompt.Tools is null && last.StartsWith("(Before your answer is shown", StringComparison.Ordinal)) return new AssistantToolAnswer(check, [], true, 100, 5);
        var done = prompt.Messages.Count(m => (string?)m["role"] == "assistant" && m["tool_calls"] is not null);
        if (prompt.Tools is null || done >= steps.Length) return new AssistantToolAnswer(answer, [], true, 100, 20);
        return new AssistantToolAnswer("", [.. steps[done].Select((c, i) => new AssistantToolCall($"c{done}{i}", c.Name, c.Arguments))], true, 100, 10);
    };

    static (string, string) Sql(string sql) => (AssistantTables.Query, new JsonObject { ["sql"] = sql }.ToJsonString());

    public static void Register(TestRunner t)
    {
        t.Add("look: an answer in pieces, the check's changes that only take words out, and what is left", () =>
        {
            var answer = "There are **12** clips. Most are Mr. Smith's, e.g. 7 of them.\n\n- One (a) here. Two there.\n| a | b |\n|---|---|\n| 1 | 2 |\n\nEnd.";
            var lines = AssistantTables.Pieces(answer);
            var (listed, where) = AssistantTables.Numbered(lines);
            Assert.Equal("[1] There are **12** clips.\n[2] Most are Mr. Smith's, e.g. 7 of them.\n[3] One (a) here.\n[4] Two there.\n[5] | a | b |\n[6] | 1 | 2 |\n[7] End.", listed,
                "sentences and rows, a list's mark apart; «Mr.» and «e.g.» end nothing");
            Assert.True(AssistantTables.CheckAsking(listed).Contains("\n[7] End.\n", StringComparison.Ordinal), "the check is given the pieces");
            var changes = AssistantTables.Changes("2: Most are Mr. Smith's.\n4: -\n7: The end.\n9: nothing", whole: true, where, lines);
            Assert.True(changes.Count == 3 && changes[2] == "Most are Mr. Smith's." && changes[4] is null && changes[7] is null, "shorter is kept; a changed word leaves it out whole; a number not listed is nothing");
            Assert.Equal("There are **12** clips. Most are Mr. Smith's.\n\n- One (a) here.\n| a | b |\n|---|---|\n| 1 | 2 |", AssistantTables.Without(lines, where, changes), "the rest stays as written");
            // What only introduced a list goes with it when nothing of the list stays, and so does an item with a figure left and no word (D297's runs).
            string Checked(string text, string said) { var l = AssistantTables.Pieces(text); var w = AssistantTables.Numbered(l).Where; return AssistantTables.Without(l, w, AssistantTables.Changes(said, true, w, l)); }
            Assert.Equal("You showed me the Sources tab.", Checked("You showed me the Sources tab. In it there was:\n- A banner.\n- Two files.", "3: -\n4: -"), "an introduction with nothing after it");
            Assert.Equal("You showed me the Sources tab. In it there was:\n- Two files.", Checked("You showed me the Sources tab. In it there was:\n- A banner.\n- Two files.", "3: -"), "with one item left it stays");
            Assert.Equal("", Checked("Of the 171, the history shows:\n\n- **2** had been published\n- **169** were doubtful", "2: **2**\n3: **169**"), "figures without their words say nothing");
            Assert.Equal("All right.\n\nThat is all.", Checked("All right. These are:\n\n| a | b |\n|---|---|\n| 1 | 2 |\n\nThat is all.", "3: -\n4: -"), "a table too");
            Assert.True(AssistantTables.CheckAsking(listed, talked: true).Contains("the guide's text), or what was said before in this conversation, show", StringComparison.Ordinal)
                && AssistantTables.CheckAsking(listed).Contains("the guide's text) show", StringComparison.Ordinal), "with a conversation before, what was said in it counts");
            Assert.True(AssistantTables.Changes("none", true, where, lines).Count == 0 && AssistantTables.Changes("4: -", whole: false, where, lines).Count == 0, "none, or a reply cut off, changes nothing");
            Assert.True(AssistantTables.Shortened("A b c.", "A b c.") is null && AssistantTables.Shortened("A b c.", "a, c") == "a, c" && AssistantTables.Shortened("A b c.", "c a") is null, "only words taken out, in order");
        });

        t.Add("look: a result as the model reads it: lengths and local times said for it, units by a column's name, rows cut with how many there are", () =>
        {
            var local = TimeZoneInfo.CreateCustomTimeZone("plus one", TimeSpan.FromHours(1), "plus one", "plus one");
            Assert.Equal("140600 (2 min 20 s)", AssistantTables.Told("end_ms", 140600L, local), "whole seconds, as clock() writes them");
            Assert.Equal("7580 (7.58 s)", AssistantTables.Told("duration_ms", 7580L, local), "seconds under a minute");
            Assert.Equal("2026-12-11T16:22:38.3066063+00:00 (local 2026-12-11 17:22)", AssistantTables.Told("extracted_utc", "2026-12-11T16:22:38.3066063+00:00", local), "local time");
            Assert.True(AssistantTables.Told("avg_seconds", 2.65, local) == "2.65 s" && AssistantTables.Told("total_hours", 290.06, local) == "290.06 h" && AssistantTables.Told("shared_percent", 47L, local) == "47 %"
                && AssistantTables.Told("largest_share", 0.83, local) == "0.83" && AssistantTables.Told("n", 5L, local) == "5", "units only where the name says one");
            Assert.True(AssistantTables.Told("blob", new byte[] { 1, 2, 3 }, local) == "(3 bytes)" && AssistantTables.Told("x", null, local) == "(none)", "a blob's size; nothing");
            var rows = Enumerable.Range(1, 5).Select(i => (IReadOnlyList<object?>)[(long)i, "text " + i]).ToList();
            Assert.Equal("n | t\n1 | text 1\n2 | text 2\n(the first 2 of 5 rows; for the rest, ask for less or let the database add it up)", AssistantTables.Table(["n", "t"], rows, 5, 21, local), "cut, with the total");
            Assert.Equal("0 rows.", AssistantTables.Table(["n"], [], 0, 100, local), "nothing found");
        });

        t.Add("look: a query of the names that end with something is told that they have their extension after it", () =>
        {
            Assert.True(new[] { "SELECT name FROM source_items WHERE name LIKE '%[OLD]'", "select count(*) from source_items si where lower(si.name) like '%old'", "SELECT name FROM source_items WHERE name NOT LIKE '%4K'" }
                .All(AssistantTables.AsksNameEnd), "asked of the whole name");
            Assert.True(!new[] { "SELECT name FROM source_items WHERE name LIKE '%[OLD].%'", "SELECT name FROM source_items WHERE name LIKE '%S01%'", "SELECT name FROM source_items WHERE name LIKE '%.mkv'",
                "SELECT name FROM source_items WHERE name LIKE '[OLD]%'", "SELECT name FROM voices WHERE name LIKE '%Morty'" }.Any(AssistantTables.AsksNameEnd), "with its extension, or anything else, it is not");
        });

        t.Add("look: a table stays a table through Clipper's check of each sentence, and 1,40 is 1,4", () =>
        {
            var check = new AssistantCheck("cat | n | avg_s\nalpha | 63 | 2.65 s\nbeta | 76 | 1.4 s", ["alpha", "beta"], "average length?", "", Languages.English, _ => false);
            var writer = new AssistantWriter(check);
            writer.Add("Here they are:\n\n| Category | Clips | Avg length |\n|---|---|---|\n| alpha | 63 | 2.65 s |\n| beta | 76 | 1.40 s |\n\nThat is all.");
            writer.Finish(whole: true);
            Assert.True(writer.Left.Count == 0, "nothing left out: " + string.Join(" / ", writer.Left.Select(l => l.Why + " " + l.Sentence)));
            var time = new AssistantCheck("utc | local\n2026-12-10T10:39:12.123+00:00 | 2026-12-10 11:39:12", [], "when?", "", Languages.English, _ => false);
            Assert.True(time.Wrong("It was on 2026-12-10 at 11:39 (local time).") is null && time.Wrong("It was at 11:40.") == AssistantWrong.Number, "a time without its seconds is the same");
            Assert.Equal("Here they are:|- alpha. Clips: 63; Avg length: 2.65 s|- beta. Clips: 76; Avg length: 1.40 s|That is all.", string.Join('|', writer.Lines.Select(l => RichLines.Plain([l]))),
                "the titles stay titles");
        });

        t.Add("look: nearly the same look is one shape, whatever its words and figures", () =>
        {
            var a = AssistantTables.Shape("query", "{\"sql\": \"SELECT * FROM clips WHERE text LIKE '%Morty%' LIMIT 10\"}");
            Assert.Equal(a, AssistantTables.Shape("query", "{\"sql\": \"select *  from clips where text like '%Rick''s%' limit 20\"}"), "the same shape");
            Assert.True(a != AssistantTables.Shape("query", "{\"sql\": \"SELECT * FROM voices WHERE name LIKE '%Morty%'\"}") && a != AssistantTables.Shape("read", "{\"sql\": \"SELECT * FROM clips WHERE text LIKE '%Morty%' LIMIT 10\"}"),
                "another table or another tool is another look");
        });

        t.Add("look: through the Engine, the model looks with its tools, which only read; its check takes a sentence out; the panel has its looks", () =>
        {
            using var a = new AssistantTests.Talk();
            a.Model.Context = AssistantTables.LeastContext;
            var clips = a.Engine.GetClips(a.Project).Total;
            a.Model.Tools = Script("Hay pocos clips. Son de Mando.", "2: -",
                [Sql("SELECT count(*) AS n FROM clips"), Sql("SELECT name FROM app.templates")],
                [Sql("DELETE FROM clips"), Sql("SELECT 1; DELETE FROM clips"), Sql("ATTACH DATABASE 'x.db' AS x"), Sql("PRAGMA journal_mode = DELETE"), Sql("INSERT INTO app.settings VALUES ('a', 'b')")],
                [Sql("SELECT name FROM pragma_table_info('clips') LIMIT 1"), (AssistantTables.Query, "{\"sql\": \"SELECT 1\", \"project\": \"Nowhere\"}")],
                [(AssistantTables.Compare, "{}"), (AssistantTables.Guide, "{\"search\": \"exportar\"}"), (AssistantTables.Read, "{\"file\": \"zzz\"}")]);
            var turn = a.Ask("ASKED: how many clips\nABOUT other\n.", "¿cuántos clips hay y de quién son?");
            Assert.True(turn.State == AssistantTurnState.Done, "answered: " + turn.State + " " + turn.ErrorReason);
            Assert.Equal("Hay pocos clips.", RichLines.Plain(turn.Blocks.First(b => b.Lines is not null).Lines!), "the check took the second sentence out");
            var looks = turn.Blocks.Single(b => b.Looks is not null).Looks!;
            Assert.True(looks is { Ended: true, Looking: false, Checking: false, MostLooks: 30 } && looks.Looks.Count == 12, "every look listed: " + looks.Looks.Count);
            Assert.True(looks.Looks[0] is { Kind: AssistantLookKinds.Query, Tables: ["clips"], State: AssistantLookState.Done, Found: 1 } && looks.Looks[1].Tables is ["templates"], "the tables it read, in Clipper's words");
            Assert.True(looks.Looks.Skip(2).Take(5).All(l => l.State == AssistantLookState.Failed), "nothing but reading goes");
            Assert.Equal(clips, a.Engine.GetClips(a.Project).Total, "the clips are all there");
            var tooled = a.Model.Tooled;
            var first = tooled[0];
            Assert.True(first is { Think: true, MaxTokens: AssistantTables.StepTokens, Tools.Count: 4 } && ((string)first.Messages[0]["content"]!).Contains("Open project: \"", StringComparison.Ordinal)
                && ((string)first.Messages[0]["content"]!).Contains("Clipper's words in Spanish", StringComparison.Ordinal) && (string)first.Messages[^1]["content"]! == "¿cuántos clips hay y de quién son?\n\n(ANSWER IN SPANISH (español, de tú).)",
                "the measured instructions, the first facts, and my question");
            var results = tooled.Where(p => p.Tools is not null).Last().Messages.Where(m => (string?)m["role"] == "tool").Select(m => (string)m["content"]!).ToList();
            Assert.True(results[0].StartsWith("n\n", StringComparison.Ordinal) && results[0].EndsWith("(1 rows)", StringComparison.Ordinal) && results.Skip(2).Take(5).All(r => r.StartsWith("Error: ", StringComparison.Ordinal)),
                "a count read; writing refused: " + string.Join(" / ", results.Skip(2).Take(5)));
            Assert.True(results[7].StartsWith("name\n", StringComparison.Ordinal) && results[8].Contains("there is no project called 'Nowhere'", StringComparison.Ordinal), "the pragmas that describe the tables; another project by its name");
            Assert.True(results[9].Contains("files have enough said to be compared", StringComparison.Ordinal) && results[10].StartsWith("[", StringComparison.Ordinal) && results[11] == "No file has that name.",
                "the comparison, the guide, a file that is not there");
            var check = tooled.Last();
            Assert.True(check.Tools is null && ((string)check.Messages[^1]["content"]!).Contains("[1] Hay pocos clips.\n[2] Son de Mando.", StringComparison.Ordinal)
                && (string?)check.Messages[^2]["content"] == "Hay pocos clips. Son de Mando.", "the check reads its answer in pieces, after what it looked at");
        });

        t.Add("look: Clipper's check of each sentence does not run on its answers (D277): a figure no look gave is shown as the model's check left it", () =>
        {
            using var a = new AssistantTests.Talk();
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Script("Hay 999 clips de **Nadie** en total. Lo he contado yo.", "none", [Sql("SELECT count(*) AS n FROM clips")]);
            var turn = a.Ask("ASKED: how many clips\nABOUT other\n.", "¿cuántos clips hay?");
            Assert.True(turn.State == AssistantTurnState.Done && turn.Blocks.All(b => b.Note is null), "answered, with no note of sentences left out: " + turn.State);
            Assert.Equal("Hay 999 clips de Nadie en total. Lo he contado yo.", RichLines.Plain(turn.Blocks.First(b => b.Lines is not null).Lines!), "as the model's check left it");
        });

        t.Add("look: «Parar» between two looks keeps what it looked at, as a list that has ended", () =>
        {
            using var a = new AssistantTests.Talk(extracted: false);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Script("Nada.", "none", [Sql("SELECT count(*) FROM clips")], [Sql("SELECT count(*) FROM voices")]);
            var held = new TaskCompletionSource();
            a.Model.ToolsGate = p => p.Messages.Count(m => m["tool_calls"] is not null) == 1 ? held.Task : null;
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\n.";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿cuántos clips?", a.Project, AssistantPages.Library));
            a.S.WaitUntil(() => a.Engine.GetAssistantConversation(a.Id).Turns[^1].Blocks.Any(b => b.Looks is { Looks.Count: 1 } l && l.Looks[0].State == AssistantLookState.Done), "the first look", 10);
            var going = a.Engine.GetAssistantConversation(a.Id).Turns[^1];
            Assert.True(going.Blocks.Single().Looks is { Looking: true, Ended: false, Used: 1 } && going.State == AssistantTurnState.Writing, "looking, one look so far: " + going.State);
            a.Engine.CancelAssistant(a.Id);
            var turn = a.Wait();
            Assert.True(turn.State == AssistantTurnState.Cancelled && turn.Blocks.Single().Looks is { Looking: false, Checking: false, Ended: true, Used: 1 }, "stopped, the look stays: " + turn.State);
            held.TrySetResult();
        });

        t.Add("look: nearly the same look again and again is told to answer, and then answers without its tools", () =>
        {
            using var a = new AssistantTests.Talk(extracted: false);
            a.Model.Context = AssistantTables.LeastContext;
            var steps = Enumerable.Range(0, 10).Select(i => new[] { Sql($"SELECT count(*) FROM clips WHERE text LIKE '%word{i}%'") }).ToArray();
            a.Model.Tools = Script("No lo he encontrado.", "none", steps);
            var turn = a.Ask("ASKED: x\nABOUT other\n.", "¿dónde se dice?");
            var results = a.Model.Tooled.Where(p => p.Tools is null).First().Messages.Where(m => (string?)m["role"] == "tool").Select(m => (string)m["content"]!).ToList();
            Assert.True(turn.State == AssistantTurnState.Done && results.Count == 5 && results.Take(3).All(r => !r.StartsWith("You have", StringComparison.Ordinal)) && results.Skip(3).All(r => r == AssistantTables.Circling),
                "three go, then it is told twice and its tools are taken away: " + results.Count);
        });

        t.Add("look: with less context than 32,768 tokens, or a model that does not converse, the assistant answers as before", () =>
        {
            using var a = new AssistantTests.Talk(extracted: false);
            a.Model.Context = 8192;
            a.Ask("ASKED: hello\nABOUT other\n.", "hola");
            Assert.True(a.Model.Tooled.Count == 0 && a.Model.Talked.Count == 1, "M7.1's conversation");
        });
    }
}
