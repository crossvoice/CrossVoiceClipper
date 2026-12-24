using System.Globalization;
using System.Text.Json.Nodes;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Media;
using CrossVoiceClipper.Engine.Infrastructure.Models;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Images with a question (D292, D293, D295, D294; audit and measurement of 2026-12-22/23): I paste or drop up to 10
/// images in the assistant's box and ask about them. Each image goes to the Engine on its own and stays in its memory only, never on disk; the question names them. The first
/// request reads the words alone, as M8 measured it; an order still becomes its cards, which always ask. Anything else is answered by a loop of the model's with the images in
/// the question's own message and two tools, the guide's search and <c>zoom</c>, which shows a part of an image again at its own size. Nothing of an image goes to the wikis, a
/// draft, the diagnostics or a file. The model's image reader is loaded only once a question has images, and stays until the model is released.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>An image kept for a conversation: its size as pasted, and its PNG, whole until a later question of the conversation has images of its own (then smaller, for the
    /// panel only).</summary>
    sealed class KeptImage(Guid id, PastedImage image)
    {
        public readonly Guid Id = id;
        public readonly int Width = image.Width, Height = image.Height;
        public PastedImage Image = image;
        public AssistantImageDto Dto() => new(Id, Width, Height);
    }

    /// <summary>Images sent and not asked with yet, by conversation; a question takes the ones it names and the others go.</summary>
    readonly Dictionary<Guid, List<KeptImage>> _pendingImages = [];

    /// <summary>The work running is a question with images: a load it causes brings the image reader.</summary>
    readonly AsyncLocal<bool> _vision = new();
    /// <summary>Since an image came, the model's loads bring the image reader, until it is released.</summary>
    volatile bool _wantVision;
    /// <summary>The loaded server has the image reader.</summary>
    volatile bool _llmVision;

    /// <summary>The image reader's own memory on the card, with an image read (measured +1,277 MiB with Qwen4 at 1,024 tokens; a little more for a whole one).</summary>
    const long ProjectorGpuBytes = 1_468_006_400; // 1,400 MiB

    // ------------------------------------------------------------------ the image reader

    /// <summary>The active model's image reader in the catalog: its own, or for a file imported by hand that is the catalog's Qwen4 IQ2_M (§36.5), that model's.</summary>
    CatalogFile? ProjectorOf(string id)
    {
        if (_catalog.Llms.FirstOrDefault(l => l.Id == id) is { } catalog) return catalog.Projector;
        return _app.ListImportedLlms().FirstOrDefault(l => l.Id == id) is { } imported && imported.FileName.StartsWith("Qwen4-35B-A3B-UD-IQ2_M", StringComparison.OrdinalIgnoreCase)
            ? _catalog.Llms.FirstOrDefault(l => l.Id == "qwen4-35b-a3b-ud-iq2_m")?.Projector : null;
    }

    /// <summary>The image reader's file, when it is on this PC whole.</summary>
    string? ProjectorPathNow(string id) => ProjectorOf(id) is { } file ? ProjectorPath(file) : null;

    string? ProjectorPath(CatalogFile file)
    {
        var path = _store.FilePath(file);
        try { return File.Exists(path) && new FileInfo(path).Length == file.Size ? path : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Whether images go with a question now, and how many.</summary>
    AssistantImagesDto ImagesNow()
    {
        string state;
        long bytes = 0;
        if (_assistantOptions.Images is { } fixedState) state = fixedState;
        else
        {
            var id = ActiveLlmId();
            var file = ProjectorOf(id);
            bytes = file?.Size ?? 0;
            state = file is null ? AssistantImageStates.Model : ProjectorPathNow(id) is null ? AssistantImageStates.Missing : AssistantImageStates.Ready;
        }
        return new AssistantImagesDto(state, AssistantImages.ForContext(ExpectedContext()), AssistantImages.MaxSide, AssistantImages.MaxBytes, bytes);
    }

    /// <summary>The context a question will have: the loaded model's; before it loads, the largest when the model and its reader fit the card whole, and the floor's 8,192 when
    /// part of the model goes to system memory (M1).</summary>
    int ExpectedContext()
    {
        if (_assistant is not LlmAssistant) return _assistant.Context;
        var id = ActiveLlmId();
        GpuDto? card;
        lock (_modelsSync)
        {
            if (_llmState == LlmRuntimeState.Loaded && _llmId == id && _llmContext > 0) return _llmContext;
            card = _gpu;
        }
        if (_llmContextOverride > 0) return _llmContextOverride;
        return LlmContext.FitsWhole(card?.MemoryBytes, LlmGpuNeed(id) + ProjectorGpuBytes) ? LlmContext.Large : LlmContext.Grounded;
    }

    // ------------------------------------------------------------------ the images of a conversation

    /// <summary>An image pasted in the box (248 A, 251): the client sends it as PNG before the question; it stays in memory until a question takes it, or «+».</summary>
    public async Task<AssistantImageDto> AddAssistantImageAsync(Guid id, Stream content, CancellationToken cancellation = default)
    {
        using var buffer = new MemoryStream();
        var piece = new byte[81920];
        for (int read; (read = await content.ReadAsync(piece, cancellation).ConfigureAwait(false)) > 0;)
        {
            if (buffer.Length + read > AssistantImages.MaxBytes) throw AssistantRefused("image");
            buffer.Write(piece, 0, read);
        }
        var image = PastedImage.Read(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)) ?? throw AssistantRefused("image");
        var kept = new KeptImage(Guid.NewGuid(), image);
        lock (_assistantSync)
        {
            if (!_pendingImages.TryGetValue(id, out var pending)) _pendingImages[id] = pending = [];
            pending.Add(kept);
            // No more than a question can take wait for one.
            if (pending.Count > AssistantImages.Most) pending.RemoveAt(0);
        }
        return kept.Dto();
    }

    /// <summary>«×» on an image waiting in the box: it leaves the Engine's memory, so it never takes the place of one still there.</summary>
    public void RemoveAssistantImage(Guid id, Guid image)
    {
        lock (_assistantSync)
            if (_pendingImages.TryGetValue(id, out var pending)) pending.RemoveAll(i => i.Id == image);
    }

    /// <summary>An image of a conversation as PNG, to show it again: one waiting in the box or one asked with.</summary>
    public byte[] GetAssistantImage(Guid id, Guid image)
    {
        lock (_assistantSync)
        {
            var kept = _pendingImages.GetValueOrDefault(id)?.FirstOrDefault(i => i.Id == image)
                ?? _talks.GetValueOrDefault(id)?.Turns.SelectMany(t => t.Images).FirstOrDefault(i => i.Id == image);
            return kept?.Image.Png ?? throw new ClipperException(ErrorCodes.AssistantGone, "no image " + image.ToString("D"));
        }
    }

    /// <summary>The images a question names, taken from the ones waiting, or an earlier question's when it is asked again («Reintentar»); the others waiting go. Called inside
    /// _assistantSync.</summary>
    List<KeptImage> TakeImages(Guid id, IReadOnlyList<Guid> ids)
    {
        var pending = _pendingImages.GetValueOrDefault(id) ?? [];
        var asked = _talks.GetValueOrDefault(id)?.Turns.SelectMany(t => t.Images).ToList() ?? [];
        var taken = new List<KeptImage>();
        foreach (var image in ids)
            taken.Add(pending.FirstOrDefault(i => i.Id == image) ?? asked.FirstOrDefault(i => i.Id == image) ?? throw AssistantRefused("imageGone"));
        if (ids.Count > 0) _pendingImages.Remove(id);
        return taken;
    }

    /// <summary>A question with images keeps them whole for its answer; the images of the conversation's earlier questions are kept smaller from then on, for the panel only.</summary>
    void ShrinkEarlierImages(Guid id, AssistantAsked turn)
    {
        List<KeptImage> earlier;
        lock (_assistantSync)
            earlier = _talks.GetValueOrDefault(id)?.Turns.Where(t => t != turn).SelectMany(t => t.Images)
                .Where(i => i.Image.Width > AssistantImages.ShownSide || i.Image.Height > AssistantImages.ShownSide).ToList() ?? [];
        foreach (var image in earlier)
        {
            try
            {
                var small = image.Image.Within(AssistantImages.ShownSide);
                lock (_assistantSync) image.Image = small;
            }
            catch (Exception ex) when (ex is InvalidOperationException or OutOfMemoryException) { SafeLog(DiagnosticLevels.Warning, ErrorCodes.Unexpected, null, ex.Message); }
        }
    }

    /// <summary>What a question with images may not be: the active model must read images, with its reader on this PC, and they must fit its context.</summary>
    void CheckImages(int count, string? pasted)
    {
        if (count == 0) return;
        if (count > AssistantImages.Most) throw AssistantRefused("images");
        // A pasted text and an image do not go together (249): the panel keeps one of the two.
        if (pasted is not null) throw AssistantRefused("imageAndText");
        var now = ImagesNow();
        if (now.State == AssistantImageStates.Model) throw AssistantRefused("imagesModel");
        if (now.State == AssistantImageStates.Missing) throw AssistantRefused("imagesMissing");
        if (count > now.Most) throw AssistantRefused("images");
    }

    // ------------------------------------------------------------------ the answer

    /// <summary>The answer to a question with images, under the question's turn, which the caller holds: the measured loop (trial3.py with trial4.py's retry), with the guide's
    /// search and <c>zoom</c>. The panel shows each look as M7.3's do (222 A). Clipper's check of each sentence does not run on it, as on M7.3's (D277); nothing else checks it either,
    /// as measured. Returns the prompt tokens it read.</summary>
    async Task<int> ImagesAsync(AssistantTalk talk, AssistantAsked turn, AssistantFacts facts, IReadOnlyList<AssistantExchange> earlier, bool web, CancellationToken token)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        // They must fit the context the model loaded with, which a smaller card may have made smaller than expected.
        if (_assistant.Context > 0 && turn.Images.Count > AssistantImages.ForContext(_assistant.Context))
            throw new ClipperException(ErrorCodes.AssistantFailed, $"{turn.Images.Count} images do not fit a context of {_assistant.Context}", ClipperException.Arg("reason", "imagesContext"));
        List<PastedImage> images;
        lock (_assistantSync) images = [.. turn.Images.Select(i => i.Image)];
        var messages = new List<JsonObject> { new() { ["role"] = "system", ["content"] = AssistantImages.Instructions(CanActNow()) } };
        messages.AddRange(AssistantMemory.Messages(earlier, AssistantImages.EarlierChars(_assistant.Context, images.Count)));
        // Four at a time: a very large one takes a quarter of a second to make smaller.
        messages.Add(AssistantImages.Asking(turn.Question.Length > 0 ? turn.Question + AssistantMemory.Now(earlier, turn.ProjectName) : turn.Question,
            [.. images.AsParallel().AsOrdered().WithDegreeOfParallelism(4).WithCancellation(token).Select(i => AssistantImages.Address(i.ToSend()))], turn.Language));

        var looks = new List<Look>();
        var ended = false;
        void Show()
        {
            lock (_assistantSync)
            {
                turn.Blocks = [new(new AssistantBlockDto(Looks: new AssistantLooksDto(!ended, false, ended, looks.Count, AssistantImages.MostSteps, [.. looks.Select(l => l.Dto())])))];
                turn.Written++;
            }
            RaiseAssistant(talk.Id);
        }
        Show();

        var tools = AssistantImages.Tools();
        var (think, offer) = (true, true);
        var (parseRetries, answerRetries, zooms, tokens, step) = (0, 0, 0, 0, 0);
        var answer = "";
        var called = new List<string>();
        try
        {
            while (step <= AssistantImages.MostSteps + 2)
            {
                token.ThrowIfCancellationRequested();
                var last = step >= AssistantImages.MostSteps || !offer;
                AssistantToolAnswer said;
                try
                {
                    said = await _assistant.ToolsAsync(new AssistantToolsPrompt(messages, last ? null : tools, think, AssistantImages.StepTokens, AssistantImages.Temperature,
                        AssistantImages.TopP, AssistantImages.TopK), token).ConfigureAwait(false);
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && parseRetries < 2 && ex.Detail?.Contains("parse tool call", StringComparison.OrdinalIgnoreCase) == true)
                {
                    // A call llama-server could not read: once more without thinking, then once without tools.
                    parseRetries++;
                    step++;
                    think = false;
                    if (parseRetries == 2) offer = false;
                    continue;
                }
                catch (ClipperException ex) when (ex.Code == ErrorCodes.AssistantFailed && ex.Args.GetValueOrDefault("reason") == "context")
                {
                    throw new ClipperException(ErrorCodes.AssistantFailed, ex.Detail ?? "context", ClipperException.Arg("reason", "imagesContext"), ex);
                }
                step++;
                tokens += said.PromptTokens;
                if (said.Calls.Count == 0)
                {
                    var text = said.Content.Trim();
                    if (AssistantImages.LooksLikeCall(text) && answerRetries < 1)
                    {
                        // An empty answer or a call written as words: asked once more, in words, without tools or thinking.
                        answerRetries++;
                        messages.Add(new JsonObject { ["role"] = "assistant", ["content"] = text });
                        messages.Add(ToolConversation.Now(AssistantImages.Nudge));
                        (think, offer) = (false, false);
                        continue;
                    }
                    answer = text;
                    break;
                }
                messages.Add(ToolConversation.Called(said.Content, [.. said.Calls.Select(c => (c.Id, c.Name, ToolConversation.Arguments(c.Arguments) is null ? "{}" : c.Arguments))]));
                foreach (var call in said.Calls)
                {
                    var args = ToolConversation.Arguments(call.Arguments) ?? new JsonObject();
                    JsonNode result;
                    if (call.Name == AssistantImages.Guide)
                    {
                        var search = ToolConversation.Text(args["search"]) ?? "";
                        var look = new Look(AssistantLookKinds.Guide, [], search.Trim().Length > 0 ? search.Trim() : null);
                        looks.Add(look);
                        Show();
                        var (text, sections) = GuideText(search, turn.Language);
                        (look.Found, look.State) = (sections, AssistantLookState.Done);
                        result = JsonValue.Create(text.Length > AssistantTables.ResultChars ? text[..AssistantTables.ResultChars] : text);
                    }
                    else if (call.Name == AssistantImages.Zoom && zooms >= AssistantImages.MostZooms) result = JsonValue.Create(AssistantImages.NoMoreZooms(AssistantImages.MostZooms));
                    else if (call.Name == AssistantImages.Zoom)
                    {
                        var number = Whole(args["image"], 1) ?? 0;
                        if (number < 1 || number > images.Count)
                        {
                            result = JsonValue.Create(AssistantImages.NotThere(images.Count));
                            called.Add($"zoom {call.Arguments} → not there");
                            messages.Add(Answered(call.Id, result));
                            continue;
                        }
                        zooms++;
                        var look = new Look(AssistantLookKinds.Zoom, [], number.ToString(CultureInfo.InvariantCulture));
                        looks.Add(look);
                        Show();
                        var (left, top, right, bottom) = (Whole(args["left"], 0), Whole(args["top"], 0), Whole(args["right"], 1000), Whole(args["bottom"], 1000));
                        if (left is null || top is null || right is null || bottom is null)
                        {
                            look.State = AssistantLookState.Failed;
                            result = JsonValue.Create(AssistantImages.BadCoordinates);
                        }
                        else
                        {
                            var image = images[number - 1];
                            var part = AssistantImages.Part(image.Width, image.Height, left.Value, top.Value, right.Value, bottom.Value);
                            var png = new PastedImage(image.Crop(part.X, part.Y, part.Width, part.Height), part.Width, part.Height).ToSend();
                            look.State = AssistantLookState.Done;
                            result = AssistantImages.Zoomed(number, part.Where, AssistantImages.Address(png));
                        }
                    }
                    else result = JsonValue.Create(AssistantImages.NoTool);
                    Show();
                    messages.Add(Answered(call.Id, result));
                    called.Add($"{call.Name} {call.Arguments}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // «Parar» (222 A): what it looked at stays, as a list that has ended.
            lock (_assistantSync)
            {
                looks.RemoveAll(l => l.State == AssistantLookState.Going);
                turn.Blocks = looks.Count == 0 ? [] : [new(new AssistantBlockDto(Looks: new AssistantLooksDto(false, false, true, looks.Count, AssistantImages.MostSteps, [.. looks.Select(l => l.Dto())])))];
                turn.Written++;
            }
            throw;
        }

        ended = true;
        var denied = false;
        if (CanActNow()) (answer, denied) = AssistantDenials.Without(answer);
        // M9.7: it has no tool that makes a card, so nothing it says of one is so.
        var before = answer;
        answer = await WithoutClaimsAsync(turn, answer, token).ConfigureAwait(false);
        var claimed = before.Length > 0 && answer.Trim().Length == 0;
        var lines = RichLines.Of(answer, facts.Scene.Categories);
        var blocks = new List<AssistantPiece> { lines.Count > 0 ? new(new AssistantBlockDto(Lines: lines)) : Say(Tx(claimed ? "Assistant.Say.NothingReady" : denied ? "Assistant.Say.CanAsk" : "Assistant.Say.Unknown")) };
        // A search in the wikis goes without images (249): it is answered with them, and the answer says so.
        if (web) blocks.Add(new(new AssistantBlockDto(Note: Tx("Assistant.Image.NoWeb"))));
        if (looks.Count > 0) blocks.Add(new(new AssistantBlockDto(Looks: new AssistantLooksDto(false, false, true, looks.Count, AssistantImages.MostSteps, [.. looks.Select(l => l.Dto())]))));
        blocks = Finishing(turn, blocks);
        // Before the answer is given as done: another question may come at once.
        SafeLog(DiagnosticLevels.Info, EventCodes.AssistantChecked, new Dictionary<string, string>
        {
            ["shown"] = lines.Count.ToString(CultureInfo.InvariantCulture), ["lines"] = lines.Count.ToString(CultureInfo.InvariantCulture), ["changed"] = "0",
            ["looks"] = looks.Count.ToString(CultureInfo.InvariantCulture), ["seconds"] = watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture),
            ["images"] = images.Count.ToString(CultureInfo.InvariantCulture), ["zooms"] = zooms.ToString(CultureInfo.InvariantCulture),
        });
        lock (_assistantSync)
        {
            turn.Blocks = blocks;
            turn.Told = lines.Count > 0 ? answer : claimed ? "said that nothing was prepared, and asked what they want done" : denied ? "said that it can be asked for" : "said it did not find it";
            turn.LookDraft = turn.LookShown = answer;
            turn.LookCalls = called;
            turn.Zooms = zooms;
            turn.Written++;
            turn.State = AssistantTurnState.Done;
        }
        return tokens;
    }

    static JsonObject Answered(string id, JsonNode result) => new() { ["role"] = "tool", ["tool_call_id"] = id, ["content"] = result };

    /// <summary>A whole number as the model wrote it (a number, or text that is one); <paramref name="missing"/> when it left it out, null when it is not a whole number.</summary>
    static int? Whole(JsonNode? node, int missing)
    {
        if (node is null) return missing;
        if (node is not JsonValue value) return null;
        if (value.TryGetValue<int>(out var whole)) return whole;
        if (value.TryGetValue<double>(out var number)) return (int)Math.Truncate(Math.Clamp(number, int.MinValue, int.MaxValue));
        return value.TryGetValue<string>(out var text) && int.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out whole) ? whole : null;
    }
}
