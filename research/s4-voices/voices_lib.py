"""Shared pieces of the S4 voices measurement.

The splitting, embedding, grouping and sample-selection rules reproduce the prototype's
contracts (`CVSoundboard/src/crossvoice_clipper/pipeline.py`: `utterances`, `transcribe`,
`VoiceEncoder`, `embed_segments`, `calibration_samples`). scikit-learn is not in the product's
engine, so average-linkage grouping uses scipy.cluster.hierarchy, which is equivalent for a
cosine distance threshold.
"""

import ctypes
import json
import os
import threading
import time
from ctypes import wintypes
from pathlib import Path

import numpy as np

SAMPLE_RATE = 16000
REPO = Path(__file__).resolve().parents[2]


# ------------------------------------------------------------------ audio
def read_audio(path):
    """16 kHz mono float32, read like clipper_inference.detect_language."""
    import soundfile

    audio, rate = soundfile.read(str(path), dtype="float32", always_2d=True)
    if rate != SAMPLE_RATE:
        raise ValueError(f"{path}: {rate} Hz, expected {SAMPLE_RATE}")
    return audio.mean(axis=1).astype("float32")


# ------------------------------------------------------------------ utterances
def utterances(words):
    """The prototype's split: a pause > 0.45 s, a sentence end followed by a gap >= 0.04 s,
    or a running length > 8.5 s starts a new utterance."""
    pending = []
    for word in words:
        if word["end"] <= word["start"] or not word["word"].strip():
            continue
        if pending:
            gap = word["start"] - pending[-1]["end"]
            sentence_end = pending[-1]["word"].rstrip().endswith((".", "?", "!"))
            elapsed = word["end"] - pending[0]["start"]
            if gap > 0.45 or (sentence_end and gap >= 0.04) or elapsed > 8.5:
                yield pending
                pending = []
        pending.append(word)
    if pending:
        yield pending


def transcribe(runner, audio):
    """The prototype's transcription call; returns kept utterances (0.12-10 s) and info."""
    segments, info = runner.transcribe(
        audio, language=None, multilingual=True, task="transcribe", batch_size=8, beam_size=5,
        word_timestamps=True, vad_filter=True, condition_on_previous_text=False,
    )
    kept, dropped = [], 0
    for segment in segments:
        words = [{"word": w.word, "start": round(w.start, 3), "end": round(w.end, 3),
                  "probability": round(w.probability, 4)} for w in (segment.words or [])]
        for group in utterances(words):
            start, end = group[0]["start"], group[-1]["end"]
            if not 0.12 <= end - start <= 10:
                dropped += 1
                continue
            kept.append({"start": start, "end": end, "words": len(group),
                         "text": "".join(w["word"] for w in group).strip(),
                         "quality": round(float(segment.avg_logprob), 4)})
    return kept, dropped, {"language": info.language,
                           "language_probability": round(float(info.language_probability), 4),
                           "duration_after_vad": round(float(info.duration_after_vad), 2)}


# ------------------------------------------------------------------ embeddings
class Encoder:
    """The prototype's VoiceEncoder around clipper_inference.load_voices()."""

    def __init__(self, model):
        import torch

        self.torch = torch
        self.model = model

    def encode(self, samples):
        if len(samples) < 6400:
            return None
        with self.torch.inference_mode():
            value = self.model.encode_batch(self.torch.from_numpy(samples.copy()).unsqueeze(0))
        value = value.detach().cpu().numpy().reshape(-1).astype("float32")
        return value / max(float(np.linalg.norm(value)), 1e-8)

    def embed_utterance(self, audio, start, end):
        """One embedding for an utterance >= 0.4 s and the prototype's `unstable` flag: a
        segment > 3.5 s whose first and last 1.8 s have cosine < 0.50."""
        if end - start < 0.4:
            return None, 0
        clip = audio[int(start * SAMPLE_RATE):int(end * SAMPLE_RATE)]
        embedding = self.encode(clip)
        if embedding is None:
            return None, 0
        unstable = 0
        if len(clip) > 56000:
            first, last = self.encode(clip[:28800]), self.encode(clip[-28800:])
            unstable = int(float(first @ last) < 0.50)
        return embedding, unstable


# ------------------------------------------------------------------ grouping
def groups(embeddings, threshold):
    """Average-linkage agglomerative grouping on cosine distance with a distance threshold
    (the prototype's AgglomerativeClustering(metric="cosine", linkage="average",
    distance_threshold=0.48)). Labels are 0..n-1, largest group first."""
    from scipy.cluster.hierarchy import fcluster, linkage

    if len(embeddings) == 0:
        return np.zeros(0, dtype=int)
    if len(embeddings) == 1:
        return np.zeros(1, dtype=int)
    tree = linkage(np.asarray(embeddings, dtype="float64"), method="average", metric="cosine")
    raw = fcluster(tree, t=threshold, criterion="distance")
    order = sorted(set(raw), key=lambda label: (-int((raw == label).sum()), label))
    remap = {label: index for index, label in enumerate(order)}
    return np.array([remap[label] for label in raw], dtype=int)


def group_shares(durations, labels):
    """Share of speech duration per group, largest first."""
    total = float(np.sum(durations))
    shares = {}
    for label, duration in zip(labels, durations):
        shares[int(label)] = shares.get(int(label), 0.0) + float(duration)
    return sorted(((label, value / total) for label, value in shares.items()), key=lambda x: -x[1])


# ------------------------------------------------------------------ sample selection
def calibration_samples(segments, per_group=3, limit=24):
    """The prototype's calibration_samples on in-memory segments, each a dict with start,
    end, embedding (or None), unstable and cluster; segments ordered by start."""
    grouped = {}
    for segment in segments:
        if segment["embedding"] is None or segment["unstable"] or not 0.6 <= segment["end"] - segment["start"] <= 7:
            continue
        key = segment["cluster"] if segment["cluster"] is not None else 0
        grouped.setdefault(key, []).append(segment)
    if not grouped or limit <= 0 or per_group <= 0:
        return []
    ordered = sorted(grouped, key=lambda key: (-len(grouped[key]), key))
    centers = []
    for cluster in ordered:
        center = np.mean([s["embedding"] for s in grouped[cluster]], axis=0)
        centers.append(center / max(float(np.linalg.norm(center)), 1e-8))
    centers = np.stack(centers)
    chosen = [0]
    remaining = set(range(1, len(ordered)))
    nearest_center = centers @ centers[0]
    while remaining and len(chosen) < limit:
        index = max(sorted(remaining), key=lambda i: (1 - float(nearest_center[i]), -i))
        chosen.append(index)
        remaining.remove(index)
        nearest_center = np.maximum(nearest_center, centers @ centers[index])
    quotas = {ordered[i]: 0 for i in chosen}
    budget = limit
    for _ in range(per_group):
        for cluster in quotas:
            if budget and quotas[cluster] < len(grouped[cluster]):
                quotas[cluster] += 1
                budget -= 1
    result = []
    for cluster, quota in quotas.items():
        members = grouped[cluster]
        matrix = np.stack([s["embedding"] for s in members]).astype("float64")
        center = matrix.mean(axis=0)
        center /= max(float(np.linalg.norm(center)), 1e-8)
        matrix /= np.maximum(np.linalg.norm(matrix, axis=1, keepdims=True), 1e-8)
        similarities = matrix @ matrix.T
        density = np.sort(similarities, axis=1)[:, -min(5, len(matrix)):].mean(axis=1)
        nearest = np.full(len(members), -1.0)
        picks = []
        for iteration in range(quota):
            available = [i for i, s in enumerate(members)
                         if not any(abs(s["start"] - p["start"]) < 12 for p in picks)]
            if iteration == 1:
                short = [i for i in available if members[i]["end"] - members[i]["start"] < 1.4]
                available = short or available
            if not available:
                break
            priority = matrix @ center if not picks else (1 - nearest) * np.maximum(density, 0)
            index = max(available, key=lambda i: float(priority[i]))
            picks.append(members[index])
            nearest = np.maximum(nearest, similarities[:, index])
        result.append({"group": int(cluster), "count": len(members), "samples": picks})
    return result


# ------------------------------------------------------------------ GPU memory
class GpuMemorySampler:
    """Samples this process's dedicated GPU memory every `interval` s through the Windows PDH
    counter «GPU Process Memory(pid_<pid>_*)\\Dedicated Usage» (summed over adapters).
    nvidia-smi --query-compute-apps reports N/A per process under WDDM, and pynvml is not in
    the engine, so this is the per-process figure that covers both CTranslate2 and PyTorch."""

    PDH_FMT_LARGE = 0x00000400
    PDH_MORE_DATA = 0x800007D2
    PDH_NO_DATA = 0x800007D5

    class _Value(ctypes.Structure):
        _fields_ = [("CStatus", wintypes.DWORD), ("largeValue", ctypes.c_longlong)]

    class _Item(ctypes.Structure):
        _fields_ = [("szName", ctypes.c_wchar_p), ("FmtValue", ctypes.c_byte * 16)]

    def __init__(self, interval=0.05):
        self.interval = interval
        self.samples = []  # (perf_counter, bytes)
        self._stop = threading.Event()
        self._thread = None
        self.pdh = ctypes.WinDLL("pdh.dll")
        for name in ("PdhOpenQueryW", "PdhAddEnglishCounterW", "PdhCollectQueryData",
                     "PdhGetFormattedCounterArrayW", "PdhCloseQuery"):
            getattr(self.pdh, name).restype = ctypes.c_uint32
        self._open()

    def _open(self):
        """The wildcard is expanded when the counter is added, so the query is reopened until
        this process has a GPU instance."""
        self.query = ctypes.c_void_p()
        self.counter = ctypes.c_void_p()
        self._check(self.pdh.PdhOpenQueryW(None, None, ctypes.byref(self.query)), "PdhOpenQueryW")
        path = f"\\GPU Process Memory(pid_{os.getpid()}_*)\\Dedicated Usage"
        self._check(self.pdh.PdhAddEnglishCounterW(self.query, path, None, ctypes.byref(self.counter)),
                    "PdhAddEnglishCounterW")

    @staticmethod
    def _check(status, name):
        if status != 0:
            raise OSError(f"{name} failed: 0x{status:08X}")

    def read(self):
        status = self.pdh.PdhCollectQueryData(self.query)
        if status == self.PDH_NO_DATA:  # no GPU instance for this process when the counter was added
            self.pdh.PdhCloseQuery(self.query)
            self._open()
            return 0
        self._check(status, "PdhCollectQueryData")
        size, count = wintypes.DWORD(0), wintypes.DWORD(0)
        status = self.pdh.PdhGetFormattedCounterArrayW(self.counter, self.PDH_FMT_LARGE, ctypes.byref(size),
                                                       ctypes.byref(count), None)
        if status != self.PDH_MORE_DATA:
            return 0  # no instance for this process yet (no GPU context)
        buffer = (ctypes.c_byte * size.value)()
        self._check(self.pdh.PdhGetFormattedCounterArrayW(self.counter, self.PDH_FMT_LARGE, ctypes.byref(size),
                                                          ctypes.byref(count), buffer),
                    "PdhGetFormattedCounterArrayW")
        items = ctypes.cast(buffer, ctypes.POINTER(self._Item))
        total = 0
        for index in range(count.value):
            value = self._Value.from_buffer_copy(bytes(items[index].FmtValue))
            if value.CStatus in (0, 1):  # PDH_CSTATUS_VALID_DATA, PDH_CSTATUS_NEW_DATA
                total += int(value.largeValue)
        return total

    def _run(self):
        while not self._stop.is_set():
            try:
                self.samples.append((time.perf_counter(), self.read()))
            except OSError:
                pass
            self._stop.wait(self.interval)

    def start(self):
        self._thread = threading.Thread(target=self._run, daemon=True)
        self._thread.start()
        return self

    def stop(self):
        self._stop.set()
        if self._thread:
            self._thread.join()
        self.pdh.PdhCloseQuery(self.query)

    def peak(self, start, end=None):
        end = end if end is not None else time.perf_counter()
        values = [value for at, value in self.samples if start <= at <= end]
        return max(values) if values else None


def mib(value):
    return None if value is None else round(value / 2 ** 20, 1)


def write_json(path, data):
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_text(json.dumps(data, indent=1, ensure_ascii=False), encoding="utf-8")
