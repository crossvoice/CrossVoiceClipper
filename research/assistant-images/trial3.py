"""Several images with one question (2026-12-23): the model gets them numbered in the question's own message, in the order the panel shows them, and its own tool
looks again at a part of any of them.

python trial3.py <llama-server.exe> <model.gguf> <mmproj.gguf> <questions.json> <images folder> <evidence folder> [tokens=1024] [zooms=6] [steps=10]
                 [context=32768] [fit=MiB] [offload=1] [only=id,id] [count=1]

A question has "images": [file, …] (or one "image"). What changes from trial2.py:
- each image goes after a line «Image N:», then the question and «[Answer in <language>.]»;
- zoom(image, left, top, right, bottom): that part of image N at its own size, in the tool's own result; at most <zooms> a question;
- count=1 measures each image's tokens once; the run records the question's images' tokens, and a request llama-server refuses for its context is recorded as such."""
import base64, io, json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from trial import guide, start, post, image_address, image_tokens, options, TOOLS, card_used_mib

INSTRUCTIONS = """You are the assistant inside CrossVoice Clipper, a program on this PC that cuts short voice clips of characters out of episodes and videos, sorts them by character and category, and exports them. The user sent one or more images with the question, numbered in the order they appear in the message: usually screenshots of Clipper, sometimes of something else.

- Answer the question in the language you are told, briefly and plainly, as in a chat. When there are several images, say which one you mean («la primera», «the third image») where it matters.
- You see each image whole and small. With the tool `zoom` you see any part of any image again at its own size. Before you say a figure, a name, a state or any text that is small in the whole image, zoom on it and read it there; say what the zoomed part shows, not what you expect.
- Say only what you can see in the images or what Clipper's guide says. When something stays unclear after zooming, say so; never guess a figure, a name or a state.
- The same for steps: never add a click, a menu or a shortcut that neither the images nor the guide show.
- Name pages, tabs, buttons and states exactly as the images or the guide write them.
- To explain what something means or how something is done in Clipper, search the guide with the tool `guide` before answering.
- If an image is not of Clipper, say in one sentence what it seems to be, and that you can only help with Clipper.
- You cannot do anything in Clipper from here, and you have not done anything: say where it is done."""

ZOOM = {"type": "function", "function": {"name": "zoom", "description": "See part of one of the user's images again at its own size, to read small text, figures, names and states. image is its number (1 for the first); the other coordinates are thousandths (0-1000) of that image's width and height, from its top left corner.",
                                         "parameters": {"type": "object", "properties": dict({"image": {"type": "integer", "description": "1 for the first image"}},
                                                                                             **{k: {"type": "integer", "description": "0-1000"} for k in ("left", "top", "right", "bottom")}),
                                                        "required": ["image", "left", "top", "right", "bottom"]}}}
LANGUAGE = {"es": "Spanish", "en": "English"}


def part(path, args):
    from PIL import Image
    im = Image.open(path).convert("RGB")
    w, h = im.size
    try: l, t, r, b = (max(0, min(1000, int(args.get(k, d)))) for k, d in (("left", 0), ("top", 0), ("right", 1000), ("bottom", 1000)))
    except (TypeError, ValueError): return None, "The coordinates must be whole numbers from 0 to 1000."
    if r < l: l, r = r, l
    if b < t: t, b = b, t
    if r - l < 50: c = (l + r) // 2; l, r = max(0, c - 25), min(1000, c + 25)
    if b - t < 50: c = (t + b) // 2; t, b = max(0, c - 25), min(1000, c + 25)
    box = (round(w * l / 1000), round(h * t / 1000), max(round(w * r / 1000), round(w * l / 1000) + 1), max(round(h * b / 1000), round(h * t / 1000) + 1))
    buf = io.BytesIO(); im.crop(box).save(buf, "PNG")
    return "data:image/png;base64," + base64.b64encode(buf.getvalue()).decode("ascii"), f"left {l}, top {t}, right {r}, bottom {b}"


def ask(url, key, q, addresses, paths, o):
    content = []
    for i, address in enumerate(addresses, 1):
        content += [{"type": "text", "text": f"Image {i}:"}, {"type": "image_url", "image_url": {"url": address}}]
    content.append({"type": "text", "text": q["question"] + f"\n\n[Answer in {LANGUAGE.get(q.get('language'), 'the language of the question')}.]"})
    messages = [{"role": "system", "content": INSTRUCTIONS}, {"role": "user", "content": content}]
    tools = TOOLS + [ZOOM]
    steps, answer, zooms, t0 = [], "", 0, time.time()
    most, zoom_most = int(o.get("steps", "10")), int(o.get("zooms", "6"))
    for n in range(most + 1):
        body = {"messages": messages, "temperature": 0.3, "top_p": 0.8, "top_k": 20, "max_tokens": 8192, "chat_template_kwargs": {"enable_thinking": True}}
        if n < most: body["tools"] = tools
        got, wall = post(url, key, body)
        if "error" in got:
            steps.append({"error": got["error"], "wall_s": round(wall, 2), "context": "context" in got["error"].lower() or "exceed" in got["error"].lower()}); break
        t = got.get("timings", {})
        msg = got["choices"][0]["message"]
        calls = msg.get("tool_calls") or []
        step = {"prompt_n": t.get("prompt_n"), "cache_n": t.get("cache_n"), "predicted_n": t.get("predicted_n"), "prompt_ms": round(t.get("prompt_ms", 0)),
                "predicted_ms": round(t.get("predicted_ms", 0)), "wall_s": round(wall, 2), "finish": got["choices"][0].get("finish_reason"), "calls": []}
        steps.append(step)
        if not calls:
            answer = (msg.get("content") or "").strip(); break
        messages.append({"role": "assistant", "content": msg.get("content") or "", "tool_calls": calls})
        for c in calls:
            try: args = json.loads(c["function"].get("arguments") or "{}")
            except json.JSONDecodeError: args = {}
            name, cid = c["function"]["name"], c.get("id", "")
            if name == "guide":
                step["calls"].append({"guide": args.get("search", "")})
                messages.append({"role": "tool", "tool_call_id": cid, "content": guide(args.get("search", ""))})
            elif name == "zoom" and zooms >= zoom_most:
                step["calls"].append({"zoom": "refused"})
                messages.append({"role": "tool", "tool_call_id": cid, "content": f"No more zooms for this question ({zoom_most} used). Answer with what you have seen."})
            elif name == "zoom":
                try: n_image = int(args.get("image", 1))
                except (TypeError, ValueError): n_image = 0
                if not 1 <= n_image <= len(paths):
                    step["calls"].append({"zoom": f"image {args.get('image')} not there"})
                    messages.append({"role": "tool", "tool_call_id": cid, "content": f"There are {len(paths)} images, numbered from 1."}); continue
                zooms += 1
                address, where = part(paths[n_image - 1], args)
                step["calls"].append({"zoom": f"image {n_image}, {where}"})
                messages.append({"role": "tool", "tool_call_id": cid, "content": where if address is None else
                                 [{"type": "text", "text": f"Image {n_image}, the part {where}:"}, {"type": "image_url", "image_url": {"url": address}}]})
            else:
                step["calls"].append({name: "unknown"})
                messages.append({"role": "tool", "tool_call_id": cid, "content": "No such tool."})
    return {"id": q["id"], "images": [os.path.basename(p) for p in paths], "language": q.get("language"), "question": q["question"], "answer": answer, "steps": steps,
            "zooms": zooms, "first_prompt_ms": steps[0].get("prompt_ms") if steps else None, "total_s": round(time.time() - t0, 2)}


def main():
    server_exe, model, mmproj, questions, images, evidence = sys.argv[1:7]
    o = options(sys.argv[7:])
    if not any(a.startswith("tokens=") for a in sys.argv[7:]): o["tokens"] = "1024"
    os.makedirs(evidence, exist_ok=True)
    qs = json.load(open(questions, encoding="utf-8"))
    if o.get("only"): qs = [q for q in qs if q["id"] in o["only"].split(",")]
    proc, url, key, run = start(server_exe, model, mmproj, o, os.path.join(evidence, "llama-server.log"))
    run["options"] = o
    answers, tokens, first = [], {}, True
    try:
        for q in qs:
            files = q.get("images") or [q["image"]]
            paths = [os.path.join(images, f) for f in files]
            addresses = [image_address(p, int(o["tokens"]), False)[0] for p in paths]
            if o["count"] == "1":
                for f, a in zip(files, addresses):
                    if f not in tokens: tokens[f] = image_tokens(url, key, a)
            a = ask(url, key, q, addresses, paths, o)
            a["image_tokens"] = sum(tokens.get(f) or 0 for f in files) if o["count"] == "1" else None
            answers.append(a)
            if first: run["card_after_first_mib"], first = card_used_mib(), False
            print(f"{q['id']}: {len(files)} images, {a['total_s']} s, {len(a['steps'])} steps, {a['zooms']} zooms", flush=True)
            json.dump(answers, open(os.path.join(evidence, "answers.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    finally:
        run["card_end_mib"] = card_used_mib()
        proc.kill(); proc.wait(timeout=30)
        json.dump(run, open(os.path.join(evidence, "run.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
