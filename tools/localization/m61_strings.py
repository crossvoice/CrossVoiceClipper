"""M6.1 (D255): a template from a pasted list, drafted and reviewed in the assistant's panel (197 A, 207-210). Adds its texts to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/m61_strings.py
A key already present takes the value written here. Running it again changes nothing. The web client's catalogs are generated from
these (`CrossVoiceClipper.Tests --generate-web`). The file is UTF-8 on purpose: localized text never goes through a shell's code page.

The Engine chooses the keys of `Assistant.Draft` that it says (ClipperEngine.AssistantDraft.cs); the rest are the clients'. «.One» and «.Other» are the
counted forms, with {count}.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- the pasted text, in the box and in the question
    "Assistant.Pasted.One": ("Pasted text · 1 line", "Texto pegado · 1 línea"),
    "Assistant.Pasted.Other": ("Pasted text · {count} lines", "Texto pegado · {count} líneas"),
    "Assistant.Pasted.Show": ("See", "Ver"),
    "Assistant.Pasted.Hide": ("Hide", "Ocultar"),
    "Assistant.Pasted.Remove": ("Remove the pasted text", "Quitar el texto pegado"),
    "Assistant.Pasted.Hint": ("If it is a list for a template, a few words for each name help it get them right: “retreat: tells the others to fall back”. You do not have to.",
                              "Si es una lista para una plantilla, con unas palabras en cada nombre acierta más: «retirada: pide a los demás que se replieguen». No hace falta."),
    "Assistant.Pasted.TooLong": ("The pasted text is {count} characters over the limit", "Al texto pegado le sobran {count} caracteres"),
    "Assistant.State.Listing": ("Reading the list…", "Leyendo la lista…"),
    "Assistant.Empty.Example8": ("Make me a template from a list", "Hazme una plantilla con una lista"),
    # ---------------------------------------------------------------- what the assistant says of a draft
    "Assistant.Draft.Name": ("New template", "Plantilla nueva"),
    "Assistant.Draft.Found.One": ("{categories} categories come out of it. Clipper already has a suggestion for {known}; I write the other one.", "Salen {categories} categorías. Para {known} ya hay una sugerencia de Clipper; la otra la escribo yo."),
    "Assistant.Draft.Found.Other": ("{categories} categories come out of it. Clipper already has a suggestion for {known}; I write the other {count}.", "Salen {categories} categorías. Para {known} ya hay una sugerencia de Clipper; las otras {count} las escribo yo."),
    "Error.assistant.not_ready.noModels.Help": ("It needs a language model: download one in Models.", "Hace falta un modelo de lenguaje: descárgalo en Modelos."),
    "Assistant.Draft.Found.New.One": ("1 category comes out of it, and I write it.", "Sale 1 categoría, y la escribo yo."),
    "Assistant.Draft.Found.New.Other": ("{count} categories come out of it, and I write them.", "Salen {count} categorías, y las escribo yo."),
    "Assistant.Draft.Found.Known.One": ("1 category comes out of it, and Clipper already has a suggestion for it.", "Sale 1 categoría, y ya hay una sugerencia de Clipper para ella."),
    "Assistant.Draft.Found.Known.Other": ("{count} categories come out of it, and Clipper already has a suggestion for all of them.", "Salen {count} categorías, y para todas hay ya una sugerencia de Clipper."),
    "Assistant.Draft.None": ("I find no categories in that. Paste a list of the kinds of phrase or sound you want, one per line.", "Ahí no encuentro categorías. Pega una lista con los tipos de frase o de sonido que quieras, uno por línea."),
    "Assistant.Draft.Already": ("There is already a draft, “{name}”. Create it or discard it first, and then ask me for this one again.", "Ya hay un borrador, «{name}». Créalo o descártalo antes, y luego pídeme este otra vez."),
    "Assistant.Draft.Kept": ("This draft was waiting for you. It is not a template until you create it.", "Este borrador te estaba esperando. No es una plantilla hasta que la crees."),
    "Assistant.Draft.Did.Title": ("The draft is now called “{name}”.", "El borrador se llama ahora «{name}»."),
    "Assistant.Draft.Did.Off": ("I have left {name} out. It is still in the list, unticked.", "He quitado {name}. Sigue en la lista, sin marcar."),
    "Assistant.Draft.Did.On": ("{name} is back in.", "{name} vuelve a estar marcada."),
    "Assistant.Draft.Did.Rename": ("{from} is now called {to}.", "{from} se llama ahora {to}."),
    "Assistant.Draft.Did.Rewrite": ("I am writing {name} again.", "Escribo otra vez {name}."),
    "Assistant.Draft.Did.Join": ("Joined in {name}: {names}. They are still in the list, unticked.", "Juntadas en {name}: {names}. Siguen en la lista, sin marcar."),
    "Assistant.Draft.Did.Add": ("I have added {name}.", "He añadido {name}."),
    "Assistant.Draft.Did.Full": ("The draft is full: no more categories fit.", "El borrador está lleno: no caben más categorías."),
    "Assistant.Draft.Did.Create.One": ("Press “Create template” when it is as you want it: it would have 1 category.", "Pulsa «Crear plantilla» cuando esté a tu gusto: tendría 1 categoría."),
    "Assistant.Draft.Did.Create.Other": ("Press “Create template” when it is as you want it: it would have {count} categories.", "Pulsa «Crear plantilla» cuando esté a tu gusto: tendría {count} categorías."),
    "Assistant.Draft.Did.Discard": ("If you do not want it, press “Discard”.", "Si no lo quieres, pulsa «Descartar»."),
    "Assistant.Draft.Created.One": ("Template “{name}” created with 1 category", "Plantilla «{name}» creada con 1 categoría"),
    "Assistant.Draft.Created.Other": ("Template “{name}” created with {count} categories", "Plantilla «{name}» creada con {count} categorías"),
    "Assistant.Draft.Discarded": ("Draft “{name}” discarded", "Borrador «{name}» descartado"),
    # ---------------------------------------------------------------- the draft's card
    "Assistant.Draft.Tag": ("Draft", "Borrador"),
    "Assistant.Draft.Rename": ("Change the template's name", "Cambiar el nombre de la plantilla"),
    "Assistant.Draft.Marked": ("{on} of {total} ticked", "{on} de {total} marcadas"),
    "Assistant.Draft.Looks.One": ("1 worth a look", "1 por mirar"),
    "Assistant.Draft.Looks.Other": ("{count} worth a look", "{count} por mirar"),
    "Assistant.Draft.Writing": ("Writing · {at} of {total}", "Escribiendo · {at} de {total}"),
    "Assistant.Draft.Stop": ("Stop", "Parar"),
    "Assistant.Draft.State.Waiting": ("Waiting its turn", "Esperando su turno"),
    "Assistant.Draft.State.Writing": ("Writing…", "Escribiendo…"),
    "Assistant.Draft.State.Left": ("Not written", "Sin escribir"),
    "Assistant.Draft.Words": ("Not quite? Say in a few words what it is", "¿No es eso? Di con unas palabras qué es"),
    "Assistant.Draft.Words.Example": ("tells the others to fall back", "pide a los demás que se replieguen"),
    "Assistant.Draft.Again": ("Write it again", "Escribir otra vez"),
    "Assistant.Draft.WriteLeft.One": ("Write the missing one", "Escribir la que falta"),
    "Assistant.Draft.WriteLeft.Other": ("Write the {count} missing", "Escribir las {count} que faltan"),
    "Assistant.Draft.Discard": ("Discard", "Descartar"),
    "Assistant.Draft.Create": ("Create template", "Crear plantilla"),
    "Assistant.Draft.CreateWith": ("Create template with {count}", "Crear plantilla con {count}"),
    "Assistant.Draft.Stopped.load": ("The language model could not be loaded. Models says why.", "No se ha podido cargar el modelo de lenguaje. En Modelos verás por qué."),
    "Assistant.Draft.Stopped.other": ("The model stopped answering, so some are not written.", "El modelo ha dejado de responder, así que faltan algunas por escribir."),
    # ---------------------------------------------------------------- where a category comes from, and what is worth a look
    "Assistant.Draft.From.Suggestion": ("Clipper's suggestion “{name}”", "Sugerencia de Clipper «{name}»"),
    "Assistant.Draft.From.Model": ("Written by {model}", "Escrita por {model}"),
    "Assistant.Draft.From.Own": ("With your own text", "Con tu texto"),
    "Assistant.Draft.Look.Failed": ("The model could not write it. Try again, or write it yourself.", "El modelo no ha podido escribirla. Prueba otra vez, o escríbela tú."),
    "Assistant.Draft.Look.Renamed": ("Your list says “{listed}”. I have changed the name because it is also the exported files': 40 characters at most, none that a file cannot have, and no two the same.",
                                     "En tu lista pone «{listed}». He cambiado el nombre porque es también el de los archivos exportados: 40 caracteres como mucho, ninguno que un archivo no admita y ninguno repetido."),
    "Assistant.Draft.Look.NoSound": ("It is a sound, but it does not say which one. Without that, Clipper finds none.", "Es un sonido, pero falta decir cuál. Sin eso, Clipper no encuentra ninguno."),
    "Assistant.Draft.Look.Near": ("It is very like {name}: a phrase could fall in either. Change one of them, or untick the one you do not need.", "Se parece mucho a {name}: una frase podría caer en cualquiera de las dos. Cambia una, o quita la marca de la que sobre."),
    "Assistant.Draft.Note.More": ("Your list has more: only the first {max} fit in a draft.", "Tu lista tiene más: en un borrador solo caben las {max} primeras."),
    "Assistant.Draft.Note.Extraction": ("The extraction is paused while it writes, and goes on by itself afterwards.", "La extracción está en pausa mientras escribe, y sigue sola al terminar."),
    "Assistant.Draft.Note.Model": ("{model} writes them. {better} writes better, above all in Spanish.", "Las escribe {model}. {better} escribe mejor, sobre todo en español."),
    # ---------------------------------------------------------------- the incidents and the tip
    "Event.assistant.drafted": ("A template's draft: {written} categories written, {failed} not", "Borrador de una plantilla: {written} categorías escritas, {failed} no"),
    "Tip.Assistant.Template": ("Paste a list in the assistant and ask it for a template: it drafts it and you review it.", "Pega una lista en el asistente y pídele una plantilla: hace el borrador y tú lo revisas."),
}
# What M6.1 can do now is no longer said to be impossible.
GONE = ["Assistant.Cannot.PastedList"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = []
    changed = 0
    for key in GONE:
        text, count = re.subn(r'[ \t]*<data name="' + re.escape(key) + r'".*?</data>\r?\n', "", text, flags=re.S)
        changed += count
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
