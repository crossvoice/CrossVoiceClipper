using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;

namespace CrossVoiceClipper.Tests;

/// <summary>N2 (D220): «--live-compose-request store data evidence project voice rounds request…» asks the Compositor for lines on a copy
/// of a real, extracted project with the real store and the active language model, as «Proponer» does, <c>rounds</c> times for each
/// request. Prints and keeps each round's console (the model's ideas, its lines and why each was used or left out) and the proposals; each
/// proposal's montage is written as a WAV under <c>evidence/wav</c> for listening. Stores nothing in the project; never part of the normal
/// run.
/// D232 (the grounded composer) reads, here only: CLIPPER_LIVE_CLASSIC=1 (the earlier short prompt), CLIPPER_LIVE_CONTEXT (a fixed
/// model's context in tokens), CLIPPER_LIVE_PER_CATEGORY (the lines wanted, so the rounds a request runs), CLIPPER_LIVE_PROBE=1 (only load
/// the model and print the card's memory) and CLIPPER_LIVE_REFERENCES (a JSON file of hand-made lines, each a list of piece texts: each is
/// covered with the character's runs, montaged under <c>evidence/references</c> and scored by the model's reviewer).</summary>
static class LiveComposeRequest
{
    static int EnvInt(string name) => int.TryParse(Environment.GetEnvironmentVariable(name), out var v) ? v : 0;

    public static async Task<int> RunAsync(string store, string data, string evidence, string projectName, string voiceName, int rounds, string[] requests)
    {
        Directory.CreateDirectory(Path.Combine(evidence, "wav"));
        var watch = Stopwatch.StartNew();
        var classic = Environment.GetEnvironmentVariable("CLIPPER_LIVE_CLASSIC") == "1";
        var context = EnvInt("CLIPPER_LIVE_CONTEXT");
        var trace = new List<string>();
        LlmPhraseComposer.Trace = line => { trace.Add(line); Console.WriteLine($"{watch.Elapsed:mm\\:ss} {line}"); };
        LlmPhraseComposer.RequestTimeout = TimeSpan.FromMinutes(6);
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript(), LlmContextSize = context },
            Extraction = new ExtractionOptions { ClassicComposer = classic, ComposePerCategory = EnvInt("CLIPPER_LIVE_PER_CATEGORY") },
        });
        var results = new List<object>();
        try
        {
            var models = engine.GetModels(refreshGpu: true);
            if (!models.Ready) throw new Exception("the store is not ready");
            // CLIPPER_LIVE_LLM names an imported model to use for this run, as «Usar» in Modelos does.
            if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_LLM") is { Length: > 0 } llm) engine.ActivateLlm(llm);
            // The project is not opened: opening starts its workers (extraction, the automatic composition pass), which would share the card.
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            var composer = engine.GetComposer(project.Id);
            var character = composer.Characters.Single(c => c.Name == voiceName);
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} {project.Name}: model {composer.Model}; {character.Name} {character.Words} words {character.Runs} runs");
            if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_MATERIAL") == "1")
            {
                // No model: what the grounded composer would show, and the reference lines covered and montaged.
                var (lines, glue, runs, complete) = LlmPhraseComposer.MaterialPreview(engine.ComposerInventory(project.Id, character.VoiceId));
                await File.WriteAllLinesAsync(Path.Combine(evidence, "material.txt"),
                    [$"runs {runs}, complete {complete}, long complete lines shown (varied) {lines.Count}, glue {glue.Count}", "", "GLUE: " + string.Join(" | ", glue), "", .. lines]);
                Console.WriteLine($"runs {runs}, complete {complete}, long lines {lines.Count}, glue {glue.Count}");
                if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_REFERENCES") is { Length: > 0 } file)
                    await File.WriteAllTextAsync(Path.Combine(evidence, "references.json"), JsonSerializer.Serialize(
                        await ReferencesAsync(engine, project.Id, character, composer.Model ?? "", file, evidence, null, watch), new JsonSerializerOptions { WriteIndented = true }));
                return 0;
            }
            var loadWatch = Stopwatch.StartNew();
            await engine.LoadLlmAsync();
            var memory = GpuMemory();
            Console.WriteLine($"{watch.Elapsed:mm\\:ss} loaded in {loadWatch.Elapsed.TotalSeconds:0.0} s, context {engine.LlmContextTokens}, classic {classic}, GPU {memory}");
            if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_PROBE") == "1") return 0;
            object? references = null;
            if (Environment.GetEnvironmentVariable("CLIPPER_LIVE_REFERENCES") is { Length: > 0 } referencesFile)
                references = await ReferencesAsync(engine, project.Id, character, composer.Model ?? "", referencesFile, evidence, requests[0], watch);
            var n = 0;
            foreach (var request in requests)
                for (var round = 1; round <= rounds; round++)
                {
                    var started = watch.Elapsed;
                    var from = trace.Count;
                    var proposals = await engine.ProposeAsync(project.Id, new ComposerProposeRequest(character.VoiceId, request, null), CancellationToken.None);
                    var seconds = (watch.Elapsed - started).TotalSeconds;
                    var console = engine.GetComposerConsole(project.Id).Entries.Where(e => e.Request == request).TakeLast(1).ToList();
                    Console.WriteLine($"\n{watch.Elapsed:mm\\:ss} «{request}» round {round} ({seconds:0.0} s)");
                    foreach (var line in console.SelectMany(e => e.Lines))
                        Console.WriteLine(line.Outcome == ComposeOutcomes.Idea ? $"  idea: {line.Line}" : $"    [{line.Outcome}{(line.Score is { } sc ? " " + sc : "")}] {line.Line}{(line.Review is { Length: > 0 } rv ? "  — " + rv : "")}");
                    var wavs = new List<string>();
                    foreach (var p in proposals.Proposals)
                    {
                        var refs = p.Pieces.Select(x => new ComposedPieceRef(x.ItemId, x.StartMs, x.EndMs)).ToList();
                        var pcm = await engine.PreviewMontageAsync(project.Id, new ComposerMontageRequest(character.VoiceId, refs, ComposedOrigin.Request, proposals.Model),
                            CancellationToken.None);
                        var name = $"{++n:00}.wav";
                        WriteWav(Path.Combine(evidence, "wav", name), pcm);
                        wavs.Add(name);
                        Console.WriteLine($"  => {name} «{p.Text}» ({p.Pieces.Count} pieces, score {p.Score})");
                    }
                    var reviewed = console.SelectMany(e => e.Lines).Where(l => l.Score is not null).ToList();
                    results.Add(new
                    {
                        request, round, seconds,
                        reviewed = reviewed.Count,
                        scores = reviewed.Select(l => l.Score!.Value),
                        // The pieces of a reviewed line: its words split into the character's runs again.
                        pieces = reviewed.Select(l => engine.CoverLine(project.Id, new ComposerLineRequest(character.VoiceId, l.Line)).Pieces.Count),
                        console = console.SelectMany(e => e.Lines).Select(l => new { l.Line, l.Outcome, l.Score, l.Review }),
                        trace = trace.Skip(from).ToList(),
                        proposals = proposals.Proposals.Select((p, i) => new { p.Text, p.Score, p.Review, pieces = p.Pieces.Select(x => x.Text), wav = wavs[i] }),
                    });
                }
            await File.WriteAllTextAsync(Path.Combine(evidence, "live-compose-request.json"),
                JsonSerializer.Serialize(new { project = project.Name, voice = voiceName, model = composer.Model, classic, context = engine.LlmContextTokens, gpu = memory,
                    references, results }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        finally
        {
            LlmPhraseComposer.Trace = null;
            await engine.ShutdownAsync();
        }
    }

    /// <summary>The hand-made reference lines: each piece covered with the character's runs (the words no run says are reported), the
    /// montage written as a WAV, and the active model's review of the whole set.</summary>
    static async Task<object> ReferencesAsync(ClipperEngine engine, Guid projectId, ComposerCharacterDto character, string model, string file, string evidence,
        string? request, Stopwatch watch)
    {
        var jokes = JsonSerializer.Deserialize<List<List<string>>>(await File.ReadAllTextAsync(file)) ?? [];
        Directory.CreateDirectory(Path.Combine(evidence, "references"));
        var texts = new List<string>();
        var found = new List<object>();
        var inventory = engine.ComposerInventory(projectId, character.VoiceId);
        var words = inventory.Words.Select(w => w.Key).ToHashSet();
        for (var i = 0; i < jokes.Count; i++)
        {
            var pieces = new List<ComposedPieceDto>();
            var missing = new List<string>();
            var status = new List<string>();
            foreach (var piece in jokes[i])
            {
                var covered = engine.CoverLine(projectId, new ComposerLineRequest(character.VoiceId, piece));
                pieces.AddRange(covered.Pieces);
                missing.AddRange(covered.Missing);
                // Whether the piece is one cuttable run, its words are all in the character's inventory but not as one run, or not.
                var key = Composition.LineKey(piece);
                status.Add(inventory.Runs.ContainsKey(key) ? "run" : key.Split(' ').All(words.Contains) ? "words only" : "not in inventory");
            }
            var text = string.Join(" ", jokes[i]);
            texts.Add(text);
            string? wav = null;
            Console.WriteLine($"  ref {i + 1}: {string.Join(" + ", jokes[i].Select((p, k) => $"«{p}» {status[k]}"))}");
            if (pieces.Count > 0 && missing.Count == 0 && pieces.Count <= Composition.MaxPieces)
            {
                var refs = pieces.Select(x => new ComposedPieceRef(x.ItemId, x.StartMs, x.EndMs)).ToList();
                var pcm = await engine.PreviewMontageAsync(projectId, new ComposerMontageRequest(character.VoiceId, refs, ComposedOrigin.Request, model), CancellationToken.None);
                wav = $"ref-{i + 1:00}.wav";
                WriteWav(Path.Combine(evidence, "references", wav), pcm);
            }
            found.Add(new { reference = i + 1, text, intended = jokes[i].Count, runs = pieces.Count, status, missing, wav });
            Console.WriteLine($"  ref {i + 1}: {pieces.Count} runs for {jokes[i].Count} pieces{(missing.Count > 0 ? ", missing: " + string.Join(", ", missing) : "")}");
        }
        if (request is null) return new { items = found };
        var started = watch.Elapsed;
        var reviews = await engine.ReviewLinesAsync(character.Name, request, texts, CancellationToken.None);
        Console.WriteLine($"{watch.Elapsed:mm\\:ss} references reviewed in {(watch.Elapsed - started).TotalSeconds:0.0} s");
        for (var i = 0; i < texts.Count; i++) Console.WriteLine($"  ref {i + 1} [{reviews[i].Score}] {texts[i]}  — {reviews[i].Reason}");
        return new { request, items = found, reviews = reviews.Select(r => new { r.Score, r.Reason }) };
    }

    /// <summary>The card's used and total memory, from nvidia-smi.</summary>
    static string GpuMemory()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=memory.used,memory.total --format=csv,noheader")
                { RedirectStandardOutput = true, UseShellExecute = false })!;
            var text = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit();
            return text;
        }
        catch (Exception ex) { return ex.Message; }
    }

    /// <summary>The Host's montage audio (48 kHz mono 16-bit PCM) as a WAV file.</summary>
    static void WriteWav(string path, byte[] pcm)
    {
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8);
        w.Write(36 + pcm.Length);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(48000);
        w.Write(48000 * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(pcm.Length);
        w.Write(pcm);
    }
}
