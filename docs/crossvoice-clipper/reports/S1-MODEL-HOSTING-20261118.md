# S1 · Model hosting measurement (2026-11-18)

Slice S1 measures the two model-hosting options of D42 on the same fixtures and criteria,
so I can decide. This report gives the results and a proposed decision.

- **State:** decided. I chose **option B** for transcription quality (D63),
  against this report's proposal of option A (§4). The first version then supports NVIDIA
  only (D64). The report stays as the evidence of both options.
- **Tooling and how to run it again:**
  [research/s1-model-hosting](../../../research/s1-model-hosting/README.md).
- **Raw results:** `.local/evidence/s1-20261118/` (ignored by Git), with the computed
  metrics in `results.json`.
- **Review:** this version includes the corrections from a review of the
  first draft. That review found an undisclosed hallucination, an AMD GPU that was
  available but unused, unmatched segmentation, and a misleading clip metric. See the
  [experiment log](../EXPERIMENT_LOG.md).
- **Scope:** Clipper processes on the GPU only (D61), so no CPU configuration is
  measured.

## 1. What was compared

| | Option A · .NET | Option B · Python process |
| --- | --- | --- |
| Transcription | whisper.cpp large-v3-turbo through Whisper.net 1.9.1, beam 5, Silero VAD v6.2.0, chunks of at most 30 s, on Vulkan or CUDA | faster-whisper 1.2.1 large-v3-turbo, CUDA float16, batched (8) with its bundled Silero VAD v6, beam 5: the prototype's exact call |
| Voices | SpeechBrain ECAPA exported to ONNX, ONNX Runtime 1.24.4 with DirectML | SpeechBrain 1.0.3 ECAPA on PyTorch 2.8 CUDA |
| Special sounds | AST and the laughter ResNet exported to ONNX, DirectML | AST (transformers 4.57.6) and the laughter ResNet on PyTorch CUDA |
| LLM | Qwen 3.5 4B Q4_K_S through llama.cpp: official llama-server b12503 (CUDA 12.4, CUDA 13.5 and Vulkan builds) and in-process LLamaSharp 0.30 (CUDA, Vulkan) | the same, since the prototype also used llama-server |
| Process | in-process in a .NET program | one long-lived Python process driven from .NET over stdin/stdout |

Option A's ONNX models are exported from option B's exact weights, with the audio
front-end inside the graph. Before use, each one is checked against the original on the
CPU over a small sample:
- ECAPA on 12 clips: embedding cosine ≥ 0.99999976;
- AST on 2 clips: scores within 1.5·10⁻⁷;
- the laughter detector on 64 windows: probabilities within 3.2·10⁻⁷.

The real proof of equivalence is the end-to-end DirectML comparison in §2.1, over 175
clips, 360 event windows and 38,495 laughter windows.

**Fixtures** (my choice, copied read-only from the prototype, never committed):
- 180 published clips, 30 from each of six characters (Mando, Scav 3 in Russian, Rexnor,
  Neenoh, Trump, Squire Boy), with the character, category and text I kept in
  the prototype's file names;
- five 180 s excerpts (15 min): Futurama and Rick and Morty (several voices, music), the
  Tarkov link (Russian), Squire Boy's battle cries, and Neenoh's stream (gameplay noise).

**Hardware:**
- NVIDIA GeForce RTX 5090 32 GB (driver 32.0.16.1088, release 610.88);
- the AMD Radeon integrated in the Ryzen 9 9950X3D (driver 32.0.21030.2001), a 2-compute-unit
  display GPU that shares system memory;
- Windows 11.

Intel GPUs are out of scope (D62). No card at Clipper's floor (D62) was available.

## 2. Results

### 2.1 Accuracy against the prototype (option B) and my labels

| Model | Option A against option B | Reading |
| --- | --- | --- |
| Voices (ECAPA) | cosine ≥ 0.999998 on 175 clips; same equal error rate (14.9 %) and same character accuracy (96 %); the same on NVIDIA and on AMD | identical |
| Special sounds (AST) | scores within 0.0013 on 360 items; top label identical in 100 %; the same on NVIDIA and on AMD | identical |
| Laughter detector | probabilities within 0.0033; 5 decision changes out of 38,495 windows at the prototype's 0.80 threshold; the same on NVIDIA and on AMD | identical in practice |
| Transcription of the excerpts (A on NVIDIA Vulkan) | different words: Futurama 4.3 %, Rick and Morty 7.9 %, Neenoh 6.3 %, Squire Boy 17.6 %, Tarkov (Russian) 17.0 %. On AMD's Vulkan: 4.3, 7.5, 8.8, 17.6 and 20.0 % | different segmentation and decoder, hallucinations (§3.1); AMD close to NVIDIA but not identical |
| Transcription of isolated clips vs my text | character error, weighted by characters: English 9.9 % (B: 9.9 %), Russian 6.2 % (B: 7.8 %, only 29 clips); median 2.2 % and 0 % for both | equivalent |
| Word times vs option B | start: median 0.14 s, 90th percentile 0.52 s; end: 0.16 s and 0.56 s. DTW timestamps: median 0.21 s (worse), 90th percentile 0.41 s (better) | boundaries will differ |
| LLM (same file everywhere) | 146 lines: answers agree between runtimes in 95.9–100 % of pairs (AMD vs CUDA 13.5: 98.6 %); 65.8–67.1 % match my category with a generic prompt | equivalent |

Reading the transcription rows:
- **The VAD model moves the results by content.** With Silero v5.1.2 instead of v6.2.0,
  Futurama differed by 9.4 % and Squire Boy by 4.8 %. whisper.cpp's segmentation is not
  faster-whisper's, even with Silero v6 and the same parameters in both: B uses
  faster-whisper's ONNX build of Silero, and A uses its GGML conversion.
- **Language detection:** every option A run with automatic language reports the Russian
  Tarkov excerpt as English, because its first chunk is a «Yeah.» at 11.7 s. Option B
  reports Russian.
- **Isolated clips:** my texts come from the prototype's own transcription, so
  they favor option B. With that in mind, both options transcribe single clips equally
  well.

### 2.2 Speed

Steady state is excerpts 2 to 5 (12 min of audio), without the first run's warm-up, which
is reported apart. Cache state between runs was not controlled. Every configuration ran
once.

| Run | Transcription, steady | First excerpt | 180 clips | Voices (180) | Sounds (360) | Laughter (15 min) |
| --- | --- | --- | --- | --- | --- | --- |
| B · CUDA | 2.4 s (0.0033× real time) | 2.3 s | 17.6 s | 2.4 s | 2.0 s | 7.4 s |
| B · CUDA, language fixed | 2.5 s (0.0035×) | 0.8 s | 10.8 s | 1.5 s | 1.9 s | 7.0 s |
| A · Whisper CUDA + DirectML | 11.3 s (0.016×) | 1.6 s | 17.2 s | 3.6 s | 4.3 s | 4.3 s |
| A · Whisper Vulkan + DirectML | 12.3 s (0.017×) | 1.8 s | 36.5 s | 3.3 s | 4.1 s | 4.3 s |
| A · Vulkan, language fixed | 14.8 s (0.021×) | 1.9 s | 43.0 s | — | — | — |
| A · Vulkan, q5_0 model | 13.2 s (0.018×) | 2.2 s | 50.9 s | — | — | — |
| A · Vulkan with DTW | 18.7 s (0.026×) | 8.7 s | — | — | — | — |
| A · AMD integrated, Vulkan + DirectML | 578.6 s (0.80×) | 105.6 s | — | 10.4 s | 511.1 s | 299.5 s |

- **Transcription:** on NVIDIA, option A is 4.7× slower than B on CUDA and 5.1× on Vulkan.
  It is still about 60 times faster than real time: a 22-minute episode takes about 4 s
  in B and about 23 s in A on Vulkan.
- **Fixing the language** (known per source, D18) does not speed A up in this run.
- **The AMD integrated GPU** proves the vendor-neutral path works. For transcription it is
  about 47 times slower than the RTX 5090 on Vulkan, and it is far below Clipper's AMD
  floor (D62), so it says nothing about the speed of an RX 7000 card.
- **Vulkan against CUDA on the RTX 5090:** 1.1× slower on the long excerpts and 2.1× on
  isolated clips (36.5 s against 17.2 s).
- **Model loading** takes 0.2–1.8 s in A, except whisper on CUDA (4.3 s, the CUDA
  start-up). B's first run in a batch loads in 4.5–9.2 s (Python imports) and 1.4–1.9 s
  after that.

| LLM runtime | Load | First request | Typical request | 146 lines |
| --- | --- | --- | --- | --- |
| llama-server CUDA 13.5 | 2.1 s | 0.1 s | 63 ms | 9.4 s |
| llama-server Vulkan | 5.8 s | 9.5 s | 69 ms | 19.5 s |
| llama-server CUDA 12.4 | 31.5 s | 44.2 s | 66 ms | 54.0 s |
| LLamaSharp CUDA (in process) | 1.2 s | 29.8 s | 78 ms | 41.1 s |
| LLamaSharp Vulkan (in process) | 1.9 s | 10.9 s | 227 ms | 44.0 s |
| llama-server Vulkan on the AMD integrated GPU | 5.5 s | 7.1 s | 6.2 s | 909 s |

- **CUDA builds without native code for this GPU:** the CUDA 12.4 build and LLamaSharp's
  CUDA build have none for Blackwell (it needs CUDA 12.8 or later), so the driver
  compiles kernels on first use. Whether a later start pays that again was not measured.
- **LLamaSharp's numbers are confounded.** Its stateless executor creates a context per
  request, and its load time excludes the warm-up that llama-server's includes.

### 2.3 GPU memory

Peak of the measured process per phase, in GiB.
- **NVIDIA columns:** dedicated memory.
- **AMD column:** dedicated plus shared on the AMD adapter, because an integrated GPU uses
  system memory.

Each model is unloaded before the next, so this is not the footprint of everything loaded
at once. A phase's peak also includes what the process keeps after earlier phases: B
keeps 0.58 GiB (CUDA context and PyTorch), and A keeps 0.48 GiB with CUDA and 0.04 GiB
with Vulkan.

| Phase | B · CUDA | A · CUDA + DirectML | A · Vulkan + DirectML | A · AMD integrated |
| --- | --- | --- | --- | --- |
| Transcription | 3.31 (batches of 8) | 2.37 | 1.89 (q5_0: 0.91) | 1.98 |
| Voices | 0.79 | 0.91 | 0.46 | 0.38 |
| Sounds | 1.47 | 2.94 | 2.50 | 2.51 |
| Laughter | 1.81 | 2.18 | 1.74 | 1.65 |
| LLM (separate process) | 2.8–3.6 dedicated, depending on the runtime | | | about 2.8, plus 0.54 the process also held on the NVIDIA card (not explained) |

### 2.4 Installation cost

| Part | Option A · Vulkan + DirectML | Option A · NVIDIA extras (not proposed) | Option B |
| --- | --- | --- | --- |
| Inference runtime, download | about 0.1 GB: whisper.cpp Vulkan (NuGet package 36.9 MB), ONNX Runtime DirectML (12.5 MB) plus DirectML itself (`DirectML.dll`, 18.5 MB), llama-server Vulkan (38.6 MB) | whisper.cpp CUDA, CUDA 13 runtime (426 MB), llama-server CUDA 13.5 (229 MB) | PyTorch CUDA wheel 3.46 GB plus about 0.1 GB of other packages, plus llama-server |
| Inference runtime, on disk | about 0.2 GB | about 0.8 GB more | 8.3 GB (the prototype's full environment, an upper bound; PyTorch alone 7.4 GB) |
| Audio models | 2.07 GB: whisper 1.62 GB (q5_0: 0.57 GB), ONNX 0.45 GB | — | 2.07 GB |
| LLM | 2.59 GB | — | 2.59 GB |

### 2.5 NVIDIA and AMD (D31, D62) with GPU-only processing (D61)

- **Option A** ran every model on Vulkan (whisper.cpp, llama.cpp) and DirectML (ONNX
  Runtime):
  - on the NVIDIA card, and on the AMD integrated GPU with AMD's driver;
  - voices, sounds and laughter give identical results on both, transcription comes close
    on both (§2.1), and the LLM agrees in 98.6 % of the lines;
  - CUDA stays possible for NVIDIA but is not proposed for now. On the RTX 5090, Vulkan is
    close on long audio and 2.1× slower on isolated clips; on a card at the floor (D62)
    it was not measured.
- **Option B** is partly possible on recent AMD cards. Checked on the web on
  2026-11-18; nothing here was run on an AMD graphics card:
  - **PyTorch models:** AMD ships PyTorch with ROCm for Windows. The RX 7900 XTX has
    official support since ROCm 6.4.4, so B's PyTorch models could run on recent Radeon
    cards.
  - **Transcription:** CTranslate2 gained ROCm support in 4.7.0. A community guide, still
    under review, covers RDNA 2 and 3 on Windows and was validated on an RX 7900 XTX. It
    must be built from source, because the Windows pip wheels, including the 4.8.3
    measured here, are CUDA only.
  - **Who is left out:** within Clipper's floor (D62), see §2.6. Below it, older AMD
    cards and small integrated GPUs would have no transcription path.
  - **Cost:** B would need one Python environment per vendor (PyTorch for CUDA and for
    ROCm, several GB each) and a CTranslate2 Clipper builds itself for AMD.
- **Adapter choice:** the DirectML device index follows Windows' adapter order. Here 0 is
  the NVIDIA card and 1 is the AMD integrated GPU, confirmed by the adapter IDs in the
  memory samples. On laptops, adapter 0 can be the integrated GPU, so Clipper must choose
  the adapter explicitly.
- **DirectML is in sustained engineering.** Its ONNX Runtime package stays at 1.24.4 on
  NuGet, while the CUDA package is at 1.32.0 (checked 2026-11-18). Its successor, Windows
  ML with per-vendor execution providers, reads the same ONNX files. Whether it runs these
  convolution-based front-ends was not tested.

### 2.6 Option B's hardware floor

From the installed packages and their documentation, checked on 2026-11-18. Nothing was
run on these GPUs. I looked it up to weigh option B.

**NVIDIA:**
- **PyTorch 2.8.0+cu128** (voices, sounds, laughter): the installed wheel holds code for
  `sm_61, sm_70, sm_75, sm_80, sm_86, sm_90, sm_100, sm_120`. That means Pascal consumer
  cards (GTX 10xx) and newer; Maxwell and the Pascal P100 are out.
  - PyTorch announced that from 2.15 there are no prebuilt wheels below Turing (`sm_75`),
    so a later update raises the floor to GTX 16xx / RTX 20xx.
- **CTranslate2 4.8.3** (faster-whisper): any GPU from compute capability 3.5, but float16,
  which the prototype uses, needs 7.0 or later (Volta, Turing and newer).
  - On Pascal (6.1), float16 falls back to float32: slower, and about twice the memory
    for the transcription model.
- **Driver:** CUDA 12.8 needs an NVIDIA driver from the 570/572 series (early 2025) or
  later; NVIDIA's tables give 570.65 to 572.61 depending on the update.
- **Practical floor:** a Turing card (GTX 16xx, RTX 20xx) with at least 6–8 GB. Pascal
  works today in float32, and PyTorch will drop it.

**AMD (Windows):**
- **PyTorch with ROCm for Windows** (latest matrix, ROCm 7.2.1): PyTorch 2.9 on Python 3.12,
  Windows 11 only, for:
  - RX 9070, RX 9070 XT and RX 9060 XT (RDNA 4);
  - RX 7900 XTX and PRO W7900 (gfx1100);
  - RX 7700 (gfx1101).

  AMD states that the full ROCm stack is not yet supported on Windows. Older matrices
  (ROCm 6.4.4) listed more RX 7000 cards.
- **CTranslate2 with ROCm:**
  - CTranslate2 supports RDNA 2 and RDNA 3 (RX 6000 and RX 7000). RDNA 4 is not listed.
  - No prebuilt Windows wheel was found. Windows needs a build from source; the guide
    for it is still under review, was validated on an RX 7900 XTX, and recommends ROCm
    7.1.1, a different version from PyTorch's 7.2.1.
- **Practical floor:** the intersection of both lists is RDNA 3 (RX 7700 to RX 7900 XTX),
  with Windows 11. It also needs:
  - a separate Python 3.12 environment with ROCm PyTorch, alongside the CUDA one;
  - a CTranslate2 that Clipper builds itself.

  RX 6000 (no Windows PyTorch), RX 9000 (no CTranslate2) and older or integrated AMD GPUs
  would be left out.

**Intel:** out of scope (D62); option B had no transcription path on Intel GPUs either.

**GPU memory (from §2.3):**
- option B's largest stage peaked at 3.3 GiB plus 0.6 GiB of context;
- the LLM takes about 3 GiB more if it stays loaded during the audio stages.

So for option B, 8 GB is tight with the LLM loaded (about 7.2 GiB, before Windows' own
use) and comfortable without it. Option A peaks at about 5.8 GiB with Qwen 3.5 4B loaded.

**The LLM** is not the limit in either option: llama.cpp's Vulkan build runs on the same
GPUs as option A.

For comparison, option A needs a GPU with Vulkan and DirectX 12 (DirectML), which every
NVIDIA and AMD card at Clipper's floor has. Its exact behavior on those cards was not
verified here either.

**Against Clipper's floor (D62):** NVIDIA GeForce RTX 3070 or newer, AMD Radeon RX 7000 or
newer. From the documentation above; no card at the floor was available.

| Floor | Option B | Option A |
| --- | --- | --- |
| NVIDIA RTX 3070 and newer (Ampere `sm_86` and later, 8 GB or more) | supported: PyTorch, and CTranslate2 in float16 and bfloat16; tight on 8 GB with the LLM loaded during transcription (about 7.2 GiB), so the batch or the LLM's residency would have to shrink | supported: Vulkan and DirectML; about 5.8 GiB with Qwen 3.5 4B loaded |
| AMD RX 7900 XTX and RX 7700 (RDNA 3, in AMD's latest PyTorch list) | possible: ROCm PyTorch in its own Python 3.12 environment, plus a CTranslate2 built from source | supported: Vulkan and DirectML |
| AMD RX 7600, 7800 XT, 7900 XT and GRE (RDNA 3, missing from the latest PyTorch list) | uncertain: listed under ROCm 6.4.4, not under 7.2.1 | supported: Vulkan and DirectML |
| AMD RX 9060 XT, 9070 and 9070 XT (RDNA 4) | no transcription: CTranslate2 does not list RDNA 4 | supported: Vulkan and DirectML |

So option B covers the NVIDIA part of the floor fully. It covers part of the AMD floor, and
only with extra environments and a self-built CTranslate2. Option A covers the whole floor
with one stack.

## 3. Findings during the measurement

1. **whisper.cpp hallucinates where faster-whisper does not.**
   - **Tarkov, 50.8–80.8 s:** every option A configuration (CUDA, Vulkan, AMD, fixed
     language, q5_0) turns it into a single 30 s segment of «Аааа…». It is one 30 s
     «word» and replaces about 28 words that B transcribes from 68.9 s.
   - **Tarkov, 88.4–105.9 s:** every option A configuration also writes something where
     B hears no speech:
     - Vulkan, DTW and fixed language: a «*смех*» tag;
     - CUDA and AMD: a repetition of earlier lines, with words lasting 6.9 and 8.5 s;
     - q5_0: «Бл-бл-бл-бл».
   - **Effect on the excerpt:** outside the first window, A and B differ by 5.2 % of words
     on Vulkan, 11.1 % on CUDA and 12.2 % on AMD, mostly because of the second window.
   - **Rick and Morty:** one segment holds a word longer than 10 s.
   - **whisper.cpp's default fallback and thresholds do not prevent it.** Setting the
     temperature fallback and the entropy, log-probability and no-speech thresholds
     explicitly gave byte-identical transcripts, because they are already whisper.cpp's
     defaults.
   - **The simple check catches some cases only.** Text that compresses more than 2.4
     times, or a word longer than 10 s, flags the 30 s segment and the Rick and Morty one.
     It misses the repeated lines and the «*смех*» tag. S4 needs a stronger check, for
     example text or words over stretches the VAD and B treat as silence, repeated
     lines, and very long words. The flagged window must then be decoded again in shorter
     pieces.
   - **Option B** shows none of this on these fixtures. Listening would confirm which
     stretches really hold no speech.
2. **Native code can kill the process.** whisper.cpp aborted the whole process twice,
   which no .NET handler can catch:
   - Whisper.net's CUDA build needs CUDA 13 (`cublas64_13.dll`), and the failed load made
     ggml abort;
   - DTW word timestamps abort on short clips (exit code 0xC0000409). Its logs are empty;
     the exit code was seen in the run and is recorded in
     `.local/evidence/s1-20261118/environment.json`.

   Inside the Host, such an abort would also stop a library move in progress.
3. **CUDA builds are fragile across GPU generations:**
   - builds without native code for the GPU compile on first use (28–44 s here);
   - each CUDA build needs its own runtime: 0.39–0.43 GB to download, 0.5–0.56 GB on
     disk.

   Vulkan has neither problem; its first request compiles shaders, in 9.5 s here.
4. **A weak GPU can be very slow.** The AMD integrated GPU transcribes at 0.8× real time,
   and AST is about 120 times slower there than on the RTX 5090. This led to the minimum
   GPUs (D62), and Clipper must pick the fastest suitable adapter.
5. **A separate process costs little.** Option B's driver measured 0.2–1.2 ms per request
   between sending a request and receiving its answer, beyond the work itself.
6. **Option B needs an 8 GB Python environment** with CUDA libraries, for NVIDIA only.
7. **Per-source language detection (D18) cannot trust the first chunk.** Option A
   detected the Russian Tarkov excerpt as English from an opening «Yeah.». Detection
   should weigh several chunks (S3).

## 4. Proposed decision

Option A, as follows:

1. **Models:**
   - transcription: whisper.cpp (Whisper.net) with large-v3-turbo, Vulkan by default;
   - voices and special sounds: ONNX Runtime with DirectML, using ONNX exports of the
     prototype's models made and verified by Clipper;
   - the LLM: the official llama.cpp server, Vulkan build by default;
   - CUDA is not used for now.
2. **Process isolation (a design proposal, not measured as such):**
   - the native models run in one long-lived .NET inference worker behind an Engine
     contract;
   - the LLM runs in llama-server as a long-lived child process;
   - the Host keeps owning the library and the API, and a native abort stops only the
     worker, which the Host reports and restarts. Both stay long-lived, so there is
     still no process per action;
   - finding 5 shows the protocol cost is negligible. The worker's restart and which
     models stay loaded are built and tested in S4.
3. **Conditions carried into S3, S4 and S5:**
   - a hallucination check stronger than the simple one (finding 1), with the flagged
     window decoded again;
   - language detection over several chunks (finding 7);
   - segmentation tuned against the prototype's results;
   - an explicit choice of GPU adapter;
   - models loaded per stage, with the memory of everything loaded at once measured;
   - the floor (D62) qualified on an RTX 3070 and an RX 7000 card before the installer
     (S11).

Reasons:
- it covers the whole floor (D62) with one stack and GPU-only processing (D61). B covers
  the NVIDIA part, but only some RX 7000 cards, with an extra Python environment and a
  self-built CTranslate2, and no RX 9000 transcription (§2.6). A was shown working on an
  AMD GPU, though an integrated one, not a floor card;
- voices, special sounds and the LLM give equal results;
- the installation is about 3.5 GB lighter to download and up to 8 GB smaller on disk;
- transcription uses less GPU memory.

Accepted costs:
- transcription is about 5 times slower than option B on NVIDIA, though still about
  60 times faster than real time;
- its text and word boundaries differ from the prototype's, and it hallucinates in
  stretches B treats as silence. The simple check misses some of these. S4 and S5
  mitigate this, and I listen to the result in S5;
- Clipper must publish and maintain its ONNX exports (question 2);
- DirectML may have to be replaced by Windows ML later.

Rejected alternatives:
- **faster-whisper on NVIDIA and whisper.cpp elsewhere:** two transcription stacks with
  different results, plus 8 GB more for NVIDIA users.
- **Option B extended to AMD with ROCm:** one Python environment per vendor, a
  self-built CTranslate2, only part of the RX 7000 cards and no RX 9000, and no AMD
  graphics card here to test it.

## 5. Open questions

1. Option A, with the inference worker and llama-server as separate
   long-lived processes?
2. Where should Clipper publish its three ONNX exports (about 0.45 GB)? For example, a
   Hugging Face repository of mine, or the CrossVoice website. The licenses allow it
   (SpeechBrain ECAPA Apache 2.0, AST BSD 3-clause, laughter detector MIT); whisper.cpp,
   Silero VAD and Qwen are downloaded from their original repositories.
3. Which transcription model size? The full model (1.62 GB, 1.89 GiB of GPU memory) is the
   closest to the prototype. q5_0 (0.57 GB, 0.91 GiB) changes accuracy little: English
   clips 10.3 % against 9.9 %. It is slower on isolated clips here (50.9 s against
   36.5 s), and it helps GPUs with less memory.

## 6. Evidence limits

- **Who ran it:** me, live, on my PC. Nothing here has been listened to or
  checked by hand.
- **Vendors:** NVIDIA (a high-end card) and AMD (a minimal integrated GPU). No card at
  Clipper's floor (D62): no RTX 3070 and no RX 7000 or 9000.
- **Accuracy** means agreement with the prototype and with texts the prototype produced,
  not human ground truth.
- **The LLM** uses one generic prompt for every character. Its 66 % is a comparison
  between runtimes, not the quality S5 will reach.
- **Repetition:** one run per configuration, with cache state not controlled. Option B's
  voices took 1.4–2.4 s across three runs, which shows the run-to-run spread.
- **Replaced first runs:** the first set used Silero v5.1.2 and no VAD on isolated clips.
  The corrected runs replaced its outputs; its numbers survive in the
  [experiment log](../EXPERIMENT_LOG.md).
