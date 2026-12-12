"""Tables from `--live-voice-replay`'s replay.json (why doubts grew on n2.24).

Usage: python diag_tables.py <replay.json>
"""
import json
import sys

r = json.load(open(sys.argv[1], encoding="utf-8-sig"))
curve = r["curve"]
chars = ["Rick", "Morty"]
variants = ["preD234", "n224", "noneWithoutOtherWithVoice", "fixed80", "fixed90", "charsOnly", "charsOnlyFixed80", "charsOnlyFixed90"]


def line(row, key):
    cells = []
    for c in chars:
        cells += [row[f"sure.{c}.{key}"], row[f"doubt.{c}.{key}"], f"{100 * (row[f'decides.{c}.{key}'] or 0):.0f} %", row[f"phrases.{c}.{key}"]]
    return cells


print("== Curve: answers replayed in order; sure / doubtful / decided / phrases per character ==")
print("answers\tlast(UTC)\tothers\trefs R/M\tmin R/M\tthr n224\t" + "\t".join(f"{k}.{c}" for k in ("pre", "n224") for c in ("R sure", "R doubt", "R dec", "R phr", "M sure", "M doubt", "M dec", "M phr")))
for row in curve:
    print("\t".join(str(x) for x in [row["answers"], row["lastAnswerUtc"], row["others"], f"{row['refs.Rick']}/{row['refs.Morty']}",
                                     f"{row['min.Rick']}/{row['min.Morty']}", row["thr.n224"]] + line(row, "preD234") + line(row, "n224")))

for at in (r["answersBeforeN224"], r["answers"]):
    row = next(x for x in curve if x["answers"] == at)
    print(f"\n== Whole project at {at} answers (others with a suggestion's character counted / ignored) ==")
    print("variant\tthr\tR sure\tR doubt\tR dec\tR phrases\tM sure\tM doubt\tM dec\tM phrases")
    for v in variants:
        for tag in ("", "|othersNoVoice"):
            key = v + tag
            print("\t".join(str(x) for x in [key, row.get(f"thr.{key}")] + line(row, key)))

for name in ("heldOutBeforeN224", "heldOutNow", "heldOutNowOthersNoVoice"):
    h = r[name]
    print(f"\n== {name}: {h['answers']} answers, {h['characterAnswers']} of a character, {h['files']} files, each held out by its file ==")
    print("variant\tdecided\tcorrect\twrong char\tundecided\tother taken\tother-with-voice taken\tthresholds")
    for v in variants:
        x = h["variants"][v]
        o = x["outcome"]
        print("\t".join(str(c) for c in [v, f"{100 * x['decided']:.1f} %", o.get("character.correct", 0), o.get("character.wrongCharacter", 0),
                                         o.get("character.undecided", 0), o.get("other.takenAsCharacter", 0), o.get("otherWithVoice.takenAsCharacter", 0), x["thresholds"]]))

for name in ("innerCvBeforeN224", "innerCvNow"):
    cv = r[name]
    print(f"\n== {name}: the product's inner cross-validation, chosen {cv['threshold']} ==")
    print("tau\tdecided\twrong char\tother taken\tother-with-voice taken\terror")
    for t in cv["table"]:
        print(f"{t['Tau']:.2f}\t{t['Decided']}\t{t['WrongCharacter']}\t{t['NoneTaken']}\t{t['OtherWithVoiceTaken']}\t{100 * t['error']:.1f} %")
