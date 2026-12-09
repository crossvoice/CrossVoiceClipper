# CrossVoice Clipper · Linux build (slices L1 and L2)

The headless Linux side of an L1 candidate, built on Windows by `tools/candidate/Build-Candidate.ps1` for Ubuntu LTS on
x86-64 (D143), for my Kubuntu PC with the RTX 3080 Ti (D142). Since L2 the Host serves the web client, opened in the
browser by `clipper-web.sh`. This is the bench build with the tests; the release for users, with `install.sh` and the menu entry, is
`crossvoice-clipper-<version>-linux-x64.tar.gz` from `tools/release/Build-Release.ps1` (S11.3).

| Folder or file | What it is |
| --- | --- |
| `host/` | The Host, self-contained (no .NET needed), with the web client in `host/web` |
| `clipper-web.sh` | Opens CrossVoice Clipper in the default browser (L2) |
| `web-checks/` | The web client's Playwright checks, with `run-web-checks.sh` |
| `tests/` | The test program, self-contained, with its fixtures |
| `src/inference/` | The Python inference process's script, which the live checks give to the engine |
| `run-suite.sh` | Runs the whole test suite and keeps its results |
| `run-live.sh` | Downloads and checks the engine (S1's chain), then extracts clips from media files (S5's chain) |
| `run-host.sh` | Starts the Host on loopback HTTP, prints its address and keeps running |
| `run-web-checks.sh` | Runs the web client's checks in Chromium and keeps their screens |

## Before

- Ubuntu 24.04 or 26.04 (Kubuntu included), x86-64.
- The NVIDIA driver, 570.124.06 or later (for example Ubuntu's `nvidia-driver-580`), checked with `nvidia-smi`.
- The Vulkan loader for llama-server: `sudo apt install libvulkan1 vulkan-tools`; `vulkaninfo --summary` lists the card.
- About 20 GB free wherever the data folder goes: the engine asks for 18 GB while it installs and keeps 13 GB.

Unpack with `tar -xzf <name>-linux.tar.gz`. The scripts are run with `sh`, so they need no execute bit; they set it on the
programs themselves.

## The test suite

```sh
sh run-suite.sh
```

It writes `evidence/suite-<time>/results.json` and `output.txt`. Tests of something only Windows has (its Recycle Bin, a file
open in another program blocking a rename, the Desktop's source) are listed as skipped.

## The engine and S5's chain

```sh
sh run-live.sh ~/clipper-l1-data ~/Vídeos/tarkov-01.mp4 ~/Vídeos/tarkov-02.mp4
```

1. `--live-provision`: from an empty data folder, downloads the Linux engine (Python, the wheels with their CUDA
   libraries, llama-server for Vulkan, FFmpeg, Deno, yt-dlp, the audio models and the recommended LLM), verifies every file,
   installs it and runs the engine check on the GPU.
2. `--live-extraction`: prepares the media files given and extracts their clips with that engine.

Each step writes its evidence under `evidence/`. S5's run on Windows used my Tarkov voice-line videos; the same
files make the two runs comparable.

## The browser version (L2)

```sh
sh clipper-web.sh
```

It opens CrossVoice Clipper in the default browser on a one-time address. Running it again opens another tab of the same
Clipper. Closing the tab stops nothing; Clipper closes by itself 10 seconds after the last tab closed with no work running (D168), and
also when this terminal closes. A data folder can be given, as for the other scripts: `sh clipper-web.sh ~/clipper-l1-data`.

## The web client's checks (L2)

```sh
sh run-web-checks.sh
```

It needs Node 24, on the `PATH` or unpacked in `~/clipper-bench/node`. It installs the checks' pinned packages and Playwright's
Chromium in the user's folders (no sudo; Playwright's Firefox needs `libdbus-glib`, which Kubuntu 26.04 lacks), then runs every
check against a real Host with the tests' fakes, in Spanish and English. It writes `evidence/web-<time>/results.json` and a
`screens/` folder.

## The headless Host

```sh
sh run-host.sh ~/clipper-l1-data
```

It prints one line, `{"web":"http://127.0.0.1:<port>/","launch":"http://127.0.0.1:<port>/launch?code=…"}`, and runs until Ctrl+C
(`--stay`: it does not close by itself without tabs). The launch address works once, for 60 seconds.

## What to bring back

The `evidence/` folder, whole. It holds no audio, transcripts or voice data beyond what the live checks write about the
files they were given (counts, timings, the clips' texts for S5's chain).
