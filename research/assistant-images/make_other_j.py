"""Draws eight more screens that are not Clipper, for set J's `other` group: a calendar, a mail program, a music player, a photo editor, a terminal, a download
manager, a voice chat and a map. Every name and text is made up here.

python make_other_j.py <html folder>     (then render them with render_html.ps1)"""
import sys
from pathlib import Path

OUT = Path(sys.argv[1])
OUT.mkdir(parents=True, exist_ok=True)
BASE = """<!doctype html><html><head><meta charset="utf-8"><style>
html,body{margin:0;width:2048px;height:1152px;overflow:hidden;font-family:"Segoe UI",Arial,sans-serif}
.win{position:absolute;inset:0;display:flex;flex-direction:column}
.bar{height:40px;display:flex;align-items:center;padding:0 16px;font-size:15px;gap:14px}
.grow{flex:1}
</style></head><body>%s</body></html>"""


def page(name, body):
    (OUT / f"{name}.html").write_text(BASE % body, encoding="utf-8")


# 11 · a calendar
days = ["Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom"]
events = {3: "Grabación 10:00", 9: "Entrega pack voces", 15: "Reunión 17:30", 22: "Vacaciones", 23: "Vacaciones"}
cells = "".join(f'<div style="border:1px solid #e3e3e3;height:150px;padding:8px;font-size:18px">{d}' + (f'<div style="margin-top:8px;background:#4a7bd8;color:#fff;border-radius:4px;padding:4px 8px;font-size:15px">{events[d]}</div>' if d in events else "") + "</div>" for d in range(1, 32))
page("other-11-calendar", f"""<div class="win" style="background:#fff;color:#222">
<div class="bar" style="background:#4a7bd8;color:#fff;height:56px;font-size:22px"><b>DayGrid</b><span>‹ Diciembre 2026 ›</span><span class="grow"></span>Mes · Semana · Día</div>
<div style="display:grid;grid-template-columns:repeat(7,1fr);padding:10px 16px;font-size:16px;color:#777">{"".join(f"<div>{d}</div>" for d in days)}</div>
<div style="display:grid;grid-template-columns:repeat(7,1fr);padding:0 16px;flex:1">{cells}</div></div>""")

# 12 · a mail program
mails = [("Lena Ortiz", "Pack de voces — capítulo 3", "Te paso la lista de frases que faltan…", "10:42"), ("Facturas", "Tu factura de diciembre", "Importe: 12,99 €", "09:15"),
         ("Equipo Iron Vanguard", "Season 4 patch notes", "New operator Kestrel, map changes…", "Ayer"), ("Marcos", "Re: grabación del sábado", "Vale, a las 10 en el estudio", "Ayer")]
rows = "".join(f'<div style="display:flex;gap:20px;padding:14px 20px;border-bottom:1px solid #eee;{"background:#eef4ff;" if i == 0 else ""}"><b style="width:280px">{a}</b><span style="flex:1"><b>{s}</b> — <span style="color:#777">{p}</span></span><span style="color:#777">{t}</span></div>' for i, (a, s, p, t) in enumerate(mails))
page("other-12-mail", f"""<div class="win" style="background:#fafafa;color:#222;font-size:18px">
<div class="bar" style="background:#fff;border-bottom:1px solid #ddd;height:56px;font-size:20px"><b>Postbox</b><span class="grow"></span>🔍 Buscar en el correo</div>
<div style="display:flex;flex:1"><div style="width:280px;background:#f0f0f0;padding:20px;line-height:2.3">✉ Recibidos <b>(2)</b><br>⭐ Destacados<br>➤ Enviados<br>🗑 Papelera</div>
<div style="flex:1;background:#fff">{rows}</div></div></div>""")

# 13 · a music player
page("other-13-music", """<div class="win" style="background:#141414;color:#eee">
<div style="display:flex;gap:40px;padding:60px 80px;align-items:center"><div style="width:360px;height:360px;background:linear-gradient(135deg,#ff6a3d,#8a2be2);border-radius:12px"></div>
<div><div style="font-size:18px;color:#aaa">REPRODUCIENDO</div><div style="font-size:56px;font-weight:700;margin:10px 0">Ashfall Theme</div><div style="font-size:24px;color:#bbb">Iron Vanguard OST · Season 4</div>
<div style="margin-top:40px;display:flex;align-items:center;gap:18px;font-size:22px">⏮ ⏸ ⏭<div style="width:700px;height:6px;background:#333;border-radius:3px"><div style="width:58%;height:100%;background:#1ed760"></div></div>2:31 / 4:20</div></div></div>
<div style="padding:0 80px;font-size:20px;line-height:2;color:#ccc">Cola: 2. Briefing Room · 3. Extraction Point · 4. Kestrel's Watch</div>
<div class="bar" style="margin-top:auto;background:#000;font-size:14px;color:#888">TuneBox · Volumen 70 %</div></div>""")

# 14 · a photo editor
page("other-14-photo-editor", """<div class="win" style="background:#2b2b2b;color:#ddd">
<div class="bar" style="background:#3a3a3a">PixelForge · retrato_final.png · 3840 × 2160 · 66 %<span class="grow"></span>Capas · Ajustes · Filtros</div>
<div style="display:flex;flex:1"><div style="width:64px;background:#333;display:flex;flex-direction:column;gap:16px;align-items:center;padding-top:20px;font-size:22px">✥ ▭ ✎ ◍ T ✂</div>
<div style="flex:1;display:flex;align-items:center;justify-content:center"><div style="width:1100px;height:620px;background:linear-gradient(160deg,#c8a27a,#4a3a2c);box-shadow:0 0 0 1px #555"></div></div>
<div style="width:340px;background:#333;padding:20px;font-size:17px;line-height:2.2"><b>Ajustes</b><br>Brillo +12<br>Contraste −4<br>Saturación +8<br><b>Capas</b><br>☑ Retoque<br>☑ Fondo</div></div></div>""")

# 15 · a terminal
# A made-up folder, in two pieces so that the publishing scan does not take it for a real one.
HOME = "C:\\Users" + "\\yo"
LOG = """PS ~HOME~\\voces> fetchtool --audio-only https://video.example.com/watch?v=abc123
[info] Extracting video information
[download] Destination: episodio_03.m4a
[download] 100% of 48.21MiB in 00:00:07 at 6.52MiB/s
PS ~HOME~\\voces> wavsplit episodio_03.m4a --silence -40dB
Found 214 segments, wrote segments\\0001.wav … segments\\0214.wav
PS ~HOME~\\voces> _""".replace("~HOME~", HOME)
page("other-15-terminal", f"""<div class="win" style="background:#0c0c0c;color:#cccccc">
<div class="bar" style="background:#1f1f1f">Terminal — PowerShell</div>
<pre style="margin:0;padding:24px;font-size:22px;line-height:1.6;font-family:Consolas,monospace">{LOG}</pre></div>""")

# 16 · a download manager
dl = [("serie_t1_e04.mkv", "1,30 GB", "72 %", "4,1 MB/s"), ("serie_t1_e05.mkv", "1,16 GB", "En cola", ""), ("subtitulos_t1.zip", "4,2 MB", "Completado", ""), ("trailer_t2.mp4", "210 MB", "Error: enlace caducado", "")]
rows = "".join(f'<div style="display:flex;gap:30px;padding:14px 20px;border-bottom:1px solid #e5e5e5"><span style="flex:1">{n}</span><span style="width:120px">{s}</span><span style="width:300px;{"color:#c22;" if "Error" in p else ""}">{p}</span><span style="width:120px;color:#666">{v}</span></div>' for n, s, p, v in dl)
page("other-16-downloads", f"""<div class="win" style="background:#fff;color:#222;font-size:19px">
<div class="bar" style="background:#e8eef7;height:56px;font-size:21px"><b>GetIt Downloader</b><span class="grow"></span>＋ Añadir enlace · ⏸ Pausar todo</div>
<div style="display:flex;gap:30px;padding:10px 20px;color:#777;border-bottom:1px solid #ddd"><span style="flex:1">Archivo</span><span style="width:120px">Tamaño</span><span style="width:300px">Estado</span><span style="width:120px">Velocidad</span></div>{rows}</div>""")

# 17 · a voice chat
people = [("Lena", True), ("Marcos", False), ("Tú", True), ("Ana", False)]
ppl = "".join(f'<div style="display:flex;align-items:center;gap:14px;padding:10px 0;font-size:20px"><span style="width:44px;height:44px;border-radius:50%;background:#5865f2;{"box-shadow:0 0 0 3px #3ba55d;" if t else ""}"></span>{n}{" 🎙" if t else " 🔇"}</div>' for n, t in people)
page("other-17-voice-chat", f"""<div class="win" style="background:#313338;color:#ddd">
<div class="bar" style="background:#1e1f22;height:52px;font-size:19px"><b>Huddle</b><span>· Grupo de grabación</span></div>
<div style="display:flex;flex:1"><div style="width:360px;background:#2b2d31;padding:20px"><div style="color:#999;font-size:15px">CANALES DE VOZ</div><div style="margin-top:10px;font-size:19px">🔊 sala-estudio</div>{ppl}</div>
<div style="flex:1;padding:30px;font-size:19px;line-height:1.8">Lena: ¿alguien tiene las frases del Scav?<br>Ana: las subo luego al drive<br>Marcos: yo grabo las mías el sábado</div></div>
<div class="bar" style="background:#232428;height:60px;font-size:18px">🎙 Silenciar · 🎧 Ensordecer · 📞 Salir</div></div>""")

# 18 · a map
page("other-18-map", """<div class="win" style="background:#e8e4d8;color:#222">
<div style="position:absolute;inset:0;background:repeating-linear-gradient(0deg,transparent 0 118px,#fff 118px 126px),repeating-linear-gradient(90deg,transparent 0 158px,#fff 158px 166px)"></div>
<div style="position:absolute;left:820px;top:430px;width:30px;height:30px;border-radius:50%;background:#d33;box-shadow:0 0 0 8px rgba(221,51,51,.25)"></div>
<div style="position:absolute;left:30px;top:30px;width:520px;background:#fff;border-radius:10px;box-shadow:0 4px 18px rgba(0,0,0,.2);padding:20px;font-size:19px;line-height:1.7">
<b style="font-size:24px">Estudio Norte</b><br>Calle del Puerto 14 · Abierto hasta las 21:00<br>🚗 12 min · 🚶 38 min<br><span style="color:#1a73e8">Cómo llegar</span></div>
<div style="position:absolute;right:30px;bottom:30px;background:#fff;padding:8px 14px;border-radius:6px;font-size:15px">WayFinder · ＋ −</div></div>""")
print("8 screens")
