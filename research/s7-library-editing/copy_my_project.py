"""Makes an isolated copy of one of my projects to measure S7 on real data. Nothing of my data is
changed:

- the databases are copied with SQLite's online backup, which is consistent while the Clipper runs;
- clip masters and the sources' audio copies are hard links (no bytes copied, and removing the copy leaves the
  originals untouched);
- the copy's library root points at the copy; by default its extraction setting is removed, so nothing extracts in
  it (`--keep-extraction` keeps it, for a measurement that extracts the copy on purpose).

usage: python -I research/s7-library-editing/copy_my_project.py <owner data folder> <owner library> <output folder>
       [project name, default Mandalorian] [--keep-extraction]
"""

import os
import sqlite3
import sys
from pathlib import Path


def backup(source: Path, target: Path):
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists():
        target.unlink()
    src = sqlite3.connect(f"file:{source.as_posix()}?mode=ro", uri=True)
    dst = sqlite3.connect(target)
    with dst:
        src.backup(dst)
    src.close()
    dst.close()


def link_tree(source: Path, target: Path):
    count = 0
    if not source.exists():
        return 0
    for path in source.rglob("*"):
        if path.is_dir():
            continue
        destination = target / path.relative_to(source)
        destination.parent.mkdir(parents=True, exist_ok=True)
        if not destination.exists():
            os.link(path, destination)
            count += 1
    return count


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    keep = "--keep-extraction" in sys.argv
    data, library, output = (Path(a).resolve() for a in args[:3])
    name = args[3] if len(args) > 3 else "Mandalorian"
    out_data = output / "data"
    out_library = output / "Library"
    backup(data / "clipper.db", out_data / "clipper.db")
    db = sqlite3.connect(out_data / "clipper.db")
    with db:
        db.execute("UPDATE settings SET value = ? WHERE key = 'library_root'", (str(out_library),))
    db.close()
    project = library / name
    target = out_library / name
    backup(project / "clipper-project.db", target / "clipper-project.db")
    db = sqlite3.connect(target / "clipper-project.db")
    if not keep:
        with db:
            db.execute("DELETE FROM project_settings WHERE key IN ('extraction', 'reclassify')")
    clips = db.execute("SELECT COUNT(*), SUM(state = 'Pending'), SUM(state = 'Published') FROM clips").fetchone()
    db.close()
    linked = link_tree(project / "clips", target / "clips") + link_tree(project / "sources", target / "sources")
    print(f"copied {name}: clips={clips[0]} pending={clips[1]} published={clips[2]} files linked={linked}")


if __name__ == "__main__":
    main()
