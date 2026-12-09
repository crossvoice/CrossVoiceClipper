# S5 extraction measurement

Fixture measurement for slice S5 («Speech and special-sound extraction», D96–D100). Research, not product
code. Results and proposals: [report](../../docs/crossvoice-clipper/reports/S5-MEASUREMENT-20261119.md).
Models load through `src/inference/clipper_inference.py` from the store named by `CLIPPER_MODELS`; the
S4 helpers come from `research/s4-voices/voices_lib.py`. Data and results stay under the ignored
`.local/` folder (datasets in `.local/datasets/`, results in `.local/evidence/s5-20261119/`).

| File | Purpose |
| --- | --- |
| `classify_text.py` | Which category text classifies best (D70): transcribes the 180 fixture clips, then classifies them and the excerpt utterances with the LLM in four text variants, plus `mt-full` (the Spanish texts translated into English by the LLM); `--design none-verify` adds an explicit «none» and the verification pass; `--thinking` turns Qwen's thinking on |
| `sounds.py` | Clip-level special-sound scores: a seeded selection from ASVP-ESD and the fixtures, AST group scores and the laughter ResNet, analysis by class |
| `label_table.py` | Per-AudioSet-label flag rates by class, to choose each group's labels |
| `sounds_context.py` | Sounds mixed into the real excerpts at known times, AST in sliding windows, recall and false alarms |
| `scan_real.py` | AST windows and transcription over real sources (my Tarkov videos) |
| `my_check.py` | My blind check: builds about 40 windows, serves a loopback page that saves answers, scores them |
| `group_mapping.py` | Which labels should score each group, judged by my answers |
| `attribute.py` | Attributing a sound to a character by voice fingerprint (ASVP-ESD actors and the Tarkov bosses) |
| `levels.py` | Whether an FFmpeg level step before transcription recovers much quieter voices (24 synthetic two-character dialogues) |
| `denoise.py` | Noise reduction, MossFormer2_SE_48K against DeepFilterNet3: synthetic mixtures, my «con ruido» phrases (from a copy of my project database), a blind listening page and its score. Runs in `.local/venvs/s5-denoise` (the engine's Python with `--system-site-packages`, plus `einops` and `rotary-embedding-torch`); model files in `.local/research/s5-denoise/` |

## Running it

Git Bash, repository root, no `PYTHON*` or `PIP_*` variables:

```bash
export CLIPPER_MODELS='%USERPROFILE%\CrossVoiceClipper\.local\live-s3\models'
P=.local/live-s3/models/engine/python/python.exe
F=.local/fixtures/s1
E=.local/evidence/s5-20261119
$P -I research/s5-extraction/classify_text.py transcribe $F $E/classify
$P -I research/s5-extraction/classify_text.py classify $F $E/classify --design none-verify
$P -I research/s5-extraction/sounds.py select $F $E/sounds
$P -I research/s5-extraction/sounds.py score $F $E/sounds
$P -I research/s5-extraction/sounds.py analyze $F $E/sounds
$P -I research/s5-extraction/sounds_context.py mix $F $E/sounds
$P -I research/s5-extraction/sounds_context.py detect $F $E/sounds
$P -I research/s5-extraction/sounds_context.py evaluate $F $E/sounds
O=.local/datasets/my-tarkov-voicelines
$P -I research/s5-extraction/scan_real.py $E/my-check $O/IpKEf8Mwp04-16k.wav $O/WiWP7_FyfCs-16k.wav
python research/s5-extraction/my_check.py build $E/my-check $O
python research/s5-extraction/my_check.py serve $E/my-check 8765
python research/s5-extraction/my_check.py score $E/my-check
$P -I research/s5-extraction/group_mapping.py $E/my-check
$P -I research/s5-extraction/attribute.py $F $E
```

`my_check.py` uses only the standard library and runs with any Python 3. ASVP-ESD is expected
extracted under `.local/datasets/asvp-esd-v2/extracted/`.

## Limits

- ASVP-ESD labels are noisy (films and YouTube; a «laugh» clip may hold speech), which bounds recall.
- The fixture clips' categories come from the prototype's classification as I checked it; some are
  debatable, so «right category» is a lower bound.
- My check covers two single-speaker videos of one game; attribution by context in multi-voice
  sources is not measured.
- Timings shared the GPU with other runs at times; they are upper bounds.
