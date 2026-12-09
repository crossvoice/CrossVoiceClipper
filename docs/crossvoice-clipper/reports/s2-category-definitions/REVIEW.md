# Built-in template definitions (D43, D70, D71)

Generated from [builtin-templates.draft.json](builtin-templates.draft.json) by `render_review.py`;
edit the JSON, never this file. Drafted on 2026-11-18 from the prototype's 50 category
suggestions and the definitions I used in the prototype's Collinfurze project.

- Category names are export identifiers and are not translated (D26, D28).
- Each definition, its three examples and its exclusion exist in Spanish and English; the
  interface shows its own language (D10).
- Types follow D35: phrase, special sound, or phrase or special sound, with the sound groups
  laughter, screams, crying and whimpering, and sighs and effort sounds.
- No built-in category uses the sighs and effort group.
- Exclusions describe what does not belong without naming other categories, since a project
  can switch categories off and a copy can rename or remove them.
- The suggestions' search aliases are not carried over: S2 has no suggestion search.
- The Squire Boy group «Independent» stands for the Profile's independent slot (D28).

**State:** settled (D43, D70), with the preferred option on every open
point; the sound categories `cry`, `scream`, `effort`, `Scream` and `Effort` were added by
D71. `tools/categories/build_builtin.py` turns the JSON into the Engine's built-in templates.

## Game communication · 18 categories

#### yes · phrase

- **ES:** El hablante dice que sí: afirma, acepta, muestra acuerdo, consiente o se muestra dispuesto a hacer lo que se le pide o propone.
  - *Ejemplos:* «Sí, cuenta conmigo.» · «Sí, mi señor, ahora mismo.» · «Vale, lo haremos a tu manera.»
  - *No incluye:* Quedan fuera las negativas, la duda, un «sí» sarcástico y el elogio o la gratitud cuando nada se está aceptando.
- **EN:** The speaker says yes: affirms, accepts, agrees, consents or shows willingness to do what was asked or proposed.
  - *Examples:* “Aye, count me in.” · “Yes, my lord, at once.” · “Fine, we'll do it your way.”
  - *Not included:* Does not include refusals, hesitation, a sarcastic affirmative, or praise and gratitude when nothing is being accepted.
- *Basis:* `suggestion:yes + collinfurze:yes`

#### no · phrase

- **ES:** El hablante se niega, rechaza, muestra desacuerdo o da una respuesta claramente negativa a una pregunta, petición o propuesta.
  - *Ejemplos:* «No. Ni hablar.» · «No pienso hacerlo, busca a otro.» · «Te equivocas, no fue eso lo que pasó.»
  - *No incluye:* Quedan fuera la duda sin negativa, las amenazas para asustar y las órdenes de parar o esperar, aunque contengan una palabra negativa.
- **EN:** The speaker refuses, rejects, disagrees or gives a clear negative answer to a question, request or proposal.
  - *Examples:* “No. Absolutely not.” · “I won't do it, find someone else.” · “You're wrong, that's not what happened.”
  - *Not included:* Does not include doubt without refusal, threats meant to frighten, or orders to stop or wait, even when they contain a negative word.
- *Basis:* `suggestion:no + collinfurze:no`

#### help · phrase

- **ES:** El hablante pide a otros ayuda, rescate o protección, para sí mismo o para alguien que está en peligro.
  - *Ejemplos:* «¡Socorro! ¡Que alguien me ayude!» · «¡No puedo con todos yo solo, necesito refuerzos!» · «¡Sacadme de aquí, por favor!»
  - *No incluye:* Quedan fuera ofrecer ayuda o apoyo a alguien, invitar a otros a acompañarte y suplicar clemencia al agresor.
- **EN:** The speaker asks others for assistance, rescue or protection, for themselves or for someone in danger.
  - *Examples:* “Help! Somebody help me!” · “I can't hold them alone, I need backup!” · “Get me out of here, please!”
  - *Not included:* Does not include offering assistance or support to someone, inviting others to come along, or begging an attacker for mercy.
- *Basis:* `suggestion:help + collinfurze:help`

#### insult · phrase

- **ES:** El hablante insulta, provoca, se burla o se dirige a alguien con desprecio, para humillarlo o picarlo y no para asustarlo.
  - *Ejemplos:* «Peleas como un granjero borracho.» · «¿Eso es todo lo que tienes, cobarde?» · «Nadie te ha preguntado, gusano.»
  - *No incluye:* Quedan fuera las amenazas de daño para asustar o disuadir, arengar a los aliados para luchar y la risa sin palabras.
- **EN:** The speaker insults, taunts, mocks or addresses someone with contempt, to belittle or provoke them rather than to frighten them.
  - *Examples:* “You fight like a drunken farmer.” · “Is that all you've got, coward?” · “Nobody asked you, worm.”
  - *Not included:* Does not include threats of harm meant to frighten or deter, rallying allies to fight, or wordless laughter.
- *Basis:* `suggestion:insult + collinfurze:insult`

#### intimidate · phrase

- **ES:** El hablante amenaza a alguien o le advierte de las consecuencias para asustarlo o disuadirlo.
  - *Ejemplos:* «Da un paso más y estás muerto.» · «Lárgate ahora que todavía puedes.» · «Te juro que te arrepentirás de esto.»
  - *No incluye:* Quedan fuera el desprecio o la burla sin amenaza, llamar a los aliados al ataque y los avisos protectores a un aliado.
- **EN:** The speaker threatens someone or warns them of consequences in order to frighten or deter them.
  - *Examples:* “Take one more step and you're dead.” · “Leave now, while you still can.” · “I'll make you regret this, I swear.”
  - *Not included:* Does not include contempt or mockery without a threat, calling allies to attack, or protective warnings to an ally.
- *Basis:* `suggestion:intimidate + collinfurze:intimidate`

#### sorry · phrase

- **ES:** El hablante pide perdón o expresa arrepentimiento por algo que hizo o que dejó de hacer.
  - *Ejemplos:* «Perdón, ha sido culpa mía.» · «Perdóname, no era mi intención.» · «Nunca debí dejarte allí.»
  - *No incluye:* Quedan fuera las condolencias o lamentar una desgracia ajena sin asumir culpa, suplicar clemencia a un enemigo y pedir a alguien que repita lo dicho.
- **EN:** The speaker apologises or expresses remorse for something they did or failed to do.
  - *Examples:* “Sorry, my fault.” · “Forgive me, I didn't mean to.” · “I should never have left you there.”
  - *Not included:* Does not include condolences or regret for another's misfortune without admitting fault, begging an enemy for mercy, or asking someone to repeat themselves.
- *Basis:* `suggestion:sorry + collinfurze:sorry`

#### laugh · special sound (laughter)

- **ES:** Risa audible real, como carcajadas, risitas o risa entre dientes, sin palabras con significado. Decir la palabra «risa» o describir que alguien ríe no cuenta.
  - *Ejemplos:* «[una carcajada corta]» · «[una risa grave y burlona entre dientes]» · «[risitas nerviosas]»
  - *No incluye:* Quedan fuera las burlas o provocaciones habladas, aunque se digan con tono alegre, así como los gritos, los sollozos y los suspiros.
- **EN:** Actual audible laughter, chuckling or giggling without meaningful words. Saying the word 'laugh' or describing laughter does not count.
  - *Examples:* “[a short burst of laughter]” · “[a low, mocking chuckle]” · “[nervous giggling]”
  - *Not included:* Does not include spoken mockery or taunts, even when said cheerfully, nor screams, sobbing or sighs.
- *Basis:* `suggestion:laugh + collinfurze:laugh`

#### thanks · phrase

- **ES:** El hablante expresa gratitud o agradecimiento a alguien por su ayuda, un favor o algo que ha hecho.
  - *Ejemplos:* «Gracias, te debo una.» · «Gracias por salvarme la vida.» · «Muy agradecido, amigo.»
  - *No incluye:* Quedan fuera elogiar la habilidad o la valía de alguien sin expresar gratitud y el cariño, el afecto o los ánimos en general.
- **EN:** The speaker expresses gratitude or appreciation to someone for their assistance, a favour or something they did.
  - *Examples:* “Thanks, I owe you one.” · “Thank you for saving my life.” · “Much obliged, friend.”
  - *Not included:* Does not include praising someone's skill or worth without expressing gratitude, nor general warmth, affection or reassurance.
- *Basis:* `suggestion:thanks + collinfurze:thanks`

#### friendl · phrase

- **ES:** El hablante expresa amistad, cariño, tranquilidad o apoyo amistoso, como consolar, animar o mostrarse al lado de alguien.
  - *Ejemplos:* «Tranquilo, yo te cubro las espaldas.» · «Eres como un hermano para mí.» · «Ya está, ahora estás a salvo.»
  - *No incluye:* Quedan fuera un simple saludo o bienvenida, la gratitud, elogiar la habilidad e identificarse sin más como aliado («¡Alto, que soy de los vuestros!»).
- **EN:** The speaker expresses friendship, affection, reassurance or friendly support, such as comforting, encouraging or standing by someone.
  - *Examples:* “Don't worry, I've got your back.” · “You're like a brother to me.” · “It's all right, you're safe now.”
  - *Not included:* Does not include a plain greeting or welcome, gratitude, praise of ability, or merely identifying oneself as an ally ('Don't shoot, I'm on your side!').
- *Basis:* `collinfurze:friendl (suggestion:friendl not adopted)`

#### retreat · phrase

- **ES:** El hablante ordena o anuncia huir, replegarse, retirarse de un combate o alejarse de un lugar.
  - *Ejemplos:* «¡Atrás! ¡Replegaos!» · «¡Corred, son demasiados!» · «¡Nos vamos de aquí, ya!»
  - *No incluye:* Quedan fuera las órdenes de parar, esperar o mantener la posición, invitar a alguien a acompañarte y las despedidas sociales.
- **EN:** The speaker orders or announces fleeing, falling back, withdrawing from a fight or getting away from a place.
  - *Examples:* “Fall back! Fall back!” · “Run, there are too many of them!” · “We're pulling out, now!”
  - *Not included:* Does not include orders to stop, wait or keep position, inviting someone to come along, or social farewells.
- *Basis:* `suggestion:retreat + collinfurze:retreat`

#### hold · phrase

- **ES:** El hablante pide a alguien que espere, se detenga, mantenga la posición o aguante, quedándose donde está en vez de avanzar o retirarse.
  - *Ejemplos:* «Esperad aquí hasta que dé la señal.» · «¡Mantened la línea, que nadie se mueva!» · «¡Aguanta, ya casi llego!»
  - *No incluye:* Quedan fuera las órdenes de replegarse o huir, las de atacar y un «quieto o te arrepentirás» para asustar a un enemigo.
- **EN:** The speaker tells someone to wait, stop moving, hold position or hold on, staying put instead of advancing or withdrawing.
  - *Examples:* “Wait here until I give the signal.” · “Hold the line, nobody moves!” · “Hang on, I'm almost there!”
  - *Not included:* Does not include orders to fall back or flee, orders to attack, or a 'stop or else' meant to frighten an enemy.
- *Basis:* `suggestion:hold + collinfurze:hold`

#### hello · phrase

- **ES:** El hablante saluda a alguien, le da la bienvenida o se presenta a modo de saludo inicial.
  - *Ejemplos:* «Hola, viajero.» · «¡Bienvenido a nuestra aldea!» · «Buenos días, soy Elena.»
  - *No incluye:* Quedan fuera las despedidas, el cariño, la tranquilidad o el apoyo más allá del propio saludo y las llamadas de atención tácticas.
- **EN:** The speaker greets someone, welcomes them or introduces themselves as an opening greeting.
  - *Examples:* “Hello there, traveller.” · “Welcome to our village!” · “Good morning, I'm Elena.”
  - *Not included:* Does not include farewells, affection, reassurance or support beyond the greeting itself, or calls for attention for tactical reasons.
- *Basis:* `suggestion:hello + collinfurze:hello`

#### follow · phrase

- **ES:** El hablante invita u ordena a alguien que lo siga, lo acompañe o vaya con él.
  - *Ejemplos:* «¡Sígueme, rápido!» · «Ven conmigo, conozco el camino.» · «No te separes y sigue mi ritmo.»
  - *No incluye:* Quedan fuera huir o replegarse, aunque se haga en grupo, cargar contra el enemigo y quedarse quieto.
- **EN:** The speaker invites or orders someone to follow, accompany or come along with them.
  - *Examples:* “Follow me, quickly!” · “Come with me, I know the way.” · “Stay close and keep up.”
  - *Not included:* Does not include fleeing or falling back, even when done together, charging the enemy, or staying put.
- *Basis:* `suggestion:follow + collinfurze:follow`

#### battle · phrase or special sound (screams)

- **ES:** Un grito de guerra, una arenga o una orden de ataque que lanza a los aliados al combate, ya sea hablado o como grito sin palabras.
  - *Ejemplos:* «¡A la carga! ¡Por el rey!» · «¡Atacadlos ya, todos!» · «[un rugido de guerra antes de cargar]»
  - *No incluye:* Quedan fuera las amenazas para asustar a un enemigo, los gritos de dolor o de miedo y celebrar tras una victoria.
- **EN:** A war shout, rallying call or order to attack that sends allies into the fight, either spoken or as a wordless war yell.
  - *Examples:* “Charge! For the King!” · “Attack them now, all of you!” · “[a roaring war cry before a charge]”
  - *Not included:* Does not include threats meant to frighten an enemy, screams of pain or fear, or celebrating after a victory.
- *Basis:* `suggestion:battle + collinfurze:battle`

#### respect · phrase

- **ES:** El hablante expresa admiración, elogio, reconocimiento de la habilidad de alguien o respeto explícito hacia un aliado o un rival.
  - *Ejemplos:* «Has luchado bien, guerrero.» · «Menudo disparo, increíble.» · «Te respeto, aunque seas mi enemigo.»
  - *No incluye:* Quedan fuera la gratitud por algo recibido, aunque haya admiración, y el cariño, el afecto, la tranquilidad o el simple acuerdo.
- **EN:** The speaker expresses admiration, praise, recognition of someone's ability, or explicit respect for an ally or an opponent.
  - *Examples:* “You fought well, warrior.” · “That was an incredible shot.” · “I respect you, even as my enemy.”
  - *Not included:* Does not include gratitude for something received, even when admiring, nor warmth, affection, reassurance or mere agreement.
- *Basis:* `suggestion:respect + suggestion:good_job + collinfurze:respect`

#### cry · special sound (crying and whimpering)

- **ES:** Llanto sin palabras, como sollozos o gimoteos, por pena, dolor o miedo. Decir la palabra «llorar» o describir que alguien llora no cuenta.
  - *Ejemplos:* «[sollozos quedos y entrecortados]» · «[un gimoteo asustado]» · «[un llanto fuerte e incontrolable]»
  - *No incluye:* Quedan fuera las palabras dichas entre lágrimas, los gritos de dolor o miedo, la risa sin palabras y los suspiros o sonidos de esfuerzo.
- **EN:** Wordless crying, sobbing or whimpering, from grief, pain or fear. Saying the word 'cry' or describing someone crying does not count.
  - *Examples:* “[quiet, broken sobbing]” · “[a frightened whimper]” · “[loud, uncontrollable weeping]”
  - *Not included:* Does not include words spoken while crying, screams of pain or fear, wordless laughter, or sighs and sounds of exertion.
- *Basis:* `new (D71)`

#### scream · special sound (screams)

- **ES:** Gritos, chillidos o alaridos sin palabras de dolor, miedo o sobresalto, como al resultar herido, recibir un golpe o asustarse de repente.
  - *Ejemplos:* «[un grito de terror penetrante]» · «[un alarido breve de dolor]» · «[un chillido de sobresalto]»
  - *No incluye:* Quedan fuera los gritos de guerra o de carga que lanzan a los aliados al combate, las palabras gritadas, los sollozos y los gruñidos de esfuerzo.
- **EN:** Wordless screams, shrieks or yells of pain, fear or shock, such as when hurt, struck or startled.
  - *Examples:* “[a piercing scream of terror]” · “[a sharp yell of pain]” · “[a startled shriek]”
  - *Not included:* Does not include war cries or yells that rally allies or charge into a fight, screamed words, sobbing, or grunts of exertion.
- *Basis:* `new (D71)`

#### effort · special sound (sighs and effort sounds)

- **ES:** Suspiros y sonidos de esfuerzo sin palabras: gruñidos, quejidos de esfuerzo y jadeos, como al levantar peso, trepar, golpear o recuperar el aliento.
  - *Ejemplos:* «[un suspiro de cansancio]» · «[un gruñido de esfuerzo al levantar algo pesado]» · «[jadeos fuertes tras una carrera]»
  - *No incluye:* Quedan fuera los gritos de dolor o miedo, los sollozos o gimoteos, la risa sin palabras y un grito de guerra que enardece a los aliados.
- **EN:** Wordless sighs and effort sounds: grunts, groans of exertion and panting, such as when lifting, climbing, striking or catching one's breath.
  - *Examples:* “[a weary sigh]” · “[a strained grunt while lifting something heavy]” · “[heavy panting after a sprint]”
  - *Not included:* Does not include screams of pain or fear, sobbing or whimpering, wordless laughter, or a war yell that rallies allies.
- *Basis:* `new (D71)`

## Squire Boy · 29 categories

### Personal

#### Yes · phrase

- **ES:** Una respuesta afirmativa directa: el hablante dice que sí a una pregunta o acepta una petición o una orden.
  - *Ejemplos:* «¡Sí, señor!» · «Sí, yo me encargo.» · «Enseguida, mi señor.»
  - *No incluye:* Quedan fuera dar la razón a la opinión o al comentario de otro cuando nada se ha preguntado, pedido u ordenado, y las negativas.
- **EN:** A direct affirmative answer: the speaker says yes to a question, accepts a request or acknowledges an order.
  - *Examples:* “Yes, sir!” · “Aye, I'll see to it.” · “Right away, my lord.”
  - *Not included:* Does not include siding with someone's opinion or remark when nothing was asked, requested or ordered, nor refusals.
- *Basis:* `suggestion:yes + collinfurze:yes`

#### No · phrase

- **ES:** El hablante se niega, rechaza o da una respuesta claramente negativa a una pregunta, petición u orden.
  - *Ejemplos:* «No, eso no lo hago.» · «Ni de broma.» · «No, no me refería a eso.»
  - *No incluye:* Quedan fuera admitir que se desconoce o se ha entendido mal algo, y refunfuñar por una tarea sin negarse a hacerla.
- **EN:** The speaker refuses, rejects or gives a clear negative answer to a question, request or order.
  - *Examples:* “No, I won't do that.” · “Not a chance.” · “No, that's not what I meant.”
  - *Not included:* Does not include admitting one does not know or has misunderstood something, nor grumbling about a task without refusing it.
- *Basis:* `suggestion:no + collinfurze:no`

#### Sorry · phrase

- **ES:** El hablante pide perdón o expresa arrepentimiento por algo que hizo o que dejó de hacer.
  - *Ejemplos:* «Perdón, ha sido culpa mía.» · «Perdonadme, mi señor.» · «¡No quería darte, lo siento!»
  - *No incluye:* Quedan fuera la autocompasión o la queja, pedir que repitan algo y el pesar por una muerte sin asumir culpa.
- **EN:** The speaker apologises or expresses remorse for something they did or failed to do.
  - *Examples:* “Sorry, that was my fault.” · “Forgive me, my lord.” · “I didn't mean to hit you, sorry!”
  - *Not included:* Does not include self-pity or complaining, asking for something to be repeated, or grief over a death without admitting fault.
- *Basis:* `suggestion:sorry + collinfurze:sorry`

#### Thanks · phrase

- **ES:** El hablante expresa gratitud a alguien por su ayuda, un favor o algo que ha hecho.
  - *Ejemplos:* «Gracias, te debo una.» · «Gracias por sacarme de ahí.» · «Muy amable, te lo agradezco.»
  - *No incluye:* Quedan fuera responder al agradecimiento de otro, celebrar un éxito y el cariño o los ánimos sin gratitud.
- **EN:** The speaker expresses gratitude to someone for their assistance, a favour or something they did.
  - *Examples:* “Thanks, I owe you one.” · “Thank you for pulling me out of there.” · “Cheers, mate, much appreciated.”
  - *Not included:* Does not include replying to someone's gratitude, celebrating a success, or warmth and encouragement without gratitude.
- *Basis:* `suggestion:thanks + collinfurze:thanks`

#### Hello · phrase

- **ES:** El hablante saluda a alguien al encontrarse, incluido darle la bienvenida al llegar o presentarse a modo de saludo.
  - *Ejemplos:* «¡Hola!» · «Bienvenido al campamento, amigo.» · «Buenos días, soy vuestro nuevo escudero.»
  - *No incluye:* Quedan fuera responder al agradecimiento de otro, las despedidas y el cariño o los ánimos más allá del propio saludo.
- **EN:** The speaker greets someone on meeting, including welcoming them on arrival or introducing themselves as a greeting.
  - *Examples:* “Hello there!” · “Welcome to the camp, friend.” · “Good day, I'm your new squire.”
  - *Not included:* Does not include replying to someone's gratitude, farewells, or affection and encouragement beyond the greeting itself.
- *Basis:* `suggestion:hello + collinfurze:hello`

#### Laugh · special sound (laughter)

- **ES:** Risa audible real, como carcajadas, risitas o risa entre dientes, sin palabras con significado. Decir la palabra «risa» o describir que alguien ríe no cuenta.
  - *Ejemplos:* «[una carcajada sonora]» · «[una risita corta y presumida]» · «[unas risitas que acaban en carcajada]»
  - *No incluye:* Quedan fuera la burla o la provocación habladas, aunque se digan con tono alegre, así como los gritos, los gimoteos y los suspiros.
- **EN:** Actual audible laughter, chuckling or giggling without meaningful words. Saying the word 'laugh' or describing laughter does not count.
  - *Examples:* “[a hearty belly laugh]” · “[a short, smug snicker]” · “[giggling that breaks into laughter]”
  - *Not included:* Does not include spoken ridicule or provocation, even when said cheerfully, nor screams, whimpers or sighs.
- *Basis:* `suggestion:laugh + collinfurze:laugh`

#### Welcome · phrase

- **ES:** El hablante responde con cortesía a alguien que acaba de darle las gracias.
  - *Ejemplos:* «De nada.» · «No hay de qué.» · «Cuando quieras, amigo.»
  - *No incluye:* Quedan fuera saludar a alguien o recibirlo cuando llega, y expresar gratitud uno mismo.
- **EN:** The speaker replies politely to someone who has just thanked them.
  - *Examples:* “You're welcome.” · “Don't mention it.” · “Any time, friend.”
  - *Not included:* Does not include greeting someone or receiving them on arrival, nor expressing gratitude yourself.
- *Basis:* `suggestion:welcome`

#### Help · phrase

- **ES:** El hablante pide ayuda, rescate o protección para sí mismo o para un aliado en apuros.
  - *Ejemplos:* «¡Socorro! ¡Me tienen rodeado!» · «¡Estoy en el suelo, que alguien me levante!» · «¡Que alguien lo ayude, se está desangrando!»
  - *No incluye:* Quedan fuera ordenar que se defienda un lugar, un objetivo o una persona, pedir munición y anunciar que tú mismo levantas a un aliado caído.
- **EN:** The speaker asks for assistance, rescue or protection for themselves or for an ally in trouble.
  - *Examples:* “Help! I'm surrounded!” · “I'm down, someone get me up!” · “Someone help him, he's bleeding out!”
  - *Not included:* Does not include ordering others to guard a place, objective or person, asking for ammunition, or announcing that you are getting a downed ally up yourself.
- *Basis:* `suggestion:help + suggestion:cover_me + collinfurze:help`

#### Confused · phrase

- **ES:** El hablante muestra que no entiende, no sabe o está desconcertado, incluido pedir que le repitan algo.
  - *Ejemplos:* «¿Qué? No te sigo.» · «Espera, ¿adónde se supone que vamos?» · «¿Me lo repites?»
  - *No incluye:* Quedan fuera negarse, quejarse de la situación y disculparse por un error.
- **EN:** The speaker shows they don't understand, don't know or are puzzled, including asking for something to be repeated.
  - *Examples:* “What? I don't follow.” · “Wait, where are we supposed to go?” · “Say that again?”
  - *Not included:* Does not include refusing, complaining about the situation, or apologising for a mistake.
- *Basis:* `suggestion:dont_know + suggestion:repeat`

### Tactical

#### Follow Me · phrase

- **ES:** El hablante invita u ordena a otros que lo sigan o que vayan con él.
  - *Ejemplos:* «¡Seguidme!» · «Por aquí, quedaos detrás de mí.» · «Vamos, conozco un atajo.»
  - *No incluye:* Quedan fuera retirarse o huir, aunque lo dirija el hablante, y cargar contra el rival.
- **EN:** The speaker invites or orders others to follow them or come along with them.
  - *Examples:* “Follow me!” · “This way, stay behind me.” · “Come on, I know a shortcut.”
  - *Not included:* Does not include withdrawing or fleeing, even when the speaker leads it, nor charging the foe.
- *Basis:* `suggestion:follow + collinfurze:follow`

#### Attack · phrase

- **ES:** El hablante ordena o insta a los aliados a atacar ya a un enemigo, objetivo o posición concretos.
  - *Ejemplos:* «¡Atacad a los arqueros de la izquierda!» · «¡Dadles ahora que están en el suelo!» · «¡Tomad esa puerta, vamos, vamos!»
  - *No incluye:* Quedan fuera un grito de ánimo combativo sin instrucción concreta, avisar de un rival sin ordenar el asalto y provocar al adversario.
- **EN:** The speaker orders or urges allies to attack a specific foe, target or position now.
  - *Examples:* “Attack the archers on the left!” · “Hit them while they're down!” · “Take that gate, go, go!”
  - *Not included:* Does not include a rousing cry of fighting spirit without a concrete instruction, warning of a foe without ordering an assault, or provoking an opponent.
- *Basis:* `suggestion:battle (attack order part) + collinfurze:battle`

#### No ammo · phrase

- **ES:** El hablante avisa de que se ha quedado sin munición, flechas, virotes u otro consumible, o pide que lo reabastezcan.
  - *Ejemplos:* «¡Me he quedado sin flechas!» · «¡Vacío! ¡Necesito munición!» · «No me quedan virotes, ¡que alguien me pase unos cuantos!»
  - *No incluye:* Quedan fuera las peticiones de ayuda en general y anunciar una recarga sin decir que te has quedado sin munición.
- **EN:** The speaker reports running out of ammunition, arrows, bolts or another expendable supply, or asks to be resupplied.
  - *Examples:* “I'm out of arrows!” · “Empty! I need ammo!” · “No bolts left, someone toss me some!”
  - *Not included:* Does not include general calls for assistance, nor announcing a reload without saying you have run out.
- *Basis:* `new (closest suggestion: need_weapon)`

#### Defend · phrase

- **ES:** El hablante ordena o anuncia la defensa de una posición, un objetivo u otra persona frente a un ataque.
  - *Ejemplos:* «¡Defended la puerta cueste lo que cueste!» · «¡Proteged al rey!» · «Yo guardo este punto, seguid adelante.»
  - *No incluye:* Quedan fuera pedir rescate o protección para ti o para un aliado en apuros, retirarse y ordenar un asalto.
- **EN:** The speaker orders or announces guarding a position, an objective or another person against assault.
  - *Examples:* “Defend the gate at all costs!” · “Protect the king!” · “I'll guard this point, go on ahead.”
  - *Not included:* Does not include asking for rescue or protection for yourself or an ally in trouble, withdrawing, or ordering an assault.
- *Basis:* `suggestion:cover_you + suggestion:hold (partial)`

#### Reviving · phrase

- **ES:** El hablante anuncia que está reanimando, levantando o atendiendo ahora mismo a un aliado caído.
  - *Ejemplos:* «Quieto, que te levanto.» · «¡Lo estoy reanimando, dadme un segundo!» · «Te estoy vendando, en un momento te levantas.»
  - *No incluye:* Quedan fuera pedir que te levanten, anunciar que alguien ya está de pie, proteger al aliado y el consuelo o los ánimos en general.
- **EN:** The speaker announces they are reviving, picking up or tending to a downed ally right now.
  - *Examples:* “Hold still, I'm getting you up.” · “I'm reviving him, give me a second!” · “Bandaging you now, you'll be up in a moment.”
  - *Not included:* Does not include asking to be picked up, announcing that someone is already back up, guarding the ally, or general comfort and reassurance.
- *Basis:* `new`

#### Revived · phrase

- **ES:** El hablante anuncia que una reanimación acaba de completarse: vuelve a estar en pie, o el aliado caído al que ayudó ya se ha levantado.
  - *Ejemplos:* «¡Vuelvo a estar en pie!» · «¡Ya se levanta, ya está de pie!» · «La he recuperado, ya está bien.»
  - *No incluye:* Quedan fuera una reanimación todavía en curso, dar las gracias a quien te levantó y pedir que te levanten.
- **EN:** The speaker announces that a revival has just been completed: they are back on their feet, or the downed ally they helped is up again.
  - *Examples:* “I'm back on my feet!” · “He's up, he's up!” · “Got her back, she's fine now.”
  - *Not included:* Does not include a revival still in progress, expressing gratitude to whoever got you up, or asking to be picked up.
- *Basis:* `new`

#### Enemy · phrase

- **ES:** El hablante avisa a los aliados de que ha avistado un enemigo o de que se acerca uno, indicando a veces dónde o de qué tipo.
  - *Ejemplos:* «¡Enemigo en la colina!» · «¡Vienen por detrás!» · «¡Cuidado, se acerca caballería!»
  - *No incluye:* Quedan fuera ordenar un asalto, pedir que te rescaten e informar de una muerte.
- **EN:** The speaker warns allies that an enemy has been spotted or is approaching, sometimes saying where or what kind.
  - *Examples:* “Enemy on the ridge!” · “They're coming from behind!” · “Watch out, horsemen incoming!”
  - *Not included:* Does not include ordering an assault, calling for rescue, or reporting a death.
- *Basis:* `suggestion:incoming + suggestion:behind + suggestion:enemy_front/enemy_left/enemy_right/sniper`

#### Retreat · phrase

- **ES:** El hablante ordena o anuncia huir, replegarse o retirarse de un combate o de un lugar.
  - *Ejemplos:* «¡Replegaos hacia la muralla!» · «¡Corred, son demasiados!» · «¡Esto está perdido, nos retiramos!»
  - *No incluye:* Quedan fuera desplazarse con el hablante hacia un objetivo, aguantar la posición y una despedida social.
- **EN:** The speaker orders or announces fleeing, falling back or withdrawing from a fight or a place.
  - *Examples:* “Fall back to the walls!” · “Run for it, there's too many!” · “We can't win this, pull out!”
  - *Not included:* Does not include moving with the speaker towards a goal, holding ground, or a social farewell.
- *Basis:* `suggestion:retreat + collinfurze:retreat`

#### Someone died · phrase

- **ES:** El hablante anuncia la muerte o la caída de alguien, o reacciona ante ella, ya sea aliado, enemigo o desconocido.
  - *Ejemplos:* «¡Hombre caído! ¡Hemos perdido a Tom!» · «Está muerto... está muerto de verdad.» · «¡Han matado al capitán!»
  - *No incluye:* Quedan fuera burlarse de un rival caído, amenazar con matar, celebrar una victoria y un aliado herido pero vivo que pide auxilio.
- **EN:** The speaker announces or reacts to someone's death or fall, whether ally, foe or unknown.
  - *Examples:* “Man down! We lost Tom!” · “He's dead... he's really dead.” · “They killed the captain!”
  - *Not included:* Does not include ridiculing a fallen foe, threatening to kill, celebrating a victory, or a wounded but living ally calling for aid.
- *Basis:* `suggestion:teammate_down + suggestion:enemy_down`

### Emote

#### Taunt · phrase

- **ES:** El hablante provoca o desafía a un rival, retándolo a luchar o a actuar, incluidas fanfarronadas y amenazas dirigidas a él.
  - *Ejemplos:* «¡Enfréntate a mí, uno contra uno!» · «¡Ven a por mí, si te atreves!» · «Antes del anochecer tendré tu cabeza.»
  - *No incluye:* Quedan fuera ridiculizar o insultar a alguien por sus fallos, su habilidad o su aspecto, enardecer a los aliados y ordenar un asalto.
- **EN:** The speaker provokes or challenges an opponent, daring them to fight or act, including boasts and threats aimed at them.
  - *Examples:* “Face me, one on one!” · “Come and get me, if you dare!” · “I'll have your head before sundown.”
  - *Not included:* Does not include ridiculing or insulting someone's failure, skill or looks, firing up allies, or ordering an assault.
- *Basis:* `suggestion:insult (provocation part) + suggestion:intimidate + collinfurze:insult/intimidate`

#### Mock · phrase

- **ES:** El hablante ridiculiza, menosprecia o insulta a alguien, burlándose de sus fallos, su habilidad, su aspecto o su desgracia.
  - *Ejemplos:* «Bonito golpe. ¿Apuntabas al cielo?» · «¡Mira cómo corre, el cobarde!» · «¿A eso lo llamas armadura? Es un cubo.»
  - *No incluye:* Quedan fuera retar o amenazar a alguien para provocar una pelea y la risa sola, sin palabras.
- **EN:** The speaker ridicules, belittles or insults someone, making fun of their failure, skill, looks or misfortune.
  - *Examples:* “Nice swing. Were you aiming for the sky?” · “Look at him run, the coward!” · “You call that armour? It's a bucket.”
  - *Not included:* Does not include daring or threatening someone to provoke a fight, nor wordless laughter alone.
- *Basis:* `suggestion:insult + collinfurze:insult`

#### Cheers · phrase

- **ES:** El hablante expresa alegría, celebración o entusiasmo por un éxito, incluidos vítores, hurras o un brindis.
  - *Ejemplos:* «¡Lo hemos conseguido! ¡Victoria!» · «¡Hurra por el escudero!» · «¡Por nosotros, chicos! ¡Salud!»
  - *No incluye:* Quedan fuera un grito de guerra antes de luchar, una expresión usada solo para dar las gracias y la risa sin palabras.
- **EN:** The speaker expresses joy, celebration or enthusiasm over a success, including cheering, hurrahs or raising a toast.
  - *Examples:* “We did it! Victory!” · “Hurrah for the squire!” · “To us, lads! Cheers!”
  - *Not included:* Does not include a war cry before a fight, slang used merely to say thank you, or laughter without words.
- *Basis:* `suggestion:cheer`

#### Agreement · phrase

- **ES:** El hablante se pone de parte de lo que otro ha dicho o hecho, mostrando que comparte su opinión o lo aprueba.
  - *Ejemplos:* «Exacto, eso mismo dije yo.» · «¡Bien dicho, mi señor!» · «Tiene toda la razón.»
  - *No incluye:* Quedan fuera una respuesta afirmativa directa a una pregunta, petición u orden, y las negativas.
- **EN:** The speaker sides with what someone else said or did, showing they share the opinion or approve of it.
  - *Examples:* “Exactly, that's what I said.” · “Well said, my lord!” · “He's absolutely right.”
  - *Not included:* Does not include a direct affirmative answer to a question, request or order, nor refusals.
- *Basis:* `suggestion:yes (agreement part) + new`

#### Bye · phrase

- **ES:** El hablante se despide o anuncia que se marcha, como despedida social y no como retirada táctica.
  - *Ejemplos:* «Adiós, amigo mío.» · «Nos vemos.» · «Bueno, me marcho ya.»
  - *No incluye:* Quedan fuera huir u ordenar una retirada, los saludos y responder al agradecimiento de otro.
- **EN:** The speaker says goodbye or announces they are leaving, as a social farewell rather than a tactical withdrawal.
  - *Examples:* “Farewell, my friend.” · “See you around.” · “Well, I'll be off, then.”
  - *Not included:* Does not include fleeing or ordering a withdrawal, greetings, or replying to someone's gratitude.
- *Basis:* `suggestion:goodbye`

#### Sit · phrase

- **ES:** El hablante se sienta o se acomoda para descansar, o invita a otros a sentarse o a tomarse un respiro.
  - *Ejemplos:* «Ah, por fin, un sitio donde sentarse.» · «Descansemos aquí un rato.» · «Siéntate y descansa un poco.»
  - *No incluye:* Quedan fuera quejarse del cansancio, vigilar un sitio y los suspiros de alivio o de cansancio sin ninguna frase hablada.
- **EN:** The speaker sits down or settles to rest, or invites others to sit or take a break.
  - *Examples:* “Ah, finally, somewhere to sit.” · “Let's rest here a while.” · “Sit down, take the weight off your feet.”
  - *Not included:* Does not include complaining about being tired, guarding a spot, or wordless sighs of relief or weariness without any spoken line.
- *Basis:* `new`

#### Whinging · phrase or special sound (crying and whimpering)

- **ES:** El hablante se queja, protesta o lloriquea con autocompasión por su situación, o gimotea y solloza sin palabras.
  - *Ejemplos:* «¿Por qué siempre me toca cargar con lo pesado?» · «Me duelen los pies, ¿falta mucho?» · «[un gimoteo largo y lastimero]»
  - *No incluye:* Quedan fuera pedir ayuda, disculparse, la falta de comprensión, lamentar una muerte con palabras y los gritos o suspiros sin palabras.
- **EN:** The speaker complains, moans or whines self-pityingly about their situation, or whimpers and snivels without words.
  - *Examples:* “Why do I always carry the heavy stuff?” · “My feet hurt, are we there yet?” · “[a long, self-pitying whimper]”
  - *Not included:* Does not include asking for assistance, apologising, failing to understand, lamenting a death in words, or wordless screams and sighs.
- *Basis:* `new`

#### Friendly · phrase

- **ES:** El hablante muestra amistad, cariño, tranquilidad o apoyo amistoso, como consolar o animar a alguien.
  - *Ejemplos:* «Tranquilo, estoy aquí contigo.» · «Eres mi mejor amigo, ¿lo sabías?» · «Ánimo, saldremos de esta.»
  - *No incluye:* Quedan fuera los saludos, la gratitud, compartir la opinión de otro, levantar a un aliado caído e identificarse sin más como aliado («¡Tranquilo, soy de los tuyos!»).
- **EN:** The speaker shows friendship, affection, reassurance or friendly support, such as comforting or encouraging someone.
  - *Examples:* “Don't worry, I'm right here with you.” · “You're my best mate, you know that?” · “Chin up, we'll get through this.”
  - *Not included:* Does not include greetings, gratitude, sharing someone's opinion, getting a downed ally back up, or merely identifying oneself as an ally ('Easy, I'm on your side!').
- *Basis:* `collinfurze:friendl (suggestion:friendl not adopted)`

#### Scream · special sound (screams)

- **ES:** Gritos, chillidos o alaridos sin palabras de dolor, miedo o sobresalto, como al resultar herido, recibir un golpe o asustarse de repente.
  - *Ejemplos:* «[un largo grito de terror]» · «[un quejido agudo de dolor]» · «[un chillido de sorpresa]»
  - *No incluye:* Quedan fuera los gritos de guerra que enardecen a los aliados, las palabras gritadas, los gimoteos o el llanto y los gruñidos o suspiros de esfuerzo.
- **EN:** Wordless screams, shrieks or yells of pain, fear or shock, such as when hurt, struck or startled.
  - *Examples:* “[a long scream of terror]” · “[a yelp of pain]” · “[a shriek of surprise]”
  - *Not included:* Does not include war cries or yells that fire up allies, screamed words, whimpering or crying, or grunts and sighs of exertion.
- *Basis:* `new (D71)`

#### Effort · special sound (sighs and effort sounds)

- **ES:** Suspiros y sonidos de esfuerzo sin palabras: gruñidos, quejidos de esfuerzo y jadeos, como al levantar peso, trepar, golpear o recuperar el aliento.
  - *Ejemplos:* «[un largo suspiro de alivio]» · «[un gruñido al blandir una espada pesada]» · «[jadeos entrecortados tras una subida]»
  - *No incluye:* Quedan fuera los gritos de dolor o miedo, los gimoteos o el llanto, la risa sin palabras, un grito de guerra y las quejas habladas por cansancio.
- **EN:** Wordless sighs and effort sounds: grunts, groans of exertion and panting, such as when lifting, climbing, striking or catching one's breath.
  - *Examples:* “[a long sigh of relief]” · “[a grunt while swinging a heavy sword]” · “[ragged panting after a climb]”
  - *Not included:* Does not include screams of pain or fear, whimpering or crying, wordless laughter, a war yell, or spoken complaints about tiredness.
- *Basis:* `new (D71)`

### Independent

#### Battlecry · phrase or special sound (screams)

- **ES:** Un grito de guerra que expresa ánimo combativo y enardece a los aliados, hablado o como alarido sin palabras, sin una orden táctica concreta.
  - *Ejemplos:* «¡Por la gloria y la corona!» · «¡Nadie vive para siempre! ¡Aaargh!» · «[un alarido de guerra largo y rugiente]»
  - *No incluye:* Quedan fuera una orden concreta de atacar un objetivo, provocar al rival, los gritos de dolor o miedo y celebrar la victoria.
- **EN:** A rousing war cry that expresses fighting spirit and fires up allies, spoken or as a wordless battle yell, without a concrete tactical order.
  - *Examples:* “For glory and the crown!” · “Nobody lives forever! Raaah!” · “[a long, roaring war scream]”
  - *Not included:* Does not include a concrete order to strike a target, provoking an opponent, screams of pain or fear, or celebrating victory.
- *Basis:* `suggestion:battle (rallying part) + collinfurze:battle`
