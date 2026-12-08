using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Tests;

/// <summary>Live qualification of S1's real chain, outside the normal test run:
///   CrossVoiceClipper.Tests --live-provision &lt;data folder&gt; &lt;inference script&gt;
/// It downloads the real catalog into an isolated data folder, installs the engine, runs the
/// engine check on the GPU, then loads and releases the active LLM, writing progress and a
/// summary (live-provision.json) next to the data folder.</summary>
static class LiveProvision
{
    public static async Task<int> RunAsync(string data, string script)
    {
        var summary = new Dictionary<string, object?> { ["started"] = DateTimeOffset.UtcNow };
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { ResumeOnStart = false, InferenceScript = script },
        });
        var watch = Stopwatch.StartNew();
        try
        {
            var models = engine.GetModels(refreshGpu: true);
            summary["gpu"] = models.Gpu;
            summary["requiredBytes"] = models.Storage.RequiredBytes;
            Console.WriteLine($"GPU {models.Gpu.Name} {models.Gpu.Status}; needs {models.Storage.RequiredBytes / 1e9:0.0} GB, free {models.Storage.FreeBytes / 1e9:0} GB");
            engine.StartModels();
            var last = "";
            while (true)
            {
                models = engine.GetModels();
                var line = $"{watch.Elapsed:hh\\:mm\\:ss} {models.Provisioning.DoneBytes / 1e9:0.00}/{models.Provisioning.TotalBytes / 1e9:0.00} GB " +
                           string.Join(" ", models.Packages.Select(p => $"{p.Id}={p.State}"));
                if (line[9..] != last) { Console.WriteLine(line); last = line[9..]; }
                if (!models.Provisioning.Running) break;
                await Task.Delay(2000);
            }
            summary["provisioningSeconds"] = watch.Elapsed.TotalSeconds;
            summary["provisioningError"] = models.Provisioning.ErrorCode;
            summary["ready"] = models.Ready;
            summary["storeUsedBytes"] = engine.GetModels().Storage.UsedBytes;
            summary["engineCheck"] = engine.ReadDiagnostics().LastOrDefault(d => d.Code == EventCodes.ModelsEngineVerified)?.Detail;
            if (!models.Ready)
            {
                summary["diagnostics"] = engine.ReadDiagnostics().Where(d => d.Level == DiagnosticLevels.Error).TakeLast(5).ToList();
                return Finish(data, summary, 1);
            }
            var load = Stopwatch.StartNew();
            models = await engine.LoadLlmAsync();
            summary["llmLoadSeconds"] = load.Elapsed.TotalSeconds;
            summary["llmRuntime"] = models.Runtime;
            Console.WriteLine($"LLM {models.Runtime.State} in {load.Elapsed.TotalSeconds:0.0} s, GPU memory {models.Runtime.GpuMemoryBytes / 1e9:0.00} GB");
            // L1: llama-server refuses a request without its key (on Linux the key goes in LLAMA_API_KEY, not the command line).
            var keyRequired = await KeyRequiredAsync(engine.LoadedLlm);
            summary["llmKeyRequired"] = keyRequired;
            Console.WriteLine($"llama-server without its key: {(keyRequired ? "refused" : "ANSWERED")}");
            models = await engine.ReleaseLlmAsync();
            summary["llmAfterRelease"] = models.Runtime.State;
            return Finish(data, summary, models.Runtime.State == LlmRuntimeState.NotLoaded && keyRequired ? 0 : 1);
        }
        catch (Exception ex)
        {
            summary["exception"] = ex.ToString();
            Console.WriteLine(ex);
            return Finish(data, summary, 1);
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }

    /// <summary>L1: a request without llama-server's key is refused (401), one with it answers.</summary>
    static async Task<bool> KeyRequiredAsync(CrossVoiceClipper.Engine.Infrastructure.Inference.ILlmServer? server)
    {
        if (server is null) return false;
        // «/tokenize» is not one of llama-server's public endpoints (health and the model list are).
        using var http = new HttpClient { BaseAddress = server.BaseAddress, Timeout = TimeSpan.FromSeconds(10) };
        using var without = await http.PostAsync("tokenize", new StringContent("{\"content\":\"a\"}", System.Text.Encoding.UTF8, "application/json"));
        using var request = new HttpRequestMessage(HttpMethod.Post, "tokenize") { Content = new StringContent("{\"content\":\"a\"}", System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", server.ApiKey);
        using var with = await http.SendAsync(request);
        return without.StatusCode == System.Net.HttpStatusCode.Unauthorized && with.IsSuccessStatusCode;
    }

    static int Finish(string data, Dictionary<string, object?> summary, int code)
    {
        summary["finished"] = DateTimeOffset.UtcNow;
        summary["exitCode"] = code;
        var path = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(data))!, "live-provision.json");
        File.WriteAllText(path, JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"summary: {path}");
        return code;
    }
}
