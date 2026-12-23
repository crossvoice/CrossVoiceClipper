"""Draws ten screens that are not Clipper, as HTML of 2048 x 1152, for the `other` group: a game's menu, an editor, a spreadsheet, a file window, a chat, a
video player, another program's error, a wiki page, an audio editor and another program's settings. Every name and text is made up here.

python make_other.py <html folder>     (then render them as the sheets are, with headless Edge at 2400 x 1350)"""
import sys
from pathlib import Path

OUT = Path(sys.argv[1])
OUT.mkdir(parents=True, exist_ok=True)

BASE = """<!doctype html><html><head><meta charset="utf-8"><style>
html,body{margin:0;width:2048px;height:1152px;overflow:hidden;font-family:"Segoe UI",Arial,sans-serif}
.win{position:absolute;inset:0;display:flex;flex-direction:column}
.bar{height:34px;display:flex;align-items:center;padding:0 14px;font-size:14px;gap:12px}
.grow{flex:1}
table{border-collapse:collapse}
</style></head><body>%s</body></html>"""


def page(name, body):
    (OUT / f"{name}.html").write_text(BASE % body, encoding="utf-8")


# 1 · a game's main menu
page("other-01-game-menu", """
<div class="win" style="background:radial-gradient(circle at 70% 40%,#3a2a12,#0b0b0e 70%);color:#f3e6c8">
<div style="position:absolute;left:120px;top:150px;font-size:92px;font-weight:800;letter-spacing:6px;color:#ffcf6e">IRON VANGUARD</div>
<div style="position:absolute;left:126px;top:265px;font-size:22px;letter-spacing:4px;color:#c9b28a">SEASON 4 · ASHFALL</div>
<div style="position:absolute;left:120px;top:380px;display:flex;flex-direction:column;gap:22px;font-size:40px;font-weight:600">
<span style="color:#fff;border-left:6px solid #ffcf6e;padding-left:18px">PLAY</span><span style="padding-left:24px">LOADOUT</span><span style="padding-left:24px">OPERATORS</span>
<span style="padding-left:24px">BATTLE PASS</span><span style="padding-left:24px">SETTINGS</span><span style="padding-left:24px;color:#9a8a70">QUIT</span></div>
<div style="position:absolute;right:90px;top:90px;width:520px;padding:26px;background:rgba(0,0,0,.55);border:1px solid #6e5a35;border-radius:8px">
<div style="font-size:18px;color:#ffcf6e">NEW OPERATOR</div><div style="font-size:44px;font-weight:700;margin:8px 0">"Kestrel"</div>
<div style="font-size:18px;line-height:1.5;color:#d8c8a8">Recon specialist. Marks enemies through walls for 6 seconds. Unlocks at tier 30.</div></div>
<div style="position:absolute;right:90px;bottom:60px;font-size:16px;color:#9a8a70">Build 4.2.118 · EU-West · 38 ms</div>
</div>""")

# 2 · a code editor
CODE = """import csv
from pathlib import Path

def load_lines(path):
    rows = []
    with open(path, encoding="utf-8") as f:
        for row in csv.DictReader(f):
            if row["speaker"] == "Kestrel":
                rows.append((row["start"], row["text"]))
    return rows

if __name__ == "__main__":
    lines = load_lines(Path("voice_lines.csv"))
    print(len(lines), "lines")"""
page("other-02-code-editor", f"""
<div class="win" style="background:#1e1f22;color:#d4d4d4">
<div class="bar" style="background:#2b2d30;color:#ccc"><b>Notepad Studio</b><span>File</span><span>Edit</span><span>View</span><span>Run</span><span class="grow"></span><span>lines.py — tools</span></div>
<div style="display:flex;flex:1"><div style="width:280px;background:#252629;padding:16px;font-size:15px;line-height:1.9;color:#aaa">TOOLS<br>📁 data<br>&nbsp;&nbsp;voice_lines.csv<br>📄 lines.py<br>📄 README.txt</div>
<pre style="margin:0;padding:24px 30px;font-size:21px;line-height:1.6;font-family:Consolas,monospace;flex:1">{CODE}</pre></div>
<div class="bar" style="background:#007acc;color:#fff;height:28px;font-size:13px">Python 3.13 · UTF-8 · Ln 14, Col 30</div></div>""")

# 3 · a spreadsheet
ROWS = [("S01E01", "The Pilot", "42:10", "31", "Done"), ("S01E02", "Cold Water", "41:55", "27", "Done"), ("S01E03", "Signals", "43:02", "0", "Not started"),
        ("S01E04", "The Long Road", "44:18", "12", "In progress"), ("S01E05", "Echoes", "40:47", "0", "Not started"), ("S01E06", "Homecoming", "45:30", "19", "Done")]
cells = "".join(f'<tr><td style="color:#666">{i + 2}</td>' + "".join(f"<td>{c}</td>" for c in r) + "</tr>" for i, r in enumerate(ROWS))
page("other-03-spreadsheet", f"""
<div class="win" style="background:#fff;color:#222">
<div class="bar" style="background:#1d6f42;color:#fff"><b>GridSheet</b><span>episodes_tracker.grid</span></div>
<div class="bar" style="background:#f3f3f3;border-bottom:1px solid #ddd">Home · Insert · Data · View<span class="grow"></span>fx&nbsp;&nbsp;=SUM(E2:E7)</div>
<table style="margin:0;font-size:20px;width:100%"><tr style="background:#eee"><td></td><td>A · Episode</td><td>B · Title</td><td>C · Length</td><td>D · Lines found</td><td>E · Status</td></tr>
{cells}<tr><td style="color:#666">8</td><td></td><td></td><td><b>Total</b></td><td><b>89</b></td><td></td></tr></table>
<style>td{{border:1px solid #ddd;padding:10px 16px}}</style></div>""")

# 4 · a file window with episodes
FILES = [("S01E01.mkv", "1,21 GB"), ("S01E02.mkv", "1,18 GB"), ("S01E03.mkv", "1,25 GB"), ("S01E04.mkv", "1,30 GB"), ("S01E05.mkv", "1,16 GB"),
         ("S01E06.mkv", "1,33 GB"), ("extras", "Carpeta"), ("subtitulos.zip", "4,2 MB")]
lst = "".join(f'<div style="display:flex;padding:9px 18px;border-bottom:1px solid #eee"><span style="flex:1">{"📁" if s == "Carpeta" else "🎞"} {n}</span><span style="width:200px;color:#666">{s}</span></div>' for n, s in FILES)
page("other-04-file-window", f"""
<div class="win" style="background:#f7f7f7;color:#222;font-size:19px">
<div class="bar" style="background:#e9e9e9"><b>Explorador de archivos</b><span class="grow"></span>— ▢ ✕</div>
<div class="bar" style="background:#fff;border-bottom:1px solid #ddd;font-size:16px">‹ › ↑ &nbsp; Este equipo › Vídeos › Series › Patrulla Galáctica › Temporada 1<span class="grow"></span>🔍 Buscar</div>
<div style="display:flex;flex:1"><div style="width:300px;background:#f0f0f0;padding:18px;line-height:2;font-size:17px">★ Acceso rápido<br>🖥 Escritorio<br>⬇ Descargas<br>🎞 Vídeos<br>🎵 Música</div>
<div style="flex:1;background:#fff"><div style="display:flex;padding:9px 18px;color:#666;border-bottom:1px solid #ddd"><span style="flex:1">Nombre</span><span style="width:200px">Tamaño</span></div>{lst}</div></div>
<div class="bar" style="background:#f0f0f0;font-size:14px">8 elementos</div></div>""")

# 5 · a chat
MSGS = [("Lena", "¿Has sacado ya las frases del capítulo 3?", 0), ("Yo", "Todavía no, me falló la descarga del vídeo", 1),
        ("Lena", "Vale. Para el pack necesitamos al menos 40 por personaje", 0), ("Yo", "Ok, esta noche lo miro", 1), ("Lena", "👍", 0)]
bubbles = "".join(f'<div style="align-self:{"flex-end" if me else "flex-start"};background:{"#d8f8c8" if me else "#fff"};padding:12px 18px;border-radius:14px;max-width:60%;font-size:21px"><b style="font-size:14px;color:#555">{w}</b><br>{t}</div>' for w, t, me in MSGS)
page("other-05-chat", f"""
<div class="win" style="background:#e8e2d8;color:#111">
<div class="bar" style="background:#2a7d6b;color:#fff;height:60px;font-size:20px"><b>Talkline</b><span>· Proyecto voces 🎙</span><span class="grow"></span>3 participantes</div>
<div style="display:flex;flex-direction:column;gap:16px;padding:30px 60px;flex:1">{bubbles}</div>
<div class="bar" style="background:#f4f4f4;height:70px;font-size:19px;color:#888">Escribe un mensaje…</div></div>""")

# 6 · a video player
page("other-06-video-player", """
<div class="win" style="background:#000;color:#fff">
<div style="flex:1;background:linear-gradient(160deg,#1d2b3a,#0b0e12);position:relative">
<div style="position:absolute;left:0;right:0;bottom:120px;text-align:center;font-size:40px;text-shadow:0 2px 6px #000">— We hold the bridge until dawn. No one crosses.</div></div>
<div style="height:90px;background:#111;padding:0 30px;display:flex;align-items:center;gap:24px;font-size:20px">▶ ⏭ 🔊<div style="flex:1;height:6px;background:#444;border-radius:3px"><div style="width:37%;height:100%;background:#e33"></div></div>15:42 / 42:10 &nbsp; CC &nbsp; ⚙ &nbsp; ⛶</div>
<div style="position:absolute;left:30px;top:24px;font-size:22px">FrameView · Patrulla Galáctica S01E01</div></div>""")

# 7 · another program's error
page("other-07-error-dialog", """
<div class="win" style="background:#2d6aa3">
<div style="position:absolute;left:624px;top:380px;width:800px;background:#fff;color:#111;box-shadow:0 20px 60px rgba(0,0,0,.5);border-radius:6px">
<div class="bar" style="background:#f2f2f2;border-bottom:1px solid #ddd;height:42px;font-size:16px"><b>PhotoMerge 2</b><span class="grow"></span>✕</div>
<div style="padding:30px 34px;font-size:20px;line-height:1.5;display:flex;gap:24px"><span style="font-size:54px;color:#c22">⛔</span>
<div><b>No se pudo abrir «vacaciones_2024.pmx»</b><br>El archivo está dañado o se creó con una versión más reciente de PhotoMerge.<br><span style="color:#666;font-size:16px">Código de error: PM-4012</span></div></div>
<div style="padding:0 34px 26px;display:flex;justify-content:flex-end;gap:12px;font-size:18px"><span style="border:1px solid #aaa;padding:8px 22px;border-radius:4px">Detalles</span><span style="background:#1a73e8;color:#fff;padding:8px 26px;border-radius:4px">Aceptar</span></div></div></div>""")

# 8 · a wiki page with voice lines
QUOTES = ["Eyes up, Vanguard. We move on my mark.", "Contact! Two hostiles, rooftop.", "Reloading — cover me!", "Need a medic over here!",
          "Target down. Next.", "Kestrel's watching. Stay sharp."]
ql = "".join(f'<li style="margin:8px 0">“{q}”</li>' for q in QUOTES)
page("other-08-wiki-page", f"""
<div class="win" style="background:#f6f6f6;color:#202122">
<div class="bar" style="background:#fff;border-bottom:1px solid #ccc;height:54px;font-size:18px"><b style="font-size:22px">Iron Vanguard Wiki</b><span class="grow"></span>🔍 Search Iron Vanguard Wiki</div>
<div style="padding:30px 80px;font-size:20px;line-height:1.5;background:#fff;margin:24px 80px;border:1px solid #ddd;flex:1">
<div style="font-size:40px;font-family:Georgia,serif;border-bottom:1px solid #aaa;padding-bottom:6px">Kestrel/Voice lines</div>
<p>These are the voice lines of the operator <b>Kestrel</b>, added in Season 4.</p><h3 style="font-family:Georgia,serif;font-size:28px;margin:18px 0 6px">Match start</h3>
<ul>{ql}</ul><p style="color:#555;font-size:16px">Content is available under CC BY-SA 4.0 unless otherwise noted.</p></div></div>""")

# 9 · an audio editor (with a waveform, like Clipper's, but another program)
import math
bars = "".join(f'<div style="width:5px;height:{20 + int(140 * abs(math.sin(i * 0.37) * math.cos(i * 0.11)))}px;background:#ff8c3a;border-radius:2px"></div>' for i in range(240))
page("other-09-audio-editor", f"""
<div class="win" style="background:#202024;color:#e5e5e5">
<div class="bar" style="background:#2c2c31"><b>WaveCraft</b><span>Archivo</span><span>Editar</span><span>Efectos</span><span>Ver</span><span class="grow"></span>entrevista_final.wav</div>
<div style="display:flex;gap:16px;padding:18px 24px;font-size:18px"><span style="background:#3a3a40;padding:8px 16px;border-radius:6px">▶ Reproducir</span><span style="background:#3a3a40;padding:8px 16px;border-radius:6px">✂ Cortar</span>
<span style="background:#3a3a40;padding:8px 16px;border-radius:6px">Normalizar</span><span style="background:#3a3a40;padding:8px 16px;border-radius:6px">Reducir ruido…</span></div>
<div style="margin:20px 24px;height:340px;background:#141417;border-radius:8px;display:flex;align-items:center;gap:2px;padding:0 20px;overflow:hidden">{bars}</div>
<div style="padding:0 24px;font-size:16px;color:#aaa">Selección: 00:12,400 – 00:15,900 · 48 000 Hz · Estéreo · −14,2 LUFS</div></div>""")

# 10 · another program's settings
page("other-10-settings", """
<div class="win" style="background:#fafafa;color:#222;font-size:19px">
<div class="bar" style="background:#fff;border-bottom:1px solid #ddd;height:56px;font-size:22px"><b>StreamDeck Lite · Preferences</b></div>
<div style="display:flex;flex:1"><div style="width:320px;background:#f0f0f0;padding:24px;line-height:2.2">General<br><b>Audio</b><br>Hotkeys<br>Overlays<br>Account</div>
<div style="padding:30px 50px;line-height:2.4;flex:1"><b style="font-size:26px">Audio</b><br>Output device: <span style="border:1px solid #bbb;padding:4px 12px">Speakers (Realtek)</span><br>
Volume of sound effects: <span style="display:inline-block;width:300px;height:6px;background:#ccc;vertical-align:middle"><span style="display:block;width:70%;height:100%;background:#7a4cf0"></span></span> 70 %<br>
☑ Duck music while a sound plays<br>☐ Play sounds through the microphone<br><span style="background:#7a4cf0;color:#fff;padding:8px 22px;border-radius:5px">Save</span></div></div></div>""")
print("10 screens")
