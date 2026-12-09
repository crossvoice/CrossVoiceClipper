"""Reads the license each pinned third-party component declares upstream (S11.1, NEXT_STEPS: third-party notices checked against
each upstream license): PyPI's metadata for every wheel of the engine's packages on both OSes, Hugging Face's model cards for the
audio models and the recommended LLM, and GitHub's license detection for the tools. Only public metadata is read; nothing is
downloaded and nothing about the PC or the user is sent.

Run from the repository root: python -I tools/licenses/check_upstream.py > .local/evidence/s11.1-licenses.json
"""

import json
import re
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CATALOG = ROOT / "src" / "CrossVoiceClipper.Engine" / "Infrastructure" / "Models" / "model-catalog.json"
AGENT = {"User-Agent": "crossvoice-clipper-license-check"}


def get(url):
    request = urllib.request.Request(url, headers=AGENT)
    with urllib.request.urlopen(request, timeout=30) as response:
        return json.load(response)


def pypi(name, version):
    try:
        info = get(f"https://pypi.org/pypi/{name}/{version}/json")["info"]
    except Exception as error:  # noqa: BLE001 - reported, not fatal
        return {"error": str(error)}
    classifiers = [c.split(" :: ")[-1] for c in info.get("classifiers") or [] if c.startswith("License ::")]
    license_text = (info.get("license") or "").strip()
    return {"license_expression": info.get("license_expression"), "license": license_text[:120], "classifiers": classifiers}


def main():
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    wheels = {}
    for package in catalog["packages"]:
        if package["id"] != "engine.packages":
            continue
        for item in package["files"]:
            name, version = item["url"].rsplit("/", 1)[1].split("-")[:2]
            version = urllib.request.unquote(version).split("+")[0]
            wheels[(name.replace("_", "-").lower(), version)] = None
    result = {"pypi": {}, "huggingface": {}, "github": {}}
    for name, version in sorted(wheels):
        result["pypi"][f"{name}=={version}"] = pypi(name, version)
    repos = set(re.findall(r"https://huggingface\.co/([^/]+/[^/]+)/resolve/", CATALOG.read_text(encoding="utf-8")))
    for repo in sorted(repos):
        try:
            card = get(f"https://huggingface.co/api/models/{repo}")
            data = card.get("cardData") or {}
            result["huggingface"][repo] = {"license": data.get("license"), "license_name": data.get("license_name"),
                                           "tags": [t for t in card.get("tags", []) if t.startswith("license:")]}
        except Exception as error:  # noqa: BLE001
            result["huggingface"][repo] = {"error": str(error)}
    for repo in ["astral-sh/python-build-standalone", "ggml-org/llama.cpp", "GyanD/codexffmpeg", "BtbN/FFmpeg-Builds",
                 "denoland/deno", "yt-dlp/yt-dlp", "jrgillick/laughter-detection"]:
        try:
            result["github"][repo] = get(f"https://api.github.com/repos/{repo}/license")["license"]["spdx_id"]
        except Exception as error:  # noqa: BLE001
            result["github"][repo] = {"error": str(error)}
    json.dump(result, sys.stdout, indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
