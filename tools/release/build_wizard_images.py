"""Builds the installer's wizard images (115 B, D178) from Clipper's icon (111 A): the side image of the welcome and finish pages
(Inno's area is 202 x 386 at 100 %) and the small image of the inner pages' top corner (58 x 58 at 100 %), each at 100, 125, 150 and
200 % so Inno picks the one that fits the screen's scale. The side image is rendered once at 200 % with headless Microsoft Edge, then
scaled down with Pillow; the small image is the icon on the wizard's background color.

Run from the repository root on Windows, with Pillow installed: python tools/release/build_wizard_images.py
"""

import os
import subprocess
import tempfile
import time
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "tools" / "release" / "assets"
SVG = ROOT / "tools" / "icon" / "clipper.svg"
FONTS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Fonts"
EDGE = Path(os.environ.get("ProgramFiles(x86)", r"C:\Program Files (x86)")) / "Microsoft" / "Edge" / "Application" / "msedge.exe"
BACK = "#141416"  # WizardBackColor (D178)
SCALES = [100, 125, 150, 200]
SIDE = (202, 386)
SMALL = 58

SIDE_HTML = """<!doctype html><html><head><meta charset="utf-8"><style>
@font-face {{ font-family: Noto; src: url("{regular}"); font-weight: 400; }}
@font-face {{ font-family: Noto; src: url("{bold}"); font-weight: 700; }}
html, body {{ margin: 0; width: {w}px; height: {h}px; overflow: hidden; }}
.side {{ width: 100%; height: 100%; background: radial-gradient(120% 70% at 30% 85%, #12304f 0%, #0A0A08 60%); position: relative;
         display: flex; flex-direction: column; align-items: center; justify-content: center; gap: {gap}px; color: #F4F1EB;
         font-family: Noto, sans-serif; }}
.n {{ font-size: {name}px; font-weight: 700; text-align: center; }}
.n em {{ font-style: normal; color: #58A6FF; }}
.s {{ font-size: {sub}px; color: #B6B4BD; letter-spacing: .12em; text-transform: uppercase; text-align: center; margin-top: {subtop}px; }}
.wave {{ position: absolute; bottom: {wb}px; left: 0; right: 0; display: flex; justify-content: center; align-items: center; gap: {wg}px; }}
.wave i {{ display: block; width: {ww}px; border-radius: {ww}px; background: #58A6FF; opacity: .55; }}
</style></head><body><div class="side"><img src="{svg}" width="{icon}" height="{icon}"><div><div class="n">Cross<em>Voice</em></div>
<div class="s">Clipper</div></div><div class="wave">{wave}</div></div></body></html>"""


def shoot(html, width, height, work):
    page = Path(work) / "page.html"
    page.write_text(html, encoding="utf-8")
    shot = Path(work) / "shot.png"
    subprocess.run([str(EDGE), "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={Path(work) / 'profile'}",
                    f"--window-size={width},{height}", "--force-device-scale-factor=1", f"--screenshot={shot}", page.as_uri()],
                   check=True, timeout=60)
    # Edge's launcher can return before its browser process has written the file.
    for _ in range(40):
        if shot.exists() and shot.stat().st_size > 0:
            break
        time.sleep(0.25)
    time.sleep(0.5)
    image = Image.open(shot).convert("RGB").crop((0, 0, width, height))
    image.load()
    return image


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    k = 2  # rendered at 200 %
    w, h = SIDE[0] * k, SIDE[1] * k
    heights = (6, 12, 20, 30, 18, 26, 36, 22, 14, 28, 16, 10, 20, 8)
    wave = "".join(f'<i style="height:{x * k * 0.8:.0f}px"></i>' for x in heights)
    html = SIDE_HTML.format(regular=(FONTS / "NotoSans-Regular.ttf").as_uri(), bold=(FONTS / "NotoSans-Bold.ttf").as_uri(),
                            svg=SVG.as_uri(), w=w, h=h, gap=14 * k, name=19 * k, sub=10 * k, subtop=2 * k, icon=78 * k,
                            wb=22 * k, wg=4 * k, ww=3 * k, wave=wave)
    with tempfile.TemporaryDirectory() as work:
        side = shoot(html, w, h, work)
    icon = Image.open(ROOT / "tools" / "icon" / "crossvoice-clipper.png").convert("RGBA")
    written = []
    for scale in SCALES:
        size = (round(SIDE[0] * scale / 100), round(SIDE[1] * scale / 100))
        path = OUT / f"wizard-side-{scale}.png"
        side.resize(size, Image.LANCZOS).save(path)
        written.append(path)
        edge = round(SMALL * scale / 100)
        small = Image.new("RGBA", (edge, edge), BACK)
        mark = icon.resize((edge, edge), Image.LANCZOS)
        small.alpha_composite(mark)
        path = OUT / f"wizard-small-{scale}.png"
        small.convert("RGB").save(path)
        written.append(path)
    print("written:", *[p.name for p in written])


if __name__ == "__main__":
    main()
