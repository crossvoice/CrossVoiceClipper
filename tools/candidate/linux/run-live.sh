#!/bin/sh
# CrossVoice Clipper L1: S1's chain (download, install and check the Linux engine into an empty data folder) and then S5's
# chain (prepare and extract the media files given), with their evidence under evidence/.
# usage: sh run-live.sh <data folder> <media file> [<media file>...]
if [ $# -lt 2 ]; then
    echo "usage: sh run-live.sh <data folder> <media file> [<media file>...]" >&2
    exit 2
fi
here="$(cd "$(dirname "$0")" && pwd)"
chmod +x "$here/tests/CrossVoiceClipper.Tests"
data="$1"
shift
stamp="$(date -u +%Y%m%dT%H%M%SZ)"
mkdir -p "$data" "$here/evidence"
echo "S1: provisioning the engine into $data"
if ! "$here/tests/CrossVoiceClipper.Tests" --live-provision "$data" "$here/src/inference/clipper_inference.py" > "$here/evidence/live-provision-$stamp.txt" 2>&1; then
    tail -n 20 "$here/evidence/live-provision-$stamp.txt"
    echo "the provisioning failed; evidence: $here/evidence/live-provision-$stamp.txt"
    exit 1
fi
tail -n 5 "$here/evidence/live-provision-$stamp.txt"
echo "S5: extracting $# file(s)"
"$here/tests/CrossVoiceClipper.Tests" --live-extraction "$data/models" "$data/work-l1" "$here/evidence/live-extraction-$stamp" "$@" \
    > "$here/evidence/live-extraction-$stamp.txt" 2>&1
status=$?
tail -n 20 "$here/evidence/live-extraction-$stamp.txt"
echo "evidence: $here/evidence"
exit $status
