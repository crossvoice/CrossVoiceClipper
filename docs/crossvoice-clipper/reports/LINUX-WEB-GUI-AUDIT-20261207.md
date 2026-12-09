# Linux coverage and a web GUI · audit (2026-12-07)

Goal: audit CrossVoice Clipper for Linux coverage, weigh moving the GUI to a web
page instead of a desktop application, and say whether the engine layer can be kept, or even
improved, with cross-platform tools.

**Status:** read-only audit. Nothing was built, changed or run on Linux. Baseline: the finished
candidate s8.3 (D126), HEAD `524e84d`. Web facts were checked on 2026-12-07 and are cited in
[Sources](#sources). Nothing here is decided: Linux stays out of scope by D57 until I decide otherwise.

## 1. Verdict

1. **The engine layer carries over almost whole.** The Engine (16.2k lines), the Host (0.4k) and the
   Python inference process (2.7k) are built on .NET 10, SQLite, FFmpeg, PyTorch, CTranslate2 and
   llama.cpp, which all exist on Linux. The Windows ties are twelve concrete points in about fifteen
   files, several of them behind seams that already exist (§3). D57 foresaw this: «the Engine and the
   Host would mostly carry over».
2. **The GUI has to be rewritten for any Linux support.** The Desktop (18k lines) is WPF with winmm,
   user32 and Windows shell calls. None of it runs on Linux.
3. **If the GUI is rewritten, a web UI served by the Host is a better target than Avalonia:**
   - the Host already speaks HTTP and JSON with server-sent events;
   - its audio routes already return raw PCM, which a browser plays with Web Audio;
   - the approved mockups are already HTML and CSS;
   - CrossVoice already has React, TypeScript, Vite and Playwright web tools
     whose conventions can be copied (D51).

   It also gives one UI for Windows and Linux, and allows remote use: Clipper running on a Linux GPU
   machine, operated from the Windows PC where Overlay runs.
4. **Cross-platform tools can improve the engine in one important place: AMD.** D64 left AMD waiting
   for «CTranslate2 with ROCm on Windows». On Linux, ROCm is AMD's main platform:
   - ROCm 6.4.1 added RDNA 4 (RX 9070, RX 9060 XT);
   - ROCm 7.2.1 lists RDNA 4 and some RDNA 3 cards with PyTorch on Linux;
   - CTranslate2 has had a HIP backend since 4.7.0, and its README sends ROCm users to wheels in
     its GitHub releases.

   AMD support is therefore likely to arrive on Linux before Windows. This is not verified on
   hardware, and which GPUs CTranslate2's ROCm wheels cover is not confirmed.
5. **What not to change:** do not move the models to ONNX or whisper.cpp in .NET «for
   portability». S1 measured that path as slower (4.7–5.1× on NVIDIA) and less accurate. Option B
   (D63) is already more portable than option A would have been, because DirectML is Windows-only.
6. **Cost:** most of the cost is the GUI rewrite and re-validating every accepted screen from S0 to
   S8. The engine is the smaller part. Preferred order: finish the first version on Windows
   (S9–S11) as planned, then make «Linux and a web UI» the next milestone. The alternative is to
   move the GUI to the web before S9, so S9–S11 are built only once (§7).

## 2. Starting point

- **D57 (Windows only):**
  - reasons: Overlay, the main consumer of the exports, runs only on Windows, and only Windows can be
    tested on my hardware;
  - accepted consequence: supporting Linux later means rebuilding the desktop client.
- **D5 and D50:**
  - C# on .NET 10, a WPF desktop and a GUI-independent Engine, split into Engine, Host and Desktop;
  - the Desktop references only the Engine's `Contracts` and `Client`, which a maintained test
    checks.
- **D61–D64:** processing on the GPU only; NVIDIA RTX 3070 or newer only in the first version; AMD
  later.
- **D63:** a Python inference process plus llama-server (Vulkan build).
- **Build settings:** `Directory.Build.props` targets `net10.0-windows` and x64 for every project.

## 3. Windows ties in the Engine and the Host

| # | Point | Where | On Linux | Seam today |
| --- | --- | --- | --- | --- |
| 1 | Target framework `net10.0-windows` | `Directory.Build.props` | `net10.0` for the Engine and the Host; the Desktop keeps `-windows`. With `TreatWarningsAsErrors`, the platform analyzer then lists every remaining Windows-only call | — |
| 2 | Local API over a named pipe for the current user | `HostApp.cs:29-30`, `HostClient.cs:50` | A Unix domain socket in `$XDG_RUNTIME_DIR` with mode 0600 for a native client; loopback TCP for a browser (§5.3) | The transport is set in two places |
| 3 | Child processes die with the Host (Windows job object) | `ChildProcessJob.cs` | No direct equivalent. The inference process can exit when stdin closes and can set `PR_SET_PDEATHSIG` itself. llama-server can be started through a wrapper, or reaped at the next start from recorded PIDs. `PDEATHSIG` fires when the creating thread exits, which matters with .NET thread-pool threads | One class |
| 4 | Per-process GPU memory from Windows' counters | `ProcessGpuMemory.cs`, the `PerformanceCounter` package | NVML or `nvidia-smi --query-compute-apps`. Linux reports per-process memory there; Windows under WDDM usually does not, so Windows keeps its counters | One class |
| 5 | `nvidia-smi` read from System32; driver floor 572.61 | `GpuProbe.cs:28`, Technical Architecture §8 | `nvidia-smi` from the PATH. The Linux driver floor comes from NVIDIA's CUDA 12.8 table, which numbers Linux drivers differently | One class |
| 6 | Recycle Bin: size settings in the registry, `SHFileOperationW`, volume GUIDs | `RecycleBin.cs` | The freedesktop.org Trash specification (the home Trash and `.Trash-$uid` per mount), or `gio trash`. A headless machine has no Trash | `IRecycleBin` exists; tests use a fake one |
| 7 | Hard links and link counts | `ClipperEngine.Models.cs:885` (`CreateHardLink`), `ModelStore.cs:101` (`GetFileInformationByHandle`) | `link(2)` and `stat` (`st_nlink`, `st_ino`, `st_dev`) | Two calls |
| 8 | Same-volume check by path root | `Folders.cs:41-42` | **Latent bug on Linux.** `Path.GetPathRoot` always returns `/`, so every library move counts as same-volume, and a move to another mount fails with a cross-device error. Compare `st_dev` instead | One method |
| 9 | File-name rules from `Path.GetInvalidFileNameChars()` | `ExportNames.cs:68`, `ClipperEngine.Voices.cs:439` | **Latent bug on Linux.** There the list holds only `/` and NUL. A character named «Mando: S1» would be accepted, and its exported files could not be copied to Windows, where Overlay runs. Use the fixed Windows set that `ProjectName.cs` and `Categories.cs` already use | Two lines |
| 10 | `.exe` names for tools and the interpreter; `PIP_CONFIG_FILE=NUL` | `ModelStore.cs:19-30`, `EngineInstaller.cs`, `YtDlpUpdater.cs`, `ChildEnvironment.cs:17` | Names per OS; `/dev/null` | A few lines |
| 11 | Default folders | Host `Program.cs:69`, Desktop `App.xaml.cs:24`, `ClipperEngine.Exports.cs:172` | .NET maps `LocalApplicationData` to `~/.local/share`. `MyDocuments` maps to `$HOME`, so the default export folder needs XDG's documents folder | A few lines |
| 12 | Watched folders | `FolderWatchSet.cs` (`FileSystemWatcher`) | Works on inotify, within the `fs.inotify.max_user_watches` and `max_user_instances` limits. Network mounts send no events; Clipper already scans again after an overflow | Nothing to change |

**Kept on purpose:** Windows' reserved names (CON, NUL…), its forbidden characters, and name
uniqueness that ignores case. They keep libraries and exports portable to Windows, where Overlay
runs.

**Not Windows ties:**
- SQLite: Microsoft.Data.Sqlite bundles native SQLite for Linux;
- SharpCompress and BouncyCastle;
- Kestrel and HttpClient;
- the downloader (HTTP Range, SHA-256) and the catalog fingerprints;
- the domain and the pipeline.

**Windows-only tooling:** the test program (a fake Recycle Bin, a Host on a named pipe), the
candidate build script and `tools/ui-render` (WPF) also need Linux equivalents or replacements.

## 4. The engine on Linux

### 4.1 The Python inference process

- **Code:** independent of the OS (`DEVICE = "cuda"`, `pathlib`, JSON lines over stdio).
  MossFormer2's vendored code is pure Python.
- **Interpreter:** python-build-standalone publishes Linux x86_64 builds.
- **Wheels:** the current lock is Windows-only (`win_amd64` in `model-catalog.json`). Linux needs
  its own lock: the `torch 2.8.0+cu128` manylinux wheel plus the `nvidia-*` runtime wheels it
  depends on. On Linux, cuBLAS, cuDNN 9 and other CUDA libraries are separate packages; on Windows
  they are inside the torch wheel. The size is not measured; expect several GB, as on Windows.
- **CUDA libraries for CTranslate2:** on Linux, CTranslate2 finds cuBLAS 12 and cuDNN 9 through the
  dynamic loader, and faster-whisper's README says the library path must be set before Python
  starts. The Host would set `LD_LIBRARY_PATH` to the installed `nvidia/*/lib` folders, in
  `ChildEnvironment`.
- **Catalog:** packages become per OS, each with its own fingerprint. `build_catalog.py` resolves
  `requirements.in` once per platform.

### 4.2 Tools

| Tool | Windows today | Linux |
| --- | --- | --- |
| llama-server | Official Vulkan build b13030 | The upstream release workflow builds `llama-<tag>-bin-ubuntu-vulkan-x64` (the name pattern in the workflow, still to be confirmed on the release page). It needs a Vulkan driver; NVIDIA's driver ships one |
| FFmpeg 9.0.2 | gyan's GPLv3 build, chosen for its permanent versioned links (D77) | No build with permanent links was confirmed. The safest option is to host pinned builds on CrossVoice's own server. That also settles the NEXT_STEPS item «keeping the S3 tools' links alive» on both OSes. GPL source obligations apply when redistributing |
| Deno 2.9.8 | Official zip | Official Linux x64 zip |
| yt-dlp | `yt-dlp.exe`, updating itself with signed checksums (D77) | `yt-dlp_linux`, or the `yt-dlp` zipapp run by the provisioned CPython. The same signed `SHA2-256SUMS` covers both, so `YtDlpUpdater`'s verification stays |

### 4.3 Improvements that cross-platform tools allow

1. **AMD (D64):** see §1, point 4. On Linux there is one stack per vendor: PyTorch for ROCm plus
   CTranslate2 with HIP. Still missing:
   - confirming which GPUs CTranslate2's ROCm wheels cover (S1's Windows check did not list
     RDNA 4);
   - an AMD card at the floor to qualify on (my PC has none).
2. **Pinned tools hosted by CrossVoice:** see §4.2.
3. **A headless «Clipper server» in a container**, using the NVIDIA Container Toolkit, for a GPU
   machine or home server operated from the web UI. Optional, and only useful with the web UI. I already run Docker on Rocky.
4. **One universal lock** (for example `uv pip compile --universal --generate-hashes`) instead of
   one resolution per OS, with a faster offline install. Optional: today's pip path works, so change
   it only if per-OS locks become a burden.

### 4.4 Not recommended

- **Replacing the Python process with ONNX Runtime or whisper.cpp in .NET:** S1 measured worse
  transcription that was 4.7–5.1× slower on NVIDIA. DirectML is Windows-only and in sustained
  engineering.
- **Preparing for macOS:** it has no CUDA and no NVIDIA, so it is out of scope.

## 5. The GUI

### 5.1 What the Desktop is

- **Size:** 18k lines:
  - ViewModels 8.7k;
  - XAML views 4.4k and their code-behind 2.5k;
  - theme 1.0k, custom controls 0.5k (the waveform), services 0.6k.
- **Texts:** 1,613 localized strings per language (`Strings.resx`, `Strings.es.resx`).
- **Windows-only parts:**
  - WPF itself;
  - `PcmPlayer` on winmm `waveOut` (D89);
  - user32 calls that bring windows to the front (the splash screen and the single instance);
  - `Microsoft.Win32` file and folder dialogs, and `explorer.exe`;
  - files dropped or pasted from the clipboard (Sources).

None of this runs on Linux, so any Linux client is a new client.

### 5.2 Options

| | A · Avalonia | B · Web UI served by the Host | C · WPF on Windows plus another client for Linux |
| --- | --- | --- | --- |
| Code reuse | Part of the C# ViewModels; views and styles rewritten in Avalonia XAML | DTO types generated from the Host's contracts; views, view logic and styles rewritten | None for Linux; two UIs for good |
| Visual reference (D39, D53) | Overlay's WPF look rebuilt as Avalonia styles | The approved mockups are already HTML and CSS: 109 pages with CSS per slice | — |
| Audio playback | A native library (miniaudio, OpenAL or SDL bindings) | The Web Audio API on the Host's PCM pieces, with sample-accurate scheduling | — |
| Off-screen checks | Avalonia.Headless | Headless Playwright screenshots, also on Linux, never touching my mouse or windows | Two sets |
| Remote use | No | Yes (a Linux GPU machine, a Windows PC with Overlay) | No |
| CrossVoice conventions | Outside both (Overlay is WPF, its web tools are React) | The same stack as Overlay's web tools (React 19, TypeScript, Vite, Playwright, axe) | — |
| New risks | Linux desktop integration (X11, Wayland) | A local port's security, file paths and the Host's lifetime (§5.3) | The cost of every slice doubles |

Blazor would keep C# and the DTOs, but it adds a second web stack to the family. React with
TypeScript matches Overlay's web tools. Its TypeScript types would be generated from the contracts (OpenAPI),
with a maintained check that they still match.

### 5.3 What a web UI must solve

1. **Security of the local API.**
   - *Today:* the named pipe admits only the current Windows user and opens no port (Technical
     Architecture §7).
   - *The change:* a browser needs loopback TCP. Any local process can try to connect, and web pages
     can attempt CSRF or DNS rebinding.
   - *Minimum protections:*
     - listen on 127.0.0.1 only, on a random port;
     - pass a secret, made at each start, once through the launch URL, then keep it in an HttpOnly,
       SameSite=Strict cookie;
     - accept only expected `Host` headers;
     - check `Origin` on every change and on the event stream;
     - send no CORS headers.
   - *Where the UI lives:* the Host itself must serve it, from the same origin. Since Chrome 142,
     Chrome's Local Network Access permission gates public sites that call loopback, so the UI
     cannot live on the CrossVoice website.
   - *Remote access* over the local network is a later, separate decision, with TLS and pairing.

   This replaces a settled property, so it needs a decision.
2. **Local paths.** A browser gives no absolute path from its file picker or from a drop. The Engine
   needs paths for sources, watched folders (D78), the library root, the export folder and GGUF
   imports by hard link (s8.1). Options:
   - (a) a folder and file browser served by the Host, which also works remotely;
   - (b) browser upload for file sources. It works because D76 already copies the audio into the
     project, but not for watched folders or 20 GB models;
   - (c) a thin shell with native dialogs.

   Preferred: (a), with (b) for files.
3. **Lifetime.**
   - *Today:* the Desktop starts its Host, and the Host ends with it (parent PID).
   - *With a browser:* a launcher starts the Host, one per data folder as now, and opens the
     browser. The Host survives reloads and serves several tabs: events already go to every
     client, and calls are already serialized. It stops after a quiet period with no tab and no
     running work.
   - *Product decision:* what happens to a running extraction when the last tab closes. Today only
     the open project is processed (D40).
4. **Desktop behaviors to redefine:**
   - the loading screen (D59);
   - the single instance and bringing the window to the front;
   - «open in Explorer» (the Host can open the folder when it is local);
   - pasting files from Explorer;
   - the prompt when leaving with a draft (browsers show only a generic confirmation);
   - the diagnostics window.
5. **Shell or browser.** Start with the default browser, which avoids differences between web
   engines. Add a shell (Tauri, Photino or its fork PhotinoX, Electron) only if a native window is
   wanted. Tauri and Photino use WebKitGTK on Linux, whose rendering varies with the distribution
   and the compositor. Electron renders the same everywhere but bundles a whole Chromium.
6. **Localization:** the same keys move from `.resx` to JSON catalogs, and the parity and
   literal-text checks are rebuilt for the web code.

## 6. Testing on my hardware

- **WSL2:** not installed (`wsl --status`).
  - It runs CUDA on the RTX 5090, so it could test the Linux engine, the provisioning and the Host.
  - Vulkan inside WSL2 goes through Mesa's D3D12 layer, so it is not representative for
    llama-server.
  - Test files must stay on the Linux file system, because inotify does not work on `/mnt/c`.
  - Enabling it turns on Windows' virtual machine platform, which affects the VirtualBox lab. That
    is my call.
- **Native Linux:** desktop integration (Trash, file manager, packaging) and real performance need a
  native install, on a second disk or as dual boot. VirtualBox has no CUDA passthrough.
- **AMD:** qualifying it needs an AMD card at the floor.

## 7. Plan and open decisions

Two possible orders:

- **A · Windows first (preferred):** finish S9–S11 on Windows as planned, then run a «Linux and a
  web UI» milestone. The two latent name issues in §3 (rows 8 and 9) cost little to make explicit at
  any time; on Windows they behave correctly today.
- **B · Web GUI first:** replace WPF before S9, so S9–S11 (including the installer) are built only
  once. This reopens the S0–S8 screens now.

Phases of the milestone in order A:

| Phase | Content | Relative effort |
| --- | --- | --- |
| L0 | Measure the engine on Linux (WSL2 or native): provisioning per OS, the CUDA libraries, llama-server on Vulkan, S5's live chain | Medium |
| L1 | Make the Engine and the Host portable (§3), with the inherited tests running on Windows and Linux | Small to medium |
| L2 | Web UI in parity slices, replacing WPF on Windows too, screen by screen from the settled mockups, with Playwright renders and a re-check by hand | Large: most of the cost |
| L3 | Linux packaging (a tarball or AppImage with a `.desktop` file; the engine still downloads at first start into `~/.local/share`), the version notice and error reports | Medium |
| L4 | Qualify on native Linux; AMD on Linux when a card is available | Depends on hardware |

Open decisions:

1. Supersede D57: is Linux in scope, and in which order (A or B)?
2. Does the web UI also replace WPF on Windows (one UI), superseding D5's WPF client?
3. Loopback TCP with a secret instead of the current user's named pipe (§5.3, point 1), and whether
   remote access is wanted.
4. Paths: a browser served by the Host plus upload, or a native shell.
5. Target distributions (for example the current Ubuntu LTS and Fedora) and the package format.
6. Linux test hardware: WSL2 (which affects VirtualBox), dual boot, an AMD card.
7. Revisit D64: AMD on Linux before Windows.

## 8. Evidence limits

- **Read-only:**
  - nothing was built or run on Linux;
  - line counts come from `wc`;
  - the Windows ties come from reading and searching the source, not from a Linux build. A
    `net10.0` build would give the full list.
- **Web facts:** ROCm, CTranslate2, llama.cpp, Chrome and the shells come from searches on
  2026-12-07 (sources below). Three points are unconfirmed:
  - which GPUs CTranslate2's ROCm wheels cover;
  - llama.cpp's exact Linux asset names;
  - whether any Linux FFmpeg build has permanent links.
- **Effort:** relative and inferred.

## Sources

- AMD ROCm 6.4.1 release notes (RDNA 4): <https://rocm.docs.amd.com/en/docs-6.4.1/about/release-notes.html>
- AMD ROCm 7.2.1 for Linux, release notes: <https://www.amd.com/en/resources/support-articles/release-notes/RN-AMDGPU-LINUX-ROCM-7-2-1.html>
- ROCm on Radeon, Linux support matrices: <https://rocm.docs.amd.com/projects/radeon-ryzen/en/latest/docs/compatibility/compatibilityryz/native_linux/native_linux_compatibility.html>
- CTranslate2 releases (4.7.0, ROCm HIP): <https://www.github.com/OpenNMT/CTranslate2/releases>
- CTranslate2 on PyPI (ROCm wheels on GitHub releases): <https://pypi.org/project/ctranslate2>
- faster-whisper README (cuBLAS 12, cuDNN 9, library path): <https://github.com/SYSTRAN/faster-whisper>
- llama.cpp release workflow (Linux Vulkan asset name): <https://sources.debian.org/src/llama.cpp/8064%2Bdfsg-1/.github/workflows/release.yml>
- Chrome Local Network Access: <https://developer.chrome.com/blog/local-network-access>
- Desktop shells compared (Photino, Tauri, Electron): <https://teamdev.com/mobrowser/blog/top-7-desktop-app-frameworks-in-2026/>
- PhotinoX fork: <https://www.nuget.org/packages/PhotinoX.Native>
