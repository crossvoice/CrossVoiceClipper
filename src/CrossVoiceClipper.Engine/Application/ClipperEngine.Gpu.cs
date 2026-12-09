using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Inference;
using CrossVoiceClipper.Engine.Infrastructure.Models;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice S4, the graphics card (D87 point 10, screen 54 B): on a PC with more than one
/// compatible NVIDIA card, the user chooses which one Clipper uses, for the inference process and the
/// language model. With one card nothing is chosen and nothing changes.</summary>
public sealed partial class ClipperEngine
{
    IReadOnlyList<GpuDto>? _gpus;

    /// <summary>Every NVIDIA card, from the last look unless <paramref name="refresh"/>; nvidia-smi runs
    /// outside the locks.</summary>
    IReadOnlyList<GpuDto> Gpus(bool refresh)
    {
        lock (_modelsSync) if (!refresh && _gpus is not null) return _gpus;
        var all = _gpuProbe.ProbeAll();
        lock (_modelsSync) _gpus = all;
        return all;
    }

    static List<GpuDto> Choosable(IReadOnlyList<GpuDto> gpus) => gpus.Where(g => GpuRequirement.IsUsable(g.Status) && g.Uuid is not null).ToList();

    /// <summary>The chosen card's UUID while it is one of several compatible cards; null otherwise, so a
    /// card that was removed never leaves the inference process without a GPU.</summary>
    string? ChosenGpu()
    {
        var saved = _app.Get(AppStore.KeyGpu);
        if (saved is null) return null;
        var choosable = Choosable(Gpus(false));
        return choosable.Count > 1 && choosable.Any(g => g.Uuid == saved) ? saved : null;
    }

    /// <summary>The chosen card as llama-server finds it: its name and its place among the cards that
    /// share that name.</summary>
    ChosenCard? ChosenCardForLlm()
    {
        if (ChosenGpu() is not { } uuid) return null;
        var gpus = Gpus(false);
        var card = gpus.First(g => g.Uuid == uuid);
        var index = gpus.Where(g => g.Name == card.Name).ToList().FindIndex(g => g.Uuid == uuid);
        return card.Name is null ? null : new ChosenCard(card.Name, Math.Max(0, index));
    }

    /// <summary>The card shown on the Models page: the chosen one, or the most capable.</summary>
    GpuDto ShownGpu(IReadOnlyList<GpuDto> gpus) =>
        ChosenGpu() is { } uuid && gpus.FirstOrDefault(g => g.Uuid == uuid) is { } chosen ? chosen : NvidiaSmiProbe.Best(gpus);

    /// <summary>Chooses the card Clipper uses (54 B). A loaded language model is released; the inference
    /// process is stopped now if it is idle, and otherwise moves to the new card on its next request
    /// (review 2), so choosing never waits for a running transcription.</summary>
    public async Task<ModelsDto> ChooseGpuAsync(string uuid)
    {
        var card = Choosable(Gpus(true)).FirstOrDefault(g => g.Uuid == uuid)
            ?? throw new ClipperException(ErrorCodes.InvalidRequest, $"no compatible card {uuid}");
        lock (_sync) _app.Set((AppStore.KeyGpu, uuid));
        lock (_modelsSync) _gpu = card;
        Log(DiagnosticLevels.Info, EventCodes.GpuChosen, ClipperException.Arg("name", card.Name ?? uuid));
        bool loaded;
        lock (_modelsSync) loaded = _llmState is LlmRuntimeState.Loaded or LlmRuntimeState.Loading;
        if (loaded)
        {
            // A running file starts again on the new card (review 4).
            CancelExtraction();
            await ReleaseLlmCoreAsync().ConfigureAwait(false);
        }
        await _inference.ReleaseIfIdleAsync().ConfigureAwait(false);
        RaiseModelsChanged();
        return GetModels();
    }
}
