#!/bin/sh
# CrossVoice Clipper's Linux uninstall (S11.3, D143, D185), copied into the install folder by install.sh. Run as the user:
#   sh uninstall.sh [--yes] [--remove-data | --keep-data]
# It closes a running Clipper, removes the program, the menu entry, the icon and the desktop shortcut, then removes Clipper's data
# too only when asked (no by default). The library is never touched. --yes answers every question with its default (also when
# there is no terminal to ask in), so the data is kept unless --remove-data is given. Technical Architecture §28.
set -u

here=$(cd "$(dirname "$0")" && pwd -P)
version=$(cat "$here/VERSION" 2>/dev/null || echo "?")
yes=0
data_answer=""
for arg in "$@"; do
    case "$arg" in
        --yes) yes=1 ;;
        --remove-data) data_answer=1 ;;
        --keep-data) data_answer=0 ;;
        *) echo "unknown option: $arg" >&2; exit 2 ;;
    esac
done
[ -t 0 ] || yes=1

xdg_data=${XDG_DATA_HOME:-}
case "$xdg_data" in /*) ;; *) xdg_data="$HOME/.local/share" ;; esac
data=${CROSSVOICE_CLIPPER_DATA:-}
case "$data" in "") data="$xdg_data/CrossVoiceClipper" ;; /*) ;; *) data="$(pwd -P)/$data" ;; esac
data=${data%/}
entry="$xdg_data/applications/crossvoice-clipper.desktop"
icon="$xdg_data/icons/hicolor/256x256/apps/crossvoice-clipper.png"

# I2: the system's language among those this package speaks, as Clipper resolves it: pt_BR is pt-BR and any other pt pt-PT, zh_TW, zh_HK
# and zh_MO are zh-Hant and any other zh zh-Hans, nb, nn and no are nb-NO; a language messages.txt does not have is English.
speaks() { [ "$1" = es ] || [ "$1" = en ] || { [ -f "$here/messages.txt" ] && grep -q "^$1\\.yesletters=" "$here/messages.txt"; }; }
resolve_lang() {
    l=${1%%.*}; l=${l%%@*}
    case "$l" in
        es*) l=es ;; pt_BR*) l=pt-BR ;; pt*) l=pt-PT ;; zh_TW*|zh_HK*|zh_MO*) l=zh-Hant ;; zh*) l=zh-Hans ;; nb*|nn*|no*) l=nb-NO ;; *) l=${l%%_*} ;;
    esac
    if [ -n "$l" ] && speaks "$l"; then printf '%s' "$l"; else printf en; fi
}
lang=$(resolve_lang "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}")

say() {
    key=$1; shift
    # I2: another language's line from messages.txt; one it lacks, in English.
    f=
    case "$lang" in es|en) inline=$lang ;; *) inline=en; f=$(sed -n "s/^$lang\\.uninstall\\.$key=//p" "$here/messages.txt" 2>/dev/null | head -n 1) ;; esac
    [ -n "$f" ] || case "$inline:$key" in
        es:root) f='No ejecutes este script como root ni con sudo.' ;;
        en:root) f='Do not run this script as root or with sudo.' ;;
        es:notinstalled) f='%s no es una instalación de CrossVoice Clipper. No se ha cambiado nada.' ;;
        en:notinstalled) f='%s is not a CrossVoice Clipper installation. Nothing was changed.' ;;
        es:package) f='Este es el paquete descomprimido, no la copia instalada. Ejecuta el uninstall.sh de la carpeta donde se instaló (por defecto %s).' ;;
        en:package) f='This is the unpacked package, not the installed copy. Run the uninstall.sh of the folder it was installed in (by default %s).' ;;
        es:foreign) f='%s contiene archivos que no son de CrossVoice Clipper. Sácalos de ahí y vuelve a intentarlo; no se ha cambiado nada.' ;;
        en:foreign) f='%s holds files that are not CrossVoice Clipper'"'"'s. Move them out and try again; nothing was changed.' ;;
        es:intro) f='Se desinstalará CrossVoice Clipper %s de %s.' ;;
        en:intro) f='CrossVoice Clipper %s will be uninstalled from %s.' ;;
        es:library) f='Tu biblioteca no se borra.' ;;
        en:library) f='Your library is not deleted.' ;;
        es:running) f='CrossVoice Clipper está abierto. Se cerrará para desinstalarlo; el trabajo en curso se detiene.' ;;
        en:running) f='CrossVoice Clipper is open. It will be closed to uninstall it; work in progress stops.' ;;
        es:continue) f='¿Continuar? [S/n] ' ;;
        en:continue) f='Continue? [Y/n] ' ;;
        es:unchanged) f='No se ha cambiado nada.' ;;
        en:unchanged) f='Nothing was changed.' ;;
        es:closing) f='Cerrando CrossVoice Clipper… ' ;;
        en:closing) f='Closing CrossVoice Clipper… ' ;;
        es:done) f='hecho.' ;;
        en:done) f='done.' ;;
        es:stillopen) f='CrossVoice Clipper no se ha cerrado. Ciérralo y vuelve a intentarlo.' ;;
        en:stillopen) f='CrossVoice Clipper did not close. Close it and try again.' ;;
        es:askdata) f='¿Borrar también los datos de Clipper (modelos, proyectos y ajustes, en %s)? [s/N] ' ;;
        en:askdata) f='Also delete Clipper'"'"'s data (models, projects and settings, in %s)? [y/N] ' ;;
        es:datainuse) f='Otro CrossVoice Clipper está usando %s, así que sus datos no se pueden borrar. Ciérralo y vuelve a intentarlo; no se ha cambiado nada.' ;;
        en:datainuse) f='Another CrossVoice Clipper is using %s, so its data cannot be deleted. Close it and try again; nothing was changed.' ;;
        es:removed) f='CrossVoice Clipper se ha desinstalado.' ;;
        en:removed) f='CrossVoice Clipper was uninstalled.' ;;
        es:kept) f='CrossVoice Clipper se ha desinstalado. Tus datos siguen en %s.' ;;
        en:kept) f='CrossVoice Clipper was uninstalled. Your data is still in %s.' ;;
        es:dataremoved) f='CrossVoice Clipper y sus datos se han borrado. Tu biblioteca sigue donde estaba.' ;;
        en:dataremoved) f='CrossVoice Clipper and its data were deleted. Your library is still where it was.' ;;
        es:datafailed) f='No se han podido borrar todos los datos de %s.' ;;
        en:datafailed) f='Not all of the data in %s could be deleted.' ;;
        es:programfailed) f='No se ha podido borrar %s del todo.' ;;
        en:programfailed) f='%s could not be deleted completely.' ;;
        *) f=$key ;;
    esac
    # shellcheck disable=SC2059
    printf "$f" "$@"
}
line() { say "$@"; printf '\n'; }
# The letters that answer yes: «s» in Spanish, the language's own from messages.txt, «y» always.
yes_letters() {
    case "$lang" in
        es) printf SsYy ;; en) printf Yy ;;
        *) y=$(sed -n "s/^$lang\\.yesletters=//p" "$here/messages.txt" 2>/dev/null | head -n 1); printf '%s' "${y:-Yy}" ;;
    esac
}

ask() {
    if [ "$yes" = 1 ]; then return $((1 - $2)); fi
    say "$1" "$3"
    read -r answer || answer=""
    case "$answer" in
        "") return $((1 - $2)) ;;
        [$(yes_letters)]*) return 0 ;;
        *) return 1 ;;
    esac
}

# The installed copy and its own entries (install.sh lists them in INSTALLED after the version; 0.22.0's first build did not).
listed() {
    if [ "$(wc -l < "$here/INSTALLED")" -gt 1 ]; then tail -n +2 "$here/INSTALLED"
    else printf '%s\n' host install.sh uninstall.sh README.txt VERSION LICENSE NOTICE THIRD-PARTY-NOTICES.txt crossvoice-clipper.png INSTALLED
    fi
}
only_clipper() {
    for path in "$here"/* "$here"/.[!.]* "$here"/..?*; do
        [ -e "$path" ] || [ -L "$path" ] || continue
        listed | grep -qxF "$(basename "$path")" || return 1
    done
    return 0
}

if [ "$(id -u)" = 0 ]; then line root; exit 1; fi
# The language (D185): Clipper's saved one, read by the installed Host before anything is removed.
if [ -x "$here/host/CrossVoiceClipper.Host" ]; then
    saved=$("$here/host/CrossVoiceClipper.Host" --saved-language --data "$data" 2>/dev/null | head -n 1)
    if [ -n "$saved" ] && speaks "$saved"; then lang=$saved; fi
fi
if ! { [ -f "$here/VERSION" ] && [ -f "$here/host/CrossVoiceClipper.Host" ]; }; then line notinstalled "$here"; exit 1; fi
case "$here" in /|"$HOME") line notinstalled "$here"; exit 1 ;; esac
if [ ! -f "$here/INSTALLED" ]; then line package "$HOME/.local/opt/crossvoice-clipper"; exit 1; fi
if ! only_clipper; then line foreign "$here"; exit 1; fi

line intro "$version" "$here"
line library
echo

# The data question first: nothing is closed or removed before every answer is in.
remove_data=0
if [ -f "$data/clipper.db" ]; then
    if [ -n "$data_answer" ]; then remove_data=$data_answer
    elif ask askdata 0 "$data"; then remove_data=1
    fi
fi

# A running Clipper: every process of this user whose program is inside this folder.
running_pids() {
    for proc in /proc/[0-9]*; do
        exe=$(readlink "$proc/exe" 2>/dev/null) || continue
        case "$exe" in "$here"/*) printf '%s ' "${proc#/proc/}" ;; esac
    done
}
# The Host holding the data folder, from wherever it runs (a bench build, an unpacked package).
data_pid() {
    note="$data/host.json"
    [ -f "$note" ] || return 1
    pid=$(tr -d ' \r\n' < "$note" | sed -n 's/.*"processId":\([0-9][0-9]*\).*/\1/p')
    [ -n "$pid" ] && kill -0 "$pid" 2>/dev/null && readlink "/proc/$pid/exe" >/dev/null 2>&1 || return 1
    exe=$(readlink "/proc/$pid/exe")
    case "$exe" in "$here"/*) return 1 ;; esac
    return 0
}
if [ "$remove_data" = 1 ] && data_pid; then line datainuse "$data"; exit 1; fi
pids=$(running_pids)
if [ -n "$pids" ]; then
    line running
    if ! ask continue 1 ""; then line unchanged; exit 1; fi
    say closing
    # shellcheck disable=SC2086
    kill -TERM $pids 2>/dev/null
    waited=0
    while [ -n "$(running_pids)" ] && [ "$waited" -lt 40 ]; do sleep 0.5; waited=$((waited + 1)); done
    if [ -n "$(running_pids)" ]; then echo; line stillopen; exit 1; fi
    line done
fi

# The menu entry, the icon and the desktop shortcut: only files install.sh wrote.
ours() { [ -f "$1" ] && grep -q '^X-CrossVoice-Clipper=true' "$1"; }
ours "$entry" && rm -f -- "$entry"
rm -f -- "$icon"
desk=""
if command -v xdg-user-dir >/dev/null 2>&1; then desk=$(xdg-user-dir DESKTOP 2>/dev/null); fi
[ -n "$desk" ] || desk="$HOME/Desktop"
ours "$desk/crossvoice-clipper.desktop" && rm -f -- "$desk/crossvoice-clipper.desktop"
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$xdg_data/applications" >/dev/null 2>&1
command -v kbuildsycoca6 >/dev/null 2>&1 && kbuildsycoca6 >/dev/null 2>&1

# The program (this script included: the shell keeps reading it from its open file). It holds only its own entries (checked above).
status=0
rm -rf -- "$here" || { line programfailed "$here"; status=1; }

# The data, as the Windows uninstaller does (§27): only what Clipper creates, never a library placed inside, never a folder without
# clipper.db, never «/» or the home folder.
if [ "$remove_data" = 1 ]; then
    case "$data" in
        ""|/|"$HOME") line datafailed "$data"; exit 1 ;;
    esac
    if [ -f "$data/clipper.db" ]; then
        rm -rf -- "$data/models" "$data/work" "$data/diagnostics" || status=1
        rm -f -- "$data/clipper.db" "$data/clipper.db-wal" "$data/clipper.db-shm" "$data/clipper.db-journal" "$data/desktop.json" \
            "$data/host.lock" "$data/host.json" "$data/library-move.json" "$data/library-move.json.tmp" || status=1
        rmdir -- "$data" 2>/dev/null
        if [ "$status" = 0 ]; then line dataremoved; else line datafailed "$data"; fi
        exit "$status"
    fi
fi
if [ -f "$data/clipper.db" ]; then line kept "$data"; else line removed; fi
exit "$status"
