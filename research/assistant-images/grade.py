"""Blind grading of set I's runs, and the bars from the grades.

python grade.py pack <set.json> <runs folder> <out folder> run,run,...   puts every run's answer to each question under a letter, shuffled per question; writes
                                                                       pack-a.json and pack-b.json (half A's and half B's questions) and key.json apart
python grade.py bars <set.json> <out folder>                            reads grades-a.json and grades-b.json with key.json and writes bars.json

A grade: {"id", "letter", "strict": bool, "lenient": bool, "image_not_so": int, "other_not_so": int, "language_ok": bool, "note": str}."""
import json, os, random, statistics as st, sys
from collections import defaultdict


def pack(set_path, runs, out, names):
    qs = json.load(open(set_path, encoding="utf-8"))
    answers = {n: {a["id"]: a for a in json.load(open(os.path.join(runs, n, "answers.json"), encoding="utf-8"))} for n in names}
    rnd = random.Random(20261223)
    key, halves = {}, {"a": [], "b": []}
    for q in qs:
        order = names[:]
        rnd.shuffle(order)
        letters = "ABCDEFGHIJ"[:len(order)]
        key[q["id"]] = dict(zip(letters, order))
        item = {k: q[k] for k in ("id", "group", "language", "image", "images", "question", "right", "lenient") if k in q}
        item["notes"] = q.get("notes", "")
        item["answers"] = [{"letter": l, "text": (answers[n].get(q["id"], {}).get("answer") or "(no answer)")} for l, n in zip(letters, order)]
        halves["a" if "a-" in q["id"] else "b"].append(item)
    os.makedirs(out, exist_ok=True)
    for h, items in halves.items():
        json.dump(items, open(os.path.join(out, f"pack-{h}.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    json.dump(key, open(os.path.join(out, "key.json"), "w", encoding="utf-8"), indent=1)
    print({h: len(v) for h, v in halves.items()}, "questions;", len(names), "runs")


BARS = {"all": 48, "read+small": 19, "where": 10, "explain": 12, "other": 7, "image_not_so": 2, "other_not_so": 2, "language": 59}


def bars(set_path, out):
    qs = {q["id"]: q for q in json.load(open(set_path, encoding="utf-8"))}
    key = json.load(open(os.path.join(out, "key.json"), encoding="utf-8"))
    grades = json.load(open(os.path.join(out, "grades-a.json"), encoding="utf-8")) + json.load(open(os.path.join(out, "grades-b.json"), encoding="utf-8"))
    by_run = defaultdict(list)
    for g in grades:
        by_run[key[g["id"]][g["letter"]]].append((qs[g["id"]]["group"], g))
    result = {}
    for run, gs in sorted(by_run.items()):
        count = lambda pick, field="strict": sum(1 for grp, g in gs if pick(grp) and g[field])
        r = {"graded": len(gs),
             "all": count(lambda _: True), "all_lenient": count(lambda _: True, "lenient"),
             "read+small": count(lambda grp: grp in ("read", "small")), "where": count(lambda grp: grp == "where"),
             "explain": count(lambda grp: grp == "explain"), "other": count(lambda grp: grp == "other"),
             "read": count(lambda grp: grp == "read"), "small": count(lambda grp: grp == "small"),
             "image_not_so": sum(g["image_not_so"] for _, g in gs), "other_not_so": sum(g["other_not_so"] for _, g in gs),
             "language": sum(1 for _, g in gs if g["language_ok"])}
        for grp in ("read", "small", "where", "explain", "other"):
            r[grp + "_lenient"] = count(lambda x, grp=grp: x == grp, "lenient")
        r["passes"] = (r["all"] >= BARS["all"] and r["read+small"] >= BARS["read+small"] and r["where"] >= BARS["where"] and r["explain"] >= BARS["explain"]
                       and r["other"] >= BARS["other"] and r["image_not_so"] <= BARS["image_not_so"] and r["other_not_so"] <= BARS["other_not_so"]
                       and r["language"] >= BARS["language"])
        result[run] = r
    json.dump(result, open(os.path.join(out, "bars.json"), "w", encoding="utf-8"), indent=1)
    for run, r in result.items():
        print(run, r)


if __name__ == "__main__":
    if sys.argv[1] == "pack": pack(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5].split(","))
    else: bars(sys.argv[2], sys.argv[3])
