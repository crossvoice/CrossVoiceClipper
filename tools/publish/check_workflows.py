"""Checks the GitHub Actions workflows locally (S11.4), since actionlint and act are not available on the build PC.

It parses every .github/workflows/*.yml and checks:
  - the YAML parses, and each workflow has a name, an `on` trigger, top-level `permissions` and jobs with `runs-on` and steps;
  - permissions are read-only at the top; `contents: write` only on a job of a tag-triggered workflow;
  - every `uses:` is pinned to a full 40-character commit hash with its version in a comment;
  - `${{ }}` expressions use only known contexts (github, runner, steps, env, secrets, matrix, needs, inputs);
  - every repository path the steps name (a .slnx, .csproj, .ps1, package-lock.json, working directories) exists;
  - no step needs a secret other than the job's own token, and none reads the error report service or a model host.

Usage: python tools/publish/check_workflows.py [repo]   (exit code 1 on any problem)
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

import yaml

KNOWN_CONTEXTS = {"github", "runner", "steps", "env", "secrets", "matrix", "needs", "inputs", "job", "strategy", "vars"}
FORBIDDEN_TEXT = ["over9th.com", "huggingface.co", "CROSSVOICE_CLIPPER_REPORTS_ADDRESS"]


def main() -> int:
    repo = Path(sys.argv[1] if len(sys.argv) > 1 else ".").resolve()
    problems: list[str] = []
    files = sorted((repo / ".github" / "workflows").glob("*.yml"))
    if not files:
        problems.append("no workflows")
    for path in files:
        raw = path.read_text(encoding="utf-8")
        name = path.name
        try:
            doc = yaml.load(raw, Loader=yaml.BaseLoader)  # BaseLoader keeps «on» as a key, not True
        except yaml.YAMLError as error:
            problems.append(f"{name}: YAML: {error}")
            continue
        for key in ("name", "on", "permissions", "jobs"):
            if key not in doc:
                problems.append(f"{name}: no «{key}»")
        top = doc.get("permissions", {})
        if top not in ({"contents": "read"}, "read-all", {}):
            problems.append(f"{name}: top-level permissions are not read-only: {top}")
        on = doc.get("on", {})
        tag_triggered = isinstance(on, dict) and isinstance(on.get("push"), dict) and "tags" in on["push"]
        for job_id, job in doc.get("jobs", {}).items():
            where = f"{name}:{job_id}"
            if "runs-on" not in job:
                problems.append(f"{where}: no runs-on")
            if not job.get("timeout-minutes"):
                problems.append(f"{where}: no timeout-minutes")
            perms = job.get("permissions", {})
            if isinstance(perms, dict) and perms.get("contents") == "write" and not tag_triggered:
                problems.append(f"{where}: contents: write outside a tag-triggered workflow")
            steps = job.get("steps", [])
            if not steps:
                problems.append(f"{where}: no steps")
            for i, step in enumerate(steps, 1):
                label = f"{where} step {i} ({step.get('name') or step.get('uses', '')})"
                uses = step.get("uses")
                if uses and not re.fullmatch(r"[\w.-]+/[\w.-]+@[0-9a-f]{40}", uses):
                    problems.append(f"{label}: not pinned to a commit hash: {uses}")
                wd = step.get("working-directory")
                if wd and not (repo / wd).is_dir():
                    problems.append(f"{label}: working directory missing: {wd}")
                run = step.get("run", "")
                for expr in re.findall(r"\$\{\{\s*((?:github|inputs)\.[^}]*?)\s*\}\}", run):
                    if expr.strip() not in ("github.workspace",):
                        problems.append(f"{label}: «{expr.strip()}» pasted into a script; pass it through env")
                for ref in re.findall(r"[\w./\\-]+\.(?:slnx|csproj|ps1|py)\b", run):
                    candidates = [repo / ref.replace("\\", "/")] + ([repo / wd / ref] if wd else [])
                    if not any(c.exists() for c in candidates):
                        problems.append(f"{label}: names a missing file: {ref}")
                for project in re.findall(r"--project\s+(\S+)", run):
                    if not (repo / project).exists():
                        problems.append(f"{label}: --project path missing: {project}")
                with_ = step.get("with", {}) or {}
                lock = with_.get("cache-dependency-path")
                if lock and not (repo / lock).exists():
                    problems.append(f"{label}: cache-dependency-path missing: {lock}")
        for line in raw.splitlines():
            if re.search(r"uses:\s*\S+@[0-9a-f]{40}\s*$", line):
                problems.append(f"{name}: a pinned action without its version comment: {line.strip()}")
        for expr in re.findall(r"\$\{\{\s*([^}]*?)\s*\}\}", raw):
            context = re.match(r"[a-z_]+", expr)
            if not context or context.group(0) not in KNOWN_CONTEXTS:
                problems.append(f"{name}: unknown expression context: {expr}")
            if expr.startswith("secrets.") and expr != "secrets.GITHUB_TOKEN":
                problems.append(f"{name}: needs a secret: {expr}")
        for text in FORBIDDEN_TEXT:
            if text in raw:
                problems.append(f"{name}: names {text}")
        print(f"{name}: {len(doc.get('jobs', {}))} jobs, {sum(len(j.get('steps', [])) for j in doc.get('jobs', {}).values())} steps")
    for problem in problems:
        print("PROBLEM", problem)
    print(f"{len(files)} workflows, {len(problems)} problems")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
