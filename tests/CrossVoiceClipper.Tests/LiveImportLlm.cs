using CrossVoiceClipper.Engine.Application;

namespace CrossVoiceClipper.Tests;

/// <summary>N2: «--live-import-llm store data gguf» imports a language model into an isolated data folder and makes it the active one,
/// as «Importar» and «Usar» in Modelos do, so a copy for a check uses it. Never part of the normal run.</summary>
static class LiveImportLlm
{
    public static async Task<int> RunAsync(string store, string data, string gguf)
    {
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        try
        {
            var models = engine.ImportLlm(gguf);
            var imported = models.Llms.Last(l => l.Source == CrossVoiceClipper.Engine.Contracts.LlmSource.Imported);
            models = engine.ActivateLlm(imported.Id);
            Console.WriteLine(string.Join("\n", models.Llms.Select(l => $"{l.Id} {l.Name} {l.State} active={l.Active}")));
            return 0;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }
}
