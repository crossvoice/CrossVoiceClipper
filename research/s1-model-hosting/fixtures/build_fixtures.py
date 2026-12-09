"""Build the S1 measurement fixtures from the prototype's data, read-only.

I chose excerpts of the prototype's real projects (2026-11-18). This script only
reads the prototype's library and media; it writes 16 kHz mono PCM16 copies and a
manifest under the ignored folder given as the only argument (normally
.local/fixtures/s1). Nothing here is committed.

Two sets:
- clips: published clips of six characters, with the character and category from the
  prototype's fixed file naming (Character_categoryN_text.wav). I kept these in
  the library, so they are the labelled reference for voices, categories and text.
- excerpts: five 180 s windows of long sources (multi-voice series, a Russian link,
  battle cries and a streamer) for long-form transcription, events and timing.
"""

import hashlib
import json
import os
import re
import subprocess
import sys
from pathlib import Path

PROTOTYPE = Path(r"%USERPROFILE%\CVSoundboard")
LIBRARY = PROTOTYPE / "Biblioteca"
MEDIA = Path(os.environ["LOCALAPPDATA"]) / "CVSoundboard" / "Projects"
CLIPS_PER_CHARACTER = 30

CLIP_SETS = [
    ("Mandalorian", "Mando"),
    ("Tarkov_Scav1", "Scav_3"),
    ("Rexnor", "Rexnor"),
    ("Neenoh", "Neenoh"),
    ("Trump", "Trump"),
    ("ChivalrySquireBoy/Output", "Squire_boy"),
]

EXCERPTS = [
    ("futurama-s01e01", LIBRARY / "Futurama" / "Futurama S01 (360p re-dvdrip)"
     / "Futurama S01E01 Space Pilot 3000.mp4", 120, 180),
    ("rickmorty-s01e01", LIBRARY / "Rick&Morty" / "Source"
     / "Rick.and.Morty.S01.COMPLETE.720p.BluRay.x264-GalaxyTV[TGx]"
     / "Rick.and.Morty.S01E01.720p.BluRay.x264-GalaxyTV.mkv", 120, 180),
    ("tarkov-scav", MEDIA / "d0b4d71bb89b4000b5ab8736e5617b7c" / ".state" / "media"
     / "37303d53f154de4e29dffb8d2c982072" / "audio.flac", 60, 180),
    ("squireboy-battlecries", LIBRARY / "ChivalrySquireBoy" / "Squire-Boy-SnapYT.App.mp4", 0, 180),
    ("neenoh-stream", MEDIA / "3ab619cbb8fa4b27aa19404e99cff688" / ".state" / "media"
     / "4d4722a2e38f44d216c3ecfe8adc53ef" / "audio.flac", 1300, 180),
]

NAME = re.compile(r"([a-z]+)(\d+)(?:_(.*))?\Z")


def sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for block in iter(lambda: handle.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def convert(source, target, start=None, duration=None):
    target.parent.mkdir(parents=True, exist_ok=True)
    command = ["ffmpeg", "-nostdin", "-v", "error", "-y"]
    if start is not None:
        command += ["-ss", str(start)]
    command += ["-i", str(source)]
    if duration is not None:
        command += ["-t", str(duration)]
    command += ["-vn", "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le", str(target)]
    subprocess.run(command, check=True)


def select(files, count):
    """Deterministic spread across categories: round-robin over sorted categories."""
    by_category = {}
    for item in files:
        by_category.setdefault(item["category"], []).append(item)
    for items in by_category.values():
        items.sort(key=lambda i: (i["number"], i["name"]))
    chosen = []
    while len(chosen) < count and any(by_category.values()):
        for category in sorted(by_category):
            if by_category[category] and len(chosen) < count:
                chosen.append(by_category[category].pop(0))
    return chosen


def main(root):
    root = Path(root)
    manifest = {"schema": 1, "clips": [], "excerpts": []}
    for folder, character in CLIP_SETS:
        files = []
        for entry in sorted((LIBRARY / folder).iterdir()):
            if entry.suffix.lower() != ".wav" or not entry.name.startswith(character + "_"):
                continue
            match = NAME.match(entry.stem[len(character) + 1:])
            if not match:
                continue
            files.append({
                "name": entry.name,
                "path": entry,
                "category": match[1],
                "number": int(match[2]),
                "text": (match[3] or "").replace("_", " "),
            })
        for item in select(files, CLIPS_PER_CHARACTER):
            target = root / "clips" / character / item["name"]
            convert(item["path"], target)
            manifest["clips"].append({
                "id": f"{character}/{item['name']}",
                "file": target.relative_to(root).as_posix(),
                "character": character,
                "language": "ru" if character == "Scav_3" else "en",
                "category": item["category"],
                "text": item["text"],
                "sha256": sha256(target),
            })
        print(f"{character}: {sum(c['character'] == character for c in manifest['clips'])} clips")
    for identifier, source, start, duration in EXCERPTS:
        target = root / "excerpts" / f"{identifier}.wav"
        convert(source, target, start, duration)
        manifest["excerpts"].append({
            "id": identifier,
            "file": target.relative_to(root).as_posix(),
            # Known per source, as D18 sets it after detection or correction; used by the
            # fixed-language runs only.
            "language": "ru" if identifier.startswith("tarkov") else "en",
            "start_in_source": start,
            "seconds": duration,
            "sha256": sha256(target),
        })
        print(f"excerpt {identifier}")
    with open(root / "manifest.json", "w", encoding="utf-8") as handle:
        json.dump(manifest, handle, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main(sys.argv[1])
