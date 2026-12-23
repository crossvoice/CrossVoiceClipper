using System.IO.Compression;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;

namespace CrossVoiceClipper.Tests;

/// <summary>Images with a question (D292, D293, D295, D294): the zoom's part, how many images a context holds, a pasted PNG
/// written again with only its pixels, llama-server's arguments; and through the Engine with a fake model: the images numbered in the question's own message as data, the zoom's
/// part at its own size, the first request on the words alone, orders that always ask, the wikis' words answered with the images, what is refused, what the conversation keeps,
/// the retry of a call that cannot be read, and the image reader loaded only once an image comes.</summary>
static class AssistantImageTests
{
    /// <summary>A PNG of <paramref name="width"/> × <paramref name="height"/> whose pixel's red is its column and green its row (both modulo 256).</summary>
    internal static byte[] Png(int width, int height)
    {
        var rgba = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                (rgba[(y * width + x) * 4], rgba[(y * width + x) * 4 + 1], rgba[(y * width + x) * 4 + 2], rgba[(y * width + x) * 4 + 3]) = ((byte)x, (byte)y, 40, 255);
        return CoverPng.Write(rgba, width, height, CompressionLevel.Fastest);
    }

    /// <summary>A PNG whose pixels are noise, which no PNG makes smaller: the heaviest an image of its size can be.</summary>
    static byte[] Noise(int width, int height)
    {
        var rgba = new byte[width * height * 4];
        new Random(7).NextBytes(rgba);
        for (var i = 3; i < rgba.Length; i += 4) rgba[i] = 255;
        return CoverPng.Write(rgba, width, height, CompressionLevel.Fastest);
    }

    static uint Crc(byte[] bytes)
    {
        var crc = uint.MaxValue;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return ~crc;
    }

    /// <summary>A PNG's size and pixels.</summary>
    static (byte[] Rgba, int Width, int Height) Read(byte[] png) => CoverPng.Decode(png, 8192, int.MaxValue) ?? throw new InvalidOperationException("not a PNG");

    static byte[] FromAddress(string address)
    {
        Assert.True(address.StartsWith("data:image/png;base64,", StringComparison.Ordinal), "a data address: " + address[..Math.Min(40, address.Length)]);
        return Convert.FromBase64String(address["data:image/png;base64,".Length..]);
    }

    static AssistantImageDto Add(AssistantTests.Talk a, int width = 300, int height = 200) =>
        a.Engine.AddAssistantImageAsync(a.Id, new MemoryStream(Png(width, height))).GetAwaiter().GetResult();

    /// <summary>A model that zooms where it is told, one step each, then answers.</summary>
    static Func<AssistantToolsPrompt, AssistantToolAnswer> Zooms(string answer, params string[] calls) => prompt =>
    {
        var done = prompt.Messages.Count(m => (string?)m["role"] == "assistant" && m["tool_calls"] is not null);
        if (prompt.Tools is null || done >= calls.Length) return new AssistantToolAnswer(answer, [], true, 100, 20);
        var call = calls[done];
        var name = call.StartsWith('{') && call.Contains("\"search\"", StringComparison.Ordinal) ? AssistantImages.Guide : AssistantImages.Zoom;
        return new AssistantToolAnswer("", [new AssistantToolCall($"c{done}", name, call)], true, 100, 10);
    };

    static ClipperException Refused(string reason, Action ask)
    {
        var error = Assert.Fails(ErrorCodes.AssistantNotReady, ask);
        Assert.Equal(reason, error.Args.GetValueOrDefault("reason"), "the reason");
        return error;
    }

    public static void Register(TestRunner t)
    {
        t.Add("images: the zoom's part in pixels, from thousandths as the model writes them; how many images a context holds", () =>
        {
            Assert.Equal((0, 0, 1200, 675, "left 0, top 0, right 500, bottom 500"), AssistantImages.Part(2400, 1350, 0, 0, 500, 500), "a quarter");
            Assert.Equal((1200, 675, 1200, 675, "left 500, top 500, right 1000, bottom 1000"), AssistantImages.Part(2400, 1350, 1000, 1000, 500, 500), "corners in either order");
            Assert.Equal((1140, 641, 120, 68, "left 475, top 475, right 525, bottom 525"), AssistantImages.Part(2400, 1350, 500, 500, 500, 500), "at least 50 thousandths each way");
            Assert.Equal((2328, 0, 72, 40, "left 970, top 0, right 1000, bottom 30"), AssistantImages.Part(2400, 1350, 990, -20, 2000, 10), "within the image, as measured");
            Assert.True(AssistantImages.ForContext(32_768) == 10 && AssistantImages.ForContext(8192) == 4 && AssistantImages.ForContext(16_384) == 10 && AssistantImages.ForContext(4096) == 0
                && AssistantImages.ForContext(0) == 10, "10 at 32,768, 4 at the floor's 8,192, none at 4,096");
            Assert.True(AssistantImages.LooksLikeCall("") && AssistantImages.LooksLikeCall("<tool_call>\n{\"name\": \"zoom\"}") && AssistantImages.LooksLikeCall("{\"image\": 2, \"left\": 0}")
                && !AssistantImages.LooksLikeCall("En la imagen 2 sale «Dudoso»."), "a call written as words is no answer");
        });

        t.Add("images: a pasted PNG is written again with only its pixels; its part at its own size, and a smaller copy", () =>
        {
            var png = Png(300, 200);
            // A text chunk after the header, as a capture tool may write: it is left out.
            var tagged = png[..33].Concat(new byte[] { 0, 0, 0, 4, (byte)'t', (byte)'E', (byte)'X', (byte)'t', (byte)'a', (byte)'=', (byte)'b', 0 }).ToList();
            var crc = Crc(tagged.Skip(33 + 4).Take(8).ToArray());
            tagged.AddRange([(byte)(crc >> 24), (byte)(crc >> 16), (byte)(crc >> 8), (byte)crc]);
            tagged.AddRange(png[33..]);
            var image = PastedImage.Read(tagged.ToArray())!;
            Assert.True(image is { Width: 300, Height: 200 } && !System.Text.Encoding.ASCII.GetString(image.Png).Contains("tEXt", StringComparison.Ordinal), "its pixels and nothing else");
            Assert.True(PastedImage.Read("not a png"u8) is null && PastedImage.Read(Png(4097, 10)) is null, "not a PNG, or wider than 4,096");
            var part = Read(image.Crop(10, 20, 30, 40));
            Assert.True(part is { Width: 30, Height: 40 } && part.Rgba[0] == 10 && part.Rgba[1] == 20 && part.Rgba[(39 * 30 + 29) * 4] == 39 && part.Rgba[(39 * 30 + 29) * 4 + 1] == 59,
                "the part's own pixels, at their own size");
            var small = image.Within(100);
            Assert.True(small is { Width: 100, Height: 67 } && Read(small.Png).Width == 100 && image.Within(400) == image, "smaller, or itself when it is small already");
        });

        t.Add("images: llama-server gets the image reader and an image's tokens only when it is given", () =>
        {
            var plain = LlamaServerLauncher.Arguments("m.gguf", 32_768, 5000, null, 2048);
            var reading = LlamaServerLauncher.Arguments("m.gguf", 32_768, 5000, null, 2048, "r.gguf");
            Assert.True(!plain.Contains("--mmproj") && !plain.Contains("--image-max-tokens"), "nothing without it");
            Assert.Equal(string.Join(' ', plain) + " --mmproj r.gguf --image-max-tokens 1024", string.Join(' ', reading), "the measured arguments, after Clipper's own");
        });

        t.Add("images: three with no words: no first request, the images numbered as data in my message, a zoom at its own size, the guide, the answer, and the turn lists them", () =>
        {
            using var a = new AssistantTests.Talk(images: AssistantImageStates.Ready);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Zooms("En la **imagen 2** sale la Biblioteca.", "{\"image\": 2, \"left\": 0, \"top\": 0, \"right\": 500, \"bottom\": 500}", "{\"search\": \"dudosos\"}");
            var images = new[] { Add(a, 300, 200), Add(a, 640, 360), Add(a, 100, 100) };
            var asked = a.Model.Asked.Count;
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("", a.Project, AssistantPages.Library, Images: [.. images.Select(i => i.Id)]));
            var turn = a.Wait();
            Assert.True(turn.State == AssistantTurnState.Done, "answered: " + turn.State + " " + turn.ErrorReason);
            Assert.Equal(asked, a.Model.Asked.Count, "an image alone is a question: no first request");
            Assert.Equal("En la imagen 2 sale la Biblioteca.", RichLines.Plain(turn.Blocks.First(b => b.Lines is not null).Lines!), "the model's answer");
            Assert.True(turn.Images is { Count: 3 } shown && shown.Select(i => (i.Id, i.Width, i.Height)).SequenceEqual(images.Select(i => (i.Id, i.Width, i.Height))), "the turn's images, in order");
            var looks = turn.Blocks.Single(b => b.Looks is not null).Looks!;
            Assert.True(looks.Looks is [{ Kind: AssistantLookKinds.Zoom, Words: "2", State: AssistantLookState.Done }, { Kind: AssistantLookKinds.Guide, Words: "dudosos" }] && looks.MostLooks == AssistantImages.MostSteps,
                "the zoom on the second image, then the guide");
            var first = a.Model.Tooled[0];
            Assert.True(first is { Think: true, MaxTokens: AssistantImages.StepTokens, Temperature: AssistantImages.Temperature, TopP: AssistantImages.TopP, TopK: AssistantImages.TopK, Tools.Count: 2 }
                && (string)first.Messages[0]["content"]! == AssistantImages.Instructions(true), "the measured instructions, tools and settings");
            var parts = (JsonArray)first.Messages[^1]["content"]!;
            Assert.True(parts.Count == 7 && (string?)parts[0]!["text"] == "Image 1:" && (string?)parts[4]!["text"] == "Image 3:" && (string?)parts[^1]!["text"] == $"(No words: only the images.)\n\n[Answer in {(turn.Language == Languages.Spanish ? "Spanish" : "English")}.]",
                "each image after its number, then the words and the language: " + string.Join(" | ", parts.Select(p => (string?)p!["text"] ?? "(image)")));
            Assert.True(Read(FromAddress((string)parts[3]!["image_url"]!["url"]!)) is { Width: 640, Height: 360 }, "the second image, whole");
            var zoomed = (JsonArray)a.Model.Tooled[1].Messages.Single(m => (string?)m["role"] == "tool")["content"]!;
            Assert.True((string?)zoomed[0]!["text"] == "Image 2, the part left 0, top 0, right 500, bottom 500:" && Read(FromAddress((string)zoomed[1]!["image_url"]!["url"]!)) is { Width: 320, Height: 180 },
                "the zoom's part at its own size, as data");
            Assert.True(((string)a.Model.Tooled[2].Messages[^1]["content"]!).StartsWith('['), "the guide's sections");
            Assert.True(a.Engine.GetAssistantImage(a.Id, images[1].Id).Length > 0, "shown again in the panel");
            var said = a.Engine.ReadDiagnostics().Single(d => d.Code == EventCodes.AssistantAnswered && d.Args.ContainsKey("images")).Args;
            Assert.True(said["images"] == "3" && said["pixels"] == "300x200,640x360,100x100" && said["zooms"] == "1" && said.Values.All(v => !v.Contains("base64", StringComparison.Ordinal)),
                "the diagnostics say how many, their size and the zooms; nothing of what they show");
            // A later question without images: the first request, as measured, is not told of one without words; the answer reads that there were images, which it does not get.
            a.Ask("ABOUT other\n.", "¿y qué hago ahora?");
            Assert.True((a.Model.Asked[^1].Scene.Earlier ?? []).All(e => e.Question.Length > 0), "no empty question in the first request");
            var later = a.Model.Tooled.Last(p => p.Tools is not null).Messages;
            Assert.True(later.Any(m => ToolConversation.Text(m["content"]) == "[with 3 images, not shown again]") && later.All(m => m["content"] is not JsonArray), "it reads that there were three, not shown again");
        });

        t.Add("images: ten of the heaviest and six zooms fit what llama-server takes in one request (100 MiB); a heavy one goes at the size the model sees, the rest as they are", () =>
        {
            // The sizes llama-server gives them (mtmd's Qwen3-VL resize), whole tokens of 32 pixels.
            Assert.True(AssistantImages.Seen(2400, 1350) == (1344, 768) && AssistantImages.Seen(1900, 1500) == (1152, 896) && AssistantImages.Seen(1000, 700) == (1000, 700)
                && AssistantImages.Seen(4096, 4096) == (1024, 1024), "1,024 tokens at most, never larger");
            var plain = PastedImage.Read(Png(2400, 1350))!;
            Assert.True(ReferenceEquals(plain.ToSend(), plain.Png), "a light one goes as it is");
            // A flat colour stays that colour when it is made smaller, at a size that does not divide it.
            var flat = new byte[100 * 70 * 4];
            for (var i = 0; i < flat.Length; i += 4) (flat[i], flat[i + 1], flat[i + 2], flat[i + 3]) = (200, 100, 50, 255);
            var small = Read(new PastedImage(CoverPng.Write(flat, 100, 70, CompressionLevel.Fastest), 100, 70).Within(33).Png);
            Assert.True(small is { Width: 33, Height: 23 } && small.Rgba.Chunk(4).All(q => q is [200, 100, 50, 255]), "a flat colour");

            using var a = new AssistantTests.Talk(images: AssistantImageStates.Ready);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Zooms("Diez.", [.. Enumerable.Range(1, AssistantImages.MostZooms).Select(n => $"{{\"image\": {n}, \"left\": 0, \"top\": 0, \"right\": 1000, \"bottom\": 1000}}")]);
            var heavy = Noise(1200, 1000);
            // Sent as they are, these sixteen would be over the limit.
            Assert.True(heavy.Length > AssistantImages.SentBytes && 16L * heavy.Length * 4 / 3 > 100L * 1024 * 1024, "heavy: " + heavy.Length);
            var ids = Enumerable.Range(0, AssistantImages.Most).Select(_ => a.Engine.AddAssistantImageAsync(a.Id, new MemoryStream(heavy)).GetAwaiter().GetResult().Id).ToList();
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿Qué se ve?", a.Project, AssistantPages.Library, Images: ids));
            var turn = a.Wait(60);
            Assert.True(turn.State == AssistantTurnState.Done, "answered: " + turn.State + " " + turn.ErrorReason);
            var addresses = a.Model.Tooled[^1].Messages.Select(m => m["content"]).OfType<JsonArray>().SelectMany(m => m).Select(q => (string?)q!["image_url"]?["url"]).OfType<string>().ToList();
            Assert.Equal(AssistantImages.Most + AssistantImages.MostZooms, addresses.Count, "ten images and six zooms");
            Assert.True(addresses.Sum(x => (long)x.Length) < 95L * 1024 * 1024, $"in one request: {addresses.Sum(x => (long)x.Length) / 1048576.0:0.0} MiB");
            Assert.True(addresses.Distinct().All(x => Read(FromAddress(x)) is { Width: 1120, Height: 928 }), "at the size the model sees");
            // The heaviest a copy can be: 1,024 tokens whole.
            var most = new PastedImage(Noise(1400, 1400), 1400, 1400).ToSend().Length;
            Assert.True(16L * most * 4 / 3 < 95_000_000, $"sixteen of the heaviest copies: {16L * most * 4 / 3 / 1e6:0.0} MB");
        });

        t.Add("images: an image alone is answered in Clipper's language, any of the 30, named as every other request names it (I4)", () =>
        {
            using var a = new AssistantTests.Talk(images: AssistantImageStates.Ready);
            a.Model.Tools = Zooms("Die Bibliothek.");
            a.Engine.SetLanguage("de");
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("", a.Project, AssistantPages.Library, Images: [Add(a).Id]));
            var turn = a.Wait();
            Assert.True(turn is { State: AssistantTurnState.Done, Language: "de" }, $"in German: {turn.State} {turn.Language}");
            var said = (string?)((JsonArray)a.Model.Tooled[0].Messages[^1]["content"]!)[^1]!["text"];
            Assert.Equal($"(No words: only the images.)\n\n[Answer in {AssistantTongue.AnswerIn("de")}.]", said ?? "", "by its name, its own and its register");
        });

        t.Add("images: Qwen4 answers a question with images in the question's language too, reads its words for the wikis, and an order with one asks in any language (D292, D296)", () =>
        {
            using var a = new AssistantTests.Talk(ability: null, converses: null, mode: AssistantModes.Ask, images: AssistantImageStates.Ready);
            a.Use("qwen4-35b-a3b-ud-iq2_m");
            a.Engine.SetAssistantMode(AssistantModes.Auto);
            a.Engine.SetLanguage("es");
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Zooms("La Bibliothèque.");
            a.Model.Answer = (_, _) => "ASKED: x\nABOUT other\n...";
            AssistantTurnDto Ask(string question)
            {
                a.Engine.AskAssistant(a.Id, new AssistantAskRequest(question, a.Project, AssistantPages.Library, Images: [Add(a).Id]));
                return a.Wait();
            }
            string Said() => (string?)((JsonArray)a.Model.Tooled[^1].Messages.Last(m => m["content"] is JsonArray)["content"]!)[^1]!["text"] ?? "";
            foreach (var (question, language) in new[] { ("Qu'est-ce qu'on voit sur cette page ?", "fr"), ("Was sieht man auf dieser Seite?", "de"), ("このページには何がありますか？", "ja") })
            {
                var turn = Ask(question);
                Assert.True(turn is { State: AssistantTurnState.Done } && turn.Language == language && turn.Blocks[0].Lines is not null, $"«{question}»: {turn.State} {turn.Language}, with no line before the answer");
                Assert.Equal($"{question}\n\n[Answer in {AssistantTongue.AnswerIn(language)}.]", Said(), "asked for in its language");
            }
            // One asked for in the chat is kept with images too.
            Assert.Equal("it", Ask("answer in Italian: what is on this page?").Language, "asked for");
            Assert.Equal("it", Ask("¿qué se ve en esta página?").Language, "and kept");
            a.Engine.ForgetAssistantConversation(a.Id);

            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT internet\n";
            var web = Ask("Cherche les répliques de ce personnage");
            Assert.True(web.Language == "fr" && web.Blocks.Any(b => b.Note?.Key == "Assistant.Image.NoWeb"), "French words for a character's lines: a search goes without images, and it says so");

            // German goes by itself in «Revisión automática» without an image, and asks with one.
            var tools = a.Model.Tooled.Count;
            a.Model.Answer = (_, _) => "ASKED: x\nDO\nnoise reduction off";
            var card = a.Card(Ask("Schalte die Rauschunterdrückung in diesem Projekt aus"));
            Assert.True(card.Open && card.Steps[0].State == AssistantStepState.Waiting && a.Model.Tooled.Count == tools, "with an image it waits for my press");
            Assert.True(a.Ended(a.Card(a.Ask("DO\nnoise reduction off", "Schalte die Rauschunterdrückung in diesem Projekt aus")).Id) is { Open: false }, "without one it goes by itself");
        });

        t.Add("images: with words the first request reads them alone; an order becomes its card, which asks also in «Revisión automática»; the wikis' words are answered with the images", () =>
        {
            using var a = new AssistantTests.Talk(images: AssistantImageStates.Ready, mode: AssistantModes.Auto);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Zooms("Es Mando.");
            var image = Add(a);
            a.Model.Answer = (_, _) => "ASKED: x\nDO\nshow the doubtful clips\napprove the doubtful clips of \"Mando\"";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("Aprueba los dudosos de Mando", a.Project, AssistantPages.Library, Images: [image.Id]));
            var turn = a.Wait();
            Assert.Equal("Aprueba los dudosos de Mando", a.Model.Asked[^1].Question, "the first request reads the question alone");
            var card = a.Card(turn);
            Assert.True(card.Open && card.Steps.All(s => s.State == AssistantStepState.Waiting), "the card waits for my press, with an image, in «Revisión automática»");
            Assert.True(a.Model.Tooled.Count == 0, "an order is not answered by the images' loop");

            image = Add(a);
            a.Model.Answer = (_, _) => "ASKED: x\nCANNOT internet\n";
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("busca en la wiki las frases de este personaje", a.Project, AssistantPages.Library, Images: [image.Id]));
            turn = a.Wait();
            Assert.True(turn.State == AssistantTurnState.Done && turn.Blocks.All(b => b.Web is null) && turn.Blocks.Any(b => b.Note?.Key == "Assistant.Image.NoWeb"),
                "answered with the images, never with the wikis, and it says so: " + string.Join(", ", turn.Blocks.Select(b => b.Note?.Key ?? b.Text?.Key)));
            Assert.Equal("Es Mando.", RichLines.Plain(turn.Blocks.First(b => b.Lines is not null).Lines!), "the images' answer");
        });

        t.Add("images: refused when the model reads none, its reader is missing, they are too many, with a pasted text, or one was not sent; an image that is not one", () =>
        {
            using (var none = new AssistantTests.Talk(extracted: false, images: AssistantImageStates.Model))
            {
                var image = Add(none);
                Assert.Equal(AssistantImageStates.Model, none.Engine.GetAssistant().Images!.State, "the panel knows");
                Refused("imagesModel", () => none.Engine.AskAssistant(none.Id, new AssistantAskRequest("¿qué es esto?", Images: [image.Id])));
            }
            using (var missing = new AssistantTests.Talk(extracted: false, images: AssistantImageStates.Missing))
                Refused("imagesMissing", () => missing.Engine.AskAssistant(missing.Id, new AssistantAskRequest("¿qué es esto?", Images: [Add(missing).Id])));
            using var a = new AssistantTests.Talk(extracted: false, images: AssistantImageStates.Ready);
            a.Model.Context = 8192;
            Assert.Equal(4, a.Engine.GetAssistant().Images!.Most, "the floor's context holds 4");
            var five = Enumerable.Range(0, 5).Select(_ => Add(a).Id).ToList();
            Refused("images", () => a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿qué ha cambiado?", Images: five)));
            Refused("imageAndText", () => a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿y esto?", Pasted: "uno\ndos\ntres\ncuatro\ncinco", Images: [five[0]])));
            Refused("imageGone", () => a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿y esto?", Images: [Guid.NewGuid()])));
            Refused("image", () => a.Engine.AddAssistantImageAsync(a.Id, new MemoryStream("GIF89a"u8.ToArray())).GetAwaiter().GetResult());
            // Eleven sent: the first one goes, as no question takes more than 10.
            var sent = Enumerable.Range(0, 11).Select(_ => Add(a).Id).ToList();
            Assert.Fails(ErrorCodes.AssistantGone, () => a.Engine.GetAssistantImage(a.Id, sent[0]));
            Assert.True(a.Engine.GetAssistantImage(a.Id, sent[^1]).Length > 0, "the last one waits");
            // «×» in the box: it leaves the Engine's memory, and the next one takes no other's place.
            a.Engine.RemoveAssistantImage(a.Id, sent[5]);
            Assert.Fails(ErrorCodes.AssistantGone, () => a.Engine.GetAssistantImage(a.Id, sent[5]));
            var next = Add(a);
            Assert.True(a.Engine.GetAssistantImage(a.Id, sent[1]).Length > 0 && a.Engine.GetAssistantImage(a.Id, next.Id).Length > 0, "the others stay");
        });

        t.Add("images: an earlier question's images are kept smaller once a later one has its own; asked again with them; «+» forgets them all", () =>
        {
            using var a = new AssistantTests.Talk(extracted: false, images: AssistantImageStates.Ready);
            a.Model.Context = AssistantTables.LeastContext;
            a.Model.Tools = Zooms("Vale.");
            var first = Add(a, 2000, 1000);
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿qué es?", Images: [first.Id]));
            a.Wait();
            Assert.Equal(2000, Read(a.Engine.GetAssistantImage(a.Id, first.Id)).Width, "whole while it is the last one");
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿y esta?", Images: [Add(a).Id]));
            a.Wait();
            a.S.WaitUntil(() => Read(a.Engine.GetAssistantImage(a.Id, first.Id)).Width == AssistantImages.ShownSide, "the earlier one smaller", 10);
            Assert.Equal(640, Read(a.Engine.GetAssistantImage(a.Id, first.Id)).Height, "in proportion");
            // «Reintentar»: an image already asked with goes again.
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿qué es?", Images: [first.Id]));
            Assert.True(a.Wait() is { State: AssistantTurnState.Done, Images: [{ Width: 2000, Height: 1000 }] }, "asked again, with its size as pasted");
            var waiting = Add(a);
            a.Engine.ForgetAssistantConversation(a.Id);
            Assert.Fails(ErrorCodes.AssistantGone, () => a.Engine.GetAssistantImage(a.Id, first.Id));
            Assert.Fails(ErrorCodes.AssistantGone, () => a.Engine.GetAssistantImage(a.Id, waiting.Id));
        });

        t.Add("images: a call llama-server cannot read is asked again without thinking, then without tools; a last answer that is a call is asked once more in words", () =>
        {
            using var a = new AssistantTests.Talk(extracted: false, images: AssistantImageStates.Ready);
            a.Model.Context = AssistantTables.LeastContext;
            var steps = 0;
            a.Model.Tools = prompt =>
            {
                steps++;
                if (steps <= 2) throw new ClipperException(ErrorCodes.AssistantFailed, "llama-server answered 500: Failed to parse tool call arguments as JSON", ClipperException.Arg("reason", "llm"));
                if (steps == 3) return new AssistantToolAnswer("<tool_call>\n{\"name\": \"zoom\", \"arguments\": {\"image\": 1}}", [], true, 100, 10);
                return new AssistantToolAnswer("Es una ventana de Clipper.", [], true, 100, 10);
            };
            a.Engine.AskAssistant(a.Id, new AssistantAskRequest("¿qué es?", Images: [Add(a).Id]));
            var turn = a.Wait();
            Assert.Equal("Es una ventana de Clipper.", RichLines.Plain(turn.Blocks.First(b => b.Lines is not null).Lines!), "answered in the end");
            var tooled = a.Model.Tooled;
            Assert.True(tooled.Count == 4 && tooled[0] is { Think: true, Tools: not null } && tooled[1] is { Think: false, Tools: not null } && tooled[2] is { Think: false, Tools: null }
                && tooled[3] is { Think: false, Tools: null } && (string?)tooled[3].Messages[^1]["content"] == AssistantImages.Nudge,
                "without thinking, then without tools, then once more in words: " + string.Join(" / ", tooled.Select(p => $"{p.Think} {p.Tools is not null}")));
        });

        t.Add("images: the image reader is part of Qwen4's package (250 A): in its size, downloaded with it, fetched by a PC that has the model while the model works", async () =>
        {
            var model = new AssistantTests.FakeAssistant { Context = AssistantTables.LeastContext };
            using var fixture = new ModelTests.Fixture(withQwen4: true, withProjector: true, assistant: new AssistantOptions { Model = model, Ability = "alone" });
            var engine = fixture.Engine;
            engine.StartModels();
            var models = await fixture.WaitAsync(m => m.Ready);
            var qwen4 = models.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m");
            var reader = fixture.StorePath("llm/qwen4/mmproj-F16.gguf");
            Assert.True(qwen4 is { SizeBytes: 107_000, DoneBytes: 107_000, State: PackageState.Ready } && File.Exists(reader), $"its size counts the reader, downloaded with it: {qwen4.SizeBytes}");
            Assert.True(models.Llms.Single(l => l.Id == "qwen3.5-4b-q4_k_s").SizeBytes == 50_000, "the 4B reads no images and has none");
            // A PC that had the model before the reader came: the model is ready and used, and the reader is fetched.
            File.Delete(reader);
            models = engine.GetModels();
            Assert.True(!models.Ready && models.Llms.Single(l => l.Id == "qwen4-35b-a3b-ud-iq2_m") is { State: PackageState.Ready, DoneBytes: 100_000 }
                && engine.GetAssistant() is { Blocked: null, Images.State: AssistantImageStates.Missing }, "the model works; only images wait for their reader");
            await engine.LoadLlmAsync();
            Assert.True(engine.GetModels().Runtime.State == LlmRuntimeState.Loaded && fixture.Launcher.Projectors[^1] is null, "it loads without its reader");
            await engine.ReleaseLlmAsync();
            // The next start fetches the reader by itself, and nothing else.
            var asked = fixture.Http.Requests;
            var next = fixture.NewEngine(resume: true);
            await fixture.WaitAsync(m => m.Ready, next);
            Assert.True(File.Exists(reader) && next.GetAssistant().Images!.State == AssistantImageStates.Ready, "fetched at the next start");
            Assert.Equal(1, fixture.Http.Requests - asked, "one file asked for: the model's own are not fetched again");
        });

        t.Add("images: Qwen4 imported by hand, the catalog's own file, gets its image reader too, counted apart, and loses it when it is removed", async () =>
        {
            var model = new AssistantTests.FakeAssistant { Context = AssistantTables.LeastContext };
            using var fixture = new ModelTests.Fixture(withQwen4: true, withProjector: true, assistant: new AssistantOptions { Model = model, Ability = "alone" });
            var engine = fixture.Engine;
            var file = fixture.Temp.Sub("Qwen4-35B-A3B-UD-IQ2_M.gguf");
            File.WriteAllBytes(file, [.. "GGUF"u8.ToArray(), .. new byte[9_000]]);
            var other = fixture.Temp.Sub("Another-7B-Q4_K_M.gguf");
            File.WriteAllBytes(other, [.. "GGUF"u8.ToArray(), .. new byte[5_000]]);
            var mine = engine.ImportLlm(file).Llms.Single(l => l.Source == LlmSource.Imported);
            engine.ActivateLlm(mine.Id);
            var reader = fixture.StorePath("llm/qwen4/mmproj-F16.gguf");
            Assert.Equal(AssistantImageStates.Missing, engine.GetAssistant().Images!.State, "it reads images; its reader is not here yet");
            engine.StartModels();
            await fixture.WaitAsync(m => m.Ready);
            Assert.True(File.Exists(reader) && engine.GetAssistant().Images!.State == AssistantImageStates.Ready, "fetched with what else was missing");
            Assert.True(!File.Exists(fixture.StorePath("llm/qwen4/q-00001-of-00002.gguf")), "the catalog's model is not");
            var another = engine.ImportLlm(other).Llms.Single(l => l.Name.StartsWith("Another", StringComparison.Ordinal));
            engine.ActivateLlm(another.Id);
            Assert.True(engine.GetModels().Ready && engine.GetAssistant().Images!.State == AssistantImageStates.Model, "another model reads none, and nothing is missing for it");
            engine.RemoveLlm(mine.Id);
            Assert.True(!File.Exists(reader), "its reader goes with it");
        });

        t.Add("images: the image reader loads only once an image comes, with the model started again under the question, and stays until the model is released", async () =>
        {
            var model = new AssistantTests.FakeAssistant { Context = AssistantTables.LeastContext, Tools = Zooms("Vale.") };
            using var fixture = new ModelTests.Fixture(withQwen4: true, withProjector: true, assistant: new AssistantOptions { Model = model, Ability = "alone" });
            var engine = fixture.Engine;
            engine.StartModels();
            await fixture.WaitAsync(m => m.Ready);
            engine.CompleteFirstStart(new FirstStartRequest("es", fixture.Temp.Sub("Biblioteca")));
            model.Load = engine.LoadLlmForQuestionTests;
            // With the panel open, a model loaded for a question stays for the next one.
            engine.OpenAssistant("desktop");
            var reader = fixture.StorePath("llm/qwen4/mmproj-F16.gguf");
            Assert.True(File.Exists(reader) && engine.GetAssistant().Images!.State == AssistantImageStates.Ready, "its reader came with the model (250 A)");
            var launcher = fixture.Launcher;
            var talk = Guid.NewGuid();
            async Task Ask(string question, params Guid[] images)
            {
                engine.AskAssistant(talk, new AssistantAskRequest(question, Images: images));
                for (var i = 0; i < 500 && engine.GetAssistantConversation(talk).Turns[^1].State is not (AssistantTurnState.Done or AssistantTurnState.Failed); i++) await Task.Delay(10);
                Assert.True(engine.GetAssistantConversation(talk).Turns[^1].State == AssistantTurnState.Done, "answered: " + engine.GetAssistantConversation(talk).Turns[^1].ErrorReason);
            }
            await Ask("hola");
            Assert.True(launcher.Starts == 1 && launcher.Projectors[^1] is null, "a question without images loads the model alone");
            await Ask("¿qué es?", (await engine.AddAssistantImageAsync(talk, new MemoryStream(Png(300, 200)))).Id);
            Assert.True(launcher.Starts == 2 && launcher.Projectors[^1] == reader, "started again with its reader");
            await Ask("¿y ahora?");
            Assert.True(launcher.Starts == 2, "it keeps it for the next questions");
            await engine.ReleaseLlmAsync();
            await Ask("hola otra vez");
            Assert.True(launcher.Starts == 3 && launcher.Projectors[^1] is null, "released, the next load is without it");
        });
    }
}
