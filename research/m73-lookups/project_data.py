"""A copy of a project as the model may read it (M7.3): the views, the limits and the comparison of texts, in Python for the trial. Nothing here can write."""
import json, os, re, sqlite3, time, unicodedata
from collections import Counter, defaultdict

STATES = {"Published": "published", "Pending": "doubtful", "Rejected": "rejected"}
WHY = {
    "voice": "voice not sure", "category": "category not clear", "uncategorized": "could not be classified", "edges": "another phrase too close to its edge",
    "transcription": "words not sure", "background": "music or noise behind", "tooLong": "longer than the limit", "soundWho": "sound whose character is only proposed",
    "soundGroup": "kind of sound that never publishes by itself", "composed": "composed phrase to listen to",
}
ROWS, CELL, SECONDS = 60, 160, 4.0


def plain(text):
    text = unicodedata.normalize("NFKD", (text or "").lower())
    return " ".join(re.findall(r"[^\W_]+", "".join(c for c in text if not unicodedata.combining(c))))


def says(text, words):
    """Whole words, whatever the case, the accents or the punctuation."""
    return 1 if (" " + plain(text) + " ").find(" " + plain(words) + " ") >= 0 else 0


def clock(ms):
    s = int(ms // 1000)
    return f"{s // 3600}:{s // 60 % 60:02d}:{s % 60:02d}" if s >= 3600 else f"{s // 60:02d}:{s % 60:02d}"


def compare(runs, minutes):
    """The files that share what is said in them: runs of five words in common over the runs of the shorter one."""
    where = defaultdict(list)
    for file, set_ in runs.items():
        for run in set_: where[run].append(file)
    common = Counter()
    for files in where.values():
        # What many files say is an opening or a set phrase.
        if 2 <= len(files) <= 8:
            for i, a in enumerate(files):
                for b in files[i + 1:]: common[(a, b) if a < b else (b, a)] += 1
    found = []
    for (a, b), n in common.items():
        short, long_ = (a, b) if len(runs[a]) <= len(runs[b]) else (b, a)
        if len(runs[short]) < 40: continue
        share = n / len(runs[short])
        if share < 0.10: continue
        ratio = len(runs[short]) / len(runs[long_])
        what = ("the same" if ratio >= 0.6 else "the first is inside the second") if share >= 0.6 else "only some parts in common"
        found.append((short, long_, round(share * 100), what))
    return sorted(found, key=lambda f: -f[2])


class Project:
    def __init__(self, root, name):
        self.root, self.name = root, name
        self.db = db = sqlite3.connect(":memory:", uri=True, isolation_level=None)
        db.setlimit(sqlite3.SQLITE_LIMIT_LENGTH, 10_000_000)
        db.create_function("says", 2, says, deterministic=True)
        db.create_function("clock", 1, clock, deterministic=True)
        db.create_function("why_words", 1, lambda r: "; ".join(WHY.get(x, x) for x in (r or "").split(",") if x) or None, deterministic=True)
        app = sqlite3.connect(f"file:{root}/clipper.db?mode=ro&immutable=1", uri=True)
        settings = dict(app.execute("select key, value from settings"))
        if name is None:
            # No project is open, as when the assistant is asked from the start page: only every project and the settings of every project.
            self._projects(root)
            self._settings(settings, {}, None)
            self.views = {"settings", "projects"}
            return
        db.execute("attach database ? as p", (f"file:{root}/{name}/clipper-project.db?mode=ro&immutable=1",))
        template = db.execute("select template_id, template_name from p.project_template").fetchone()
        content = app.execute("select content from templates where id=?", (template[0],)).fetchone() if template else None
        off = {k for k, e in db.execute("select category_id, enabled from p.category_switches") if not e}
        db.execute("create temp table _cat (id text primary key, name text, kind text, is_on text, definition text)")
        for c in json.loads(content[0]) if content else []:
            db.execute("insert into _cat values (?,?,?,?,?)", (c["id"], c["name"], "sound" if c["kind"] == "sound" else "phrase", "no" if c["id"] in off else "yes", c["texts"]["en"]["definition"]))
        columns = {r[1] for r in db.execute("pragma p.table_info(clips)")}
        reasons = "c.model_reason" if "model_reason" in columns else "null"
        # A project made before clips were marked reviewed does not know it.
        reviewed = "case c.reviewed when 1 then 'yes' else 'no' end" if "reviewed" in columns else "null"
        has_composed = db.execute("select count(*) from p.sqlite_master where name='composed_clips'").fetchone()[0]
        has_exports = db.execute("select count(*) from p.sqlite_master where name='exports'").fetchone()[0]
        db.executescript(f"""
            create temp view _items as select i.*, s.name as source from p.source_items i join p.sources s on s.id = i.source_id
              where i.state <> 'Duplicate' and not exists (select 1 from p.item_flags f where f.item_id = i.id and f.flag = 'excluded');
            create temp view phrases as select i.name as file, clock(p.start_ms) as at, round(p.start_ms / 1000.0, 1) as start_s, round((p.end_ms - p.start_ms) / 1000.0, 1) as seconds, p.text as text
              from p.phrases p join _items i on i.id = p.item_id;
            create temp view clips as
              select c.text as text, v.name as character, k.name as category, case c.state when 'Published' then 'published' when 'Pending' then 'doubtful' else 'rejected' end as state,
                case c.kind when 'Sound' then 'sound' else 'phrase' end as kind, i.name as file, clock(c.start_ms) as at, round((c.end_ms - c.start_ms) / 1000.0, 1) as seconds,
                why_words(c.reasons) as why_doubtful, {reviewed} as reviewed, {reasons} as model_reason
              from p.clips c join _items i on i.id = c.item_id left join p.voices v on v.id = c.voice_id left join _cat k on k.id = c.category_id
              {'''union all select c.text, v.name, k.name, case c.state when 'Published' then 'published' when 'Pending' then 'doubtful' else 'rejected' end, 'composed', null, null, null,
                'composed phrase to listen to', case c.reviewed when 1 then 'yes' else 'no' end, null
              from p.composed_clips c left join p.voices v on v.id = c.voice_id left join _cat k on k.id = c.category_id''' if has_composed else ''};
            create temp view categories as select name as category, kind, is_on, definition from _cat;
        """)
        # Worked out once, as tables: read through a view, a single table of the project reaches the guard without the view's name, and was refused.
        db.execute("create temp table characters as select v.name as character, (select count(*) from p.phrase_labels l where l.voice_id = v.id and l.kind = 'Voice') as voice_samples from p.voices v order by v.name")
        if has_exports:
            db.execute("create temp table exports as select datetime(utc, 'localtime') as at, profile_name as profile, coalesce(voice_name, 'every character') as character, files from p.exports")
        else:
            db.execute("create temp table exports (at text, profile text, character text, files integer)")
        # One row a file, worked out once.
        db.execute("""create temp table files as select i.name as file, i.source as source, i.relative_path as path, round(i.duration_ms / 60000.0, 1) as minutes, i.detected_language as language,
              case when x.stage = 'Done' then 'extracted' when x.stage = 'Failed' or i.state = 'Failed' then 'failed' else 'not extracted yet' end as state,
              (select count(*) from p.phrases f where f.item_id = i.id) as phrases, i.id as _id from _items i left join p.extractions x on x.item_id = i.id""")
        db.execute("create temp table repeated (file text, other_file text, shared_percent integer, what text)")
        words = defaultdict(list)
        for f, t in db.execute("select item_id, text from p.phrases order by item_id, start_ms"): words[f] += plain(t).split()
        self.runs = {f: {" ".join(w[i:i + 5]) for i in range(len(w) - 4)} for f, w in words.items()}
        names = dict(db.execute("select _id, file from files"))
        started = time.time()
        for a, b, share, what in compare(self.runs, None):
            if a in names and b in names: db.execute("insert into repeated values (?,?,?,?)", (names[a], names[b], share, what))
        self.compared_s = time.time() - started
        self._projects(root)
        own = dict(db.execute("select key, value from p.project_settings"))
        self._settings(settings, own, template)
        db.execute("create temp table _files2 as select * from files"), db.execute("drop table files")
        db.execute("create temp view files as select file, source, minutes, language, state, phrases from _files2")
        self.views = {"files", "phrases", "clips", "characters", "categories", "repeated", "exports", "settings", "projects"}

    def _projects(self, root):
        db = self.db
        db.execute("create temp table projects (project text, files integer, hours real, characters text, published integer, doubtful integer, template text)")
        for other in sorted(os.listdir(root)):
            path = f"{root}/{other}/clipper-project.db"
            if not os.path.exists(path): continue
            o = sqlite3.connect(f"file:{path}?mode=ro&immutable=1", uri=True)
            one = lambda sql: (o.execute(sql).fetchone() or [None])[0]
            composed = one("select count(*) from sqlite_master where name='composed_clips'")
            of = lambda s: one(f"select count(*) from clips where state='{s}'") + (one(f"select count(*) from composed_clips where state='{s}'") if composed else 0)
            db.execute("insert into projects values (?,?,?,?,?,?,?)", (other, one("select count(*) from source_items where state<>'Duplicate'"), round((one("select sum(duration_ms) from source_items") or 0) / 3600000, 1),
                ", ".join(r[0] for r in o.execute("select name from voices order by position")), of("Published"), of("Pending"), one("select template_name from project_template")))
    def _settings(self, settings, own, template):
        db = self.db
        db.execute("create temp table settings (setting text, value text)")
        for label, key in [("noise reduction", "noise_reduction"), ("even volume", "level_volume"), ("automatic composition", "composition")]:
            db.execute("insert into settings values (?,?)", (label, ("on" if own.get(key, settings.get(key, "true")) == "true" else "off") + (" (this project's own)" if key in own else " (as in the settings of every project)")))
        db.execute("insert into settings values ('longest clip, in seconds', ?)", (settings.get("clip_max_seconds", "10"),))
        if self.name is not None: db.execute("insert into settings values ('template', ?)", (template[1] if template else "none",))
        db.execute("insert into settings values ('language of the interface', ?)", ({"es": "Spanish", "en": "English"}.get(settings.get("language"), "English"),))

    # ------------------------------------------------------------------ reading, with its limits

    def rows(self, sql, args=(), limit=ROWS, guarded=False):
        """(columns, rows, all of them counted or None, error)"""
        db, ends = self.db, time.time() + SECONDS
        def allowed(action, a, b, database, view):
            if action in (sqlite3.SQLITE_SELECT, sqlite3.SQLITE_FUNCTION, 33): return sqlite3.SQLITE_OK  # 33: recursive
            # A table of the project only through a view, never directly.
            if action == sqlite3.SQLITE_READ: return sqlite3.SQLITE_OK if view or database in (None, "temp") else sqlite3.SQLITE_DENY
            return sqlite3.SQLITE_DENY
        if guarded: db.set_authorizer(allowed)
        db.set_progress_handler(lambda: 1 if time.time() > ends else 0, 20000)
        try:
            cursor = db.execute(sql, args)
            columns = [d[0] for d in cursor.description or []]
            rows = cursor.fetchmany(limit + 1)
            total = len(rows)
            if total > limit:
                total += sum(1 for _ in cursor)
            return columns, rows[:limit], total, None
        except sqlite3.OperationalError as e:
            return [], [], 0, "it took too long: ask for less" if "interrupt" in str(e) else str(e)
        except (sqlite3.DatabaseError, sqlite3.Warning, sqlite3.ProgrammingError) as e:
            return [], [], 0, "only one SELECT can be run" if "not authorized" in str(e) or "one statement" in str(e) else str(e)
        finally:
            db.set_progress_handler(None, 0)
            if guarded: db.set_authorizer(None)


def shown(value):
    if value is None: return "(none)"
    if isinstance(value, float): return f"{value:.1f}".rstrip("0").rstrip(".")
    text = str(value).replace("\n", " ")
    return text if len(text) <= CELL else text[:CELL - 1] + "…"


def table(columns, rows, total, chars):
    """The rows as the model reads them, within so many characters, and how many there are in all."""
    if not rows: return "0 rows: nothing like that is in the project."
    lines, used = [" | ".join(columns)], 0
    for row in rows:
        line = " | ".join(shown(v) for v in row)
        if used + len(line) > chars: break
        lines.append(line)
        used += len(line) + 1
    n = len(lines) - 1
    return "\n".join(lines) + (f"\n({total} rows)" if n == total else f"\n(the first {n} of {total} rows; for the rest, ask for less or let the database add it up)")
