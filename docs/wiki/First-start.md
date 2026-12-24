The first time you open Clipper, a short guide in three steps sets it up: first the language and the library folder, then the download of the engine and the models, and last what to look for, the category templates. You only do this once.

## Step 1: language and library folder

1. **Language.** Choose it from the list, where you can type to find it. Clipper starts with the first of Windows' languages that it has (or of your browser's, in the browser version), and the change applies at once. It is also the language every clip's text is translated into.
2. **Library folder.** This is where each project gets its own subfolder, with the downloaded sources, the WAV master clips and their catalog. A season of a series can take several GB, so if you have another drive with more space, choose it now.
3. Select «Continue».

You can change both later in [Settings](Settings).

## Step 2: download the models

Clipper works offline: the engine and the models are downloaded once, checked and kept on your PC. The table shows each download with its size, progress and status.

- **You do not need to wait.** The download goes on while you use Clipper, and you can follow it in «Models», in the side menu, which shows its percentage. You can create projects and add sources right away; extracting clips needs the engine and the four audio models.
- **Disk space.** With the recommended language model the download is about 34 GB and takes about 38 GB once installed; keep about 40 GB free on the drive of Clipper's data folder (see [Installing](Installing)). With Qwen 3.5 4B, the lighter one Clipper suggests to a PC with less than 32 GB of system memory, it is about 8 GB and 13 GB. If it does not fit, Clipper shows «Not enough space on drive …» with how much to free; free it and select «Retry».
- **Connection lost.** The download pauses and resumes on its own where it stopped when the connection comes back, also after closing Clipper.
- **Every file is checked** after downloading; a wrong file is deleted and downloaded again. Once everything is installed, Clipper runs a check of the engine on your graphics card.

The language model can be changed later in «Models». Select «Continue».

## Step 3: what to look for

![Step 3 of the first start with the two built-in templates](images/132B-first-start-templates-en.png)

Each project starts from a template of categories: the lines and sounds Clipper looks for in your sources. The step shows the two built-in templates, **Game communication** (short game calls, laughter, screams and effort) and **Squire Boy** (the commands of CrossVoice Overlay's Squire Boy Profile), with their first categories. Choose one to start with and select «Continue»: Clipper opens **Categories** with that template selected, so you can check or adjust it (see [Categories and templates](Categories-and-templates)).

While you have no project, Categories shows «Start here.» with **Create the first project**, which opens **Projects** with that template chosen (see [Your first project](Your-first-project)). After that, Clipper opens on Projects every time.

## Graphics card

![The Models page during the download, with the graphics card list](images/21A-models-downloading-en.png)

Clipper checks your NVIDIA card before it downloads anything. The «Models» page shows the result under «Graphics card»:

- **Compatible:** the card is listed and everything works.
- **Several cards:** the list lets you choose which one Clipper uses. Cards that cannot run Clipper are not listed, and a line below names them.
- **Below the minimum:** the card shows «below the minimum» in amber, with the warning «Your graphics card is below the minimum». Clipper is designed for an NVIDIA GeForce RTX 3070 or better; with an older card, or one with less than 8 GB of memory, it may be slower or run out of GPU memory. You can still download the models and try; if something fails, it shows in the diagnostics.
- **No compatible card:** Clipper shows «Clipper needs a compatible graphics card» and starts no download. It needs an NVIDIA card from the GeForce GTX 16 or RTX 20 series onward. If you have one, install or update its driver and restart Clipper. You can still create projects meanwhile.

## What can go wrong

- **«The models' engine did not pass the check»:** update your graphics driver and select «Retry»; the details are in the diagnostics.
- **«… could not be downloaded»:** the server did not deliver the file. Try again later.
- **The language model does not load:** close other applications that use the GPU, such as a game, or switch to Qwen 3.5 4B in «Models», which needs less memory. When the recommended model doesn't fit entirely on your card it still loads, with part of it in system memory, and extracting is slower.

For anything else, see [Troubleshooting and reporting](Troubleshooting-and-reporting).

*[Español](Primer-inicio)*
