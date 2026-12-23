"""An image in the assistant, outside the program: the model gets a screenshot with my question and Clipper's guide as a tool, and answers.

python trial.py <llama-server.exe> <model.gguf> <mmproj.gguf|none> <questions.json> <images folder> <evidence folder> [tokens=2048] [shrink=0] [context=32768]
                [steps=6] [fit=MiB] [offload=1] [ub=N] [only=id,id] [count=1]

- Clipper's arguments (LlamaServerLauncher.Arguments): -m, -ngl 99 or --fit on --fit-target, -c, 127.0.0.1, -np 1, --no-webui, --cache-ram 2048, a key;
  plus --mmproj, --image-max-tokens <tokens> (0 leaves the model's own), --no-mmproj-offload with offload=0, -ub with ub=.
- The image goes in the question's own message as a data address, as Clipper would send it; shrink=1 shrinks it first (Lanczos, PNG) to the tokens.
- The steps are M7.3's loop (thinking on, temperature 0.3, top-p 0.8, top-k 20, 8,192 tokens a step) with one tool, guide(search), at most <steps>, then one
  step without tools.
- count=1 also measures each image's tokens: the same short request with and without the image.
Writes run.json (the server's load, the card's memory, the arguments) and answers.json; llama-server.log beside them."""
import base64, io, json, math, os, re, socket, subprocess, sys, time, unicodedata, urllib.request, urllib.error
from collections import Counter

HERE = os.path.dirname(os.path.abspath(__file__))
WIKI = os.path.join(HERE, "..", "..", "docs", "wiki")

INSTRUCTIONS = """You are the assistant inside CrossVoice Clipper, a program on this PC that cuts short voice clips of characters out of episodes and videos, sorts them by character and category, and exports them. The user sent an image with the question: usually a screenshot of Clipper, sometimes of something else.

- Answer the question about the image in the language of the question, briefly and plainly, as in a chat.
- Say only what you can see in the image or what Clipper's guide says. When something in the image is too small or unclear to read, say so; never guess a figure, a name or a state.
- The same for steps: never add a click, a menu or a shortcut that neither the image nor the guide shows.
- Name pages, tabs, buttons and states exactly as the image or the guide writes them.
- To explain what something means or how something is done in Clipper, search the guide with the tool `guide` before answering.
- If the image is not of Clipper, say in one sentence what it seems to be, and that you can only help with Clipper.
- You cannot do anything in Clipper from here, and you have not done anything: say where it is done."""

# ---------------------------------------------------------------- the guide, searched by its words (M7.3's small BM25, as GuideSearch does)

def plain(text):
    text = unicodedata.normalize("NFKD", text.lower())
    return re.sub(r"[^a-z0-9 ]+", " ", "".join(c for c in text if not unicodedata.combining(c)))


def guide_sections():
    sections = []
    for name in sorted(os.listdir(WIKI)):
        if not name.endswith(".md") or name.startswith("_") or name == "README.md": continue
        text = open(os.path.join(WIKI, name), encoding="utf-8").read()
        page, heading, body = name[:-3].replace("-", " "), "", []
        for line in text.split("\n") + ["## "]:
            if line.startswith("## "):
                if body and "".join(body).strip(): sections.append((page, heading, "\n".join(body).strip()))
                heading, body = line[3:].strip(), []
            elif not line.startswith("*["): body.append(line)
    return sections


SECTIONS = guide_sections()
DOCS = [plain(p + " " + h + " " + h + " " + h + " " + b).split() for p, h, b in SECTIONS]
AVG = sum(map(len, DOCS)) / len(DOCS)
DF = Counter(w for d in DOCS for w in set(d))


def guide(search, most=3):
    words = [w for w in plain(search).split() if len(w) > 2]
    def score(d):
        tf = Counter(d)
        return sum(math.log(1 + (len(DOCS) - DF[w] + 0.5) / (DF[w] + 0.5)) * tf[w] * 2.2 / (tf[w] + 1.2 * (0.25 + 0.75 * len(d) / AVG)) for w in words if w in tf)
    best = sorted(range(len(DOCS)), key=lambda i: -score(DOCS[i]))[:most]
    return "\n\n".join(f"[{SECTIONS[i][0]} › {SECTIONS[i][1]}]\n{SECTIONS[i][2][:1800]}" for i in best if score(DOCS[i]) > 0) or "Nothing in the guide."


TOOLS = [{"type": "function", "function": {"name": "guide", "description": "Search Clipper's user guide: how something is done, what a page, a button, a state or a notice means, what to do when something goes wrong.",
                                           "parameters": {"type": "object", "properties": {"search": {"type": "string", "description": "A few words, in the language of the guide's pages you want (Spanish or English)"}},
                                                          "required": ["search"]}}}]

# ---------------------------------------------------------------- the server

def options(argv):
    o = {"tokens": "2048", "shrink": "0", "context": "32768", "steps": "6", "offload": "1", "count": "0"}
    for a in argv:
        if "=" in a: k, v = a.split("=", 1); o[k] = v
    return o


def free_port():
    s = socket.socket(); s.bind(("127.0.0.1", 0)); p = s.getsockname()[1]; s.close(); return p


def card_used_mib():
    try:
        out = subprocess.run(["nvidia-smi", "--query-gpu=memory.used", "--format=csv,noheader,nounits"], capture_output=True, text=True, timeout=20).stdout
        return int(out.strip().split("\n")[0])
    except Exception:
        return None


def start(server_exe, model, mmproj, o, log_path):
    port, key = free_port(), os.urandom(16).hex()
    args = [server_exe, "-m", model]
    args += ["--fit", "on", "--fit-target", o["fit"]] if o.get("fit") else ["-ngl", "99"]
    args += ["-c", o["context"], "--host", "127.0.0.1", "--port", str(port), "-np", "1", "--no-webui", "--cache-ram", "2048", "--api-key", key]
    if mmproj != "none":
        args += ["--mmproj", mmproj]
        if o["tokens"] != "0": args += ["--image-max-tokens", o["tokens"]]
        if o["offload"] == "0": args += ["--no-mmproj-offload"]
    if o.get("ub"): args += ["-ub", o["ub"], "-b", str(max(2048, int(o["ub"])))]
    log = open(log_path, "w", encoding="utf-8", errors="replace")
    before = card_used_mib()
    t0 = time.time()
    proc = subprocess.Popen(args, stdout=log, stderr=subprocess.STDOUT, cwd=os.path.dirname(server_exe))
    url = f"http://127.0.0.1:{port}/"
    while True:
        if proc.poll() is not None: raise SystemExit(f"llama-server exited ({proc.returncode}); see {log_path}")
        try:
            with urllib.request.urlopen(url + "health", timeout=5) as r:
                if r.status == 200: break
        except Exception: pass
        if time.time() - t0 > 600: proc.kill(); raise SystemExit("llama-server not ready in 600 s")
        time.sleep(0.25)
    ready = time.time() - t0
    return proc, url, key, {"args": [a if a != key else "<key>" for a in args[1:]], "ready_s": round(ready, 2), "card_before_mib": before, "card_loaded_mib": card_used_mib()}


def post(url, key, body, timeout=600):
    req = urllib.request.Request(url + "v1/chat/completions", data=json.dumps(body).encode("utf-8"), headers={"Content-Type": "application/json", "Authorization": "Bearer " + key})
    t = time.time()
    try:
        with urllib.request.urlopen(req, timeout=timeout) as r: answer = json.loads(r.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        return {"error": f"{e.code}: {e.read().decode('utf-8', 'replace')[:400]}"}, time.time() - t
    return answer, time.time() - t

# ---------------------------------------------------------------- the image

def image_address(path, tokens, shrink):
    from PIL import Image
    im = Image.open(path).convert("RGB")
    w, h = im.size
    if shrink and tokens:
        scale = 1.0
        while math.ceil(w * scale / 32) * math.ceil(h * scale / 32) > tokens: scale *= 0.99
        if scale < 1: im = im.resize((max(32, round(w * scale)), max(32, round(h * scale))), Image.LANCZOS)
    buf = io.BytesIO(); im.save(buf, "PNG")
    return "data:image/png;base64," + base64.b64encode(buf.getvalue()).decode("ascii"), im.size

# ---------------------------------------------------------------- a question

def ask(url, key, q, image, o):
    messages = [{"role": "system", "content": INSTRUCTIONS},
                {"role": "user", "content": [{"type": "image_url", "image_url": {"url": image}}, {"type": "text", "text": q["question"]}]}]
    steps, answer, t0 = [], "", time.time()
    most = int(o["steps"])
    for n in range(most + 1):
        last = n == most
        body = {"messages": messages, "temperature": 0.3, "top_p": 0.8, "top_k": 20, "max_tokens": 8192, "chat_template_kwargs": {"enable_thinking": True}}
        if not last: body["tools"] = TOOLS
        got, wall = post(url, key, body)
        if "error" in got:
            steps.append({"error": got["error"], "wall_s": round(wall, 2)}); break
        t = got.get("timings", {})
        msg = got["choices"][0]["message"]
        calls = msg.get("tool_calls") or []
        steps.append({"prompt_n": t.get("prompt_n"), "cache_n": t.get("cache_n"), "predicted_n": t.get("predicted_n"), "prompt_ms": round(t.get("prompt_ms", 0)),
                      "predicted_ms": round(t.get("predicted_ms", 0)), "wall_s": round(wall, 2), "finish": got["choices"][0].get("finish_reason"),
                      "searches": [json.loads(c["function"].get("arguments") or "{}").get("search", "") for c in calls if c["function"]["name"] == "guide"]})
        if not calls:
            answer = (msg.get("content") or "").strip(); break
        messages.append({"role": "assistant", "content": msg.get("content") or "", "tool_calls": calls})
        for c in calls:
            try: search = json.loads(c["function"].get("arguments") or "{}").get("search", "")
            except json.JSONDecodeError: search = ""
            messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": guide(search) if c["function"]["name"] == "guide" else "No such tool."})
    return {"id": q["id"], "image": q["image"], "language": q.get("language"), "question": q["question"], "answer": answer, "steps": steps,
            "first_prompt_ms": steps[0].get("prompt_ms") if steps else None, "total_s": round(time.time() - t0, 2)}


def image_tokens(url, key, image):
    body = lambda content: {"messages": [{"role": "user", "content": content}], "max_tokens": 1, "temperature": 0, "chat_template_kwargs": {"enable_thinking": False}}
    a, _ = post(url, key, body([{"type": "image_url", "image_url": {"url": image}}, {"type": "text", "text": "."}]))
    b, _ = post(url, key, body([{"type": "text", "text": "."}]))
    total = lambda r: (r.get("usage") or {}).get("prompt_tokens")
    return (total(a) - total(b)) if total(a) is not None and total(b) is not None else None


def main():
    server_exe, model, mmproj, questions, images, evidence = sys.argv[1:7]
    o = options(sys.argv[7:])
    os.makedirs(evidence, exist_ok=True)
    qs = json.load(open(questions, encoding="utf-8"))
    if o.get("only"): qs = [q for q in qs if q["id"] in o["only"].split(",")]
    proc, url, key, run = start(server_exe, model, mmproj, o, os.path.join(evidence, "llama-server.log"))
    run["options"] = o
    answers, tokens, first = [], {}, True
    try:
        for q in qs:
            address, size = image_address(os.path.join(images, q["image"]), int(o["tokens"]), o["shrink"] == "1")
            if o["count"] == "1" and q["image"] not in tokens: tokens[q["image"]] = image_tokens(url, key, address)
            a = ask(url, key, q, address, o)
            a["sent_size"] = list(size)
            a["image_tokens"] = tokens.get(q["image"])
            answers.append(a)
            if first: run["card_after_first_mib"], first = card_used_mib(), False
            print(f"{q['id']}: {a['total_s']} s, {len(a['steps'])} steps", flush=True)
            json.dump(answers, open(os.path.join(evidence, "answers.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    finally:
        run["card_end_mib"] = card_used_mib()
        proc.kill(); proc.wait(timeout=30)
        json.dump(run, open(os.path.join(evidence, "run.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
