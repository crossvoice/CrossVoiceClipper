#!/bin/sh
# S11.3's Ubuntu 24.04 start check (D143, D187), on a Linux PC with bubblewrap and unprivileged user namespaces, as the normal user:
#   sh Test-Ubuntu2404.sh <crossvoice-clipper-…-linux-x64.tar.gz> <engine models folder> <work folder under ~/clipper-bench>
# It downloads Canonical's ubuntu-base 24.04 root file system (verified against its SHA256SUMS), adds the packages an Ubuntu desktop
# has and Clipper needs (libicu74, libvulkan1, libgomp1) plus curl, all inside the work folder, then, as an ordinary user inside it:
#   1. installs the package with install.sh;
#   2. starts the installed Host, opens its launch address with curl and reads the page and /api/status;
#   3. runs the engine's Python (torch, torchaudio, faster-whisper, CTranslate2, SpeechBrain, transformers, soundfile), llama-server,
#      FFmpeg, Deno and yt-dlp from the given models folder, mounted read-only; the GPU is passed through when /dev/nvidia0 exists.
# A container check: glibc 2.39 and 24.04's libraries, the host's kernel and driver, no 24.04 desktop. Results in <work>/results.txt.
set -u
archive=$(cd "$(dirname "$1")" && pwd -P)/$(basename "$1")
models=$(cd "$2" && pwd -P)
work=$3
case "$work" in "$HOME"/clipper-bench/?*) ;; *) echo "the work folder must be inside ~/clipper-bench: $work" >&2; exit 100 ;; esac
[ ! -e "$work" ] || { echo "the work folder already exists: $work" >&2; exit 100; }
mkdir -p "$work"
work=$(cd "$work" && pwd -P)
results="$work/results.txt"
failed=0
pass() { echo "PASS $1" | tee -a "$results"; }
fail() { echo "FAIL $1" | tee -a "$results"; failed=$((failed + 1)); }
note() { echo "NOTE $1" | tee -a "$results"; }

base="https://cdimage.ubuntu.com/ubuntu-base/releases/24.04/release"
curl -fsSL "$base/SHA256SUMS" -o "$work/SHA256SUMS" || { fail "download SHA256SUMS"; exit 1; }
name=$(grep -oE 'ubuntu-base-24\.04(\.[0-9]+)?-base-amd64\.tar\.gz' "$work/SHA256SUMS" | sort -V | tail -n 1)
[ -n "$name" ] || { fail "no amd64 base in SHA256SUMS"; exit 1; }
curl -fsSL "$base/$name" -o "$work/$name" || { fail "download $name"; exit 1; }
( cd "$work" && grep " \*\{0,1\}$name\$" SHA256SUMS | sha256sum -c - ) >> "$results" 2>&1 && pass "rootfs: $name verified" || { fail "rootfs: $name checksum"; exit 1; }

rootfs="$work/rootfs"
mkdir -p "$rootfs"
tar -xzf "$work/$name" -C "$rootfs" --no-same-owner --exclude='dev/*' 2>> "$work/untar.txt"
rm -f "$rootfs/etc/resolv.conf"
cat /etc/resolv.conf > "$rootfs/etc/resolv.conf"
grep -h VERSION= "$rootfs/etc/os-release" >> "$results"

# As root inside the namespace: the packages. apt cannot drop to its own user there (only one id is mapped).
bwrap --unshare-user --uid 0 --gid 0 --bind "$rootfs" / --proc /proc --dev /dev --tmpfs /tmp \
    /usr/bin/env -i PATH=/usr/sbin:/usr/bin:/sbin:/bin DEBIAN_FRONTEND=noninteractive \
    sh -c 'apt-get -o APT::Sandbox::User=root update && apt-get -o APT::Sandbox::User=root install -y --no-install-recommends libicu74 libvulkan1 libgomp1 curl ca-certificates' \
    > "$work/apt.txt" 2>&1 && pass "rootfs: libicu74, libvulkan1, libgomp1 and curl installed" || { fail "rootfs: apt (see apt.txt)"; exit 1; }
bwrap --bind "$rootfs" / --proc /proc --dev /dev /usr/bin/ldd --version 2>&1 | head -n 1 >> "$results"

# As an ordinary user inside it.
mkdir -p "$work/home" "$work/package"
tar -xzf "$archive" -C "$work/package"
pkg=$(cd "$work/package" && ls)
gpu=""
if [ -e /dev/nvidia0 ]; then
    for dev in /dev/nvidia0 /dev/nvidiactl /dev/nvidia-uvm /dev/nvidia-uvm-tools /dev/nvidia-modeset; do
        [ -e "$dev" ] && gpu="$gpu --dev-bind $dev $dev"
    done
    for lib in /usr/lib/x86_64-linux-gnu/libcuda.so.1 /usr/lib/x86_64-linux-gnu/libnvidia-ml.so.1 /usr/bin/nvidia-smi; do
        [ -e "$lib" ] && gpu="$gpu --ro-bind $(readlink -f "$lib") $lib"
    done
    # libcuda.so.1 needs its driver's other libraries; bind every one of the driver's version beside it.
    version=$(readlink -f /usr/lib/x86_64-linux-gnu/libcuda.so.1 | sed 's/.*libcuda\.so\.//')
    for lib in /usr/lib/x86_64-linux-gnu/lib*.so."$version"; do
        [ -e "$lib" ] && gpu="$gpu --ro-bind $lib $lib"
    done
fi
cat > "$work/home/check.sh" <<'EOF'
set -u
out=/home/test/out
mkdir -p "$out"
echo "== install"
sh "/package/$PKG/install.sh" --no-desktop > "$out/install.txt" 2>&1; echo "install exit=$?"
host=/home/test/.local/opt/crossvoice-clipper/host/CrossVoiceClipper.Host
[ -x "$host" ] && echo "installed=yes" || echo "installed=no"
echo "== host"
CROSSVOICE_CLIPPER_NO_BROWSER=1 "$host" --web --stay --data /home/test/data > "$out/host.txt" 2> "$out/host-errors.txt" &
pid=$!
waited=0
while ! grep -q launch "$out/host.txt" 2>/dev/null && [ "$waited" -lt 60 ]; do sleep 0.5; waited=$((waited + 1)); done
launch=$(sed -n 's/.*"launch":"\([^"]*\)".*/\1/p' "$out/host.txt" | head -n 1)
web=$(sed -n 's/.*"web":"\([^"]*\)".*/\1/p' "$out/host.txt" | head -n 1)
echo "launch=${launch:+printed}"
curl -s -c "$out/jar" -o /dev/null -w 'launch_status=%{http_code}\n' "$launch"
curl -s -b "$out/jar" -o "$out/page.html" -w 'page_status=%{http_code}\n' "$web"
grep -q '<div id="root"' "$out/page.html" && echo "page=web client" || echo "page=other"
curl -s -b "$out/jar" -o "$out/status.json" -w 'status_status=%{http_code}\n' "${web}api/status"
head -c 300 "$out/status.json"; echo
kill -TERM "$pid"; wait "$pid"; echo "host exit=$?"
echo "== engine"
py=/models/engine/python/bin/python3
libs=$(ls -d /models/engine/python/lib/python3.*/site-packages/nvidia/*/lib 2>/dev/null | tr '\n' ':')
LD_LIBRARY_PATH="${libs%:}" "$py" -c '
import torch, torchaudio, ctranslate2, faster_whisper, speechbrain, transformers, soundfile, numpy
print("python imports=ok", "torch", torch.__version__, "ctranslate2", ctranslate2.__version__, "faster_whisper", faster_whisper.__version__)
print("torch.cuda=", torch.cuda.is_available(), torch.cuda.get_device_name(0) if torch.cuda.is_available() else "")
print("ctranslate2 cuda devices=", ctranslate2.get_cuda_device_count())
' 2>&1 | tail -n 5
LD_LIBRARY_PATH=/models/engine/llama /models/engine/llama/llama-server --version 2>&1 | tail -n 2
/models/tools/ffmpeg/ffmpeg -hide_banner -version 2>&1 | head -n 1
/models/tools/deno/deno --version 2>&1 | head -n 1
/models/tools/yt-dlp/yt-dlp --version 2>&1 | head -n 1
EOF
# shellcheck disable=SC2086
bwrap --unshare-user --uid 1000 --gid 1000 --bind "$rootfs" / --proc /proc --dev /dev --tmpfs /tmp \
    --bind "$work/home" /home/test --ro-bind "$work/package" /package --ro-bind "$models" /models $gpu \
    /usr/bin/env -i PATH=/usr/bin:/bin HOME=/home/test LANG=C.UTF-8 PKG="$pkg" sh /home/test/check.sh > "$work/check.txt" 2>&1
cat "$work/check.txt" >> "$results"

grep -q '^install exit=0' "$work/check.txt" && grep -q '^installed=yes' "$work/check.txt" && pass "24.04: install.sh installed the package" || fail "24.04: install"
grep -q '^launch_status=30' "$work/check.txt" && grep -q '^page_status=200' "$work/check.txt" && grep -q '^page=web client' "$work/check.txt" && pass "24.04: the Host started and served the web client" || fail "24.04: Host and page"
grep -q '^status_status=200' "$work/check.txt" && pass "24.04: /api/status answered" || fail "24.04: /api/status"
grep -q '^python imports=ok' "$work/check.txt" && pass "24.04: the engine's Python imports its libraries" || fail "24.04: the engine's Python"
grep -q '^torch.cuda= True' "$work/check.txt" && note "24.04: torch sees the GPU through the passed-through driver" || note "24.04: torch does not see a GPU"
grep -qi 'version' "$work/check.txt" && grep -q 'ffmpeg version' "$work/check.txt" && grep -q '^deno ' "$work/check.txt" && pass "24.04: FFmpeg and Deno run" || fail "24.04: FFmpeg or Deno"
grep -q '^version: ' "$work/check.txt" && pass "24.04: llama-server runs" || fail "24.04: llama-server"
grep -qE '^20[0-9]{2}\.[0-9]{2}\.[0-9]{2}' "$work/check.txt" && pass "24.04: yt-dlp runs" || fail "24.04: yt-dlp"
echo "failed: $failed" | tee -a "$results"
exit "$failed"
