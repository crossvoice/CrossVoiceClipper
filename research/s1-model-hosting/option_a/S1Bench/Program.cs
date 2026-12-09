// S1 model-hosting measurement (research only).
//   run-a    option A in-process: Whisper.net (whisper.cpp) + ONNX Runtime (DirectML or CPU)
//   drive-b  option B: drives the Python inference process over stdin/stdout
//   llm      the LLM through llama-server or in-process LLamaSharp, CUDA or Vulkan
// Every run writes <out>/<name>/result.json plus outputs in a layout shared by A and B,
// and samples the measured process's dedicated GPU memory per phase from the Windows
// "GPU Process Memory" counters (vendor-neutral: CUDA, DirectML and Vulkan alike).

using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using LLama;
using LLama.Common;
using LLama.Native;
using LLama.Sampling;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Whisper.net;
using Whisper.net.LibraryLoader;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
var options = Args.Parse(args.Skip(1).ToArray());
var command = args.FirstOrDefault() ?? "";
var fixtures = new Fixtures(options["fixtures"]);
var outDir = Path.Combine(options["out"], options["name"]);
Directory.CreateDirectory(outDir);
var result = new JsonObject { ["command"] = command, ["config"] = options.ToJson(),
    ["started"] = DateTime.UtcNow.ToString("o") };
try
{
    switch (command)
    {
        case "run-a": await OptionA.Run(options, fixtures, outDir, result); break;
        case "drive-b": await OptionB.Run(options, fixtures, outDir, result); break;
        case "llm": await Llm.Run(options, fixtures, outDir, result); break;
        default: throw new ArgumentException($"unknown command '{command}'");
    }
    result["ok"] = true;
}
catch (Exception error)
{
    result["ok"] = false;
    result["error"] = error.ToString();
    Console.Error.WriteLine(error);
}
result["finished"] = DateTime.UtcNow.ToString("o");
File.WriteAllText(Path.Combine(outDir, "result.json"),
    result.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"{options["name"]}: ok={result["ok"]}");
return result["ok"]!.GetValue<bool>() ? 0 : 1;

// ---------------------------------------------------------------- shared
sealed class Args(Dictionary<string, string> values)
{
    public string this[string key] => values.TryGetValue(key, out var v) ? v
        : throw new ArgumentException($"missing --{key}");
    public string Get(string key, string fallback) => values.GetValueOrDefault(key, fallback);
    public static Args Parse(string[] args)
    {
        var values = new Dictionary<string, string>();
        for (var i = 0; i < args.Length; i += 2) values[args[i].TrimStart('-')] = args[i + 1];
        return new Args(values);
    }
    public JsonObject ToJson() => new(values.Select(p => KeyValuePair.Create(p.Key, (JsonNode?)p.Value)));
}

sealed record Clip(string Id, string File, string Character, string Category, string Text, string Language);
sealed record Excerpt(string Id, string File, double Seconds, string Language);

sealed class Fixtures
{
    public string Root { get; }
    public List<Clip> Clips { get; } = [];
    public List<Excerpt> Excerpts { get; } = [];
    public Fixtures(string root)
    {
        Root = root;
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "manifest.json")))!;
        foreach (var c in manifest["clips"]!.AsArray())
            Clips.Add(new Clip((string)c!["id"]!, Path.Combine(root, (string)c["file"]!),
                (string)c["character"]!, (string)c["category"]!, (string)c["text"]!, (string)c["language"]!));
        foreach (var e in manifest["excerpts"]!.AsArray())
            Excerpts.Add(new Excerpt((string)e!["id"]!, Path.Combine(root, (string)e["file"]!),
                (double)e["seconds"]!, (string)e["language"]!));
    }

    // Event items: every clip, then each excerpt in consecutive 5 s windows.
    public List<(string Path, double? Start, double? End)> EventItems()
    {
        var items = Clips.Select(c => (c.File, (double?)null, (double?)null)).ToList();
        foreach (var e in Excerpts)
            for (var s = 0.0; s + 5 <= e.Seconds + 1e-6; s += 5) items.Add((e.File, s, s + 5));
        return items;
    }
}

static class Audio
{
    public static float[] Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var data = 12;
        while (data + 8 <= bytes.Length)
        {
            var id = Encoding.ASCII.GetString(bytes, data, 4);
            var size = BitConverter.ToInt32(bytes, data + 4);
            if (id == "data")
            {
                var samples = new float[size / 2];
                for (var i = 0; i < samples.Length; i++)
                    samples[i] = BitConverter.ToInt16(bytes, data + 8 + 2 * i) / 32768f;
                return samples;
            }
            data += 8 + size + (size & 1);
        }
        throw new InvalidDataException($"no data chunk: {path}");
    }

    public static float[] Slice(float[] audio, double? start, double? end) => start is null ? audio
        : audio[(int)(start.Value * 16000)..Math.Min(audio.Length, (int)(end!.Value * 16000))];

    public static JsonArray SaveF32(string path, float[] data, params int[] shape)
    {
        using (var stream = File.Create(path + ".f32"))
            stream.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));
        return new JsonArray(shape.Select(s => (JsonNode)s).ToArray());
    }
}

/// Peak dedicated and shared GPU memory of one process, per phase, in total and per adapter
/// (the counter instance names carry the adapter LUID, which shows which GPU did the work).
sealed class GpuSampler : IDisposable
{
    readonly int pid;
    readonly Thread thread;
    volatile bool stop;
    readonly Dictionary<string, (long Dedicated, long Shared)> peaks = [];
    readonly Dictionary<string, Dictionary<string, long>> adapterPeaks = [];
    readonly object gate = new();
    public string Phase { get; set; } = "start";

    public GpuSampler(int pid)
    {
        this.pid = pid;
        thread = new Thread(Loop) { IsBackground = true };
        thread.Start();
    }

    void Loop()
    {
        var category = new PerformanceCounterCategory("GPU Process Memory");
        var counters = new List<(string Adapter, PerformanceCounter D, PerformanceCounter S)>();
        var refreshed = DateTime.MinValue;
        while (!stop)
        {
            try
            {
                if (DateTime.UtcNow - refreshed > TimeSpan.FromSeconds(1))
                {
                    foreach (var (_, d, s) in counters) { d.Dispose(); s.Dispose(); }
                    counters = category.GetInstanceNames().Where(n => n.StartsWith($"pid_{pid}_"))
                        .Select(n => (n[(n.IndexOf("luid_", StringComparison.Ordinal))..],
                                      new PerformanceCounter("GPU Process Memory", "Dedicated Usage", n, true),
                                      new PerformanceCounter("GPU Process Memory", "Shared Usage", n, true)))
                        .ToList();
                    refreshed = DateTime.UtcNow;
                }
                long dedicated = 0, shared = 0;
                var byAdapter = new Dictionary<string, long>();
                foreach (var (adapter, d, s) in counters)
                {
                    var value = d.RawValue;
                    dedicated += value;
                    shared += s.RawValue;
                    byAdapter[adapter] = byAdapter.GetValueOrDefault(adapter) + value + s.RawValue;
                }
                lock (gate)
                {
                    var current = peaks.GetValueOrDefault(Phase);
                    peaks[Phase] = (Math.Max(current.Dedicated, dedicated), Math.Max(current.Shared, shared));
                    if (!adapterPeaks.TryGetValue(Phase, out var phasePeaks)) adapterPeaks[Phase] = phasePeaks = [];
                    foreach (var (adapter, value) in byAdapter)
                        phasePeaks[adapter] = Math.Max(phasePeaks.GetValueOrDefault(adapter), value);
                }
            }
            catch (InvalidOperationException) { refreshed = DateTime.MinValue; } // instance vanished
            Thread.Sleep(100);
        }
    }

    public JsonObject Report()
    {
        lock (gate)
            return new JsonObject(peaks.Select(p => KeyValuePair.Create(p.Key, (JsonNode?)new JsonObject
            {
                ["dedicated_bytes"] = p.Value.Dedicated, ["shared_bytes"] = p.Value.Shared,
                ["by_adapter_bytes"] = new JsonObject(adapterPeaks.GetValueOrDefault(p.Key, [])
                    .Select(a => KeyValuePair.Create(a.Key, (JsonNode?)a.Value))),
            })));
    }

    public void Dispose() { stop = true; thread.Join(); }
}

static class Timer
{
    public static double Seconds(Action action)
    {
        var watch = Stopwatch.StartNew();
        action();
        return watch.Elapsed.TotalSeconds;
    }
}

// ---------------------------------------------------------------- option A
static class OptionA
{
    static void Log(string message) => Console.Error.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {message}");

    public static async Task Run(Args o, Fixtures f, string outDir, JsonObject result)
    {
        var phases = new JsonObject();
        result["phases"] = phases;
        using var gpu = new GpuSampler(Environment.ProcessId);
        var total = Stopwatch.StartNew();

        if (o.Get("asr", "yes") == "yes")
        {
            gpu.Phase = "asr";
            phases["asr"] = await Asr(o, f, outDir);
            GC.Collect();
            Thread.Sleep(500);
        }
        var ep = o.Get("ep", "directml");
        DmlDevice = int.Parse(o.Get("dml-device", "0"));
        if (o.Get("onnx-phases", "yes") == "yes")
        {
            gpu.Phase = "speaker";
            phases["speaker"] = Speaker(o, f, outDir, ep);
            gpu.Phase = "events";
            phases["events"] = Events(o, f, outDir, ep);
            gpu.Phase = "laughter";
            phases["laughter"] = Laughter(o, f, outDir, ep);
        }
        gpu.Phase = "end";
        Thread.Sleep(300);
        result["total_seconds"] = total.Elapsed.TotalSeconds;
        result["gpu"] = gpu.Report();
        result["peak_working_set_bytes"] = Process.GetCurrentProcess().PeakWorkingSet64;
    }

    static async Task<JsonObject> Asr(Args o, Fixtures f, string outDir)
    {
        var runtime = o.Get("whisper-runtime", "cuda");
        RuntimeOptions.RuntimeLibraryOrder = [runtime switch
        {
            "cuda" => RuntimeLibrary.Cuda, "vulkan" => RuntimeLibrary.Vulkan, _ => RuntimeLibrary.Cpu,
        }];
        var phase = new JsonObject();
        WhisperFactory? factory = null;
        WhisperVadFactory? vadFactory = null;
        var dtw = o.Get("dtw", "no") == "yes";
        var gpuDevice = int.Parse(o.Get("gpu", "0"));
        var fixedLanguage = o.Get("fixed-language", "no") == "yes";
        var clipVad = o.Get("clip-vad", "yes") == "yes";
        Log($"asr: loading whisper ({runtime}, gpu={gpuDevice}, dtw={dtw}, fixed language={fixedLanguage})");
        phase["load_seconds"] = Timer.Seconds(() =>
        {
            factory = WhisperFactory.FromPath(o["whisper-model"], new WhisperFactoryOptions
            {
                UseGpu = runtime != "cpu",
                GpuDevice = gpuDevice,
                UseDtwTimeStamps = dtw,
                HeadsPreset = dtw ? WhisperAlignmentHeadsPreset.LargeV3Turbo : WhisperAlignmentHeadsPreset.None,
                UseFlashAttention = !dtw,
            });
            Log($"asr: whisper loaded from {RuntimeOptions.LoadedLibrary}; loading VAD");
            vadFactory = WhisperVadFactory.FromPath(o["vad-model"], new WhisperFactoryOptions
            {
                UseGpu = runtime != "cpu", GpuDevice = gpuDevice,
            });
        });
        phase["gpu_device"] = gpuDevice;
        phase["fixed_language"] = fixedLanguage;
        phase["clip_vad"] = clipVad;
        phase["vad_model"] = Path.GetFileName(o["vad-model"]);
        Log("asr: VAD loaded");
        phase["loaded_library"] = RuntimeOptions.LoadedLibrary?.ToString();
        phase["dtw"] = dtw;
        using var vad = vadFactory!.CreateBuilder()
            .WithThreshold(0.5f).WithMinSpeechDuration(TimeSpan.Zero)
            .WithMinSilenceDuration(TimeSpan.FromMilliseconds(160))
            .WithMaxSpeechDuration(TimeSpan.FromSeconds(30))
            .WithSpeechPadding(TimeSpan.FromMilliseconds(400)).Build();
        var builder = factory!.CreateBuilder()
            .WithLanguage("auto")
            .WithBeamSearchSamplingStrategy(b => b.WithBeamSize(5))
            .WithTokenTimestamps().WithNoContext();
        // Optional decoding guards against repetitive hallucinations (whisper's temperature
        // fallback): unset by default, so earlier runs keep Whisper.net's defaults.
        if (o.Get("temperature-inc", "") is { Length: > 0 } inc) builder = builder.WithTemperatureInc(float.Parse(inc));
        if (o.Get("entropy-threshold", "") is { Length: > 0 } ent) builder = builder.WithEntropyThreshold(float.Parse(ent));
        if (o.Get("logprob-threshold", "") is { Length: > 0 } lp) builder = builder.WithLogProbThreshold(float.Parse(lp));
        if (o.Get("no-speech-threshold", "") is { Length: > 0 } ns) builder = builder.WithNoSpeechThreshold(float.Parse(ns));
        using var processor = builder.Build();

        var excerpts = new JsonArray();
        foreach (var e in f.Excerpts)
        {
            Log($"asr: {e.Id}");
            var audio = Audio.Read(e.File);
            processor.ChangeLanguage(fixedLanguage ? e.Language : "auto");
            var watch = Stopwatch.StartNew();
            var transcript = await Transcribe(processor, vad, audio, useVad: true);
            excerpts.Add(new JsonObject { ["id"] = e.Id, ["seconds"] = watch.Elapsed.TotalSeconds,
                ["audio_seconds"] = e.Seconds });
            File.WriteAllText(Path.Combine(outDir, $"asr-{e.Id}.json"), transcript.ToJsonString());
        }
        phase["excerpts"] = excerpts;

        var clips = new JsonObject();
        var clipWatch = Stopwatch.StartNew();
        foreach (var c in o.Get("asr-clips", "yes") == "yes" ? f.Clips : [])
        {
            processor.ChangeLanguage(fixedLanguage ? c.Language : "auto");
            var transcript = await Transcribe(processor, vad, Audio.Read(c.File), useVad: clipVad);
            clips[c.Id] = new JsonObject { ["language"] = transcript["language"]?.DeepClone(),
                ["text"] = string.Join(" ", transcript["segments"]!.AsArray().Select(s => (string)s!["text"]!)) };
        }
        phase["clips_seconds"] = clipWatch.Elapsed.TotalSeconds;
        File.WriteAllText(Path.Combine(outDir, "asr-clips.json"), clips.ToJsonString());
        factory.Dispose();
        vadFactory.Dispose();
        return phase;
    }

    // VAD -> chunks of at most 30 s (as faster-whisper's batched pipeline) -> one whisper call per
    // chunk without previous-text context; times are mapped back to the input.
    static async Task<JsonObject> Transcribe(WhisperProcessor processor, WhisperVadProcessor vad,
        float[] audio, bool useVad)
    {
        var chunks = new List<(int Start, int End)>();
        if (useVad)
        {
            foreach (var s in vad.DetectSpeech(audio))
            {
                var start = (int)(s.Start.TotalSeconds * 16000);
                var end = Math.Min(audio.Length, (int)(s.End.TotalSeconds * 16000));
                if (chunks.Count > 0 && end - chunks[^1].Start <= 30 * 16000)
                    chunks[^1] = (chunks[^1].Start, end);
                else chunks.Add((start, end));
            }
        }
        else chunks.Add((0, audio.Length));
        var segments = new JsonArray();
        string? language = null;
        foreach (var (start, end) in chunks)
        {
            var offset = start / 16000.0;
            await foreach (var segment in processor.ProcessAsync(audio[start..end]))
            {
                language ??= segment.Language;
                var words = new JsonArray();
                JsonObject? word = null;
                foreach (var token in segment.Tokens ?? [])
                {
                    if (token.Text is null || token.Text.StartsWith("[_") || token.Text.StartsWith("<|")) continue;
                    var t0 = offset + token.Start / 100.0;
                    var t1 = offset + token.End / 100.0;
                    var dtw = token.DtwTimestamp >= 0 ? offset + token.DtwTimestamp / 100.0 : (double?)null;
                    if (word is null || token.Text.StartsWith(' '))
                    {
                        word = new JsonObject { ["word"] = token.Text, ["start"] = Math.Round(t0, 3),
                            ["end"] = Math.Round(t1, 3), ["dtw"] = dtw is null ? null : Math.Round(dtw.Value, 3),
                            ["probability"] = Math.Round(token.Probability, 4) };
                        words.Add(word);
                    }
                    else
                    {
                        word["word"] = (string)word["word"]! + token.Text;
                        word["end"] = Math.Round(t1, 3);
                    }
                }
                segments.Add(new JsonObject
                {
                    ["start"] = Math.Round(offset + segment.Start.TotalSeconds, 3),
                    ["end"] = Math.Round(offset + segment.End.TotalSeconds, 3),
                    ["text"] = segment.Text.Trim(), ["words"] = words,
                });
            }
        }
        return new JsonObject { ["language"] = language, ["segments"] = segments, ["chunks"] = chunks.Count };
    }

    // DirectML device ids follow DXGI adapter order, which the GPU sampler's per-adapter LUIDs
    // confirm afterwards.
    public static int DmlDevice { get; set; }

    static SessionOptions Session(string ep)
    {
        var so = new SessionOptions();
        if (ep == "directml")
        {
            so.EnableMemoryPattern = false;
            so.ExecutionMode = ExecutionMode.ORT_SEQUENTIAL;
            so.AppendExecutionProvider_DML(DmlDevice);
        }
        return so;
    }

    static float[] RunOne(InferenceSession session, string input, float[] data, int[] shape)
    {
        using var results = session.Run([NamedOnnxValue.CreateFromTensor(input, new DenseTensor<float>(data, shape))]);
        return results.First().AsTensor<float>().ToArray();
    }

    static JsonObject Speaker(Args o, Fixtures f, string outDir, string ep)
    {
        var phase = new JsonObject();
        InferenceSession? session = null;
        phase["load_seconds"] = Timer.Seconds(() => session = new InferenceSession(
            Path.Combine(o["onnx"], "ecapa.onnx"), Session(ep)));
        var vectors = new float[f.Clips.Count * 192];
        var times = new JsonArray();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < f.Clips.Count; i++)
        {
            var audio = Audio.Read(f.Clips[i].File);
            var item = Stopwatch.StartNew();
            var emb = audio.Length < 6400 ? Enumerable.Repeat(float.NaN, 192).ToArray()
                : RunOne(session!, "audio", audio, [1, audio.Length]);
            emb.CopyTo(vectors, i * 192);
            times.Add(item.Elapsed.TotalSeconds);
        }
        phase["seconds"] = watch.Elapsed.TotalSeconds;
        phase["item_seconds"] = times;
        phase["shape"] = Audio.SaveF32(Path.Combine(outDir, "embed"), vectors, f.Clips.Count, 192);
        session!.Dispose();
        return phase;
    }

    static JsonObject Events(Args o, Fixtures f, string outDir, string ep)
    {
        var phase = new JsonObject();
        InferenceSession? fbank = null, ast = null;
        phase["load_seconds"] = Timer.Seconds(() =>
        {
            fbank = new InferenceSession(Path.Combine(o["onnx"], "ast_fbank.onnx"), Session(ep));
            ast = new InferenceSession(Path.Combine(o["onnx"], "ast.onnx"), Session(ep));
        });
        var items = f.EventItems();
        var cache = new Dictionary<string, float[]>();
        var scores = new List<float>();
        var watch = Stopwatch.StartNew();
        for (var offset = 0; offset < items.Count; offset += 8)
        {
            var batch = items.Skip(offset).Take(8).ToList();
            var inputs = new float[batch.Count * 1024 * 128];
            for (var b = 0; b < batch.Count; b++)
            {
                var (path, start, end) = batch[b];
                if (!cache.TryGetValue(path, out var audio)) cache[path] = audio = Audio.Read(path);
                var samples = Audio.Slice(audio, start, end);
                RunOne(fbank!, "audio", samples, [1, samples.Length]).CopyTo(inputs, b * 1024 * 128);
            }
            foreach (var logit in RunOne(ast!, "input_values", inputs, [batch.Count, 1024, 128]))
                scores.Add(1f / (1f + MathF.Exp(-logit)));
        }
        phase["seconds"] = watch.Elapsed.TotalSeconds;
        phase["items"] = items.Count;
        phase["shape"] = Audio.SaveF32(Path.Combine(outDir, "events"), scores.ToArray(), items.Count, 527);
        fbank!.Dispose();
        ast!.Dispose();
        return phase;
    }

    static JsonObject Laughter(Args o, Fixtures f, string outDir, string ep)
    {
        var phase = new JsonObject();
        InferenceSession? mel = null, resnet = null;
        phase["load_seconds"] = Timer.Seconds(() =>
        {
            mel = new InferenceSession(Path.Combine(o["onnx"], "laughter_mel.onnx"), Session(ep));
            resnet = new InferenceSession(Path.Combine(o["onnx"], "laughter_resnet.onnx"), Session(ep));
        });
        var excerpts = new JsonArray();
        foreach (var e in f.Excerpts)
        {
            var audio = Audio.Read(e.File);
            var watch = Stopwatch.StartNew();
            var power = RunOne(mel!, "audio", audio, [1, audio.Length]);
            var frames = power.Length / 128;
            var reference = 20 * MathF.Log10(Math.Max(power.Max(), 1e-5f));
            var db = power.Select(p => Math.Max(20 * MathF.Log10(Math.Max(p, 1e-5f)) - reference, -80f)).ToArray();
            var count = frames - 44 + 1;
            var probabilities = new List<float>(Math.Max(count, 0));
            for (var first = 0; first < count; first += 64)
            {
                var n = Math.Min(64, count - first);
                var windows = new float[n * 44 * 128];
                for (var w = 0; w < n; w++)
                    Array.Copy(db, (first + w) * 128, windows, w * 44 * 128, 44 * 128);
                probabilities.AddRange(RunOne(resnet!, "windows", windows, [n, 1, 44, 128]));
            }
            excerpts.Add(new JsonObject { ["id"] = e.Id, ["seconds"] = watch.Elapsed.TotalSeconds,
                ["shape"] = Audio.SaveF32(Path.Combine(outDir, $"laughter-{e.Id}"), probabilities.ToArray(),
                    probabilities.Count) });
        }
        phase["excerpts"] = excerpts;
        mel!.Dispose();
        resnet!.Dispose();
        return phase;
    }
}

// ---------------------------------------------------------------- option B driver
static class OptionB
{
    public static async Task Run(Args o, Fixtures f, string outDir, JsonObject result)
    {
        var phases = new JsonObject();
        result["phases"] = phases;
        var start = new ProcessStartInfo(o["python"])
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8,
        };
        start.ArgumentList.Add(o["server"]);
        start.Environment["S1_MODELS"] = o["models"];
        start.Environment["S1_DEVICE"] = o.Get("device", "cuda");
        var fixedLanguage = o.Get("fixed-language", "no") == "yes";
        result["fixed_language"] = fixedLanguage;
        start.Environment["PYTHONIOENCODING"] = "utf-8";
        start.Environment["HF_HUB_OFFLINE"] = "1";
        var total = Stopwatch.StartNew();
        using var process = Process.Start(start)!;
        var log = new StreamWriter(Path.Combine(outDir, "server-stderr.log"));
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.WriteLine(e.Data); };
        process.BeginErrorReadLine();
        var ready = await process.StandardOutput.ReadLineAsync() ?? throw new IOException("server did not start");
        result["startup_seconds"] = total.Elapsed.TotalSeconds;
        result["ready"] = ready;
        // A venv's python.exe is a launcher that starts the real interpreter as a child, so the
        // sampled process is the one the server reports, not the launcher.
        var serverPid = (int)JsonNode.Parse(ready)!["pid"]!;
        result["server_pid_differs_from_launcher"] = serverPid != process.Id;
        using var gpu = new GpuSampler(serverPid);
        gpu.Phase = "startup";

        async Task<JsonObject> Call(JsonObject request)
        {
            var watch = Stopwatch.StartNew();
            await process.StandardInput.WriteLineAsync(request.ToJsonString());
            await process.StandardInput.FlushAsync();
            var line = await process.StandardOutput.ReadLineAsync() ?? throw new IOException("server closed");
            var reply = JsonNode.Parse(line)!.AsObject();
            reply["round_trip_seconds"] = watch.Elapsed.TotalSeconds;
            if (!(bool)reply["ok"]!) throw new InvalidOperationException($"{request["op"]}: {reply["error"]}");
            return reply;
        }

        // Transcription
        gpu.Phase = "asr";
        var asr = new JsonObject { ["load_seconds"] = (double)(await Call(new() { ["op"] = "load", ["model"] = "asr" }))["round_trip_seconds"]! };
        var excerpts = new JsonArray();
        foreach (var e in f.Excerpts)
        {
            var reply = await Call(new() { ["op"] = "transcribe", ["path"] = e.File,
                ["language"] = fixedLanguage ? e.Language : null,
                ["out"] = Path.Combine(outDir, $"asr-{e.Id}.json") });
            excerpts.Add(new JsonObject { ["id"] = e.Id, ["seconds"] = reply["round_trip_seconds"]!.DeepClone(),
                ["server_seconds"] = reply["seconds"]!.DeepClone(), ["audio_seconds"] = e.Seconds });
        }
        asr["excerpts"] = excerpts;
        var clips = new JsonObject();
        var clipWatch = Stopwatch.StartNew();
        var temp = Path.Combine(outDir, "asr-clip.tmp.json");
        foreach (var c in f.Clips)
        {
            await Call(new() { ["op"] = "transcribe", ["path"] = c.File,
                ["language"] = fixedLanguage ? c.Language : null, ["out"] = temp });
            var t = JsonNode.Parse(File.ReadAllText(temp))!;
            clips[c.Id] = new JsonObject { ["language"] = t["language"]?.DeepClone(),
                ["text"] = string.Join(" ", t["segments"]!.AsArray().Select(s => (string)s!["text"]!)) };
        }
        File.Delete(temp);
        asr["clips_seconds"] = clipWatch.Elapsed.TotalSeconds;
        File.WriteAllText(Path.Combine(outDir, "asr-clips.json"), clips.ToJsonString());
        await Call(new() { ["op"] = "unload", ["model"] = "asr" });
        phases["asr"] = asr;

        // Voices
        gpu.Phase = "speaker";
        var speaker = new JsonObject { ["load_seconds"] = (double)(await Call(new() { ["op"] = "load", ["model"] = "speaker" }))["round_trip_seconds"]! };
        var paths = new JsonArray(f.Clips.Select(c => (JsonNode)c.File).ToArray());
        var embed = await Call(new() { ["op"] = "embed", ["paths"] = paths, ["out"] = Path.Combine(outDir, "embed") });
        speaker["seconds"] = embed["round_trip_seconds"]!.DeepClone();
        speaker["shape"] = embed["shape"]!.DeepClone();
        await Call(new() { ["op"] = "unload", ["model"] = "speaker" });
        phases["speaker"] = speaker;

        // Events
        gpu.Phase = "events";
        var events = new JsonObject { ["load_seconds"] = (double)(await Call(new() { ["op"] = "load", ["model"] = "events" }))["round_trip_seconds"]! };
        var items = new JsonArray(f.EventItems().Select(i => i.Start is null ? (JsonNode)i.Path
            : new JsonArray(i.Path, i.Start, i.End)).ToArray());
        var ev = await Call(new() { ["op"] = "events", ["items"] = items, ["out"] = Path.Combine(outDir, "events") });
        events["seconds"] = ev["round_trip_seconds"]!.DeepClone();
        events["items"] = items.Count;
        events["shape"] = ev["shape"]!.DeepClone();
        await Call(new() { ["op"] = "unload", ["model"] = "events" });
        phases["events"] = events;

        // Laughter
        gpu.Phase = "laughter";
        var laughter = new JsonObject { ["load_seconds"] = (double)(await Call(new() { ["op"] = "load", ["model"] = "laughter" }))["round_trip_seconds"]! };
        var lx = new JsonArray();
        foreach (var e in f.Excerpts)
        {
            var reply = await Call(new() { ["op"] = "laughter", ["path"] = e.File,
                ["out"] = Path.Combine(outDir, $"laughter-{e.Id}") });
            lx.Add(new JsonObject { ["id"] = e.Id, ["seconds"] = reply["round_trip_seconds"]!.DeepClone(),
                ["shape"] = reply["shape"]!.DeepClone() });
        }
        laughter["excerpts"] = lx;
        await Call(new() { ["op"] = "unload", ["model"] = "laughter" });
        phases["laughter"] = laughter;

        gpu.Phase = "end";
        await process.StandardInput.WriteLineAsync("{\"op\":\"quit\"}");
        await process.StandardInput.FlushAsync();
        await process.WaitForExitAsync();
        result["total_seconds"] = total.Elapsed.TotalSeconds;
        result["gpu"] = gpu.Report();
        lock (log) log.Dispose();
    }
}

// ---------------------------------------------------------------- LLM
static class Llm
{
    static readonly (string Name, string Definition)[] Categories =
    [
        ("yes", "Affirmation, acceptance, agreement, consent, or willingness."),
        ("no", "Refusal, rejection, disagreement, or a clear negative answer."),
        ("help", "Asking for assistance, rescue, or protection."),
        ("insult", "A direct insult, taunt, mockery, or derogatory address."),
        ("intimidate", "A threat or warning intended to frighten or deter someone."),
        ("sorry", "An apology or expression of remorse."),
        ("laugh", "Actual audible laughter, chuckling, or giggling; not merely the word laugh."),
        ("thanks", "Gratitude or appreciation directed toward someone."),
        ("friendl", "Friendship, affection, reassurance, or friendly support."),
        ("retreat", "An instruction or intention to flee, withdraw, or get away."),
        ("hold", "An instruction to wait, stop moving, hold position, or hold on."),
        ("hello", "A greeting, welcome, or introduction used as a greeting."),
        ("follow", "An invitation or instruction to follow, accompany, or come along."),
        ("battle", "A battle cry, rally to fight, or instruction to attack."),
        ("respect", "Admiration, praise, recognition of ability, or explicit respect."),
        ("incoming", "A warning that enemies, fire or danger are approaching."),
        ("job", "Praise for a task done well, such as 'good job' or 'well done'."),
        ("goodbye", "A farewell or leave-taking."),
        ("behind", "A warning that someone or something is behind."),
    ];

    static string Prompt(string text)
    {
        var system = new StringBuilder("You classify one short line of game or show dialogue into exactly one category.\nCategories:\n");
        foreach (var (name, definition) in Categories) system.Append($"- {name}: {definition}\n");
        system.Append("- none: no category fits.\nAnswer only with JSON: {\"category\": \"<name>\"}");
        return $"<|im_start|>system\n{system}<|im_end|>\n<|im_start|>user\nLine: \"{text}\"<|im_end|>\n" +
               "<|im_start|>assistant\n<think>\n\n</think>\n\n";
    }

    public static async Task Run(Args o, Fixtures f, string outDir, JsonObject result)
    {
        var mode = o["mode"];           // server | inproc
        var backend = o["backend"];     // cuda | vulkan
        var clips = f.Clips.Where(c => c.Text.Length > 0).ToList();
        var answers = new JsonObject();
        var times = new JsonArray();
        var watch = Stopwatch.StartNew();
        if (mode == "server")
        {
            var exe = Path.Combine(o["server-bin"], "llama-server.exe");
            var port = 18000 + Random.Shared.Next(1000);
            var start = new ProcessStartInfo(exe)
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var a in new[] { "-m", o["model"], "-ngl", "99", "-c", "4096", "--port", port.ToString(),
                         "--host", "127.0.0.1", "-np", "1", "--no-webui" })
                start.ArgumentList.Add(a);
            if (o.Get("llama-device", "") is { Length: > 0 } device)
            {
                start.ArgumentList.Add("--device");
                start.ArgumentList.Add(device); // e.g. Vulkan1 for the second Vulkan GPU
            }
            using var process = Process.Start(start)!;
            var log = new StreamWriter(Path.Combine(outDir, "llama-server.log"));
            process.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.WriteLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (log) log.WriteLine(e.Data); };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            using var gpu = new GpuSampler(process.Id) { Phase = "load" };
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromMinutes(5) };
            while (true)
            {
                if (process.HasExited) throw new InvalidOperationException("llama-server exited during load");
                try { if ((await http.GetAsync("/health")).IsSuccessStatusCode) break; } catch (HttpRequestException) { }
                await Task.Delay(100);
            }
            result["load_seconds"] = watch.Elapsed.TotalSeconds;
            gpu.Phase = "classify";
            var classify = Stopwatch.StartNew();
            double promptMs = 0, predictMs = 0; long promptN = 0, predictN = 0;
            foreach (var c in clips)
            {
                var item = Stopwatch.StartNew();
                var response = await http.PostAsJsonAsync("/completion", new JsonObject
                {
                    ["prompt"] = Prompt(c.Text), ["n_predict"] = 24, ["temperature"] = 0,
                    ["cache_prompt"] = false, ["stop"] = new JsonArray("<|im_end|>"),
                });
                var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
                times.Add(item.Elapsed.TotalSeconds);
                answers[c.Id] = (string?)body["content"];
                var timings = body["timings"];
                promptN += (long)timings!["prompt_n"]!; promptMs += (double)timings["prompt_ms"]!;
                predictN += (long)timings["predicted_n"]!; predictMs += (double)timings["predicted_ms"]!;
            }
            result["classify_seconds"] = classify.Elapsed.TotalSeconds;
            result["prompt_tokens_per_second"] = promptN / (promptMs / 1000);
            result["generated_tokens_per_second"] = predictN / (predictMs / 1000);
            gpu.Phase = "end";
            process.Kill();
            await process.WaitForExitAsync();
            result["gpu"] = gpu.Report();
            lock (log) log.Dispose();
        }
        else
        {
            NativeLibraryConfig.All.WithCuda(backend == "cuda").WithVulkan(backend == "vulkan").WithAutoFallback(false);
            using var gpu = new GpuSampler(Environment.ProcessId) { Phase = "load" };
            var parameters = new ModelParams(o["model"]) { ContextSize = 4096, GpuLayerCount = 99 };
            using var weights = LLamaWeights.LoadFromFile(parameters);
            result["load_seconds"] = watch.Elapsed.TotalSeconds;
            var executor = new StatelessExecutor(weights, parameters);
            var inference = new InferenceParams
            {
                MaxTokens = 24, AntiPrompts = ["<|im_end|>"],
                SamplingPipeline = new DefaultSamplingPipeline { Temperature = 0 },
            };
            gpu.Phase = "classify";
            var classify = Stopwatch.StartNew();
            foreach (var c in clips)
            {
                var item = Stopwatch.StartNew();
                var text = new StringBuilder();
                await foreach (var piece in executor.InferAsync(Prompt(c.Text), inference)) text.Append(piece);
                times.Add(item.Elapsed.TotalSeconds);
                answers[c.Id] = text.ToString();
            }
            result["classify_seconds"] = classify.Elapsed.TotalSeconds;
            gpu.Phase = "end";
            result["gpu"] = gpu.Report();
        }
        result["item_seconds"] = times;
        File.WriteAllText(Path.Combine(outDir, "llm-answers.json"), answers.ToJsonString());
    }
}
