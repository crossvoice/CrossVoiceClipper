# S1 model-hosting measurement

Measurement tooling for slice S1 (D42): the two model-hosting options are run on the same
fixtures and compared. This folder is research, not product code, and is not part of
`CrossVoiceClipper.slnx`. The report and the result live in
[docs/crossvoice-clipper/reports/S1-MODEL-HOSTING-20261118.md](../../docs/crossvoice-clipper/reports/S1-MODEL-HOSTING-20261118.md).

| Option | What runs |
| --- | --- |
| A | In-process .NET: whisper.cpp through Whisper.net (CUDA, Vulkan or CPU), ONNX Runtime with DirectML (or CPU) for voices and special sounds, llama.cpp for the LLM |
| B | A long-lived Python process with the prototype's exact models and calls (faster-whisper, SpeechBrain ECAPA, AST, the laughter ResNet), driven over stdin/stdout |

Both options use the same LLM file (Qwen 3.5 4B Q4_K_S); the LLM is measured as llama-server
(CUDA and Vulkan builds) and in-process through LLamaSharp.

## Layout

| Path | Purpose |
| --- | --- |
| `fixtures/build_fixtures.py` | Copies, read-only, 180 published clips of six characters and five 180 s excerpts from the prototype's projects into `.local/fixtures/s1` (my choice, 2026-11-18) |
| `models/models.json`, `models/fetch_models.py` | Pinned model sources; resumable, verified download into `.local/models/s1` |
| `option_b/server.py`, `option_b/requirements.txt` | Option B inference process and its pinned environment |
| `option_a/export/export_onnx.py` | Exports option A's ONNX models from option B's weights and checks them against the originals |
| `option_a/S1Bench/` | .NET measurement tool: option A runs, option B driver, LLM runs, per-process GPU memory sampling |
| `run-measurements.sh` | Every configuration in sequence |
| `compare/compare.py` | Metrics against option B and my labels |

Everything generated stays under the ignored `.local/` folder: fixtures, models, the
Python environment, builds and run outputs (`.local/evidence/s1-20261118/`). No audio,
transcript or model is committed.

## Running it again

From the repository root, in Git Bash:

1. `python -I research/s1-model-hosting/fixtures/build_fixtures.py .local/fixtures/s1`
2. `python -I research/s1-model-hosting/models/fetch_models.py research/s1-model-hosting/models/models.json .local/models/s1`
3. Option B environment: `py -3.13 -m venv .local/venvs/s1b`, then install torch 2.8.0 and
   torchaudio 2.8.0 from `https://download.pytorch.org/whl/cu128` and
   `option_b/requirements.txt`.
4. `.local/venvs/s1b/Scripts/python.exe research/s1-model-hosting/option_a/export/export_onnx.py .local/models/s1 .local/fixtures/s1 .local/evidence/s1-20261118/onnx-export.json`
5. `dotnet build -c Release research/s1-model-hosting/option_a/S1Bench -o .local/build/s1bench`
6. `bash research/s1-model-hosting/run-measurements.sh`
7. `.local/venvs/s1b/Scripts/python.exe research/s1-model-hosting/compare/compare.py .local/fixtures/s1 .local/evidence/s1-20261118/runs b-cuda .local/evidence/s1-20261118/results.json`

## Known limits of the tooling

- Clipper processes on the GPU only (D61), so there are no CPU configurations.
- Whisper.net 1.9.1's CUDA build links against CUDA 13 (`cublas64_13.dll`); the run puts
  the verified CUDA 13 runtime from the llama.cpp release on `PATH`. Without it, the
  native load fails and ggml aborts the process.
- Whisper.net's DTW word timestamps abort whisper.cpp on short clips, so the DTW run
  covers the long excerpts only.
- A venv's `python.exe` is a launcher; GPU memory is sampled on the PID the server reports.
- GPU memory is sampled per adapter (the counter instance carries the adapter LUID), which
  is how the AMD runs are confirmed to use the AMD GPU. DirectML device ids follow
  Windows' adapter order: 0 is the NVIDIA card and 1 the AMD integrated GPU on my
  PC (`AMD_DML_DEVICE` overrides it).
- Option A uses Silero v6.2.0, the version faster-whisper 1.2.1 bundles. whisper.cpp's VAD
  is still a different implementation from faster-whisper's.
- Do not edit `run-measurements.sh` while it runs: bash reads scripts as it goes.
