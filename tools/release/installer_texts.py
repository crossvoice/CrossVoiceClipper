"""I2: the installer's and the Linux scripts' texts in the languages other than English and Spanish, from installer-texts.json.

English and Spanish stay written in clipper.iss, install.sh and uninstall.sh. This writes:

- tools/release/installer-languages.iss, which clipper.iss includes: each language's [Languages] entry (Inno Setup's own messages file, or
  ours in tools/release/languages/ for the ones Inno Setup has none of), its [Messages] and [CustomMessages], and the uninstall window's texts;
- tools/release/linux/messages.txt, which install.sh and uninstall.sh read: «<code>.install.<key>=», «<code>.uninstall.<key>=», the letters
  that answer yes, and the menu entry's comment as «Comment[<locale>]=».

Run from the repository root after changing installer-texts.json:

    python -I tools/release/installer_texts.py
"""

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "tools" / "release" / "installer-texts.json"
ISS = ROOT / "tools" / "release" / "installer-languages.iss"
LINUX = ROOT / "tools" / "release" / "linux" / "messages.txt"
# The .desktop file's locale names (freedesktop): POSIX forms, not Clipper's codes.
DESKTOP = {"pt-BR": "pt_BR", "pt-PT": "pt", "zh-Hans": "zh_CN", "zh-Hant": "zh_TW", "nb-NO": "nb"}


def main() -> None:
    data = json.loads(SOURCE.read_text(encoding="utf-8"))
    languages = data["languages"]
    iss = ["; Written by tools/release/installer_texts.py from installer-texts.json: do not edit by hand (I2).", "",
           "#define InstallerLanguages \",en,es," + ",".join(l["inno"] for l in languages.values()) + ",\"", "", "[Languages]"]
    for code, l in languages.items():
        iss.append(f'Name: "{l["inno"]}"; MessagesFile: "{l["messages"]}"')
    iss += ["", "[Messages]"]
    for code, l in languages.items():
        iss += [f"{l['inno']}.{k[4:]}={v}" for k, v in l["texts"].items() if k.startswith("msg:")]
    iss += ["", "[CustomMessages]"]
    for code, l in languages.items():
        iss += [f"{l['inno']}.{k[3:]}={v}" for k, v in l["texts"].items() if k.startswith("cm:")]
        iss += [f"{k[3:]}_{l['inno']}={v}" for k, v in l["texts"].items() if k.startswith("un:")]
    iss += ["", "[InstallDelete]", "; A new version never mixes with an older one's catalogs: each language's folder."]
    iss += [f'Type: filesandordirs; Name: "{{app}}\\{code}"; Check: HoldsClipper' for code in languages]
    ISS.write_bytes(("\r\n".join(iss) + "\r\n").encode("utf-8-sig"))
    linux = ["# CrossVoice Clipper's install.sh and uninstall.sh lines in the languages other than English and Spanish (I2).",
             "# Written by tools/release/installer_texts.py from installer-texts.json: do not edit by hand."]
    for code, l in languages.items():
        t = l["texts"]
        linux += [f"{code}.install.{k[3:]}={v}" for k, v in t.items() if k.startswith("sh:") and k != "sh:yesletters"]
        linux += [f"{code}.uninstall.{k[4:]}={v}" for k, v in t.items() if k.startswith("ush:")]
        linux.append(f"{code}.yesletters={t['sh:yesletters']}")
    linux += [f"Comment[{DESKTOP.get(code, code)}]={l['texts']['desktop:comment']}" for code, l in languages.items()]
    LINUX.write_bytes(("\n".join(linux) + "\n").encode("utf-8"))
    print(f"{ISS.relative_to(ROOT)} and {LINUX.relative_to(ROOT)}: {len(languages)} languages")


if __name__ == "__main__":
    main()
