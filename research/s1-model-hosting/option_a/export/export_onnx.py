"""Export option A's ONNX models from option B's exact weights, and check them.

Usage (option B's venv): python export_onnx.py <models store> <fixtures root> <out report.json>

Writes <store>/onnx/:
- ecapa.onnx            audio [1, N] 16 kHz -> L2-normalised embedding [1, 192]
                        (SpeechBrain Fbank + sentence mean norm + ECAPA-TDNN in one graph)
- ast_fbank.onnx        audio [1, N] -> AST input [1, 1024, 128] (Kaldi fbank, pad, normalise)
- ast.onnx              AST input [B, 1024, 128] -> logits [B, 527]
- laughter_mel.onnx     audio [1, N] -> mel power [T, 128] (resample to 8 kHz + mel)
- laughter_resnet.onnx  windows [B, 1, 44, 128] -> probability [B, 1]

torch.stft and torch.fft are not used inside the graphs: the transforms are written as
convolutions/matrix products with fixed DFT bases, which export to plain ONNX operators
that DirectML runs. Every front-end is checked against the original implementation on
fixture audio, and every ONNX file against PyTorch with ONNX Runtime (CPU).
"""

import json
import math
import sys
import time
import wave
from pathlib import Path

import numpy as np
import torch
from torch import nn
from torch.nn import functional as F

torch.set_grad_enabled(False)
OPSET = 17


def read_wave(path):
    with wave.open(str(path), "rb") as handle:
        data = handle.readframes(handle.getnframes())
    return np.frombuffer(data, dtype="<i2").astype("float32") / 32768.0


def dft_basis(n_fft, length, window, bins):
    """Real and imaginary DFT kernels of `length` samples for `bins` frequencies of n_fft."""
    n = torch.arange(length, dtype=torch.float64)
    k = torch.arange(bins, dtype=torch.float64)
    angle = 2 * math.pi * k[:, None] * n[None, :] / n_fft
    w = window.to(torch.float64)[None, :]
    return (torch.cos(angle) * w).float(), (-torch.sin(angle) * w).float()


# ------------------------------------------------------------------ ECAPA
class ConvStft(nn.Module):
    """torch.stft(center=True, onesided) as SpeechBrain returns it: [B, T, F, 2]."""

    def __init__(self, stft):
        super().__init__()
        assert stft.win_length == stft.n_fft and stft.center and not stft.normalized_stft
        self.pad = stft.n_fft // 2
        self.pad_mode = stft.pad_mode
        self.hop = stft.hop_length
        real, imag = dft_basis(stft.n_fft, stft.n_fft, stft.window, stft.n_fft // 2 + 1)
        self.register_buffer("kernel", torch.cat([real, imag])[:, None, :])
        self.bins = stft.n_fft // 2 + 1

    def forward(self, wav):
        x = F.pad(wav[:, None, :], (self.pad, self.pad), mode=self.pad_mode)
        out = F.conv1d(x, self.kernel, stride=self.hop)  # [B, 2F, T]
        real, imag = out[:, :self.bins], out[:, self.bins:]
        return torch.stack([real, imag], dim=-1).transpose(1, 2)  # [B, T, F, 2]


class EcapaGraph(nn.Module):
    def __init__(self, classifier):
        super().__init__()
        features = classifier.mods.compute_features
        self.stft = ConvStft(features.compute_STFT)
        self.fbanks = features.compute_fbanks
        self.model = classifier.mods.embedding_model

    def features(self, wav):
        stft = self.stft(wav)
        mag = stft.pow(2).sum(-1)  # spectral_magnitude(power=1)
        feats = self.fbanks(mag)
        return feats - feats.mean(dim=1, keepdim=True)  # sentence norm, full length, no std

    def forward(self, wav):
        emb = self.model(self.features(wav)).reshape(1, -1)
        return emb / emb.norm(dim=1, keepdim=True).clamp_min(1e-8)


def load_ecapa(store):
    from hyperpyyaml import load_hyperpyyaml
    from speechbrain.inference.speaker import EncoderClassifier

    path = store / "speaker-ecapa"
    with (path / "hyperparams.yaml").open(encoding="utf-8") as handle:
        hparams = load_hyperpyyaml(handle, {"pretrained_path": str(path)})
    hparams["pretrainer"].set_collect_in(path)
    hparams["pretrainer"].load_collected()
    return EncoderClassifier(hparams["modules"], hparams, run_opts={"device": "cpu"}).eval()


# ------------------------------------------------------------------ AST
class KaldiFbank(nn.Module):
    """torchaudio.compliance.kaldi.fbank with ASTFeatureExtractor's arguments, then the
    extractor's pad/truncate to 1024 frames and normalisation."""

    def __init__(self, mean, std, max_length=1024):
        super().__init__()
        from torchaudio.compliance.kaldi import get_mel_banks

        size, shift, padded = 400, 160, 512
        self.shift = shift
        self.register_buffer("framer", torch.eye(size)[:, None, :])
        window = torch.hann_window(size, periodic=False)
        real, imag = dft_basis(padded, size, window, padded // 2 + 1)
        self.register_buffer("real", real.T.contiguous())
        self.register_buffer("imag", imag.T.contiguous())
        banks, _ = get_mel_banks(128, padded, 16000.0, 20.0, 0.0, 100.0, -500.0, 1.0)
        banks = F.pad(banks, (0, 1), mode="constant", value=0)  # [128, 257]
        self.register_buffer("banks", banks.T.contiguous())
        self.register_buffer("filler", torch.zeros(max_length, 128))
        self.max_length = max_length
        self.mean, self.std = mean, std
        self.eps = torch.finfo(torch.float).eps

    def fbank(self, wav):
        frames = F.conv1d(wav[:, None, :], self.framer, stride=self.shift)[0].T  # [m, 400]
        frames = frames - frames.mean(dim=1, keepdim=True)
        previous = torch.cat([frames[:, :1], frames[:, :-1]], dim=1)
        frames = frames - 0.97 * previous
        power = (frames @ self.real).pow(2) + (frames @ self.imag).pow(2)
        return (power @ self.banks).clamp_min(self.eps).log()

    def forward(self, wav):
        feats = torch.cat([self.fbank(wav), self.filler], dim=0)[:self.max_length]
        return ((feats - self.mean) / (self.std * 2))[None]


class AstLogits(nn.Module):
    def __init__(self, model):
        super().__init__()
        self.model = model

    def forward(self, input_values):
        return self.model(input_values=input_values).logits


# ------------------------------------------------------------------ laughter
class LaughterMel(nn.Module):
    """torchaudio resample(16000 -> 8000) + MelSpectrogram(8000, 2048, hop 186, 128 slaney),
    on the whole signal (the prototype computes the same grid in overlapping blocks)."""

    def __init__(self):
        super().__init__()
        from torchaudio.functional import melscale_fbanks
        from torchaudio.functional.functional import _get_sinc_resample_kernel

        # Frequencies before the GCD reduction, which the function applies itself.
        kernel, width = _get_sinc_resample_kernel(16000, 8000, 8000, 6, 0.99, "sinc_interp_hann", None,
                                                  torch.device("cpu"), torch.float32)
        self.register_buffer("resampler", kernel)
        self.width = width
        real, imag = dft_basis(2048, 2048, torch.hann_window(2048), 1025)
        self.register_buffer("kernel", torch.cat([real, imag])[:, None, :])
        self.register_buffer("banks", melscale_fbanks(1025, 0.0, 4000.0, 128, 8000, "slaney", "slaney"))

    def forward(self, wav):
        length = wav.shape[1]
        x = F.pad(wav, (self.width, self.width + 2))
        audio = F.conv1d(x[:, None, :], self.resampler, stride=2).reshape(1, -1)
        audio = audio[:, :(length + 1) // 2]
        x = F.pad(audio[:, None, :], (1024, 1024), mode="reflect")
        out = F.conv1d(x, self.kernel, stride=186)[0]  # [2050, T]
        power = out[:1025].pow(2) + out[1025:].pow(2)
        return power.T @ self.banks  # [T, 128]


def load_laughter(store):
    sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "option_b"))
    import os

    os.environ.setdefault("S1_MODELS", str(store))
    import server

    server.DEVICE = "cpu"
    server.load_laughter()
    return server, server.STATE["laughter"][1]


# ------------------------------------------------------------------ helpers
def export(module, args, path, names_in, names_out, dynamic):
    torch.onnx.export(module, args, str(path), input_names=names_in, output_names=names_out,
                      dynamic_axes=dynamic, opset_version=OPSET, dynamo=False,
                      do_constant_folding=True)


def ort_run(path, feeds):
    import onnxruntime as ort

    session = ort.InferenceSession(str(path), providers=["CPUExecutionProvider"])
    return session.run(None, feeds)[0]


def max_diff(a, b):
    return float(np.max(np.abs(np.asarray(a, dtype=np.float64) - np.asarray(b, dtype=np.float64))))


def main(store, fixtures, report_path):
    store, fixtures = Path(store), Path(fixtures)
    out = store / "onnx"
    out.mkdir(parents=True, exist_ok=True)
    manifest = json.loads((fixtures / "manifest.json").read_text(encoding="utf-8"))
    clips = [fixtures / c["file"] for c in manifest["clips"][::15]]  # 12 clips, all characters
    excerpt = read_wave(fixtures / manifest["excerpts"][0]["file"])[:16000 * 30]
    report = {"opset": OPSET, "torch": torch.__version__, "checks": {}}

    # ECAPA ------------------------------------------------------------
    classifier = load_ecapa(store)
    graph = EcapaGraph(classifier).eval()
    feature_diff, embed_cos = [], []
    for clip in clips:
        wav = torch.from_numpy(read_wave(clip))[None]
        reference = classifier.mods.compute_features(wav)
        reference = classifier.mods.mean_var_norm(reference, torch.ones(1))
        feature_diff.append(max_diff(graph.features(wav), reference))
        ref = classifier.encode_batch(wav).reshape(-1)
        ref = ref / ref.norm()
        embed_cos.append(float((graph(wav).reshape(-1) * ref).sum()))
    path = out / "ecapa.onnx"
    sample = torch.from_numpy(read_wave(clips[0]))[None]
    export(graph, (sample,), path, ["audio"], ["embedding"], {"audio": {1: "samples"}})
    onnx_cos = []
    for clip in clips:
        wav = read_wave(clip)[None]
        onnx_cos.append(float((ort_run(path, {"audio": wav})[0] *
                               graph(torch.from_numpy(wav)).numpy()[0]).sum()))
    report["checks"]["ecapa"] = {
        "feature_max_abs_diff_vs_speechbrain": max(feature_diff),
        "embedding_min_cosine_torch_graph_vs_speechbrain": min(embed_cos),
        "embedding_min_cosine_onnx_vs_torch_graph": min(onnx_cos),
        "bytes": path.stat().st_size,
    }
    print("ecapa", report["checks"]["ecapa"], flush=True)

    # AST --------------------------------------------------------------
    from transformers import ASTFeatureExtractor, ASTForAudioClassification

    processor = ASTFeatureExtractor.from_pretrained(str(store / "events-ast"), local_files_only=True)
    ast = ASTForAudioClassification.from_pretrained(str(store / "events-ast"), local_files_only=True,
                                                    attn_implementation="eager").eval()
    fbank = KaldiFbank(processor.mean, processor.std).eval()
    diffs = []
    for audio in [read_wave(c) for c in clips] + [excerpt[:16000 * 12]]:
        reference = processor([audio], sampling_rate=16000, return_tensors="pt")["input_values"]
        diffs.append(max_diff(fbank(torch.from_numpy(audio)[None]), reference))
    path_fbank = out / "ast_fbank.onnx"
    export(fbank, (torch.from_numpy(read_wave(clips[0]))[None],), path_fbank, ["audio"],
           ["input_values"], {"audio": {1: "samples"}})
    path_ast = out / "ast.onnx"
    batch = torch.cat([fbank(torch.from_numpy(read_wave(c))[None]) for c in clips[:2]])
    export(AstLogits(ast), (batch,), path_ast, ["input_values"], ["logits"],
           {"input_values": {0: "batch"}, "logits": {0: "batch"}})
    onnx_fbank = max(max_diff(ort_run(path_fbank, {"audio": read_wave(c)[None]}),
                              fbank(torch.from_numpy(read_wave(c))[None])) for c in clips)
    torch_scores = torch.sigmoid(AstLogits(ast)(batch)).numpy()
    onnx_scores = 1 / (1 + np.exp(-ort_run(path_ast, {"input_values": batch.numpy()})))
    report["checks"]["ast"] = {
        "fbank_max_abs_diff_vs_extractor": max(diffs),
        "fbank_max_abs_diff_onnx_vs_torch": onnx_fbank,
        "score_max_abs_diff_onnx_vs_torch": max_diff(onnx_scores, torch_scores),
        "bytes": path_ast.stat().st_size + path_fbank.stat().st_size,
    }
    print("ast", report["checks"]["ast"], flush=True)

    # laughter ---------------------------------------------------------
    server, resnet = load_laughter(store)
    mel = LaughterMel().eval()
    audio = excerpt
    reference = server.mel_features(torch, audio.copy())  # prototype (blocked, dB-normalised)
    power = mel(torch.from_numpy(audio)[None])
    ref_db = 20 * power.max().clamp_min(1e-5).log10()
    ours = power.clamp_min(1e-5).log10().mul(20).sub(ref_db).clamp_min(-80)
    path_mel = out / "laughter_mel.onnx"
    export(mel, (torch.from_numpy(audio[:16000 * 5])[None],), path_mel, ["audio"], ["mel"],
           {"audio": {1: "samples"}, "mel": {0: "frames"}})
    path_resnet = out / "laughter_resnet.onnx"
    windows = reference.unfold(0, 44, 1).permute(0, 2, 1)[:64, None].contiguous()
    export(resnet, (windows,), path_resnet, ["windows"], ["probability"],
           {"windows": {0: "batch"}, "probability": {0: "batch"}})
    onnx_power = ort_run(path_mel, {"audio": audio[None]})
    onnx_prob = ort_run(path_resnet, {"windows": windows.numpy()})
    report["checks"]["laughter"] = {
        "mel_db_max_abs_diff_vs_prototype": max_diff(ours, reference),
        "mel_frames": [int(ours.shape[0]), int(reference.shape[0])],
        "mel_power_max_rel_diff_onnx_vs_torch": float(np.max(np.abs(onnx_power - power.numpy()))
                                                      / max(float(power.max()), 1e-12)),
        "probability_max_abs_diff_onnx_vs_torch": max_diff(onnx_prob, resnet(windows).numpy()),
        "bytes": path_mel.stat().st_size + path_resnet.stat().st_size,
    }
    print("laughter", report["checks"]["laughter"], flush=True)
    report["finished"] = time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())
    Path(report_path).write_text(json.dumps(report, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main(*sys.argv[1:4])
