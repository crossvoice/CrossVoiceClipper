"""S4 voices measurement, CPU part: single-voice detection, matcher and sample selection.

Reads what prepare.py left in <out> (stage-*.json, cache/) and the synthetic truth, and writes
<out>/results.json. Prints the tables the report is written from.

Usage (Git Bash, repository root):
  .local/live-s3/models/engine/python/python.exe -I research/s4-voices/analyze.py \
      .local/fixtures/s1 .local/evidence/s4-20261119/measure
"""

import argparse
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import numpy as np  # noqa: E402

from prepare import SYNTHETIC_SETS  # noqa: E402
from voices_lib import calibration_samples, group_shares, groups, write_json  # noqa: E402

SEED = 20261119
THRESHOLDS = [0.40, 0.48, 0.55]               # the brief's grouping thresholds (prototype: 0.48)
SWEEP = [0.60, 0.65, 0.70, 0.75, 0.80, 0.85]  # looser thresholds explored for the single-voice rule
RULE_THRESHOLDS = [0.48, 0.70, 0.75, 0.80]
RULE_SHARES = [0.70, 0.75, 0.80, 0.85, 0.90]
STEPS = [(0.50, 0.05), (0.58, 0.08), (0.65, 0.10), (0.72, 0.13), (0.80, 0.16)]
DEFAULT = (0.65, 0.10)
# Candidate ladder after the first analysis: the same margins, minimums moved to where ECAPA
# cosines of short utterances fall (genuine median 0.28-0.50, other characters' p90 0.21-0.27).
PROPOSED_STEPS = [(0.25, 0.05), (0.30, 0.08), (0.35, 0.10), (0.40, 0.13), (0.45, 0.16)]
KS = [1, 2, 3, 5, 8]
REPETITIONS = 50
METHODS = ["centroid", "top2", "max"]
# Constraint levels for the grid search: (maximum wrong-character rate, maximum open-set false accepts).
LEVELS = [(0.02, 0.10), (0.01, 0.05), (0.005, 0.02), (0.002, 0.01), (0.001, 0.005)]
GRID_MIN = np.round(np.arange(0.00, 0.905, 0.01), 2)
GRID_MARGIN = np.round(np.arange(0.00, 0.305, 0.01), 2)
EXPECTED = {"neenoh-stream": "Neenoh", "squireboy-battlecries": "Squire_boy", "tarkov-scav": "Scav_3",
            "futurama-s01e01": None, "rickmorty-s01e01": None}


# ------------------------------------------------------------------ inputs
def load(out, fixtures):
    transcripts = json.loads((out / "cache" / "transcripts.json").read_text(encoding="utf-8"))
    flags = json.loads((out / "cache" / "embeddings.json").read_text(encoding="utf-8"))
    arrays = np.load(out / "cache" / "embeddings.npz")
    truth = {}
    for folder, (_, suffix) in SYNTHETIC_SETS.items():
        if (out / folder / "truth.json").exists():
            for name, entry in json.loads((out / folder / "truth.json").read_text(encoding="utf-8"))["files"].items():
                truth[name + suffix] = entry
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    stages = {name: json.loads((out / f"stage-{name}.json").read_text(encoding="utf-8"))
              for name in ("transcribe", "embed", "both")}
    files = {}
    for name, entry in transcripts.items():
        vectors = arrays[name.replace("-", "_")]
        segments = []
        for index, utterance in enumerate(entry["utterances"]):
            has = flags["utterances"][name]["has_embedding"][index]
            segments.append({"start": utterance["start"], "end": utterance["end"], "text": utterance["text"],
                             "embedding": vectors[index].astype("float64") if has else None,
                             "unstable": flags["utterances"][name]["unstable"][index], "cluster": None})
        files[name] = {"kind": entry["kind"], "segments": segments, "truth": truth.get(name)}
    character = {clip["id"]: clip["character"] for clip in manifest["clips"]}
    clip_vectors = arrays["clips"]
    clips = [{"id": clip_id, "character": character[clip_id], "vector": clip_vectors[i].astype("float64"),
              "seconds": flags["clip_seconds"][i]}
             for i, clip_id in enumerate(flags["clip_ids"]) if not np.isnan(clip_vectors[i][0])]
    return files, clips, stages


def truth_of(segment, spans):
    """Character with the largest overlap and the purity of that overlap (None: no clip)."""
    overlap = {}
    for span in spans:
        value = min(segment["end"], span["end"]) - max(segment["start"], span["start"])
        if value > 0:
            overlap[span["character"]] = overlap.get(span["character"], 0.0) + value
    if not overlap:
        return None, 0.0
    best = max(overlap, key=overlap.get)
    return best, overlap[best] / sum(overlap.values())


# ------------------------------------------------------------------ A
def preparation(stages, files):
    t, e, b = stages["transcribe"], stages["embed"], stages["both"]
    summary = {}
    for kind in sorted({f["kind"] for f in t["files"].values()}):
        names = [n for n, f in t["files"].items() if f["kind"] == kind]
        minutes = sum(t["files"][n]["audio_seconds"] for n in names) / 60
        transcription = sum(t["files"][n]["seconds"] for n in names)
        embedding = sum(e["files"][n]["seconds"] for n in names)
        summary[kind] = {
            "files": len(names), "audio_minutes": round(minutes, 2),
            "transcription_seconds": round(transcription, 3),
            "transcription_seconds_per_audio_minute": round(transcription / minutes, 3),
            "embedding_seconds": round(embedding, 3),
            "embedding_seconds_per_audio_minute": round(embedding / minutes, 3),
            "utterances": sum(t["files"][n]["utterances"] for n in names),
            "embedded": sum(e["files"][n]["embedded"] for n in names),
            "unstable": sum(e["files"][n]["unstable"] for n in names),
            "per_file": {n: {"utterances": t["files"][n]["utterances"], "embedded": e["files"][n]["embedded"],
                             "unstable": e["files"][n]["unstable"], "language": t["files"][n]["language"],
                             "transcription_s": t["files"][n]["seconds"], "embedding_s": e["files"][n]["seconds"]}
                         for n in names},
        }
    summary["both_models_excerpts"] = {
        "transcription_seconds_per_audio_minute": round(sum(f["transcribe_seconds"] for f in b["files"].values()) / 15, 3),
        "embedding_seconds_per_audio_minute": round(sum(f["embed_seconds"] for f in b["files"].values()) / 15, 3),
    }
    summary["memory_mib"] = {
        "device": t["device"], "card_total": t["gpu_memory_mib"],
        "cuda_context_with_torch": t["context_only"]["process_dedicated_mib"],
        "transcription": {"after_load": t["after_load"]["process_dedicated_mib"],
                          "peak": t["stage_peak_process_dedicated_mib"], "load_seconds": t["load_seconds"]},
        "voices": {"after_load": e["after_load"]["process_dedicated_mib"], "peak": e["stage_peak_process_dedicated_mib"],
                   "torch_max_allocated": e["torch_max_allocated_mib"], "torch_max_reserved": e["torch_max_reserved_mib"],
                   "load_seconds": e["load_seconds"]},
        "both": {"after_load": b["after_load"]["process_dedicated_mib"], "peak": b["stage_peak_process_dedicated_mib"],
                 "torch_max_allocated": b["torch_max_allocated_mib"], "load_seconds": b["load_seconds"]},
        "measure": "process dedicated GPU memory (Windows PDH «GPU Process Memory», 50 ms sampling), CUDA context included",
    }
    summary["warmup"] = {"transcription_first_30s_seconds": t["warmup_30s_seconds"],
                         "voices_first_call_seconds": e["warmup_seconds"]}
    summary["synthetic_transcription_coverage"] = coverage(files)
    return summary


def coverage(files):
    """Per synthetic file and character: clips that no kept utterance overlaps."""
    result = {}
    for name, entry in files.items():
        if not entry["truth"]:
            continue
        missed = {}
        for span in entry["truth"]["spans"]:
            hit = any(min(s["end"], span["end"]) - max(s["start"], span["start"]) > 0 for s in entry["segments"])
            cell = missed.setdefault(span["character"], [0, 0])
            cell[1] += 1
            cell[0] += 0 if hit else 1
        result[name] = {character: f"{m}/{n} missed" for character, (m, n) in missed.items()}
    return result


# ------------------------------------------------------------------ B
def single_voice(files):
    result = {}
    for name, entry in files.items():
        segments = [s for s in entry["segments"] if s["embedding"] is not None]
        durations = np.array([s["end"] - s["start"] for s in segments])
        matrix = np.stack([s["embedding"] for s in segments])
        truths = [truth_of(s, entry["truth"]["spans"]) for s in segments] if entry["truth"] else None
        row = {"kind": entry["kind"], "embedded": len(segments), "speech_seconds": round(float(durations.sum()), 1)}
        if truths:
            row["truth_shares"] = entry["truth"]["actual_shares"]
            row["mixed_or_unmatched_utterances"] = sum(1 for c, p in truths if c is None or p < 0.8)
        for threshold in THRESHOLDS + SWEEP:
            labels = groups(matrix, threshold)
            shares = group_shares(durations, labels)
            cell = {"groups": len(shares), "largest_share": round(shares[0][1], 3),
                    "second_share": round(shares[1][1], 3) if len(shares) > 1 else 0.0,
                    "groups_over_5pct": sum(1 for _, v in shares if v >= 0.05)}
            if truths and threshold in (0.48, 0.75):
                composition, pure, total = [], 0.0, 0.0
                for label, share in shares:
                    if share < 0.05:
                        continue
                    speech = {}
                    for (c, _), lab, d in zip(truths, labels, durations):
                        if lab == label:
                            speech[c or "none"] = speech.get(c or "none", 0.0) + d
                    pure, total = pure + max(speech.values()), total + sum(speech.values())
                    composition.append({"share": round(share, 3), "characters": {
                        k: round(v / sum(speech.values()), 2) for k, v in sorted(speech.items(), key=lambda x: -x[1])}})
                cell["groups_over_5pct_composition"] = composition
                cell["groups_over_5pct_purity"] = round(pure / total, 3)
            row[f"t{threshold:.2f}"] = cell
        result[name] = row
    return result


def rules(result):
    """«Single voice when the largest group at distance t holds >= X of the speech»."""
    table = {}
    singles = [n for n, r in result.items() if r.get("truth_shares") and len(r["truth_shares"]) == 1]
    multis = [n for n, r in result.items() if r.get("truth_shares") and len(r["truth_shares"]) > 1]
    excerpts = [n for n, r in result.items() if r["kind"] == "excerpt"]
    for t in RULE_THRESHOLDS:
        for x in RULE_SHARES:
            says = {n: result[n][f"t{t:.2f}"]["largest_share"] >= x for n in result}
            table[f"t{t:.2f}_x{x:.2f}"] = {
                "synthetic_single_called_single": f"{sum(says[n] for n in singles)}/{len(singles)}",
                "synthetic_multi_called_single": f"{sum(says[n] for n in multis)}/{len(multis)}",
                "excerpts_called_single": [n for n in excerpts if says[n]],
                "lowest_single_share": min(result[n][f"t{t:.2f}"]["largest_share"] for n in singles),
                "highest_multi_share": max(result[n][f"t{t:.2f}"]["largest_share"] for n in multis),
            }
    return table


# ------------------------------------------------------------------ C
def scores(probes, refs_by_char, method):
    """(n_probes, n_chars) scores. refs_by_char: list of (k, 192) normalized arrays."""
    columns = []
    for refs in refs_by_char:
        if method == "centroid":
            center = refs.mean(axis=0)
            columns.append(probes @ (center / np.linalg.norm(center)))
        else:
            sims = probes @ refs.T
            if method == "max" or len(refs) == 1:
                columns.append(sims.max(axis=1))
            else:
                columns.append(np.sort(sims, axis=1)[:, -2:].mean(axis=1))
    return np.stack(columns, axis=1)


def top_two(matrix):
    order = np.argsort(-matrix, axis=1)
    rows = np.arange(len(matrix))
    return order[:, 0], matrix[rows, order[:, 0]], matrix[rows, order[:, 1]]


def simulate(clips, characters, rng):
    """Closed set (every character referenced) and open set (one character left out)."""
    vectors = {c: np.stack([x["vector"] for x in clips if x["character"] == c]) for c in characters}
    seconds = {c: np.array([x["seconds"] for x in clips if x["character"] == c]) for c in characters}
    closed = {m: {k: {"best": [], "s1": [], "s2": [], "truth": [], "genuine": [], "seconds": []} for k in KS} for m in METHODS}
    opened = {m: {k: {"s1": [], "s2": []} for k in KS} for m in METHODS}
    for k in KS:
        for _ in range(REPETITIONS):
            chosen = {c: rng.choice(len(vectors[c]), size=k, replace=False) for c in characters}
            refs = [vectors[c][chosen[c]] for c in characters]
            probe_list, truth, probe_seconds = [], [], []
            for ci, c in enumerate(characters):
                mask = np.ones(len(vectors[c]), dtype=bool)
                mask[chosen[c]] = False
                probe_list.append(vectors[c][mask])
                truth += [ci] * int(mask.sum())
                probe_seconds.append(seconds[c][mask])
            probes, truth = np.concatenate(probe_list), np.array(truth)
            for method in METHODS:
                matrix = scores(probes, refs, method)
                best, s1, s2 = top_two(matrix)
                store = closed[method][k]
                for key, value in (("best", best), ("s1", s1), ("s2", s2), ("truth", truth),
                                   ("genuine", matrix[np.arange(len(truth)), truth]),
                                   ("seconds", np.concatenate(probe_seconds))):
                    store[key].append(value)
            for left in range(len(characters)):
                kept = [refs[i] for i in range(len(characters)) if i != left]
                for method in METHODS:
                    _, s1, s2 = top_two(scores(vectors[characters[left]], kept, method))
                    opened[method][k]["s1"].append(s1)
                    opened[method][k]["s2"].append(s2)
    for method in METHODS:
        for k in KS:
            closed[method][k] = {key: np.concatenate(v) for key, v in closed[method][k].items()}
            opened[method][k] = {key: np.concatenate(v) for key, v in opened[method][k].items()}
    return closed, opened


def rates(store, open_store, minimum, margin):
    accept = (store["s1"] >= minimum) & (store["s1"] - store["s2"] >= margin)
    correct = accept & (store["best"] == store["truth"])
    n = len(accept)
    open_accept = (open_store["s1"] >= minimum) & (open_store["s1"] - open_store["s2"] >= margin)
    return {"precision": round(float(correct.sum() / max(accept.sum(), 1)), 4),
            "recall": round(float(correct.sum() / n), 4),
            "wrong_character_rate": round(float((accept.sum() - correct.sum()) / n), 4),
            "unknown_rate": round(float(1 - accept.sum() / n), 4),
            "open_set_false_accept": round(float(open_accept.mean()), 4)}


def grid(store, open_store):
    """For each constraint level, the (min, margin) with the highest recall."""
    good = (store["best"] == store["truth"])[None, None, :]
    mins, margins = GRID_MIN[:, None, None], GRID_MARGIN[None, :, None]
    accept = (store["s1"][None, None, :] >= mins) & ((store["s1"] - store["s2"])[None, None, :] >= margins)
    recall = (accept & good).mean(axis=2)
    wrong = (accept & ~good).mean(axis=2)
    open_fa = ((open_store["s1"][None, None, :] >= mins)
               & ((open_store["s1"] - open_store["s2"])[None, None, :] >= margins)).mean(axis=2)
    result = {}
    for max_wrong, max_open in LEVELS:
        feasible = (wrong <= max_wrong) & (open_fa <= max_open)
        key = f"wrong<={max_wrong}_open<={max_open}"
        if not feasible.any():
            result[key] = None
            continue
        # Highest recall; ties go to the strictest point (larger min, then larger margin).
        masked = np.where(feasible, recall, -1.0)
        best = masked.max()
        i, j = max(zip(*np.nonzero(masked >= best - 1e-12)))
        result[key] = {"min": float(GRID_MIN[i]), "margin": float(GRID_MARGIN[j]),
                       "recall": round(float(recall[i, j]), 4), "wrong_character_rate": round(float(wrong[i, j]), 4),
                       "open_set_false_accept": round(float(open_fa[i, j]), 4)}
    return result


def matcher_results(clips, characters):
    closed, opened = simulate(clips, characters, np.random.default_rng(SEED))
    result = {"characters": characters, "clips": sum(1 for x in clips if x["character"] in characters),
              "repetitions": REPETITIONS, "seed": SEED, "steps": {}, "grid_best": {}, "scores": {}}
    result["proposed_steps"] = {}
    for label, ladder in (("steps", STEPS), ("proposed_steps", PROPOSED_STEPS)):
        for minimum, margin in ladder:
            result[label][f"{minimum:.2f}/{margin:.2f}"] = {
                m: {str(k): rates(closed[m][k], opened[m][k], minimum, margin) for k in KS} for m in METHODS}
    for m in METHODS:
        result["grid_best"][m] = {str(k): grid(closed[m][k], opened[m][k]) for k in KS}
        result["scores"][m] = {}
        for k in KS:
            store = closed[m][k]
            impostor = np.where(store["best"] != store["truth"], store["s1"], store["s2"])
            by_length = {}
            for label, low, high in (("<1s", 0, 1), ("1-2s", 1, 2), (">=2s", 2, 99)):
                mask = (store["seconds"] >= low) & (store["seconds"] < high)
                by_length[label] = round(float(np.median(store["genuine"][mask])), 3) if mask.any() else None
            result["scores"][m][str(k)] = {
                "genuine_p10_p50_p90": [round(float(np.percentile(store["genuine"], q)), 3) for q in (10, 50, 90)],
                "best_other_character_p50_p90_p99": [round(float(np.percentile(impostor, q)), 3) for q in (50, 90, 99)],
                "open_set_best_p50_p90_p99": [round(float(np.percentile(opened[m][k]["s1"], q)), 3) for q in (50, 90, 99)],
                "genuine_median_by_probe_length": by_length,
            }
    return result


def excerpt_matching(files, clips, characters):
    """Real excerpt utterances against references drawn from the labeled clips (k = 3 or 5,
    REPETITIONS draws, or every clip). Futurama and Rick and Morty hold none of the six
    characters, so anything accepted there is a false accept on real, unseen voices. For the
    single-character excerpts «as expected» is only indicative: their truth is not labeled and
    the clips may come from the same recordings."""
    vectors = {c: np.stack([x["vector"] for x in clips if x["character"] == c]) for c in characters}
    points = {"current": [DEFAULT], "proposed": PROPOSED_STEPS}
    data = {}
    for name in EXPECTED:
        segments = [s for s in files[name]["segments"] if s["embedding"] is not None]
        data[name] = (np.stack([s["embedding"] for s in segments]), np.array([s["end"] - s["start"] for s in segments]))
    rng = np.random.default_rng(SEED)
    result = {}
    for method in METHODS:
        result[method] = {}
        for k in (3, 5, "all"):
            totals = {}
            for _ in range(1 if k == "all" else REPETITIONS):
                refs = [vectors[c] if k == "all" else vectors[c][rng.choice(len(vectors[c]), size=k, replace=False)]
                        for c in characters]
                for name, expected in EXPECTED.items():
                    probes, durations = data[name]
                    best, s1, s2 = top_two(scores(probes, refs, method))
                    for ladder, steps in points.items():
                        for minimum, margin in steps:
                            accept = (s1 >= minimum) & (s1 - s2 >= margin)
                            ok = accept & np.array([characters[b] == expected for b in best])
                            cell = totals.setdefault(f"{minimum:.2f}/{margin:.2f}", {}).setdefault(name, [0.0, 0.0, 0.0])
                            cell[0] += float(durations[ok].sum())
                            cell[1] += float(durations[accept & ~ok].sum())
                            cell[2] += float(durations.sum())
            result[method][str(k)] = {}
            for point, by_name in totals.items():
                unseen = [by_name[n] for n in ("futurama-s01e01", "rickmorty-s01e01")]
                single = [by_name[n] for n in ("neenoh-stream", "squireboy-battlecries")]
                result[method][str(k)][point] = {
                    "unseen_voices_accepted": round(sum(c[1] for c in unseen) / sum(c[2] for c in unseen), 3),
                    "neenoh_squire_accepted_as_expected": round(sum(c[0] for c in single) / sum(c[2] for c in single), 3),
                    "per_excerpt_expected_other": {n: [round(c[0] / c[2], 3), round(c[1] / c[2], 3)] for n, c in by_name.items()},
                }
    return result


# ------------------------------------------------------------------ D
def samples(files, threshold):
    result = {}
    for name, entry in files.items():
        segments = [dict(s) for s in entry["segments"]]
        embedded = [s for s in segments if s["embedding"] is not None]
        for s, label in zip(embedded, groups(np.stack([s["embedding"] for s in embedded]), threshold)):
            s["cluster"] = int(label)
        picked = [p for g in calibration_samples(segments, per_group=3, limit=24) for p in g["samples"]]
        row = {"kind": entry["kind"], "samples": len(picked), "groups_offered": len({p["cluster"] for p in picked})}
        if entry["truth"]:
            counts = {}
            for p in picked:
                character, purity = truth_of(p, entry["truth"]["spans"])
                key = character if character and purity >= 0.8 else f"mixed:{character}"
                counts[key] = counts.get(key, 0) + 1
            row["per_character"] = counts
            row["every_character_present"] = all(counts.get(c, 0) > 0 for c in entry["truth"]["actual_shares"])
            row["truth_shares"] = entry["truth"]["actual_shares"]
        result[name] = row
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("fixtures")
    parser.add_argument("out")
    args = parser.parse_args()
    fixtures, out = Path(args.fixtures), Path(args.out)
    files, clips, stages = load(out, fixtures)
    six = sorted({x["character"] for x in clips})
    five = [c for c in six if c != "Trump"]

    results = {"date": "2026-11-19", "notes": [
        "Measured on an NVIDIA GeForce RTX 5090 (32 GB); no 8 GB card was measured.",
        "manifest.json holds 180 clips of six characters (Trump included), not 175 of five; 175 clips are >= 0.4 s "
        "and get an embedding. The matcher runs on all six, and on the five named in the brief as a check.",
        "synthetic: clips at their original levels; synthetic-leveled: the same files with every clip at -26 dBFS RMS.",
    ]}
    results["A_preparation"] = preparation(stages, files)
    results["B_single_voice"] = single_voice(files)
    results["B_rules"] = rules(results["B_single_voice"])
    results["C_matcher_six"] = matcher_results(clips, six)
    results["C_matcher_five"] = matcher_results([x for x in clips if x["character"] in five], five)
    results["C_real_excerpts"] = excerpt_matching(files, clips, six)
    results["D_samples_t0.48"] = samples(files, 0.48)
    results["D_samples_t0.75"] = samples(files, 0.75)
    write_json(out / "results.json", results)

    # ------------------------------------------------------------ printed tables
    a = results["A_preparation"]
    for kind in ("excerpt", "synthetic", "synthetic-leveled"):
        print("A", kind, json.dumps({k: v for k, v in a[kind].items() if k != "per_file"}))
    print("A both", json.dumps(a["both_models_excerpts"]), json.dumps(a["memory_mib"]), json.dumps(a["warmup"]))
    print("A coverage", json.dumps(a["synthetic_transcription_coverage"], indent=0))
    print("\nB name | largest/second/groups>=5% at " + " ".join(f"{t:.2f}" for t in THRESHOLDS + SWEEP))
    for name, row in results["B_single_voice"].items():
        cells = " ".join(f"{row[f't{t:.2f}']['largest_share']:.2f}/{row[f't{t:.2f}']['second_share']:.2f}/"
                         f"{row[f't{t:.2f}']['groups_over_5pct']}" for t in THRESHOLDS + SWEEP)
        purity = row["t0.75"].get("groups_over_5pct_purity", "")
        print(f"{name:45s} {cells} | p75={purity} {row.get('truth_shares', '')}")
    for key, value in results["B_rules"].items():
        print("rule", key, json.dumps(value))
    for label in ("C_matcher_six", "C_matcher_five"):
        print(f"\n{label}")
        for ladder in ("steps", "proposed_steps"):
            for step, by_method in results[label][ladder].items():
                for method, by_k in by_method.items():
                    print(ladder, step, method, " ".join(
                        f"k{k}:P{v['precision']:.3f}/R{v['recall']:.3f}/W{v['wrong_character_rate']:.3f}"
                        f"/O{v['open_set_false_accept']:.3f}" for k, v in by_k.items()))
        for method, by_k in results[label]["grid_best"].items():
            for k, levels in by_k.items():
                print("grid", method, k, " ".join(
                    f"[{lv}: {p['min']:.2f}/{p['margin']:.2f} R{p['recall']:.3f} W{p['wrong_character_rate']:.3f} "
                    f"O{p['open_set_false_accept']:.3f}]" if p else f"[{lv}: none]" for lv, p in levels.items()))
        for method, by_k in results[label]["scores"].items():
            print("scores", method, json.dumps(by_k))
    print("\nreal excerpts: unseen-voice false accepts / Neenoh+Squire accepted as expected")
    for method, by_k in results["C_real_excerpts"].items():
        for k, by_point in by_k.items():
            print("real", method, k, " ".join(f"{p}:FA{v['unseen_voices_accepted']:.3f},TP{v['neenoh_squire_accepted_as_expected']:.3f}"
                                              for p, v in by_point.items()))
    for key in ("D_samples_t0.48", "D_samples_t0.75"):
        print(f"\n{key}")
        for name, row in results[key].items():
            print(name, json.dumps(row))


if __name__ == "__main__":
    main()
