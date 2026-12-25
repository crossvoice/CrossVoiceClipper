"""Generate the social preview alternatives as HTML; render.ps1 makes the PNGs.

263: the image GitHub shows when a link to the repository is shared, 1280 x 640. Three alternatives over the settled colours, font and
icon. The copy is English, like the README. The characters, lines and categories are made up.
"""

import math
import random
from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

ACCENT = "#58A6FF"
OK = "#69DA9B"
STAR = "#F2C14E"

ICON = ('<svg class="icon" viewBox="0 0 64 64" fill="none"><rect x="0.75" y="0.75" width="62.5" height="62.5" rx="14" fill="#141416" '
        'stroke="#3C3B40" stroke-width="1.5"/><g transform="translate(5 5) scale(1.5)"><rect x="2" y="7" width="22" height="22" rx="5" '
        'stroke="#B6B4BD" stroke-width="2"/><rect x="11" y="3" width="23" height="23" rx="5" fill="#58A6FF"/><path d="M15 15h2M18.5 '
        '11v8M22 8.5v13M25.5 12v6M29 14v2" stroke="#0A0A08" stroke-width="2" stroke-linecap="round"/></g></svg>')

CSS = """
@font-face { font-family: "Noto Sans"; font-weight: 400; src: url("../../assets/fonts/NotoSans-Regular.ttf"); }
@font-face { font-family: "Noto Sans"; font-weight: 600; src: url("../../assets/fonts/NotoSans-SemiBold.ttf"); }
@font-face { font-family: "Noto Sans"; font-weight: 700; src: url("../../assets/fonts/NotoSans-Bold.ttf"); }
* { box-sizing: border-box; margin: 0; }
html, body { width: 1280px; height: 640px; overflow: hidden; }
body { background: #0A0A08; color: #F4F1EB; font-family: "Noto Sans", sans-serif; position: relative; }
.glow { position: absolute; inset: 0; background: radial-gradient(900px 520px at 78% 8%, #17365499, transparent 70%); }
.icon { display: block; flex: none; }
.brand { display: flex; align-items: center; gap: 22px; }
.brand .icon { width: 84px; height: 84px; }
.name { font-weight: 700; font-size: 44px; letter-spacing: -.5px; white-space: nowrap; }
.name em { font-style: normal; color: #58A6FF; }
h1 { font-weight: 700; letter-spacing: -1.5px; line-height: 1.08; }
h1 em { font-style: normal; color: #58A6FF; }
.facts { color: #B6B4BD; font-size: 26px; font-weight: 600; white-space: nowrap; }
.facts i { font-style: normal; color: #58A6FF; padding: 0 12px; }
.clip { display: flex; align-items: center; gap: 18px; background: #141416; border: 1.5px solid #3C3B40; border-radius: 14px; }
.play { flex: none; border-radius: 50%; display: grid; place-items: center; color: #0A0A08; }
.line { font-weight: 600; white-space: nowrap; }
.who { color: #B6B4BD; white-space: nowrap; }
.chip { border: 1.5px solid #58A6FF; color: #91C5FF; background: #101C2A; border-radius: 99px; font-weight: 600; white-space: nowrap; }
"""

CLIPS = [("Follow my lead.", "Captain Vega", "follow", ACCENT), ("Thanks, I owe you.", "Nox", "thanks", OK),
         ("Fall back, now!", "Captain Vega", "retreat", ACCENT), ("Ha, ha, ha!", "Nox", "laugh", OK)]


def play(size, color):
    s = size * .42
    return (f'<span class="play" style="width:{size}px;height:{size}px;background:{color}"><svg width="{s}" height="{s}" viewBox="0 0 10 10">'
            '<path d="M2 .6v8.8L9.4 5z" fill="currentColor"/></svg></span>')


def wave(width, height, segments, step=8, bar=4, seed=7):
    """Bars; `segments` are (from, to, colour) fractions of the width that stand out as the cut clips."""
    rnd = random.Random(seed)
    out = []
    for i in range(int(width / step)):
        x = i * step + (step - bar) / 2
        f = x / width
        seg = next((s for s in segments if s[0] <= f <= s[1]), None)
        env = .3 + .7 * math.sin(math.pi * (f - seg[0]) / (seg[1] - seg[0])) if seg else .16
        h = max(6, height * env * rnd.uniform(.5, 1))
        out.append(f'<rect x="{x:.1f}" y="{(height - h) / 2:.1f}" width="{bar}" height="{h:.1f}" rx="{bar / 2}" fill="{seg[2] if seg else "#3C3B40"}"/>')
    return f'<svg width="{width}" height="{height}" viewBox="0 0 {width} {height}">{"".join(out)}</svg>'


def clip(entry, font, pad, dot):
    text, who, category, color = entry
    return (f'<div class="clip" style="padding:{pad}">{play(dot, color)}<div style="flex:1"><div class="line" style="font-size:{font}px">“{text}”</div>'
            f'<div class="who" style="font-size:{font * .72:.0f}px">{who}</div></div><span class="chip" style="font-size:{font * .72:.0f}px;'
            f'padding:5px 16px 6px">{category}</span></div>')


def page(name, css, body):
    (OUT / f"{name}.html").write_text(f'<!doctype html><html lang="en"><meta charset="utf-8"><title>{name}</title><style>{CSS}{css}</style>'
                                      f'<body><div class="glow"></div>{body}</body></html>', encoding="utf-8")


BRAND = f'<div class="brand">{ICON}<div class="name">Cross<em>Voice</em> Clipper</div></div>'
FACTS = '<div class="facts">Free and open source<i>·</i>Runs on your PC<i>·</i>Windows and Linux</div>'

# A: what it does on the left, the clips it gives on the right
page("263-social-A-frases", """
.a { position: absolute; inset: 0; padding: 60px; display: grid; grid-template-columns: 620px 500px; gap: 40px; }
.a .left { display: flex; flex-direction: column; justify-content: space-between; }
.a h1 { font-size: 64px; white-space: nowrap; }
.a .facts { line-height: 1.5; }
.a .clips { display: flex; flex-direction: column; justify-content: space-between; }
""", f'<div class="a"><div class="left">{BRAND}<h1>Your videos,<br>cut into <em>voice clips</em><br>by character</h1><div class="facts">Free and open source<br>Runs on your PC<i>&middot;</i>Windows and Linux</div></div>'
     f'<div class="clips">{"".join(clip(c, 25, "21px 18px", 54) for c in CLIPS)}</div></div>')

# B: the audio on top, with the clips cut out of it
SEGS = [(.03, .27, ACCENT), (.38, .62, OK), (.73, .97, ACCENT)]
page("263-social-B-onda", """
.b { position: absolute; inset: 0; padding: 50px 60px 52px; display: flex; flex-direction: column; justify-content: space-between; }
.b h1 { font-size: 62px; }
.b .cuts { position: relative; height: 218px; }
.b .cuts svg { position: absolute; left: 0; top: 14px; }
.b .cut { position: absolute; top: 0; height: 218px; border: 2px solid; border-radius: 16px; }
.b .cut b { position: absolute; left: 0; right: 0; bottom: 12px; text-align: center; font-size: 25px; font-weight: 600; white-space: nowrap; }
""", f'<div class="b">{BRAND}<div class="cuts">{wave(1160, 146, SEGS)}'
     + "".join(f'<div class="cut" style="left:{s[0] * 1160 - 10:.0f}px;width:{(s[1] - s[0]) * 1160 + 20:.0f}px;border-color:{s[2]};background:{s[2]}14">'
               f'<b>{t}</b></div>' for s, t in zip(SEGS, ("Vega · follow", "Nox · thanks", "Vega · retreat")))
     + f'</div><h1>Turn your videos into <em>voice clips</em></h1>{FACTS}</div>')

# C: the brand alone, the largest text of the three
page("263-social-C-marca", """
.c { position: absolute; inset: 0; padding: 62px 60px; display: flex; flex-direction: column; align-items: center; justify-content: space-between; text-align: center; }
.c .icon { width: 168px; height: 168px; }
.c .name { font-size: 100px; letter-spacing: -2.5px; line-height: 1; }
.c p { font-size: 44px; font-weight: 600; }
.glow { background: radial-gradient(760px 460px at 50% 18%, #173654, transparent 72%); }
""", f'<div class="c">{ICON}<div class="name">Cross<em>Voice</em> Clipper</div><p>Voice clips from your videos, by character</p>{FACTS}</div>')
