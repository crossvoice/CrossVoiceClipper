"""Builds the sheets of M9 (D300 on): deleting clips in the Library (252) and its question (253), the limit of looks in Modelos or in Ajustes (254) and its count in the
panel (255), the card of a category's definition (256), phrases from the Compositor (257), the cards that follow the ones there are (258), where an answer comes from (259)
and the names that only a project holds (260). The Library and its shell come from the «Ordering the Library» build.py; the panel, from M6.2's (and so from the 194-210
sheets); Modelos, from M1's. The project «Patrulla Galáctica», its characters, clips, counts and times are made up. The files of Clipper named in 259 are real, and so are the
series, its actor and its pages."""
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
DESIGN = HERE.parent
OUT = HERE / "html"
OUT.mkdir(exist_ok=True)
PROJECT = "Patrulla Galáctica"
STATUS = f"CrossVoice Clipper · {PROJECT}"


def load(path, cut):
    source = (DESIGN / path).read_text(encoding="utf-8")
    scope = {"__file__": str(DESIGN / path), "__name__": "sheets"}
    exec(compile(source[:source.index(cut)], str(DESIGN / path), "exec"), scope)
    scope["OUT"] = OUT
    return scope


# ---------------------------------------------------------------- the panel
W = load("m62-wikis-20261222/build.py", "# ================================================================= 217 ")
W["AS"]["OUT"] = OUT
ic, btn, pill, me, it, card, composer = (W[k] for k in ("ic", "btn", "pill", "me", "it", "card", "composer"))
ACCENT, SECONDARY, MUTED, OK, WARN, ERR, TEXT, ON_ACCENT = (W[k] for k in ("ACCENT", "SECONDARY", "MUTED", "OK", "WARN", "ERR", "TEXT", "ON_ACCENT"))
buttons, CHECK, UNCHECKED, INTERNET_AUTO, mode_button = (W[k] for k in ("buttons", "CHECK", "UNCHECKED", "INTERNET_AUTO", "mode_button"))
P = W["P"]
P["steps"] = '<path d="M4 18h5v-5h5V8h6"/>'
P["trash"] = '<path d="M5 7h14M10 7V4h4v3M7 7l1 13h8l1-13M10.5 11v5.5M13.5 11v5.5"/>'
P["code"] = '<path d="M9 7l-5 5 5 5M15 7l5 5-5 5"/>'
P["copy"] = '<rect x="8" y="8" width="12" height="12" rx="2"/><path d="M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3"/>'
P["folder"] = '<path d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>'
P["export"] = '<path d="M12 15V3M7 8l5-5 5 5"/><path d="M4 14v5a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-5"/>'
P["pen"] = '<path d="M4 20l4-1L19 8l-3-3L5 16z"/>'
P["play"] = '<path d="M8 5v14l11-7z"/>'

W["AS"]["EXTRA_CSS"] = W["AS"]["EXTRA_CSS"].replace("</style>", f"""
.cl {{ border:1px solid var(--border); border-radius:7px; background:var(--surface); overflow:hidden; }}
.cr {{ display:grid; grid-template-columns:18px 26px minmax(0,1fr) auto; gap:10px; align-items:center; padding:6px 11px; border-bottom:1px solid #232328; font-size:13px; }}
.cr:last-child {{ border-bottom:0; }}
.cr .t {{ white-space:nowrap; overflow:hidden; text-overflow:ellipsis; }}
.cr .t em {{ display:block; font-style:normal; font-size:12px; color:#95939D; overflow:hidden; text-overflow:ellipsis; }}
.cr .s {{ font-size:12px; color:#95939D; text-align:right; }}
.pl {{ width:24px; height:24px; border-radius:50%; border:1px solid #45444c; display:inline-flex; align-items:center; justify-content:center; font-size:9px; }}
.cnt {{ font-size:12.5px; color:{SECONDARY}; }}
.wk-q {{ border-top:1px solid #2c2c31; padding-top:10px; display:flex; flex-direction:column; gap:8px; }}
.wk-q b {{ font-weight:600; }}
.df {{ border:1px solid var(--border); border-radius:7px; background:var(--surface); padding:10px 12px; display:flex; flex-direction:column; gap:8px; font-size:13px; line-height:1.45; }}
.df .k {{ font-size:11.5px; color:{MUTED}; letter-spacing:.03em; }}
.df ul {{ margin:2px 0 0; padding-left:17px; }}
.df.old {{ background:transparent; color:{SECONDARY}; }}
.two {{ display:grid; grid-template-columns:1fr 1fr; gap:10px; }}
.kv {{ display:grid; grid-template-columns:auto minmax(0,1fr); gap:6px 14px; font-size:13px; border:1px solid var(--border); border-radius:7px; background:var(--surface); padding:9px 12px; }}
.kv span {{ color:{SECONDARY}; white-space:nowrap; }}
.kv b {{ font-weight:500; overflow-wrap:anywhere; }}
.kv .ok {{ color:{OK}; }}
.src {{ display:inline-flex; align-items:center; gap:4px; font-size:11.5px; color:{ACCENT}; border:1px solid #2b4a68; border-radius:5px; padding:0 6px; margin:0 2px; white-space:nowrap; vertical-align:1px; }}
.num {{ font-size:10.5px; color:{ACCENT}; vertical-align:5px; margin-left:1px; }}
.from {{ border:1px solid var(--border); border-radius:8px; background:var(--raised); padding:9px 12px; display:flex; flex-direction:column; gap:5px; font-size:12.5px; }}
.from .h {{ display:flex; align-items:center; gap:7px; color:{SECONDARY}; }}
.from .f {{ display:flex; gap:8px; align-items:baseline; min-width:0; }}
.from .f em {{ font-style:normal; color:{MUTED}; }}
.nm {{ display:inline-flex; align-items:center; gap:6px; border:1px solid #6b5a2b; background:#1d1a12; color:{WARN}; border-radius:6px; padding:2px 9px; font-size:12.5px; margin-right:6px; }}
.nm.mine {{ border-color:#2b4a68; background:#132334; color:{ACCENT}; }}
.tie {{ border-left:3px solid #2b5a8a; padding-left:11px; }}
</style>""")


def panel(messages, comp="", width=560, context=PROJECT):
    text = W["AS"]["panel"](messages, comp=comp, context=context, width=width)
    end = text.index('<div class="as-msgs"')
    return text[:end].replace(P["chevr"], P["x"]) + text[end:]


def mini(title, messages, comp="", width=780, context=PROJECT):
    return f'<div class="as-mini"><h2 class="section-title">{title}</h2>{panel(messages, comp or composer(), width, context)}</div>'


def sheet(name, title, under, columns, tip):
    body = (f'<div class="page-title"><h1>{title}</h1><span class="secondary">{under}</span></div>'
            f'<div style="display:grid;grid-template-columns:repeat({len(columns)},1fr);gap:16px;flex:1;min-height:0">' + "".join(columns) + "</div>")
    W["AS"]["shell"](name, f'<div style="display:flex;flex-direction:column;height:100%;gap:14px">{body}</div>', "", tip=tip, status=STATUS)


def clip_row(text, under, right, on=True, check=True):
    mark = (CHECK if on else UNCHECKED) if check else ""
    grid = "" if check else ' style="grid-template-columns:26px minmax(0,1fr) auto"'
    return f'<div class="cr"{grid}>{mark}<span class="pl">▶</span><span class="t">{text}<em>{under}</em></span><span class="s">{right}</span></div>'


def go(text):
    return f'<span class="link">{ic("chevr", ACCENT, 13)}{text}</span>'


AUTO = composer(mode=mode_button() + INTERNET_AUTO)

# ================================================================= the Library
L = load("library-order-20261222/build.py", "# ================================================================= 227 ")
L["P"]["trash"] = P["trash"]
L["EXTRA_CSS"] = L["EXTRA_CSS"].replace("</style>", f"""
.ck {{ width:17px; height:17px; border-radius:4px; border:1.5px solid #5b5a63; display:inline-flex; align-items:center; justify-content:center; box-sizing:border-box; }}
.ck.on {{ background:{ACCENT}; border-color:{ACCENT}; }}
.ck.some {{ background:var(--selected); border-color:{ACCENT}; }}
tr.mk td {{ background:#13202f; }}
.markbar {{ position:absolute; left:14px; right:14px; bottom:12px; display:flex; align-items:center; gap:10px; background:var(--raised); border:1px solid #2b5a8a; border-radius:9px;
  padding:9px 12px; box-shadow:0 14px 34px rgba(0,0,0,.55); font-size:13.5px; }}
.markbar b {{ font-weight:600; }}
.veil {{ position:absolute; inset:0; background:rgba(5,5,5,.66); display:flex; align-items:center; justify-content:center; z-index:20; }}
.modal.del {{ width:600px; padding:22px 24px; display:flex; flex-direction:column; gap:13px; }}
.modal.del h2 {{ font-size:19px; margin:0; display:flex; align-items:center; gap:10px; }}
.kvd {{ display:grid; grid-template-columns:auto minmax(0,1fr); gap:9px 18px; font-size:13.5px; line-height:1.45; }}
.kvd span {{ color:{SECONDARY}; white-space:nowrap; }}
.dl {{ border:1px solid var(--border); border-radius:7px; background:var(--window); }}
.dl div {{ display:grid; grid-template-columns:28px minmax(0,1fr) auto; gap:11px; align-items:center; padding:7px 11px; border-bottom:1px solid #232328; font-size:13.5px; }}
.dl div:last-child {{ border-bottom:0; }}
.dl em {{ font-style:normal; color:{SECONDARY}; font-size:12.5px; }}
.linkish {{ color:{ACCENT}; font-size:13px; white-space:nowrap; }}
</style>""")
lic, lbtn = L["ic"], L["btn"]
CLIPS = L["CLIPS"]
DELETE = lbtn("Borrar", "sm danger", "trash")
MARKED = (3, 5, 6)


def library(name, tip, *, marks=(), checks=False, clips=None, on=2, editor_delete=True, above="", bar="", over="", state=0, counts=None, rejected=False):
    """The Library of 227 with this slice's additions."""
    rows = list(clips or CLIPS)
    if counts:
        L["COUNTS"] = counts
    clip = rows[on]
    table = L["lib_table"](rows, on, marks={i: "mk" for i in marks if i != on})
    if checks:
        def box(i):
            return f'<td style="width:30px;padding-right:0"><span class="ck{" on" if i in marks else ""}">{lic("check", ON_ACCENT, 12, 3) if i in marks else ""}</span></td>'
        parts = re.split(r'(<tr[^>]*>)', table)
        built, seen = parts[0], -1
        for k in range(1, len(parts), 2):
            cell = box(seen) if seen >= 0 else f'<th style="width:30px;padding-right:0"><span class="ck some">{lic("up", ACCENT, 1) if False else ""}<i style="width:8px;height:2px;background:{ACCENT}"></i></span></th>'
            built += parts[k] + cell + parts[k + 1]
            seen += 1
        table = built
    normal = L["actions"]

    def acts(s):
        if rejected:
            return f'<div class="edacts">{lbtn("Recuperar", "sm primary", "undo", ON_ACCENT)}{DELETE}</div>'
        html = normal(s)
        return html.replace("</div>", f'<span style="flex:1"></span>{DELETE}</div>') if editor_delete else html
    L["actions"] = acts
    head = L["ed_head"]
    if rejected:
        L["ed_head"] = lambda c: re.sub(r'<span class="pill.*?</span> <span class="small secondary">.*?</span>', L["pill"]("Rechazado") + ' <span class="small secondary">Lo rechazaste tú</span>', head(c), count=1, flags=re.S)
    body = L["library_body"](table, clip, filters=L["lib_filters"](state=state), above=above)
    L["actions"], L["ed_head"] = normal, head
    if bar:
        body = body.replace("</table>", "</table>" + bar, 1)
    L["page"](name, body, tip=tip, overlay=over)


# ================================================================= 252 · deleting clips by hand
library("252-borrar-A-en-el-clip", "A: «Borrar» en el clip abierto, aparte de «Rechazar». Se borra de uno en uno.")
BAR = (f'<div class="markbar">{lic("check", ACCENT, 16, 2.4)}<span><b>3 clips marcados</b> <span class="secondary">· 3,8 s</span></span><span class="linkish">Quitar las marcas</span>'
       f'<span style="flex:1"></span>{lbtn("Rechazar", "sm", "x")}{lbtn("Borrar 3 clips", "sm danger", "trash")}</div>')
library("252-borrar-B-marcar-varios", "B: una casilla en cada fila; la de la cabecera marca todos los que se ven con los filtros puestos. «Borrar» también está en el clip abierto.",
        marks=MARKED, checks=True, bar=BAR)
REJECTED = [(t, tr, c, k, "rej", "", False, g) for t, tr, c, k, _, _, _, g in (CLIPS[6], CLIPS[3], CLIPS[9], CLIPS[11], CLIPS[12], CLIPS[8], CLIPS[13])]
ABOVE = (f'<div style="display:flex;align-items:center;gap:12px;border:1px solid var(--border);border-radius:8px;background:var(--raised);padding:9px 12px;font-size:13.5px">'
         f'{lic("alert", SECONDARY, 16)}<span class="grow">Los rechazados no se exportan y la extracción no los trae otra vez. Ocupan 1,3 MB.</span>{lbtn("Borrar los 7 rechazados", "sm danger", "trash")}</div>')
NORMAL_COUNTS = L["COUNTS"]
library("252-borrar-C-solo-los-rechazados", "C: solo se borra lo que ya está rechazado, de uno en uno o todos a la vez. Como una papelera dentro de la Biblioteca.",
        clips=REJECTED, on=0, state=3, counts=("Todos 20", "Publicados 9", "Dudosos 4", "Rechazados 7"), above=ABOVE, rejected=True)
L["COUNTS"] = NORMAL_COUNTS

# ================================================================= 253 · the question before deleting
FOOT = f'<div class="row" style="justify-content:flex-end;gap:10px;margin-top:4px">{lbtn("Rechazar en su lugar")}<span style="flex:1"></span>{lbtn("Cancelar")}{lbtn("Borrar 3 clips", "danger", "trash")}</div>'
TITLE = f'<h2>{lic("trash", ERR, 21)}¿Borrar 3 clips?</h2>'
SHORT = (f'<div class="veil"><div class="modal del">{TITLE}<div style="font-size:14.5px;line-height:1.55">Su audio va a la Papelera de reciclaje y la extracción no los vuelve a sacar. '
         f'<b>En Clipper no se puede deshacer</b>; si dudas, recházalos: un clip rechazado se recupera.</div>'
         f'<div class="secondary" style="font-size:13.5px">1 ya está exportado: su archivo se queda en esa carpeta hasta la próxima exportación.</div>{FOOT}</div></div>')
library("253-confirmar-A-corta", "A: la pregunta en un párrafo.", marks=MARKED, checks=True, bar=BAR, over=SHORT)


def listed(title, under):
    return f'<div><span class="pb" style="width:24px;height:24px;display:inline-flex;align-items:center;justify-content:center">{lic("play", TEXT, 11, 1.5, TEXT)}</span><span><b style="font-weight:600">{title}</b></span><em>{under}</em></div>'


LONG = (f'<div class="veil"><div class="modal del" style="width:660px">{TITLE}<div class="dl">{listed("Grito", "Doc Ruiz · scream · dudoso")}{listed("Risa", "Bix · laugh · publicado, ya exportado")}{listed("«Move, move, move!»", "Kael · follow · dudoso")}'
        f'</div>'
        '<div class="kvd"><span>Su audio</span><b style="font-weight:500">A la Papelera de reciclaje.</b>'
        '<span>La extracción</span><b style="font-weight:500">No los vuelve a sacar, ni al extraer otra vez su archivo.</b>'
        '<span>Frases compuestas</span><b style="font-weight:500">Ninguna cambia: cada una guarda su propio audio.</b>'
        '<span>Exportaciones</span><b style="font-weight:500">1 ya está exportado; su archivo se queda ahí hasta la próxima exportación a esa carpeta.</b>'
        f'<span>Deshacer</span><b style="font-weight:500;color:{WARN}">No se puede. Un clip rechazado sí se recupera.</b></div>{FOOT}</div></div>')
library("253-confirmar-B-con-la-lista", "B: qué clips son, con ▶ para oírlos, y qué pasa con cada cosa.", marks=MARKED, checks=True, bar=BAR, over=LONG)

# ================================================================= 254 · the limit of looks, in Modelos or in Ajustes
source = (DESIGN / "m1-recommended-model-20261217" / "build.py").read_text(encoding="utf-8")
m1 = {"__file__": str(HERE / "build.py"), "__name__": "m1"}
exec(compile(source[:source.rindex("\nfor build in (")], "m1", "exec"), m1)
m1["P"]["steps"] = P["steps"]
m1["OUT"] = OUT
MEMORY = "Más memoria: clasifica un poco más rápido. Menos memoria: deja más RAM libre para otros programas."
LIMIT = ("Cuántas veces mira el asistente, como mucho, antes de preguntarte si sigue. Vale para tus proyectos y para internet, cada uno con su cuenta.")


def scale(values, chosen, note):
    steps = "".join(f'<span class="on">{v}</span>' if v == chosen else f"<span>{v}</span>" for v in values)
    return (f'<div style="width:440px;flex:none"><div class="scale">{steps}</div>'
            f'<div class="small muted" style="margin-top:6px;text-align:right">{note}</div></div>')


def line(icon, title, text, control):
    return (f'<div class="spread" style="gap:30px;border-top:1px solid #2b3f57;margin-top:14px;padding-top:12px">'
            f'<div class="row" style="gap:14px;flex:1">{m1["ic"](icon, m1["ACCENT"], 20)}<div><div style="font-weight:600">{title}</div>'
            f'<div class="small secondary" style="margin-top:3px;max-width:640px">{text}</div></div></div>{control}</div>')


STEPS = ["30", "50", "100", "200", "Sin límite"]
strip = m1["strip"](f'{m1["Q4"]} · UD-IQ2_M', band=line("chip", "Memoria extra", MEMORY, scale(["Nada", "1 GB", "2 GB", "4 GB", "8 GB"], "1 GB", "Recomendado: 1 GB"))
                    + line("steps", "Consultas del asistente", LIMIT, scale(STEPS, "30", "Al llegar, pregunta si sigue")))
b4 = m1["llm_card"](m1["B4"], desc=m1["B4_DESC"], file=m1["B4_FILE"], gpu=m1["B4_GPU"], bottom=m1["USE_BOTTOM"])
q4 = m1["llm_card"](m1["Q4"], on=True, recommended=True, desc=m1["Q4_DESC"], file=m1["Q4_FILE"], gpu=m1["Q4_GPU"], bottom=m1["ACTIVE_BOTTOM"])
m1["page"]("254-ajuste-A-en-modelos", m1["models_body"](strip, m1["llm_section"](q4 + b4 + m1["import_tile"]())), active="models", status="CrossVoice Clipper · Gestión global",
           tip="A: donde hoy está «Peticiones a internet», con otro nombre y para las dos cosas.")


def setting(title, text, control):
    return (f'<div class="spread" style="gap:30px;padding:15px 0;border-top:1px solid #26262b"><div style="flex:1"><div style="font-weight:600">{title}</div>'
            f'<div class="small secondary" style="margin-top:3px;max-width:720px">{text}</div></div>{control}</div>')


TOGGLE = '<span class="toggle"></span>'
AJUSTES = (f'<div class="eyebrow">GESTIÓN GLOBAL</div><h1 class="page-title" style="font-size:44px;margin:6px 0 4px">Ajustes</h1><p class="secondary" style="margin:0 0 18px">Valen para todos los proyectos.</p>'
           f'<div style="font-weight:600;margin-bottom:8px">Asistente</div><div class="panel" style="padding:2px 20px;border-color:#2b5a8a">'
           + setting("Consultas del asistente", LIMIT, scale(STEPS, "30", "Al llegar, pregunta si sigue")).replace("border-top:1px solid #26262b", "border-top:0") + '</div>'
           f'<div style="font-weight:600;margin:18px 0 8px">Procesado</div><div class="panel" style="padding:2px 20px">'
           + setting("Reducción de ruido", "Limpia la música y el ruido detrás de la voz.", TOGGLE).replace("border-top:1px solid #26262b", "border-top:0")
           + setting("Volumen igualado", "Deja todos los clips a un volumen parecido.", TOGGLE)
           + setting("Composición automática", "Compone frases para las categorías con pocos clips.", TOGGLE) + '</div>')
m1["page"]("254-ajuste-B-en-ajustes", AJUSTES, active="settings", status="CrossVoice Clipper · Gestión global",
           tip="B: en Ajustes, en un grupo nuevo «Asistente». Modelos se queda solo con la memoria.")


# ================================================================= 255 · the count in the panel
def req(state, kind, words, result, under=""):
    mark = {"ok": ic("check", OK, 15, 2.4), "now": '<span class="as-spin"></span>', "no": ic("alert", WARN, 15)}[state]
    u = f"<em>{under}</em>" if under else ""
    return f'<div class="wk-req {state}" style="grid-template-columns:18px 62px minmax(0,1fr) auto">{mark}<span class="k">{kind}</span><span class="w">{words}{u}</span><span class="r">{result}</span></div>'


STOP = f'<span class="link">{ic("stop", ACCENT, 13)}Parar</span>'


def looks(title, rows, count, extra="", icon="search", going=True, unit="consultas"):
    meter = f'<div class="wk-meter">{count[0]} de {count[1]} {unit}<span class="bar"><i style="width:{count[0] * 100 // count[1]}%"></i></span></div>' if isinstance(count, tuple) else f'<div class="cnt">{count}</div>'
    return card(f'<div class="ct">{ic(icon, ACCENT, 17)}<b>{title}</b><span class="grow"></span>{STOP if going else ""}</div>{meter}<div class="wk-list">{rows}</div>{extra}', "as-ask")


BIG = me("¿en qué capítulos gritan más y quién?")
ROWS = (req("ok", "Consulta", "Clips, personajes y archivos", "14 filas") + req("ok", "Consulta", "La plantilla y sus categorías", "18 filas") + req("ok", "Consulta", "Clips por archivo", "26 filas"))
GOING = ROWS + req("now", "Consulta", "Clips, categorías y archivos", "mirando…")
LAST = req("ok", "Consulta", "Clips por archivo", "26 filas") + req("ok", "Leer", "T1E04.mkv, 08:00–12:00", "31 frases") + req("ok", "Leer", "T1E05.mkv, 00:00–04:00", "28 frases")
FULL_Q = (f'<div class="wk-q"><b>He mirado 30 veces sin terminar. ¿Sigo?</b><div class="cs">Puedo responder con lo que he visto hasta ahora o mirar 30 veces más. El límite se cambia en Modelos.</div>'
          + buttons(btn("Responde con lo visto", "compact"), btn("Sigue, 30 más", "compact primary", "arrow")) + "</div>")
sheet("255-cuenta-A-cada-sitio-su-lista", "255 A · Cada sitio, su lista", "tus proyectos e internet llevan cada uno su lista y su cuenta, como hoy; sin límite no hay barra ni «de 30»",
      [mini("Con límite", BIG + looks("Mirando tu proyecto", GOING, (3, 30)), width=580), mini("Sin límite", BIG + looks("Mirando tu proyecto", GOING, "3 consultas"), width=580),
       mini("Al llegar al límite, en tu proyecto", BIG + looks("Mirando tu proyecto", LAST, (30, 30), FULL_Q, going=False), width=580)],
      "La pregunta del límite es la misma que ya hace al buscar en internet.")
BOTH = me("¿el actor de Data hace más voces en mis capítulos?")
WEB = req("ok", "Internet", "Lore (Star Trek)", "leída", "en.wikipedia.org") + req("now", "Internet", "Noonien Soong", "leyendo…", "en.wikipedia.org")
ONE = (f'<div class="wk-meter">Proyecto · 3 de 30<span class="bar"><i style="width:10%"></i></span></div>'
       f'<div class="wk-meter">Internet · 2 de 30<span class="bar"><i style="width:7%"></i></span></div>')
sheet("255-cuenta-B-una-lista-con-dos-cuentas", "255 B · Una lista con dos cuentas", "todo lo que mira va en una sola lista, con las dos cuentas arriba",
      [mini("Con límite", BOTH + card(f'<div class="ct">{ic("search", ACCENT, 17)}<b>Mirando</b><span class="grow"></span>{STOP}</div>{ONE}<div class="wk-list">{ROWS}{WEB}</div>', "as-ask"), AUTO, 580, "Star Trek TNG"),
       mini("Sin límite", BOTH + card(f'<div class="ct">{ic("search", ACCENT, 17)}<b>Mirando</b><span class="grow"></span>{STOP}</div><div class="cnt">3 consultas a tu proyecto · 2 a internet</div>'
                                      f'<div class="wk-list">{ROWS}{WEB}</div>', "as-ask"), AUTO, 580, "Star Trek TNG"),
       mini("Al llegar al límite, en tu proyecto", BIG + card(f'<div class="ct">{ic("search", ACCENT, 17)}<b>Mirando</b></div><div class="wk-meter">Proyecto · 30 de 30<span class="bar"><i style="width:100%"></i></span></div>'
                                                             f'<div class="wk-list">{LAST}</div>{FULL_Q}', "as-ask"), "", 580)],
      "Una sola lista: se ve en orden lo que ha mirado en cada sitio.")

# ================================================================= 256 · a category's definition
DEF_ASK = me("en la plantilla Game communication, escribe bien la definición de <code>insult</code>: que entren las burlas, pero no las amenazas")
NEW_TEXT = ('<div><div class="k">QUÉ ENTRA</div>El personaje se mete con alguien: le insulta, le llama algo feo o se ríe de lo mal que lo hace.</div>'
            '<div><div class="k">EJEMPLOS</div><ul><li>«Eres más lento que una puerta.»</li><li>«¿A eso lo llamas puntería?»</li><li>«Quita de ahí, inútil.»</li></ul></div>'
            '<div><div class="k">QUÉ NO ENTRA</div>Las amenazas de hacer daño, que son de <code>intimidate</code>.</div>')
OLD_TEXT = ('<div><div class="k">QUÉ ENTRA</div>El personaje insulta a alguien.</div><div><div class="k">EJEMPLOS</div><ul><li>«Idiota.»</li><li>«Eres un payaso.»</li></ul></div>'
            '<div><div class="k">QUÉ NO ENTRA</div>—</div>')
HEAD = f'<div class="ct">{ic("pen", ACCENT, 17)}<b>Cambiar la definición de <code>insult</code></b></div><div class="cs">En la plantilla «Game communication», que usan 2 proyectos.</div>'
NOTE = '<div class="cn">Los clips de <code>insult</code> ya publicados se quedan; los dudosos se pueden volver a clasificar. Se puede deshacer.</div>'
SAVE = buttons(btn("Cancelar", "compact"), btn("Guardar", "compact primary", "check"))
SAID = it("He escrito esto. Léelo antes de guardar; si algo no te encaja, dímelo y lo cambio.")
NEW_CAT = (me("añade una categoría para cuando piden munición") + it("Ninguna de las que trae Clipper encaja del todo, así que he escrito una.")
           + card(f'<div class="ct">{ic("plus", ACCENT, 17)}<b>Añadir <code>need_ammo</code></b></div><div class="cs">En la plantilla «Game communication», que usan 2 proyectos.</div>'
                  '<div class="df"><div><div class="k">QUÉ ENTRA</div>El personaje dice que se queda sin munición o pide que le den.</div>'
                  '<div><div class="k">EJEMPLOS</div><ul><li>«¡Me quedan dos balas!»</li><li>«¿Alguien tiene cargadores?»</li><li>«Estoy seco.»</li></ul></div>'
                  '<div><div class="k">QUÉ NO ENTRA</div>Avisar de que está recargando.</div></div><div class="cn">Se puede deshacer.</div>' + SAVE.replace("Guardar", "Añadir"), "as-ask"))
OLD_FOLD = f'<span class="link">{ic("chevr", ACCENT, 13)}Lo que dice ahora</span>'
sheet("256-definicion-A-el-texto-nuevo", "256 A · El texto nuevo", "la tarjeta enseña cómo queda; lo que dice ahora se despliega si lo quiero ver",
      [mini("Cambiar una definición", DEF_ASK + SAID + card(HEAD + f'<div class="df">{NEW_TEXT}</div>{OLD_FOLD}{NOTE}{SAVE}', "as-ask")), mini("Añadir una categoría con su texto", NEW_CAT)],
      "Nada se guarda hasta que pulsas. Se corrige hablando: «quita el tercer ejemplo».")
sheet("256-definicion-B-antes-y-despues", "256 B · Antes y después", "las dos versiones, una al lado de la otra",
      [mini("Cambiar una definición", DEF_ASK + SAID + card(HEAD + f'<div class="two"><div><div class="cn" style="margin-bottom:5px">Ahora</div><div class="df old">{OLD_TEXT}</div></div>'
                                                            f'<div><div class="cn" style="margin-bottom:5px">Así quedaría</div><div class="df">{NEW_TEXT}</div></div></div>{NOTE}{SAVE}', "as-ask")),
       mini("Añadir una categoría con su texto", NEW_CAT)],
      "En un panel estrecho van una debajo de la otra.")
EDIT = ('<div class="df"><div><div class="k">QUÉ ENTRA</div><div class="field" style="min-height:52px;font-size:13px;line-height:1.45;padding:7px 10px">El personaje se mete con alguien: le insulta, le llama algo feo o se ríe de lo mal que lo hace.</div></div>'
        '<div><div class="k">EJEMPLOS, UNO POR LÍNEA</div><div class="field" style="min-height:66px;font-size:13px;line-height:1.55;padding:7px 10px">Eres más lento que una puerta.<br>¿A eso lo llamas puntería?<br>Quita de ahí, inútil.</div></div>'
        '<div><div class="k">QUÉ NO ENTRA</div><div class="field" style="min-height:34px;font-size:13px;padding:7px 10px">Las amenazas de hacer daño, que son de intimidate.</div></div></div>')
sheet("256-definicion-C-se-corrige-en-la-tarjeta", "256 C · Se corrige en la tarjeta", "los textos salen en sus cuadros, para retocarlos a mano antes de guardar",
      [mini("Cambiar una definición", DEF_ASK + it("He escrito esto. Puedes retocarlo aquí mismo antes de guardar.") + card(HEAD + EDIT + OLD_FOLD + NOTE + SAVE, "as-ask")), mini("Añadir una categoría con su texto", NEW_CAT)],
      "También se corrige hablando.")

# ================================================================= 257 · phrases from the Compositor
COMP_ASK = me("compón frases de Kael pidiendo ayuda")
PHRASES = [("«Over here, I need backup now!»", "¡Aquí, necesito refuerzos ya! · 3 trozos", "9/10", True), ("«Somebody help me with this door.»", "Que alguien me ayude con esta puerta. · 2 trozos", "8/10", True),
           ("«Kael to the ship, come back for me.»", "Kael a la nave, volved a por mí. · 4 trozos", "6/10", False)]
C_CARD = card(f'<div class="ct">{ic("grid", ACCENT, 17)}<b>3 frases de Kael, montadas con sus palabras</b></div><div class="cs">Escúchalas y quita las que no. El número es la nota que les pone el modelo.</div>'
              f'<div class="cl">{"".join(clip_row(t, u, r, on) for t, u, r, on in PHRASES)}</div>'
              '<div class="cn">Van a la Biblioteca como dudosas y sin categoría, igual que desde el Compositor. Se puede deshacer.</div>'
              + buttons(btn("Cancelar", "compact"), btn("Más", "compact"), btn("Enviar 2 a la Biblioteca", "compact primary")), "as-ask")
sheet("257-componer-A-en-la-conversacion", "257 A · En la conversación", "las frases salen en una tarjeta, con ▶ para oírlas; las marcadas van a la Biblioteca",
      [mini("Mientras las compone", COMP_ASK + card(f'<div class="ct"><span class="as-spin"></span><b>Componiendo frases de Kael</b><span class="grow"></span>{STOP}</div><div class="cs">Ronda 2 de 3 · 1 frase buena. Si hay una extracción en marcha, espera en pausa y sigue sola después.</div>', "as-ask")),
       mini("Cuando están", COMP_ASK + it("Estas son. No las he oído: decides tú.") + C_CARD)],
      "Nada llega a la Biblioteca hasta que lo pides.")
sheet("257-componer-B-en-el-compositor", "257 B · En el Compositor", "la petición se hace en su página, y allí se escuchan y se envían",
      [mini("La tarjeta", COMP_ASK + card(f'<div class="ct">{ic("grid", ACCENT, 17)}<b>Pedir frases de Kael al Compositor</b></div><div class="cs">Se hace en el Compositor, con «pidiendo ayuda» ya escrito. Allí las escuchas, cambias los trozos y las envías a la Biblioteca.</div>'
                                         + buttons(btn("Cancelar", "compact"), btn("Componer allí", "compact primary", "arrow")), "as-ask")),
       mini("Cuando están", COMP_ASK + it("Hay 3 frases en el Compositor.") + go("Ir al Compositor"))],
      "La conversación no enseña las frases: están en su página.")

# ================================================================= 258 · the cards that follow the ones there are
DUP = me("duplica este proyecto con sus voces, pero sin los clips") + card(
    f'<div class="ct">{ic("copy", ACCENT, 17)}<b>Duplicar «{PROJECT}»</b></div><div class="kv"><span>Se llamará</span><b>{PROJECT} (copia)</b><span>Se copia</span><b>3 fuentes con sus 26 archivos, la plantilla y los ajustes, y 4 personajes con sus muestras</b>'
    '<span>No se copia</span><b>Los clips ni las exportaciones</b><span>Ocupa</span><b>0,8 GB; hay 212 GB libres</b></div><div class="cn">El proyecto de ahora no cambia.</div>'
    + buttons(btn("Cancelar", "compact"), btn("Duplicar", "compact primary")), "as-ask")
PROF = me("créame un perfil de exportación en mp3 a 192") + card(
    f'<div class="ct">{ic("export", ACCENT, 17)}<b>Crear el perfil «MP3 192»</b></div><div class="kv"><span>Destino</span><b>Una carpeta de audio</b><span>Formato</span><b>MP3 · 192 kbps · 48 kHz</b></div><div class="cn">Se puede deshacer.</div>'
    + buttons(btn("Cancelar", "compact"), btn("Crear", "compact primary")), "as-ask")
LIB = me("pasa la Biblioteca a D:\\Clipper") + card(
    f'<div class="ct">{ic("folder", ACCENT, 17)}<b>Mover la Biblioteca</b></div><div class="kv"><span>De</span><b>C:\\Clips\\Biblioteca</b><span>A</span><b>D:\\Clipper</b><span>Se mueve</span><b>6 proyectos · 48 GB</b>'
    '<span>He mirado</span><b><span class="ok">✓</span> hay 212 GB libres<br><span class="ok">✓</span> se puede escribir ahí<br><span class="ok">✓</span> ningún proyecto se llama igual que otro</b></div>'
    '<div class="cn">Se copia, se comprueba y después se quita de la carpeta de ahora. Para volver, se mueve otra vez. Siempre pregunta, también en «Revisión automática».</div>'
    + buttons(btn("Cancelar", "compact"), btn("Solo cambiar de carpeta", "compact"), btn("Mover", "compact primary")), "as-ask")
DEL = me("borra los clips de Kael que dicen «move»") + card(
    f'<div class="ct">{ic("trash", ERR, 17)}<b>Borrar 2 clips de «{PROJECT}»</b></div><div class="cs">Escúchalos aquí y quita los que no.</div><div class="cl">'
    + clip_row("«Move, move, move!»", "Kael · follow · dudoso", "1,2 s") + clip_row("«Move it, Bix!»", "Kael · follow · publicado, ya exportado", "0,9 s") + '</div>'
    '<div class="cs">Su audio va a la Papelera de reciclaje y la extracción no los vuelve a sacar. No se puede deshacer.</div>'
    + buttons(btn("Cancelar", "compact"), btn("Borrar 2 clips", "compact danger", "trash", ERR)), "as-del")
sheet("258-otras-tarjetas", "258 · Las demás tarjetas", "siguen las que ya hay: qué va a pasar, si se puede deshacer y los dos botones",
      [mini("Duplicar un proyecto", DUP, width=440), mini("Un perfil de exportación", PROF, width=440), mini("La carpeta de la Biblioteca", LIB, width=440), mini("Borrar clips", DEL, width=440)],
      "La roja nunca va dentro de un plan ni se hace sola: siempre una tarjeta aparte.")

# ================================================================= 259 · where an answer comes from
CODE_Q = me("¿cómo sabe Clipper que dos archivos son el mismo capítulo?")
SERIES_Q = me("¿quién interpreta a Data y a Lore, y quién los dobla al español?")


def files(*rows):
    return '<div class="from"><div class="h">' + ic("code", SECONDARY, 14) + "Del código de Clipper 1.1.0, el que tienes instalado</div>" + "".join(f'<div class="f"><span class="link">{f}</span><em>{t}</em></div>' for f, t in rows) + "</div>"


FILES = files(("TextRepeats.cs", "src/CrossVoiceClipper.Engine/Domain"), ("ClipperEngine.Repeats.cs", "src/CrossVoiceClipper.Engine/Application"))
CODE_A = it("Compara <b>lo que se dice</b> en cada archivo, no su nombre ni su audio: parte la transcripción en grupos de cinco palabras seguidas y mira cuántos comparten los dos. Si la mayor parte de uno está en el otro, "
            "te lo marca en Fuentes. Por eso no encuentra el mismo capítulo en otro idioma: las palabras son otras.") + FILES


def src(name):
    return f'<span class="src">{ic("globe", ACCENT, 11)}{name}</span>'


TIE = it('<div class="tie">En tu proyecto <b>Data</b> y <b>Lore</b> son dos personajes. Al tener la misma voz, Clipper dudará más entre ellos: dales más muestras a los dos y repasa sus dudosos.</div>')
SER_A = (it(f'A los dos los interpreta <b>Brent Spiner</b> {src("Wikipedia: Data")} {src("Wikipedia: Lore")}. También hace de Noonien Soong, su creador {src("Wikipedia: Noonien Soong")}.<br><br>'
            'No he encontrado quién los dobla al español en las páginas que he leído.') + TIE)
sheet("259-de-donde-sale-A-junto-a-cada-dato", "259 A · Junto a cada dato", "cada dato de internet lleva al lado su página; lo que sale del código de Clipper, sus archivos debajo",
      [mini("Sobre Clipper", CODE_Q + CODE_A), mini("Sobre la serie de un proyecto", SERIES_Q + SER_A, AUTO, context="Star Trek TNG")],
      "Lo que no encuentra lo dice; no lo completa de memoria.")
SER_B = (it('A los dos los interpreta <b>Brent Spiner</b><span class="num">1 2</span>. También hace de Noonien Soong, su creador<span class="num">3</span>.<br><br>No he encontrado quién los dobla al español en las páginas que he leído.')
         + TIE + '<div class="from"><div class="h">' + ic("globe", SECONDARY, 14) + "Páginas leídas</div>"
         + "".join(f'<div class="f"><span class="num" style="vertical-align:0">{n}</span><span class="link">{t}</span><em>en.wikipedia.org</em></div>' for n, t in ((1, "Data (Star Trek)"), (2, "Lore (Star Trek)"), (3, "Noonien Soong"))) + "</div>")
CODE_B = CODE_A.replace("los dos.", 'los dos<span class="num">1</span>.').replace("en Fuentes.", 'en Fuentes<span class="num">2</span>.').replace('<div class="f"><span class="link">TextRepeats', '<div class="f"><span class="num" style="vertical-align:0">1</span><span class="link">TextRepeats').replace(
    '<div class="f"><span class="link">ClipperEngine', '<div class="f"><span class="num" style="vertical-align:0">2</span><span class="link">ClipperEngine')
sheet("259-de-donde-sale-B-con-numeros", "259 B · Con números", "un número junto a cada dato y la lista debajo, igual para el código y para internet",
      [mini("Sobre Clipper", CODE_Q + CODE_B), mini("Sobre la serie de un proyecto", SERIES_Q + SER_B, AUTO, context="Star Trek TNG")],
      "El texto se lee más limpio; para saber de dónde sale algo hay que bajar a la lista.")

# ================================================================= 260 · names only a project holds
NAME_Q = me("¿hay algún actor que haga dos de mis personajes?")
NAMES = '<div style="line-height:2.1"><span class="nm">Data</span><span class="nm">Lore</span><span class="nm">Picard</span><span class="nm">Troi</span></div>'
SENT = '<div class="wk-out">' + ic("info", MUTED, 14) + "<span>No saldría nada más: ni el nombre del proyecto, ni archivos, ni frases, ni cuántos clips tienen.</span></div>"
NA = card(f'<div class="ct">{ic("globe", ACCENT, 17)}<b>Para buscarlo saldrían nombres de tu proyecto</b></div><div class="cs">Tú no los has escrito en la conversación: están en Voces.</div>{NAMES}{SENT}'
          + buttons(btn("No buscar", "compact"), btn("Buscar con estos nombres", "compact primary", "search")), "as-ask")
sheet("260-nombres-A-pregunta-y-los-ensena", "260 A · Pregunta y los enseña", "si hacen falta nombres que solo están en el proyecto, pregunta siempre, también con «Internet: automática», y enseña los nombres exactos",
      [mini("Antes de buscar", NAME_Q + NA, AUTO, context="Star Trek TNG"), mini("Si digo que no", NAME_Q + it("No he buscado nada. Con lo que hay en tu proyecto no puedo saber qué actor hace cada voz."), AUTO, context="Star Trek TNG")],
      "Lo que escribes tú sigue como hoy: con «Internet: automática» sale sin preguntar.")
sheet("260-nombres-B-solo-lo-que-escribo", "260 B · Solo lo que escribo yo", "como hoy: nunca sale un nombre que yo no haya escrito; me dice qué tendría que escribir",
      [mini("Lo que contesta", NAME_Q + it("Para eso tendría que buscar los nombres de tus personajes, y no los saco de tu equipo si no los escribes tú. Pregúntamelo con ellos; por ejemplo: «¿qué actor hace a Data y a Lore?»."), AUTO, context="Star Trek TNG"),
       mini("Cuando los escribo", me("¿qué actor hace a Data y a Lore en Star Trek?") + looks("Buscando en internet", req("ok", "Buscar", "«Data Star Trek actor»", "5 páginas", "en.wikipedia.org") + req("now", "Página", "Data (Star Trek)", "leyendo…", "en.wikipedia.org"), (2, 30), icon="shield"), AUTO, context="Star Trek TNG")],
      "Nada del proyecto sale nunca, a cambio de escribir los nombres.")
