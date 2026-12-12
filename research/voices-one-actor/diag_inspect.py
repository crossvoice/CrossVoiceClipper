"""Read-only look at a copied «Rick and Mory» project database: labels, answers, styles, what lacks style and why.

Usage: python diag_inspect.py <clipper-project.db>
"""
import sqlite3
import sys
from collections import Counter

db = sqlite3.connect(f"file:{sys.argv[1]}?mode=ro", uri=True)
q = lambda sql, *a: list(db.execute(sql, a))

print("tables:", [r[0] for r in q("select name from sqlite_master where type='table'")])
print("schema:", q("select * from schema_migrations order by 1 desc limit 3"))
for t in ("phrases", "phrase_labels", "source_items", "preparations", "voices", "source_answers"):
    print(t, [r[1] for r in q(f"pragma table_info({t})")])

voices = dict(q("select id, name from voices"))
print("voices:", voices, q("select name, min_similarity, margin from voices"))
print("labels by kind/voice:")
for kind, voice, n, styled, emb in q("""select kind, voice_id, count(*), sum(style is not null), sum(embedding is not null)
                                        from phrase_labels group by kind, voice_id order by kind"""):
    print(f"  {kind:7} {voices.get(voice, voice)!s:8} n={n} styled={styled} embedding={emb}")
print("answers:", q("select voice_id, count(*) from source_answers group by voice_id"))
print("labeled_utc range:", q("select min(labeled_utc), max(labeled_utc), count(distinct labeled_utc) from phrase_labels"))

print("phrases:", q("""select count(*), sum(style is not null), sum(embedding is not null),
                       sum(style is null and embedding is not null), sum(style is null and embedding is null) from phrases"""))
# The phrases without style: why.
rows = q("""select p.item_id, p.end_ms - p.start_ms, p.embedding is not null, i.state, 0, pr.state, i.name
            from phrases p join source_items i on i.id = p.item_id left join preparations pr on pr.item_id = p.item_id
            where p.style is null""")
print("no style:", len(rows))
print("  by (embedding, item state, excluded, preparation):", Counter((r[2], r[3], r[4], r[5]) for r in rows).most_common())
print("  durations (ms) quantiles:", sorted(r[1] for r in rows)[:: max(1, len(rows) // 10)])
print("  files:", len({r[0] for r in rows}), "top:", Counter(r[6] for r in rows).most_common(8))
emb_rows = [r for r in rows if r[2]]
print("  with embedding, no style:", len(emb_rows), Counter((r[3], r[4], r[5]) for r in emb_rows).most_common(), Counter(r[6] for r in emb_rows).most_common(8))

lrows = q("""select l.kind, l.voice_id, l.embedding is not null, exists(select 1 from phrases p where p.id = l.phrase_id),
                    (select p.style is not null from phrases p where p.id = l.phrase_id), l.end_ms - l.start_ms, l.item_id,
                    exists(select 1 from source_items i where i.id = l.item_id)
             from phrase_labels l where l.style is null""")
print("labels without style:", len(lrows))
for r in lrows:
    print("  ", r[0], voices.get(r[1], r[1]), "emb", r[2], "phraseExists", r[3], "phraseStyled", r[4], "ms", r[5], "itemExists", r[7])
# Do styles hold NaN (a phrase shorter than one frame)?
import struct, math
nan = 0
for (blob,) in q("select style from phrases where style is not null"):
    v = struct.unpack(f"<{len(blob)//4}f", blob)
    if any(math.isnan(x) for x in v): nan += 1
print("styled phrases with some NaN value:", nan)
