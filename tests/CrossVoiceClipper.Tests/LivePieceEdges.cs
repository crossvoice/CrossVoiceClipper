using CrossVoiceClipper.Engine.Application;

namespace CrossVoiceClipper.Tests;

/// <summary>N2: «--live-piece-edges store data project» lists, for every stored composed piece of a copied project, the edges it was cut with
/// and the edges the current cut rule gives the same take (D219), so a change of the rule can be seen on real material. Reads only; never
/// part of the normal run.</summary>
static class LivePieceEdges
{
    public static async Task<int> RunAsync(string store, string data, string projectName)
    {
        var engine = new ClipperEngine(new EngineOptions
        {
            DataDirectory = data,
            Models = new ModelsOptions { StoreFolder = store, ResumeOnStart = false, InferenceScript = LiveExtraction.RepositoryScript() },
        });
        try
        {
            var project = engine.ListProjects().Single(p => p.Name == projectName);
            foreach (var c in engine.GetComposer(project.Id).Characters) Console.WriteLine($"inventory {c.Name}: {c.Words} words, {c.Runs} cuttable runs");
            foreach (var clip in engine.GetClips(project.Id).Clips.Where(c => c.Composed))
                foreach (var piece in clip.Pieces!)
                {
                    var take = piece.Takes.FirstOrDefault(t => t.ItemId == piece.ItemId && Math.Abs(t.StartMs - piece.StartMs) <= 500 && Math.Abs(t.EndMs - piece.EndMs) <= 500);
                    Console.WriteLine($"{piece.Text,-40} was {piece.StartMs}–{piece.EndMs} ({piece.EndMs - piece.StartMs} ms)  now " +
                        (take is null ? "no longer a run" : $"{take.StartMs}–{take.EndMs} ({take.EndMs - take.StartMs} ms, start {take.StartMs - piece.StartMs:+0;-0}, end {take.EndMs - piece.EndMs:+0;-0})"));
                }
            return 0;
        }
        finally
        {
            await engine.ShutdownAsync();
        }
    }
}
