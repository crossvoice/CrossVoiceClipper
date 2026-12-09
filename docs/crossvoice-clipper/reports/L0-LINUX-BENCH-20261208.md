# L0 · The Linux bench · measurement report

Slice L0's candidate (ROADMAP): the Linux bench PC and the engine measured on it. Written 2026-12-08. Every result here is
**live-executed by me** over SSH; none is checked by hand, and the Linux clips were not listened to. Detail and evidence
paths are in the EXPERIMENT_LOG entries of that date.

## 1. The bench

| Part | What it is |
| --- | --- |
| PC | My second PC (D142): AMD Ryzen 9 5900X (24 threads), 62 GB, NVMe with 856 GB free |
| GPU | **NVIDIA GeForce RTX 3080 Ti, 12 GB**, compute capability 8.6. D142 and the setup steps named an RTX 3080; the card is the Ti |
| System | Kubuntu 26.04.1 LTS (D143), kernel 7.0, glibc 2.43, Plasma 6.6 on Wayland |
| Driver | NVIDIA 620.73.04 from Ubuntu (`ubuntu-drivers install`); Vulkan lists the card and llvmpipe. Secure Boot is off on this PC |
| Setup | Me, from the [setup steps](L0-KUBUNTU-SETUP-20261208.md) |
| Access | SSH from the Windows PC with a key made for this PC only; I work as the normal user, without sudo |

Two notes for whoever runs things there: `systemd-inhibit` is refused over SSH (polkit asks for interactive authentication),
so a long run cannot keep the PC awake by itself, and I turned sleep off in Power Management. A script piped from
Windows PowerShell into `sh -s` arrives with a byte-order mark; copy the file instead.

## 2. What was measured

The ROADMAP planned to measure the engine's parts on Linux outside the .NET Host. L1 was built first (the parts that need no
Linux PC do not wait for L0), so they were measured through L1's Host and its live checks instead: the same parts, plus the
Host that will run them.

| Part | Result on the bench |
| --- | --- |
| Download and install | From an empty data folder: 9.33 GB downloaded, verified against the catalog's SHA-256 and installed in **202 s**; 13.3 GB kept; 18.1 GB required while installing |
| Python inference process | Linux CPython with the 60-wheel lock (`tools/models/pip_linux.py`): torch 2.8.0+cu128 found CUDA 12.8 through the `nvidia-*` wheels' libraries on `LD_LIBRARY_PATH`; the engine check loaded and ran transcription, voices, sounds, laughter and denoise on the GPU in 6.5 s |
| llama-server (Vulkan) | Qwen 3.5 4B loaded in **4.8 s** with **2.87 GB** of GPU memory (10.3 s and 2.92 GB on the RTX 5090 at `s8.2`); its GPU memory is read from nvidia-smi's compute processes; a request without the key in `LLAMA_API_KEY` was refused; releasing it left no GPU memory |
| FFmpeg | Installed from its tar.xz and used for both files' preparation and the masters |
| Deno, yt-dlp | Installed and verified; not run (no link download in these checks) |
| S5's chain | My two Tarkov videos: prepared in 23 s, extracted in **252 s** into 215 clips, 72 published, 143 pending; no failure, no missing master. `s8.2` on the RTX 5090: 211, 84 and 127 in 178 s |
| Test suite (`l1.1`) | 269 passed, 0 failed, 16 skipped (Windows only) |

## 3. The GPU floor (D62)

D62's floor is an RTX 3070. The RTX 3080 Ti is above it: Clipper's probe reports «Compatible» (driver 620.73.04 over Linux's
floor of 570.124.06). With 12 GB, the recommended Qwen 3.5 4B and the audio models fit together; this run does not measure
the larger models a user may import.

## 4. Not covered

- Ubuntu 24.04 (glibc 2.39, the floor the Linux wheels were resolved for): D143 targets it, and this PC runs 26.04.
- A card at the floor itself (8 GB, an RTX 3070) on Linux.
- The Trash as the desktop's file manager shows it (the suite checks the Trash's files and layout on real mounts).
- A link download with Deno and yt-dlp.
- Listening to the Linux clips.

## 5. Closing L0

The bench works for the rest of the milestone: I can copy a Linux build there, run it and bring the evidence back
without touching the bench by hand. L0 closes (ROADMAP) on this report and the bench.
