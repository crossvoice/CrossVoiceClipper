# Model catalog tooling

`build_catalog.py` builds the Engine's model catalog
(`src/CrossVoiceClipper.Engine/Infrastructure/Models/model-catalog.json`) from
[`catalog-source.json`](catalog-source.json). The design is in the
[Technical Architecture §8 and §17](../../docs/source/technical/technical-architecture.md).

The catalog pins every file Clipper downloads, with its URL, size and SHA-256. Since L1 (D140) the interpreter, the wheels,
llama-server and the tools are built per OS (`"os": "windows"` or `"linux"`); the audio models and the LLMs are shared. Each
OS's Clipper reads only its own packages and the shared ones.

| Package | Source |
| --- | --- |
| `engine.python` | python-build-standalone release asset (Windows x64, or x86-64 Linux with glibc); the digest GitHub publishes |
| `engine.packages` | the wheels pip resolves from `src/inference/requirements.in` for CPython 3.13, with the SHA-256 from pip's report; a hashed lock goes with them. Windows' are resolved for the running interpreter (Windows x64); Linux's through [`pip_linux.py`](pip_linux.py), which evaluates the requirements' markers for Linux (torch's `nvidia-*` CUDA wheels and triton), with manylinux x86-64 wheels up to the glibc the source names |
| `engine.llama` | llama.cpp release asset (Vulkan build: a zip on Windows, the Ubuntu tar.gz on Linux); the digest GitHub publishes |
| `tools.ffmpeg` | gyan's GPLv3 essentials zip on Windows; BtbN's static GPL tar.xz of the same branch on Linux (a month-end build, which BtbN keeps); the digest GitHub publishes |
| `tools.deno`, `tools.ytdlp` | the release's asset for each OS (`yt-dlp.exe`, `yt-dlp_linux`); the digest GitHub publishes |
| `audio.*` and the LLMs | Hugging Face files at a pinned revision: the LFS SHA-256 the Hub publishes, or the SHA-256 of the bytes for small files |

## Rebuilding it

From the repository root, with a 64-bit CPython 3.13 that has pip 25 or later (for example the S1 research environment
`.local/venvs/s1b`). Windows' wheels resolve only on Windows:

```
python tools/models/build_catalog.py
python tools/models/build_catalog.py --only engine.packages@linux
```

`--only` resolves just the packages named («id» for every OS, «id@os» for one) and keeps every other one exactly as it is, so
pins that did not change keep their fingerprints. Then rebuild the Engine, run the tests, and qualify the real chain live on
each OS:

```
CrossVoiceClipper.Tests --live-provision <empty data folder> src/inference/clipper_inference.py
```

A new catalog changes the packages' fingerprints, so existing installations reinstall the
changed packages. Change pins on purpose, in their own commit.
