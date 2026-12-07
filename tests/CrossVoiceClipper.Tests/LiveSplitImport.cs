using System.Diagnostics;
using System.Text.Json;
using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.Tests;

/// <summary>Live check of s8.1, never part of the normal run: a real GGUF model split into several
/// files is imported through the Host's pipe from one of its parts, loaded by the real llama-server
/// on the GPU and removed again. The store must already hold the engine; the data folder is a new,
/// isolated one. The original files are only hard-linked, never changed.</summary>
static class LiveSplitImport
{
    public static async Task<int> RunAsync(string store, string data, string evidence, string part)
    {
        Directory.CreateDirectory(evidence);
        var pipe = "CrossVoiceClipper.Split." + Guid.NewGuid().ToString("N");
        var app = HostApp.Build(new ClipperHostOptions
        {
            PipeName = pipe,
            Engine = new EngineOptions
            {
                DataDirectory = data,
                Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
            },
        });
        await app.StartAsync();
        var result = new Dictionary<string, object?>();
        var originals = GgufParts.Names(Path.GetFileName(part)).Select(n => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(part))!, n)).ToList();
        result["parts"] = originals.Select(p => new { name = Path.GetFileName(p), bytes = new FileInfo(p).Length, links = ModelStore.LinkCount(p) }).ToList();
        var ok = false;
        using var client = new HostClient(pipe);
        string? importedId = null;
        string? recommendedId = null;
        try
        {
            var before = await client.ModelsAsync(refreshGpu: true);
            result["gpu"] = new { before.Gpu.Name, before.Gpu.MemoryBytes };
            var recommended = before.Llms.Single(l => l.Source == LlmSource.Recommended);
            recommendedId = recommended.Id;

            var watch = Stopwatch.StartNew();
            var imported = (await client.ImportLlmAsync(part)).Llms.Single(l => l.Source == LlmSource.Imported);
            importedId = imported.Id;
            result["import"] = new
            {
                seconds = Math.Round(watch.Elapsed.TotalSeconds, 1),
                imported.Id, imported.Name, imported.Quantization, imported.SizeBytes, imported.GpuMemoryBytes, State = imported.State.ToString(),
                stored = Directory.GetFiles(Path.Combine(store, "llm", imported.Id)).Select(f => new { name = Path.GetFileName(f), links = ModelStore.LinkCount(f) }).ToList(),
            };
            var expectedBytes = originals.Sum(p => new FileInfo(p).Length);

            await client.ActivateLlmAsync(imported.Id);
            watch.Restart();
            var loaded = await client.LoadLlmAsync();
            result["load"] = new
            {
                seconds = Math.Round(watch.Elapsed.TotalSeconds, 1),
                State = loaded.Runtime.State.ToString(), loaded.Runtime.GpuMemoryBytes, loaded.Runtime.ErrorCode,
            };
            await Task.Delay(TimeSpan.FromSeconds(3));
            result["gpu_memory_after_3s"] = (await client.ModelsAsync()).Runtime.GpuMemoryBytes;
            ok = imported.State == PackageState.Ready && imported.SizeBytes == expectedBytes && loaded.Runtime.State == LlmRuntimeState.Loaded;
        }
        catch (Exception ex)
        {
            result["error"] = ex.ToString();
        }
        finally
        {
            // Cleaned up also after a failed load, so the shared store keeps no import of this run.
            try
            {
                await client.ReleaseLlmAsync();
                if (recommendedId is not null) await client.ActivateLlmAsync(recommendedId);
                if (importedId is not null)
                {
                    var removed = await client.RemoveLlmAsync(importedId);
                    result["removed"] = removed.Llms.All(l => l.Id != importedId) && !Directory.Exists(Path.Combine(store, "llm", importedId));
                }
            }
            catch (Exception ex)
            {
                result["cleanup_error"] = ex.ToString();
            }
            result["originals_after"] = originals.Select(p => new { name = Path.GetFileName(p), exists = File.Exists(p), links = ModelStore.LinkCount(p) }).ToList();
            await app.StopAsync();
            await app.DisposeAsync();
        }
        ok = ok && result.GetValueOrDefault("removed") is true;
        var log = Path.Combine(data, "diagnostics", "models", "llama-server.log");
        if (File.Exists(log))
        {
            // Where llama.cpp put the weights: its buffer and offload lines.
            result["llama_log"] = File.ReadLines(log).Where(l => l.Contains("buffer size", StringComparison.Ordinal) || l.Contains("offload", StringComparison.Ordinal)
                || l.Contains("split", StringComparison.OrdinalIgnoreCase) || l.Contains("error", StringComparison.OrdinalIgnoreCase)).Take(60).ToList();
        }
        result["ok"] = ok;
        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(evidence, "live-split-import.json"), json);
        Console.WriteLine(json);
        return ok ? 0 : 1;
    }
}
