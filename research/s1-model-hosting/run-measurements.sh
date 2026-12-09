#!/usr/bin/env bash
# Runs every S1 measurement configuration in sequence (Git Bash, from the repository root).
# Usage: research/s1-model-hosting/run-measurements.sh [run-name ...]   (default: all)
# Inputs and outputs stay in the ignored .local folder; see README.md.
# Clipper processes on the GPU only (D61), so there are no CPU configurations.
set -u
R="$(pwd)"
M="$R/.local/models/s1"
F="$R/.local/fixtures/s1"
OUT="$R/.local/evidence/s1-20261118/runs"
LOGS="$R/.local/evidence/s1-20261118/logs"
BENCH="$R/.local/build/s1bench/S1Bench.exe"
WHISPER="$M/asr-ggml/ggml-large-v3-turbo.bin"
WHISPER_Q5="$M/asr-ggml/ggml-large-v3-turbo-q5_0.bin"
# Silero v6, as bundled with faster-whisper 1.2.1 (option B), so both options segment alike.
VAD="$M/vad-silero-ggml/ggml-silero-v6.2.0.bin"
LLM="$M/llm-qwen35-4b/Qwen3.5-4B-Q4_K_S.gguf"
mkdir -p "$OUT" "$LOGS"

a() { # name, then run-a arguments
  local name="$1"; shift
  "$BENCH" run-a --onnx "$M/onnx" --vad-model "$VAD" --fixtures "$F" --out "$OUT" --name "$name" "$@" \
    > "$LOGS/$name.log" 2>&1
  echo "$name exit=$?"
}

run() {
  case "$1" in
    b-cuda|b-cuda-fixed)
      local fixed=no
      [ "$1" = b-cuda-fixed ] && fixed=yes
      "$BENCH" drive-b --python "$R/.local/venvs/s1b/Scripts/python.exe" \
        --server "$R/research/s1-model-hosting/option_b/server.py" --models "$M" \
        --device cuda --fixed-language "$fixed" \
        --fixtures "$F" --out "$OUT" --name "$1" > "$LOGS/$1.log" 2>&1
      echo "$1 exit=$?" ;;
    # Whisper.net 1.9.1's CUDA build links against CUDA 13 (cublas64_13.dll).
    a-cuda-dml) PATH="$M/cuda13-runtime/bin:$PATH" a a-cuda-dml --whisper-runtime cuda \
      --whisper-model "$WHISPER" --ep directml ;;
    a-vulkan-dml) a a-vulkan-dml --whisper-runtime vulkan --whisper-model "$WHISPER" --ep directml ;;
    # Language known per source (D18): the fair speed comparison with b-cuda-fixed.
    a-vulkan-fixed) a a-vulkan-fixed --whisper-runtime vulkan --fixed-language yes \
      --whisper-model "$WHISPER" --onnx-phases no ;;
    # whisper's own guards against repetitive or silent windows (temperature fallback,
    # entropy, log-probability and no-speech thresholds), as faster-whisper applies them.
    a-vulkan-guard) a a-vulkan-guard --whisper-runtime vulkan --fixed-language yes \
      --whisper-model "$WHISPER" --onnx-phases no --temperature-inc 0.2 --entropy-threshold 2.4 \
      --logprob-threshold -1 --no-speech-threshold 0.6 ;;
    a-vulkan-q5-dml) a a-vulkan-q5-dml --whisper-runtime vulkan --whisper-model "$WHISPER_Q5" \
      --onnx-phases no ;;
    # DTW word timestamps abort whisper.cpp on short clips, so this run covers long excerpts only.
    a-vulkan-dtw) a a-vulkan-dtw --whisper-runtime vulkan --dtw yes --whisper-model "$WHISPER" \
      --asr-clips no --onnx-phases no ;;
    # The Ryzen's integrated AMD Radeon: Vulkan device 1 and DirectML adapter 1 (LUID checked
    # in the GPU samples). It is slow, so isolated clips are skipped here.
    a-amd) a a-amd --whisper-runtime vulkan --gpu 1 --whisper-model "$WHISPER" --ep directml \
      --dml-device "${AMD_DML_DEVICE:-1}" --asr-clips no ;;
    llm-*)
      local mode backend device=""
      mode="$(echo "$1" | cut -d- -f2)"; backend="$(echo "$1" | cut -d- -f3)"
      case "$1" in *-amd) device=Vulkan1 ;; esac
      "$BENCH" llm --mode "$mode" --backend "$backend" --model "$LLM" --llama-device "$device" \
        --server-bin "$M/llama-cpp-$backend/bin" --fixtures "$F" --out "$OUT" --name "$1" \
        > "$LOGS/$1.log" 2>&1
      echo "$1 exit=$?" ;;
    *) echo "unknown run $1"; return 1 ;;
  esac
}

ALL="b-cuda b-cuda-fixed a-cuda-dml a-vulkan-dml a-vulkan-fixed a-vulkan-guard a-vulkan-q5-dml a-vulkan-dtw a-amd llm-server-cuda llm-server-cuda13 llm-server-vulkan llm-server-vulkan-amd llm-inproc-cuda llm-inproc-vulkan"
for name in ${@:-$ALL}; do
  rm -rf "${OUT:?}/$name"
  run "$name"
done
