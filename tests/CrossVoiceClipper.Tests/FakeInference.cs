using System.Text.Json.Nodes;

namespace CrossVoiceClipper.Tests;

/// <summary>A fake inference process: the test program started the way the Host starts Python
/// («-I -u -X utf8 script»). It speaks the same JSON lines and answers «detect_language» from the
/// pieces' contents: «slow:xx» waits 2 s and answers «xx», «count:xx» answers twice, anything else
/// answers itself. It echoes the request's id, as clipper_inference.py does. Used to test the real
/// language detector against stale replies (S3 review, H1). S4 adds «transcribe» (two phrases, with
/// progress lines) and «embed» (one fixed fingerprint per span); a WAV whose fake audio id has a file
/// in the folder named by CLIPPER_FAKE_CRASH makes the process exit in the middle of the request, once.</summary>
static class FakeInference
{
    public static bool Matches(string[] args) => args.Length == 5 && args[0] == "-I" && args[1] == "-u" && args[2] == "-X";

    public static int Run()
    {
        var stdout = Console.Out;
        stdout.WriteLine(new JsonObject { ["ready"] = true, ["pid"] = Environment.ProcessId, ["protocol"] = 1 }.ToJsonString());
        stdout.Flush();
        string? line;
        while ((line = Console.In.ReadLine()) is not null)
        {
            if (line.Trim().Length == 0) continue;
            var request = JsonNode.Parse(line)!.AsObject();
            if ((string?)request["op"] == "quit") break;
            if ((string?)request["op"] is "transcribe" or "embed")
            {
                Speech(stdout, request);
                continue;
            }
            var answers = new JsonArray();
            foreach (var piece in request["pieces"]?.AsArray() ?? [])
            {
                var text = File.ReadAllText((string)piece!).Trim();
                if (text.StartsWith("slow:", StringComparison.Ordinal))
                {
                    Thread.Sleep(2000);
                    text = text[5..];
                }
                var twice = text.StartsWith("count:", StringComparison.Ordinal);
                if (twice) text = text[6..];
                answers.Add(new JsonObject { ["language"] = text, ["probability"] = 0.99 });
                if (twice) answers.Add(new JsonObject { ["language"] = text, ["probability"] = 0.99 });
            }
            var reply = new JsonObject { ["ok"] = true, ["pieces"] = answers };
            if (request["id"] is { } id) reply["id"] = id.DeepClone();
            stdout.WriteLine(reply.ToJsonString());
            stdout.Flush();
        }
        return 0;
    }

    /// <summary>S4's operations. The WAV holds the fake media's «FLAC id start».</summary>
    static void Speech(TextWriter stdout, JsonObject request)
    {
        var wav = (string)request["wav"]!;
        var id = File.ReadAllText(wav).Split(' ')[1];
        var crash = Environment.GetEnvironmentVariable("CLIPPER_FAKE_CRASH");
        void Progress(double value)
        {
            stdout.WriteLine(new JsonObject { ["id"] = request["id"]!.DeepClone(), ["progress"] = value }.ToJsonString());
            stdout.Flush();
        }
        JsonObject reply;
        if ((string?)request["op"] == "transcribe")
        {
            Progress(0.5);
            if (crash is not null && File.Exists(Path.Combine(crash, id)))
            {
                File.Delete(Path.Combine(crash, id));
                Environment.Exit(3);
            }
            JsonObject Segment(double start, string a, string b) => new()
            {
                ["start"] = start, ["end"] = start + 1.6, ["text"] = $" {a} {b}.", ["avg_logprob"] = -0.2,
                ["words"] = new JsonArray(
                    new JsonObject { ["start"] = start, ["end"] = start + 0.7, ["word"] = " " + a, ["probability"] = 0.9 },
                    new JsonObject { ["start"] = start + 0.8, ["end"] = start + 1.6, ["word"] = $" {b}.", ["probability"] = 0.9 }),
            };
            reply = new JsonObject
            {
                ["ok"] = true, ["language"] = (string?)request["language"] ?? "en", ["duration"] = 60.0,
                ["segments"] = new JsonArray(Segment(2, "Hello", "there"), Segment(30, "Stay", "close")),
            };
            Progress(1);
        }
        else
        {
            var spans = request["spans"]!.AsArray();
            var vector = new float[192];
            vector[0] = 1;
            var bytes = new byte[vector.Length * 4];
            Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
            var values = new JsonArray();
            foreach (var _ in spans) values.Add(Convert.ToBase64String(bytes));
            Progress(1);
            reply = new JsonObject { ["ok"] = true, ["embeddings"] = values };
        }
        reply["id"] = request["id"]!.DeepClone();
        stdout.WriteLine(reply.ToJsonString());
        stdout.Flush();
    }
}
