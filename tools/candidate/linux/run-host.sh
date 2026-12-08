#!/bin/sh
# CrossVoice Clipper L1: the headless Host on loopback HTTP. It prints its address and launch address, then runs until Ctrl+C.
# usage: sh run-host.sh [<data folder>]   (default: ~/.local/share/CrossVoiceClipper)
here="$(cd "$(dirname "$0")" && pwd)"
chmod +x "$here/host/CrossVoiceClipper.Host"
if [ $# -ge 1 ]; then
    exec "$here/host/CrossVoiceClipper.Host" --web --data "$1"
fi
exec "$here/host/CrossVoiceClipper.Host" --web
