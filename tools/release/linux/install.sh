#!/bin/sh
# CrossVoice Clipper's Linux install and update (S11.3, D143, D184-D186). Run as the user, never with sudo:
#   sh install.sh [--yes] [--desktop | --no-desktop] [<folder>]
# It copies this package to ~/.local/opt/crossvoice-clipper (or <folder>/crossvoice-clipper), adds the menu entry and the icon,
# and on an update closes a running Clipper first. It never touches Clipper's data folder or the library. --yes answers every
# question with its default (also when there is no terminal to ask in). Technical Architecture §28.
set -u

here=$(cd "$(dirname "$0")" && pwd -P)
version=$(cat "$here/VERSION" 2>/dev/null || echo "?")
yes=0
desktop=""
parent=""
for arg in "$@"; do
    case "$arg" in
        --yes) yes=1 ;;
        --desktop) desktop=1 ;;
        --no-desktop) desktop=0 ;;
        -*) echo "unknown option: $arg" >&2; exit 2 ;;
        *) parent=$arg ;;
    esac
done
[ -t 0 ] || yes=1

# --- The folders ---
xdg_data=${XDG_DATA_HOME:-}
case "$xdg_data" in /*) ;; *) xdg_data="$HOME/.local/share" ;; esac
# The data folder as the Host finds it: CROSSVOICE_CLIPPER_DATA (a relative one from the current folder), else XDG's data folder.
data=${CROSSVOICE_CLIPPER_DATA:-}
case "$data" in "") data="$xdg_data/CrossVoiceClipper" ;; /*) ;; *) data="$(pwd -P)/$data" ;; esac
# The program always goes into a folder of its own, «crossvoice-clipper», inside ~/.local/opt or the folder given (D184), so an
# update or an uninstall never meets anything else.
[ -n "$parent" ] || parent="$HOME/.local/opt"
case "$parent" in /*) ;; *) parent="$(pwd -P)/$parent" ;; esac
[ ! -d "$parent" ] || parent=$(cd "$parent" && pwd -P)
dest="${parent%/}/crossvoice-clipper"
apps="$xdg_data/applications"
entry="$apps/crossvoice-clipper.desktop"
icon="$xdg_data/icons/hicolor/256x256/apps/crossvoice-clipper.png"

# --- The language (D185): the system's for the first checks, then Clipper's saved one, read by this package's Host ---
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

# say <key> [args…]: one line in the chosen language; %s takes the arguments in order.
say() {
    key=$1; shift
    # I2: another language's line from messages.txt; one it lacks, in English.
    f=
    case "$lang" in es|en) inline=$lang ;; *) inline=en; f=$(sed -n "s/^$lang\\.install\\.$key=//p" "$here/messages.txt" 2>/dev/null | head -n 1) ;; esac
    [ -n "$f" ] || case "$inline:$key" in
        es:root) f='No ejecutes este script como root ni con sudo: CrossVoice Clipper se instala solo para tu usuario.' ;;
        en:root) f='Do not run this script as root or with sudo: CrossVoice Clipper is installed for your user only.' ;;
        es:arch) f='CrossVoice Clipper necesita un PC x86-64.' ;;
        en:arch) f='CrossVoice Clipper needs an x86-64 PC.' ;;
        es:inside) f='Este paquete ya es la copia instalada. Ejecuta install.sh desde el paquete descomprimido.' ;;
        en:inside) f='This package is the installed copy. Run install.sh from the unpacked package.' ;;
        es:notempty) f='%s no está vacía y no es una instalación de CrossVoice Clipper. Elige otra carpeta.' ;;
        en:notempty) f='%s is not empty and is not a CrossVoice Clipper installation. Choose another folder.' ;;
        es:foreign) f='%s contiene archivos que no son de CrossVoice Clipper. Sácalos de ahí y vuelve a intentarlo; no se ha cambiado nada.' ;;
        en:foreign) f='%s holds files that are not CrossVoice Clipper'"'"'s. Move them out and try again; nothing was changed.' ;;
        es:new) f='Se instalará CrossVoice Clipper %s en %s.' ;;
        en:new) f='CrossVoice Clipper %s will be installed in %s.' ;;
        es:update) f='Se actualizará CrossVoice Clipper %s a %s en %s.' ;;
        en:update) f='CrossVoice Clipper %s will be updated to %s in %s.' ;;
        es:nogpu) f='Aviso: no se encuentra nvidia-smi. Clipper necesita una tarjeta NVIDIA con su controlador, el 570.124.06 o posterior.' ;;
        en:nogpu) f='Warning: nvidia-smi was not found. Clipper needs an NVIDIA card with its driver, 570.124.06 or later.' ;;
        es:olddriver) f='Aviso: el controlador de NVIDIA es el %s; Clipper necesita el 570.124.06 o posterior.' ;;
        en:olddriver) f='Warning: the NVIDIA driver is %s; Clipper needs 570.124.06 or later.' ;;
        es:novulkan) f='Aviso: no se encuentra libvulkan.so.1. Instálalo con: sudo apt install libvulkan1' ;;
        en:novulkan) f='Warning: libvulkan.so.1 was not found. Install it with: sudo apt install libvulkan1' ;;
        es:nogomp) f='Aviso: no se encuentra libgomp.so.1, que necesita el modelo de lenguaje. Instálalo con: sudo apt install libgomp1' ;;
        en:nogomp) f='Warning: libgomp.so.1 was not found, and the language model needs it. Install it with: sudo apt install libgomp1' ;;
        es:noicu) f='Aviso: no se encuentra libicu, sin la que Clipper no arranca. Instala el paquete libicu de tu Ubuntu (libicu74 en Ubuntu 24.04).' ;;
        en:noicu) f='Warning: libicu was not found, and Clipper does not start without it. Install your Ubuntu'"'"'s libicu package (libicu74 on Ubuntu 24.04).' ;;
        es:running) f='CrossVoice Clipper está abierto. Se cerrará para actualizarlo; el trabajo en curso seguirá al volver a abrirlo.' ;;
        en:running) f='CrossVoice Clipper is open. It will be closed to update it; work in progress resumes when you open it again.' ;;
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
        es:desktopyes) f='¿Poner también un acceso en el escritorio? [S/n] ' ;;
        en:desktopyes) f='Also put a shortcut on the desktop? [Y/n] ' ;;
        es:desktopno) f='¿Poner también un acceso en el escritorio? [s/N] ' ;;
        en:desktopno) f='Also put a shortcut on the desktop? [y/N] ' ;;
        es:installing) f='Instalando… ' ;;
        en:installing) f='Installing… ' ;;
        es:copyfailed) f='No se ha podido copiar el programa en %s. La versión instalada no ha cambiado.' ;;
        en:copyfailed) f='The program could not be copied to %s. The installed version was not changed.' ;;
        es:installed) f='CrossVoice Clipper %s está instalado.' ;;
        en:installed) f='CrossVoice Clipper %s is installed.' ;;
        es:updated) f='CrossVoice Clipper %s está instalado. Tus datos y tu biblioteca no se han tocado.' ;;
        en:updated) f='CrossVoice Clipper %s is installed. Your data and your library were not touched.' ;;
        es:open) f='Ábrelo desde el menú de aplicaciones: CrossVoice Clipper.' ;;
        en:open) f='Open it from the applications menu: CrossVoice Clipper.' ;;
        es:uninstall) f='Para desinstalarlo: sh %s/uninstall.sh' ;;
        en:uninstall) f='To uninstall it: sh %s/uninstall.sh' ;;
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

# ask <key> <default 1|0>: 1 for yes. Without a terminal, or with --yes, the default.
ask() {
    if [ "$yes" = 1 ]; then return $((1 - $2)); fi
    say "$1"
    read -r answer || answer=""
    case "$answer" in
        "") return $((1 - $2)) ;;
        [$(yes_letters)]*) return 0 ;;
        *) return 1 ;;
    esac
}

# is_clipper <folder>: an installed CrossVoice Clipper. install.sh writes INSTALLED into its copy (the version, then the copy's own
# top-level entries), so an unpacked package is never taken for one.
is_clipper() { [ -f "$1/INSTALLED" ] && [ -f "$1/VERSION" ] && [ -f "$1/host/CrossVoiceClipper.Host" ] && [ -f "$1/uninstall.sh" ]; }
# only_clipper <folder>: an installed copy holding nothing but its own entries. A copy from 0.22.0's first build has only the version
# in INSTALLED; the package's fixed entries stand in for its list.
listed() {
    if [ "$(wc -l < "$1/INSTALLED")" -gt 1 ]; then tail -n +2 "$1/INSTALLED"
    else printf '%s\n' host install.sh uninstall.sh README.txt VERSION LICENSE NOTICE THIRD-PARTY-NOTICES.txt crossvoice-clipper.png INSTALLED
    fi
}
only_clipper() {
    is_clipper "$1" || return 1
    for path in "$1"/* "$1"/.[!.]* "$1"/..?*; do
        [ -e "$path" ] || [ -L "$path" ] || continue
        listed "$1" | grep -qxF "$(basename "$path")" || return 1
    done
    return 0
}
# remove_program <folder>: removes an installed copy, and nothing that is not only one.
remove_program() {
    case "$1" in ""|/|"$HOME"|"$HOME/") return 1 ;; esac
    only_clipper "$1" || return 1
    rm -rf -- "$1"
}

# --- Checks ---
if [ "$(id -u)" = 0 ]; then line root; exit 1; fi
if [ "$(uname -m)" != x86_64 ]; then line arch; exit 1; fi
if [ -x "$here/host/CrossVoiceClipper.Host" ]; then
    saved=$("$here/host/CrossVoiceClipper.Host" --saved-language --data "$data" 2>/dev/null | head -n 1)
    if [ -n "$saved" ] && speaks "$saved"; then lang=$saved; fi
fi
if [ "$here" = "$dest" ]; then line inside; exit 1; fi
previous=""
if [ -e "$dest" ] || [ -L "$dest" ]; then
    if is_clipper "$dest" && [ ! -L "$dest" ]; then
        only_clipper "$dest" || { line foreign "$dest"; exit 1; }
        previous=$(head -n 1 "$dest/VERSION")
    elif [ -d "$dest" ] && [ ! -L "$dest" ] && [ -z "$(ls -A "$dest" 2>/dev/null)" ]; then
        :
    else
        line notempty "$dest"; exit 1
    fi
fi

echo "CrossVoice Clipper $version"
if [ -n "$previous" ]; then line update "$previous" "$version" "$dest"; else line new "$version" "$dest"; fi
echo

# Prerequisites: listed, never installed (no sudo). The app's first start refuses a PC without a usable GPU by itself.
lib_present() {
    { ldconfig -p 2>/dev/null || /sbin/ldconfig -p 2>/dev/null; } | grep -q "$1" && return 0
    for dir in /usr/lib/x86_64-linux-gnu /lib/x86_64-linux-gnu /usr/lib64 /usr/lib; do
        for file in "$dir/$1"*; do [ -e "$file" ] && return 0; done
    done
    return 1
}
warned=0
smi=$(command -v nvidia-smi 2>/dev/null || true)
[ -n "$smi" ] || { [ -x /usr/bin/nvidia-smi ] && smi=/usr/bin/nvidia-smi; }
if [ -z "$smi" ]; then
    line nogpu; warned=1
else
    driver=$("$smi" --query-gpu=driver_version --format=csv,noheader 2>/dev/null | head -n 1 | tr -d ' ')
    if [ -n "$driver" ] && ! echo "$driver" | awk -F. '{ split("570.124.06", m, "."); for (i = 1; i <= 3; i++) { if ($i + 0 > m[i] + 0) exit 0; if ($i + 0 < m[i] + 0) exit 1 } exit 0 }'; then
        line olddriver "$driver"; warned=1
    fi
fi
lib_present libvulkan.so.1 || { line novulkan; warned=1; }
lib_present libgomp.so.1 || { line nogomp; warned=1; }
lib_present libicuuc.so || { line noicu; warned=1; }
[ "$warned" = 0 ] || echo

# --- A running Clipper: every process of this user whose program is inside the install folder (the Host; its children run from the
# data folder and end with it) ---
running_pids() {
    for proc in /proc/[0-9]*; do
        exe=$(readlink "$proc/exe" 2>/dev/null) || continue
        case "$exe" in "$dest"/*) printf '%s ' "${proc#/proc/}" ;; esac
    done
}
pids=""
[ -z "$previous" ] || pids=$(running_pids)
if [ -n "$pids" ]; then
    line running
    if ! ask continue 1; then line unchanged; exit 1; fi
    say closing
    # shellcheck disable=SC2086
    kill -TERM $pids 2>/dev/null
    waited=0
    while [ -n "$(running_pids)" ] && [ "$waited" -lt 40 ]; do sleep 0.5; waited=$((waited + 1)); done
    if [ -n "$(running_pids)" ]; then echo; line stillopen; exit 1; fi
    line done
fi

# --- The desktop shortcut (D186): asked, yes by default; on an update the default is whether one exists ---
desk=""
if command -v xdg-user-dir >/dev/null 2>&1; then desk=$(xdg-user-dir DESKTOP 2>/dev/null); fi
[ -n "$desk" ] || desk="$HOME/Desktop"
shortcut=""
if [ -d "$desk" ] && [ "$desk" != "$HOME" ]; then
    shortcut="$desk/crossvoice-clipper.desktop"
    if [ -z "$desktop" ]; then
        default=1
        [ -z "$previous" ] || [ -f "$shortcut" ] || default=0
        if [ "$default" = 1 ]; then key=desktopyes; else key=desktopno; fi
        if ask "$key" "$default"; then desktop=1; else desktop=0; fi
    fi
fi

# --- The copy: a new folder beside the install folder, swapped in with one rename ---
say installing
staging=""
old=""
# Interrupted: the half-made copy goes, and an installed version already moved aside comes back.
cleanup() {
    [ -z "$staging" ] || [ ! -d "$staging" ] || rm -rf -- "$staging"
    if [ -n "$old" ] && [ -d "$old" ] && [ ! -e "$dest" ]; then mv "$old" "$dest"; fi
}
trap 'cleanup; exit 130' INT TERM HUP
fail_copy() { echo; line copyfailed "$dest"; cleanup; exit 1; }
mkdir -p "$parent" || fail_copy
parent=$(cd "$parent" && pwd -P)
dest="${parent%/}/crossvoice-clipper"
# Left by an install that was cut off: only these exact names, which nothing else uses.
for leftover in "$dest".new-* "$dest".old-*; do
    [ -d "$leftover" ] && [ ! -L "$leftover" ] && rm -rf -- "$leftover"
done
staging="$dest.new-$$"
cp -Rp "$here/." "$staging" || fail_copy
{ echo "$version"; ls -A "$staging"; echo INSTALLED; } > "$staging/INSTALLED" || fail_copy
is_clipper "$staging" || fail_copy
chmod +x "$staging/host/CrossVoiceClipper.Host" "$staging/install.sh" "$staging/uninstall.sh" 2>/dev/null
if [ -e "$dest" ]; then
    old="$dest.old-$$"
    mv "$dest" "$old" || { old=""; fail_copy; }
fi
mv "$staging" "$dest" || fail_copy
staging=""
trap - INT TERM HUP
[ -z "$old" ] || remove_program "$old" || rmdir -- "$old" 2>/dev/null || true

# --- The menu entry, the icon and the shortcut ---
# Exec's argument quoted as the Desktop Entry spec asks: «"», «`», «$» and «\» take a backslash inside the quotes, and the value's
# own escaping doubles every backslash again; «%» is doubled.
exec_path=$(printf '%s' "$dest/host/CrossVoiceClipper.Host" | sed -e 's/\\/\\\\\\\\/g' -e 's/["`$]/\\\\&/g' -e 's/%/%%/g')
write_entry() {
    cat > "$1" <<EOF
[Desktop Entry]
Type=Application
Version=1.5
Name=CrossVoice Clipper
Comment=Voice clips per character from audio and video
Comment[es]=Clips de voz por personaje a partir de audio y vídeo
$(grep '^Comment\[' "$here/messages.txt" 2>/dev/null)
Exec="$exec_path" --web --open
Icon=crossvoice-clipper
Terminal=false
StartupNotify=false
Categories=AudioVideo;Audio;
X-CrossVoice-Clipper=true
EOF
}
mkdir -p "$apps" "$(dirname "$icon")"
cp "$dest/crossvoice-clipper.png" "$icon"
write_entry "$entry"
if [ -n "$shortcut" ]; then
    if [ "$desktop" = 1 ]; then
        write_entry "$shortcut"
        chmod 755 "$shortcut"
        # GNOME's desktop runs a launcher only when it is marked trusted; Plasma asks once, then remembers.
        command -v gio >/dev/null 2>&1 && gio set "$shortcut" metadata::trusted true 2>/dev/null
    elif [ -f "$shortcut" ] && grep -q '^X-CrossVoice-Clipper=true' "$shortcut"; then
        rm -f -- "$shortcut"
    fi
fi
command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database "$apps" >/dev/null 2>&1
command -v kbuildsycoca6 >/dev/null 2>&1 && kbuildsycoca6 >/dev/null 2>&1
line done

echo
if [ -n "$previous" ]; then line updated "$version"; else line installed "$version"; fi
line open
line uninstall "$dest"
exit 0
