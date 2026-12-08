#!/bin/sh
# CrossVoice Clipper L2: the web client's Playwright checks on this PC, with Chromium (Playwright's Firefox needs libdbus-glib,
# which Kubuntu 26.04 does not have). Needs Node 24 on the PATH, or unpacked in ~/clipper-bench/node. It installs the checks'
# pinned packages and Playwright's Chromium in the user's own folders (no sudo), then runs every check against a real Host with
# the tests' fakes. Results and screens go to evidence/web-<time>.
set -e
here="$(cd "$(dirname "$0")" && pwd)"
if ! command -v node >/dev/null 2>&1 && [ -x "$HOME/clipper-bench/node/bin/node" ]; then
    PATH="$HOME/clipper-bench/node/bin:$PATH"
    export PATH
fi
chmod +x "$here/tests/CrossVoiceClipper.Tests" "$here/host/CrossVoiceClipper.Host"
cd "$here/web-checks"
npm ci --no-audit --no-fund
npx playwright install chromium
stamp="$(date +%Y%m%dT%H%M%S)"
CLIPPER_TESTS_EXE="$here/tests/CrossVoiceClipper.Tests" CLIPPER_WEB_ROOT="$here/host/web" CLIPPER_BROWSER=chromium \
    CLIPPER_EVIDENCE="$here/evidence/web-$stamp" npx playwright test
