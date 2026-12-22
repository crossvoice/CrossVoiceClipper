"""M7.3's third trial (2026-12-22): the model reads every table of a project's database and of the app's database, read-only, as a chat program with tools does.

Nothing here can write: every database is opened read-only and immutable, and a guard lets only one SELECT through."""
import os, re, sqlite3, time
from collections import Counter, defaultdict
from datetime import datetime
from project_data import plain, says, clock, compare

ROWS, CELL, SECONDS = 200, 300, 10.0

# The schema, explained once in the instructions. Written from the databases' own schema and the Engine's store, not from any question.
SCHEMA = """Clipper's data, read with the tool query (SQLite, read-only). Each project has a database of its own, so its tables hold only that project. The open project's database has these tables; the app's database is attached as app (app.settings, app.templates…). Another project's database is read by naming it in the tool. A question is about the open project unless it names another project or asks about all of them. Times are UTC text (ISO 8601); lengths are in milliseconds (_ms).

The project (one database a project):
- project(id, name, created_utc, opened_utc): when it was made and last opened.
- sources(id, kind 'Folder'|'File'|'Link', name, origin (the folder's path, the file or the address), added_utc, position, manual_language, range_start_ms, range_end_ms, audio_track): what was added in Fuentes; a folder holds many files. Files, videos, films or episodes are source_items: to count by film, episode or file, group by source_items, never by sources. Repeated sources are files that say what another one says, under another name: the tool compare finds them.
- source_items(id, source_id, name, relative_path, position, added_utc, added_by_watch, original_size (bytes), duration_ms, state, error_code, detected_language, language_doubtful, manual_language (set by hand), audio_track (JSON), …): the files. state 'Duplicate' is the very same audio as another file already there, and is not one of the project's files; 'Failed' could not be read.
- item_flags(item_id, flag, flagged_utc): flag 'excluded' is a file left out with «Excluir del proyecto»; 'single_voice_declined' means I said the file is not one voice only.
- preparations(item_id, state, error_code, language, speech_ms, largest_share, prepared_utc): each file's preparation (transcription and voices); speech_ms is how much is spoken, largest_share the share of the voice that speaks most.
- extractions(item_id, stage 'Done'|'Failed'|…, error_code, published, pending, extracted_utc): each file's extraction, with the clips it published and left doubtful then.
- phrases(id, item_id, start_ms, end_ms, text, quality, unstable, voice_group, sample_rank, words (JSON), embedding, style): everything said in the files, one row a phrase. Who says it is not stored here.
- voices(id, name, position, created_utc, min_similarity, margin): the characters; min_similarity and margin are a character's own strictness (null: the app's).
- phrase_labels(phrase_id, item_id, kind, voice_id, start_ms, end_ms, text, labeled_utc, …): what I marked in Voces. kind 'Voice' is a voice sample I confirmed for voice_id; 'Other' another voice; 'Noisy' noise behind; 'Mixed' several voices at once.
- source_answers(item_id, voice_id, answered_utc): files I said are one character's only.
- clips(id, item_id, kind 'Speech'|'Sound', start_ms, end_ms, text, translation, translation_language, voice_id, voice_proposed, category_id, sound_group, state, reasons, model, cleaned, reviewed, created_utc, …): the Library's clips. state 'Published' = publicado, 'Pending' = dudoso (doubtful), 'Rejected' = rechazado. reasons: why it is doubtful, comma-separated: voice (voice not sure), category (category not clear), uncategorized, edges (another phrase too close), transcription (words not sure), background (music or noise behind), tooLong, soundWho (a sound's character only proposed), soundGroup (a kind of sound that never publishes by itself), composed. reviewed = 1: I reviewed it by hand. model: what classified it. cleaned = 1: noise removed. voice_proposed = 1: the character is only proposed.
- composed_clips(id, voice_id, category_id, text, state, origin, model, duration_ms, pieces (JSON), reviewed, created_utc, …): phrases composed from pieces of others (the Compositor), with the same states.
- clip_edits(id, item_id, kind, before (JSON), after (JSON), created_utc): changes I made to clips in the Library (kind 'reject', 'save'…), to undo them.
- category_switches(category_id, enabled): a category of the template turned off (0) or on (1) in this project; a category with no row is on.
- project_template(template_id, template_name, assigned_utc): the project's template.
- project_settings(key, value): the project's own settings and Clipper's notes; noise_reduction, level_volume and composition here override the app's.
- exports(id, profile_name, target 'Cvo'|'AudioFolder', voice_name (null: every character), path, files, voicelines, utc): what was exported; export_files(folder_key, clip_id, voice_id, category_id, number, file, …): each file written.
- extraction_memo, sound_windows, export_numbers, schema_migrations: Clipper's internal notes.

The app (app.…, one for every project):
- app.settings(key, value): language of the interface ('es'|'en'), noise_reduction, level_volume, composition, clip_max_seconds, voice_min_similarity and voice_margin (the strictness), active_llm, library_root, export_folder, last_template…
- app.templates(id, name, built_in, based_on, created_utc, updated_utc, content): the templates; content is JSON, a list of categories, each {"id", "name", "kind" ('speech'|'sound'), "group", "soundGroups", "texts": {"en": {"definition", "examples", "exclude"}, "es": {…}}}. A clip's category_id is one of these ids. For example: select json_extract(c.value, '$.name') as category, json_extract(c.value, '$.kind') as kind from app.templates t, json_each(t.content) c where t.id = (select template_id from project_template).
- app.export_profiles(id, name, built_in, target, format, bitrate, sample_rate, last_used_utc); app.imported_llms(id, name, file_name, size_bytes, added_utc); app.category_translations.

A word of the question that is not one of Clipper's (a deleted scene, a season, a making-of, a trailer) may be part of the names of files, sources, characters or categories: look for it there (name like '%…%') before you say there is none.
Results show a length in _ms also in seconds or minutes, and a _utc time also as local time, in brackets; a column named for its unit (…_seconds, …_minutes, …_hours, …_percent) shows it.

Functions: says(text, 'words') is 1 when the text has those whole words, whatever the case or the accents; clock(ms) writes a time as mm:ss. SQLite's json_each, json_extract, date and time functions work. Blobs (embedding, style, data) show only their size."""


def shown(value):
    if value is None: return "(none)"
    if isinstance(value, bytes): return f"({len(value)} bytes)"
    if isinstance(value, float): return f"{value:.4f}".rstrip("0").rstrip(".")
    text = str(value).replace("\n", " ")
    return text if len(text) <= CELL else text[:CELL - 1] + "…"


def length(ms):
    s = ms / 1000
    if s < 60: return f"{s:.2f}".rstrip("0").rstrip(".") + " s"
    # Whole seconds cut, as clock() and Clipper's own times write them.
    h, rest = divmod(int(s), 3600)
    m, s = divmod(rest, 60)
    return (f"{h} h " if h else "") + f"{m} min {s} s"


# A column's unit, from its name: what the query called it.
UNITS = [(r"(?:^|_)(?:ms|millis\w*)$", None), (r"(?:^|_)(?:s|sec|secs|seconds?|segundos?)$|seconds|segundos", "s"), (r"(?:^|_)(?:min|mins|minutes?|minutos?)$|minutes|minutos", "min"),
         (r"(?:^|_)(?:h|hrs?|hours?|horas?)$|hours|horas", "h"), (r"(?:^|_)(?:pct|percent|porcentaje)$|percent|porcentaje", "%")]


def told(column, value):
    """A length in milliseconds also in seconds or minutes, a UTC time also as local time, and a figure with the unit its column's name says: what a person says,
    so it need not be worked out."""
    name = (column or "").lower()
    if isinstance(value, (int, float)) and not isinstance(value, bool):
        for pattern, unit in UNITS:
            if re.search(pattern, name):
                return f"{shown(value)} ({length(value)})" if unit is None else f"{shown(value)} {unit}"
        return shown(value)
    if isinstance(value, str) and (name.endswith("_utc") or name == "utc") and len(value) >= 19 and value[4] == "-":
        try: local = datetime.fromisoformat(value.replace("Z", "+00:00")).astimezone()
        except ValueError: return shown(value)
        return f"{shown(value)} (local {local.strftime('%Y-%m-%d %H:%M')})"
    return shown(value)


def table(columns, rows, total, chars):
    if not rows: return "0 rows."
    lines, used = [" | ".join(columns)], 0
    for row in rows:
        line = " | ".join(told(c, v) for c, v in zip(columns, row))
        if used + len(line) > chars: break
        lines.append(line)
        used += len(line) + 1
    n = len(lines) - 1
    return "\n".join(lines) + (f"\n({total} rows)" if n == total else f"\n(the first {n} of {total} rows; for the rest, ask for less or let the database add it up)")


def connect(root, name):
    """A project's database as main, or an empty one with no project, and the app's as app; read-only and immutable."""
    path = f"file:{root}/{name}/clipper-project.db?mode=ro&immutable=1" if name else "file::memory:"
    db = sqlite3.connect(path, uri=True, isolation_level=None, check_same_thread=False)
    db.setlimit(sqlite3.SQLITE_LIMIT_LENGTH, 10_000_000)
    db.create_function("says", 2, says, deterministic=True)
    db.create_function("clock", 1, clock, deterministic=True)
    db.execute("attach database ? as app", (f"file:{root}/clipper.db?mode=ro&immutable=1",))
    return db


class Tables:
    def __init__(self, root, name):
        self.root, self.name = root, name
        self.projects = sorted(n for n in os.listdir(root) if os.path.exists(f"{root}/{n}/clipper-project.db"))
        self.dbs = {name: connect(root, name)}
        self._repeats = None

    def db(self, project=None):
        project = project or self.name
        if project not in self.dbs:
            if project not in self.projects: return None
            self.dbs[project] = connect(self.root, project)
        return self.dbs[project]

    def rows(self, sql, args=(), limit=ROWS, guarded=False, project=None):
        """(columns, rows, all of them counted, error)"""
        db = self.db(project)
        if db is None: return [], [], 0, f"there is no project called {project!r}; the projects are: {', '.join(self.projects)}"
        ends = time.time() + SECONDS
        def allowed(action, a, b, database, view):
            # Only reading: SELECT, reading a table or view, functions, recursive queries, and the pragmas that describe the tables.
            if action == sqlite3.SQLITE_PRAGMA and a in ("table_info", "table_xinfo", "table_list", "index_list", "index_info", "foreign_key_list"): return sqlite3.SQLITE_OK
            return sqlite3.SQLITE_OK if action in (sqlite3.SQLITE_SELECT, sqlite3.SQLITE_READ, sqlite3.SQLITE_FUNCTION, 33) else sqlite3.SQLITE_DENY
        if guarded: db.set_authorizer(allowed)
        db.set_progress_handler(lambda: 1 if time.time() > ends else 0, 20000)
        try:
            cursor = db.execute(sql, args)
            columns = [d[0] for d in cursor.description or []]
            rows = cursor.fetchmany(limit + 1)
            total = len(rows)
            if total > limit: total += sum(1 for _ in cursor)
            return columns, rows[:limit], total, None
        except sqlite3.OperationalError as e:
            if "no such table" in str(e) and not (project or self.name): return [], [], 0, f"{e}: no project is open, so name the project whose database you want to read"
            return [], [], 0, "it took too long: ask for less" if "interrupt" in str(e) else str(e)
        except (sqlite3.DatabaseError, sqlite3.Warning, sqlite3.ProgrammingError) as e:
            return [], [], 0, "only one SELECT can be run" if "not authorized" in str(e) or "one statement" in str(e) else str(e)
        finally:
            db.set_progress_handler(None, 0)
            if guarded: db.set_authorizer(None)

    # ------------------------------------------------------------------ reading a file

    def read(self, a, chars):
        if not self.name: return "No project is open."
        c, r, _, e = self.rows("select id, name from source_items where name like ? and state <> 'Duplicate' order by length(name) limit 1", (f"%{a.get('file', '')}%",))
        if not r: return "No file has that name."
        item, file = r[0]
        f0, t0 = a.get("from_minute") or 0, a.get("to_minute")
        rows = self.rows("select clock(start_ms), start_ms, text from phrases where item_id = ? and start_ms >= ? and start_ms < ? order by start_ms", (item, f0 * 60000, (t0 if t0 is not None else 1e9) * 60000), 20000)[1]
        if not rows: return f"{file}: nothing is said there."
        out, used = [], 0
        for at, start, text in rows:
            if used + len(text) + 7 > chars: break
            out.append(f"{at} {text}"); used += len(text) + 7
        more = len(out) < len(rows)
        return f"{file}, from {out[0].split()[0]}:\n" + "\n".join(out) + (f"\n(it goes on: read from minute {int(rows[len(out)][1] // 60000)})" if more else "\n(end of what was asked)")

    # ------------------------------------------------------------------ comparing what is said (M7.4)

    def repeats(self):
        """M7.4's comparison and Clipper's choice of the files left over (TextRepeats.Decide), worked out once."""
        if self._repeats is not None: return self._repeats
        db = self.dbs[self.name]
        items = {r[0]: r for r in db.execute("""select i.id, i.name, s.position, i.position,
              exists(select 1 from item_flags f where f.item_id = i.id and f.flag = 'excluded'),
              (select count(*) from clips c where c.item_id = i.id and c.state = 'Published'), (select count(*) from clips c where c.item_id = i.id)
              from source_items i join sources s on s.id = i.source_id where i.state <> 'Duplicate'""")}
        words = defaultdict(list)
        for item, text in db.execute("select item_id, text from phrases order by item_id, start_ms"): words[item] += plain(text).split()
        runs = {f: {" ".join(w[i:i + 5]) for i in range(len(w) - 4)} for f, w in words.items() if f in items}
        pairs = compare(runs, None)
        live = lambda f: not items[f][4]
        parent, left = {}, {}
        def root(f):
            while parent[f] != f: parent[f] = parent[parent[f]]; f = parent[f]
            return f
        for short, long_, share, what in pairs:
            if what == "the same" and live(short) and live(long_):
                parent.setdefault(short, short); parent.setdefault(long_, long_)
                ra, rb = root(short), root(long_)
                if ra != rb: parent[rb] = ra
        groups = defaultdict(list)
        for f in parent: groups[root(f)].append(f)
        for group in groups.values():
            kept = sorted(group, key=lambda f: (-items[f][5], -items[f][6], -len(runs.get(f, ())), items[f][2], items[f][3], f))[0]
            for f in group:
                if f != kept: left[f] = kept
        for short, long_, share, what in sorted((p for p in pairs if p[3] == "the first is inside the second"), key=lambda p: (-len(runs.get(p[1], ())), -p[2])):
            if not live(short) or not live(long_) or short in left or long_ in left: continue
            left[short] = long_
        for f in list(left):
            kept, hops = left[f], 0
            while kept in left and hops < len(left): kept, hops = left[kept], hops + 1
            left[f] = kept
        compared = sum(1 for f in runs if len(runs[f]) >= 40)
        self._repeats = (items, pairs, left, compared, len(items))
        return self._repeats

    def compare_text(self, a, chars):
        if not self.name: return "No project is open."
        items, pairs, left, compared, files = self.repeats()
        name = lambda f: items[f][1]
        only = (a.get("file") or "").lower()
        shown_pairs = [p for p in pairs if not only or only in name(p[0]).lower() or only in name(p[1]).lower()]
        lines = [f"{compared} of {files} files have enough said to be compared (runs of five words in common, over the shorter file's runs)."]
        if not shown_pairs: lines.append("No file says what another one says." if not only else "That file says what no other one says.")
        else:
            lines.append("file | other_file | what | shared_percent")
            for short, long_, share, what in shown_pairs: lines.append(f"{name(short)} | {name(long_)} | {what} | {share} %")
        over = [(f, k) for f, k in left.items() if not only or only in name(f).lower() or only in name(k).lower()]
        if over:
            lines.append("Clipper would leave these over (the one that stays in its place after the arrow):")
            lines += [f"{name(f)} → {name(k)}" for f, k in sorted(over, key=lambda x: name(x[0]))]
        excluded = [name(f) for f in items if items[f][4]]
        if excluded: lines.append("Already excluded: " + ", ".join(sorted(excluded)))
        text, used, out = "\n".join(lines), 0, []
        for line in lines:
            if used + len(line) > chars: out.append(f"(cut: {len(lines) - len(out)} more lines; name a file to see its own)"); break
            out.append(line); used += len(line) + 1
        return "\n".join(out)

    # ------------------------------------------------------------------ the first line

    def first_facts(self):
        names = ", ".join(self.projects)
        if not self.name: return f"No project is open. Every project: {names}."
        one = lambda sql: self.rows(sql)[1]
        files = one("select count(*), round(sum(duration_ms) / 3600000.0, 1) from source_items where state <> 'Duplicate'")[0]
        states = dict(one("select state, count(*) from clips group by state"))
        who = ", ".join(r[0] for r in one("select name from voices order by position"))
        return (f"Open project: \"{self.name}\": {files[0]} files, {files[1] or 0} hours; characters: {who or 'none'}; clips: {states.get('Published', 0)} published, "
                f"{states.get('Pending', 0)} doubtful, {states.get('Rejected', 0)} rejected. Every project: {names}.")
