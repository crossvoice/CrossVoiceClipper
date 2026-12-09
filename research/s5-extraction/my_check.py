"""S5 measurement: my check of real special-sound detections (D100).

  build  from scan_real.py's windows.json: about 40 two-second windows of my sources, chosen
         blind to me and shown in a seeded random order:
         - every local peak of laughter, screams or crying at 0.05 or more (the rare groups first);
         - then peaks of any group, spread over high (>= 0.4), middle (0.15-0.4) and low (0.05-0.15)
           scores, at least 2 s apart;
         - a few windows without transcribed words that no group flags, to catch misses.
         Each window is cut from the 48 kHz WAV with 0.3 s on each side -> page/clips/*.wav,
         page/items.json, page/index.html
  serve  a loopback-only page where I listen and answer; answers go to page/answers.json
         as I give them.
  score  per group and score band, how many of the flagged windows I confirmed
         -> my-check-results.json

Usage (repository root):
  python research/s5-extraction/my_check.py build .local/evidence/s5-20261119/my-check .local/datasets/my-tarkov-voicelines
  python research/s5-extraction/my_check.py serve .local/evidence/s5-20261119/my-check [port]
  python research/s5-extraction/my_check.py score .local/evidence/s5-20261119/my-check
"""

import http.server
import json
import random
import sys
import threading
import wave
from pathlib import Path

GROUPS = ["laughter", "screams", "cryingWhimpering", "sighsEffort"]
SEED = 20261119
ANSWERS = [("laughter", "Risa"), ("screams", "Grito"), ("cryingWhimpering", "Llanto o quejido"),
           ("sighsEffort", "Suspiro o esfuerzo"), ("none", "Ninguno: solo habla u otra cosa"),
           ("unsure", "No lo sé")]


def peaks(rows, group_index=None):
    result = []
    for i, row in enumerate(rows):
        values = row["scores"][:4]
        score = values[group_index] if group_index is not None else max(values)
        left = rows[i - 1]["scores"][:4] if i else None
        right = rows[i + 1]["scores"][:4] if i + 1 < len(rows) else None
        pick = (lambda v: v[group_index]) if group_index is not None else max
        if score >= 0.05 and (left is None or pick(left) <= score) and (right is None or pick(right) < score):
            group = GROUPS[group_index] if group_index is not None else GROUPS[values.index(max(values))]
            result.append({"start": row["start"], "group": group, "score": round(score, 3), "top": row["top"]})
    return result


def words_in(words, start, end):
    return " ".join(w["word"] for w in words if w["end"] > start and w["start"] < end)


def cut(source, target, start, end):
    with wave.open(str(source), "rb") as r:
        rate, width, channels = r.getframerate(), r.getsampwidth(), r.getnchannels()
        a = max(0, int(start * rate))
        b = min(r.getnframes(), int(end * rate))
        r.setpos(a)
        frames = r.readframes(b - a)
    with wave.open(str(target), "wb") as w:
        w.setnchannels(channels)
        w.setsampwidth(width)
        w.setframerate(rate)
        w.writeframes(frames)


def build(out, sources):
    rng = random.Random(SEED)
    windows = json.loads((out / "windows.json").read_text(encoding="utf-8"))
    transcripts = json.loads((out / "candidates.json").read_text(encoding="utf-8"))["transcripts"]
    chosen = []

    def free(file, start):
        return all(c["file"] != file or abs(c["start"] - start) >= 2.0 for c in chosen)

    for file, rows in windows["files"].items():
        for g in range(3):  # laughter, screams, crying: all their peaks
            for p in peaks(rows, g):
                if free(file, p["start"]):
                    chosen.append({"file": file, **p, "band": "rare"})
    bands = {"high": (0.4, 1.01, 14), "middle": (0.15, 0.4, 12), "low": (0.05, 0.15, 8)}
    for band, (low, high, count) in bands.items():
        pool = [(file, p) for file, rows in windows["files"].items() for p in peaks(rows) if low <= p["score"] < high]
        rng.shuffle(pool)
        taken = 0
        for file, p in pool:
            if taken >= count:
                break
            if free(file, p["start"]):
                chosen.append({"file": file, **p, "band": band})
                taken += 1
    controls = [(file, row) for file, rows in windows["files"].items() for row in rows
                if max(row["scores"][:4]) < 0.05 and not words_in(transcripts[file + "-16k"], row["start"], row["start"] + 2)]
    rng.shuffle(controls)
    for file, row in controls[:4]:
        if free(file, row["start"]):
            chosen.append({"file": file, "start": row["start"], "group": None, "score": round(max(row["scores"][:4]), 3),
                           "top": row["top"], "band": "control"})
    rng.shuffle(chosen)
    page = out / "page"
    (page / "clips").mkdir(parents=True, exist_ok=True)
    items = []
    for n, c in enumerate(chosen, 1):
        name = f"{n:02d}.wav"
        cut(Path(sources) / f"{c['file']}-48k.wav", page / "clips" / name, c["start"] - 0.3, c["start"] + 2.3)
        items.append({"n": n, "clip": f"clips/{name}", "file": c["file"], "start": c["start"], "group": c["group"],
                      "score": c["score"], "band": c["band"], "top": c["top"],
                      "words": words_in(transcripts[c["file"] + "-16k"], c["start"] - 0.3, c["start"] + 2.3)})
    (page / "items.json").write_text(json.dumps(items, indent=1, ensure_ascii=False), encoding="utf-8")
    public = [{"n": i["n"], "clip": i["clip"], "words": i["words"]} for i in items]
    (page / "index.html").write_text(PAGE.replace("__ITEMS__", json.dumps(public, ensure_ascii=False))
                                     .replace("__ANSWERS__", json.dumps(ANSWERS, ensure_ascii=False)), encoding="utf-8")
    bands_count = {}
    for i in items:
        bands_count[i["band"]] = bands_count.get(i["band"], 0) + 1
    print(f"{len(items)} windows: {bands_count}")


PAGE = """<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Comprobación de sonidos especiales</title>
<style>
:root{--bg:#0b0d12;--card:#151922;--line:#262c38;--text:#e8ebf1;--muted:#9aa3b2;--accent:#3b82f6;--ok:#22c55e}
body{margin:0;background:var(--bg);color:var(--text);font:15px/1.45 "Segoe UI",system-ui,sans-serif}
main{max-width:920px;margin:0 auto;padding:24px 16px 64px}
h1{font-size:22px;margin:0 0 6px} p{color:var(--muted);margin:0 0 18px}
.bar{position:sticky;top:0;background:var(--bg);padding:10px 0;border-bottom:1px solid var(--line);margin-bottom:16px}
.item{background:var(--card);border:1px solid var(--line);border-radius:10px;padding:14px;margin-bottom:12px}
.item.done{border-color:#1e3a8a}
.head{display:flex;gap:12px;align-items:center;flex-wrap:wrap}
.n{font-weight:600;min-width:28px} audio{height:34px;flex:1;min-width:240px}
.words{color:var(--muted);margin:8px 0 10px;font-style:italic}
.answers{display:flex;flex-wrap:wrap;gap:8px}
button{background:#1c2230;color:var(--text);border:1px solid var(--line);border-radius:8px;padding:7px 12px;cursor:pointer;font:inherit}
button.on{background:var(--accent);border-color:var(--accent);color:#fff}
.saved{color:var(--ok);font-size:13px;margin-left:8px}
</style></head><body><main>
<h1>Comprobación de sonidos especiales</h1>
<p>Escucha cada fragmento de 2,6 s y elige el sonido especial que se oye. Si además hay habla, elige igualmente el sonido especial; si solo hay habla u otra cosa, «Ninguno». Las respuestas se guardan solas.</p>
<div class="bar"><span id="count"></span><span class="saved" id="saved"></span></div>
<div id="list"></div>
</main><script>
const ITEMS = __ITEMS__, ANSWERS = __ANSWERS__;
let answers = {};
const list = document.getElementById('list');
function render(){
  list.innerHTML = '';
  for (const it of ITEMS){
    const div = document.createElement('div'); div.className = 'item' + (answers[it.n] ? ' done' : '');
    div.innerHTML = `<div class="head"><span class="n">${it.n}</span><audio controls preload="none" src="${it.clip}"></audio></div>
      <div class="words">${it.words ? 'Transcrito: «' + it.words + '»' : 'Sin palabras transcritas'}</div><div class="answers"></div>`;
    const box = div.querySelector('.answers');
    for (const [key, label] of ANSWERS){
      const b = document.createElement('button'); b.textContent = label; if (answers[it.n] === key) b.className = 'on';
      b.onclick = () => save(it.n, key); box.appendChild(b);
    }
    list.appendChild(div);
  }
  document.getElementById('count').textContent = `${Object.keys(answers).length} de ${ITEMS.length} respondidos`;
}
async function save(n, key){
  answers[n] = key; render();
  const r = await fetch('answers', {method:'POST', headers:{'Content-Type':'application/json'}, body: JSON.stringify(answers)});
  document.getElementById('saved').textContent = r.ok ? 'Guardado' : 'No se pudo guardar';
}
fetch('answers.json').then(r => r.ok ? r.json() : {}).then(a => { answers = a || {}; render(); }).catch(render);
</script></body></html>
"""


class Handler(http.server.SimpleHTTPRequestHandler):
    lock = threading.Lock()
    allowed = None  # None: this check's ANSWERS; serve-dir sets its own set

    def do_POST(self):
        if self.path != "/answers":
            self.send_error(404)
            return
        length = int(self.headers.get("Content-Length", "0"))
        if length > 100000:
            self.send_error(413)
            return
        data = json.loads(self.rfile.read(length).decode("utf-8"))
        allowed = self.allowed if self.allowed is not None else {key for key, _ in ANSWERS}
        clean = {str(int(k)): v for k, v in data.items() if v in allowed}
        with self.lock:
            (Path(self.directory) / "answers.json").write_text(json.dumps(clean, indent=1), encoding="utf-8")
        self.send_response(204)
        self.end_headers()

    def log_message(self, *args):
        pass


def serve(out, port):
    page = out / "page"

    def handler(*args, **kwargs):
        return Handler(*args, directory=str(page), **kwargs)

    server = http.server.ThreadingHTTPServer(("127.0.0.1", port), handler)
    print(f"http://127.0.0.1:{port}/", flush=True)
    server.serve_forever()


def serve_dir(page, port):
    """Serves another blind page (denoise.py's) whose answers are «1», «2», «3» or «same»."""
    Handler.allowed = {"1", "2", "3", "same"}

    def handler(*args, **kwargs):
        return Handler(*args, directory=str(page), **kwargs)

    server = http.server.ThreadingHTTPServer(("127.0.0.1", port), handler)
    print(f"http://127.0.0.1:{port}/", flush=True)
    server.serve_forever()


def score(out):
    page = out / "page"
    items = json.loads((page / "items.json").read_text(encoding="utf-8"))
    answers = json.loads((page / "answers.json").read_text(encoding="utf-8"))
    rows = []
    for it in items:
        a = answers.get(str(it["n"]))
        rows.append({**it, "answer": a, "agrees": None if a in (None, "unsure") else a == (it["group"] or "none")})
    summary = {}
    for band in ("rare", "high", "middle", "low", "control"):
        part = [r for r in rows if r["band"] == band and r["agrees"] is not None]
        summary[band] = {"answered": len(part), "agrees": sum(r["agrees"] for r in part),
                         "special_heard": sum(r["answer"] not in ("none",) for r in part)}
    by_group = {}
    for g in GROUPS:
        part = [r for r in rows if r["group"] == g and r["agrees"] is not None]
        by_group[g] = {"flagged": len(part), "confirmed": sum(r["agrees"] for r in part),
                       "other_special": sum(r["answer"] not in ("none", g) for r in part)}
    result = {"summary_by_band": summary, "by_group": by_group, "items": rows}
    (out / "my-check-results.json").write_text(json.dumps(result, indent=1, ensure_ascii=False), encoding="utf-8")
    print(json.dumps({"by_band": summary, "by_group": by_group}, indent=1))


if __name__ == "__main__":
    command, out = sys.argv[1], Path(sys.argv[2])
    if command == "build":
        build(out, sys.argv[3])
    elif command == "serve":
        serve(out, int(sys.argv[3]) if len(sys.argv) > 3 else 8765)
    elif command == "serve-dir":
        serve_dir(out, int(sys.argv[3]) if len(sys.argv) > 3 else 8766)
    else:
        score(out)
