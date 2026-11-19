"""CrossVoice Clipper's inference process (D63).

A long-lived child of the Host. One JSON request per stdin line, one JSON reply per stdout
line; diagnostics go to stderr, which the Host writes to a log. The models and calls are the
prototype's (faster-whisper large-v3-turbo, SpeechBrain ECAPA, AST and the laughter ResNet
adapted from jrgillick/laughter-detection, MIT). Models load from the store named by the
CLIPPER_MODELS environment variable and never touch the network.

Slice S1 implements the engine check («verify»): load each model on the GPU, run it once on
synthetic audio, and release it. Slice S3 adds «detect_language» (D18). Later slices add the
other processing operations.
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


_whisper = None


def whisper_model():
    """The transcription model, loaded once and kept while the process lives."""
    global _whisper
    if _whisper is None:
        from faster_whisper import WhisperModel

        _whisper = WhisperModel(str(MODELS / "audio" / "transcription"), device=DEVICE, compute_type="float16",
                                local_files_only=True)
    return _whisper


def detect_language(request):
    """The language of each piece (S3, D18): 16 kHz mono WAV files written by the Host with FFmpeg.
    faster-whisper's own decoder is not used: its 1.2.1 call to av.open passes an argument the
    pinned av 19.0.2 no longer accepts. A piece without speech has no language."""
    import soundfile

    model = whisper_model()
    pieces = []
    for path in request["pieces"]:
        audio, rate = soundfile.read(path, dtype="float32", always_2d=True)
        if rate != SAMPLE_RATE:
            raise ValueError(f"{path}: {rate} Hz, expected {SAMPLE_RATE}")
        try:
            language, probability, _ = model.detect_language(audio=audio.mean(axis=1), vad_filter=True)
            pieces.append({"language": language, "probability": round(float(probability), 4)})
        except ValueError:  # the VAD found no speech in the piece
            pieces.append({"language": None, "probability": 0.0})
    return {"pieces": pieces}


OPERATIONS = {"verify": verify, "detect_language": detect_language, "ping": lambda _r: {"pid": os.getpid()}}


def protocol_stream():
    """Keeps the protocol on the original stdout and sends everything else written to fd 1,
    including native libraries' output, to stderr, so nothing can corrupt the JSON lines."""
    protocol = os.fdopen(os.dup(1), "w", encoding="utf-8", buffering=1)
    os.dup2(2, 1)
    sys.stdout = sys.stderr
    return protocol


def main():
    stdout = protocol_stream()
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
