Clipper has a setup for Windows and a package for Linux. Both are on the [latest release](https://github.com/crossvoice/CrossVoiceClipper/releases/latest) page. Neither downloads anything while installing: the engine and the models come at the [first start](First-start).

## Before you install

- **Windows:** Windows 10 (version 1809 or later) or Windows 11, x64.
- **Linux:** Ubuntu 24.04 or 26.04 (Kubuntu included), x86-64.
- An NVIDIA graphics card with an up-to-date driver (572.61 or later on Windows, 570.124.06 or later on Linux; check it with `nvidia-smi`). See the [FAQ](FAQ) for which cards work.
- About 40 GB free for the models (on Linux, plan for about 45 GB); about 15 GB (20 on Linux) with the lighter Qwen 3.5 4B.

## Windows

Download `CrossVoiceClipper-<version>-windows-x64-setup.exe`.

1. Run the setup. It installs for your user only, so it needs no administrator rights and shows no UAC prompt.
2. Read the license and continue.
3. On «How do you want to use Clipper?», choose «In its window» (the desktop app), «In the browser» or «Both». Both ways are always installed; this only chooses the Start menu shortcuts. Tick «Also put the shortcuts on the desktop» if you want them there too.
4. Finish, and open Clipper from the last page or from the Start menu.

The program goes to `%LOCALAPPDATA%\Programs\CrossVoice Clipper`.

### SmartScreen

The setup and the app are signed. Windows SmartScreen may still show a notice for a file downloaded from the internet; check that it shows a verified publisher before you continue. If it says the publisher is unknown, do not run the file: download it again from the release page and [verify it](#verifying-the-download).

### Updating

Download the new setup and run it over your install. If Clipper is open, the setup closes it first (the window and the browser version). Your projects, your library, your downloaded models and your settings are not touched, and your shortcut choice is kept.

The first time you open a project with a new version, Clipper updates it by itself. If something interrupts it halfway, the project stays as it was and it is tried again when you open it. Once updated, an earlier version of Clipper may not open it: it tells you so and does not change it.

Clipper tells you when a newer version exists: «A new version is available» appears in the window's title bar with «Download», which opens the release page. It never downloads or installs anything by itself.

### Uninstalling

Uninstall it from Windows' Settings, under installed apps. Clipper asks for confirmation in its own window:

- **Your library is never deleted**, with your projects and clips.
- «Also delete Clipper's data» is unticked by default. Tick it to also remove the engine and the models (about 38 GB with the recommended language model), the settings and the project index. Leave it unticked if you will install Clipper again.

## Linux

Download `crossvoice-clipper-<version>-linux-x64.tar.gz`. On Linux, Clipper runs in your web browser (see [Using it in the browser](Using-it-in-the-browser)).

1. Install the libraries the language model needs, if you do not have them:
   ```sh
   sudo apt install libvulkan1 libgomp1
   ```
2. Unpack the archive and, inside its folder, run the installer as your user (never with `sudo`):
   ```sh
   sh install.sh
   ```
3. Answer whether you also want a shortcut on the desktop (yes by default).
4. Open «CrossVoice Clipper» from your applications menu. It opens in your default browser, on `127.0.0.1`.

The program goes to `~/.local/opt/crossvoice-clipper`. `install.sh` only warns about missing prerequisites; it never installs system packages for you.

### Updating

Unpack the newer package and run its `install.sh` again. A running Clipper is closed first, after asking. Your data and your library are not touched.

### Uninstalling

```sh
sh ~/.local/opt/crossvoice-clipper/uninstall.sh
```

It first asks whether to delete Clipper's data too (no by default). It then removes the program, the menu entry, the icon and the desktop shortcut. Your library is never deleted.

## Where your data lives

| What | Windows | Linux |
| --- | --- | --- |
| The program | `%LOCALAPPDATA%\Programs\CrossVoice Clipper` | `~/.local/opt/crossvoice-clipper` |
| Clipper's data: engine, models, settings, diagnostics | `%LOCALAPPDATA%\CrossVoiceClipper` | `~/.local/share/CrossVoiceClipper` |
| Your library: projects, sources and clips | The folder you choose at the first start | The folder you choose at the first start |
| Exports | The export folder in [Settings](Settings) | The export folder in [Settings](Settings) |

Installing, updating and uninstalling never touch the library.

## Verifying the download

Each file on the release page has a `.sha256` file beside it. Download both into the same folder and compare.

On Windows, in PowerShell:

```powershell
Get-FileHash .\CrossVoiceClipper-<version>-windows-x64-setup.exe -Algorithm SHA256
```

The hash shown must equal the one inside the `.sha256` file (case does not matter).

On Linux:

```sh
sha256sum -c crossvoice-clipper-<version>-linux-x64.tar.gz.sha256
```

It must say `OK`.

*[Español](Instalar)*
