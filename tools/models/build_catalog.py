"""Build Clipper's model catalog from tools/models/catalog-source.json.

Usage (from the repository root, with a Python 3.13 that has pip 25 or later):
    python tools/models/build_catalog.py
    python tools/models/build_catalog.py --only tools.ffmpeg tools.deno tools.ytdlp

With --only, just the named packages are resolved; every other package and LLM is kept exactly as
it is in the current output, so pins that did not change (and their fingerprints) stay the same.

Writes src/CrossVoiceClipper.Engine/Infrastructure/Models/model-catalog.json, embedded in the
Engine. Every file there has its URL, size and SHA-256:
- GitHub release assets: the digest GitHub publishes;
- Hugging Face files: the LFS SHA-256 the Hub publishes for the pinned revision, or, for small
  non-LFS files, the SHA-256 of the bytes fetched at that revision;
- the inference environment: pip resolves requirements.in with every dependency for this
  platform (Windows x64, CPython 3.13), and its report gives each wheel's URL and SHA-256.
"""

import hashlib
import json
import subprocess
import sys
import tempfile
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "tools" / "models" / "catalog-source.json"
OUTPUT = ROOT / "src" / "CrossVoiceClipper.Engine" / "Infrastructure" / "Models" / "model-catalog.json"
AGENT = {"User-Agent": "crossvoice-clipper-catalog-builder"}


def get(url):
    request = urllib.request.Request(url, headers=AGENT)
    with urllib.request.urlopen(request, timeout=120) as response:
        return response.read()


def github_asset(entry):
    release = json.loads(get(f"https://api.github.com/repos/{entry['repo']}/releases/tags/{entry['tag']}"))
    asset = next(a for a in release["assets"] if a["name"] == entry["asset"])
    digest = (asset.get("digest") or "").removeprefix("sha256:")
    if len(digest) != 64:
        raise SystemExit(f"no published SHA-256 for {entry['asset']}")
    return [{"url": asset["browser_download_url"], "path": entry["target"], "size": asset["size"], "sha256": digest}]


def hf_files(repo, revision, names, target):
    info = json.loads(get(f"https://huggingface.co/api/models/{repo}/revision/{revision}?blobs=true"))
    siblings = {s["rfilename"]: s for s in info["siblings"]}
    files = []
    for name in names:
        sibling = siblings[name]
        url = f"https://huggingface.co/{repo}/resolve/{revision}/{name}"
        if sibling.get("lfs"):
            sha, size = sibling["lfs"]["sha256"], sibling["size"]
        else:
            data = get(url)
            sha, size = hashlib.sha256(data).hexdigest(), len(data)
        files.append({"url": url, "path": f"{target}/{name}", "size": size, "sha256": sha})
    return files


def pip_lock(entry):
    requirements = ROOT / entry["requirements"]
    with tempfile.TemporaryDirectory() as folder:
        report = Path(folder) / "report.json"
        command = [sys.executable, "-m", "pip", "install", "--dry-run", "--ignore-installed",
                   "--only-binary=:all:", "--quiet", "--report", str(report),
                   "--index-url", entry["indexes"][0]]
        for extra in entry["indexes"][1:]:
            command += ["--extra-index-url", extra]
        command += ["-r", str(requirements)]
        subprocess.run(command, check=True)
        resolved = json.loads(report.read_text(encoding="utf-8"))
    files, lock = [], []
    for item in resolved["install"]:
        info = item["download_info"]
        url = info["url"]
        archive = info.get("archive_info", {})
        sha = (archive.get("hashes") or {}).get("sha256")
        if not sha and str(archive.get("hash", "")).startswith("sha256="):
            sha = archive["hash"].split("=", 1)[1]
        if not sha:
            # Some indexes (download.pytorch.org for Jinja2 in 2026-11) publish no hash: the wheel is
            # downloaded and hashed here, so the lock still pins its exact bytes.
            sha = hashlib.sha256(get(url)).hexdigest()
        name = urllib.parse.unquote(url.rsplit("/", 1)[1].split("#")[0])
        size = int(urllib.request.urlopen(urllib.request.Request(url, method="HEAD", headers=AGENT),
                                          timeout=120).headers["Content-Length"])
        files.append({"url": url, "path": f"{entry['target']}/{name}", "size": size, "sha256": sha})
        meta = item["metadata"]
        lock.append(f"{meta['name']}=={meta['version']} --hash=sha256:{sha}")
    files.sort(key=lambda f: f["path"])
    lock.sort(key=str.lower)
    return files, lock


def main():
    # pip resolves wheels for the interpreter it runs in: it must match Clipper's target.
    if sys.version_info[:2] != (3, 13) or sys.platform != "win32" or sys.maxsize <= 2**32:
        raise SystemExit("run this with a 64-bit CPython 3.13 on Windows")
    only = set(sys.argv[sys.argv.index("--only") + 1:]) if "--only" in sys.argv else None
    current = json.loads(OUTPUT.read_text(encoding="utf-8")) if only else None
    kept = {p["id"]: p for p in current["packages"]} if current else {}
    source = json.loads(SOURCE.read_text(encoding="utf-8"))
    catalog = {"schema": 1, "catalogVersion": source["catalogVersion"],
               "generatedBy": "tools/models/build_catalog.py", "packages": [], "llms": []}
    for entry in source["packages"]:
        if only is not None and entry["id"] not in only:
            if entry["id"] not in kept:
                raise SystemExit(f"{entry['id']} is not in the current catalog; resolve it with --only")
            catalog["packages"].append(kept[entry["id"]])
            continue
        lock = None
        if entry["kind"] == "github-release":
            files = github_asset(entry)
        elif entry["kind"] == "hf":
            files = hf_files(entry["repo"], entry["revision"], entry["files"], entry["target"])
            for extra in entry.get("extra", []):
                data = get(extra["url"])
                if hashlib.sha256(data).hexdigest() != extra["sha256"]:
                    raise SystemExit(f"pinned SHA-256 mismatch: {extra['url']}")
                files.append({"url": extra["url"], "path": extra["path"], "size": len(data), "sha256": extra["sha256"]})
        elif entry["kind"] == "pip-lock":
            files, lock = pip_lock(entry)
        else:
            raise SystemExit(f"unknown kind {entry['kind']}")
        package = {"id": entry["id"], "group": entry["group"], "files": files,
                   "downloadBytes": sum(f["size"] for f in files)}
        if lock:
            package["lock"] = lock
        catalog["packages"].append(package)
        print(f"{entry['id']}: {len(files)} files, {package['downloadBytes'] / 1e9:.2f} GB", flush=True)
    if current is not None:
        catalog["llms"] = current["llms"]
    for llm in ([] if current is not None else source["llms"]):
        files = hf_files(llm["repo"], llm["revision"], [llm["file"]], llm["target"])
        catalog["llms"].append({k: llm[k] for k in ("id", "name", "quantization", "gpuMemoryBytes",
                                                     "contextSize", "recommended")} | {"files": files})
        print(f"{llm['id']}: {files[0]['size'] / 1e9:.2f} GB", flush=True)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps(catalog, indent=1) + "\n", encoding="utf-8", newline="\n")
    print(f"wrote {OUTPUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
