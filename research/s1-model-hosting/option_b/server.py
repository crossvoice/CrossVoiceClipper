"""Option B: a long-lived Python inference process with the prototype's models.

Protocol: one JSON request per stdin line, one JSON reply per stdout line. Large arrays
are written as raw little-endian float32 files (<out>.f32) whose shape is in the reply.
Diagnostics go to stderr. The inference code reproduces the prototype's calls
(CVSoundboard src/crossvoice_clipper: pipeline.transcribe, pipeline.VoiceEncoder,
laughter.frame_predictions, laughter_model, laughter.refine_laughter) so option B is the
accuracy reference.

The laughter network and its mel front-end are adapted from jrgillick/laughter-detection
(MIT), revision 5d5e0327916959d832d95ffbef5f484efc93d799, as in the prototype.
"""

import json
import os
import sys
import time
import wave
from pathlib import Path

import numpy as np

MODELS = Path(os.environ["S1_MODELS"])
DEVICE = os.environ.get("S1_DEVICE", "cuda")  # "cpu" is the prototype's fallback without CUDA
STATE = {}


def read_wave(path):
    with wave.open(str(path), "rb") as handle:
        if handle.getframerate() != 16000 or handle.getnchannels() != 1 or handle.getsampwidth() != 2:
            raise ValueError(f"expected 16 kHz mono PCM16: {path}")
        data = handle.readframes(handle.getnframes())
    return np.frombuffer(data, dtype="<i2").astype("float32") / 32768.0


def save_array(out, array):
    array = np.ascontiguousarray(array, dtype="<f4")
    array.tofile(out + ".f32")
    return list(array.shape)


def torch_module():
    import torch

    torch.backends.cudnn.benchmark = False
    return torch


# ---------------------------------------------------------------- transcription
def load_asr():
    from faster_whisper import BatchedInferencePipeline, WhisperModel

    # As the prototype: float16 on CUDA, int8 on the CPU.
    model = WhisperModel(str(MODELS / "asr-ct2"), device=DEVICE,
                         compute_type="float16" if DEVICE == "cuda" else "int8",
                         cpu_threads=6, local_files_only=True)
    STATE["asr"] = (model, BatchedInferencePipeline(model=model))


def transcribe(request):
    _, runner = STATE["asr"]
    audio = read_wave(request["path"])
    language = request.get("language")  # None = the prototype's per-segment detection
    segments, info = runner.transcribe(
        audio, language=language, multilingual=language is None, task="transcribe", batch_size=8,
        beam_size=5, word_timestamps=True, vad_filter=True, condition_on_previous_text=False,
    )
    result = []
    for segment in segments:
        result.append({
            "start": round(segment.start, 3), "end": round(segment.end, 3),
            "text": segment.text.strip(),
            "words": [{"word": w.word, "start": round(w.start, 3), "end": round(w.end, 3),
                       "probability": round(w.probability, 4)} for w in (segment.words or [])],
        })
    with open(request["out"], "w", encoding="utf-8") as handle:
        json.dump({"language": info.language, "language_probability": info.language_probability,
                   "segments": result}, handle, ensure_ascii=False)
    return {"segments": len(result), "language": info.language}


# ---------------------------------------------------------------- voices
def load_speaker():
    torch = torch_module()
    from hyperpyyaml import load_hyperpyyaml
    from speechbrain.inference.speaker import EncoderClassifier

    path = MODELS / "speaker-ecapa"
    with (path / "hyperparams.yaml").open(encoding="utf-8") as handle:
        hparams = load_hyperpyyaml(handle, {"pretrained_path": str(path)})
    hparams["pretrainer"].set_collect_in(path)
    hparams["pretrainer"].load_collected()
    STATE["speaker"] = (torch, EncoderClassifier(hparams["modules"], hparams,
                                                 run_opts={"device": DEVICE}))


def embed(request):
    torch, model = STATE["speaker"]
    vectors = []
    for path in request["paths"]:
        samples = read_wave(path)
        if len(samples) < 6400:
            vectors.append(np.full(192, np.nan, dtype="float32"))
            continue
        with torch.inference_mode():
            value = model.encode_batch(torch.from_numpy(samples.copy()).unsqueeze(0))
        value = value.detach().cpu().numpy().reshape(-1).astype("float32")
        vectors.append(value / max(float(np.linalg.norm(value)), 1e-8))
    return {"shape": save_array(request["out"], np.stack(vectors))}


# ---------------------------------------------------------------- sound events (AST)
def load_events():
    torch = torch_module()
    from transformers import ASTFeatureExtractor, ASTForAudioClassification

    path = str(MODELS / "events-ast")
    processor = ASTFeatureExtractor.from_pretrained(path, local_files_only=True)
    model = ASTForAudioClassification.from_pretrained(path, local_files_only=True).to(DEVICE).eval()
    STATE["events"] = (torch, processor, model)


def events(request):
    """Sigmoid scores (527) per item; an item is a clip path or [path, start, end]."""
    torch, processor, model = STATE["events"]
    cache, samples = {}, []
    for item in request["items"]:
        path, start, end = (item, None, None) if isinstance(item, str) else item
        if path not in cache:
            cache[path] = read_wave(path)
        audio = cache[path]
        samples.append(audio if start is None else audio[int(start * 16000):int(end * 16000)])
    scores = []
    for offset in range(0, len(samples), 8):
        inputs = processor(samples[offset:offset + 8], sampling_rate=16000, return_tensors="pt")
        with torch.inference_mode():
            scores.append(model(**inputs.to(DEVICE)).logits.sigmoid().cpu().numpy())
    return {"shape": save_array(request["out"], np.concatenate(scores))}


# ---------------------------------------------------------------- laughter (ResNet)
def load_laughter():
    torch = torch_module()
    from torch import nn
    from torch.nn import functional as F

    class ResidualBlock(nn.Module):
        def __init__(self, inputs, outputs, stride=1):
            super().__init__()
            self.conv1 = nn.Conv2d(inputs, outputs, 3, stride, 1, bias=True)
            self.bn1 = nn.BatchNorm2d(outputs)
            self.conv2 = nn.Conv2d(outputs, outputs, 3, 1, 1, bias=True)
            self.bn2 = nn.BatchNorm2d(outputs)
            self.shortcut = nn.Sequential()
            if stride != 1 or inputs != outputs:
                self.shortcut = nn.Sequential(nn.Conv2d(inputs, outputs, 1, stride, bias=False),
                                              nn.BatchNorm2d(outputs))

        def forward(self, value):
            result = F.relu(self.bn1(self.conv1(value)))
            return F.relu(self.bn2(self.conv2(result)) + self.shortcut(value))

    class LaughterResNet(nn.Module):
        def __init__(self):
            super().__init__()
            self.conv1 = nn.Conv2d(1, 64, 3, 1, 1, bias=False)
            self.bn1 = nn.BatchNorm2d(64)
            self.block1 = self.block(64, 128, 1)
            self.block2 = self.block(128, 64, 2)
            self.block3 = self.block(64, 32, 2)
            self.block4 = self.block(32, 32, 2)
            self.bn2 = nn.BatchNorm1d(128)
            self.bn3 = nn.BatchNorm1d(32)
            self.linear1 = nn.Linear(128, 32)
            self.linear2 = nn.Linear(32, 1)

        @staticmethod
        def block(inputs, outputs, stride):
            return nn.Sequential(ResidualBlock(inputs, outputs, stride), ResidualBlock(outputs, outputs))

        def forward(self, value):
            value = F.relu(self.bn1(self.conv1(value)))
            for block in (self.block1, self.block2, self.block3, self.block4):
                value = block(value)
            value = F.avg_pool2d(value, 4).flatten(1)
            value = self.bn2(value)
            value = F.relu(self.bn3(self.linear1(value)))
            return torch.sigmoid(self.linear2(value))

    model = LaughterResNet()
    model.load_state_dict(laughter_state(torch))
    STATE["laughter"] = (torch, model.to(DEVICE).eval())


def laughter_state(torch):
    """The prototype's restricted loader for the original checkpoint."""
    checkpoint = MODELS / "laughter-resnet" / "best.pth.tar"
    with torch.serialization.safe_globals([
        (np._core.multiarray.scalar, "numpy.core.multiarray.scalar"), np.dtype,
        np.dtypes.Float64DType,
    ]):
        state = torch.load(checkpoint, map_location="cpu", weights_only=True)["state_dict"]
    return {key: value.contiguous() for key, value in state.items()}


MEL_BLOCK_FRAMES = 2048
MEL_HOP = 186
MEL_CONTEXT_FRAMES = 8
WINDOW_FRAMES = 44


def mel_features(torch, samples):
    """The prototype's blocked mel front-end, unchanged."""
    from torchaudio.functional import resample
    from torchaudio.transforms import MelSpectrogram

    transform = MelSpectrogram(sample_rate=8000, n_fft=2048, hop_length=MEL_HOP, n_mels=128,
                               norm="slaney", mel_scale="slaney", pad_mode="reflect").to(DEVICE)
    frame_count = ((len(samples) + 1) // 2) // MEL_HOP + 1
    features = torch.empty((frame_count, 128), dtype=torch.float32, device="cpu")
    with torch.inference_mode():
        for first in range(0, frame_count, MEL_BLOCK_FRAMES):
            last = min(first + MEL_BLOCK_FRAMES, frame_count)
            lower = max(0, first - MEL_CONTEXT_FRAMES)
            upper = min(len(samples), (last + MEL_CONTEXT_FRAMES) * MEL_HOP * 2)
            excerpt = torch.from_numpy(samples[lower * MEL_HOP * 2:upper].copy()).to(DEVICE)
            mel = transform(resample(excerpt, 16000, 8000))
            offset = first - lower
            features[first:last] = mel[:, offset:offset + last - first].T.cpu()
    reference = 20 * features.max().clamp_min(1e-5).log10()
    return features.clamp_min_(1e-5).log10_().mul_(20).sub_(reference).clamp_min_(-80)


def laughter(request):
    torch, model = STATE["laughter"]
    features = mel_features(torch, read_wave(request["path"]))
    windows = features.unfold(0, WINDOW_FRAMES, 1).permute(0, 2, 1)
    batches = []
    with torch.inference_mode():
        for offset in range(0, len(windows), 64):
            batches.append(model(windows[offset:offset + 64, None].contiguous().to(DEVICE))
                           .flatten().cpu().numpy())
    result = {"shape": save_array(request["out"], np.concatenate(batches))}
    if request.get("features_out"):
        result["features_shape"] = save_array(request["features_out"], features.numpy())
    return result


LOADERS = {"asr": load_asr, "speaker": load_speaker, "events": load_events, "laughter": load_laughter}
OPERATIONS = {"transcribe": transcribe, "embed": embed, "events": events, "laughter": laughter}


def handle(request):
    operation = request["op"]
    if operation == "load":
        LOADERS[request["model"]]()
        return {}
    if operation == "unload":
        STATE.pop(request["model"], None)
        import gc

        gc.collect()
        if "torch" in sys.modules:
            sys.modules["torch"].cuda.empty_cache()
        return {}
    if operation == "ping":
        return {"pid": os.getpid()}
    return OPERATIONS[operation](request)


def main():
    stdout = sys.stdout
    sys.stdout = sys.stderr  # libraries must not write into the protocol stream
    print(json.dumps({"ready": True, "pid": os.getpid()}), file=stdout, flush=True)
    for line in sys.stdin:
        if not line.strip():
            continue
        request = json.loads(line)
        if request["op"] == "quit":
            break
        started = time.perf_counter()
        try:
            reply = {"ok": True, **handle(request)}
        except Exception as error:  # reported to the driver, which stops the sequence
            reply = {"ok": False, "error": f"{type(error).__name__}: {error}"}
        reply["seconds"] = round(time.perf_counter() - started, 4)
        print(json.dumps(reply), file=stdout, flush=True)


if __name__ == "__main__":
    main()
