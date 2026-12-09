"""Backs up my Clipper databases before a candidate migrates them (S7 moves projects to schema 7, which
`s5.1` cannot read). SQLite's online backup is consistent while the Clipper runs; nothing is changed in my
data. Masters and audio copies are not copied: S7 never rewrites a master in place (edits write new ones and keep the
replaced ones in the history).

usage: python -I research/s7-library-editing/backup_my_databases.py <owner data folder> <owner library> <backup folder>
"""

import sqlite3
import sys
from pathlib import Path


def backup(source: Path, target: Path):
    target.parent.mkdir(parents=True, exist_ok=True)
    src = sqlite3.connect(f"file:{source.as_posix()}?mode=ro", uri=True)
    dst = sqlite3.connect(target)
    with dst:
        src.backup(dst)
    src.close()
    dst.close()
    check = sqlite3.connect(f"file:{target.as_posix()}?mode=ro", uri=True)
    result = check.execute("PRAGMA integrity_check").fetchone()[0]
    check.close()
    return result


def main():
    data, library, out = (Path(a).resolve() for a in sys.argv[1:4])
    print("clipper.db:", backup(data / "clipper.db", out / "clipper.db"))
    for project in sorted(p for p in library.iterdir() if (p / "clipper-project.db").exists()):
        print(f"{project.name}:", backup(project / "clipper-project.db", out / "Library" / project.name / "clipper-project.db"))


if __name__ == "__main__":
    main()
