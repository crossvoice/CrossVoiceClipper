"""Scan every version of every file of a Git repository for what must not be published.

Used by slice S11.4 (D173): the evidence I approve before the first push is this
scan over the rewritten history, not only over the last tree.

It reads every blob reachable from every ref, every commit's author, committer and message,
and every ref name, and reports each match by rule and file path. Values of rules marked
secret are never printed, only counted.

Private patterns (names, user names, addresses) are read from a JSON file kept
outside the repository, so the scanner itself names nothing personal:

    {"literals": [{"rule": "author-email", "value": "...", "secret": false}, ...]}

Usage: python scan_history.py <repo> --private <file.json> [--report <out.md>] [--json <out.json>]
Exit code 0 when nothing is found, 1 when something is.
"""

from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from collections import defaultdict
from pathlib import Path

# Generic rules: anything that looks personal, local or secret.
GENERIC = [
    ("windows-user-path", re.compile(rb"[A-Za-z]:[\\/]+Users[\\/]+(?!Public\b|Default\b|<|%|\{|\$)[A-Za-z0-9._ -]+", re.I)),
    ("linux-home-path", re.compile(rb"/home/(?!runner\b|user\b|<|\$|\{)[a-z_][a-z0-9_-]*")),
    ("email", re.compile(rb"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")),
    ("private-ipv4", re.compile(rb"\b(?:192\.168|10\.\d{1,3}|172\.(?:1[6-9]|2\d|3[01]))\.\d{1,3}\.\d{1,3}\b")),
    ("github-token", re.compile(rb"\b(?:ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}")),
    ("api-key", re.compile(rb"\b(?:sk-[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|xox[baprs]-[A-Za-z0-9-]{10,})")),
    ("private-key", re.compile(rb"-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----")),
]

# Emails that are public by design.
EMAIL_ALLOW = re.compile(
    rb"(?:@users\.noreply\.github\.com|@example\.(?:com|org|net)|@localhost"
    rb"|^git@github\.com|@[0-9.]+$|@\d+x\.|@types|@vitejs|@playwright|@fontsource|@babel|@eslint"
    rb"|@rollup|@esbuild|@tanstack|@emotion|@testing-library|@microsoft|@napi-rs|@jridgewell|@isaacs"
    rb"|@pkgjs|@nodelib|@sindresorhus|@humanwhocodes|@ungap|@rolldown|@oxc-project|@tybys|@emnapi"
    rb"|@xtuc|@webassemblyjs|@csstools|@adobe|@react-aria|@internationalized|@swc)",
    re.I,
)

# Paths in history that must never exist in a public repository.
FORBIDDEN_PATHS = re.compile(
    r"(^|/)\.local/|(^|/)\.state/|^artifacts/|^data/|^library/|^models/|\.(?:gguf|safetensors|onnx|pt|pth|ckpt|wav|flac|mp3|m4a|mkv|mp4|webm|pfx|p12|pem|sqlite3)$|(^|/)\.env(\.|$)",
    re.I,
)


def git(repo: Path, *args: str, input_bytes: bytes | None = None) -> bytes:
    return subprocess.run(["git", "-C", str(repo), *args], input=input_bytes, capture_output=True, check=True).stdout


ALLOWED_EMAILS: set[bytes] = set()
ALLOWED_VALUES: set[bytes] = set()
TREE_RULES: set[str] = set()


def load_private(path: Path) -> list[tuple[str, re.Pattern[bytes], bool]]:
    """Literals ({"rule", "value", "word", "case_sensitive", "secret"}) or patterns ({"rule", "regex"}); "allow_emails" lists
    addresses that are public on purpose (the commits' author); "allow_values" lists exact matches that are known not to be personal
    (invented examples, version numbers). A rule with "scope": "tree" is checked in the last commit's tree and in commit messages only,
    not in earlier versions of files (wording rules)."""
    data = json.loads(path.read_text(encoding="utf-8"))
    ALLOWED_EMAILS.update(e.lower().encode("utf-8") for e in data.get("allow_emails", []))
    ALLOWED_VALUES.update(v.encode("utf-8") for v in data.get("allow_values", []))
    rules = []
    for item in data["literals"]:
        flags = 0 if item.get("case_sensitive") else re.I
        if "regex" in item:
            pattern = item["regex"].encode("utf-8")
        else:
            pattern = re.escape(item["value"].encode("utf-8"))
            if item.get("word"):
                pattern = rb"(?<![A-Za-z0-9])" + pattern + rb"(?![A-Za-z0-9])"
        rules.append((item["rule"], re.compile(pattern, flags), bool(item.get("secret"))))
        if item.get("scope") == "tree":
            TREE_RULES.add(item["rule"])
    return rules


def scan_bytes(data: bytes, rules) -> list[tuple[str, str, bool]]:
    found = []
    for rule, pattern, secret in rules:
        for m in pattern.finditer(data):
            text = m.group(0)
            if rule == "email" and (EMAIL_ALLOW.search(text) or text.lower() in ALLOWED_EMAILS):
                continue
            if text in ALLOWED_VALUES:
                continue
            found.append((rule, text.decode("utf-8", "replace"), secret))
    return found


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("repo", type=Path)
    ap.add_argument("--private", type=Path, required=True)
    ap.add_argument("--report", type=Path)
    ap.add_argument("--json", type=Path)
    ap.add_argument("--ref", action="append", help="scan only these refs (repeatable), e.g. refs/heads/main; default every ref")
    args = ap.parse_args()

    rules = [(name, pat, False) for name, pat in GENERIC] + load_private(args.private)
    repo = args.repo
    selection = args.ref or ["--all"]

    # Every blob reachable from every ref, with every path it had.
    blob_paths: dict[str, set[str]] = defaultdict(set)
    all_paths: set[str] = set()
    for line in git(repo, "rev-list", "--objects", *selection).decode("utf-8", "replace").splitlines():
        sha, _, path = line.partition(" ")
        if path:
            all_paths.add(path)
            blob_paths[sha].add(path)
    # rev-list names each blob once; every path any commit ever touched comes from the log.
    all_paths.update(p for p in git(repo, "-c", "core.quotepath=false", "log", *selection, "--format=", "--name-only").decode("utf-8", "replace").splitlines() if p)
    shas = list(blob_paths)
    kinds = git(repo, "cat-file", "--batch-check=%(objectname) %(objecttype)", input_bytes="\n".join(shas).encode()).decode().split("\n")
    blobs = [l.split()[0] for l in kinds if l.endswith(" blob")]

    hits: dict[tuple[str, str], dict] = {}
    head_blobs = {line.split()[2] for line in git(repo, "ls-tree", "-r", (args.ref or ["HEAD"])[0]).decode("utf-8", "replace").splitlines()
                  if line.split()[1] == "blob"}

    def record(rule: str, where: str, value: str, secret: bool) -> None:
        key = (rule, where)
        entry = hits.setdefault(key, {"rule": rule, "where": where, "count": 0, "values": set(), "secret": secret})
        entry["count"] += 1
        if not secret:
            entry["values"].add(value[:120])

    # Read blobs in one batch process.
    proc = subprocess.Popen(["git", "-C", str(repo), "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    assert proc.stdin and proc.stdout
    total_bytes = 0
    for sha in blobs:
        proc.stdin.write(sha.encode() + b"\n")
        proc.stdin.flush()
        header = proc.stdout.readline().split()
        size = int(header[2])
        data = proc.stdout.read(size)
        proc.stdout.read(1)
        total_bytes += size
        for rule, value, secret in scan_bytes(data, rules):
            if rule in TREE_RULES and sha not in head_blobs:
                continue
            for path in sorted(blob_paths[sha]):
                record(rule, path, value, secret)
    proc.stdin.close()
    proc.wait()

    # Commit metadata.
    commits = git(repo, "rev-list", *selection).decode().split()
    idents = set()
    for sha in commits:
        raw = git(repo, "cat-file", "commit", sha)
        head, _, message = raw.partition(b"\n\n")
        for line in head.split(b"\n"):
            if line.startswith((b"author ", b"committer ", b"tagger ")):
                ident = line.split(b" ", 1)[1].rsplit(b" ", 2)[0]
                idents.add(ident.decode("utf-8", "replace"))
        for rule, value, secret in scan_bytes(message, rules):
            record(rule, f"commit message {sha[:10]}", value, secret)
    for ident in idents:
        for rule, value, secret in scan_bytes(ident.encode(), rules):
            record(rule, f"commit identity «{ident if not secret else '…'}»", value, secret)

    # Ref names.
    refs = args.ref or git(repo, "for-each-ref", "--format=%(refname)").decode().split()
    for ref in refs:
        for rule, value, secret in scan_bytes(ref.encode(), rules):
            record(rule, f"ref {ref}", value, secret)
        # Annotated tags carry a message and a tagger of their own.
        if git(repo, "cat-file", "-t", ref).strip() == b"tag":
            for rule, value, secret in scan_bytes(git(repo, "cat-file", "tag", ref), rules):
                record(rule, f"tag object {ref}", value, secret)

    # Every path every file ever had, as a name (a user name in a file name).
    personal = [r for r in rules if r[0] not in TREE_RULES]
    for path in sorted(all_paths):
        for rule, value, secret in scan_bytes(path.encode("utf-8"), personal):
            record(rule, f"path name {path}", value, secret)

    forbidden = sorted(p for p in all_paths if FORBIDDEN_PATHS.search(p))

    result = {
        "repo": repo.resolve().name,
        "refs": refs,
        "commits": len(commits),
        "blobs": len(blobs),
        "bytes": total_bytes,
        "paths_in_history": len(all_paths),
        "identities": sorted(i for i in idents),
        "forbidden_paths": forbidden,
        "findings": [
            {"rule": e["rule"], "where": e["where"], "count": e["count"],
             "values": [] if e["secret"] else sorted(e["values"])}
            for e in sorted(hits.values(), key=lambda e: (e["rule"], e["where"]))
        ],
    }

    if args.json:
        args.json.write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding="utf-8")
    lines = [
        f"# History scan · {repo.resolve().name}",
        "",
        f"- Refs: {len(refs)} ({', '.join(refs)})",
        f"- Commits: {len(commits)}; blobs (every version of every file): {len(blobs)}, {total_bytes:,} bytes; paths ever: {len(all_paths)}",
        f"- Commit identities: {', '.join(result['identities'])}",
        f"- Forbidden paths in history: {len(forbidden)}",
        f"- Findings: {sum(e['count'] for e in result['findings'])} matches in {len(result['findings'])} rule/place pairs",
        "",
    ]
    by_rule: dict[str, list] = defaultdict(list)
    for f in result["findings"]:
        by_rule[f["rule"]].append(f)
    for rule in sorted(by_rule):
        items = by_rule[rule]
        lines.append(f"## {rule} · {sum(i['count'] for i in items)} matches in {len(items)} places")
        lines.append("")
        for i in items:
            vals = "; ".join(i["values"][:4]) if i["values"] else "(value withheld)"
            lines.append(f"- `{i['where']}` ×{i['count']}: {vals}")
        lines.append("")
    if forbidden:
        lines.append("## Forbidden paths")
        lines.append("")
        lines += [f"- `{p}`" for p in forbidden]
        lines.append("")
    text = "\n".join(lines)
    if args.report:
        args.report.write_text(text, encoding="utf-8")
    else:
        sys.stdout.write(text)
    return 1 if (result["findings"] or forbidden) else 0


if __name__ == "__main__":
    sys.exit(main())
