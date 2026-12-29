#!/bin/sh
# S11.3's checks of the Linux package (D143, D184-D187), run on a Linux PC as the normal user, never as root:
#   sh Test-LinuxPackage.sh <crossvoice-clipper-…-linux-x64.tar.gz> <work folder under ~/clipper-bench>
# Every check runs with HOME pointed at a folder inside the work folder, so the real menu, desktop, data and library are never
# touched. Results go to <work>/results.txt; the exit code is the number of failed checks. Nothing outside the work folder is
# removed, and the work folder itself is only ever created, never deleted.
set -u
archive=$(cd "$(dirname "$1")" && pwd -P)/$(basename "$1")
work=$2
case "$work" in "$HOME"/clipper-bench/?*) ;; *) echo "the work folder must be inside ~/clipper-bench: $work" >&2; exit 100 ;; esac
[ ! -e "$work" ] || { echo "the work folder already exists: $work" >&2; exit 100; }
mkdir -p "$work"
work=$(cd "$work" && pwd -P)
results="$work/results.txt"
failed=0
pass() { echo "PASS $1" | tee -a "$results"; }
fail() { echo "FAIL $1" | tee -a "$results"; failed=$((failed + 1)); }
check() { name=$1; shift; if "$@"; then pass "$name"; else fail "$name"; fi; }

# run <home> <data or ""> <lang> <command…>: a script as a user with that home and language (no terminal, so --yes is implied).
run() {
    h=$1; d=$2; l=$3; shift 3
    if [ -n "$d" ]; then
        env -i PATH="$PATH" HOME="$h" LANG="$l" CROSSVOICE_CLIPPER_DATA="$d" CROSSVOICE_CLIPPER_NO_BROWSER=1 "$@" < /dev/null
    else
        env -i PATH="$PATH" HOME="$h" LANG="$l" CROSSVOICE_CLIPPER_NO_BROWSER=1 "$@" < /dev/null
    fi
}

echo "archive: $archive" > "$results"
sha256sum "$archive" >> "$results"

# 1. The archive: one top folder, execute bits, owner root, no user names.
mkdir -p "$work/unpacked"
tar -xzf "$archive" -C "$work/unpacked"
pkg=$(find "$work/unpacked" -mindepth 1 -maxdepth 1 -type d | head -n 1)
check "archive: one top folder named after the package" [ "$(find "$work/unpacked" -mindepth 1 -maxdepth 1 | wc -l)" = 1 ]
check "archive: the Host is executable" [ -x "$pkg/host/CrossVoiceClipper.Host" ]
check "archive: install.sh and uninstall.sh are executable" [ -x "$pkg/install.sh" -a -x "$pkg/uninstall.sh" ]
check "archive: a shared library is not executable" [ ! -x "$pkg/host/libe_sqlite3.so" ]
check "archive: every entry belongs to root, with no user names" python3 -c "import sys, tarfile; sys.exit(0 if all(m.uid == 0 and m.gid == 0 and not m.uname and not m.gname for m in tarfile.open(sys.argv[1])) else 1)" "$archive"
check "archive: licenses, notices, icon, README and VERSION" [ -f "$pkg/LICENSE" -a -f "$pkg/NOTICE" -a -f "$pkg/THIRD-PARTY-NOTICES.txt" -a -f "$pkg/crossvoice-clipper.png" -a -f "$pkg/README.txt" -a -f "$pkg/VERSION" ]
version=$(cat "$pkg/VERSION")
check "archive: the unpacked Host runs where it is (--saved-language)" sh -c "\"$pkg/host/CrossVoiceClipper.Host\" --saved-language --data \"$work/no-data\" > /dev/null"

# 2. A first install in Spanish (LANG), with a desktop folder: the program, the menu entry, the icon, the shortcut.
h="$work/home-a"
mkdir -p "$h/Desktop"
out=$(run "$h" "" es_ES.UTF-8 sh "$pkg/install.sh" 2>&1); echo "$out" > "$work/install-a.txt"
dest="$h/.local/opt/crossvoice-clipper"
entry="$h/.local/share/applications/crossvoice-clipper.desktop"
check "install: the program in ~/.local/opt/crossvoice-clipper (D184)" [ -x "$dest/host/CrossVoiceClipper.Host" -a -f "$dest/INSTALLED" ]
check "install: Spanish from the system's language with no saved one (D185)" sh -c "echo \"\$1\" | grep -q 'Se instalará CrossVoice Clipper $version'" - "$out"
check "install: the menu entry runs the installed Host with --web --open" grep -qx "Exec=\"$dest/host/CrossVoiceClipper.Host\" --web --open" "$entry"
check "install: the menu entry's names, icon and categories" sh -c "grep -qx 'Name=CrossVoice Clipper' \"\$1\" && grep -qx 'Comment\\[es\\]=Clips de voz por personaje a partir de audio y vídeo' \"\$1\" && grep -qx 'Icon=crossvoice-clipper' \"\$1\" && grep -qx 'Categories=AudioVideo;Audio;' \"\$1\" && grep -qx 'Terminal=false' \"\$1\"" - "$entry"
check "install: the icon in hicolor 256x256" cmp -s "$pkg/crossvoice-clipper.png" "$h/.local/share/icons/hicolor/256x256/apps/crossvoice-clipper.png"
check "install: the desktop shortcut by default (D186), executable" [ -x "$h/Desktop/crossvoice-clipper.desktop" ]
if command -v desktop-file-validate > /dev/null 2>&1; then
    check "install: the menu entry is a valid desktop file" desktop-file-validate "$entry"
fi
check "install: the data folder is not created" [ ! -e "$h/.local/share/CrossVoiceClipper" ]

# 3. An update from a newer package, in English (LANG=C), over data and a library: nothing of them changes.
mkdir -p "$h/.local/share/CrossVoiceClipper/models/x" "$h/Documents/CrossVoice Clipper/Lib"
echo data > "$h/.local/share/CrossVoiceClipper/models/x/file"
echo clip > "$h/Documents/CrossVoice Clipper/Lib/clip.wav"
python3 -c "import sqlite3,sys; c=sqlite3.connect(sys.argv[1]); c.execute('CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL)'); c.commit()" "$h/.local/share/CrossVoiceClipper/clipper.db"
before=$(cd "$h" && find .local/share/CrossVoiceClipper Documents -type f -exec sha256sum {} + | sort)
cp -Rp "$pkg" "$work/newer"
echo 9.9.9 > "$work/newer/VERSION"
out=$(run "$h" "" C sh "$work/newer/install.sh" 2>&1); echo "$out" > "$work/install-b.txt"
check "update: says it updates $version to 9.9.9, in English" sh -c "echo \"\$1\" | grep -q 'CrossVoice Clipper $version will be updated to 9.9.9'" - "$out"
check "update: the new version is installed" grep -qx 9.9.9 "$dest/VERSION"
check "update: says the data and the library were not touched" sh -c "echo \"\$1\" | grep -q 'Your data and your library were not touched'" - "$out"
check "update: the data and the library are unchanged" [ "$before" = "$(cd "$h" && find .local/share/CrossVoiceClipper Documents -type f -exec sha256sum {} + | sort)" ]
check "update: no staging or old folder left" [ -z "$(find "$h/.local/opt" -mindepth 1 -maxdepth 1 -name 'crossvoice-clipper.*')" ]
check "update: the existing desktop shortcut is kept" [ -f "$h/Desktop/crossvoice-clipper.desktop" ]

# 4. The saved language wins over the system's (D185).
python3 -c "import sqlite3,sys; c=sqlite3.connect(sys.argv[1]); c.execute(\"INSERT OR REPLACE INTO settings VALUES ('language','es')\"); c.commit()" "$h/.local/share/CrossVoiceClipper/clipper.db"
out=$(run "$h" "" C sh "$pkg/install.sh" 2>&1); echo "$out" > "$work/install-c.txt"
check "language: the saved Spanish wins over LANG=C" sh -c "echo \"\$1\" | grep -q 'Se actualizará CrossVoice Clipper 9.9.9 a $version'" - "$out"

# 5. An update while the installed Clipper runs: it is closed first.
d2="$work/data-running"
run "$h" "$d2" C "$dest/host/CrossVoiceClipper.Host" --web --stay > "$work/host-running.txt" 2>&1 &
waited=0
while [ ! -f "$d2/host.json" ] && [ "$waited" -lt 60 ]; do sleep 0.5; waited=$((waited + 1)); done
hostpid=$(tr -d ' \r\n' < "$d2/host.json" 2>/dev/null | sed -n 's/.*"processId":\([0-9][0-9]*\).*/\1/p')
check "running: the installed Host started and wrote its note" [ -n "$hostpid" ]
check "running: the note names a live process" sh -c "[ -n \"$hostpid\" ] && kill -0 \"$hostpid\""
out=$(run "$h" "$d2" C sh "$work/newer/install.sh" 2>&1); echo "$out" > "$work/install-d.txt"
check "running: the update says Clipper is open and closes it" sh -c "echo \"\$1\" | grep -q 'Closing CrossVoice Clipper… done.'" - "$out"
check "running: the Host has ended" sh -c "[ -n \"$hostpid\" ] && ! kill -0 \"$hostpid\" 2>/dev/null"
check "running: the update finished" grep -qx 9.9.9 "$dest/VERSION"
check "running: the Host freed its note" [ ! -f "$d2/host.json" ]

# 6. A folder that is not empty and not Clipper is refused and left as it was.
mkdir -p "$work/other/crossvoice-clipper"; echo keep > "$work/other/crossvoice-clipper/file"
run "$h" "" C sh "$pkg/install.sh" "$work/other" > "$work/install-e.txt" 2>&1
code=$?
check "refused: a crossvoice-clipper folder that is not Clipper (exit 1)" [ "$code" = 1 ]
check "refused: its file is untouched" grep -qx keep "$work/other/crossvoice-clipper/file"
check "refused: the package's own uninstall.sh does not remove the unpacked package" sh -c "env -i PATH=\"$PATH\" HOME=\"$h\" LANG=C sh \"$pkg/uninstall.sh\" < /dev/null > /dev/null 2>&1; [ \$? = 1 ] && [ -x \"$pkg/host/CrossVoiceClipper.Host\" ]"

# 7. Uninstall keeping the data (the default): program, entry, icon and shortcut go; data and library stay.
out=$(run "$h" "" C sh "$dest/uninstall.sh" 2>&1); echo "$out" > "$work/uninstall-a.txt"
check "uninstall: the program is gone" [ ! -e "$dest" ]
check "uninstall: the menu entry, the icon and the shortcut are gone" [ ! -e "$entry" -a ! -e "$h/.local/share/icons/hicolor/256x256/apps/crossvoice-clipper.png" -a ! -e "$h/Desktop/crossvoice-clipper.desktop" ]
check "uninstall: in the saved language, the data kept by default" sh -c "echo \"\$1\" | grep -q 'Tus datos siguen en'" - "$out"
check "uninstall: the data and the library are unchanged" sh -c "[ -f \"$h/.local/share/CrossVoiceClipper/models/x/file\" ] && [ -f \"$h/Documents/CrossVoice Clipper/Lib/clip.wav\" ]"

# 8. Uninstall with --remove-data: only what Clipper creates; a library inside the data folder survives, and the folder stays.
run "$h" "" C sh "$pkg/install.sh" --no-desktop > "$work/install-f.txt" 2>&1
mkdir -p "$h/.local/share/CrossVoiceClipper/work" "$h/.local/share/CrossVoiceClipper/diagnostics" "$h/.local/share/CrossVoiceClipper/My library"
echo clip > "$h/.local/share/CrossVoiceClipper/My library/clip.wav"
touch "$h/.local/share/CrossVoiceClipper/host.lock"
check "no desktop: --no-desktop writes no shortcut" [ ! -e "$h/Desktop/crossvoice-clipper.desktop" ]
out=$(run "$h" "" C sh "$dest/uninstall.sh" --remove-data 2>&1); echo "$out" > "$work/uninstall-b.txt"
check "remove data: models, work, diagnostics, clipper.db and host.lock are gone" sh -c "cd \"$h/.local/share/CrossVoiceClipper\" && [ ! -e models -a ! -e work -a ! -e diagnostics -a ! -e clipper.db -a ! -e host.lock ]"
check "remove data: a library inside the data folder survives" [ -f "$h/.local/share/CrossVoiceClipper/My library/clip.wav" ]
check "remove data: the library elsewhere survives" [ -f "$h/Documents/CrossVoice Clipper/Lib/clip.wav" ]

# 9. --remove-data on a data folder that is only Clipper's removes the folder; one without clipper.db is left alone.
h2="$work/home-b"
mkdir -p "$h2/.local/share/CrossVoiceClipper/models"
python3 -c "import sqlite3,sys; sqlite3.connect(sys.argv[1]).execute('CREATE TABLE settings (key TEXT PRIMARY KEY, value TEXT NOT NULL)')" "$h2/.local/share/CrossVoiceClipper/clipper.db"
run "$h2" "" C sh "$pkg/install.sh" > "$work/install-g.txt" 2>&1
run "$h2" "" C sh "$h2/.local/opt/crossvoice-clipper/uninstall.sh" --remove-data > "$work/uninstall-c.txt" 2>&1
check "remove data: a data folder with only Clipper's files is removed" [ ! -e "$h2/.local/share/CrossVoiceClipper" ]
h3="$work/home-c"
mkdir -p "$h3/.local/share/CrossVoiceClipper/models"; echo keep > "$h3/.local/share/CrossVoiceClipper/models/file"
run "$h3" "" C sh "$pkg/install.sh" > "$work/install-h.txt" 2>&1
run "$h3" "" C sh "$h3/.local/opt/crossvoice-clipper/uninstall.sh" --remove-data > "$work/uninstall-d.txt" 2>&1
check "remove data: a folder without clipper.db is left alone" grep -qx keep "$h3/.local/share/CrossVoiceClipper/models/file"
check "remove data: that uninstall still removed the program" [ ! -e "$h3/.local/opt/crossvoice-clipper" ]

# 10. Another folder given on the command line, with spaces: the program goes into its own «crossvoice-clipper» inside it.
h4="$work/home-d"
mkdir -p "$h4/Mis programas"
echo mine > "$h4/Mis programas/otro-programa"
run "$h4" "" C sh "$pkg/install.sh" --no-desktop "$h4/Mis programas" > "$work/install-i.txt" 2>&1
check "folder: installed in <folder>/crossvoice-clipper" [ -x "$h4/Mis programas/crossvoice-clipper/host/CrossVoiceClipper.Host" ]
check "folder: Exec quotes the path with spaces" grep -qx "Exec=\"$h4/Mis programas/crossvoice-clipper/host/CrossVoiceClipper.Host\" --web --open" "$h4/.local/share/applications/crossvoice-clipper.desktop"
run "$h4" "" C sh "$pkg/install.sh" --no-desktop "$h4/Mis programas" > "$work/install-j.txt" 2>&1
check "folder: an update there keeps the folder's other files" grep -qx mine "$h4/Mis programas/otro-programa"
run "$h4" "" C sh "$h4/Mis programas/crossvoice-clipper/uninstall.sh" > "$work/uninstall-e.txt" 2>&1
check "folder: uninstalled from there, the folder's other files kept" sh -c "[ ! -e \"$h4/Mis programas/crossvoice-clipper\" ] && grep -qx mine \"$h4/Mis programas/otro-programa\""

# 11. A file that is not Clipper's inside the install folder: update and uninstall refuse and change nothing.
h5="$work/home-e"
mkdir -p "$h5"
run "$h5" "" C sh "$pkg/install.sh" --no-desktop > "$work/install-k.txt" 2>&1
echo mine > "$h5/.local/opt/crossvoice-clipper/notes.txt"
run "$h5" "" C sh "$work/newer/install.sh" > "$work/install-l.txt" 2>&1
code=$?
check "foreign: the update refuses (exit 1) and keeps the version" sh -c "[ $code = 1 ] && grep -qx \"$version\" \"$h5/.local/opt/crossvoice-clipper/VERSION\""
run "$h5" "" C sh "$h5/.local/opt/crossvoice-clipper/uninstall.sh" > "$work/uninstall-f.txt" 2>&1
code=$?
check "foreign: the uninstall refuses (exit 1), the file and the program kept" sh -c "[ $code = 1 ] && grep -qx mine \"$h5/.local/opt/crossvoice-clipper/notes.txt\" && [ -x \"$h5/.local/opt/crossvoice-clipper/host/CrossVoiceClipper.Host\" ]"
rm -f -- "$h5/.local/opt/crossvoice-clipper/notes.txt"

# 12. 0.22.0's first build wrote only the version into INSTALLED, and had no texts of other languages: such a copy still updates.
rm -f -- "$h5/.local/opt/crossvoice-clipper/messages.txt"
echo "$version" > "$h5/.local/opt/crossvoice-clipper/INSTALLED"
run "$h5" "" C sh "$work/newer/install.sh" > "$work/install-m.txt" 2>&1
check "legacy: a copy with the version alone in INSTALLED updates" grep -qx 9.9.9 "$h5/.local/opt/crossvoice-clipper/VERSION"

# 13. A folder reached through a symbolic link: a Host started from the real path is still found and closed by an update.
h6="$work/home-f"
mkdir -p "$h6/real"
ln -s "$h6/real" "$h6/link"
run "$h6" "" C sh "$pkg/install.sh" --no-desktop "$h6/link" > "$work/install-n.txt" 2>&1
d3="$work/data-link"
run "$h6" "$d3" C "$h6/real/crossvoice-clipper/host/CrossVoiceClipper.Host" --web --stay > "$work/host-link.txt" 2>&1 &
waited=0
while [ ! -f "$d3/host.json" ] && [ "$waited" -lt 60 ]; do sleep 0.5; waited=$((waited + 1)); done
linkpid=$(tr -d ' \r\n' < "$d3/host.json" 2>/dev/null | sed -n 's/.*"processId":\([0-9][0-9]*\).*/\1/p')
run "$h6" "$d3" C sh "$work/newer/install.sh" --no-desktop "$h6/link" > "$work/install-o.txt" 2>&1
check "symlink: the Host from the real path was closed and the update finished" sh -c "[ -n \"$linkpid\" ] && ! kill -0 \"$linkpid\" 2>/dev/null && grep -qx 9.9.9 \"$h6/real/crossvoice-clipper/VERSION\""

# 14. --remove-data while a Clipper from another folder holds the data: refused, nothing changed.
h7="$work/home-g"
mkdir -p "$h7"
run "$h7" "" C sh "$pkg/install.sh" --no-desktop > "$work/install-p.txt" 2>&1
d4="$h7/.local/share/CrossVoiceClipper"
run "$h7" "" C "$pkg/host/CrossVoiceClipper.Host" --web --stay > "$work/host-other.txt" 2>&1 &
waited=0
while [ ! -f "$d4/host.json" ] && [ "$waited" -lt 60 ]; do sleep 0.5; waited=$((waited + 1)); done
otherpid=$(tr -d ' \r\n' < "$d4/host.json" 2>/dev/null | sed -n 's/.*"processId":\([0-9][0-9]*\).*/\1/p')
run "$h7" "" C sh "$h7/.local/opt/crossvoice-clipper/uninstall.sh" --remove-data > "$work/uninstall-g.txt" 2>&1
code=$?
check "data in use: --remove-data refused (exit 1), program and data kept" sh -c "[ $code = 1 ] && [ -f \"$d4/clipper.db\" ] && [ -x \"$h7/.local/opt/crossvoice-clipper/host/CrossVoiceClipper.Host\" ]"
check "data in use: the other Clipper is still running" sh -c "[ -n \"$otherpid\" ] && kill -0 \"$otherpid\""
[ -z "$otherpid" ] || { kill -TERM "$otherpid"; sleep 2; }

# 15. The questions in a terminal (a pseudo-terminal from «script»): «n» to the desktop shortcut, «n» to closing a running Clipper,
# then «s» to deleting the data.
h8="$work/home-h"
mkdir -p "$h8/Desktop"
(sleep 2; printf 'n\n') | env -i PATH="$PATH" HOME="$h8" LANG=es_ES.UTF-8 TERM=xterm script -qec "sh '$pkg/install.sh'" /dev/null > "$work/tty-install.txt" 2>&1
check "tty: the desktop question is asked and «n» writes no shortcut" sh -c "grep -q '¿Poner también un acceso en el escritorio? \[S/n\]' \"$work/tty-install.txt\" && [ ! -e \"$h8/Desktop/crossvoice-clipper.desktop\" ]"
d5="$h8/.local/share/CrossVoiceClipper"
env -i PATH="$PATH" HOME="$h8" LANG=C CROSSVOICE_CLIPPER_NO_BROWSER=1 "$h8/.local/opt/crossvoice-clipper/host/CrossVoiceClipper.Host" --web --stay > "$work/host-tty.txt" 2>&1 < /dev/null &
waited=0
while [ ! -f "$d5/host.json" ] && [ "$waited" -lt 60 ]; do sleep 0.5; waited=$((waited + 1)); done
ttypid=$(tr -d ' \r\n' < "$d5/host.json" 2>/dev/null | sed -n 's/.*"processId":\([0-9][0-9]*\).*/\1/p')
(sleep 2; printf 'n\n') | env -i PATH="$PATH" HOME="$h8" LANG=C TERM=xterm script -qec "sh '$work/newer/install.sh' --no-desktop" /dev/null > "$work/tty-update-no.txt" 2>&1
check "tty: «n» to closing Clipper changes nothing" sh -c "grep -q 'Nothing was changed' \"$work/tty-update-no.txt\" && [ -n \"$ttypid\" ] && kill -0 \"$ttypid\" && grep -qx \"$version\" \"$h8/.local/opt/crossvoice-clipper/VERSION\""
(sleep 2; printf 'y\n'; sleep 1; printf '\n') | env -i PATH="$PATH" HOME="$h8" LANG=C TERM=xterm script -qec "sh '$h8/.local/opt/crossvoice-clipper/uninstall.sh'" /dev/null > "$work/tty-uninstall.txt" 2>&1
check "tty: the data question, then «y» and Enter (close Clipper) remove program and data" sh -c "grep -q '\[y/N\]' \"$work/tty-uninstall.txt\" && [ ! -e \"$h8/.local/opt/crossvoice-clipper\" ] && [ ! -e \"$d5/clipper.db\" ] && ! kill -0 \"$ttypid\" 2>/dev/null"

echo "failed: $failed" | tee -a "$results"
exit "$failed"
