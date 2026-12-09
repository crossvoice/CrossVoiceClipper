# A Linux and web version that keeps the Windows desktop app · plan proposal (2026-12-08)

Goal: review where the roadmap stands and plan a version of CrossVoice Clipper that runs on Linux
in a web format. The current Windows desktop app is kept, and a web installation is cross-platform. Clipper is
published as open source on GitHub and linked from the CrossVoice website when it is ready (D133).

**Status:** a proposal. Nothing is decided beyond D133, and nothing was built or run on Linux. It builds on the
[Linux and web GUI audit](LINUX-WEB-GUI-AUDIT-20261207.md) (read-only, baseline `s8.3`), whose facts are not repeated
here.

**Decided on 2026-12-08** (D140–D145), after this proposal. The decisions answer §6:

| §6 | Decision |
| --- | --- |
| 1, 2 | **Before S11** (D140). D57 is superseded: WPF stays the Windows app, and the web client is the Linux installation and a Windows option. S11 then ships both, so L4 is folded into S11 |
| 3 | **React and TypeScript** (D141) |
| 4 | **My second PC**, with an RTX 3080 and Kubuntu, once installed. Everything testable on Windows runs on the RTX 5090 PC (D142) |
| 5 | **Ubuntu LTS** (24.04 and 26.04, Kubuntu included), **as a tar.gz** (D143) |
| 6 | **Later** (D145). The web client opens only on the same PC |
| 7 | **The work goes on** when the browser is minimized, a phone locks or the tab closes. The Host stops only when its work is done and no tab has been open for a while (D144) |

The [ROADMAP](../ROADMAP.md) carries the milestone as L0–L3 before S11. The rest of this document is the proposal as
written.

## 1. Where the roadmap stands

| Slice | State |
| --- | --- |
| S0–S9 | Done. S9 committed as `11806cf` (D132) |
| S10 · Error reports and version notice | Done (D139) and committed as `caf9272`, after the plan was first written: reports without an account (D134) and the version notice from the latest GitHub release (D136) |
| S11 · Installer and first-version acceptance | To do: the installer, the website section, the public GitHub repository with releases (D133, D136), Overlay's link, and two real projects run end to end (D49) |

Outside the slices, NEXT_STEPS keeps these items:

- qualifying an 8 GB card and the RTX 3070 floor;
- third-party notices;
- quiet voices;
- AMD support;
- clips over 10 s in a `.cvo`;
- learning from my review.

## 2. Shape: one engine, two clients

```text
  Windows desktop installation (today)        Web installation (Windows and Linux)
  ------------------------------------        ------------------------------------
  WPF Desktop                                 Browser on the same PC
      |  named pipe, current user only            |  loopback HTTP, per-start secret
      +-------------------+   +-------------------+
                          v   v
                 Host (ASP.NET, the same contracts)
                          |
                 Engine (Domain, Application, Infrastructure)
                          |  small platform adapters: Windows | Linux
                 Python inference, llama-server, FFmpeg, yt-dlp
```

Rules that keep the Windows app and the web version together:

1. **One Engine and one Host** for every installation and both OSes.
   - Platform differences live in small adapters inside `Infrastructure` (the twelve points of the audit's §3), chosen
     when the Host starts.
   - Everything above them is shared, so a fix lands once.
2. **Thin clients.**
   - Product rules live in the Engine and the Host, never in a client.
   - A rule that lives in a WPF ViewModel today moves to the Engine when the web client needs it. Examples: what the add
     dialog asks about tracks, and when a retry is offered.
3. **The same contracts.** The web client's TypeScript types are generated from the Host's contracts (OpenAPI), with a
   maintained check that they still match.
4. **One text catalog.**
   - `Strings.resx` and `Strings.es.resx` stay the source.
   - The web catalogs are generated from them with the same keys.
   - The parity and literal checks (D10) cover both clients.
5. **One library per PC, whichever client opens it.**
   - On Windows, both clients open the same data folder and library, so a user can switch clients without migrating.
   - There is one Host per data folder, as now. A second client says that Clipper is already open in the other one.
6. **The desktop app keeps its named pipe**, which opens no port. Only the web installation listens, on 127.0.0.1, with
   the protections of the audit's §5.3: a per-start secret in an HttpOnly cookie, `Host` and `Origin` checks, no CORS.
7. **Exports stay portable to Windows.** File names follow Windows rules on every OS, because Overlay runs on Windows. A
   `.cvo` made on Linux is copied to the Windows PC.

## 3. Installations

| | Windows · desktop (today) | Windows · web | Linux · web |
| --- | --- | --- | --- |
| Interface | WPF | The default browser | The default browser |
| Started by | The app's shortcut | A shortcut that starts the Host and opens the browser | A `.desktop` launcher that does the same |
| Transport | Named pipe | Loopback HTTP | Loopback HTTP |
| Package | The installer (S11) | The same installer, with an optional «Clipper en el navegador» shortcut | A tar.gz or an AppImage |
| Engine at first start | Downloaded into `%LOCALAPPDATA%`, as now | The same | Downloaded into `~/.local/share` |
| Version notice | The latest GitHub release (D136) | The same | The same, with the Linux asset |
| Error reports | Sent without an account (D134) | The same | The same, with the Linux version |

**GitHub Releases** carry every package. They are built by GitHub Actions on Windows and Ubuntu runners, which run the
tests that need no GPU. GPU and live checks stay on my PC.

**Later, optional:** a container image for a headless GPU machine operated from another PC. That remote use is a
separate decision (§6, decision 6).

## 4. Phases, after S11 (as first planned; moved before S11, D140)

| Phase | Content | Candidate and acceptance |
| --- | --- | --- |
| **L0 · Decisions and a Linux bench** | The decisions of §6. A Linux install on my PC. Measuring the engine on Linux: provisioning per OS, the CUDA libraries, llama-server on Vulkan, S5's live chain | A report; no product change |
| **L1 · Portable engine** | <ul><li>The Engine and the Host target `net10.0`; the Desktop keeps `net10.0-windows`.</li><li>Adapters for the twelve ties, with the two latent Linux bugs fixed (the audit's §3, rows 8 and 9).</li><li>The report redactor learns Linux paths.</li><li>A catalog per OS (the wheel lock and the tools). Pinned FFmpeg builds become release assets of the public repository, with their GPL source.</li><li>The loopback HTTP transport with its protections.</li><li>The test suite runs on Windows and Linux in CI.</li></ul> | <ul><li>The Windows desktop candidate, unchanged, with a regression check by hand.</li><li>A headless Linux Host passing the suite and the live chain.</li></ul> |
| **L2 · Web foundation** | <ul><li>`src/CrossVoiceClipper.Web` with React 19, TypeScript, Vite and Playwright, as Overlay's web tools (D51), served by the Host from the same origin.</li><li>The launcher, and the Host stopping after a quiet period.</li><li>Generated types and catalogs.</li><li>First start, Models and Projects.</li><li>Playwright renders on both OSes.</li><li>Mockups only for screens the web adds: a folder browser served by the Host, «already open», a tab closed with work running.</li></ul> | I open Clipper in a browser on Windows |
| **L3 · Web parity slices** | In the original order: <ul><li>categories and settings (S2);</li><li>sources, with the folder browser and upload for files, and audio tracks (S3, S9);</li><li>voices, with Web Audio playing the Host's PCM (S4);</li><li>extraction (S5);</li><li>the Library with its waveform (S7);</li><li>exports (S8);</li><li>Incidencias, reports and the notice (S9, S10).</li></ul> | Each slice tried by hand in a browser on Windows, and checked on the Linux bench |
| **L4 · Linux release** | <ul><li>Packaging.</li><li>A release with Linux packages, and the website section updated.</li><li>One real project on native Linux from source to a `.cvo` that I import into Overlay on Windows.</li></ul> | The Linux version tried by hand |
| **L5 · AMD on Linux** | ROCm with PyTorch and CTranslate2 with HIP (D64 revisited), when an AMD card at the floor is available | Depends on hardware |

**Relative effort** (inferred):

- L2 and L3 carry most of it: the Desktop is 18k lines with 1,613 strings per language.
- L1 is small to medium.
- L0 is medium, mostly provisioning.

## 5. Keeping two clients

While both clients exist, every new screen is built twice. Three things contain that cost:

- **A parity rule:** a slice with interface work delivers it in both clients, unless I mark it as one client's
  only.
- **Shared ground:** the thin clients, the shared contracts and catalogs (§2), and the HTML mockups, which are already
  the reference for both.
- **A decision point at the end of L3**, after using both clients:
  - **(a)** keep both clients for good;
  - **(b)** one interface: on Windows the web UI runs inside a native window (WebView2). That keeps the Windows
    installer, the Start menu entry and the app's own window, and retires WPF.

  Preferred: decide then, not now.

## 6. Open decisions (as first written; decided in D140–D145)

1. **Order:**
   - the Linux and web milestone after S11 (preferred): the first version ships for Windows as planned and is
     published on GitHub;
   - or before S11, so the installer and the first release are built once for both.
2. **Supersede D57 (Windows only):** Linux enters through the web installation, and WPF stays the Windows desktop app
   (D5).
3. **Web stack:**
   - React with TypeScript, as Overlay's web tools (preferred);
   - or Blazor, which reuses C#, the `.resx` catalogs and some ViewModel logic, but adds a second web stack to the
     CrossVoice family.
4. **Linux bench:**
   - native Linux on a second disk or as dual boot (preferred): real Trash, packaging and Vulkan;
   - or WSL2: CUDA works there, but Vulkan is not representative, and Hyper-V affects the VirtualBox lab.
5. **Distributions and package:** for example the current Ubuntu LTS and Fedora, as an AppImage or a tar.gz.
6. **Remote use:** Clipper on a Linux GPU machine operated from another PC. Either a later decision, with TLS and
   pairing, or never.
7. **The last tab closed during an extraction:** stop the extraction, or let it finish. Today only the open project is
   processed (D40).

## 7. Cheap to settle now, costly later

- **S10's report (done and committed in `caf9272` while this plan was written):**
  - the report names the Windows version, and L1 names the Linux one;
  - the redactor only knows Windows folders, and Linux is L1 work.
- **S11 and the public repository (D133):**
  - **The license.** FFmpeg's GPL build is downloaded at first start, not shipped, and the models keep their own
    licenses.
  - **What is published:**
    - 13 tracked files hold my Windows user path: `README.md`, state documents, reports and
      research scripts;
    - the documents name my projects;
    - all 17 commits carry my personal email address.

    Either publish a fresh history, or rewrite the authors to a GitHub no-reply address before the first push.
  - **CI.** Setting up GitHub Actions for Windows in S11 makes adding Linux in L1 one more matrix entry.
  - **Permanent tool links.** Pinned tool builds as release assets of the public repository also settle the NEXT_STEPS
    item about them.

## 8. Limits

- A proposal: the effort is relative and inferred.
- The facts come from the audit, which ran on `s8.3`, read-only and without Linux. Its three unconfirmed points still
  apply:
  - which GPUs CTranslate2's ROCm wheels cover;
  - llama.cpp's Linux asset names;
  - whether any Linux FFmpeg build has permanent links.
- S10's facts come from its committed source (`caf9272`) and records as of 2026-12-08.
