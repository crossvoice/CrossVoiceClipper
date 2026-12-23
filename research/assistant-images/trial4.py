"""Several images, with a map of Clipper's screens (2026-12-23): trial3.py's way, plus what the model is told beforehand about how Clipper's screens look, and the
retry Clipper's loop has (§40.3).

python trial4.py <llama-server.exe> <model.gguf> <mmproj.gguf> <questions.json> <images folder> <evidence folder> [map=clipper-screens.md] [tokens=1024]
                 [zooms=6] [steps=10] [context=32768] [fit=MiB] [only=id,id] [count=1]

What changes from trial3.py:
- the instructions end with the map of Clipper's screens (clipper-screens.md beside this file, or map=), always the same, so llama-server keeps it read;
- a step whose tool call llama-server cannot read is asked once more without thinking; then once without tools. A last answer that is empty or is a call written
  as text is asked once more without tools: «Answer the question now in words, with what you have seen.»"""
import json, os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from trial import guide, start, post, image_address, image_tokens, options, TOOLS, card_used_mib
from trial3 import INSTRUCTIONS as BASE, ZOOM, LANGUAGE, part

HERE = os.path.dirname(os.path.abspath(__file__))
NUDGE = "Answer the question now in words, with what you have seen."


def instructions(map_path):
    text = open(map_path, encoding="utf-8").read().strip()
    return BASE + "\n\nHow Clipper's screens look, to know where things are and what they are called:\n\n" + text


def looks_like_call(text):
    return not text.strip() or bool(re.search(r"<tool_call>|\"name\"\s*:\s*\"(zoom|guide)\"|^\s*\{\s*\"(image|left|search)\"", text))


def ask(url, key, q, addresses, paths, o, system):
    content = []
    for i, address in enumerate(addresses, 1):
        content += [{"type": "text", "text": f"Image {i}:"}, {"type": "image_url", "image_url": {"url": address}}]
    content.append({"type": "text", "text": q["question"] + f"\n\n[Answer in {LANGUAGE.get(q.get('language'), 'the language of the question')}.]"})
    messages = [{"role": "system", "content": system}, {"role": "user", "content": content}]
    tools = TOOLS + [ZOOM]
    steps, answer, zooms, t0, retried = [], "", 0, time.time(), {"parse": 0, "answer": 0}
    most, zoom_most = int(o.get("steps", "10")), int(o.get("zooms", "6"))
    think, offer = True, True
    n = 0
    while n <= most + 2:
        last = n >= most or not offer
        body = {"messages": messages, "temperature": 0.3, "top_p": 0.8, "top_k": 20, "max_tokens": 8192, "chat_template_kwargs": {"enable_thinking": think}}
        if not last: body["tools"] = tools
        got, wall = post(url, key, body)
        n += 1
        if "error" in got:
            steps.append({"error": got["error"], "wall_s": round(wall, 2)})
            if "parse tool call" in got["error"] and retried["parse"] < 2:
                # As Clipper's loop: once more without thinking, then once without tools.
                retried["parse"] += 1
                think = False
                if retried["parse"] == 2: offer = False
                continue
            break
        t = got.get("timings", {})
        msg = got["choices"][0]["message"]
        calls = msg.get("tool_calls") or []
        step = {"prompt_n": t.get("prompt_n"), "cache_n": t.get("cache_n"), "predicted_n": t.get("predicted_n"), "prompt_ms": round(t.get("prompt_ms", 0)),
                "predicted_ms": round(t.get("predicted_ms", 0)), "wall_s": round(wall, 2), "finish": got["choices"][0].get("finish_reason"), "calls": [], "think": think}
        steps.append(step)
        if not calls:
            text = (msg.get("content") or "").strip()
            if looks_like_call(text) and retried["answer"] < 1:
                retried["answer"] += 1
                step["retry"] = "answer"
                messages.append({"role": "assistant", "content": text})
                messages.append({"role": "user", "content": NUDGE})
                think, offer = False, False
                continue
            answer = text; break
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
        think = True
    return {"id": q["id"], "images": [os.path.basename(p) for p in paths], "language": q.get("language"), "question": q["question"], "answer": answer, "steps": steps,
            "zooms": zooms, "retried": retried, "first_prompt_ms": steps[0].get("prompt_ms") if steps else None, "total_s": round(time.time() - t0, 2)}


def main():
    server_exe, model, mmproj, questions, images, evidence = sys.argv[1:7]
    o = options(sys.argv[7:])
    if not any(a.startswith("tokens=") for a in sys.argv[7:]): o["tokens"] = "1024"
    system = instructions(o.get("map") or os.path.join(HERE, "clipper-screens.md"))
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
            a = ask(url, key, q, addresses, paths, o, system)
            a["image_tokens"] = sum(tokens.get(f) or 0 for f in files) if o["count"] == "1" else None
            answers.append(a)
            if first: run["card_after_first_mib"], first = card_used_mib(), False
            print(f"{q['id']}: {len(files)} images, {a['total_s']} s, {len(a['steps'])} steps, {a['zooms']} zooms, retried {a['retried']}", flush=True)
            json.dump(answers, open(os.path.join(evidence, "answers.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    finally:
        run["card_end_mib"] = card_used_mib()
        proc.kill(); proc.wait(timeout=30)
        json.dump(run, open(os.path.join(evidence, "run.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
