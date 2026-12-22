"""M6.2 (D272–D274): wiki pages and searches for a template. The internet's permission in the assistant's menu, the template's one question, the requests as the model
searches and reads (221 A), refusals with «Pegar el texto», the draft's pages, and the diagnostics' line.
Adds them to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/m62_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- diagnostics and errors
    "Event.assistant.web": ("A request to a wiki: {kind} at {site}, {outcome}", "Una petición a una wiki: {kind} en {site}, {outcome}"),
    "Error.assistant.not_ready.internetOff.Help": ("The internet is switched off in the assistant's menu.", "Internet está desactivado en el menú del asistente."),
    "Error.assistant.not_ready.writing.Help": ("Wait until it is written.", "Espera a que esté escrito."),
    "Error.assistant.not_ready.nothing.Help": ("Nothing is marked to go in it yet.", "Todavía no hay nada marcado para que entre."),
    # ---------------------------------------------------------------- the menu (198, 220)
    "Assistant.Internet.Title": ("Internet, to search wikis", "Internet, para buscar en wikis"),
    "Assistant.Internet.off": ("Off", "Desactivado"),
    "Assistant.Internet.off.Text": ("Nothing leaves your PC", "Nada sale de tu equipo"),
    "Assistant.Internet.ask": ("Ask every time", "Preguntar cada vez"),
    "Assistant.Internet.ask.Text": ("It asks you once for each template before it searches", "Te pregunta una vez para cada plantilla antes de buscar"),
    "Assistant.Internet.auto": ("Automatic review", "Revisión automática"),
    "Assistant.Internet.auto.Text": ("Clipper checks each request; it ends with the draft", "Clipper comprueba cada petición; acaba con el borrador"),
    "Assistant.Internet.Chip": ("Internet: automatic", "Internet: automática"),
    "Assistant.Internet.Chip.Tooltip": ("Automatic review of the internet lasts for one template, until its draft", "La revisión automática de internet dura una plantilla, hasta su borrador"),
    # ---------------------------------------------------------------- what the assistant says
    "Assistant.Web.Off": ("The internet is switched off, so nothing leaves your PC. You can paste the page's text, or change the internet's permission in the menu below.",
                          "Internet está desactivado, así que no sale nada de tu equipo. Puedes pegar el texto de la página, o cambiar el permiso de Internet en el menú de abajo."),
    "Assistant.Web.Search.Ask": ("I can look for it in the wikis Clipper may read.", "Puedo buscarlo en las wikis que Clipper puede leer."),
    "Assistant.Web.Search.Auto": ("I'll look for it in the wikis and leave you the draft to review. Only the searches' words and the pages' names go out; nothing of your projects.",
                                  "Lo busco en las wikis y te dejo el borrador para revisar. Solo salen las palabras de las búsquedas y los nombres de las páginas; nada de tus proyectos."),
    "Assistant.Web.Nothing": ("I found no page with their lines in the wikis. You can paste a page's text.", "No he encontrado en las wikis una página con sus frases. Puedes pegar el texto de una página."),
    "Assistant.Web.Unread": ("The model did not write the categories it read, so there is no draft. You can ask again, or paste a page's text.",
                             "El modelo no ha escrito las categorías que ha leído, así que no hay borrador. Puedes pedirlo otra vez o pegar el texto de una página."),
    "Assistant.Web.ModelFailed": ("The language model could not be loaded, so the draft was not written.", "No se pudo cargar el modelo de lenguaje, así que el borrador no se ha escrito."),
    # ---------------------------------------------------------------- how a request ended
    "Assistant.Web.Found.One": ("1 page", "1 página"),
    "Assistant.Web.Found.Other": ("{count} pages", "{count} páginas"),
    "Assistant.Web.Page.Whole": ("read whole", "leída entera"),
    "Assistant.Web.Page.Parts": ("{read} of {parts} parts read", "{read} de {parts} partes leídas"),
    "Assistant.Web.Refused": ("{site} does not let a program read it: it said no. It is not tried again for this template.",
                              "{site} no deja que un programa la lea: ha dicho que no. No se vuelve a intentar con esta plantilla."),
    "Assistant.Web.Refused.Before": ("{site} already said no to this template, so it is not asked again.", "{site} ya ha dicho que no a esta plantilla, así que no se le pregunta otra vez."),
    "Assistant.Web.NotListed": ("{site} is not on the list of wikis Clipper may read: its rules do not let a program read it. Open it in your browser, copy its text and paste it here.",
                                "{site} no está en la lista de wikis que Clipper puede leer: sus normas no dejan que un programa la lea. Ábrela en tu navegador, copia el texto y pégalo aquí."),
    "Assistant.Web.NotListed.Model": ("not on Clipper's list: nothing was sent", "no está en la lista de Clipper: no se ha enviado nada"),
    "Assistant.Web.Local": ("{site} pointed to an address on your PC or your network, so Clipper did not connect.", "{site} apuntaba a una dirección de tu equipo o de tu red, así que Clipper no se ha conectado."),
    "Assistant.Web.OffSite": ("{site} sent the request to another site, so Clipper did not follow it.", "{site} mandaba la petición a otro sitio, así que Clipper no la ha seguido."),
    "Assistant.Web.NotHttps": ("{site} did not answer over a secure connection, so nothing was sent.", "{site} no respondía con una conexión segura, así que no se ha enviado nada."),
    "Assistant.Web.Missing.Wiki": ("The wiki did not find it.", "La wiki no lo ha encontrado."),
    "Assistant.Web.Missing.Page": ("That page is not on the wiki.", "Esa página no está en la wiki."),
    "Assistant.Web.Timeout": ("The wiki did not answer within 10 seconds.", "La wiki no ha respondido en 10 segundos."),
    "Assistant.Web.TooLarge": ("The page is larger than 2 MB, so it was not read.", "La página ocupa más de 2 MB, así que no se ha leído."),
    "Assistant.Web.Failed": ("The wiki could not be read now.", "No se ha podido leer la wiki ahora."),
    # ---------------------------------------------------------------- the template's one question (D273)
    "Assistant.Web.Ask.Search": ("Do I search the wikis for this template?", "¿Lo busco en las wikis para esta plantilla?"),
    "Assistant.Web.Ask.Out": ("Only the searches' words and the pages' names would leave your PC, with Clipper's name and its public page; nothing of your projects or your PC.",
                              "Solo saldrían las palabras de las búsquedas y los nombres de las páginas, con el nombre de Clipper y su página; nada de tus proyectos ni de tu equipo."),
    "Assistant.Web.Skipped": ("Nothing went out. You can paste the page's text.", "No ha salido nada. Puedes pegar el texto de la página."),
    "Assistant.Web.Card.Licence": ("text {licence}", "texto {licence}"),
    "Assistant.Web.Button.Search": ("Search", "Buscar"),
    "Assistant.Web.Button.Skip": ("Don't search", "No buscar"),
    "Assistant.Web.Button.Stop": ("Stop", "Parar"),
    "Assistant.Web.Button.Paste": ("Paste the text", "Pegar el texto"),
    "Assistant.Web.Button.Open": ("Open in the browser", "Abrir en el navegador"),
    "Assistant.Web.Paste.Hint": ("Paste the page's text in the box (Ctrl + V) and say what you want.", "Pega el texto de la página en el cuadro (Ctrl + V) y di qué quieres."),
    # ---------------------------------------------------------------- the requests as they go (221 A, D274)
    "Assistant.Web.Auto.Title": ("Searching wikis", "Buscando en wikis"),
    "Assistant.Web.Auto.Done": ("Searched wikis", "Búsqueda en wikis"),
    "Assistant.Web.Auto.Count": ("{used} of {most} requests", "{used} de {most} peticiones"),
    "Assistant.Web.Auto.Rules": ("It reads each page whole and chooses the situations itself. Clipper checks each request: only wikis of its list and of wiki.gg, {most} for a template.",
                                 "Lee cada página entera y elige él las situaciones. Clipper comprueba cada petición: solo wikis de su lista y de wiki.gg, {most} por plantilla."),
    "Assistant.Web.Kind.search": ("Search", "Búsqueda"),
    "Assistant.Web.Kind.page": ("Page", "Página"),
    "Assistant.Web.Going.search": ("searching…", "buscando…"),
    "Assistant.Web.Going.page": ("reading…", "leyendo…"),
    "Assistant.Web.Row.Think": ("Thinks", "Piensa"),
    "Assistant.Web.Row.Think.Text": ("what to search or read", "qué buscar o leer"),
    "Assistant.Web.Row.Write": ("Writes", "Escribe"),
    "Assistant.Web.Row.Write.Text": ("the draft with what it read", "el borrador con lo que ha leído"),
    "Assistant.Web.Going.think": ("thinking…", "pensando…"),
    "Assistant.Web.Going.write": ("writing…", "escribiendo…"),
    "Assistant.Web.State.Stopped": ("stopped", "parada"),
    "Assistant.Web.Refused.Title": ("This wiki does not let a program read it", "Esta wiki no deja que un programa la lea"),
    # ---------------------------------------------------------------- the draft's pages (220)
    "Assistant.Draft.Pages": ("From {pages} · {wiki} · {licence}", "De {pages} · {wiki} · {licence}"),
}


# Keys of earlier drafts of this part that no screen uses any more: the first drafts', and the fixed way's (results, sections, marks, «Leer», a rule's question; D274).
REMOVED = ["Assistant.Web.Card.Search", "Assistant.Web.Card.Page", "Assistant.Web.Card.Count", "Assistant.Web.Card.Out", "Assistant.Web.Card.Words", "Assistant.Web.Button.SkipPage",
           "Assistant.Web.NoWiki", "Assistant.Web.Page.Ask", "Assistant.Web.Page.Auto", "Assistant.Web.NonePicked", "Assistant.Web.Sections.One", "Assistant.Web.Sections.Other",
           "Assistant.Web.Ask.Most", "Assistant.Web.Ask.Searches", "Assistant.Web.Ask.Pages", "Assistant.Web.Ask.Long", "Assistant.Web.Ask.Page", "Assistant.Web.Button.No",
           "Assistant.Web.Button.Read", "Assistant.Web.Button.ReadPage", "Assistant.Web.Button.WriteNow", "Assistant.Web.Button.Write.One", "Assistant.Web.Button.Write.Other",
           "Assistant.Web.Results.One", "Assistant.Web.Results.Other", "Assistant.Web.Results.Note", "Assistant.Web.Searched", "Assistant.Web.Hit.Read", "Assistant.Web.Page.Marked",
           "Assistant.Web.Section.Lines.One", "Assistant.Web.Section.Lines.Other", "Assistant.Web.Section.None", "Assistant.Web.Section.First", "Assistant.Web.Sections.Copy",
           "Assistant.Web.Writing", "Assistant.Web.Auto.Kinds", "Assistant.Web.State.Skipped"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key in REMOVED:
        text, n = re.subn(r'[ \t]*<data name="' + re.escape(key) + r'" xml:space="preserve"><value>.*?</value></data>\r?\n', "", text, flags=re.S)
        changed += n
    for key, values in TEXT.items():
        value = escape(values[index])
        if f'name="{key}"' in text:
            pattern = r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>)(.*?)(</value></data>)'
            match = re.search(pattern, text, flags=re.S)
            if match and match.group(2) != value:
                text = text[:match.start(2)] + value + text[match.end(2):]
                changed += 1
            continue
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines) + changed


if __name__ == "__main__":
    print("Strings.resx changed:", add("Strings.resx", 0))
    print("Strings.es.resx changed:", add("Strings.es.resx", 1))
