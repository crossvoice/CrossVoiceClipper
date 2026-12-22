# A voice I keep saying «No» to · mockups (2026-12-22)

What no earlier sheet draws, for the Voces suggestions of 2026-12-22: where Voces offers a voice I keep turning away as a possible
new character, and what each alternative shares. «Muestras por asignar» and a character's suggestions also change their order, which
needs no new screen. The Voces tab is the one of 165 B2 (D224) with the characters first (D250); the project's hero and tabs are
the ones of the M2 sheets (D52, D53).

**State:** drawn on 2026-12-22; I went with 225 A, drawn again with the moment's video (A2, since Voces shows every phrase in its video), and 226 as drawn, with «Deshacer» (D279).

## How to read the mockups

- Static PNGs of 2400 × 1350, at 1600 × 900 logical pixels at 1.5, close to a maximized window on my monitor.
- The copy is Spanish, my language; the English catalog gets the same texts.
- **The data is made up:** «Patrulla Galáctica», its characters, files and lines are not from a project of mine. The web client
  does the same as the Desktop.
- `build.py` takes the shell from the N2 sheets' build.py; `render.ps1` makes the PNGs, using headless Edge.

## Screens

| # | Screen | A | B | C | Choice |
| --- | --- | --- | --- | --- | --- |
| 225 | Where a voice I keep saying «No» to is offered | [In «Por confirmar»](png/225-voz-nueva-A-por-confirmar.png), [with the moment's video](png/225-voz-nueva-A2-por-confirmar-con-video.png) | [A card in the deck](png/225-voz-nueva-B-en-la-baraja.png) | [A strip above the samples](png/225-voz-nueva-C-franja-arriba.png) | **A2** |
| 226 | [Common: named, «No me interesa», from a character's suggestions](png/226-voz-nueva-comun.png) | | | | as drawn |

## Alternatives

- **225 A · In «Por confirmar».** The voice is an entry of «Por confirmar» under «Muestras por asignar» («Una voz que sigues
  rechazando · 7 «No» en 5 archivos · ¿Es un personaje?»), and its page is drawn like the single-voice question (52 A): the phrases I
  said «No» to, the most typical first, with ▶, then «Nombre del personaje», «Crear personaje con estas 7 frases» and «No me
  interesa». Several such voices are several entries. **A2** draws it again with the moment's video on the left, as the deck has it
  (D221, D224): ▶ on one of its phrases shows it in the video, with «Reproducir», «Repetir la frase» and «Abrir en mi reproductor»; the
  phrases, the name and the answers are on the right.
- **225 B · A card in the deck.** The question comes as one more card of «Muestras por asignar», in the place of the next sample: on
  the left the question with its answers on keys 1–2 («Es un personaje nuevo…», «No me interesa») and the name, on the right its
  phrases where the moment's phrases go. «Confirmar y siguiente» goes on with the samples.
- **225 C · A strip above the samples.** A strip at the top of «Muestras por asignar» asks about the voice, with four of its phrases,
  the name and the two answers; the sample of the deck stays under it. «1 de 2 voces así» when there are more.

## Common (226)

- **Named:** the character is created with those «No» as its references, so it is recognized at once if they are three or more;
  its phrases leave the samples and its suggestions begin. A name that is already a character's adds the phrases to it. «Deshacer»
  gives the «No» back.
- **«No me interesa»:** the phrases stay «No es de la lista» and the voice is not offered again unless I say «No» to it three more
  times; its samples stay at the end of «Muestras por asignar».
- **From a character's suggestions:** «No» said on Doctor Zorn's suggestions to one other voice (one actor, several characters) is
  offered the same way: «Has dicho 12 veces que no era Doctor Zorn a una voz que suena igual»; meanwhile Doctor Zorn's suggestions no
  longer propose it.
- **The order of the samples** (no change on screen): first the voices my answers do not know yet; then those my answers say are a
  character already recognized, or a voice I said «No» to; never two of the same voice in a row.

## Behaviour to confirm with the screens

1. **When a voice is offered:** at least 3 «No» to fingerprints alike (on average 0.5 or more) in at least 2 files, «No es de la
   lista» and «No» on a character's suggestions together.
2. **Naming makes references, not «con ruido»:** every «No» of the voice becomes the new character's reference.
3. **«No me interesa» is remembered** with the project (and goes with its voices when a project is duplicated).
4. **What my answers «know»:** my nearest answer, when at least 0.5 alike, names a phrase's voice; otherwise 4 of my 5 nearest
   answers at 0.35 or more that agree. Measured against my own answers in two projects, it names the right voice 92–93 % of the time.
