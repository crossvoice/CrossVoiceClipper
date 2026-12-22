"""M6.2's trial, outside the program: the model searches and reads the wikis of Clipper's list by itself, with tools, and writes a template.

python trial.py <server url> <requests.json> <evidence folder> [context=262144] [steps=30] [think=1] [only=id,id]

With the model free to search and read, as M7.3's set C: thinking, a large context, up to 30 requests to the wikis for a template, a page's whole
source text in parts of 12,000 characters. The wikis are read as Clipper reads them: its list (and any wiki of wiki.gg), its user agent, https and
GET only, one request at a time with a pause between them, no cookies. Only the words the model writes go out; nothing of a project is open."""
import gzip, json, os, re, shutil, sys, time, urllib.error, urllib.parse, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
UA = "CrossVoiceClipper/1.2.0 (https://github.com/CrossVoice/CrossVoiceClipper)"
PART = 12000
MOST_REQUESTS = 30

# Clipper's list (Domain/WikiSites.cs): id, API, what it is about.
WIKIS = {
    "wikipedia-en": ("https://en.wikipedia.org/w/api.php", "English Wikipedia: articles about any game, film or series and its characters; it seldom lists their lines"),
    "wikipedia-es": ("https://es.wikipedia.org/w/api.php", "Wikipedia en español: the same in Spanish; it seldom lists lines"),
    "apexlegends": ("https://apexlegends.wiki.gg/api.php", "Apex Legends Wiki: the game Apex Legends; each legend's lines are on a page named «Legend/Voice lines»"),
    "deeprockgalactic": ("https://deeprockgalactic.wiki.gg/api.php", "Deep Rock Galactic Wiki: the dwarves' lines on «Voicelines/Dwarves», the rest on other «Voicelines/…» pages"),
    "darkestdungeon": ("https://darkestdungeon.wiki.gg/api.php", "Darkest Dungeon Wiki: Darkest Dungeon I and II; the narrator's lines are on the pages of each area, hero and enemy"),
    "deadbydaylight": ("https://deadbydaylight.wiki.gg/api.php", "Dead by Daylight Wiki: its killers and survivors"),
    "marvelrivals": ("https://marvelrivals.wiki.gg/api.php", "Marvel Rivals Wiki: the game and its heroes"),
    "ultrakill": ("https://ultrakill.wiki.gg/api.php", "ULTRAKILL Wiki: its bosses' lines are on their pages"),
    "hades": ("https://hades.wiki.gg/api.php", "Hades Wiki: Hades and Hades II and their characters"),
}
WIKI_GG = re.compile(r"^([a-z0-9][a-z0-9-]{0,62})\.wiki\.gg$")

SYSTEM = """You make templates for CrossVoice Clipper, an app that cuts a character's lines out of videos and sorts them into categories.
A template is a list of categories: the situations in which a character speaks (or a sound is heard), each with a one-sentence definition
of what is said in it. The user asks for a template of a game's or a character's lines. Find, on the wikis below, a page that lists those
lines grouped by situation; read it; and write the template from it.

- One category for each situation under which the page lists lines; join very small ones; leave out what is not lines (trivia, gallery,
  history, patch notes, cosmetics, lore). At most 40 categories.
- Name each category as the page names its situation, and write its definition from the lines you read: what the character says there.
  Never copy more than five words in a row of a line.
- Names and definitions in the language of the user's message.
- Never write a category you did not read on a page. If no page of these wikis lists the lines, say so: the user will paste a text.
- Search with few words: a character's name with «voice lines» or «quotes». A page's text is the wiki's source (wikitext): lines are often
  in list items, in tables, or in templates such as {{Quote|…}} on lines of their own. A long page comes in parts: read the rest with part=2, 3…
- For a group of characters («the survivors», «the bosses»), the lines may be on each one's own page: read several of them and make the
  categories from the situations they share.
- Never repeat a search: change its words, or another wiki. When several searches find no page with the lines, they are not there: say so.

Wikis you can search and read:
WIKIS
- any other wiki of wiki.gg, by its host, as «terraria.wiki.gg»; an unknown one answers that it does not exist.

When you have read enough, answer with only this JSON, nothing else:
{"name": "the template's name", "categories": [{"name": "…", "definition": "…"}], "pages": ["wiki: page title", …]}
or, when no page has the lines: {"nothing": "what you found, in one sentence"}"""


def fn(name, description, properties, required):
    return {"type": "function", "function": {"name": name, "description": description,
            "parameters": {"type": "object", "properties": properties, "required": list(required)}}}


WIKI_ARG = {"type": "string", "description": "A wiki's id from the list, or a wiki.gg host as «terraria.wiki.gg»"}
TOOLS = [
    fn("search", "Search one wiki; up to 10 pages with a snippet each.", {"wiki": WIKI_ARG, "words": {"type": "string", "description": "a few words"}}, ("wiki", "words")),
    fn("read", "Read one page of a wiki: its source text, in parts of 12,000 characters.",
       {"wiki": WIKI_ARG, "title": {"type": "string"}, "part": {"type": "integer", "description": "1 for the start, then 2, 3…"}}, ("wiki", "title")),
]

# ---------------------------------------------------------------- the wikis, read politely

class Wikis:
    """One template's reading: Clipper's list, one request at a time with a pause, a page read once and kept, a refusal never asked again."""

    def __init__(self, log):
        self.log, self.requests, self.refused, self.pages, self.last, self.slow = log, 0, set(), {}, 0.0, False

    def api(self, wiki):
        if wiki in WIKIS: return WIKIS[wiki][0]
        m = WIKI_GG.match((wiki or "").strip().lower())
        return f"https://{m.group(0)}/api.php" if m else None

    def get(self, wiki, kind, params):
        api = self.api(wiki)
        if api is None: return None, "That is not a wiki you can read: use an id of the list or a wiki.gg host."
        host = urllib.parse.urlparse(api).netloc
        if host in self.refused: return None, f"{host} refused to be read by a program: it is not asked again."
        if self.requests >= MOST_REQUESTS: return None, f"No more requests: {MOST_REQUESTS} is the most for a template."
        # One at a time: a second between requests, five after a slow answer (Wikimedia's robot policy, wiki.gg's automation policy).
        wait = (5.0 if self.slow else 1.0) - (time.time() - self.last)
        if wait > 0: time.sleep(wait)
        url = api + "?" + urllib.parse.urlencode({**params, "format": "json", "formatversion": 2})
        request = urllib.request.Request(url, headers={"User-Agent": UA, "Accept-Encoding": "gzip", "Accept": "application/json"})
        self.requests += 1
        started, status, body = time.time(), None, b""
        try:
            with urllib.request.urlopen(request, timeout=10) as r:
                status, body = r.status, r.read(2_000_001)
                if r.headers.get("Content-Encoding") == "gzip": body = gzip.decompress(body)
        except urllib.error.HTTPError as e:
            status = e.code
        except Exception as e:
            status = type(e).__name__
        seconds = time.time() - started
        self.last, self.slow = time.time(), seconds > 1.0
        self.log.append({"t": round(started, 2), "host": host, "kind": kind, "params": {k: v for k, v in params.items() if k in ("srsearch", "titles")},
                         "status": status, "s": round(seconds, 2)})
        if status in (402, 403, 429):
            self.refused.add(host)
            return None, f"{host} refused to be read by a program ({status}): it is not asked again."
        if status in (401, 404, 410): return None, f"{host} does not exist or has no such page ({status})."
        if status != 200: return None, f"{host} did not answer ({status})."
        if len(body) > 2_000_000: return None, "The answer is larger than 2 MB."
        try:
            data = json.loads(body)
        except ValueError:
            return None, "The answer is not MediaWiki's."
        if "error" in data: return None, f"The wiki answered: {data['error'].get('info', data['error'].get('code'))}"
        return data, None

    def search(self, wiki, words):
        words = (words or "").strip()[:200]
        if not words: return "Write some words to search."
        data, error = self.get(wiki, "search", {"action": "query", "list": "search", "srsearch": words, "srlimit": 10, "srprop": "snippet"})
        if error: return error
        hits = data.get("query", {}).get("search", [])
        if not hits: return "No results."
        plain = lambda s: re.sub(r"\s+", " ", re.sub(r"<[^>]+>", "", s or "")).strip()
        return "\n".join(f"- {h['title']}: {plain(h.get('snippet'))[:200]}" for h in hits)

    def read(self, wiki, title, part):
        title = (title or "").strip()
        if not title: return "Name the page to read."
        key = (self.api(wiki), title)
        if key not in self.pages:
            data, error = self.get(wiki, "page", {"action": "query", "prop": "revisions", "rvprop": "content", "rvslots": "main", "titles": title, "redirects": 1,
                                                  "meta": "siteinfo", "siprop": "rightsinfo"})
            if error: return error
            pages = data.get("query", {}).get("pages", [])
            if not pages or pages[0].get("missing") or "revisions" not in pages[0]: return f"There is no page «{title}»."
            source = pages[0]["revisions"][0]["slots"]["main"]["content"]
            licence = data.get("query", {}).get("rightsinfo", {}).get("text", "")
            self.pages[key] = (pages[0]["title"], licence, cleaned(source))
        found, licence, text = self.pages[key]
        parts = [text[i:i + PART] for i in range(0, len(text), PART)] or [""]
        n = max(1, min(int(part or 1), len(parts)))
        return f"«{found}» ({licence}), part {n} of {len(parts)}:\n\n{parts[n - 1]}"


def cleaned(source):
    """The page's source without what holds no lines: comments, references, galleries, files."""
    text = re.sub(r"<!--.*?-->", "", source, flags=re.S)
    text = re.sub(r"<ref[^>/]*/>|<ref[^>]*>.*?</ref>", "", text, flags=re.S | re.I)
    text = re.sub(r"<gallery[^>]*>.*?</gallery>", "", text, flags=re.S | re.I)
    for _ in range(3):
        text = re.sub(r"\[\[(?:File|Image|Archivo|Imagen):[^\[\]]*(?:\[\[[^\[\]]*\]\][^\[\]]*)*\]\]", "", text, flags=re.I)
    return re.sub(r"\n{3,}", "\n\n", text).strip()

# ---------------------------------------------------------------- the conversation with llama-server (as M7.3's trial)

def stream(url, body):
    request = urllib.request.Request(url + "/v1/chat/completions", json.dumps(body).encode(), {"Content-Type": "application/json"})
    started, first, content, calls, timings, finish = time.time(), None, "", {}, {}, None
    with urllib.request.urlopen(request, timeout=900) as response:
        for raw in response:
            line = raw.decode("utf-8").strip()
            if not line.startswith("data: ") or line == "data: [DONE]": continue
            piece = json.loads(line[6:])
            if "timings" in piece: timings = piece["timings"]
            for choice in piece.get("choices", []):
                delta = choice.get("delta", {})
                finish = choice.get("finish_reason") or finish
                if delta.get("content") or delta.get("reasoning_content"): first = first or time.time() - started
                if delta.get("content"): content += delta["content"]
                for call in delta.get("tool_calls") or []:
                    one = calls.setdefault(call.get("index", 0), {"id": "", "name": "", "arguments": ""})
                    one["id"] = call.get("id") or one["id"]
                    f = call.get("function") or {}
                    one["name"] += f.get("name") or ""
                    one["arguments"] += f.get("arguments") or ""
    return content, [calls[k] for k in sorted(calls)], timings, first, time.time() - started, finish


def post(url, path, body):
    request = urllib.request.Request(url + path, json.dumps(body).encode(), {"Content-Type": "application/json"})
    return json.loads(urllib.request.urlopen(request, timeout=60).read())


def prompt_tokens(url, body):
    sent = {k: body[k] for k in ("messages", "tools", "chat_template_kwargs") if k in body}
    return len(post(url, "/tokenize", {"content": post(url, "/apply-template", sent)["prompt"]})["tokens"])


def template_of(text):
    """The JSON at the end of the answer, or None."""
    text = re.sub(r"<think>.*?</think>", "", text or "", flags=re.S).strip()
    text = re.sub(r"^```(?:json)?\s*|\s*```$", "", text)
    start = text.find("{")
    if start < 0: return None
    try:
        return json.loads(text[start:text.rfind("}") + 1])
    except ValueError:
        return None


def make(url, message, lang, context, steps, think):
    requests = []
    wikis = Wikis(requests)
    answer_room = 8192 if think else 2048
    system = SYSTEM.replace("WIKIS", "\n".join(f"- {k}: {about}" for k, (_, about) in WIKIS.items()))
    language = "SPANISH (español, de tú)" if lang == "es" else "ENGLISH"
    messages = [{"role": "system", "content": system}, {"role": "user", "content": f"{message}\n\n(NAMES AND DEFINITIONS IN {language}.)"}]
    record, seen, started, step, last = {"steps": [], "retries": 0}, set(), time.time(), -1, False
    while True:
        step += 1
        last = last or step >= steps or wikis.requests >= MOST_REQUESTS or record.get("bad_calls", 0) >= 2

        def body_now():
            body = {"messages": [{k: v for k, v in m.items() if not k.startswith("_")} for m in messages], "tools": TOOLS, "temperature": 0.3, "top_p": 0.8,
                    "top_k": 20, "max_tokens": answer_room, "stream": True, "timings_per_token": True, "chat_template_kwargs": {"enable_thinking": think}}
            if last:
                body.pop("tools")
                body["messages"].append({"role": "user", "content": "(No more looking: answer now, only the JSON, with what you read.)"})
            return body
        body = body_now()
        # What was read and no longer fits leaves the context, the oldest first; read again, it comes from the page kept.
        while prompt_tokens(url, body) + answer_room > context:
            old = next((m for m in messages if m["role"] == "tool" and not m.get("_gone")), None)
            if old is None: break
            old["content"], old["_gone"] = "(read before; left out to make room. Read it again if you need it.)", True
            seen.discard(old.get("_key"))
            record["left_out"] = record.get("left_out", 0) + 1
            body = body_now()
        try:
            content, calls, timings, first, seconds, finish = stream(url, body)
        except urllib.error.HTTPError as e:
            text = e.read().decode("utf-8", "replace")
            record["retries"] += 1
            if record["retries"] > 4: break
            if "parse tool call" in text:
                record["bad_calls"] = record.get("bad_calls", 0) + 1
                if record["bad_calls"] < 2: messages.append({"role": "user", "content": "(Your last tool call could not be read. Make a shorter one.)"})
                continue
            raise
        record.setdefault("first_ms", round((time.time() - started - seconds + (first or seconds)) * 1000))
        record["steps"].append({"read": timings.get("prompt_n", 0) + timings.get("cache_n", 0), "written": timings.get("predicted_n", 0), "s": round(seconds, 2),
                                "calls": [{"name": c["name"], "arguments": c["arguments"]} for c in calls], "said": content.strip()[:400]})
        if not calls or last:
            record["answer"] = re.sub(r"<think>.*?</think>", "", content, flags=re.S).strip()
            record["whole"] = finish != "length"
            break
        messages.append({"role": "assistant", "content": content, "tool_calls": [{"id": c["id"] or f"c{step}{i}", "type": "function",
                         "function": {"name": c["name"], "arguments": c["arguments"]}} for i, c in enumerate(calls)]})
        for i, c in enumerate(calls):
            try: a = json.loads(c["arguments"] or "{}")
            except json.JSONDecodeError: a = None
            key = (c["name"], json.dumps(a, sort_keys=True))
            if a is None: out = "Error: the arguments are not JSON."
            elif key in seen: out = "You already did exactly this, and its answer is above. Do something else, or answer."
            elif c["name"] == "search": out = wikis.search(a.get("wiki"), a.get("words"))
            elif c["name"] == "read": out = wikis.read(a.get("wiki"), a.get("title"), a.get("part"))
            else: out = "There is no such tool."
            seen.add(key)
            record["steps"][-1].setdefault("results", []).append(out[:600])
            messages.append({"role": "tool", "tool_call_id": c["id"] or f"c{step}{i}", "content": out, "_key": key})
    record["ms"] = round((time.time() - started) * 1000)
    record["requests"] = requests
    record["template"] = template_of(record.get("answer"))
    return record


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    url, file, evidence = sys.argv[1:4]
    options = dict(o.split("=", 1) for o in sys.argv[4:])
    context, steps, think = int(options.get("context", 262144)), int(options.get("steps", 30)), options.get("think", "1") == "1"
    only = set(options["only"].split(",")) if "only" in options else None
    os.makedirs(evidence, exist_ok=True)
    shutil.copyfile(os.path.abspath(__file__), os.path.join(evidence, "trial.py"))
    items = [r for r in json.load(open(file, encoding="utf-8"))["requests"] if not only or r["id"] in only]
    done_path = os.path.join(evidence, "answers.json")
    out = json.load(open(done_path, encoding="utf-8")) if os.path.exists(done_path) else []
    done = {a["id"] for a in out}
    for item in items:
        if item["id"] in done: continue
        lang = item.get("lang") or ("en" if re.match(r"^(make|a |i want|give)", item["text"], re.I) else "es")
        r = make(url, item["text"], lang, context, steps, think)
        out.append({"id": item["id"], "lang": lang, "text": item["text"], **r})
        t = r["template"] or {}
        print(item["id"], f"{r['ms'] / 1000:.0f}s", f"{len(r['requests'])} requests", f"{sum(len(s['calls']) for s in r['steps'])} calls",
              "nothing: " + str(t.get("nothing"))[:100] if "nothing" in t else f"{len(t.get('categories', []))} categories from {t.get('pages')}", flush=True)
        json.dump(out, open(done_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
