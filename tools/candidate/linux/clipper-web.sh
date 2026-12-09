#!/bin/sh
# CrossVoice Clipper L2: the browser version on Linux, from the bench build (the release's menu entry is S11.3's install.sh). It opens a new tab of the Clipper that
# already has the data folder, or starts one that opens the default browser with a one-time address. Clipper closes by itself
# 10 seconds after the last tab closed with no work running (D144, D154, D168); closing this terminal also closes it.
# usage: sh clipper-web.sh [<data folder>]   (default: ~/.local/share/CrossVoiceClipper)
here="$(cd "$(dirname "$0")" && pwd)"
chmod +x "$here/host/CrossVoiceClipper.Host"
if [ $# -ge 1 ]; then
    exec "$here/host/CrossVoiceClipper.Host" --web --open --data "$1"
fi
exec "$here/host/CrossVoiceClipper.Host" --web --open
