using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>Images with a question (D293; reports/ASSISTANT-IMAGES-MEASUREMENT-20261223.md §9–§11): the model sees each image whole at
/// <see cref="Tokens"/> tokens, numbered in the question's own message, and its own tool <see cref="Zoom"/> shows any part of any of them again at its own size; the guide's
/// search is its other tool. Everything here is as set K and set L measured it (research/assistant-images/trial3.py, with trial4.py's retry), without the map of the screens.</summary>
internal static partial class AssistantImages
{
    public const string Zoom = "zoom", Guide = "guide";

    /// <summary>An image's tokens at most (llama-server's «--image-max-tokens»): a 2400 × 1350 capture takes 1,010.</summary>
    public const int Tokens = 1024;
    /// <summary>The images of one question, at most (D294).</summary>
    public const int Most = 10;
    /// <summary>What a question keeps of its context besides its images: the instructions, the earlier exchanges, the tools' results, the thinking and the answer.</summary>
    public const int Kept = 4096;

    /// <summary>The steps a question may take; the last one answers without tools.</summary>
    public const int MostSteps = 10;
    /// <summary>The zooms a question may take.</summary>
    public const int MostZooms = 6;
    public const int StepTokens = 8192;
    public const double Temperature = 0.3, TopP = 0.8;
    public const int TopK = 20;

    /// <summary>A pasted image as the client sends it: a PNG within 4,096 pixels a side and 16 MiB.</summary>
    public const int MaxSide = 4096;
    public const int MaxBytes = 16 * 1024 * 1024;
    /// <summary>A PNG goes to the model as it is up to here; a larger one as a copy at the size it is seen at (<see cref="Seen"/>), 4.4 MB at most. llama-server refuses a request
    /// over 100 MiB (104.9 MB) with a 413: ten images and six zooms of that size, in base64, are 94 MB.</summary>
    public const int SentBytes = 4 * 1024 * 1024;
    /// <summary>The pixels a side of one of the model's tokens.</summary>
    const int TokenSide = 32;

    /// <summary>The size llama-server gives an image of <paramref name="width"/> × <paramref name="height"/> before the model sees it: whole tokens, <see cref="Tokens"/> at most.</summary>
    public static (int Width, int Height) Seen(int width, int height)
    {
        var scale = Math.Sqrt((double)width * height / (Tokens * TokenSide * TokenSide));
        if (scale <= 1) return (width, height);
        int Side(int pixels) => Math.Max(TokenSide, (int)(pixels / scale / TokenSide) * TokenSide);
        return (Math.Min(width, Side(width)), Math.Min(height, Side(height)));
    }

    /// <summary>An earlier question's image, once a later one has images of its own, is kept this large for the panel only.</summary>
    public const int ShownSide = 1280;

    /// <summary>How many images a question can carry with a context of <paramref name="context"/> tokens: 10 at 32,768, 4 at the floor's 8,192, none below
    /// <see cref="Kept"/> + <see cref="Tokens"/>. A context not known yet (0) is the largest.</summary>
    public static int ForContext(int context) => context <= 0 ? Most : Math.Clamp((context - Kept) / Tokens, 0, Most);

    /// <summary>D297: what the earlier exchanges may take, in characters: a quarter of what a loop with tools has, or less when the images, their zooms, the answer and
    /// <see cref="Kept"/> leave less.</summary>
    public static int EarlierChars(int context, int images) => context <= 0 ? AssistantMemory.Share(0)
        : Math.Max(AssistantMemory.Least, Math.Min(AssistantMemory.Share((context - StepTokens - 1024) * 3), (context - StepTokens - Kept - (images + MostZooms) * Tokens) * 3));

    const string InstructionsText = """
You are the assistant inside CrossVoice Clipper, a program on this PC that cuts short voice clips of characters out of episodes and videos, sorts them by character and category, and exports them. The user sent one or more images with the question, numbered in the order they appear in the message: usually screenshots of Clipper, sometimes of something else.

- Answer the question in the language you are told, briefly and plainly, as in a chat. When there are several images, say which one you mean («la primera», «the third image») where it matters.
- You see each image whole and small. With the tool `zoom` you see any part of any image again at its own size. Before you say a figure, a name, a state or any text that is small in the whole image, zoom on it and read it there; say what the zoomed part shows, not what you expect.
- Say only what you can see in the images or what Clipper's guide says. When something stays unclear after zooming, say so; never guess a figure, a name or a state.
- The same for steps: never add a click, a menu or a shortcut that neither the images nor the guide show.
- Name pages, tabs, buttons and states exactly as the images or the guide write them.
- To explain what something means or how something is done in Clipper, search the guide with the tool `guide` before answering.
- If an image is not of Clipper, say in one sentence what it seems to be, and that you can only help with Clipper.
- You have not done anything in Clipper: say where it is done. {acts}
""";

    /// <param name="acts">D298: whether it may act, so it offers what it can do.</param>
    public static string Instructions(bool acts) => InstructionsText.Replace("{acts}", acts ? AssistantChat.Acts : AssistantChat.OnlyTalks, StringComparison.Ordinal);

    /// <summary>A question with no words of its own (an image alone is a question, never an action).</summary>
    public const string NoWords = "(No words: only the images.)";
    /// <summary>The last answer was empty or a call written as text: asked once more, without tools.</summary>
    public const string Nudge = "Answer the question now in words, with what you have seen.";
    public const string NoTool = "No such tool.";

    public static string NoMoreZooms(int used) => $"No more zooms for this question ({used} used). Answer with what you have seen.";
    public static string NotThere(int count) => $"There are {count} images, numbered from 1.";
    public const string BadCoordinates = "The coordinates must be whole numbers from 0 to 1000.";

    /// <summary>The answer's language as the trial named it, Spanish or English; another one as every other request does (I4), with its own name and register.</summary>
    static string LanguageName(string language) => language is Languages.Spanish or Languages.English ? Languages.EnglishName(language) : AssistantTongue.AnswerIn(language);

    /// <summary>The question's own message: each image after «Image N:», then the words and the language they are answered in.</summary>
    public static JsonObject Asking(string question, IReadOnlyList<string> addresses, string language)
    {
        var content = new JsonArray();
        for (var i = 0; i < addresses.Count; i++)
        {
            content.Add(Text($"Image {i + 1}:"));
            content.Add(Image(addresses[i]));
        }
        content.Add(Text((question.Length > 0 ? question : NoWords) + $"\n\n[Answer in {LanguageName(language)}.]"));
        return new JsonObject { ["role"] = "user", ["content"] = content };
    }

    /// <summary>A zoom's result: what part of which image, and the part itself.</summary>
    public static JsonArray Zoomed(int image, string where, string address) => [Text($"Image {image}, the part {where}:"), Image(address)];

    static JsonObject Text(string text) => new() { ["type"] = "text", ["text"] = text };
    static JsonObject Image(string address) => new() { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = address } };

    /// <summary>A PNG as the only kind of address llama-server is given: data, never a file or a web address (§3 of the audit).</summary>
    public static string Address(byte[] png) => "data:image/png;base64," + Convert.ToBase64String(png);

    /// <summary>The tools, as measured.</summary>
    public static JsonArray Tools() =>
    [
        new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = Guide,
                ["description"] = "Search Clipper's user guide: how something is done, what a page, a button, a state or a notice means, what to do when something goes wrong.",
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject { ["search"] = new JsonObject { ["type"] = "string", ["description"] = "A few words, in the language of the guide's pages you want (Spanish or English)" } },
                    ["required"] = new JsonArray("search"),
                },
            },
        },
        new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = Zoom,
                ["description"] = "See part of one of the user's images again at its own size, to read small text, figures, names and states. image is its number (1 for the first); the other coordinates are thousandths (0-1000) of that image's width and height, from its top left corner.",
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["image"] = new JsonObject { ["type"] = "integer", ["description"] = "1 for the first image" },
                        ["left"] = new JsonObject { ["type"] = "integer", ["description"] = "0-1000" },
                        ["top"] = new JsonObject { ["type"] = "integer", ["description"] = "0-1000" },
                        ["right"] = new JsonObject { ["type"] = "integer", ["description"] = "0-1000" },
                        ["bottom"] = new JsonObject { ["type"] = "integer", ["description"] = "0-1000" },
                    },
                    ["required"] = new JsonArray("image", "left", "top", "right", "bottom"),
                },
            },
        },
    ];

    /// <summary>A zoom's part of a <paramref name="width"/> × <paramref name="height"/> image, in pixels, from thousandths as the model wrote them: put in order, at least 50
    /// thousandths each way, and within the image. The words say which thousandths were shown.</summary>
    public static (int X, int Y, int Width, int Height, string Where) Part(int width, int height, int left, int top, int right, int bottom)
    {
        (left, top, right, bottom) = (Math.Clamp(left, 0, 1000), Math.Clamp(top, 0, 1000), Math.Clamp(right, 0, 1000), Math.Clamp(bottom, 0, 1000));
        if (right < left) (left, right) = (right, left);
        if (bottom < top) (top, bottom) = (bottom, top);
        if (right - left < 50)
        {
            var c = (left + right) / 2;
            (left, right) = (Math.Max(0, c - 25), Math.Min(1000, c + 25));
        }
        if (bottom - top < 50)
        {
            var c = (top + bottom) / 2;
            (top, bottom) = (Math.Max(0, c - 25), Math.Min(1000, c + 25));
        }
        var x0 = (int)Math.Round(width * left / 1000.0, MidpointRounding.ToEven);
        var y0 = (int)Math.Round(height * top / 1000.0, MidpointRounding.ToEven);
        var x1 = Math.Max((int)Math.Round(width * right / 1000.0, MidpointRounding.ToEven), x0 + 1);
        var y1 = Math.Max((int)Math.Round(height * bottom / 1000.0, MidpointRounding.ToEven), y0 + 1);
        (x1, y1) = (Math.Min(x1, width), Math.Min(y1, height));
        (x0, y0) = (Math.Min(x0, x1 - 1), Math.Min(y0, y1 - 1));
        return (x0, y0, x1 - x0, y1 - y0, $"left {left}, top {top}, right {right}, bottom {bottom}");
    }

    [GeneratedRegex(""""<tool_call>|"name"\s*:\s*"(zoom|guide)"|^\s*\{\s*"(image|left|search)"""")]
    private static partial Regex CallWritten();

    /// <summary>A last answer that is no answer: empty, or a call written as text.</summary>
    public static bool LooksLikeCall(string text) => text.Trim().Length == 0 || CallWritten().IsMatch(text);
}
