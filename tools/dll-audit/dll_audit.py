"""Lists every DLL that the engine's binaries import (normal and delay-load) and that is not found
inside the given folders, with where this PC has it (System32 or nowhere). Windows' own DLLs, the
NVIDIA driver's and a redistributable all show as System32: telling them apart is the reader's job.
A DLL loaded at run time (LoadLibrary, like CTranslate2's cuBLAS) never shows here.

    python tools/dll-audit/dll_audit.py <folder> [<folder>...]
    WANT=msvcp140.dll python tools/dll-audit/dll_audit.py <folder>   # also every binary that imports it
"""
import os
import struct
import sys
from collections import defaultdict
from pathlib import Path

ROOTS = [Path(p) for p in sys.argv[1:]]
SYSTEM32 = Path(os.environ["SystemRoot"]) / "System32"


def rva_to_off(sections, rva):
    for va, size, raw, rawsize in sections:
        if va <= rva < va + max(size, rawsize):
            return rva - va + raw
    return None


def cstr(data, off):
    end = data.index(b"\0", off)
    return data[off:end].decode("ascii", "replace")


def imports(path):
    data = path.read_bytes()
    if data[:2] != b"MZ":
        return set()
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    if data[pe:pe + 4] != b"PE\0\0":
        return set()
    nsec = struct.unpack_from("<H", data, pe + 6)[0]
    optsize = struct.unpack_from("<H", data, pe + 20)[0]
    opt = pe + 24
    magic = struct.unpack_from("<H", data, opt)[0]
    dd = opt + (112 if magic == 0x20B else 96)
    sec = opt + optsize
    sections = []
    for i in range(nsec):
        s = sec + 40 * i
        vsize, va, rawsize, raw = struct.unpack_from("<IIII", data, s + 8)
        sections.append((va, vsize, raw, rawsize))
    names = set()
    # 1: import table (20-byte descriptors, name at +12); 13: delay import (32-byte, name at +4)
    for index, size, name_at in ((1, 20, 12), (13, 32, 4)):
        rva, length = struct.unpack_from("<II", data, dd + 8 * index)
        if not rva:
            continue
        off = rva_to_off(sections, rva)
        while off is not None and off + size <= len(data):
            entry = data[off:off + size]
            if entry == b"\0" * size:
                break
            name_rva = struct.unpack_from("<I", entry, name_at)[0]
            noff = rva_to_off(sections, name_rva)
            if noff is None:
                break
            names.add((cstr(data, noff).lower(), "delay" if index == 13 else "load"))
            off += size
    return names


binaries = [p for root in ROOTS for p in root.rglob("*") if p.suffix.lower() in (".dll", ".pyd", ".exe") and p.is_file()]
own = {p.name.lower() for p in binaries}
DRIVER = {"nvcuda.dll", "nvml.dll", "vulkan-1.dll", "nvapi64.dll", "opencl.dll", "nvrtc64_120_0.dll"}
missing = defaultdict(set)
errors = 0
for b in binaries:
    try:
        for name, kind in imports(b):
            if name in own or name.startswith(("api-ms-win-", "ext-ms-")):
                continue
            missing[(name, kind)].add(str(b))
    except Exception as e:  # noqa: BLE001
        errors += 1
for (name, kind), users in sorted(missing.items()):
    where = "System32" if (SYSTEM32 / name).exists() else "NOWHERE on this PC"
    tag = "driver" if name in DRIVER else ""
    sample = sorted(users)[0]
    print(f"{name:32} {kind:5} {where:20} {tag:6} x{len(users):<3} e.g. {sample}")
print(f"binaries: {len(binaries)}, unreadable: {errors}")
want = os.environ.get("WANT", "").split(",")
for (name, kind), users in sorted(missing.items()):
    if name in want:
        print("==", name)
        for u in sorted(users):
            print("  ", u.split("models", 1)[-1])
