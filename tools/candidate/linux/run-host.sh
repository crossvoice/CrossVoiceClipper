#!/bin/sh
# CrossVoice Clipper L1: the headless Host on loopback HTTP. It prints its address and a launch address that works once, for 60 s
# (L2), then runs until Ctrl+C (--stay: it does not close by itself without tabs, as the browser version does).
# usage: sh run-host.sh [<data folder>]   (default: ~/.local/share/CrossVoiceClipper)
here="$(cd "$(dirname "$0")" && pwd)"
chmod +x "$here/host/CrossVoiceClipper.Host"
if [ $# -ge 1 ]; then
    exec "$here/host/CrossVoiceClipper.Host" --web --stay --data "$1"
fi
exec "$here/host/CrossVoiceClipper.Host" --web --stay
