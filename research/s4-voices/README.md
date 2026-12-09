# S4 voices measurement

Fixture measurement for slice S4 («Preparation and voices»): preparation cost and GPU memory,
single-voice detection, the per-voice matcher threshold (D15) and sample selection. This is
research, not product code. Models load through `src/inference/clipper_inference.py`
(`load_transcription`, `load_voices`). Splitting, `unstable`, grouping and sample selection
reproduce the prototype's contracts (`CVSoundboard/src/crossvoice_clipper/pipeline.py`).
Grouping uses scipy, because scikit-learn is not in the engine.

| File | Purpose |
| --- | --- |
| `voices_lib.py` | Utterance split, transcription call, ECAPA embedding and `unstable`, average-linkage grouping, sample selection, per-process GPU memory sampler (Windows PDH) |
| `make_synthetic.py` | Single- and multi-voice synthetic sources from the labeled clips (fixed seed), optionally at one clip level |
| `prepare.py` | GPU stages, one process each: `transcribe`, `embed`, `both` |
| `analyze.py` | CPU analysis: single-voice rule, matcher (closed set, open set, real excerpts), sample selection |
| `auto_strictness.py` | CPU simulation of a self-adjusting strictness and its meter for one character, from the cached clip fingerprints (my idea after D90) |

## Running it

From the repository root, in Git Bash, with no `PYTHON*` or `PIP_*` variables set:

```bash
P=.local/live-s3/models/engine/python/python.exe
F=.local/fixtures/s1
E=.local/evidence/s4-20261119/measure
export CLIPPER_MODELS='%USERPROFILE%\CrossVoiceClipper\.local\live-s3\models'
$P -I research/s4-voices/make_synthetic.py $F $E/synthetic
$P -I research/s4-voices/make_synthetic.py $F $E/synthetic-leveled --level-dbfs -26
$P -I research/s4-voices/prepare.py transcribe $F $E
$P -I research/s4-voices/prepare.py embed $F $E
$P -I research/s4-voices/prepare.py both $F $E
$P -I research/s4-voices/analyze.py $F $E
```

`embed` reads the utterances that `transcribe` wrote to `$E/cache/`. `analyze` needs all three
stages. Each stage writes `stage-<name>.json`, and `analyze` writes `results.json`. Nothing is
downloaded. No window opens. Audio and transcripts stay under the ignored `.local/` folder.

## Limits

- GPU memory is the Windows per-process «GPU Process Memory\Dedicated Usage» counter, sampled
  every 50 ms. It includes the CUDA context. A peak shorter than 50 ms can be missed.
- The six characters come from different shows. Clips are short (median 1.4 s).
