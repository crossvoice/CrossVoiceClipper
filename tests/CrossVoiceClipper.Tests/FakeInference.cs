using System.Text.Json.Nodes;

namespace CrossVoiceClipper.Tests;

/// <summary>A fake inference process: the test program started the way the Host starts Python
/// («-I -u -X utf8 script»). It speaks the same JSON lines and answers «detect_language» from the
/// pieces' contents: «slow:xx» waits 2 s and answers «xx», «count:xx» answers twice, anything else
/// answers itself. It echoes the request's id, as clipper_inference.py does. Used to test the real
/// language detector against stale replies (S3 review, H1).</summary>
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
}
