"""The second attempt (2026-12-23): the model has its own tools to look at the image, as M6.2's and M7.3's models look things up by themselves.

python trial2.py <llama-server.exe> <model.gguf> <mmproj.gguf> <questions.json> <images folder> <evidence folder> [tokens=1024] [zoom=1] [zooms=4] [steps=8]
                 [lang=1] [context=32768] [fit=MiB] [offload=1] [only=id,id] [count=1] [carrier=tool|user]

What changes from trial.py (whose server, guide and image handling it reuses):
- zoom(left, top, right, bottom), in thousandths of the image's width and height from its top left corner: that part of the image the user sent, cut from it at its
  own size (at least 5 % of each side), shown to the model as an image, which llama-server shrinks to the same tokens as the whole. At most <zooms> a question.
- lang=1: the turn's language is told by name after the question, as Clipper tells it (§36.2), here from the set's own field.
- carrier=tool puts the part in the tool's own result; carrier=user puts it in a user message after a short tool result."""
import base64, io, json, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from trial import guide, start, post, image_address, image_tokens, options, TOOLS

INSTRUCTIONS = """You are the assistant inside CrossVoice Clipper, a program on this PC that cuts short voice clips of characters out of episodes and videos, sorts them by character and category, and exports them. The user sent an image with the question: usually a screenshot of Clipper, sometimes of something else.

- Answer the question about the image in the language you are told, briefly and plainly, as in a chat.
- You see the whole image small. With the tool `zoom` you see any part of it again at its own size. Before you say a figure, a name, a state or any text that is small in the whole image, zoom on it and read it there; say what the zoomed part shows, not what you expect.
- Say only what you can see in the image or what Clipper's guide says. When something stays unclear after zooming, say so; never guess a figure, a name or a state.
- The same for steps: never add a click, a menu or a shortcut that neither the image nor the guide shows.
- Name pages, tabs, buttons and states exactly as the image or the guide writes them.
- To explain what something means or how something is done in Clipper, search the guide with the tool `guide` before answering.
- If the image is not of Clipper, say in one sentence what it seems to be, and that you can only help with Clipper.
- You cannot do anything in Clipper from here, and you have not done anything: say where it is done."""

ZOOM = {"type": "function", "function": {"name": "zoom", "description": "See part of the user's image again at its own size, to read small text, figures, names and states. Coordinates are thousandths (0-1000) of the image's width and height, from its top left corner.",
                                         "parameters": {"type": "object", "properties": {k: {"type": "integer", "description": d} for k, d in (("left", "0-1000"), ("top", "0-1000"), ("right", "0-1000"), ("bottom", "0-1000"))},
                                                        "required": ["left", "top", "right", "bottom"]}}}
LANGUAGE = {"es": "Spanish", "en": "English"}


def part(path, args):
    from PIL import Image
    im = Image.open(path).convert("RGB")
    w, h = im.size
    try: l, t, r, b = (max(0, min(1000, int(args.get(k, d)))) for k, d in (("left", 0), ("top", 0), ("right", 1000), ("bottom", 1000)))
    except (TypeError, ValueError): return None, "The coordinates must be whole numbers from 0 to 1000."
    if r < l: l, r = r, l
    if b < t: t, b = b, t
    # At least 5 % of each side, around the middle of what was asked.
    if r - l < 50: c = (l + r) // 2; l, r = max(0, c - 25), min(1000, c + 25)
    if b - t < 50: c = (t + b) // 2; t, b = max(0, c - 25), min(1000, c + 25)
    box = (round(w * l / 1000), round(h * t / 1000), max(round(w * r / 1000), round(w * l / 1000) + 1), max(round(h * b / 1000), round(h * t / 1000) + 1))
    buf = io.BytesIO(); im.crop(box).save(buf, "PNG")
    return "data:image/png;base64," + base64.b64encode(buf.getvalue()).decode("ascii"), f"left {l}, top {t}, right {r}, bottom {b}"


def ask(url, key, q, image, path, o):
    text = q["question"] + (f"\n\n[Answer in {LANGUAGE.get(q.get('language'), 'the language of the question')}.]" if o.get("lang", "1") == "1" else "")
    messages = [{"role": "system", "content": INSTRUCTIONS},
                {"role": "user", "content": [{"type": "image_url", "image_url": {"url": image}}, {"type": "text", "text": text}]}]
    tools = TOOLS + ([ZOOM] if o.get("zoom", "1") == "1" else [])
    steps, answer, zooms, t0 = [], "", 0, time.time()
    most, zoom_most = int(o.get("steps", "8")), int(o.get("zooms", "4"))
    for n in range(most + 1):
        last = n == most
        body = {"messages": messages, "temperature": 0.3, "top_p": 0.8, "top_k": 20, "max_tokens": 8192, "chat_template_kwargs": {"enable_thinking": True}}
        if not last: body["tools"] = tools
        got, wall = post(url, key, body)
        if "error" in got:
            steps.append({"error": got["error"], "wall_s": round(wall, 2)}); break
        t = got.get("timings", {})
        msg = got["choices"][0]["message"]
        calls = msg.get("tool_calls") or []
        step = {"prompt_n": t.get("prompt_n"), "cache_n": t.get("cache_n"), "predicted_n": t.get("predicted_n"), "prompt_ms": round(t.get("prompt_ms", 0)),
                "predicted_ms": round(t.get("predicted_ms", 0)), "wall_s": round(wall, 2), "finish": got["choices"][0].get("finish_reason"), "calls": []}
        steps.append(step)
        if not calls:
            answer = (msg.get("content") or "").strip(); break
        messages.append({"role": "assistant", "content": msg.get("content") or "", "tool_calls": calls})
        after = []
        for c in calls:
            try: args = json.loads(c["function"].get("arguments") or "{}")
            except json.JSONDecodeError: args = {}
            name = c["function"]["name"]
            if name == "guide":
                step["calls"].append({"guide": args.get("search", "")})
                messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": guide(args.get("search", ""))})
            elif name == "zoom" and zooms >= zoom_most:
                step["calls"].append({"zoom": "refused"})
                messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": f"No more zooms for this question ({zoom_most} used). Answer with what you have seen."})
            elif name == "zoom":
                zooms += 1
                address, where = part(path, args)
                step["calls"].append({"zoom": where})
                if address is None:
                    messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": where})
                elif o.get("carrier", "tool") == "tool":
                    messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": [{"type": "text", "text": f"The part {where}:"}, {"type": "image_url", "image_url": {"url": address}}]})
                else:
                    messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": f"The part {where} is in the next message."})
                    after.append({"type": "image_url", "image_url": {"url": address}})
            else:
                step["calls"].append({name: "unknown"})
                messages.append({"role": "tool", "tool_call_id": c.get("id", ""), "content": "No such tool."})
        if after: messages.append({"role": "user", "content": after + [{"type": "text", "text": "The zoomed parts."}]})
    return {"id": q["id"], "image": q["image"], "language": q.get("language"), "question": q["question"], "answer": answer, "steps": steps, "zooms": zooms,
            "first_prompt_ms": steps[0].get("prompt_ms") if steps else None, "total_s": round(time.time() - t0, 2)}


def main():
    server_exe, model, mmproj, questions, images, evidence = sys.argv[1:7]
    o = options(sys.argv[7:])
    o.setdefault("zoom", "1"); o.setdefault("lang", "1")
    if o["tokens"] == "2048" and not any(a.startswith("tokens=") for a in sys.argv[7:]): o["tokens"] = "1024"
    os.makedirs(evidence, exist_ok=True)
    qs = json.load(open(questions, encoding="utf-8"))
    if o.get("only"): qs = [q for q in qs if q["id"] in o["only"].split(",")]
    proc, url, key, run = start(server_exe, model, mmproj, o, os.path.join(evidence, "llama-server.log"))
    run["options"] = o
    answers, tokens, first = [], {}, True
    try:
        for q in qs:
            path = os.path.join(images, q["image"])
            address, size = image_address(path, int(o["tokens"]), False)
            if o["count"] == "1" and q["image"] not in tokens: tokens[q["image"]] = image_tokens(url, key, address)
            a = ask(url, key, q, address, path, o)
            a["image_tokens"] = tokens.get(q["image"])
            answers.append(a)
            if first:
                import trial
                run["card_after_first_mib"], first = trial.card_used_mib(), False
            print(f"{q['id']}: {a['total_s']} s, {len(a['steps'])} steps, {a['zooms']} zooms", flush=True)
            json.dump(answers, open(os.path.join(evidence, "answers.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    finally:
        import trial
        run["card_end_mib"] = trial.card_used_mib()
        proc.kill(); proc.wait(timeout=30)
        json.dump(run, open(os.path.join(evidence, "run.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
