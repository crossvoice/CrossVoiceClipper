"""Builds the sheets of M7.4 («Repeated sources», D270): how Fuentes marks a file that repeats another (214), the assistant's answer with its card
(215), and what is common to both (216). Fuentes is the 41 B table with 170 C's filter as the M2 sheets draw it (SourcesView.xaml), and the panel is the
one of the 194-210 sheets; both are taken from their build.py, so the sets look the same, and only this sheet's own HTML is written here. The project,
its files, shares and counts are made up."""
from pathlib import Path

HERE = Path(__file__).resolve().parent
DESIGN = HERE.parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)


def load(path, cut):
    source = (DESIGN / path).read_text(encoding="utf-8").split(cut)[0]
    scope = {"__file__": str(DESIGN / path), "__name__": "sheets"}
    exec(compile(source, str(DESIGN / path), "exec"), scope)
    scope["OUT"] = OUT
    return scope


AS = load("assistant-panel-20261221/build.py", "# ================================================================= 194 ")
FU = load("m2-large-projects-20261217/build.py", "# ================================================================= «Añadir fuente»")
ic, btn, pill, me, it, card, composer, mode_button = AS["ic"], AS["btn"], AS["pill"], AS["me"], AS["it"], AS["card"], AS["composer"], AS["mode_button"]
P = AS["P"]
P["copy"] = '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V6a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v8a2 2 0 0 0 2 2h2"/>'
P["inside"] = '<rect x="3" y="5" width="18" height="14" rx="2"/><rect x="8" y="9" width="8" height="6" rx="1"/>'
P["filter"] = '<path d="M4 5h16l-6 8v6l-4-2v-4z"/>'
P["undo"] = '<path d="M8 5L4 9l4 4"/><path d="M4 9h10a5 5 0 0 1 0 10h-3"/>'
FU["P"].update(P)
ACCENT, SECONDARY, MUTED, OK, WARN, ERR, TEXT, ON_ACCENT = (AS[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK", "WARN", "ERR", "TEXT", "ON_ACCENT"))

# The project, made up: a series with a second release of its second season in another quality, an extra scene and a trailer.
PROJECT, INITIALS = "Patrulla Galáctica", "PG"
FU["PROJECT"], FU["INITIALS"] = PROJECT, INITIALS
STATUS = f"CrossVoice Clipper · {PROJECT}"
COPY1, KEEP1 = "Patrulla Galáctica T2x01 720p.mp4", "Patrulla.Galactica.S02E01.1080p.mkv"
COPY2, KEEP2 = "Patrulla Galáctica T2x02 720p.mp4", "Patrulla.Galactica.S02E02.1080p.mkv"
SCENE, HOLDER = "Escena eliminada - El hangar.mkv", "Patrulla.Galactica.S02E04.1080p.mkv"
TRAILER = "Avance de la temporada 2.mp4"
CHECK = f'<span class="check on">{ic("check", ON_ACCENT, 12, 3)}</span>'
UNCHECKED = '<span class="check"></span>'

CSS = FU["EXTRA_CSS"].replace("</style>", f"""
table.stab tr.ep td {{ height:44px; }}
table.stab tr.ep.two td {{ height:52px; }}
.rp {{ display:block; font-size:12px; color:{SECONDARY}; margin-top:1px; white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.rp b {{ color:{TEXT}; font-weight:500; }}
.rp.parts {{ color:{MUTED}; }}
.rmark {{ display:inline-flex; align-items:center; gap:5px; font-size:12px; color:{ACCENT}; white-space:nowrap; }}
.pill.left {{ background:#122338; color:{ACCENT}; border:1px solid #2b5a8a; }}
.pill.left.done {{ background:transparent; color:{SECONDARY}; border-color:var(--border); }}
.rstrip {{ display:flex; align-items:center; gap:14px; padding:10px 12px 10px 14px; border:1px solid #2b5a8a; border-radius:8px; background:#0f1b29; margin-bottom:10px; font-size:13.5px; }}
.rstrip .s {{ color:{SECONDARY}; font-size:12.5px; }}
.rside {{ width:470px; flex:none; display:flex; flex-direction:column; gap:12px; padding:16px 18px; }}
.rgroup {{ border:1px solid var(--border); border-radius:8px; background:var(--surface); }}
.rgroup .h {{ display:flex; justify-content:space-between; padding:8px 12px; border-bottom:1px solid #232328; font-size:12.5px; color:{SECONDARY}; }}
.rgroup .r {{ display:grid; grid-template-columns:18px minmax(0,1fr) auto; gap:10px; align-items:center; padding:7px 12px; font-size:13px; }}
.rgroup .r + .r {{ border-top:1px solid #232328; }}
.rgroup .r .n {{ white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.rgroup .r .k {{ font-size:12px; color:{MUTED}; white-space:nowrap; }}
.rgroup .r .k.stay {{ color:{OK}; }}
.cl {{ border:1px solid var(--border); border-radius:7px; background:var(--surface); overflow:hidden; }}
.cr {{ display:grid; grid-template-columns:18px minmax(0,1fr); gap:10px; align-items:center; padding:7px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.cr:last-child {{ border-bottom:0; }}
.cr .t {{ white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.cr .t em {{ display:block; font-style:normal; font-size:12px; color:{MUTED}; overflow:hidden; text-overflow:ellipsis; }}
.as-card.as-ok {{ border-color:#2f5e45; background:#101A15; }}
.fig {{ border:1px solid var(--border); border-radius:9px; background:var(--raised); padding:11px 13px; display:flex; flex-direction:column; gap:7px; }}
.fig .h {{ font-size:13px; font-weight:600; }}
.fig .fr {{ display:grid; grid-template-columns:minmax(0,1fr) auto; gap:10px; padding:5px 9px; border-radius:5px; background:var(--surface); font-size:12.5px; }}
.fig .fr span {{ white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.fig .fr b {{ font-weight:600; white-space:nowrap; }}
.note {{ font-size:12.5px; color:{MUTED}; line-height:1.45; }}
.page-title {{ display:flex; align-items:baseline; gap:14px; }}
</style>""")


def shell(name, body, side="", *, tip, status=STATUS, active="projects"):
    AS["shell"](name, CSS + body, side, tip=tip, status=status, active=active)


# ================================================================= Fuentes
def folder_row(name, files, duration, *, expanded=True, line="", prep="", voices=""):
    chev = ic("chevd" if expanded else "chevr", SECONDARY, 14)
    under = f'<div class="small" style="margin:2px 0 0 52px;color:{ACCENT}">{line}</div>' if line else ""
    cell = (f'<div class="row" style="gap:6px">{chev}<span style="width:4px"></span>{ic("folder", ACCENT, 17)}'
            f'<span class="nm" style="margin-left:4px">{name}</span><span style="margin-left:4px">{FU["watch"]()}</span>'
            f'<span class="small muted" style="margin-left:6px;white-space:nowrap">{files}</span></div>{under}')
    more = f'<span class="ibtn">{ic("dots", TEXT, 16, 2.6)}</span>'
    return (f'<tr><td style="height:{62 if line else 49}px">{cell}</td><td style="font-size:13px">{duration}</td><td>{FU["sel"]("Inglés")}</td>'
            f'<td>{prep}</td><td>{voices}</td><td style="text-align:right;padding-right:4px">{more}</td></tr>')


def tools_row(segments, on):
    seg = "".join(f'<span class="{"on" if label == on else ""}">{label} {n}</span>' for label, n in segments)
    return (f'<tr class="tools"><td colspan="6"><div class="row" style="margin-left:26px;gap:8px"><span class="cb"></span><span class="seg" style="margin-left:4px">{seg}</span>'
            f'<span class="small muted" style="margin-left:6px">Mayús+clic selecciona un intervalo</span></div></td></tr>')


def ep(name, dur, state, *, under="", mark="", picked=False, voices="Kara, Dax"):
    box = CHECK if picked else '<span class="cb"></span>'
    second = f'<span class="rp">{under}</span>' if under else ""
    cls = "ep two" if under else "ep"
    return (f'<tr class="{cls}"><td><div class="row" style="margin-left:26px;gap:10px;align-items:{"flex-start" if under else "center"}">{box}'
            f'<div style="min-width:0"><span>{name}</span>{mark}{second}</div></div></td><td>{dur}</td><td>{FU["sel"]("Inglés")}</td><td>{state}</td>'
            f'<td><span class="secondary">{voices}</span></td><td></td></tr>')


PREPARED = FU["st_ok"]()
LEFT = pill("Sobra", "left")
SEGMENTS = [("Todos", 64), ("En la carpeta", 64), ("Ya no están", 0), ("Excluidos", 0)]
BANNER = FU["project_banner"](sources=3, size="9,4 GB", actions=btn("Renombrar", icon="pencil")).replace("1 fuente<", "3 fuentes<")
HEADER = FU["sources_header"]("31 h 40 min · 9,4 GB de audio en el proyecto").replace(">1 fuente<", ">3 fuentes<")


def sources_page(rows, above="", side=""):
    table = FU["sources_table"](rows)
    main = FU["sources_panel"](HEADER + above + table)
    if side:
        main = f'<div style="display:flex;gap:12px;flex:1;min-height:0">{main}<div class="panel rside">{side}</div></div>'
    return f'<div style="display:flex;flex-direction:column;height:100%">{BANNER}{main}</div>'


def others():
    """The project's other two sources, as they are listed below the unfolded folder: a folder of extras, folded, and a file of its own."""
    extras = folder_row("Extras", "8 archivos", "1 h 52 min", expanded=False, prep=pill("8 de 8 preparados", "ok"), voices="Kara")
    single = (f'<tr><td><div class="row" style="gap:6px"><span style="width:18px"></span>{ic("film", SECONDARY, 17)}<span class="nm" style="margin-left:4px">Especial de Navidad.mkv</span></div></td>'
              f'<td style="font-size:13px">44:30</td><td>{FU["sel"]("Inglés")}</td><td>{FU["st_ok"]()}</td><td><span class="secondary">Kara, Dax</span></td>'
              f'<td style="text-align:right;padding-right:4px"><span class="ibtn">{ic("dots", TEXT, 16, 2.6)}</span></td></tr>')
    return extras + single


def a_rows(segment="Todos", picked=False):
    """214 A: each file says what it repeats, under its name; the one left over has «Sobra»."""
    rows = folder_row(PROJECT, "64 archivos", "23 h 5 min", line="● 3 sobran: repiten lo que se dice en otro archivo", prep=pill("64 de 64 preparados", "ok"), voices="Kara, Dax, Comandante")
    rows += tools_row(SEGMENTS[:1] + [("En la carpeta", 64), ("Repetidos", 6), ("Ya no están", 0), ("Excluidos", 0)], segment)
    same1 = f'Lo mismo que <b>«{KEEP1}»</b> · 91 %'
    same2 = f'Lo mismo que <b>«{KEEP2}»</b> · 89 %'
    entries = [
        (COPY1, "21:40", PREPARED, same1, LEFT, True),
        (KEEP1, "21:42", PREPARED, f'Lo mismo que <b>«{COPY1}»</b> · 91 % · se queda este', "", False),
        (COPY2, "22:05", PREPARED, same2, LEFT, True),
        (KEEP2, "22:05", PREPARED, f'Lo mismo que <b>«{COPY2}»</b> · 89 % · se queda este', "", False),
        ("Patrulla.Galactica.S02E03.1080p.mkv", "21:58", PREPARED, "", "", False),
        (HOLDER, "22:11", PREPARED, f'Contiene <b>«{SCENE}»</b>', "", False),
        (SCENE, "1:12", PREPARED, f'Está dentro de <b>«{HOLDER}»</b> · 96 %', LEFT, True),
    ]
    if segment == "Repetidos":
        entries = [e for e in entries if e[3]]
    out = ""
    for name, dur, state, under, mark, left in entries:
        m = f' <span style="margin-left:8px">{mark}</span>' if mark else ""
        out += ep(name, dur, state, under=under, mark=m, picked=picked and left)
    return rows + out + ("" if segment == "Repetidos" else others())


# ================================================================= 214 · how Fuentes marks a file that repeats another
TIP = "Clipper compara lo que se dice en cada archivo: un capítulo con otro nombre o en otra calidad se repite aunque su audio no sea igual."
shell("214-fuentes-A-en-su-fila", sources_page(a_rows()), AS["RAIL"], tip=TIP)

bar = (f'<tr class="child bulk"><td colspan="6"><div class="row" style="margin:6px 0 4px 26px;gap:12px;padding:10px 14px;border:1px solid var(--border);border-radius:8px;background:var(--raised)">'
       f'<b>3 seleccionados</b><span class="secondary small">· 1.870 frases · 0 clips · 0 compuestas</span><span class="grow"></span>'
       f'{btn("Excluir del proyecto…")}{btn("Quitar del proyecto…", "danger")}</div></td></tr>')
shell("214-fuentes-A2-filtro-repetidos", sources_page(a_rows("Repetidos", picked=True) + bar), AS["RAIL"],
      tip="«Repetidos» y la casilla de arriba eligen los que sobran; «Excluir del proyecto…» se puede deshacer.")


def b_rows():
    """214 B: a strip above the table; each row only a small mark with the share."""
    rows = folder_row(PROJECT, "64 archivos", "23 h 5 min", prep=pill("64 de 64 preparados", "ok"), voices="Kara, Dax, Comandante")
    rows += tools_row(SEGMENTS, "Todos")

    def mark(text, icon="copy"):
        return f' <span class="rmark" style="margin-left:8px" title="">{ic(icon, ACCENT, 13)}{text}</span>'
    entries = [
        (COPY1, "21:40", mark("91 %, sobra")), (KEEP1, "21:42", mark("91 %")), (COPY2, "22:05", mark("89 %, sobra")), (KEEP2, "22:05", mark("89 %")),
        ("Patrulla.Galactica.S02E03.1080p.mkv", "21:58", ""), (HOLDER, "22:11", mark("contiene otro", "inside")), (SCENE, "1:12", mark("96 %, sobra", "inside")),
    ]
    return rows + "".join(ep(n, d, PREPARED, mark=m) for n, d, m in entries) + others()


STRIP = (f'<div class="rstrip">{ic("copy", ACCENT, 18)}<div class="grow"><b>3 archivos sobran: repiten lo que se dice en otro</b>'
         f'<div class="s">Clipper ha comparado lo que se dice en los 72 archivos preparados. 2 aún no tienen nada transcrito.</div></div>'
         f'{btn("Ver los repetidos", "compact")}{btn("Excluir los 3 que sobran…", "compact primary")}</div>')
shell("214-fuentes-B-franja-arriba", sources_page(b_rows(), above=STRIP), AS["RAIL"], tip=TIP)


def group(title, rows, right=""):
    r = "".join(f'<div class="r">{mark or "<span></span>"}<span class="n">{name}</span><span class="k{" stay" if stay else ""}">{note}</span></div>' for mark, name, note, stay in rows)
    return f'<div class="rgroup"><div class="h"><span>{title}</span><span>{right}</span></div>{r}</div>'


SIDE = (f'<div class="spread"><h3 style="font-size:17px">Repetidos</h3>{ic("x", SECONDARY, 18)}</div>'
        f'<div class="note">Por lo que se dice en cada archivo. Clipper propone dejar fuera la copia que sobra; un archivo excluido guarda sus frases y sus clips.</div>'
        + group("El mismo capítulo · 91 %", [(CHECK, COPY1, "sobra", False), ("", KEEP1, "se queda", True)])
        + group("El mismo capítulo · 89 %", [(CHECK, COPY2, "sobra", False), ("", KEEP2, "se queda", True)])
        + group("Uno dentro de otro · 96 %", [(CHECK, SCENE, "sobra", False), ("", HOLDER, "lo contiene", True)])
        + group("Comparten partes, no sobran", [("", TRAILER, "24 % con 3 capítulos", False), ("", "Patrulla.Galactica.S02E06.1080p.mkv", "12 %, un resumen", False)])
        + f'<div class="note">2 archivos aún no tienen nada transcrito: se comparan cuando estén preparados.</div>'
        + f'<div class="row" style="justify-content:flex-end;gap:8px;margin-top:auto">{btn("Excluir los 3 marcados…", "primary")}</div>')


def c_rows():
    rows = folder_row(PROJECT, "64 archivos", "23 h 5 min", prep=pill("64 de 64 preparados", "ok"), voices="Kara, Dax")
    rows += tools_row(SEGMENTS, "Todos")
    m = f' <span class="rmark" style="margin-left:8px">{ic("copy", ACCENT, 13)}</span>'
    entries = [(COPY1, "21:40", m), (KEEP1, "21:42", m), (COPY2, "22:05", m), (KEEP2, "22:05", m), ("Patrulla.Galactica.S02E03.1080p.mkv", "21:58", ""), (HOLDER, "22:11", m), (SCENE, "1:12", m)]
    return rows + "".join(ep(n, d, PREPARED, mark=mk, voices="Kara") for n, d, mk in entries) + others()


C_HEADER = HEADER.replace('<span class="small muted">Arrastra', f'<span class="link" style="font-size:13px">{ic("copy", ACCENT, 14)}6 repetidos</span><span class="small muted">Arrastra')
shell("214-fuentes-C-por-parejas", f'<div style="display:flex;flex-direction:column;height:100%">{BANNER}<div style="display:flex;gap:12px;flex:1;min-height:0">'
      + FU["sources_panel"](C_HEADER + FU["sources_table"](c_rows())) + f'<div class="panel rside">{SIDE}</div></div></div>', AS["RAIL"], tip=TIP)


# ================================================================= 215 · the assistant's answer, with its card
def x_panel(messages, comp="", context=PROJECT, width=460):
    text = AS["panel"](messages, comp=comp, context=context, width=width)
    end = text.index('<div class="as-msgs"')
    return text[:end].replace(P["chevr"], P["x"]) + text[end:]


ASK = me("Mírame las fuentes y dime cuáles están repetidas")
SAID = it(f"He comparado lo que se dice en los 72 archivos preparados. Hay dos capítulos de la segunda temporada en dos calidades, y una escena eliminada que ya está entera en un capítulo:")
LIST = ('<ul style="margin:0;padding-left:20px;display:flex;flex-direction:column;gap:4px">'
        f'<li>«T2x01 720p» es lo mismo que «S02E01 1080p» (91 %).</li><li>«T2x02 720p» es lo mismo que «S02E02 1080p» (89 %).</li>'
        f'<li>«{SCENE}» está dentro de «S02E04 1080p» (96 %).</li></ul>')
AFTER = it("El avance de la temporada comparte partes con tres capítulos, pero no sobra. Te propongo dejar fuera lo que sobra:")
CANT = (f'<div class="note">No he podido comparar 2 archivos: aún no tienen nada transcrito. Otro doblaje del mismo capítulo no se encuentra, porque dice otras palabras.</div>')
CLIPS_STAY = "Un archivo excluido no se prepara ni se extrae; sus frases y sus clips se quedan. Se puede deshacer."


def file_row(name, under, on=True):
    return f'<div class="cr">{CHECK if on else UNCHECKED}<span class="t">{name}<em>{under}</em></span></div>'


ROWS = (file_row(COPY1, f"lo mismo que «{KEEP1}» · 91 %") + file_row(COPY2, f"lo mismo que «{KEEP2}» · 89 %") + file_row(SCENE, f"dentro de «{HOLDER}» · 96 %"))
A_CARD = card(f'<div class="ct">{ic("hand", ACCENT, 17)}<b>Excluir 3 archivos del proyecto</b><span class="grow"></span><span class="small secondary">3 de 3 marcados</span></div>'
              f'<div class="cs">Clipper ha elegido qué copia se queda: la que tiene más clips, y si no, la que dice más.</div><div class="cl">{ROWS}</div>'
              f'<div class="cn">{CLIPS_STAY}</div><div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar", "compact")}{btn("Excluir 3", "compact primary")}</div>', "as-ask")
FUENTES_BEHIND = sources_page(a_rows())
shell("215-respuesta-A-tarjeta-con-su-lista", FUENTES_BEHIND, x_panel(ASK + SAID + it(LIST) + AFTER + A_CARD + CANT), tip="Lo que se repite lo decide Clipper; el asistente lo cuenta.")


def fig(title, rows, links):
    r = "".join(f'<div class="fr"><span>{a}</span><b>{b}</b></div>' for a, b in rows)
    l = "".join(f'<span class="link">{x}</span>' for x in links)
    return f'<div class="fig"><div class="h">{title}</div>{r}<div class="row" style="gap:16px">{l}</div></div>'


B_FIG = fig("6 archivos repiten a otro · 3 sobran", [
    (f"«T2x01 720p» y «S02E01 1080p»", "91 % · el mismo"), (f"«T2x02 720p» y «S02E02 1080p»", "89 % · el mismo"), (f"«El hangar» en «S02E04 1080p»", "96 % · dentro"),
    (f"«{TRAILER}» con 3 capítulos", "24 % · partes"), ("Sin comparar: nada transcrito aún", "2 archivos")], ["Ver los repetidos en Fuentes"])
B_CARD = card(f'<div class="ct">{ic("hand", ACCENT, 17)}<b>Excluir los 3 que sobran</b></div><div class="cs">«T2x01 720p», «T2x02 720p» y «Escena eliminada - El hangar». {CLIPS_STAY}</div>'
              f'<div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar", "compact")}{btn("Excluir los 3", "compact primary")}</div>', "as-ask")
shell("215-respuesta-B-cifras-y-tarjeta", FUENTES_BEHIND, x_panel(ASK + it("Hay dos capítulos de la segunda temporada en dos calidades y una escena eliminada que ya está en un capítulo. "
                                                                     "El avance comparte partes, pero no sobra.") + B_FIG + B_CARD
                                                                  + '<div class="note">Otro doblaje del mismo capítulo no se encuentra: dice otras palabras.</div>'), tip="Lo que se repite lo decide Clipper; el asistente lo cuenta.")


def step(title, text):
    return f'<div class="as-step">{CHECK}<div class="grow"><b>{title}</b><div class="cs">{text}</div></div></div>'


C_CARD = card(f'<div class="ct">{ic("list", ACCENT, 17)}<b>3 pasos</b></div>'
              + step(f"Excluir «{COPY1}»", f"Es lo mismo que «{KEEP1}» (91 %), que se queda.")
              + step(f"Excluir «{COPY2}»", f"Es lo mismo que «{KEEP2}» (89 %), que se queda.")
              + step(f"Excluir «{SCENE}»", f"Está dentro de «{HOLDER}» (96 %).")
              + f'<div class="cn">Sus frases y sus clips se quedan. Cada uno se puede deshacer.</div><div class="row" style="justify-content:flex-end;gap:8px">{btn("Cancelar", "compact")}{btn("Hacer los 3", "compact primary")}</div>', "as-ask")
shell("215-respuesta-C-un-paso-por-archivo", FUENTES_BEHIND, x_panel(ASK + SAID.replace("en un capítulo:", "en un capítulo.") + AFTER.replace("Te propongo dejar fuera lo que sobra:", "Esto es lo que haría:") + C_CARD + CANT),
      tip="Lo que se repite lo decide Clipper; el asistente lo cuenta.")


# ================================================================= 216 · common to every alternative
def mini(title, messages, comp=""):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{x_panel(messages, comp=comp or composer(), width=440)}</div>'


DONE = (ASK + it("Sobran tres: dos capítulos en otra calidad y una escena que ya está en un capítulo.") + card(f'<div class="row" style="gap:9px">{ic("check", OK, 16, 2.4)}<b class="grow">3 archivos excluidos del proyecto</b><span class="link">{ic("undo", ACCENT, 13)}Deshacer</span></div>'
                             f'<div class="cs">En Fuentes están en «Excluidos». Sus 214 clips se quedan en la Biblioteca y se exportan como hasta ahora; «Quitar del proyecto…» los borra.</div>', "as-ok"))
ORDER = (me("Excluye los repetidos") + card(f'<div class="row" style="gap:9px">{ic("check", OK, 16, 2.4)}<b class="grow">3 archivos excluidos del proyecto</b><span class="link">{ic("undo", ACCENT, 13)}Deshacer</span></div>'
                                           f'<div class="cs">Los que Clipper encontró repetidos. Con «Revisión automática» va solo, porque se puede deshacer.</div>', "as-ok"))
NONE = (me("¿Tengo algún capítulo repetido?") + it("No: he comparado lo que se dice en los 158 archivos y ninguno repite a otro. Dos episodios empiezan con un resumen del anterior, y comparten esa parte (11 % y 10 %)."))
WAIT = (me("¿Cuáles están repetidas?") + it("Todavía no he podido comparar 40 de los 64 archivos: no tienen nada transcrito. De los otros 24, ninguno repite a otro. Pregúntamelo cuando esté preparada la carpeta."))
def narrow(name, under):
    return (f'<tr class="ep two"><td><div style="min-width:0"><span>{name}</span><span class="rp">{under}</span></div></td><td>{pill("Excluido")}</td></tr>')


NARROW = ('<table class="stab"><colgroup><col style="width:auto"><col style="width:112px"></colgroup><tr><th>Excluidos 3 · de «Patrulla Galáctica»</th><th>Preparación</th></tr>'
          + narrow(COPY1, f'Lo mismo que <b>«{KEEP1}»</b> · 91 %') + narrow(COPY2, f'Lo mismo que <b>«{KEEP2}»</b> · 89 %')
          + narrow(SCENE, f'Está dentro de <b>«{HOLDER}»</b> · 96 %') + '</table>')
FUENTES_DONE = (f'<div class="panel" style="padding:16px 18px;flex:1;min-height:0"><h2 class="section-title" style="margin-bottom:10px">En Fuentes, después</h2>'
                + NARROW
                + '<div class="note" style="margin-top:10px">Un archivo excluido sigue diciendo lo que repite, y ya no sobra. «Incluir de nuevo» lo devuelve.</div>'
                + '<h2 class="section-title" style="margin:18px 0 8px">Mientras compara</h2>'
                + f'<div class="row" style="gap:9px;font-size:13px;color:{SECONDARY}"><span class="as-spin"></span>Comparando lo que se dice en los archivos… Se ve en cuanto acaba, sin parar nada.</div>'
                + '<h2 class="section-title" style="margin:18px 0 8px">Un archivo suelto</h2>'
                + f'<div class="note">«Especial de Navidad.mkv», una fuente de un solo archivo, también se puede excluir desde su «⋯»: así la elección de Clipper siempre se puede hacer.</div></div>')
body = ('<div class="page-title"><h1>216 · Común: hecho, una orden, nada repetido, sin transcribir</h1></div>'
        '<div style="display:grid;grid-template-columns:1.25fr 1fr 1fr 1fr;gap:12px;flex:1;min-height:0">'
        + FUENTES_DONE + mini("Hecho, con «Deshacer»", DONE) + mini("Una orden, en «Revisión automática»", ORDER, composer(mode=mode_button("shield", "Revisión automática")))
        + mini("Nada repetido, y sin transcribir", NONE + WAIT) + "</div>")
shell("216-comun", f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip="Excluir no borra nada: sus frases y sus clips se quedan.")
