#!/bin/sh
# CrossVoice Clipper L1: runs the whole test suite on Linux and keeps its results under evidence/.
here="$(cd "$(dirname "$0")" && pwd)"
chmod +x "$here/tests/CrossVoiceClipper.Tests" "$here/host/CrossVoiceClipper.Host"
evidence="$here/evidence/suite-$(date -u +%Y%m%dT%H%M%SZ)"
mkdir -p "$evidence"
uname -a > "$evidence/system.txt"
nvidia-smi --query-gpu=name,memory.total,driver_version,compute_cap --format=csv >> "$evidence/system.txt" 2>&1
if "$here/tests/CrossVoiceClipper.Tests" --evidence "$evidence" > "$evidence/output.txt" 2>&1; then status=0; else status=$?; fi
grep -E "^(FAIL|SKIP)" "$evidence/output.txt"
tail -n 1 "$evidence/output.txt"
echo "evidence: $evidence"
exit $status
