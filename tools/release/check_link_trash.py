"""S11.3's live check of a link download and the Trash with an installed Linux package (D143), run on the Linux PC:

    python3 -I check_link_trash.py <installed Host> <data folder> <library folder> [<link>]

The data folder must already hold an installed engine (for example its models/ hard-linked from a real data folder); the library
folder is created. It starts the installed Host on loopback (no browser), completes the first start with that library, creates a
project «S11.3 enlace», opens it, adds the link and waits until yt-dlp (with Deno) and FFmpeg have made its 48 kHz FLAC copy. Then
it closes the project and deletes it without «permanent», so its folder goes to the freedesktop.org Trash, and reads the Trash
entry. It prints one JSON object with what it saw and exits 0 only when every step passed. It never touches another data folder.
"""
import http.cookiejar
import json
import os
import signal
import subprocess
import sys
import time
import urllib.request

host_exe, data, library = sys.argv[1], os.path.abspath(sys.argv[2]), os.path.abspath(sys.argv[3])
link = sys.argv[4] if len(sys.argv) > 4 else "https://www.youtube.com/watch?v=jNQXAC9IVRw"
report = {"link": link, "steps": {}}
ok = True


def step(name, passed, detail=None):
    global ok
    report["steps"][name] = {"passed": bool(passed), "detail": detail}
    ok = ok and bool(passed)


env = dict(os.environ, CROSSVOICE_CLIPPER_NO_BROWSER="1")
errors = open(os.path.join(data, "check-host-errors.txt"), "w")
host = subprocess.Popen([host_exe, "--web", "--stay", "--data", data], stdout=subprocess.PIPE, stderr=errors, text=True, env=env)
try:
    first = json.loads(host.stdout.readline())
    web, launch = first["web"], first["launch"]
    jar = http.cookiejar.CookieJar()
    opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
    opener.open(launch).read()

    def call(method, path, body=None):
        data_bytes = None if body is None else json.dumps(body).encode()
        request = urllib.request.Request(web + "api/" + path, data=data_bytes, method=method,
                                         headers={"Content-Type": "application/json"} if body is not None else {})
        with opener.open(request, timeout=120) as response:
            text = response.read().decode()
            return json.loads(text) if text.strip() else None

    status = call("GET", "status")
    step("host started from the installed folder", True, {"version": status.get("version"), "web": web})
    call("POST", "first-start", {"language": "es", "libraryRoot": library})
    step("first start with the test library", True, None)
    project = call("POST", "projects", {"name": "S11.3 enlace", "templateId": None})
    project_id = project["id"]
    call("POST", f"projects/{project_id}/open")
    added = call("POST", f"projects/{project_id}/sources", {"kind": "Link", "paths": None, "url": link})
    step("link added", len(added["added"]) == 1, added["skipped"])
    deadline = time.time() + 900
    states = []
    item = None
    while time.time() < deadline:
        sources = call("GET", f"projects/{project_id}/sources")
        items = [i for s in sources["sources"] for i in s["items"]]
        item = items[0] if items else None
        state = item["state"] if item else None
        if not states or states[-1] != state:
            states.append(state)
        # Copied: its language comes next, and waits for the audio models when the data folder has not provisioned them.
        if state in ("Ready", "Failed", "WaitingForModels"):
            break
        time.sleep(2)
    step("the link was downloaded and copied", item is not None and item["state"] in ("Ready", "WaitingForModels") and item.get("audioPath"),
         {"states": states, "item": {k: item.get(k) for k in ("name", "state", "language", "durationMs", "errorCode") if k in item} if item else None})
    project_folder = call("GET", f"projects/{project_id}")
    flacs = []
    for current, _, files in os.walk(library):
        flacs += [os.path.join(current, f) for f in files if f.endswith(".flac")]
    probe = None
    if flacs:
        ffprobe = os.path.join(data, "models", "tools", "ffmpeg", "ffprobe")
        if os.path.exists(ffprobe):
            probe = subprocess.run([ffprobe, "-v", "error", "-show_entries", "stream=sample_rate,channels,codec_name", "-of", "json", flacs[0]],
                                   capture_output=True, text=True).stdout
    step("its lossless copy is in the project", len(flacs) == 1, {"files": [os.path.relpath(f, library) for f in flacs], "ffprobe": json.loads(probe) if probe else None})

    # The Trash: the project's folder, deleted without «permanent».
    call("POST", f"projects/{project_id}/close")
    xdg = os.environ.get("XDG_DATA_HOME", "")
    trash = os.path.join(xdg if os.path.isabs(xdg) else os.path.expanduser("~/.local/share"), "Trash")
    before = set(os.listdir(os.path.join(trash, "files"))) if os.path.isdir(os.path.join(trash, "files")) else set()
    project_dir = os.path.dirname(flacs[0]) if flacs else None
    while project_dir and os.path.dirname(project_dir) != library and project_dir != library:
        project_dir = os.path.dirname(project_dir)
    call("DELETE", f"projects/{project_id}")
    after = set(os.listdir(os.path.join(trash, "files"))) if os.path.isdir(os.path.join(trash, "files")) else set()
    new = sorted(after - before)
    info = None
    if new:
        info_path = os.path.join(trash, "info", new[0] + ".trashinfo")
        info = open(info_path, encoding="utf-8").read() if os.path.exists(info_path) else None
    step("the project went to the home Trash with its .trashinfo", len(new) == 1 and info is not None and "Path=" in info,
         {"entry": new, "trashinfo": info})
    step("the project's folder left the library", project_dir is not None and not os.path.exists(project_dir), project_dir)
except Exception as error:  # the report says where it stopped
    step("unexpected error", False, repr(error))
finally:
    host.send_signal(signal.SIGTERM)
    try:
        host.wait(30)
    except subprocess.TimeoutExpired:
        host.kill()
    errors.close()
    report["passed"] = ok
    print(json.dumps(report, ensure_ascii=False, indent=2))
sys.exit(0 if ok else 1)
