"""Writes CrossVoice Clipper's Linux release archive (S11.3, D143) from a folder built on Windows.

Windows' tar.exe records no execute bits, so this script sets the modes itself: 0755 for folders, ELF programs (not shared
libraries) and shell scripts, 0644 for the rest. Owner and group are root (0), with no user names, and every entry has the same
time, so the archive does not depend on who built it.

usage: python build_linux_tar.py <folder> <archive.tar.gz> <mtime seconds>
"""
import gzip
import os
import sys
import tarfile


def executable(path: str, name: str) -> bool:
    if name.endswith(".sh"):
        return True
    if ".so" in name:
        return False
    with open(path, "rb") as handle:
        return handle.read(4) == b"\x7fELF"


def main() -> int:
    folder, archive, mtime = os.path.abspath(sys.argv[1]), sys.argv[2], int(sys.argv[3])
    top = os.path.basename(folder)
    count = 0
    with open(archive, "wb") as raw, gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=mtime) as zipped, \
            tarfile.open(fileobj=zipped, mode="w", format=tarfile.PAX_FORMAT) as tar:
        def add(path: str, arcname: str, is_dir: bool) -> None:
            info = tar.gettarinfo(path, arcname)
            info.uid = info.gid = 0
            info.uname = info.gname = ""
            info.mtime = mtime
            info.mode = 0o755 if is_dir or executable(path, os.path.basename(path)) else 0o644
            if is_dir:
                tar.addfile(info)
            else:
                with open(path, "rb") as handle:
                    tar.addfile(info, handle)

        add(folder, top, True)
        for current, dirs, files in os.walk(folder):
            dirs.sort()
            relative = os.path.relpath(current, folder)
            base = top if relative == "." else f"{top}/{relative.replace(os.sep, '/')}"
            for name in dirs:
                add(os.path.join(current, name), f"{base}/{name}", True)
            for name in sorted(files):
                add(os.path.join(current, name), f"{base}/{name}", False)
                count += 1
    print(f"{count} files")
    return 0


if __name__ == "__main__":
    sys.exit(main())
