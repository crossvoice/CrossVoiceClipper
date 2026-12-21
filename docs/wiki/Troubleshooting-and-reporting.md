When something fails, Clipper tells you where it happened and records the technical details in its diagnostics, which stay on your PC. This page explains where to look, how to report a problem on GitHub, how you learn about a new version, and what to do about the most common problems.

## Issues

![The Issues button at the bottom of the side menu, with new errors](images/101A-incidencias-en.png)

**Issues** sits at the bottom of the side menu. When errors have been recorded since you last looked, it shows how many. Select it to open the diagnostics window. You can also open it from **Settings** > **View diagnostics**, or from **View in diagnostics** on an error message.

## The diagnostics window

The window lists what happened in the last 7 days, newest first:

- **All**, **Errors** and **Warnings** filter the list.
- Choose an entry to see its **Technical details** below.
- **Open log folder** opens the folder with the log files.
- **Copy details** copies the selected entry.
- **Report on GitHub** prepares a report (see below).

Diagnostics are kept only on your PC, for 7 days. Clipper sends no error reports.

## Report on GitHub

![The diagnostics window with Report on GitHub](images/101A-diagnostico-github-en.png)

If you think you found a bug, you can report it in Clipper's public GitHub repository. Clipper prepares the text; you post it yourself.

1. In the diagnostics window, select **Report on GitHub**.
2. Read the text that will be copied. It is in English, for whoever reads it, and contains Clipper's version and language, your operating system, your graphics card and the errors and warnings of the last 7 days.
3. Select **Copy and open GitHub**. The text goes to the clipboard and a new issue opens in your browser. (**Copy** only copies it.)
4. Paste the text into the issue, write above it what happened and what you were doing, and post it. You need a GitHub account to post.

What the text never contains:

- audio, transcripts, clip texts or voice profiles;
- the names of your projects, files and characters, and the paths of your PC: they are replaced by neutral words such as *project* or *file*;
- the output of the tools Clipper uses, which is left out.

GitHub issues are public, so check the text before you post it. If the text can't be copied, Clipper says so and does not open GitHub; select the text and copy it yourself.

You can also open an issue directly at [github.com/crossvoice/CrossVoiceClipper/issues](https://github.com/crossvoice/CrossVoiceClipper/issues).

## The new-version notice


Once per start, Clipper makes an anonymous check for a newer release on GitHub. When there is one, the title bar shows "A new version is available" next to the version, with **Download**, which opens the release's page in your browser. Clipper never downloads or installs anything by itself: install the new version as described in [Installing](Installing). Clipper's other network contacts are listed in [Does anything leave my PC?](FAQ#does-anything-leave-my-pc).

## Common problems

### "This video is not available"

The link points to a video that is private, asks you to sign in or has been deleted. Age-restricted videos also ask to sign in, so they get this message too. Clipper never uses your account or your browser's cookies, so it can't download them. If you have the video as a file, add the file instead.

Other link messages:

- **It's a playlist**: add its videos one by one.
- **It's a live stream**: add it once it has ended and been saved.
- **This video is protected**: videos with copy protection can't be downloaded.
- **Only YouTube and Twitch links are accepted**.
- **The audio could not be downloaded**: Clipper looks for a newer downloader by itself. Try **Retry** later.

### Your graphics card is below the minimum

Clipper is designed for an NVIDIA GeForce RTX 3070 or better. With an older card (GeForce GTX 16 or RTX 20) or one with less than 8 GB of memory it shows this warning: you can still download the models and try, but it may be slower or run out of GPU memory. If something fails, you'll see it in the diagnostics.

If Clipper says it needs a compatible graphics card, it found no NVIDIA card it can use, or the driver is too old. Install or update the NVIDIA driver (572.61 or later on Windows, 570.124.06 or later on Linux) and restart Clipper. This version supports NVIDIA cards only: AMD comes later, and Intel graphics and macOS are not supported.

### The language model could not be loaded

Usually the model doesn't fit in the graphics card's memory. Close other applications that use the card, such as a game, and try again, or switch to Qwen 3.5 4B in **Models**, which needs less memory. A recommended model that doesn't fit entirely on the card still loads, with part of it in system memory, and its card says it will be slower. An imported model may also not work with this version of Clipper; use another one, such as the recommended model. See [Settings](Settings) for the Models page.

### A source couldn't be extracted

"Couldn't be extracted" means something failed twice while extracting that source; the other sources go on. Select **Retry** on its row in the [Extraction](Extraction) tab. Other source messages:

- **The original can't be found**: the file was moved or its drive is not connected. Connect it again and select **Retry**.
- **No audio**: the file has no audio track or is damaged.
- **No space on (drive) to copy the audio**: free some space or move the library folder in [Settings](Settings); the copy goes on by itself once there is room.
- **The audio tools are missing**: they download with the models. Follow their download in **Models**.

If a problem keeps coming back, report it on GitHub as described above.

*[Español](Problemas-e-informes)*
