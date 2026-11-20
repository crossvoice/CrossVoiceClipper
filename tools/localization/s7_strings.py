"""Adds slice S7's interface text to the Desktop's catalogs (D10).

Run from the repository root: python -I tools/localization/s7_strings.py
Keys already present are left as they are, except the ones in CHANGED, whose text is replaced; the keys in REMOVED
(the read-only Library's note) are taken out. Running it again changes nothing. The file is UTF-8 on purpose:
localized text never goes through a shell's code page.
"""

import re
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[2]
CATALOGS = ROOT / "src" / "CrossVoiceClipper.Desktop" / "Localization"

# key: (English, Spanish)
TEXT = {
    # ---------------------------------------------------------------- errors (typed codes)
    "Error.clip.edit_invalid.Title": ("The change couldn't be saved", "No se pudo guardar el cambio"),
    "Error.clip.edit_invalid.Help": ("Check the edges, the fragments and their character and category; each piece needs at least 0.12 s and fits the duration limit.",
                                     "Revisa los bordes, los fragmentos y su personaje y categoría; cada trozo necesita al menos 0,12 s y cabe en la duración máxima."),
    "Error.clip.changed.Title": ("The clip changed meanwhile", "El clip cambió mientras tanto"),
    "Error.clip.changed.Help": ("Another change, an extraction or a reclassification touched it. The list has been updated; discard your changes and look again.",
                                "Otro cambio, una extracción o una reclasificación lo tocó. La lista se ha actualizado; descarta tus cambios y míralo de nuevo."),
    "Error.clip.undo_unavailable.Title": ("There is nothing to undo", "No hay nada que deshacer"),
    "Error.clip.undo_unavailable.Help": ("This clip has no saved change left, or a later change of one of its pieces must be undone first.",
                                         "Este clip no tiene más cambios guardados, o antes hay que deshacer un cambio posterior de uno de sus trozos."),

    # ---------------------------------------------------------------- diagnostics events
    "Event.clip.edited": ("Clip saved from the Library", "Clip guardado desde la Biblioteca"),
    "Event.clip.rejected": ("Clip rejected", "Clip rechazado"),
    "Event.clip.recovered": ("Clip recovered", "Clip recuperado"),
    "Event.clip.undone": ("A change of a clip was undone", "Se deshizo un cambio de un clip"),
    "Event.clip.library_reextracted": ("A whole Library is being extracted again", "Se vuelve a extraer toda una Biblioteca"),
    "Event.clip.reclassify_requested": ("Reclassification of pending clips requested", "Se pidió reclasificar los pendientes"),
    "Event.clip.reclassify_done": ("Pending clips reclassified", "Pendientes reclasificados"),

    # ---------------------------------------------------------------- shell
    "Tip.14": ("Drag the blue edges to trim a clip; «With context» lets you lengthen it.",
               "Arrastra los bordes azules para recortar un clip; «Con contexto» deja alargarlo."),
    "Tip.15": ("Every change in the Library can be undone, even another day.",
               "Cada cambio en la Biblioteca se puede deshacer, también otro día."),

    # ---------------------------------------------------------------- Library (71 A)
    "Clips.State.Rejected": ("✕ Rejected", "✕ Rechazado"),
    "Clips.Filter.Rejected": ("Rejected {count}", "Rechazados {count}"),
    "Clips.Reviewed": ("· reviewed", "· revisado"),
    "Clips.Search": ("Search the text or the translation", "Buscar en el texto o la traducción"),
    "Clips.SearchAll": ("Search in all", "Buscar en todos"),
    "Clips.Divider": ("Drag to make the table or the editor wider", "Arrastra para ensanchar la tabla o el editor"),
    "Clips.Menu.Reclassify": ("Reclassify the pending clips…", "Reclasificar los pendientes…"),
    "Clips.Menu.Reextract": ("Extract the whole Library again…", "Volver a extraer toda la Biblioteca…"),

    # ---------------------------------------------------------------- the editor (71 A, 72, 73)
    "Clips.Edit.ClipView": ("Clip", "Clip"),
    "Clips.Edit.ContextView": ("With context", "Con contexto"),
    "Clips.Edit.MoreBefore": ("Add 5 s before", "Añadir 5 s antes"),
    "Clips.Edit.MoreAfter": ("Add 5 s after", "Añadir 5 s después"),
    "Clips.Edit.Listen": ("Listen", "Escuchar"),
    "Clips.Edit.Split": ("Split here", "Dividir aquí"),
    "Clips.Edit.SplitHelp": ("Puts a cut mark at the playhead; drag a mark to move it, right-click it to remove it.",
                             "Pone una marca de corte en el cursor; arrastra una marca para moverla y haz clic derecho para quitarla."),
    "Clips.Edit.ClearCuts": ("Remove the cuts", "Quitar los cortes"),
    "Clips.Edit.Join": ("Join with the next", "Unir con el siguiente"),
    "Clips.Edit.Unjoin": ("Separate again", "Volver a separar"),
    "Clips.Edit.UnjoinHelp": ("The next clip stays as it was.", "El clip siguiente se queda como estaba."),
    "Clips.Edit.JoinHelp": ("Joins {text}, the next clip of this source.", "Une {text}, el clip siguiente de esta fuente."),
    "Clips.Edit.JoinGap": ("The next clip starts {seconds} s later; only clips at most 1.5 s apart can be joined.",
                           "El clip siguiente empieza {seconds} s después; solo se unen clips a 1,5 s o menos."),
    "Clips.Edit.JoinVoice": ("The next clip is another character's.", "El clip siguiente es de otro personaje."),
    "Clips.Edit.JoinKind": ("The next clip is not the same kind (a phrase and a sound).", "El clip siguiente no es del mismo tipo (una frase y un sonido)."),
    "Clips.Edit.JoinLong": ("Together they would pass the duration limit.", "Juntos pasarían de la duración máxima."),
    "Clips.Edit.JoinNone": ("There is no next clip in this source.", "No hay un clip siguiente en esta fuente."),
    "Clips.Edit.Joined": ("Joined with {text}.", "Unido con {text}."),
    "Clips.Edit.Undo": ("Undo", "Deshacer"),
    "Clips.Edit.UndoCount": ("Undo ({count})", "Deshacer ({count})"),
    "Clips.Edit.Time": ("{at} / {length} s", "{at} / {length} s"),
    "Clips.Edit.Fragment": ("Fragment {n}", "Fragmento {n}"),
    "Clips.Edit.Fragments": ("Fragments of this clip", "Fragmentos de este clip"),
    "Clips.Edit.ChooseWho": ("Choose who it is", "Elige de quién es"),
    "Clips.Edit.ChooseCategory": ("Choose a category", "Elige una categoría"),
    "Clips.Edit.HintWho": ("Choose the character to approve it", "Elige el personaje para aprobarlo"),
    "Clips.Edit.HintVoice": ("Choose the character", "Elige el personaje"),
    "Clips.Edit.HintCategory": ("Choose the category", "Elige la categoría"),
    "Clips.Edit.HintTooLong": ("A fragment passes {seconds} s", "Un fragmento pasa de {seconds} s"),
    "Clips.Edit.ApproveNext": ("Approve and next", "Aprobar y siguiente"),
    "Clips.Edit.ApproveFragments": ("Approve the {count} fragments", "Aprobar los {count} fragmentos"),
    "Clips.Edit.SaveChanges": ("Save changes", "Guardar cambios"),
    "Clips.Edit.Recover": ("Recover", "Recuperar"),
    "Clips.Edit.Skip": ("Skip", "Saltar"),
    "Clips.Edit.Reject": ("Reject", "Rechazar"),
    "Clips.Edit.Saving": ("Saving…", "Guardando…"),
    "Clips.Edit.SavingCleaning": ("Saving and cleaning the noise again on the graphics card…", "Guardando y limpiando el ruido otra vez en la tarjeta gráfica…"),
    "Clips.Edit.KeptHere": ("Your changes are still here.", "Tus cambios siguen aquí."),
    "Clips.Edit.Retry": ("Retry", "Reintentar"),
    "Clips.Edit.Discard": ("Discard the changes", "Descartar los cambios"),
    "Clips.Edit.ReviewedByYou": ("Reviewed by you", "Revisado por ti"),
    "Clips.Edit.RejectedByYou": ("Rejected by you", "Rechazado por ti"),
    "Clips.Edit.OtherModel": ("Classified with {model}, an earlier model", "Clasificado con {model}, un modelo anterior"),
    "Clips.Edit.ClassifiedBy": ("Classified by {model}", "Clasificado por {model}"),
    "Clips.Edit.DetectedBySounds": ("Detected by the sound model", "Detectado por el modelo de sonidos"),

    # ---------------------------------------------------------------- categories (D114)
    "Category.Editor.MultiSentence": ("Can span several sentences", "Puede ocupar varias oraciones"),
    "Category.Editor.MultiSentenceHint": ("For quotes and long lines: consecutive sentences of the same character with short pauses are classified together.",
                                          "Para citas y frases largas: las oraciones seguidas del mismo personaje con pausas cortas se clasifican juntas."),

    # ---------------------------------------------------------------- notices after a decision
    "Clips.Notice.Approved": ("Clip approved.", "Clip aprobado."),
    "Clips.Notice.Saved": ("Changes saved.", "Cambios guardados."),
    "Clips.Notice.Split": ("Clip split into fragments.", "Clip dividido en fragmentos."),
    "Clips.Notice.Joined": ("Clips joined.", "Clips unidos."),
    "Clips.Notice.Rejected": ("Clip rejected.", "Clip rechazado."),
    "Clips.Notice.Recovered": ("Clip recovered: it is pending again.", "Clip recuperado: vuelve a estar pendiente."),
    "Clips.Notice.Undone": ("Change undone.", "Cambio deshecho."),

    # ---------------------------------------------------------------- leaving a draft (D112 point 11)
    "Clips.Discard.Caption": ("Library", "Biblioteca"),
    "Clips.Discard.Question": ("Discard the changes of this clip?", "¿Descartar los cambios de este clip?"),
    "Clips.Discard.Consequence": ("Edges, cuts, a join or choices you haven't saved are lost.", "Se pierden los bordes, cortes, uniones o elecciones que no has guardado."),
    "Clips.Discard.Action": ("Discard", "Descartar"),
    "Clips.Discard.Keep": ("Keep editing", "Seguir editando"),

    # ---------------------------------------------------------------- reclassification (D22)
    "Clips.Due.Model": ("{count} pending clips were classified with {models}. The active model is {active}.",
                        "{count} pendientes se clasificaron con {models}. El modelo activo es {active}."),
    "Clips.Due.Category": ("{count} pending clips were classified with an older text of {categories}.",
                           "{count} pendientes se clasificaron con un texto anterior de {categories}."),
    "Clips.Due.Running": ("Reclassifying {done} of {total}…", "Reclasificando {done} de {total}…"),
    "Clips.Due.Action": ("Reclassify", "Reclasificar"),
    "Clips.Reclassify.Caption": ("Library", "Biblioteca"),
    "Clips.Reclassify.Question": ("Reclassify {count} pending clips?", "¿Reclasificar {count} pendientes?"),
    "Clips.Reclassify.Model": ("They were classified with {models}. They are classified again with {active}, with the same edges and character. The ones confirmed publish by themselves; the rest stay pending with their new reason. The ones you reviewed are not touched.",
                               "Se clasificaron con {models}. Se vuelven a clasificar con {active}, con sus mismos bordes y personaje. Los que se confirmen se publican solos; los demás siguen pendientes con su nuevo motivo. Los que revisaste no se tocan."),
    "Clips.Reclassify.Category": ("Their category's text changed. They are classified again with {active}, with the same edges and character. The ones confirmed publish by themselves; the rest stay pending. The ones you reviewed are not touched.",
                                  "El texto de su categoría cambió. Se vuelven a clasificar con {active}, con sus mismos bordes y personaje. Los que se confirmen se publican solos; los demás siguen pendientes. Los que revisaste no se tocan."),
    "Clips.Reclassify.Action": ("Reclassify", "Reclasificar"),

    # ---------------------------------------------------------------- extracting a whole Library again (D109)
    "Clips.Reextract.Caption": ("Library", "Biblioteca"),
    "Clips.Reextract.Question": ("Extract the whole Library of {project} again?", "¿Volver a extraer toda la Biblioteca de {project}?"),
    "Clips.Reextract.Model": ("Every source is extracted again with the active model, {model}.", "Se extraen otra vez todas las fuentes con el modelo activo, {model}."),
    "Clips.Reextract.Keep": ("Keep what you reviewed", "Conservar lo que revisaste"),
    "Clips.Reextract.KeepText": ("{kept} clips stay: {approved} approved or edited and {rejected} rejected. The {auto} automatic ones are made again ({published} published by themselves and {pending} pending).",
                                 "Se quedan {kept} clips: {approved} aprobados o editados y {rejected} rechazados. Se rehacen los {auto} automáticos ({published} publicados solos y {pending} pendientes)."),
    "Clips.Reextract.KeepNone": ("You haven't reviewed any clip yet: the {total} clips are made again.", "Todavía no has revisado ningún clip: se rehacen los {total}."),
    "Clips.Reextract.Wipe": ("Delete everything", "Borrar todo"),
    "Clips.Reextract.WipeText": ("The {total} clips are deleted with their audio, including the {kept} you reviewed. It can't be undone.",
                                 "Se borran los {total} clips con su audio, también los {kept} que revisaste. No se puede deshacer."),
    "Clips.Reextract.WipeNone": ("The {total} clips are deleted with their audio and extracted again. It can't be undone.",
                                 "Se borran los {total} clips con su audio y se extraen de nuevo. No se puede deshacer."),
    "Clips.Reextract.Action": ("Extract again", "Volver a extraer"),
}

# Keys whose text changed after they were added: their value is replaced (the read-only Library's tip).
CHANGED = ["Tip.14"]

REMOVED = ["Clips.Detail.Note"]


def add(file_name, index):
    path = CATALOGS / file_name
    # Bytes, not read_text: universal newlines would turn the catalogs' CRLF into LF.
    text = path.read_bytes().decode("utf-8-sig")
    newline = "\r\n" if "\r\n" in text else "\n"
    removed = 0
    for key in REMOVED:
        pattern = re.compile(r'[ \t]*<data name="' + re.escape(key) + r'" xml:space="preserve"><value>.*?</value></data>\r?\n')
        text, count = pattern.subn("", text)
        removed += count
    for key in CHANGED:
        value = escape(TEXT[key][index])
        pattern = re.compile(r'(<data name="' + re.escape(key) + r'" xml:space="preserve"><value>).*?(</value></data>)')
        text = pattern.sub(lambda m: m.group(1) + value + m.group(2), text)
    lines = []
    for key, values in TEXT.items():
        if f'name="{key}"' in text:
            continue
        value = escape(values[index])
        lines.append(f'  <data name="{key}" xml:space="preserve"><value>{value}</value></data>')
    if lines:
        marker = "</root>"
        position = text.rindex(marker)
        text = text[:position] + newline.join(lines) + newline + text[position:]
    bom = path.read_bytes().startswith(b"\xef\xbb\xbf")
    path.write_bytes((b"\xef\xbb\xbf" if bom else b"") + text.encode("utf-8"))
    return len(lines), removed


if __name__ == "__main__":
    print("Strings.resx (added, removed):", add("Strings.resx", 0))
    print("Strings.es.resx (added, removed):", add("Strings.es.resx", 1))
