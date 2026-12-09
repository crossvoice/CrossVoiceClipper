"""S4 voices measurement, GPU part: preparation cost and the utterance and clip embeddings.

Models load through src/inference/clipper_inference.py (load_transcription, load_voices) from
the store named by CLIPPER_MODELS. Each stage runs in its own process so its GPU memory is
measured alone:

  transcribe  faster-whisper large-v3-turbo only: every excerpt and synthetic source is
              transcribed with the prototype's call and split into utterances
              -> cache/transcripts.json
  embed       ECAPA only: one embedding per utterance >= 0.4 s plus the `unstable` flag, and
              one embedding per labeled clip -> cache/embeddings.npz, cache/embeddings.json
  both        both models resident: the five excerpts transcribed and embedded end to end

Every stage writes stage-<name>.json with times and memory.

Usage (Git Bash, repository root, CLIPPER_MODELS set):
  .local/live-s3/models/engine/python/python.exe -I research/s4-voices/prepare.py <stage> \
      .local/fixtures/s1 .local/evidence/s4-20261119/measure
"""

import argparse
import json
import sys
import time
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parents[1] / "src" / "inference"))

from voices_lib import (SAMPLE_RATE, Encoder, GpuMemorySampler, mib, read_audio,  # noqa: E402
                        transcribe, write_json)

EXCERPTS = ["futurama-s01e01", "rickmorty-s01e01", "neenoh-stream", "squireboy-battlecries", "tarkov-scav"]
SYNTHETIC_SETS = {"synthetic": ("synthetic", ""), "synthetic-leveled": ("synthetic-leveled", "__leveled")}


def sources(fixtures, out):
    """(name, kind, path) for the five excerpts and the synthetic files of each set present
    (the leveled set's names end in __leveled)."""
    items = [(name, "excerpt", fixtures / "excerpts" / f"{name}.wav") for name in EXCERPTS]
    for folder, (kind, suffix) in SYNTHETIC_SETS.items():
        if (out / folder / "truth.json").exists():
            truth = json.loads((out / folder / "truth.json").read_text(encoding="utf-8"))
            items += [(name + suffix, kind, out / folder / entry["file"]) for name, entry in truth["files"].items()]
    return items


def gpu_state(torch, sampler):
    free, total = torch.cuda.mem_get_info()
    return {"process_dedicated_mib": mib(sampler.read()), "device_used_mib": mib(total - free),
            "torch_allocated_mib": mib(torch.cuda.memory_allocated()),
            "torch_reserved_mib": mib(torch.cuda.memory_reserved())}


def start_gpu():
    sampler = GpuMemorySampler(0.05)
    import torch

    torch.backends.cudnn.benchmark = False
    torch.cuda.init()
    torch.zeros(1, device="cuda")
    torch.cuda.synchronize()
    time.sleep(0.5)
    sampler.start()
    properties = torch.cuda.get_device_properties(0)
    header = {"device": properties.name, "gpu_memory_mib": mib(properties.total_memory), "torch": torch.__version__,
              "context_only": gpu_state(torch, sampler)}
    return torch, sampler, header


def stage_transcribe(args, fixtures, out):
    import clipper_inference

    torch, sampler, result = start_gpu()
    started = time.perf_counter()
    model, runner = clipper_inference.load_transcription()
    result["load_seconds"] = round(time.perf_counter() - started, 2)
    result["after_load"] = gpu_state(torch, sampler)
    warm = read_audio(fixtures / "excerpts" / f"{EXCERPTS[0]}.wav")[:30 * SAMPLE_RATE]
    at = time.perf_counter()
    transcribe(runner, warm)
    result["warmup_30s_seconds"] = round(time.perf_counter() - at, 2)
    files, transcripts = {}, {}
    for name, kind, path in sources(fixtures, out):
        audio = read_audio(path)
        at = time.perf_counter()
        kept, dropped, info = transcribe(runner, audio)
        seconds = time.perf_counter() - at
        files[name] = {"kind": kind, "audio_seconds": round(len(audio) / SAMPLE_RATE, 2),
                       "seconds": round(seconds, 3),
                       "seconds_per_audio_minute": round(seconds / (len(audio) / SAMPLE_RATE / 60), 3),
                       "utterances": len(kept), "dropped_outside_0.12_10s": dropped,
                       "peak_process_dedicated_mib": mib(sampler.peak(at)), **info}
        transcripts[name] = {"kind": kind, "audio_seconds": files[name]["audio_seconds"], **info, "utterances": kept}
        print(f"transcribe {name}: {seconds:.2f} s, {len(kept)} utterances, {info['language']}", flush=True)
    result["files"] = files
    result["stage_peak_process_dedicated_mib"] = mib(sampler.peak(started))
    result["end"] = gpu_state(torch, sampler)
    sampler.stop()
    write_json(out / "cache" / "transcripts.json", transcripts)
    write_json(out / "stage-transcribe.json", result)
    del runner, model


def stage_embed(args, fixtures, out):
    import numpy as np

    import clipper_inference

    transcripts = json.loads((out / "cache" / "transcripts.json").read_text(encoding="utf-8"))
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    torch, sampler, result = start_gpu()
    torch.cuda.reset_peak_memory_stats()
    started = time.perf_counter()
    encoder = Encoder(clipper_inference.load_voices())
    result["load_seconds"] = round(time.perf_counter() - started, 2)
    result["after_load"] = gpu_state(torch, sampler)
    at = time.perf_counter()
    encoder.encode(clipper_inference.test_audio())
    torch.cuda.synchronize()
    result["warmup_seconds"] = round(time.perf_counter() - at, 2)
    files, arrays, flags = {}, {}, {}
    for name, kind, path in sources(fixtures, out):
        audio = read_audio(path)
        utterances = transcripts[name]["utterances"]
        at = time.perf_counter()
        vectors = np.zeros((len(utterances), 192), dtype="float32")
        has, unstable = [], []
        for index, utterance in enumerate(utterances):
            embedding, flag = encoder.embed_utterance(audio, utterance["start"], utterance["end"])
            has.append(embedding is not None)
            unstable.append(flag)
            if embedding is not None:
                vectors[index] = embedding
        torch.cuda.synchronize()
        seconds = time.perf_counter() - at
        arrays[name] = vectors
        flags[name] = {"has_embedding": has, "unstable": unstable}
        files[name] = {"kind": kind, "audio_seconds": round(len(audio) / SAMPLE_RATE, 2), "seconds": round(seconds, 3),
                       "seconds_per_audio_minute": round(seconds / (len(audio) / SAMPLE_RATE / 60), 3),
                       "utterances": len(utterances), "embedded": int(sum(has)), "unstable": int(sum(unstable)),
                       "encoder_calls": int(sum(has)) + 2 * sum(1 for u, h in zip(utterances, has)
                                                                if h and (u["end"] - u["start"]) * SAMPLE_RATE > 56000)}
        print(f"embed {name}: {seconds:.2f} s, {sum(has)} embedded, {sum(unstable)} unstable", flush=True)
    clip_ids, clip_vectors, clip_seconds = [], [], []
    at = time.perf_counter()
    for clip in manifest["clips"]:
        samples = read_audio(fixtures / clip["file"])
        embedding = encoder.encode(samples)
        clip_ids.append(clip["id"])
        clip_seconds.append(round(len(samples) / SAMPLE_RATE, 3))
        clip_vectors.append(embedding if embedding is not None else np.full(192, np.nan, dtype="float32"))
    torch.cuda.synchronize()
    result["clips"] = {"count": len(clip_ids), "embedded": int(sum(not np.isnan(v[0]) for v in clip_vectors)),
                       "seconds_including_reads": round(time.perf_counter() - at, 2)}
    arrays["clips"] = np.stack(clip_vectors)
    result["files"] = files
    result["torch_max_allocated_mib"] = mib(torch.cuda.max_memory_allocated())
    result["torch_max_reserved_mib"] = mib(torch.cuda.max_memory_reserved())
    result["stage_peak_process_dedicated_mib"] = mib(sampler.peak(started))
    result["end"] = gpu_state(torch, sampler)
    sampler.stop()
    np.savez_compressed(out / "cache" / "embeddings.npz", **{key.replace("-", "_"): value for key, value in arrays.items()})
    write_json(out / "cache" / "embeddings.json", {"utterances": flags, "clip_ids": clip_ids, "clip_seconds": clip_seconds})
    write_json(out / "stage-embed.json", result)


def stage_both(args, fixtures, out):
    import clipper_inference

    torch, sampler, result = start_gpu()
    torch.cuda.reset_peak_memory_stats()
    started = time.perf_counter()
    model, runner = clipper_inference.load_transcription()
    encoder = Encoder(clipper_inference.load_voices())
    result["load_seconds"] = round(time.perf_counter() - started, 2)
    result["after_load"] = gpu_state(torch, sampler)
    warm = read_audio(fixtures / "excerpts" / f"{EXCERPTS[0]}.wav")[:30 * SAMPLE_RATE]
    transcribe(runner, warm)
    encoder.encode(warm[:3 * SAMPLE_RATE])
    files = {}
    for name in EXCERPTS:
        audio = read_audio(fixtures / "excerpts" / f"{name}.wav")
        at = time.perf_counter()
        kept, _, _ = transcribe(runner, audio)
        middle = time.perf_counter()
        embedded = sum(encoder.embed_utterance(audio, u["start"], u["end"])[0] is not None for u in kept)
        torch.cuda.synchronize()
        end = time.perf_counter()
        files[name] = {"transcribe_seconds": round(middle - at, 3), "embed_seconds": round(end - middle, 3),
                       "utterances": len(kept), "embedded": int(embedded),
                       "peak_process_dedicated_mib": mib(sampler.peak(at))}
        print(f"both {name}: {middle - at:.2f} s + {end - middle:.2f} s", flush=True)
    result["files"] = files
    result["torch_max_allocated_mib"] = mib(torch.cuda.max_memory_allocated())
    result["torch_max_reserved_mib"] = mib(torch.cuda.max_memory_reserved())
    result["stage_peak_process_dedicated_mib"] = mib(sampler.peak(started))
    result["end"] = gpu_state(torch, sampler)
    sampler.stop()
    write_json(out / "stage-both.json", result)
    del runner, model, encoder


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("stage", choices=["transcribe", "embed", "both"])
    parser.add_argument("fixtures")
    parser.add_argument("out")
    args = parser.parse_args()
    fixtures, out = Path(args.fixtures), Path(args.out)
    {"transcribe": stage_transcribe, "embed": stage_embed, "both": stage_both}[args.stage](
        args, fixtures, out)


if __name__ == "__main__":
    main()
