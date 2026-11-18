# Model catalog tooling

`build_catalog.py` builds the Engine's model catalog
(`src/CrossVoiceClipper.Engine/Infrastructure/Models/model-catalog.json`) from
[`catalog-source.json`](catalog-source.json). The design is in the
[Technical Architecture §8](../../docs/source/technical/technical-architecture.md).

The catalog pins every file Clipper downloads, with its URL, size and SHA-256:

| Package | Source |
| --- | --- |
| `engine.python` | python-build-standalone release asset; the digest GitHub publishes |
| `engine.packages` | the wheels pip resolves from `src/inference/requirements.in` for Windows x64 and CPython 3.13, with the SHA-256 from pip's report; a hashed lock goes with them |
| `engine.llama` | llama.cpp release asset (Vulkan build); the digest GitHub publishes |
| `audio.*` and the LLMs | Hugging Face files at a pinned revision: the LFS SHA-256 the Hub publishes, or the SHA-256 of the bytes for small files |

## Rebuilding it

From the repository root, with a CPython 3.13 that has pip 25 or later (for example the S1
research environment `.local/venvs/s1b`):

```
python tools/models/build_catalog.py
```

Then rebuild the Engine, run the tests, and qualify the real chain live:

```
CrossVoiceClipper.Tests --live-provision <empty data folder> src/inference/clipper_inference.py
```

A new catalog changes the packages' fingerprints, so existing installations reinstall the
changed packages. Change pins on purpose, in their own commit.
