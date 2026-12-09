"""Builds CrossVoice Clipper's application icon (111 A, D176) from clipper.svg: the Windows .ico for the Desktop's exe, windows and
shortcuts (16 to 256 px), the 256 px PNG for the Linux menu entry, and the web client's favicon. The SVG is rendered once at 1024 px
with headless Microsoft Edge and a transparent background, then scaled down with Pillow.

Run from the repository root on Windows, with Pillow installed: python tools/icon/build_icon.py
"""

import os
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
HERE = ROOT / "tools" / "icon"
SVG = HERE / "clipper.svg"
ICO = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Assets" / "clipper.ico"
PNG = HERE / "crossvoice-clipper.png"
FAVICON = ROOT / "src" / "CrossVoiceClipper.Web" / "public" / "favicon.svg"
EDGE = Path(os.environ.get("ProgramFiles(x86)", r"C:\Program Files (x86)")) / "Microsoft" / "Edge" / "Application" / "msedge.exe"
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def render(size):
    with tempfile.TemporaryDirectory() as work:
        page = Path(work) / "icon.html"
        page.write_text(f'<!doctype html><html><body style="margin:0;background:transparent">'
                        f'<img src="{SVG.as_uri()}" width="{size}" height="{size}" style="display:block"></body></html>', encoding="utf-8")
        shot = Path(work) / "shot.png"
        subprocess.run([str(EDGE), "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={Path(work) / 'profile'}",
                        "--default-background-color=00000000", f"--window-size={size},{size}", "--force-device-scale-factor=1",
                        f"--screenshot={shot}", page.as_uri()], check=True, timeout=60)
        # Edge's launcher can return before its browser process has written the file.
        for _ in range(40):
            if shot.exists() and shot.stat().st_size > 0:
                break
            time.sleep(0.25)
        time.sleep(0.5)
        image = Image.open(shot).convert("RGBA").crop((0, 0, size, size))
        image.load()
        return image


def main():
    big = render(1024)
    if big.getpixel((0, 0))[3] != 0:
        sys.exit("the render has no transparent background")
    images = [big.resize((s, s), Image.LANCZOS) for s in SIZES]
    images[-1].save(ICO, format="ICO", sizes=[(s, s) for s in SIZES], append_images=images[:-1])
    images[-1].save(PNG, format="PNG")
    shutil.copyfile(SVG, FAVICON)
    print("written:", ICO, PNG, FAVICON)


if __name__ == "__main__":
    main()
