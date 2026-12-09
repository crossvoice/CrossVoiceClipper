"""Generate screen 18 (loading screen) mockups as HTML; render.ps1 -Only '18-*' makes the PNGs.

Overlay's cold-start splash (C6-LOGO02, "shuffling layers") recoloured for Clipper. Each
page shows three moments of the same animation at real size (300 x 340 DIP). Geometry is
Overlay's own: 128 x 104 layers in a 200 x 186 design space shown at 150 x 140.
Interface copy is Spanish (my language).
"""

from pathlib import Path

HERE = Path(__file__).parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)

# Overlay's voice wave, relative to a layer's top-left corner.
WAVE = [(18, 52), (32.72, 52), (41, 43.32), (49.28, 62.54), (59.4, 21), (70.44, 80.52),
        (80.56, 38.98), (88.84, 58.2), (96.2, 52), (110, 52)]
# Clipper's own mark (the sidebar logo's bars), scaled to a 128 x 104 layer.
BARS = [(30, 4), (47, 36), (64, 58), (81, 27), (98, 9)]

VARIANTS = {
    "A": dict(
        slug="igual-que-overlay",
        title="A · Igual que Overlay, en azul",
        text="El arte y el fondo de Overlay tal cual. Solo cambia la capa viva: rosa → el azul de Clipper. Conserva la onda de Overlay.",
        bg=("#1A191D", "#0A0A08"), glass="#F4F1EB", ink="#0A0A08", message="#F4F1EB",
        live=("#8CC4FF", "#58A6FF", "#2E86F0"), mark="wave", border="rgba(255,255,255,.08)",
        swatches=[("#58A6FF", "capa viva"), ("#F4F1EB", "capas de cristal"), ("#1A191D", "fondo")]),
    "B": dict(
        slug="marca-clipper",
        title="B · Con la marca de Clipper",
        text="La capa viva dibuja las barras del logo de Clipper en vez de la onda de Overlay. Fondo con un brillo azul muy suave arriba.",
        bg=("#15202E", "#0A0B0E"), glass="#EEF3FA", ink="#0A0A08", message="#F2F6FC",
        live=("#8CC4FF", "#58A6FF", "#2E86F0"), mark="bars", border="rgba(88,166,255,.16)",
        swatches=[("#58A6FF", "capa viva"), ("#EEF3FA", "capas de cristal"), ("#15202E", "brillo del fondo")]),
    "C": dict(
        slug="azul-profundo",
        title="C · Azul profundo",
        text="Toda la ventana en azul: fondo marino, cristal azulado y una capa viva de cian a azul. Las barras de Clipper como en B.",
        bg=("#18304F", "#08111E"), glass="#CFE3FF", ink="#06101E", message="#EAF3FF",
        live=("#7FDBFF", "#3E9BFF", "#2A63E0"), mark="bars", border="rgba(127,191,255,.22)",
        swatches=[("#3E9BFF", "capa viva"), ("#CFE3FF", "capas de cristal"), ("#18304F", "fondo")]),
}

# Three moments: (caption, message, cards). A card is (dx, dy, outline, live, reveal, opacity),
# drawn in order (last on top); dx/dy are offsets from the back position.
FRAMES = [
    ("0,0 s · el logo al aparecer", "Afilando las tijeras…", [
        (0, 0, 1, 0, 12, 1), (24, 30, 1, 0, 12, 1), (48, 60, 0, 1, 116, 1)]),
    ("1,0 s · las capas se barajan", "Recortando los silencios…", [
        (12, 15, 1, 0, 12, 1), (40, 50, .45, .55, 12, 1), (62, 78, 0, 1, 116, .4)]),
    ("1,4 s · la nueva capa dibuja su onda", "Cargando frases ingeniosas…", [
        (0, 0, 1, 0, 12, .55), (24, 30, 1, 0, 12, 1), (48, 60, 0, 1, 70, 1)]),
]


def mark_svg(kind, ink, clip):
    if kind == "wave":
        points = " ".join(f"{x},{y}" for x, y in WAVE)
        return (f'<polyline points="{points}" fill="none" stroke="{ink}" stroke-width="10" '
                f'stroke-linecap="round" stroke-linejoin="round" clip-path="url(#{clip})"/>')
    lines = "".join(f'<line x1="{x}" y1="{52 - h / 2}" x2="{x}" y2="{52 + h / 2}"/>' for x, h in BARS)
    return (f'<g stroke="{ink}" stroke-width="10" stroke-linecap="round" clip-path="url(#{clip})">'
            f'{lines}</g>')


def splash(v, frame_index, cards, message):
    key = f"f{frame_index}"
    defs = (f'<linearGradient id="{key}glass" x1="0" y1="0" x2="1" y2="1">'
            f'<stop offset="0" stop-color="{v["glass"]}" stop-opacity=".78"/>'
            f'<stop offset="1" stop-color="{v["glass"]}" stop-opacity=".22"/></linearGradient>'
            f'<linearGradient id="{key}live" x1="0" y1="0" x2="1" y2="1">'
            f'<stop offset="0" stop-color="{v["live"][0]}"/><stop offset=".5" stop-color="{v["live"][1]}"/>'
            f'<stop offset="1" stop-color="{v["live"][2]}"/></linearGradient>'
            f'<filter id="{key}blur" x="-50%" y="-50%" width="200%" height="200%">'
            f'<feGaussianBlur stdDeviation="9"/></filter>')
    body = []
    for i, (dx, dy, outline, live, reveal, opacity) in enumerate(cards):
        clip = f"{key}c{i}"
        defs += f'<clipPath id="{clip}"><rect x="0" y="0" width="{reveal}" height="104"/></clipPath>'
        x, y = 14 + dx, 13 + dy
        layer = [f'<g transform="translate({x},{y})" opacity="{opacity}">']
        if outline:
            layer.append(f'<rect x="-6" y="-6" width="140" height="116" rx="24" fill="{v["glass"]}" fill-opacity=".04" '
                         f'stroke="url(#{key}glass)" stroke-width="12" opacity="{outline}"/>')
        if live:
            layer.append(f'<g opacity="{live}">'
                         f'<rect x="4" y="10" width="124" height="100" rx="26" fill="#000" opacity=".45" filter="url(#{key}blur)"/>'
                         f'<rect width="128" height="104" rx="26" fill="url(#{key}live)"/>'
                         f'<rect x="1" y="1" width="126" height="102" rx="25" fill="none" stroke="#fff" stroke-opacity=".18" stroke-width="2"/>'
                         f'{mark_svg(v["mark"], v["ink"], clip)}</g>')
        layer.append('</g>')
        body.append("".join(layer))
    svg = (f'<svg width="150" height="140" viewBox="0 0 200 186" overflow="visible"><defs>{defs}</defs>'
           f'{"".join(body)}</svg>')
    return (f'<div class="splash" style="background:radial-gradient(120% 70% at 50% 0%, {v["bg"][0]} 0%, {v["bg"][1]} 62%);'
            f'border-color:{v["border"]}">{svg}<div class="msg" style="color:{v["message"]}">{message}</div></div>')


CSS = """
body{margin:0;width:1600px;height:900px;background:#0E0E10;font-family:'Noto Sans','Segoe UI',sans-serif;color:#F4F4F5}
.board{padding:56px 72px}
.eyebrow{font-size:12px;font-weight:700;letter-spacing:.06em;color:#58A6FF}
h1{font-size:34px;margin:8px 0 6px}
.lead{font-size:15px;color:#A1A1AA;max-width:1100px;line-height:1.5}
.frames{display:flex;gap:64px;justify-content:center;margin-top:44px}
.frame{display:flex;flex-direction:column;align-items:center;gap:14px}
.cap{font-size:13px;color:#A1A1AA}
.splash{width:300px;height:340px;box-sizing:border-box;border:1px solid;border-radius:12px;display:flex;flex-direction:column;
  align-items:center;justify-content:center;box-shadow:0 24px 60px rgba(0,0,0,.55)}
.splash svg{margin-top:6px}
.msg{font-size:14px;font-weight:600;line-height:20px;height:40px;margin:18px 22px 0;text-align:center}
.foot{display:flex;gap:28px;justify-content:center;margin-top:40px;font-size:13px;color:#A1A1AA}
.sw{display:flex;align-items:center;gap:8px}
.sw i{width:18px;height:18px;border-radius:4px;border:1px solid rgba(255,255,255,.15);display:inline-block}
"""


def page(letter, v):
    frames = "".join(
        f'<div class="frame">{splash(v, i, cards, msg)}<div class="cap">{cap}</div></div>'
        for i, (cap, msg, cards) in enumerate(FRAMES))
    swatches = "".join(f'<span class="sw"><i style="background:{c}"></i>{label} {c}</span>' for c, label in v["swatches"])
    name = f"18-carga-{letter}-{v['slug']}"
    html = (f'<!doctype html><html lang="es"><head><meta charset="utf-8"><title>{name}</title>'
            f'<link rel="stylesheet" href="../../visual-system/clipper.css"><style>{CSS}</style></head><body><div class="board">'
            f'<div class="eyebrow">18 · PANTALLA DE CARGA · MIENTRAS ARRANCA CLIPPER</div><h1>{v["title"]}</h1>'
            f'<div class="lead">{v["text"]} Mismo comportamiento que Overlay: aparece al abrir Clipper, '
            f'las capas se barajan cada 1,2 s, una frase nueva cada segundo en orden aleatorio, y se funde al '
            f'aparecer la ventana principal. Con las animaciones de Windows desactivadas, el logo se queda quieto.</div>'
            f'<div class="frames">{frames}</div><div class="foot">{swatches}</div></div></body></html>')
    (OUT / f"{name}.html").write_text(html, encoding="utf-8")
    return name


if __name__ == "__main__":
    for letter, variant in VARIANTS.items():
        print(page(letter, variant))
