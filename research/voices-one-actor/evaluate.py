"""Telling apart two characters of one actor: the Engine's recognition against style features and a
per-project classifier, held out by episode (leave-one-episode-out), on a copy of a project.

Usage: python evaluate.py <project-folder-copy> <features.npz> <evidence-folder> [settings-min] [settings-margin]

Reads the copy only. Writes <evidence>/results.json, <evidence>/report-tables.txt and
<evidence>/candidates.json (the phrases the WAV export picks from).
"""
import json
import re
import sqlite3
import sys
import time
import uuid
from pathlib import Path

import numpy as np
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import roc_auc_score
from sklearn.preprocessing import StandardScaler

AUTO_LOW, AUTO_HIGH, DOUBTFUL_BAND, MIN_REFERENCES = 0.25, 0.45, 0.10, 3
TARGET_ERROR = 0.02     # «sure» threshold: the lowest whose inner held-out error among decided is at most this
TAUS = np.round(np.arange(0.50, 0.995, 0.01), 2)


def unit(v):
    n = np.linalg.norm(v)
    return v / n if n > 1e-8 else v


# ---------------------------------------------------------------- the Engine, as written in VoiceRules.cs

def auto_minimum(refs, rejected, fallback):
    if len(refs) < 2 or len(rejected) == 0: return fallback
    total = refs.sum(axis=0)
    held = np.array([refs[k] @ unit(total - refs[k]) for k in range(len(refs))])
    center = unit(refs.mean(axis=0))
    against = rejected @ center
    best, chosen = -1e9, fallback
    for step in range(int(round(AUTO_LOW * 100)), int(round(AUTO_HIGH * 100)) + 1):
        t = step / 100
        value = (held >= t).mean() - (against >= t).mean()
        if value >= best - 1e-12:
            best, chosen = max(best, value), t
    return fallback if best <= 1e-12 else chosen


class Engine:
    """VoiceMatcher.Match with centroid scoring, «No es de la lista» by its closest vector, AutoStrictness."""

    def __init__(self, refs_by_voice, others, fallback_min, margin):
        self.voices = [v for v, r in refs_by_voice.items() if len(r) >= MIN_REFERENCES]
        self.centroids = {v: unit(np.mean(refs_by_voice[v], axis=0)) for v in self.voices}
        self.mins = {v: auto_minimum(np.array(refs_by_voice[v]), others, fallback_min) for v in self.voices}
        self.others, self.margin = others, margin

    def match(self, X):
        scores = np.stack([X @ self.centroids[v] for v in self.voices], axis=1)
        order = np.argsort(-scores, axis=1)
        best = scores[np.arange(len(X)), order[:, 0]]
        second = scores[np.arange(len(X)), order[:, 1]] if len(self.voices) > 1 else np.full(len(X), -np.inf)
        if len(self.others): second = np.maximum(second, (X @ self.others.T).max(axis=1))
        lead = np.where(np.isinf(second), 1, best - second)
        best_id = np.array(self.voices)[order[:, 0]]
        mins = np.array([self.mins[v] for v in best_id])
        recognized = (best >= mins - 1e-9) & (lead >= self.margin - 1e-9)
        doubtful = ~recognized & (best >= mins - DOUBTFUL_BAND)
        decision = np.where(recognized, best_id, "")
        return decision, best_id, best, lead, doubtful


# ---------------------------------------------------------------- the alternatives

STYLE = ["f0_med_st", "f0_p10_st", "f0_p90_st", "f0_range_st", "f0_jump_st", "voiced_frac", "periodicity",
         "centroid_hz", "tilt_db_oct", "hf_ratio", "words_per_s", "syll_per_s", "mean_word_s"]


class Classifier:
    """Logistic regression over the classes (each character, «other»), with an imputer and a scaler."""

    def __init__(self, C):
        self.C = C

    def fit(self, X, y):
        self.median = np.nanmedian(X, axis=0)
        self.median = np.where(np.isnan(self.median), 0, self.median)
        Xi = np.where(np.isnan(X), self.median, X)
        self.scaler = StandardScaler().fit(Xi)
        self.model = LogisticRegression(C=self.C, max_iter=5000, class_weight="balanced").fit(self.scaler.transform(Xi), y)
        self.classes = self.model.classes_
        return self

    def proba(self, X):
        return self.model.predict_proba(self.scaler.transform(np.where(np.isnan(X), self.median, X)))


def choose_tau(y, pred, conf):
    """Lowest threshold whose error among the decided (a character given, and wrong) is at most the target."""
    for tau in TAUS:
        decided = (conf >= tau) & (pred != "other")
        if decided.sum() == 0: return float(tau)
        if (pred[decided] != y[decided]).mean() <= TARGET_ERROR: return float(tau)
    return 1.0


def make_inputs(kind, emb, sty, eng_scores):
    if kind == "emb": return emb
    if kind == "emb+style": return np.hstack([emb, sty])
    if kind == "scores+style": return np.hstack([eng_scores, sty])
    if kind == "style": return sty
    raise ValueError(kind)


def engine_scores(engine, X):
    cols = [X @ engine.centroids[v] for v in engine.voices]
    cols.append((X @ engine.others.T).max(axis=1) if len(engine.others) else np.zeros(len(X)))
    return np.stack(cols, axis=1)


def engine_from(emb, y, is_ref, mask, chars, fallback_min, margin):
    refs = {c: [emb[i] for i in np.where(mask & is_ref & (y == c))[0]] for c in chars}
    return Engine(refs, emb[mask & (y == "other")], fallback_min, margin)


def fit_with_tau(kind, C, emb, sty, y, groups, is_ref, chars, fallback_min, margin):
    """Fits on everything given and picks the threshold from inner leave-one-episode-out predictions."""
    refs_fn = lambda mask: engine_from(emb, y, is_ref, mask, chars, fallback_min, margin)
    inner_pred, inner_conf = np.empty(len(y), dtype=object), np.zeros(len(y))
    for g in np.unique(groups):
        tr, te = groups != g, groups == g
        eng = refs_fn(tr)
        model = Classifier(C).fit(make_inputs(kind, emb[tr], sty[tr], engine_scores(eng, emb[tr])), y[tr])
        p = model.proba(make_inputs(kind, emb[te], sty[te], engine_scores(eng, emb[te])))
        inner_pred[te] = model.classes[p.argmax(axis=1)]
        inner_conf[te] = p.max(axis=1)
    tau = choose_tau(y, inner_pred, inner_conf)
    eng = refs_fn(np.ones(len(y), bool))
    model = Classifier(C).fit(make_inputs(kind, emb, sty, engine_scores(eng, emb)), y)
    return model, eng, tau


def main():
    folder, feats_path, evidence = Path(sys.argv[1]), sys.argv[2], Path(sys.argv[3])
    fallback_min = float(sys.argv[4]) if len(sys.argv) > 4 else 0.35
    margin = float(sys.argv[5]) if len(sys.argv) > 5 else 0.10
    evidence.mkdir(parents=True, exist_ok=True)
    db = sqlite3.connect(f"file:{folder / 'clipper-project.db'}?mode=ro", uri=True)
    names = dict(db.execute("SELECT id, name FROM voices"))
    item_name = dict(db.execute("SELECT id, name FROM source_items"))
    prepared = {r[0] for r in db.execute("SELECT item_id FROM preparations WHERE state = 'Prepared'")}
    answered = {r[0] for r in db.execute("SELECT item_id FROM source_answers")}

    def episode(item):
        m = re.search(r"S(\d+)E(\d+)", item_name.get(item, ""), re.I)
        return f"S{int(m.group(1)):02d}E{int(m.group(2)):02d}" if m else item_name.get(item, item)[:40]

    f = np.load(feats_path)
    fidx = {pid: i for i, pid in enumerate(f["ids"])}
    fnames = list(f["names"])
    style_cols = [fnames.index(n) for n in STYLE] + [i for i, n in enumerate(fnames) if n.startswith("mfcc")]
    Fall = f["X"][:, style_cols].astype(np.float64)
    nan_style = np.full(len(style_cols), np.nan)

    def style_of(pid):
        return Fall[fidx[pid]] if pid in fidx else nan_style

    # Labels: the truth. References (Voice) shape the voices; «con ruido» is its character's; Other are rejections.
    labels = []
    for pid, item, kind, voice, s, e, text, blob in db.execute(
            "SELECT phrase_id, item_id, kind, voice_id, start_ms, end_ms, text, embedding FROM phrase_labels"):
        if blob is None or kind == "Mixed": continue
        truth = names[voice] if kind in ("Voice", "Noisy") else "other"
        labels.append(dict(pid=pid, item=item, kind=kind, y=truth, emb=np.frombuffer(blob, np.float32).astype(np.float64),
                           sty=style_of(pid), text=text, start=s, end=e))
    y = np.array([l["y"] for l in labels], dtype=object)
    emb = np.stack([l["emb"] for l in labels])
    sty = np.stack([l["sty"] for l in labels])
    groups = np.array([l["item"] for l in labels])
    is_ref = np.array([l["kind"] == "Voice" for l in labels])
    chars = sorted(set(y) - {"other"})

    def refs_fn(mask):
        return engine_from(emb, y, is_ref, mask, chars, fallback_min, margin)

    # Style separability of the references alone (no model): per-feature AUC Rick vs Morty.
    rm = (y != "other")
    sep = {}
    for j, n in enumerate([fnames[c] for c in style_cols]):
        v = sty[rm, j]; ok = ~np.isnan(v)
        yy = (y[rm] == chars[0])[ok]
        if ok.sum() > 10 and 0 < yy.mean() < 1:
            sep[n] = dict(auc=round(float(roc_auc_score(yy, v[ok])), 3),
                          **{c: round(float(np.nanmedian(sty[(y == c), j])), 2) for c in chars},
                          other=round(float(np.nanmedian(sty[y == "other", j])), 2))
    cos_rm = float(unit(emb[is_ref & (y == chars[0])].mean(0)) @ unit(emb[is_ref & (y == chars[1])].mean(0)))

    # -------------------------------------------------------------- held out by episode
    methods = {
        "current": None,
        "classifier: engine scores + style": ("scores+style", 0.3),
        "classifier: embedding": ("emb", 0.3),
        "classifier: embedding + style": ("emb+style", 0.3),
    }
    outer = {m: dict(pred=np.empty(len(y), dtype=object), conf=np.zeros(len(y)), taus=[]) for m in methods}
    eng_best = np.empty(len(y), dtype=object)
    t0 = time.perf_counter()
    for g in np.unique(groups):
        tr, te = groups != g, groups == g
        eng = refs_fn(tr)
        dec, best_id, best, lead, doubtful = eng.match(emb[te])
        outer["current"]["pred"][te] = np.where(dec == "", "undecided", dec)
        eng_best[te] = best_id
        for m, spec in methods.items():
            if spec is None: continue
            kind, C = spec
            model, eng2, tau = fit_with_tau(kind, C, emb[tr], sty[tr], y[tr], groups[tr], is_ref[tr], chars, fallback_min, margin)
            p = model.proba(make_inputs(kind, emb[te], sty[te], engine_scores(eng2, emb[te])))
            pred = model.classes[p.argmax(axis=1)]
            conf = p.max(axis=1)
            outer[m]["pred"][te] = np.where(conf >= tau, pred, "undecided")
            outer[m]["conf"][te] = conf
            outer[m]["taus"].append(tau)
    loeo_seconds = time.perf_counter() - t0

    def summary(pred):
        out = {}
        for c in chars:
            mask = y == c
            p = pred[mask]
            decided = p != "undecided"
            out[c] = dict(n=int(mask.sum()), decided=int(((p != "undecided") & (p != "other")).sum()),
                          correct=int((p == c).sum()),
                          wrong_character=int(np.isin(p, [x for x in chars if x != c]).sum()),
                          said_other=int((p == "other").sum()))
        mask = y == "other"
        p = pred[mask]
        out["other"] = dict(n=int(mask.sum()), taken_as_character=int(np.isin(p, chars).sum()), said_other=int((p == "other").sum()))
        n_char = sum(out[c]["n"] for c in chars)
        correct = sum(out[c]["correct"] for c in chars)
        decided = sum(out[c]["decided"] for c in chars)
        wrong = sum(out[c]["wrong_character"] for c in chars)
        out["all"] = dict(coverage=round(decided / n_char, 3), accuracy_held_out=round(correct / n_char, 3),
                          accuracy_of_decided=round(correct / decided, 3) if decided else None,
                          wrong_character=wrong, wrong_character_rate_of_decided=round(wrong / decided, 3) if decided else None,
                          other_taken_as_character=out["other"]["taken_as_character"])
        return out

    held_out = {m: summary(o["pred"]) for m, o in outer.items()}
    for m, o in outer.items():
        if o["taus"]: held_out[m]["tau_range"] = [min(o["taus"]), max(o["taus"])]
    argmax_current = dict(top1_accuracy_refs=round(float((eng_best[rm] == y[rm]).mean()), 3))

    # -------------------------------------------------------------- on the whole project
    all_refs = refs_fn(np.ones(len(y), bool))
    labelled = {l["pid"] for l in labels} | {r[0] for r in db.execute("SELECT phrase_id FROM phrase_labels")}
    P = [(pid, item, s, e, text, np.frombuffer(blob, np.float32).astype(np.float64))
         for pid, item, s, e, text, blob in db.execute(
            "SELECT id, item_id, start_ms, end_ms, text, embedding FROM phrases WHERE embedding IS NOT NULL")
         if item in prepared and item not in answered and pid not in labelled]
    Pemb = np.stack([p[5] for p in P])
    Psty = np.stack([style_of(p[0]) for p in P])
    t1 = time.perf_counter()
    dec, best_id, best, lead, doubtful = all_refs.match(Pemb)
    engine_ms = (time.perf_counter() - t1) * 1000 / len(P)
    project = dict(phrases=len(P), mins={c: all_refs.mins[c] for c in chars}, margin=margin, current={})
    for c in chars:
        rec = int((dec == c).sum()); dbt = int((doubtful & (best_id == c)).sum())
        project["current"][c] = dict(recognized=rec, doubtful=dbt, decides=round(rec / (rec + dbt), 3) if rec + dbt else 1.0)
    doubtful_any = doubtful.copy()
    project["current"]["doubtful_total"] = int(doubtful_any.sum())

    finals = {}
    for m, spec in methods.items():
        if spec is None: continue
        kind, C = spec
        model, eng2, tau = fit_with_tau(kind, C, emb, sty, y, groups, is_ref, chars, fallback_min, margin)
        t1 = time.perf_counter()
        pr = model.proba(make_inputs(kind, Pemb, Psty, engine_scores(eng2, Pemb)))
        ms = (time.perf_counter() - t1) * 1000 / len(P)
        pred = model.classes[pr.argmax(axis=1)]; conf = pr.max(axis=1)
        sure = conf >= tau
        newdec = np.where(sure, pred, "undecided")
        r = dict(tau=tau, classify_ms_per_phrase=round(ms, 4))
        for c in chars:
            r[c] = dict(sure=int((newdec == c).sum()),
                        from_doubtful=int(((newdec == c) & doubtful_any).sum()),
                        agree_with_current=int(((newdec == c) & (dec == c)).sum()),
                        current_other_character=int(((newdec == c) & np.isin(dec, [x for x in chars if x != c])).sum()))
        r["doubtful_now_sure_character"] = int((doubtful_any & np.isin(newdec, chars)).sum())
        r["doubtful_now_sure_other"] = int((doubtful_any & (newdec == "other")).sum())
        r["current_recognized_now_undecided"] = int((np.isin(dec, chars) & (newdec == "undecided")).sum())
        r["sure_character_neither_recognized_nor_doubtful_now"] = int((np.isin(newdec, chars) & (dec == "") & ~doubtful_any).sum())
        r["current_recognized_now_sure_other"] = int((np.isin(dec, chars) & (newdec == "other")).sum())
        r["disagreements_character"] = int((np.isin(dec, chars) & np.isin(newdec, chars) & (dec != newdec)).sum())
        project[m] = r
        finals[m] = (newdec, conf, pred)

    # Candidates for listening, from the best method (chosen after reading the held-out table: see report).
    best_method = sys.argv[6] if len(sys.argv) > 6 else "classifier: embedding + style"
    newdec, conf, _ = finals[best_method]
    cands = []
    for i, p in enumerate(P):
        flip = doubtful_any[i] and newdec[i] in chars
        disagree = dec[i] in chars and newdec[i] != "undecided" and dec[i] != newdec[i]
        if flip or disagree:
            cands.append(dict(pid=p[0], item=p[1], episode=episode(p[1]), start_ms=int(p[2]), end_ms=int(p[3]), text=p[4],
                              kind="flip" if flip else "disagree", new=str(newdec[i]), confidence=round(float(conf[i]), 3),
                              current=str(dec[i]) or "undecided", current_best=str(best_id[i]),
                              current_score=round(float(best[i]), 3), current_lead=round(float(lead[i]), 3)))
    (evidence / "candidates.json").write_text(json.dumps(dict(method=best_method, candidates=cands), indent=1), encoding="utf-8")

    feature_s = float(f["cpu_features_s"]) / len(f["ids"]) * 1000
    decode_s = float(f["cpu_decode_s"]) / len(f["ids"]) * 1000
    results = dict(
        labels={c: int((y == c).sum()) for c in list(chars) + ["other"]},
        references={c: int((is_ref & (y == c)).sum()) for c in chars},
        labelled_episodes=int(len(np.unique(groups))),
        settings=dict(min_similarity=fallback_min, margin=margin), target_error=TARGET_ERROR,
        centroid_cosine_between_characters=round(cos_rm, 3),
        style_separation_references=sep, held_out=held_out, argmax_current=argmax_current,
        project=project, loeo_seconds=round(loeo_seconds, 1),
        cost=dict(engine_match_ms_per_phrase=round(engine_ms, 4), style_features_cpu_ms_per_phrase=round(feature_s, 2),
                  audio_decode_cpu_ms_per_phrase=round(decode_s, 2), feature_workers=int(f["workers"]),
                  feature_wall_s=round(float(f["wall_s"]), 1)),
        best_method=best_method)
    (evidence / "results.json").write_text(json.dumps(results, indent=1), encoding="utf-8")
    print(json.dumps(results, indent=1))


if __name__ == "__main__":
    main()
