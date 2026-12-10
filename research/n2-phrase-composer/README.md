# N2 phrase composer measurement

Fixture measurement for slice N2 («Phrase composer», D211). Research, not product code. Results and reading: the
[audit](../../docs/crossvoice-clipper/reports/N2-AUDIT-20261210.md) §5. Models load through `src/inference/clipper_inference.py`
from the store named by `CLIPPER_MODELS`; data and results stay under the ignored `.local/` folder (the S1 fixtures in
`.local/fixtures/s1`, results in `.local/evidence/n2-20261210/`). No project database is read.

| File | Purpose |
| --- | --- |
| `word_times.py` | Whether faster-whisper's word times can cut single words: fixture clips trimmed to their speech and joined per character (touching and 300 ms apart), transcribed with Clipper's settings, word edges compared with the known joins (raw and moved to the quietest 10 ms frame); then every word cut at its own times with 0, 40 and 80 ms of margin and transcribed again alone |

## Running it

Git Bash, repository root, no `PYTHON*` or `PIP_*` variables:

```bash
export CLIPPER_MODELS='%USERPROFILE%\CrossVoiceClipper\.local\live-s3\models'
P=.local/live-s3/models/engine/python/python.exe
$P -I research/n2-phrase-composer/word_times.py .local/fixtures/s1 .local/evidence/n2-20261210
```

About two minutes on an RTX 5090.
