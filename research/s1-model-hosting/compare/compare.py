"""Compare the S1 runs against option B (the prototype reference) and my labels.

Usage (option B's venv): python compare.py <fixtures root> <runs dir> <reference run> <out.json>

Reads every run folder written by S1Bench (result.json + outputs) and computes:
- transcription: WER/CER of each run's long-form transcripts against the reference, word
  timing differences on matched words, language agreement, and CER of isolated clips
  against the text I kept in the prototype's file names;
- voices: cosine between each run's and the reference's embeddings, equal error rate
  over same/different character pairs, and leave-one-out nearest-centroid accuracy;
- special sounds: AST score differences and top-label agreement, laughter frame
  probability differences and decision flips at the prototype's 0.80 threshold;
- LLM: category accuracy against my labels and agreement between runtimes;
- time and GPU memory per phase.
"""

import json
import re
import sys
import unicodedata
import zlib
from pathlib import Path

import numpy as np

SPEECH_EXCLUDED = {"Squire_boy"}  # battle cries without text in the file names


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8"))


def f32(path, shape):
    return np.fromfile(str(path) + ".f32", dtype="<f4").reshape(shape)


def normalize(text):
    text = unicodedata.normalize("NFKC", text).lower().replace("ё", "е").replace("й", "и")
    text = re.sub(r"[^\w\s']|_", " ", text)
    return re.sub(r"\s+", " ", text).strip()


def edits(a, b):
    """Levenshtein distance and the matched index pairs (equal tokens) of an alignment."""
    n, m = len(a), len(b)
    d = np.zeros((n + 1, m + 1), dtype=np.int32)
    d[:, 0], d[0, :] = np.arange(n + 1), np.arange(m + 1)
    for i in range(1, n + 1):
        for j in range(1, m + 1):
            d[i, j] = min(d[i - 1, j] + 1, d[i, j - 1] + 1, d[i - 1, j - 1] + (a[i - 1] != b[j - 1]))
    pairs, i, j = [], n, m
    while i > 0 and j > 0:
        if a[i - 1] == b[j - 1] and d[i, j] == d[i - 1, j - 1]:
            pairs.append((i - 1, j - 1))
            i, j = i - 1, j - 1
        elif d[i, j] == d[i - 1, j - 1] + 1:
            i, j = i - 1, j - 1
        elif d[i, j] == d[i - 1, j] + 1:
            i -= 1
        else:
            j -= 1
    return int(d[n, m]), pairs[::-1]


def rate(hypothesis, reference, unit):
    h = hypothesis.split() if unit == "word" else list(hypothesis.replace(" ", ""))
    r = reference.split() if unit == "word" else list(reference.replace(" ", ""))
    return edits(h, r)[0] / max(len(r), 1)


def suspicious(segment):
    """A likely hallucination: highly repetitive text (gzip compression ratio > 2.4, the
    threshold faster-whisper uses) or a single word longer than 10 s."""
    text = segment["text"].strip()
    raw = text.encode("utf-8")
    ratio = len(raw) / max(len(zlib.compress(raw)), 1) if raw else 0
    long_word = any(w["end"] - w["start"] > 10 for w in segment.get("words", []))
    return ratio > 2.4 or long_word


def transcript_words(data, guarded=False):
    words = []
    for segment in data["segments"]:
        if guarded and suspicious(segment):
            continue
        for w in segment.get("words", []):
            token = normalize(w["word"])
            if token:
                words.append((token, w["start"], w["end"], w.get("dtw")))
    return words


def text_of(data, guarded=False):
    return normalize(" ".join(s["text"] for s in data["segments"]
                              if not (guarded and suspicious(s))))


def asr(run, ref, fixtures):
    out = {"excerpts": {}, "clips": {}}
    starts, ends, dtws = [], [], []
    for e in fixtures["excerpts"]:
        a = load(run / f"asr-{e['id']}.json")
        b = load(ref / f"asr-{e['id']}.json")
        ta, tb = text_of(a), text_of(b)
        wa, wb = transcript_words(a, True), transcript_words(b, True)
        _, pairs = edits([w[0] for w in wa], [w[0] for w in wb])
        for i, j in pairs:
            starts.append(abs(wa[i][1] - wb[j][1]))
            ends.append(abs(wa[i][2] - wb[j][2]))
            if wa[i][3] is not None:
                dtws.append(abs(wa[i][3] - wb[j][1]))
        flagged = [s for s in a["segments"] if suspicious(s)]
        out["excerpts"][e["id"]] = {
            "wer_vs_reference": round(rate(ta, tb, "word"), 4),
            "cer_vs_reference": round(rate(ta, tb, "char"), 4),
            "wer_vs_reference_guarded": round(rate(text_of(a, True), text_of(b, True), "word"), 4),
            "suspicious_segments": [{"start": s["start"], "end": s["end"], "text": s["text"][:40]}
                                    for s in flagged],
            "reference_suspicious_segments": sum(suspicious(s) for s in b["segments"]),
            "language": a.get("language"), "reference_language": b.get("language"),
            "words": len(transcript_words(a)), "reference_words": len(transcript_words(b)),
        }
    pct = lambda v, q: round(float(np.percentile(v, q)), 3) if v else None
    out["word_start_abs_diff_s"] = {"median": pct(starts, 50), "p90": pct(starts, 90)}
    out["word_end_abs_diff_s"] = {"median": pct(ends, 50), "p90": pct(ends, 90)}
    out["word_dtw_start_abs_diff_s"] = {"median": pct(dtws, 50), "p90": pct(dtws, 90)}
    clips_a, clips_b = load(run / "asr-clips.json"), load(ref / "asr-clips.json")
    by_group = {}
    for c in fixtures["clips"]:
        if c["character"] in SPEECH_EXCLUDED or not c["text"] or c["id"] not in clips_a:
            continue  # runs without isolated clips (DTW, CPU) skip this part
        label = normalize(c["text"])
        hyp = normalize(clips_a[c["id"]]["text"])
        group = c.get("language") or ("ru" if c["character"] == "Scav_3" else "en")
        entry = by_group.setdefault(group, {"edits": 0, "chars": 0, "per_clip": [],
                                            "ref_edits": 0, "ref_chars": 0})
        distance = edits(list(hyp.replace(" ", "")), list(label.replace(" ", "")))[0]
        entry["edits"] += distance
        entry["chars"] += len(label.replace(" ", ""))
        entry["per_clip"].append(distance / max(len(label.replace(" ", "")), 1))
        ref_text = normalize(clips_b[c["id"]]["text"])
        entry["ref_edits"] += edits(list(hyp.replace(" ", "")), list(ref_text.replace(" ", "")))[0]
        entry["ref_chars"] += len(ref_text.replace(" ", ""))
    for group, entry in by_group.items():
        # Character-weighted (micro) error and the median: short labels must not dominate.
        out["clips"][group] = {
            "cer_vs_label_micro": round(entry["edits"] / max(entry["chars"], 1), 4),
            "cer_vs_label_median": round(float(np.median(entry["per_clip"])), 4),
            "cer_vs_reference_micro": round(entry["ref_edits"] / max(entry["ref_chars"], 1), 4),
            "count": len(entry["per_clip"]),
        }
    return out


def eer(scores, same):
    order = np.argsort(-scores)
    same = same[order]
    positives, negatives = same.sum(), (~same).sum()
    tpr = np.cumsum(same) / positives
    fpr = np.cumsum(~same) / negatives
    fnr = 1 - tpr
    k = int(np.argmin(np.abs(fnr - fpr)))
    return float((fnr[k] + fpr[k]) / 2)


def speaker(run, ref, fixtures):
    count = len(fixtures["clips"])
    ea, eb = f32(run / "embed", (count, 192)), f32(ref / "embed", (count, 192))
    valid = ~np.isnan(ea).any(1) & ~np.isnan(eb).any(1)
    cosine = (ea[valid] * eb[valid]).sum(1)
    chars = np.array([c["character"] for c in fixtures["clips"]])

    def quality(e):
        e, ch = e[valid], chars[valid]
        sims = e @ e.T
        iu = np.triu_indices(len(e), 1)
        same = ch[iu[0]] == ch[iu[1]]
        correct = 0
        for i in range(len(e)):
            mask = np.ones(len(e), bool)
            mask[i] = False
            centroids = {c: e[mask & (ch == c)].mean(0) for c in set(ch)}
            best = max(centroids, key=lambda c: float(e[i] @ centroids[c] / np.linalg.norm(centroids[c])))
            correct += best == ch[i]
        return {"eer": round(eer(sims[iu], same), 4), "centroid_accuracy": round(correct / len(e), 4)}

    return {"valid_clips": int(valid.sum()), "cosine_vs_reference_min": round(float(cosine.min()), 6),
            "cosine_vs_reference_mean": round(float(cosine.mean()), 6), **quality(ea),
            "reference": quality(eb)}


def events(run, ref, result, labels):
    shape = result["phases"]["events"]["shape"]
    a, b = f32(run / "events", shape), f32(ref / "events", shape)
    groups = {
        "laughter": ["Laughter", "Giggle", "Snicker", "Belly laugh", "Chuckle, chortle"],
        "screaming": ["Screaming", "Shout", "Yell", "Battle cry"],
        "crying": ["Crying, sobbing", "Whimper", "Baby cry, infant cry"],
        "sigh_effort": ["Sigh", "Grunt", "Groan", "Gasp", "Pant", "Breathing"],
    }
    group_diff = {}
    for name, names in groups.items():
        idx = [labels.index(n) for n in names if n in labels]
        group_diff[name] = round(float(np.abs(a[:, idx].max(1) - b[:, idx].max(1)).max()), 6)
    return {"items": shape[0], "max_abs_diff": round(float(np.abs(a - b).max()), 6),
            "mean_abs_diff": round(float(np.abs(a - b).mean()), 8),
            "top1_agreement": round(float((a.argmax(1) == b.argmax(1)).mean()), 4),
            "group_max_abs_diff": group_diff}


def laughter(run, ref, fixtures):
    out, flips, total, diffs = {}, 0, 0, []
    for e in fixtures["excerpts"]:
        pa = np.fromfile(str(run / f"laughter-{e['id']}") + ".f32", dtype="<f4")
        pb = np.fromfile(str(ref / f"laughter-{e['id']}") + ".f32", dtype="<f4")
        n = min(len(pa), len(pb))
        diffs.append(float(np.abs(pa[:n] - pb[:n]).max()))
        flips += int(((pa[:n] >= 0.8) != (pb[:n] >= 0.8)).sum())
        total += n
        out[e["id"]] = {"frames": [len(pa), len(pb)]}
    return {"max_abs_diff": round(max(diffs), 6), "decision_flips_at_0_80": flips, "frames": total,
            "per_excerpt": out}


def timing(result, fixtures):
    phases = result.get("phases", {})
    audio = sum(e["seconds"] for e in fixtures["excerpts"])
    out = {"total_seconds": round(result.get("total_seconds", 0), 1)}
    if "startup_seconds" in result:
        out["process_startup_seconds"] = round(result["startup_seconds"], 2)
    for name, phase in phases.items():
        entry = {"load_seconds": round(phase.get("load_seconds", 0), 2)}
        if "excerpts" in phase:
            seconds = [x["seconds"] for x in phase["excerpts"]]
            entry["excerpts_seconds"] = round(sum(seconds), 2)
            entry["first_excerpt_seconds"] = round(seconds[0], 2)
            # Steady state: excerpts 2-5, without the first run's warm-up.
            entry["steady_excerpts_seconds"] = round(sum(seconds[1:]), 2)
            if name == "asr":
                entry["real_time_factor"] = round(sum(seconds) / audio, 4)
                steady_audio = sum(e["seconds"] for e in fixtures["excerpts"][1:])
                entry["steady_real_time_factor"] = round(sum(seconds[1:]) / steady_audio, 4)
        for key in ("clips_seconds", "seconds"):
            if key in phase:
                entry[key] = round(phase[key], 2)
        gpu = result.get("gpu", {}).get(name)
        if gpu:
            entry["gpu_dedicated_peak_gib"] = round(gpu["dedicated_bytes"] / 2**30, 2)
            entry["gpu_shared_peak_gib"] = round(gpu["shared_bytes"] / 2**30, 2)
            if gpu.get("by_adapter_bytes"):
                entry["gpu_by_adapter_gib"] = {k: round(v / 2**30, 2)
                                               for k, v in gpu["by_adapter_bytes"].items()}
        out[name] = entry
    end = result.get("gpu", {}).get("end")
    if end:  # memory the process still holds after unloading: context and runtime residue
        out["gpu_end_residue_gib"] = round(end["dedicated_bytes"] / 2**30, 2)
    if "phases" in result and "asr" in result["phases"]:
        asr_phase = result["phases"]["asr"]
        out["asr_config"] = {k: asr_phase.get(k) for k in ("loaded_library", "gpu_device", "fixed_language",
                                                           "clip_vad", "vad_model", "dtw")}
    return out


def llm(run, fixtures, result):
    answers = load(run / "llm-answers.json")
    labels = {c["id"]: c["category"] for c in fixtures["clips"]}
    parsed, correct = {}, 0
    for clip, text in answers.items():
        match = re.search(r'"category"\s*:\s*"([a-z]+)"', text or "")
        parsed[clip] = match[1] if match else None
        correct += parsed[clip] == labels[clip]
    times = result.get("item_seconds", [])
    gpu = result.get("gpu", {})
    # Dedicated plus shared: an integrated GPU (UMA) has almost no dedicated memory.
    peak = max((v["dedicated_bytes"] + v["shared_bytes"] for v in gpu.values()), default=0)
    return {"parsed": parsed, "accuracy_vs_label": round(correct / max(len(answers), 1), 4),
            "unparsed": sum(v is None for v in parsed.values()),
            "llama_device": result.get("config", {}).get("llama-device") or None,
            "load_seconds": round(result.get("load_seconds", 0), 2),
            "first_item_seconds": round(float(times[0]), 3) if times else None,
            "median_item_seconds": round(float(np.median(times)), 4) if times else None,
            "classify_seconds": round(result.get("classify_seconds", 0), 2),
            "gpu_memory_peak_gib": round(peak / 2**30, 2),
            "prompt_tokens_per_second": result.get("prompt_tokens_per_second"),
            "generated_tokens_per_second": result.get("generated_tokens_per_second")}


def main(fixtures_root, runs_dir, reference, out_path):
    fixtures = load(Path(fixtures_root) / "manifest.json")
    runs_dir = Path(runs_dir)
    ref = runs_dir / reference
    ast_config = load(Path(fixtures_root).parents[1] / "models" / "s1" / "events-ast" / "config.json")
    labels = [ast_config["id2label"][str(i)] for i in range(len(ast_config["id2label"]))]
    report = {"reference": reference, "runs": {}, "llm": {}}
    for run in sorted(p for p in runs_dir.iterdir() if (p / "result.json").exists()):
        result = load(run / "result.json")
        if not result.get("ok"):
            report["runs"][run.name] = {"ok": False, "error": result.get("error", "")[:400]}
            continue
        if result["command"] == "llm":
            report["llm"][run.name] = llm(run, fixtures, result)
            continue
        entry = {"timing": timing(result, fixtures)}
        if run != ref:
            if "asr" in result["phases"]:
                entry["asr"] = asr(run, ref, fixtures)
            if "speaker" in result["phases"]:
                entry["speaker"] = speaker(run, ref, fixtures)
                entry["events"] = events(run, ref, result, labels)
                entry["laughter"] = laughter(run, ref, fixtures)
        else:
            entry["asr_clips_vs_label"] = asr(run, ref, fixtures)["clips"]
            entry["speaker"] = speaker(run, ref, fixtures)["reference"]
        report["runs"][run.name] = entry
    runs = list(report["llm"])
    for r in runs:  # pairwise agreement between LLM runtimes
        mine = report["llm"][r]["parsed"]
        report["llm"][r]["agreement"] = {
            o: round(float(np.mean([mine[k] == report["llm"][o]["parsed"][k] for k in mine])), 4)
            for o in runs if o != r}
        report["llm"][r]["lines"] = len(mine)
    for r in report["llm"].values():
        r.pop("parsed")
    Path(out_path).write_text(json.dumps(report, indent=1, ensure_ascii=False), encoding="utf-8")
    print(json.dumps(report, indent=1, ensure_ascii=False))


if __name__ == "__main__":
    main(*sys.argv[1:5])
