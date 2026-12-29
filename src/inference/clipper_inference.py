"""CrossVoice Clipper's inference process (D63).

A long-lived child of the Host. One JSON request per stdin line, one JSON reply per stdout
line; diagnostics go to stderr, which the Host writes to a log. The models and calls are the
prototype's (faster-whisper large-v3-turbo, SpeechBrain ECAPA and AST; the prototype's laughter
ResNet, unused since S5 (D96), left in S11.1). Models load from the store named by the
CLIPPER_MODELS environment variable and never touch the network.

Slice S1 implements the engine check («verify»): load each model on the GPU, run it once on
synthetic audio, and release it. Slice S3 adds «detect_language» (D18). Slice S4 adds «transcribe»
(words with their times) and «embed» (voice fingerprints), with one model in GPU memory at a time
and progress lines for long requests. Slice S5 adds «sounds» (AST over a file in sliding windows: the
special-sound groups, speech, music and effects, D96) and «denoise» (MossFormer2_SE_48K on a 48 kHz
clip, D99, D103; its model code is vendored in mossformer2_se/ under Apache-2.0). The Library's editor adds «warm»
(a model loaded ahead of its first request) and hears a cleaned clip's context through «denoise», cleaned in windows
when it is longer than a clip can be. The extraction adds «noise» (how far a clip's voice stands over what is behind it, D313).
The composer adds «scene_fit» and «scene_join» (parts of one scene joined into a line, D317, D320; their work is in scene_joins.py).
«echo» takes the room's echo out of a piece (D318; anvuew's dereverb_room, whose network code is in bs_roformer/ under MIT), with a model
that is only in the store when the option was turned on, so the engine check does not look for it.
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
HERE = Path(__file__).resolve().parent

# S5 (D96, measured in research/s5-extraction): the AudioSet labels that score each special-sound group
# (Groan counts as whimpering, as I heard it), plus speech, and the prototype's music and effects
# labels for the background check (music: any label naming music; effects: its list).
SOUND_GROUPS = {
    "laughter": ["Laughter", "Baby laughter", "Giggle", "Snicker", "Belly laugh", "Chuckle, chortle"],
    "screams": ["Screaming", "Battle cry"],
    "cryingWhimpering": ["Crying, sobbing", "Baby cry, infant cry", "Whimper", "Wail, moan", "Groan"],
    "sighsEffort": ["Sigh", "Grunt"],
}
EFFECT_NAMES = {"sound effect", "explosion", "gunshot, gunfire", "machine gun", "engine", "vehicle", "noise",
                "environmental noise", "wind noise (microphone)", "hubbub, speech noise, speech babble",
                "traffic noise, roadway noise"}
SOUND_COLUMNS = list(SOUND_GROUPS) + ["speech", "music", "effects"]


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
def whisper_class():
    """faster-whisper's WhisperModel, with torch imported first. On Windows CTranslate2 finds cuBLAS
    (cublas64_12.dll) only through the DLL search path; the CUDA libraries are inside the torch wheel,
    and importing torch loads them into the process. Without it, a PC without the CUDA Toolkit on PATH
    fails with «Library cublas64_12.dll is not found» when a fresh process starts with Whisper."""
    torch_module()
    from faster_whisper import WhisperModel

    return WhisperModel


def load_transcription():
    from faster_whisper import BatchedInferencePipeline

    WhisperModel = whisper_class()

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


def load_denoise():
    """MossFormer2_SE_48K (Alibaba ClearerVoice-Studio, Apache-2.0): the vendored network with its
    checkpoint from the store."""
    torch = torch_module()
    if str(HERE) not in sys.path:
        sys.path.insert(0, str(HERE))
    from mossformer2_se.mossformer2_se_wrapper import TestNet

    model = TestNet()
    checkpoint = torch.load(MODELS / "audio" / "denoise" / "last_best_checkpoint.pt", map_location="cpu", weights_only=True)
    state = checkpoint.get("model", checkpoint)
    own = model.state_dict()
    loaded = 0
    for key in own:
        for candidate in (key, "module." + key, "model." + key, "module.model." + key):
            if candidate in state and state[candidate].shape == own[key].shape:
                own[key] = state[candidate]
                loaded += 1
                break
    if loaded != len(own):
        raise RuntimeError(f"MossFormer2 checkpoint: {loaded} of {len(own)} tensors")
    model.load_state_dict(own)
    return model.to(DEVICE).eval()


def run_denoise(model):
    import numpy as np

    out = enhance_48k(model, np.repeat(test_audio(1.0), 3))
    return {"samples": int(len(out))}


def enhance_48k(model, audio):
    """ClearerVoice-Studio's one-pass 48 kHz decoding: Kaldi fbank (60 bins, 40 ms Hamming frames every
    8 ms) with its deltas -> mask -> STFT x mask -> inverse STFT. A frame of silence is added at the end so
    the uncentred STFT reaches the clip's last samples, and removed afterwards."""
    import torchaudio

    torch = torch_module()
    torch.manual_seed(0)
    length = len(audio)
    x = torch.from_numpy(audio.astype("float32")) * 32768.0
    x = torch.cat([x, torch.zeros(1920)])
    with torch.inference_mode():
        fbank = torchaudio.compliance.kaldi.fbank(x.unsqueeze(0), dither=1.0, frame_length=40.0, frame_shift=8.0,
                                                  num_mel_bins=60, sample_frequency=48000, window_type="hamming")
        tr = fbank.transpose(0, 1)
        d1 = torchaudio.functional.compute_deltas(tr)
        d2 = torchaudio.functional.compute_deltas(d1)
        features = torch.cat([fbank, d1.transpose(0, 1), d2.transpose(0, 1)], dim=1).unsqueeze(0).to(DEVICE)
        mask = model(features)[-1]
        window = torch.hamming_window(1920, periodic=False, device=DEVICE)
        spectrum = torch.stft(x.to(DEVICE), 1920, 384, 1920, center=False, window=window, return_complex=True)
        masked = spectrum * mask.permute(2, 1, 0)[:, :, 0]
        out = torch.istft(masked, n_fft=1920, hop_length=384, win_length=1920, window=window, center=False, length=len(x))
    return (out[:length] / 32768.0).float().cpu().numpy()


# The bands of anvuew's dereverb_room, in STFT bins, as its configuration gives them.
ECHO_BANDS = (2, 2, 2, 2, 2, 2, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 5, 5, 5, 5,
              6, 6, 6, 6, 7, 7, 7, 8, 8, 8, 9, 9, 10, 10, 11, 12, 13, 14, 15, 16,
              17, 18, 19, 20, 21, 22, 23, 24, 25, 27, 29, 31, 33, 35, 37, 39, 41, 43, 45, 48,
              52, 57, 64)
ECHO_RATE = 44100
ECHO_WINDOW = 384000


def load_echo():
    """D318: dereverb_room (BS-RoFormer, one channel at 44.1 kHz), its weights only: no pickled code is run."""
    torch = torch_module()
    if str(HERE) not in sys.path:
        sys.path.insert(0, str(HERE))
    from bs_roformer.bs_roformer import BSRoformer

    model = BSRoformer(dim=128, depth=16, heads=8, dim_head=16, freqs_per_bands=ECHO_BANDS, mask_estimator_depth=3)
    state = torch.load(MODELS / "audio" / "echo" / "dereverb_room_anvuew_sdr_13.7432.ckpt", map_location="cpu", weights_only=True)
    model.load_state_dict(state.get("state_dict", state), strict=True)
    return model.to(DEVICE).eval()


def remove_echo(model, audio):
    """48 kHz samples without the room's echo: windows of 8.7 s at the model's 44.1 kHz, half over each other. Up to that length the piece
    goes in the middle of one window."""
    import numpy as np
    import torchaudio

    torch = torch_module()
    change = lambda x, a, b: torchaudio.functional.resample(x, a, b, lowpass_filter_width=64, rolloff=0.98)
    samples = change(torch.from_numpy(np.asarray(audio, dtype="float32")), 48000, ECHO_RATE)
    count, half = len(samples), ECHO_WINDOW // 2
    length = max(ECHO_WINDOW, int(np.ceil(max(0, count - ECHO_WINDOW) / half)) * half + ECHO_WINDOW)
    offset = (length - count) // 2 if count < ECHO_WINDOW else 0
    padded = torch.zeros(length)
    padded[offset:offset + count] = samples
    window = torch.hann_window(ECHO_WINDOW, periodic=True) + 1e-4
    out, weight = torch.zeros(length), torch.zeros(length)
    for start in range(0, length - ECHO_WINDOW + 1, half):
        with torch.inference_mode(), torch.autocast(DEVICE, dtype=torch.float16):
            piece = model(padded[start:start + ECHO_WINDOW].unsqueeze(0).to(DEVICE))[0]
        out[start:start + ECHO_WINDOW] += piece.float().cpu() * window
        weight[start:start + ECHO_WINDOW] += window
    result = change((out / weight)[offset:offset + count], ECHO_RATE, 48000).numpy()
    return np.pad(result, (0, max(0, len(audio) - len(result))))[:len(audio)]


MODEL_LOADERS = {
    "transcription": (load_transcription, run_transcription),
    "voices": (load_voices, run_voices),
    "sounds": (load_sounds, run_sounds),
    "denoise": (load_denoise, run_denoise),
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
    for the language model (D62). The two that clean the same piece one after the other stay together (D318): their weights are
    small, and they never run at once."""
    if name not in _loaded:
        for other in list(_loaded):
            if {name, other} != {"denoise", "echo"}:
                del _loaded[other]
        release()
        if name == "transcription":
            _loaded[name] = whisper_class()(str(MODELS / "audio" / "transcription"), device=DEVICE, compute_type="float16",
                                         local_files_only=True)
        elif name == "voices":
            _loaded[name] = load_voices()
        elif name == "sounds":
            _loaded[name] = load_sounds()
        elif name == "denoise":
            _loaded[name] = load_denoise()
        elif name == "echo":
            _loaded[name] = load_echo()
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
    splits the words into phrases. Progress lines carry the request's id while it runs.

    D312: with «windows» (seconds), only those stretches are transcribed, without the voice detector: the Host asks for the ones
    left without words, and keeps of the answer only what passes its rules."""
    audio = read_wav(request["wav"])
    duration = max(len(audio) / SAMPLE_RATE, 0.001)
    from faster_whisper import BatchedInferencePipeline

    runner = BatchedInferencePipeline(model=whisper_model())
    windows = request.get("windows")
    if windows is None:
        only = {"vad_filter": True}
    else:
        spans = [{"start": max(0.0, float(start)), "end": min(duration, float(end))} for start, end in windows]
        spans = [span for span in spans if span["end"] > span["start"]]
        if not spans:
            return {"language": request.get("language"), "duration": round(duration, 3), "segments": []}
        only = {"vad_filter": False, "clip_timestamps": spans}
    segments, info = runner.transcribe(audio, language=request.get("language"), task="transcribe", batch_size=8, beam_size=5,
                                       word_timestamps=True, condition_on_previous_text=False, **only)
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


def sounds(request):
    """S5 preparation (D96): AST over a 16 kHz WAV in windows of «window» seconds moved by «hop», in
    batches. Per window, the four special-sound groups (the highest of each group's labels), speech, music
    and effects, rounded to three decimals. The Host finds the special sounds where no words were heard."""
    import numpy as np

    torch = torch_module()
    processor, model = use_model("sounds")
    audio = read_wav(request["wav"])
    window, hop = float(request.get("window", 2.0)), float(request.get("hop", 1.0))
    size, step = int(window * SAMPLE_RATE), int(hop * SAMPLE_RATE)
    starts = list(range(0, max(len(audio) - size, 0) + 1, step)) if len(audio) else []
    labels = {name: int(i) for i, name in model.config.id2label.items()}
    columns = [[labels[name] for name in names] for names in SOUND_GROUPS.values()]
    columns.append([labels["Speech"]])
    columns.append([int(i) for i, name in model.config.id2label.items() if "music" in name.lower()])
    columns.append([int(i) for i, name in model.config.id2label.items() if name.lower() in EFFECT_NAMES])
    rows, last = [], 0.0
    with torch.inference_mode():
        for offset in range(0, len(starts), 32):
            pieces = [np.ascontiguousarray(audio[s:s + size]) for s in starts[offset:offset + 32]]
            inputs = processor(pieces, sampling_rate=SAMPLE_RATE, return_tensors="pt")
            raw = model(**inputs.to(DEVICE)).logits.sigmoid()
            values = torch.stack([raw[:, ix].max(dim=1).values for ix in columns], dim=1).cpu().numpy()
            rows.extend([[round(float(v), 3) for v in row] for row in values])
            fraction = min(1.0, (offset + len(pieces)) / max(len(starts), 1))
            if fraction - last >= 0.05:
                last = fraction
                progress(request, fraction)
    return {"window": window, "hop": hop, "columns": SOUND_COLUMNS, "scores": rows}


# A clip is at most 30 s with its cleaning context; the Library's editor hears up to two minutes of a cleaned clip's context.
# Longer audio is cleaned in windows of this length that overlap by a second and are crossfaded there, so the card never holds
# more than a clip's worth and nothing in a clip's length changes.
DENOISE_WINDOW = 32 * 48000
DENOISE_OVERLAP = 48000


def enhance_long(model, audio):
    """One pass up to a clip's length, as extraction and a save clean; longer audio in overlapping windows with a linear
    crossfade over each overlap."""
    import numpy as np

    if len(audio) <= DENOISE_WINDOW:
        return enhance_48k(model, audio)
    out = np.zeros(len(audio), dtype="float32")
    step = DENOISE_WINDOW - DENOISE_OVERLAP
    start = 0
    while True:
        end = min(start + DENOISE_WINDOW, len(audio))
        piece = enhance_48k(model, audio[start:end])
        if start == 0:
            out[:end] = piece
        else:
            fade = np.linspace(0.0, 1.0, DENOISE_OVERLAP, dtype="float32")
            out[start:start + DENOISE_OVERLAP] = out[start:start + DENOISE_OVERLAP] * (1.0 - fade) + piece[:DENOISE_OVERLAP] * fade
            out[start + DENOISE_OVERLAP:end] = piece[DENOISE_OVERLAP:]
        if end == len(audio):
            return out
        start += step


def denoise(request):
    """S5 (D99, D103): cleans a 48 kHz mono WAV with MossFormer2_SE_48K into another WAV."""
    import soundfile

    audio, rate = soundfile.read(request["input"], dtype="float32", always_2d=True)
    if rate != 48000:
        raise ValueError(f"{request['input']}: {rate} Hz, expected 48000")
    out = enhance_long(use_model("denoise"), audio[:, 0] if audio.shape[1] == 1 else audio.mean(axis=1))
    soundfile.write(request["output"], out, 48000, subtype="FLOAT")
    return {"samples": int(len(out))}


def echo(request):
    """D318: takes the room's echo out of a 48 kHz WAV and writes the stretch «keep» (seconds) of it: the model hears the scene around a
    clip, the noise reduction and the clip do not."""
    import numpy as np
    import soundfile

    audio, rate = soundfile.read(request["input"], dtype="float32", always_2d=True)
    if rate != 48000:
        raise ValueError(f"{request['input']}: {rate} Hz, expected 48000")
    out = remove_echo(use_model("echo"), audio.mean(axis=1))
    start, end = (min(max(int(round(at * 48000)), 0), len(out)) for at in request["keep"])
    out = np.asarray(out[start:end], dtype="float32")
    soundfile.write(request["output"], out, 48000, subtype="FLOAT")
    return {"samples": int(len(out))}


def scene_joins():
    if str(HERE) not in sys.path:
        sys.path.insert(0, str(HERE))
    import scene_joins as module

    return module


def clip_cuts():
    if str(HERE) not in sys.path:
        sys.path.insert(0, str(HERE))
    import clip_cuts as module

    return module


def read_48k(path):
    import soundfile

    audio, rate = soundfile.read(path, dtype="float32", always_2d=True)
    if rate != 48000:
        raise ValueError(f"{path}: {rate} Hz, expected 48000")
    return audio.mean(axis=1)


def edges(request):
    """D322: where a clip starts and ends in a 48 kHz WAV of its phrase and what is around it, in seconds, and whether either edge may hold a
    bit of something else. No model."""
    start, end, doubtful = clip_cuts().edges(read_48k(request["audio"]), request["first"], request["last"], request.get("previous"), request.get("next"))
    return {"start": round(start, 4), "end": round(end, 4), "doubtful": doubtful}


def listen(request):
    """D322: the clips that may hold a bit of something else or miss some of their own, each heard alone: the edges each is left with, in
    seconds."""
    import numpy as np
    from scipy.signal import resample_poly

    model = whisper_model()

    def hear(audio):
        # A tenth of a second of silence on each side: a word right at the edge is heard.
        low = np.pad(resample_poly(audio, 1, 3).astype("float32"), 1600)
        segments, _ = model.transcribe(low, language=request.get("language"), beam_size=5, temperature=0, condition_on_previous_text=False)
        return "".join(segment.text for segment in segments)

    result = []
    for index, clip in enumerate(request["clips"]):
        start, end = clip_cuts().listen(read_48k(clip["audio"]), clip["start"], clip["end"], clip["first"], clip["last"], clip["text"],
                                        clip.get("before") or "", clip.get("after") or "", hear, clip.get("previous"), clip.get("next"))
        result.append([round(start, 4), round(end, 4)])
        progress(request, (index + 1) / len(request["clips"]))
    return {"clips": result}


def scene_fit(request):
    """D317: how alike the parts of each possible join of a file sound, and where in a shared word they are most alike. No model."""
    return scene_joins().fit(request)


def scene_join(request):
    """D317: one line from two parts or more of one scene, cleaned in one go and written as a 48 kHz WAV, with what the Host judges it by. With «echo»,
    the scene loses its room first (D318)."""
    import soundfile

    model = use_model("denoise")
    line, details = scene_joins().join(request, lambda audio: enhance_long(model, audio),
                                         (lambda audio: remove_echo(use_model("echo"), audio)) if request.get("echo") else None)
    soundfile.write(request["output"], line.astype("float32"), 48000, subtype="FLOAT")
    return {"samples": int(len(line)), **details}


NOISE_FRAME = 0.02


def noise(request):
    """D313: for each span of an audio file (seconds), how far the voice stands over what is behind it, in dB: the level of
    its loud frames of 20 ms (the 90th percentile) over the level of its quiet ones (the 10th), which are the pauses of a clip
    and its edges. None for a span too short to tell. No model: the Host decides what is noisy."""
    import numpy as np
    import soundfile

    result = []
    with soundfile.SoundFile(request["audio"]) as audio:
        rate, size = audio.samplerate, int(audio.samplerate * NOISE_FRAME)
        for start, end in request["spans"]:
            first = min(max(int(start * rate), 0), audio.frames)
            audio.seek(first)
            piece = audio.read(max(int(end * rate) - first, 0), dtype="float32", always_2d=True).mean(axis=1)
            count = len(piece) // size
            if count < 5:
                result.append(None)
                continue
            power = np.mean(np.square(piece[:count * size].reshape(count, size)), axis=1)
            low, high = np.percentile(10 * np.log10(power + 1e-12), [10, 90])
            result.append(round(float(high - low), 2))
    return {"over": result}


def warm(request):
    """The Library's editor shows a cleaned clip: its model is loaded now and run once on a second of test audio, so a save or a
    cleaned listen does not wait for it (the first pass after a load also sets up the card's kernels: about 2 s more, measured
    2026-12-22). A model already loaded is left as it is."""
    name = request["model"]
    if name not in MODEL_LOADERS:
        raise ValueError(f"unknown model {name}")
    fresh = name not in _loaded
    handle = use_model(name)
    if fresh:
        MODEL_LOADERS[name][1](handle)
    return {"loaded": fresh}


_protocol = None


def progress(request, fraction):
    """A progress line for a running request: it carries the request's id and no «ok»."""
    if _protocol is not None and "id" in request:
        print(json.dumps({"id": request["id"], "progress": round(fraction, 3)}), file=_protocol, flush=True)


OPERATIONS = {"verify": verify, "detect_language": detect_language, "transcribe": transcribe, "embed": embed,
              "sounds": sounds, "denoise": denoise, "echo": echo, "noise": noise, "edges": edges, "listen": listen,
              "scene_fit": scene_fit, "scene_join": scene_join, "warm": warm,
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
