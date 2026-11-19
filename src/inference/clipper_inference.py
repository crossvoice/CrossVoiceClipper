"""CrossVoice Clipper's inference process (D63).

A long-lived child of the Host. One JSON request per stdin line, one JSON reply per stdout
line; diagnostics go to stderr, which the Host writes to a log. The models and calls are the
prototype's (faster-whisper large-v3-turbo, SpeechBrain ECAPA, AST and the laughter ResNet
adapted from jrgillick/laughter-detection, MIT). Models load from the store named by the
CLIPPER_MODELS environment variable and never touch the network.

Slice S1 implements the engine check («verify»): load each model on the GPU, run it once on
synthetic audio, and release it. Slice S3 adds «detect_language» (D18). Slice S4 adds «transcribe»
(words with their times) and «embed» (voice fingerprints), with one model in GPU memory at a time
and progress lines for long requests. Later slices add the other processing operations.
"""

import gc
import json
import os
import sys
import time
from pathlib import Path

PROTOCOL = 1
MODELS = Path(os.environ.get("CLIPPER_MODELS", "."))
DEVICE = "cuda"
SAMPLE_RATE = 16000


def torch_module():
    import torch

    torch.backends.cudnn.benchmark = False
    return torch


def test_audio(seconds=2.0):
    import numpy as np

    t = np.arange(int(SAMPLE_RATE * seconds), dtype="float32") / SAMPLE_RATE
    tone = 0.2 * np.sin(2 * np.pi * 220 * t) * (1 + 0.5 * np.sin(2 * np.pi * 3 * t))
    noise = np.random.default_rng(1).normal(0, 0.01, t.shape).astype("float32")
    return (tone + noise).astype("float32")


# ------------------------------------------------------------------ models
def load_transcription():
    from faster_whisper import BatchedInferencePipeline, WhisperModel

    model = WhisperModel(str(MODELS / "audio" / "transcription"), device=DEVICE, compute_type="float16",
                         local_files_only=True)
    return model, BatchedInferencePipeline(model=model)


def run_transcription(handle):
    _, runner = handle
    segments, info = runner.transcribe(test_audio(), language="en", task="transcribe", batch_size=8, beam_size=5,
                                       word_timestamps=True, vad_filter=False, condition_on_previous_text=False)
    list(segments)
    return {"language": info.language}


def load_voices():
    torch_module()
    from hyperpyyaml import load_hyperpyyaml
    from speechbrain.inference.speaker import EncoderClassifier

    path = MODELS / "audio" / "voices"
    with (path / "hyperparams.yaml").open(encoding="utf-8") as handle:
        hparams = load_hyperpyyaml(handle, {"pretrained_path": str(path)})
    hparams["pretrainer"].set_collect_in(path)
    hparams["pretrainer"].load_collected()
    return EncoderClassifier(hparams["modules"], hparams, run_opts={"device": DEVICE})


def run_voices(model):
    torch = torch_module()
    with torch.inference_mode():
        value = model.encode_batch(torch.from_numpy(test_audio()).unsqueeze(0))
    return {"dimensions": int(value.numel())}


def load_sounds():
    torch_module()
    from transformers import ASTFeatureExtractor, ASTForAudioClassification

    path = str(MODELS / "audio" / "sounds" / "ast")
    processor = ASTFeatureExtractor.from_pretrained(path, local_files_only=True)
    model = ASTForAudioClassification.from_pretrained(path, local_files_only=True).to(DEVICE).eval()
    return processor, model


def run_sounds(handle):
    torch = torch_module()
    processor, model = handle
    inputs = processor([test_audio()], sampling_rate=SAMPLE_RATE, return_tensors="pt")
    with torch.inference_mode():
        scores = model(**inputs.to(DEVICE)).logits.sigmoid()
    return {"labels": int(scores.shape[-1])}


def laughter_network(torch):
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

    return LaughterResNet()


def load_laughter():
    import numpy as np

    torch = torch_module()
    checkpoint = MODELS / "audio" / "sounds" / "laughter" / "best.pth.tar"
    # The original checkpoint holds one NumPy scalar in its training metadata; the restricted
    # loader allows only these numeric types, as in the prototype.
    with torch.serialization.safe_globals([
        (np._core.multiarray.scalar, "numpy.core.multiarray.scalar"), np.dtype, np.dtypes.Float64DType,
    ]):
        state = torch.load(checkpoint, map_location="cpu", weights_only=True)["state_dict"]
    model = laughter_network(torch)
    model.load_state_dict({key: value.contiguous() for key, value in state.items()})
    return model.to(DEVICE).eval()


def run_laughter(model):
    torch = torch_module()
    with torch.inference_mode():
        value = model(torch.zeros((4, 1, 44, 128), device=DEVICE))
    return {"windows": int(value.shape[0])}


MODEL_LOADERS = {
    "transcription": (load_transcription, run_transcription),
    "voices": (load_voices, run_voices),
    "sounds": (load_sounds, run_sounds),
    "laughter": (load_laughter, run_laughter),
}


# ------------------------------------------------------------------ operations
def release():
    gc.collect()
    if "torch" in sys.modules:
        sys.modules["torch"].cuda.empty_cache()


def verify(_request):
    """The engine check: CUDA works and every audio model loads and runs on the GPU."""
    torch = torch_module()
    if not torch.cuda.is_available():
        raise RuntimeError("CUDA is not available to PyTorch")
    _loaded.clear()
    release()
    properties = torch.cuda.get_device_properties(0)
    result = {
        "torch": torch.__version__, "cuda": torch.version.cuda, "device": properties.name,
        "gpu_memory_bytes": int(properties.total_memory), "models": {},
    }
    for name, (load, run) in MODEL_LOADERS.items():
        started = time.perf_counter()
        handle = load()
        loaded = time.perf_counter()
        details = run(handle)
        torch.cuda.synchronize()
        peak = int(torch.cuda.max_memory_allocated())
        del handle
        release()
        torch.cuda.reset_peak_memory_stats()
        result["models"][name] = {"load_seconds": round(loaded - started, 2),
                                  "run_seconds": round(time.perf_counter() - loaded, 2),
                                  "peak_allocated_bytes": peak, **details}
    return result


_loaded = {}


def use_model(name):
    """One model in GPU memory at a time (S4): asking for another releases the one loaded, so the
    transcription model and the voice model never wait side by side, and an 8 GB card keeps room
    for the language model (D62)."""
    if name not in _loaded:
        for other in list(_loaded):
            del _loaded[other]
        release()
        if name == "transcription":
            from faster_whisper import WhisperModel

            _loaded[name] = WhisperModel(str(MODELS / "audio" / "transcription"), device=DEVICE, compute_type="float16",
                                         local_files_only=True)
        elif name == "voices":
            _loaded[name] = load_voices()
        else:
            raise ValueError(f"unknown model {name}")
    return _loaded[name]


def whisper_model():
    return use_model("transcription")


def read_wav(path):
    """A 16 kHz mono WAV written by the Host with FFmpeg, as float32 samples."""
    import soundfile

    audio, rate = soundfile.read(path, dtype="float32", always_2d=True)
    if rate != SAMPLE_RATE:
        raise ValueError(f"{path}: {rate} Hz, expected {SAMPLE_RATE}")
    # FFmpeg writes mono: a view, not a copy, so a long file is not held twice in memory.
    return audio[:, 0] if audio.shape[1] == 1 else audio.mean(axis=1)


def detect_language(request):
    """The language of each piece (S3, D18): 16 kHz mono WAV files written by the Host with FFmpeg.
    faster-whisper's own decoder is not used: its 1.2.1 call to av.open passes an argument the
    pinned av 19.0.2 no longer accepts. A piece without speech has no language."""
    model = whisper_model()
    pieces = []
    for path in request["pieces"]:
        audio = read_wav(path)
        try:
            language, probability, _ = model.detect_language(audio=audio, vad_filter=True)
            pieces.append({"language": language, "probability": round(float(probability), 4)})
        except ValueError:  # the VAD found no speech in the piece
            pieces.append({"language": None, "probability": 0.0})
    return {"pieces": pieces}


def transcribe(request):
    """S4 preparation: the words of a file and their times, with the prototype's settings
    (batched large-v3-turbo with its VAD, beam 5, no conditioning on earlier text). The Host
    splits the words into phrases. Progress lines carry the request's id while it runs."""
    audio = read_wav(request["wav"])
    duration = max(len(audio) / SAMPLE_RATE, 0.001)
    from faster_whisper import BatchedInferencePipeline

    runner = BatchedInferencePipeline(model=whisper_model())
    segments, info = runner.transcribe(audio, language=request.get("language"), task="transcribe", batch_size=8, beam_size=5,
                                       word_timestamps=True, vad_filter=True, condition_on_previous_text=False)
    result, last = [], 0.0
    for segment in segments:
        words = [{"start": round(float(w.start), 3), "end": round(float(w.end), 3), "word": w.word,
                  "probability": round(float(w.probability), 4)} for w in (segment.words or [])]
        result.append({"start": round(float(segment.start), 3), "end": round(float(segment.end), 3), "text": segment.text,
                       "avg_logprob": round(float(segment.avg_logprob), 4), "words": words})
        fraction = min(1.0, float(segment.end) / duration)
        if fraction - last >= 0.02:
            last = fraction
            progress(request, fraction)
    return {"language": info.language, "duration": round(duration, 3), "segments": result}


def embed(request):
    """S4 preparation: one L2-normalised voice fingerprint (SpeechBrain ECAPA, 192 values) per span
    of the WAV, as base64 float32. Spans shorter than 0.1 s have none."""
    import base64

    import numpy as np

    torch = torch_module()
    audio = read_wav(request["wav"])
    model = use_model("voices")
    spans = request["spans"]
    result, last = [], 0.0
    with torch.inference_mode():
        for index, (start, end) in enumerate(spans):
            piece = audio[int(start * SAMPLE_RATE):int(end * SAMPLE_RATE)]
            if len(piece) < SAMPLE_RATE // 10:
                result.append(None)
                continue
            value = model.encode_batch(torch.from_numpy(np.ascontiguousarray(piece)).unsqueeze(0)).squeeze().float().cpu().numpy()
            norm = float(np.linalg.norm(value))
            value = (value / norm if norm > 0 else value).astype("<f4")
            result.append(base64.b64encode(value.tobytes()).decode("ascii"))
            fraction = (index + 1) / len(spans)
            if fraction - last >= 0.05:
                last = fraction
                progress(request, fraction)
    return {"embeddings": result}


_protocol = None


def progress(request, fraction):
    """A progress line for a running request: it carries the request's id and no «ok»."""
    if _protocol is not None and "id" in request:
        print(json.dumps({"id": request["id"], "progress": round(fraction, 3)}), file=_protocol, flush=True)


OPERATIONS = {"verify": verify, "detect_language": detect_language, "transcribe": transcribe, "embed": embed,
              "ping": lambda _r: {"pid": os.getpid()}}


def protocol_stream():
    """Keeps the protocol on the original stdout and sends everything else written to fd 1,
    including native libraries' output, to stderr, so nothing can corrupt the JSON lines."""
    protocol = os.fdopen(os.dup(1), "w", encoding="utf-8", buffering=1)
    os.dup2(2, 1)
    sys.stdout = sys.stderr
    return protocol


def main():
    global _protocol
    stdout = protocol_stream()
    _protocol = stdout
    print(json.dumps({"ready": True, "pid": os.getpid(), "protocol": PROTOCOL}), file=stdout, flush=True)
    for line in sys.stdin:
        if not line.strip():
            continue
        started = time.perf_counter()
        request = {}
        try:
            request = json.loads(line)
            if request.get("op") == "quit":
                break
            reply = {"ok": True, **OPERATIONS[request["op"]](request)}
        except Exception as error:  # reported to the Host as a typed failure
            reply = {"ok": False, "error": f"{type(error).__name__}: {error}"}
        # S3: the reply carries its request's id, so the Host never takes a late reply to an
        # abandoned request for the answer to a new one.
        if isinstance(request, dict) and "id" in request:
            reply["id"] = request["id"]
        reply["seconds"] = round(time.perf_counter() - started, 3)
        print(json.dumps(reply), file=stdout, flush=True)


if __name__ == "__main__":
    main()
