"""Download the pinned S1 models into an ignored store, resumable and verified.

Usage: python fetch_models.py <models.json> <store> [id ...]

Each file is downloaded to <name>.part with HTTP Range resume, then verified before it
is renamed into place:
- Hugging Face LFS files by the SHA-256 the Hub publishes for the pinned revision;
- small Hugging Face files by their Git blob SHA-1 and size;
- GitHub release assets by the published SHA-256 digest;
- plain URLs by the SHA-256 pinned in the manifest.
A local copy (for example a model I already have) is used only when its SHA-256
matches. The resolved hashes are written to <store>/models.lock.json.
This is measurement tooling; it also rehearses the behavior the D38 assistant needs.
"""

import hashlib
import json
import os
import shutil
import sys
import time
import urllib.request
import zipfile
from pathlib import Path

AGENT = {"User-Agent": "crossvoice-clipper-s1-measurement"}


def get_json(url):
    request = urllib.request.Request(url, headers=AGENT)
    with urllib.request.urlopen(request, timeout=60) as response:
        return json.load(response)


def file_sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for block in iter(lambda: handle.read(1 << 22), b""):
            digest.update(block)
    return digest.hexdigest()


def git_blob_sha1(path):
    size = os.path.getsize(path)
    digest = hashlib.sha1(f"blob {size}\0".encode())
    with open(path, "rb") as handle:
        for block in iter(lambda: handle.read(1 << 22), b""):
            digest.update(block)
    return digest.hexdigest()


def download(url, target, expected_size=None):
    """Resumable download to target.part; returns seconds spent and bytes transferred."""
    partial = target.with_name(target.name + ".part")
    target.parent.mkdir(parents=True, exist_ok=True)
    started = time.monotonic()
    transferred = 0
    for attempt in range(1, 6):
        have = partial.stat().st_size if partial.exists() else 0
        if expected_size is not None and have == expected_size:
            break
        headers = dict(AGENT)
        if have:
            headers["Range"] = f"bytes={have}-"
        try:
            request = urllib.request.Request(url, headers=headers)
            with urllib.request.urlopen(request, timeout=60) as response:
                append = have and response.status == 206
                with open(partial, "ab" if append else "wb") as handle:
                    while block := response.read(1 << 22):
                        handle.write(block)
                        transferred += len(block)
            break
        except OSError as error:
            print(f"  attempt {attempt} interrupted: {error}; resuming", flush=True)
            time.sleep(2 * attempt)
    else:
        raise RuntimeError(f"download failed after retries: {url}")
    return partial, time.monotonic() - started, transferred


def verify_and_place(partial, target, check):
    kind, value = check
    actual = file_sha256(partial) if kind == "sha256" else git_blob_sha1(partial)
    if actual != value:
        partial.unlink()
        raise ValueError(f"verification failed for {target.name}: {kind} {actual} != {value}")
    partial.replace(target)
    return actual


def fetch_hf(entry, store, lock):
    info = get_json(
        f"https://huggingface.co/api/models/{entry['repo']}/revision/{entry['revision']}?blobs=true"
    )
    siblings = {s["rfilename"]: s for s in info["siblings"]}
    folder = store / entry["id"]
    for name in entry["files"]:
        sibling = siblings[name]
        lfs = sibling.get("lfs")
        check = ("sha256", lfs["sha256"]) if lfs else ("sha1", sibling["blobId"])
        size = sibling["size"]
        target = folder / name
        record = {"entry": entry["id"], "file": f"{entry['id']}/{name}", "bytes": size,
                  "check": f"{check[0]}:{check[1]}"}
        if target.exists() and target.stat().st_size == size:
            record["status"] = "present"
        else:
            local = next((Path(os.path.expandvars(p)) for p in entry.get("local_copies", [])
                          if Path(os.path.expandvars(p)).is_file()), None)
            if local and local.stat().st_size == size and check[0] == "sha256" \
                    and file_sha256(local) == check[1]:
                folder.mkdir(parents=True, exist_ok=True)
                partial = target.with_name(target.name + ".part")
                shutil.copyfile(local, partial)
                verify_and_place(partial, target, check)
                record["status"] = "copied from a verified local file"
            else:
                url = f"https://huggingface.co/{entry['repo']}/resolve/{entry['revision']}/{name}"
                partial, seconds, moved = download(url, target, size)
                verify_and_place(partial, target, check)
                record.update(status="downloaded", seconds=round(seconds, 1), transferred=moved)
        print(f"  {record['file']}: {record['status']}", flush=True)
        lock.append(record)


def fetch_url(entry, store, lock):
    target = store / entry["id"] / entry["file"]
    record = {"entry": entry["id"], "file": f"{entry['id']}/{entry['file']}",
              "check": f"sha256:{entry['sha256']}"}
    if target.exists() and file_sha256(target) == entry["sha256"]:
        record["status"] = "present"
    else:
        partial, seconds, moved = download(entry["url"], target)
        verify_and_place(partial, target, ("sha256", entry["sha256"]))
        record.update(status="downloaded", seconds=round(seconds, 1), transferred=moved)
    record["bytes"] = target.stat().st_size
    print(f"  {record['file']}: {record['status']}", flush=True)
    lock.append(record)


def fetch_release(entry, store, lock):
    release = get_json(f"https://api.github.com/repos/{entry['repo']}/releases/tags/{entry['tag']}")
    assets = {a["name"]: a for a in release["assets"]}
    folder = store / entry["id"]
    for name in entry["assets"]:
        asset = assets[name]
        digest = (asset.get("digest") or "").removeprefix("sha256:")
        if not digest:
            raise ValueError(f"release asset without a published digest: {name}")
        target = folder / name
        record = {"entry": entry["id"], "file": f"{entry['id']}/{name}", "bytes": asset["size"],
                  "check": f"sha256:{digest}"}
        if target.exists() and file_sha256(target) == digest:
            record["status"] = "present"
        else:
            partial, seconds, moved = download(asset["browser_download_url"], target, asset["size"])
            verify_and_place(partial, target, ("sha256", digest))
            record.update(status="downloaded", seconds=round(seconds, 1), transferred=moved)
        with zipfile.ZipFile(target) as archive:
            archive.extractall(folder / "bin")
        print(f"  {record['file']}: {record['status']}", flush=True)
        lock.append(record)


def main(manifest_path, store, wanted):
    manifest = json.loads(Path(manifest_path).read_text(encoding="utf-8"))
    store = Path(store)
    store.mkdir(parents=True, exist_ok=True)
    lock_path = store / "models.lock.json"
    lock = json.loads(lock_path.read_text(encoding="utf-8")) if lock_path.exists() else []
    for entry in manifest["entries"]:
        if wanted and entry["id"] not in wanted:
            continue
        print(entry["id"], flush=True)
        lock = [r for r in lock if r["entry"] != entry["id"]]
        {"hf": fetch_hf, "url": fetch_url, "github-release": fetch_release}[entry["kind"]](
            entry, store, lock)
        lock_path.write_text(json.dumps(lock, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], set(sys.argv[3:]))
