#!/usr/bin/env bash
# The voices checks' moment video (N2, 164 A): 12 s of a slowly moving dark gradient with silence, 160x90 VP8 and Opus, which every
# browser plays. It is made here, never kept in Git: the public history holds no audio or video file (tools/publish/scan_history.py).
# CI runs it before the build, so the tests' Fixtures folder is copied with it.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
ffmpeg -v error -f lavfi -i "gradients=s=160x90:c0=0x18202e:c1=0x2a3f5c:c2=0x3b2f55:nb_colors=3:speed=0.015:rate=10:duration=12,format=yuv420p" \
  -f lavfi -i "anullsrc=r=48000:cl=mono" -t 12 -c:v libvpx -b:v 200k -c:a libopus -shortest -y "$here/moment-video.webm"
