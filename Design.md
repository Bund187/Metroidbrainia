Core
Progresión basada en conocimiento.
Pilares de diseño
El conocimiento como única recompensa
Sin enemigos ni fail state (game over)
Estética 3d lowpoly
Suspense, terror psicologico
Todo transcurre dentro de la casa.
Mecánicas y diseños para el prototipo.
Abrir puertas.
Puzle campanas.
Coger/leer documentos.
Traspasar paredes.
Diseñar casa
Montar iluminación
Nota con la pista de que las campanas abren puertas
Interruptor que hay que pulsar
Plano ubicación campanas
Manera de como tocar campanas.
Nota simbolo Ø
Mapa
Guardar
Pantalla de titulo
Rediseñar la pantalla de mapa
Añadir parte de lore en la parte del mapa
Reordenar un poco la casa de forma que sea más creíble.
Retocar los controles para que sean más fluidos, sobre todo con el gamepad.
Comprobar la alineación del pulgar al coger un documento
Sistemas
Mano funcional
Cada dedo de la mano se podrá extender o flexionar al toque de un botón. Si el dedo está flexionado se extiende y viceversa al tocar el botón correspondiente.
Existen diferentes poses clave que se conseguirán teniendo cierta combinación de dedos extendidos/ flexionados.
Pulgar e índice flexionados y el resto extendidos = Pose de OK.
Todos flexionados menos el índice = Pose de apuntar.
Se ha de preparar el sistema para más poses en el futuro.
Controles

Dedo
Gamepad
Teclado/Raton
Pulgar
Press right joystick
5
Índice
Cross up
4
Corazón
Cross right
3
Anular 
Cross down
2
Meñique
Cross left
1


Al pulsar el botón de acción (Left Trigger/ Mouse left button) según la pose que se tenga adoptada ocurrirá el evento que corresponda a la pose. Por ejemplo: en pose apuntar, mueve el dedo ligeramente como si hiciera click a un ratón.
Si se presiona el botón de acción pero no se tiene ninguna pose reconocible, no hará nada.
Hay que tener en cuenta que los eventos especiales pueden modificar el movimiento del brazo. 
La mano ha de tener un collider para la interacción física con los objetos. El jugador ha de estar físicamente tocando un objeto para interactuar con él. Por ejemplo: Pose= Índice.  Right trigger= Presionado. El jugador mueve el brazo hasta una campana
Comportamiento de mano y brazo:
Al mantener pulsado Right trigger o botón derecho del ratón se podrá mover el brazo libremente con el joystick derecho o ratón pudiendo abarcar toda la pantalla según se vaya moviendo el brazo.
La posición por defecto del brazo es con la mano ligeramente perpendicular al suelo con la palma hacia la izquierda:

En el modo por defecto, la mano ha de acompañar el movimiento de visión del jugador con el joystick derecho. Quedando fija sin moverse pero trasladándose con el jugador permaneciendo siempre fija en el mismo a la vista.
Al pulsar right bumper o shift se entra/ sale en modo “edición” de la mano
En modo edición. el brazo queda fijo en posición mostrando la palma de la mano claramente. Esta posición es como si el personaje estuviera mirando la palma de la mano de frente:

En modo edición podrá flexionar y contraer todos los dedos y probar las acciones de las poses que quiera.
En modo edición se bloquea el movimiento del personaje y la vista con el joystick derecho.
En modo edición mover el joystick izquierdo / Key A hacia izquierda: Rota el antebrazo y la mano hacia la izquierda.
En modo edición mover el joystick izquierdo / Key D hacia derecha: Rota el antebrazo y la mano hacia la derecha.
Existen límites de rotación: Hacia la derecha el límite es hasta que se vea la palma de la mano completamente y hacia la izquierda es que se vea el dorso de la mano completamente.
Máxima rotación derecha 
Máxima rotación izquierda 
Al volver a pulsar right bumper o shift se sale del modo “edición” de la mano y se adopta la posición del brazo por defecto.
En la posición por defecto del brazo se recupera el movimiento del personaje y el control de la vista con joystick derecho.
En la posición por defecto también se pueden contraer y flexionar los dedos a voluntad del jugador.
En la posición por defecto muchas poses vienen acompañadas de un movimiento de la mano entera:
Pose OK: La muñeca de la mano gira de manera que la O del OK mire directamente a la vista del jugador:

Pose apuntar: La muñeca de la mano gira mostrando el dorso alineado con el antebrazo como si apuntara hacia adelante:

Se ha de preparar para que cada pose tenga su pequeño movimiento de mano en modo por defecto.
el movimiento del brazo permanecerá igual aunque tenga una pose adoptada.
Si se adopta una pose en modo edición y se pasa a modo por defecto la pose se mantiene con su pose de mano pertinente.

Refactorización brazo 3D
El brazo tiene dos modos:
Modo exploración:
El brazo con una pose por defecto con el que se navega por el mundo.
Se ha de poder capturar todo el brazo, incluido shoulder, bicep, forearm y fingers
Se mueve alcanzando toda la pantalla al moverlo con R2 + Joystick derecho o botón derecho del ratón y su movimiento.
En este modo se pueden mover los dedos independientemente cada uno con su botón específico.
Al adoptar un gesto específico el brazo en modo exploración cambia para adaptarse a dicha pose en modo exploración.
Cada pose tiene su propio modo exploración. Se debe de poder capturar la pose exploración para cada pose en todo el brazo, incluido shoulder, bicep, forearm y fingers.
Teniendo una pose seleccionada al pulsar L2 o click izquierdo del ratón ocurrirá el evento específico de esa pose. 
En modo exploración habrán 3 casuísticas especiales: 
Abrir puertas:
Se ha de adoptar un sistema parecido al usado en el brazo de sprite para el contacto mano-pomo.
En cualquier posición del brazo, si el jugador mueve el brazo y la mano entra en contacto con el pomo de una puerta, la mano adoptará la pose GrabDoor.
En la pose GrabDoor se ha de poder capturar todo el brazo, incluido shoulder, bicep, forearm y fingers
Coger documentos:
Se ha de adoptar un sistema parecido al usado en el brazo de sprite para el contacto mano-documento.
En cualquier posición del brazo, si el jugador mueve el brazo y la mano entra en contacto con el pomo de una puerta, la mano adoptará la pose GrabDocument.
En la pose GrabDocument se ha de poder capturar todo el brazo, incluido shoulder, bicep, forearm y fingers
Al coger un documento el pulgar ha de estar visible “por encima” del documento mientras que el resto de la mano ha de estar oculta por el propio documento.
Interactuar con entorno:
En la pose Apuntar, al presionar L2 o click izquierdo del ratón mientras se mantiene presionado R2 o click derecho del ratón, se podrá interactuar con objetos del entorno (campanas, interruptores, etc)
Se ha de adoptar un sistema parecido al usado en el brazo de sprite para el contacto mano-elemento interactuable.
Modo edición:
Al pulsar Right bumper o shift el brazo pasa a modo edición.
En modo edición el brazo se posiciona mostrando la palma de la mano al jugador. Se ha de poder capturar todo el brazo, incluido shoulder, bicep, forearm y fingers
En este modo se bloquea tanto movimiento como vista del jugador.
Al mover el joystick izquierdo a la izquierda o pulsar A, el antebrazo y la muñeca rotan hacia la izquierda.
Al mover el joystick izquierdo a la derecha o pulsar D, el antebrazo y la muñeca rotan hacia la derecha.
Los dedos podrán 
Teniendo una pose seleccionada al pulsar L2 o click izquierdo del ratón ocurrirá el evento específico de esa pose. 
En este modo se pueden mover los dedos independientemente cada uno con su botón específico.
Al adoptar un gesto específico la mano cambia pero el brazo mantiene su postura de modo edición.
Teniendo una pose seleccionada al pulsar L2 o click izquierdo del ratón ocurrirá el evento específico de esa pose.
Hay que tener en cuenta que los eventos específicos para cada pose pueden ser muy diversos. Desde cambiar poses de los dedos y brazo, mover partes del brazo, mover dedos, aplicar efectos ambientales, etc. Se ha de preparar el sistema para esta casuística.
Tools → Metroidbrainia → Hand 3D → Pose Editor

Poses
Tipos de poses
Apuntar

Acción: Puede interactuar con diferentes cosas del entorno.
Funcionamiento: El dedo índice se mueve ligeramente como haciendo click.
Posición: Señalando hacia adelante como se ve en la imagen.
Gesto: Todos los dedos flexionados menos el indice

OK

Acción: La mano se acerca al ojo del jugador. Mirando a través de la O se revelan cosas que de otra forma no se verían.
Funcionamiento: 
La mano se aproxima a la cara del jugador imitando como si estuviera mirando a través de la abertura entre índice y pulgar.
La vista del player hace un pequeño zoom para enfocarse en la O del OK y que de esa manera la zona interior de la O ocupe bastante pantalla.

La mano y el brazo quedan fijas en ese lugar y el joystick derecho simplemente mueve la cámara con la mano fija en la visión del jugador, no importa que right trigger o botón derecho del ratón estén pulsados. Bloquea todo movimiento del brazo con el resto de controles.

Posición: Por defecto con la muñeca ligeramente levantada y girada viéndose claramente la pose.
Gesto: Pulgar e índice flexionados.

Pistola

Acción: Hace de linterna.
Funcionamiento: El dedo gordo se junta al indice y se separa para encender o apagar la linterna..
Posición: Apuntando hacia adelante como se ve en la imagen.
Gesto: Índice, corazón y pulgar extendidos, el resto flexionados.

Cuernos


Acción: Captan una vibración, al seguirla te lleva hasta un lugar de interés.
Funcionamiento: Meñique e indice vibran ligeramente.
Posición: Levanta la muñeca posicionando los dedos mirando hacia arriba
Gesto: Todos flexionados menos meñique e indice.

Fuck you

Acción: Nada, solo es decorativa.
Funcionamiento: Se lanza la palabra “Jodete” desde el player hacia adelante.
Posición: Levanta la muñeca posicionando el dedos mirando hacia arriba y la palma hacia el jugador.
Gesto: Todos flexionados menos corazón

Perro

Acción: Si se hace haciendo sombra, la sombra da consejos al jugador.
Funcionamiento: El meñique se junta al resto de dedos y se separa como si el perro ladrara.
Posición: Gira un poco la muñeca mostrando la palma hacia el jugador
Gesto: Sólo el índice flexionado.



Triple paz

Acción: Por establecer. Puede usarse para cosas místicas como viajar en el tiempo o teleportarse.
Funcionamiento: Todos los dedos se flexionan y extienden.
Posición: Gira un poco la muñeca mostrando el dorso de la mano al jugador y los dedos apuntando al cielo.
Gesto: Solo el anular flexionado.



Puzles
Campanas
Solo se puede interactuar estando a 1.8m de la campana.
Solo se puede interactuar con la pose: Point, pulsando R2 (mantenido) y L2.
La campana se moverá, balanceándose de izquierda a derecha en el eje X de -45º a 45º de una forma suave y orgánica imitando el movimiento de una campana al tintinear.
Se ha de preparar para lanzar un sonido. (Aunque aun no se tiene el clip de audio)
Cada campana, aunque tiene su comportamiento por separado, forma parte de un puzle en el cual, habrá 3 campanas (aunque se podrá escalar a más campanas en el futuro) las cuales se han de tocar en un orden específico. Cuando se han tocado en el orden correcto, se ha de abrir la puerta WallDoor_MainEntranceFront.

Interactuar
Pulsando R2 + el joystick derecho la mano se mueve libremente . Al entrar en contacto con ciertos objetos como una puerta o un documento interactúa automáticamente.
Puertas
El personaje ha de estar pegado o muy cerca de la puerta para poder abrirla.
Con pulsar R2 y acercar la mano al pomo con el joystick derecho:
El sprite de la mano cambia mientras está abriendo la puerta, cuando deja de abrirla vuelve a cambiar a su sprite inicial.
La puerta se abre “pegandose” a la mano como si esta sujetara el pomo. Empujando el joystick aún más la puerta al tener una apertura de unos 10º se termina de abrir del todo automáticamente, no hace falta empujarla entera con el joystick.
La puerta siempre se abre en dirección contraria al jugador.
Las puertas se abren en arco quedando pegadas a la pared en el extremo opuesto al que está el pomo.
Las puertas, una vez abiertas, se quedan abiertas para siempre.
No todas las puertas se pueden abrir solo con la mano. El sistema debe de estar preparado para puertas que necesitan de otro evento para ser abiertas.
Si la puerta no se puede abrir solo con la mano, el pomo temblará ligeramente.
Para nuevas puertas, utiliza GameObject → Metroidbrainia → Test Hand 3D → Prepare Scene Doors.

Documentos
A lo largo del escenario se encontrarán documentos con los que el personaje podrá interactuar.
El personaje ha de estar pegado o muy cerca del documento para cogerlo.
Con pulsar R2 y acercar la mano al documento con el joystick derecho:
El sprite de la mano cambia automáticamente, cogiendo el documento, a un nuevo sprite (hand_hold.png) .
El documento siempre será un sprite plano mirando a cámara para que el player pueda leerlo.
El documento se queda “agarrado” (o sea el sprite del documento junto al sprite de la mano, estando la mano en una capa superior al documento para que parezca que lo sujeta) a la mano mientras el jugador mantiene R2. También puede seguir moviendo libremente el brazo y con él, el documento.
Al soltar R2 el documento vuelve a su ubicación inicial en el world space (sobre una mesa, en el suelo, etc) y la mano vuelve también a su sprite inicial.
Sobre el documento:
Como dije anteriormente el documento será un sprite junto a la mano.
Cada documento tendrá su propio sprite.
Los documentos podrán tener texto o no. El texto de los documentos deberá cambiar según el idioma elegido.
GameObject → Metroidbrainia → Test Hand 3D → Prepare Document Interaction

Interruptores de luz
Solo se puede interactuar estando a 1.8m del interruptor
Solo se puede interactuar con la pose: Point, pulsando R2 (mantenido) y L2.
El interruptor cambiará solo el switch del botón. Encendido es con la parte de abajo más protuberante que la de arriba y viceversa.
Se ha de preparar para lanzar un sonido. (Aunque aún no se tiene el clip de audio)
Apagará o encenderá una luz o varias.


Traspasar paredes
Hay ciertas paredes que se pueden traspasar.
Son sólidas en todo momento excepto cuando están totalmente fuera de la vista. Si es así se pueden traspasar (Ej: de espaldas)
Una vez traspasadas, y estando el jugador del otro lado de la pared, esta queda traspasable incluso si se está mirando.
Si se vuelve a traspasar al lado original, la pared vuelve a su estado original. (No traspasable. A no ser que no se esté mirando a ella)
Cuando la pared es traspasable, cambia a semi transparente (usa el material Wall_Transparent). Cuando no lo es, deja de ser semi transparente (retoma su material original).
Opciones
Pulsando Start o Esc se congelará la imagen y se mostrará la pantalla de pausa.
Las opciones serán:
Salir del juego: Al pulsar sobre esto se cierra la aplicación.
Cambiar de idioma: Se muestran dos banderas de dos idiomas diferentes, al seleccionar la correspondiente el idioma del juego cambia.
Se puede navegar por las distintas opciones con la cruceta o joystick izquierdo del gamepad o posicionándose encima con el puntero del ratón.
Se aceptan las opciones con el botón South en gamepad o con click izquierdo del ratón.
Al volver a pulsar Start o Esc se sale de la pantalla de pausa.
Idioma
El juego ha de tener soporte para diferentes idiomas.
El idioma por defecto será español (por ahora)
El idioma se podrá cambiar en cualquier momento desde la pantalla de opciones.
Se han de traducir los textos de la UI así como los textos in-game.
Se ha elegido el Asset Localization de Unity. Toda la localización se hará a través de este.
Mapa
Al darle al botón select en gamepad o M en teclado se abre el mapa.
Al mostrarse el mapa, el resto del juego se congela.
El cursor se puede mover tanto con joystick derecho como con el ratón
El mapa consta de dos pestañas, mapa y descubrimientos. Se puede navegar entre ellas haciendo click sobre ellas o con Left Bumper y Right bumper
La pestaña mapa muestra un mapa de la casa y se va dibujando a medida que se va descubriendo. Cada habitación tendrá iconos de documentos y/o interrogaciones de cosas por descubrir.
Los interrogantes cambiarán de icono cuando se hayan resuelto.
Al hacer click sobre documentos, interrogantes o interrogantes resueltos se irá al nodo de descubrimiento que le corresponda. 
Las habitaciones se pueden seleccionar, mostrando a la derecha un resumen de la habitación y de las cosas descubiertas en ella.
En el resumen de la habitación aparecerán los iconos de documento, interrogante o interrogante resuelto si los tuviera con el título del descubrimiento al que pertenecen.
La pestaña descubrimientos muestra un esquema de todas aquellas cosas importantes que se hayan ido descubriendo y cómo se relacionan. Al seleccionar un descubrimiento, este se expandirá hacia abajo mostrando un pequeño resumen del descubrimiento.
Se pueden seleccionar tanto habitaciones como descubrimientos con el cursor o navegando entre ellos con los botones de dirección del gamepad.
Cada vez que se entrá en una habitación durante el juego se muestra un gif en la pantalla y sonará un pequeño audio notificando que se ha dibujado una nueva habitación en el mapa.
Cada vez que se interactúe con un documento o con algún objeto durante el juego se muestra un gif en la pantalla y sonará un pequeño audio notificando que se ha dibujado un nuevo descubrimiento en el mapa.
Cada vez que se entre al mapa y haya un nuevo descubrimiento o habitación, habrá una pequeña animación dibujando la nueva animación o descubrimiento, dependiendo de la pestaña en la que se entre.
La animación de las habitaciones consta de un fundido de invisible a visible. Durante la animación el mapa no es interactuable. Al seleccionar una habitación si hay algo que añadir al resumen en texto también aparecerá gradualmente.
La animación de los descubrimientos consta de un fundido de invisible a visible y luego se traza una línea (si aplica) conectando con otro descubrimiento.  Al seleccionar un descubrimiento si hay algo que añadir al resumen en texto también aparecerá gradualmente.
Se podrá hacer zoom tanto en las habitaciones como en los descubrimientos.

Elementos ambientales
Televisor
Un televisor está encendido por defecto o se enciende en algún momento disparado por un evento.
Ha de mostrar una animación, generalmente en loop, en la pantalla del televisor.
Emite luz desde la pantalla. Esta luz no ha de ser fija sino que parpadea imitando a una televisión.
Un texto se ve encima de la pantalla y se hace más o menos grande dependiendo de la distancia del jugador.
El texto está fijo en la escena pero rota, siempre mira hacia el jugador, de manera que va rotando según este gira para que pueda leerlo en todo momento.
También reproduce un sonido que aumenta o disminuye según la distancia del jugador.
Audio
No poder abrir. Traqueteo del pomo.
Abrir: Chirrido de la puerta según se abre.
Abrir: Chaqueo de la puerta al abrirse.
Clic del interruptor de luz.
Chispas en interruptor de luz.
Pasos propios.
Tintineo de campanas
Lápiz dibujando en papel
Pequeño beep cuando se añade algo al mapa.

Diseño
Documentos
Pista campanas abren puertas (Veronica)
Nota símbolo Ø (Veronica)

Cómo usar el apuntar con el dedo. (Veronica)
Mapa
Descubrimientos
Campanas
Habitación con campanas
He encontrado una extraña habitación con cuatro campanas y una gran puerta.
Tipo: Interrogante
Posición: centro.
Se relaciona con: Nada.

Nota campanas
Encontré una nota que mencionaba el uso de una campanilla para abrir una puerta.
Tipo: documento
Posición: izquierda.
Se relaciona con: Habitación con campanas

Plano campanas
En el estudio hay un plano de una parte de la casa donde había dibujadas varias campanas en diferentes tamaños.
Tipo: Interrogante
Posición: Arriba.
Se relaciona con: Habitación con campanas

Memo pasaje secreto
En el pasaje secreto encontré una nota que decía: Eres más capaz de lo que parece, solo tienes que intentarlo.
Tipo: documento
Posición: izquierda- arriba.
Se relaciona con: Nota campanas

Interruptor defectuoso
En el estudio hay un interruptor echando chispas.
Tipo: Interrogante
Posición: arriba-izquierda
Se relaciona con: Plano campanas.

Habitación oscura
Una habitación está totalmente a oscuras..
Tipo: Interrogante
Posición: arriba-derecha
Se relaciona con: Interruptor defectuoso.

Posters interactuando
En el pasaje secreto hay varios posters de manos interactuando con cosas colgando de la pared.
Tipo: Interrogante
Posición: arriba-derecha
Se relaciona con: Habitación con campanas.
Icono transparencia
Icono en la pared
En el comedor hay un extraño icono pintado en la pared.
Tipo: Interrogante
Posición: arriba-centro.
Se relaciona con: Memo pasaje secreto.

Nota con icono extraño
Encontré una nota hablando de ceguera y traspasar paredes.
Tiene el mismo icono que vi en el comedor.
Tipo: documento
Posición: arriba-derecha.
Se relaciona con: Icono en la pared

Cuando se marcan como resueltos los descubrimientos:
Habitación oscura e interruptor: Al encender la luz.
Icono en la pared: Al traspasar la pared de espaldas.
Habitación con campanas y plano campanas: Al tocar las campanas correctamente.
Posters interactuando: Al tocar las campanas correctamente O Al encender la luz. 

Habitaciones
Recibidor
Notas:no
Interrogantes: 1.
Hay un televisor encendido. Parece emitir noticias.

Habitación campanas
Notas:No
Interrogantes: 1.
He encontrado una extraña habitación con cuatro campanas y una gran puerta.

Sala de lectura
Notas:No.
Interrogantes:No.

Estudio
Notas:No
Interrogantes:2
La habitación está apagada, parece haber un interruptor echando chispas.
(Una vez encendida) Hay un plano de una parte de la casa donde están dibujadas varias campanas.

Dormitorio
Notas: 1
Nota con un icono extraño.
Interrogantes: No.

Baño
Notas: no.
Interrogantes: no.

Comedor
Notas: no.
Interrogantes: 1.
Hay un icono extraño pintado en la pared.
Cocina
Notas: 1
Notas campanas.
Interrogantes: no

Pasaje secreto
Notas: 1
Memo pasaje secreto.
Interrogantes: 1
Hay varios pósters en la pared de manos interactuando con cosas.
Pantalla de título
Es una pantalla de título sencilla y minimalista.
Tiene una imagen de fondo y hasta cuatro botones.
Los botones serán en forma de texto únicamente. Al pasar por encima cambiarán de color resaltado a rojo brillante. Al pulsarlo volverán a su color original.
Los textos de los botones obtendrán su texto dependiendo del lenguaje de Localization.
Los botones deben de ser legibles en cualquier resolución. 
Se navegará entre ellos con el cursor del ratón y click izquierdo para aceptar o con left joystick/ cruceta y button south para aceptar, para gamepad.
Los cuatro botones en mismo orden que se deben de mostrar:
“Start New Game”: Al clicar, comienza el juego. Si se detecta un archivo de guardado se muestra un pequeño aviso en el centro de la pantalla diciendo: “Esto borrará tu actual partida guardada. Continuar?” junto a dos botones que dicen “Si” y “No”. Si se pulsa “Si” se inicia el juego sobreescribiendo la partida guardada. Si se pulsa “No” se cierra el aviso sin hacer nada más.
Continue: Solo se muestra si se detecta un archivo de guardado. Continua la partida cargando el archivo de guardado.
Options: Al clicar, se mantiene la misma imagen de fondo; los botones desaparecen y se muestra una pantalla con las opciones.
Salir del juego: Al clicar, cierra el juego.
Las opciones:
Lenguaje: se muestran las banderas del lenguaje disponible una al lado de la otra. Similar al menú de pausa del juego.
Como se cierran las opciones: En teclado + raton: Se muestra un icono de cerrar, al hacer click cierra la pantalla de opciones. Gamepad: botón east.
Tanto al comenzar un juego nuevo como al continuar una partida guardada se cargará la escena Prototype. Al estar todo el juego en una sola escena se ha de valorar el crear una pantalla de carga con todo lo que ello implica.

Sistema de Guardado
Se guarda siempre en el mismo slot. No hay diferentes. Desde el menú de inicio se puede continuar la partida guardada o borrar la partida en curso y empezar una nueva.
Lo que se guarda:
Eventos especiales: Puerta campanas abiertas, interruptor del estudio encendido.
Todo lo relacionado con mapa y descubrimientos: Habitaciones, iconos, iconos resueltos, nodos, conexiones, variantes de habitación.
Configuración de las opciones.
Cuando se guarda:
Al cerrar el juego.
Al hacer un nuevo descubrimiento o una nueva habitación.

Historia
Antes de empezar el juego se ve una pantalla negra y unas letras que dicen:
“He tenido el sueño más extraño de mi vida
Soñé que estaba en una casa que no era mía
no había ventanas y no encontraba la salida.
No se si he dejado de soñar…”

El personaje se despierta en una casa extraña.

El protagonista tenía una vida soñada. Una mujer que le quería y un niño de 6 años que le idolatraba, un trabajo que pagaba las facturas de sobra pero él quería más, quería viajar más, experimentar más, vivir más, nada era suficiente. En consecuencia de esto empezó a descuidar lo importante: perderse las primeras veces de su hijo, faltar a compromisos, no pasar tiempo con su familia, descuidar a su esposa. Hasta que llegó el fin del mundo. Lo pillo solo trabajando en la oficina. No le dió tiempo ni de pensar en nadie. La onda expansiva de la bomba nuclear acabó con él en un segundo.

En su paso por la casa ha de darse cuenta de cómo murió, de lo que perdió teniéndolo todo y de aceptarlo.

Como representar esto:
Imágenes de una vida feliz. Familias felices, niños jugando, besos de pareja, vacaciones. Todo esto en aquellas habitaciones destinadas para el protagonista. Luego esas mismas imágenes tachadas y vandalizadas, una frase enorme escrita en grafiti diciendo “QUIERO MÁS!”, simbolizando que eso se acabó por ansias de más. 
Documento diciendo cosas como: “lo tenía todo, todo aquello por lo que muchos sueñan y lo dejé pasar”
“Nada te llenaba, te perdiste los primeros pasos de Pepito. Tu mujer te echaba de menos”
“Querías más, más dinero, más viajes, más diversión y solo tenías menos”
“El mundo estaba convulsionando, era momento para estar en familia. Tu no pensabas así”
“-Hey, esta noche se sale, te recojo después del trabajo”
Mensajes de tu mujer a un familiar contándole lo que tu haces sin juicio simplemente esperando que estés más con ellos.

Verónica

Verónica vivía con su madre en un pequeño pueblo de mediados de los 70, su padre las abandonó cuando ella era solo un bebé, dejó una nota disculpándose por ser un cobarde. A pesar de eso vivían medianamente bien. Cuando tenía 9 años empezó a desarrollar una rara enfermedad que afectaba a sus músculos y huesos. Al principio le costaba hacer cosas básicas como caminar o comer. Poco a poco esas mismas tareas eran casi imposibles de hacer sin un dolor extremo. Su madre, Nora, se volcaba en ella, ayudándole en todo mientras sacaba tiempo para hacer trabajos aquí y allá. Vivían con lo justo, Nora se desvivía por Verónica que no mejoraba sino todo lo contrario y los médicos no le daban esperanzas. Quizás podría vivir otros 10 o 20 años pero siempre con dolores y siendo dependiente. Nora se contentaba con las noches de televisión junto a su hija.

Así pasaron 5 años, Veronica cada año empeoraba, al quinto año empezó a perder la vista. ya ni siquiera podía ver televisión y leía con una lupa enorme pegada al hombro. Dejó de ir al colegio a los dos años de empezar su enfermedad, casi no tenía amigos ya que vivía recluida en casa y no podía salir a jugar. Veía a los niños de su edad jugando fuera en el parque e imaginaba correr con ellos, subirse a los árboles, jugar, hablar y reírse. Como niña adolescente empezó a notar cambios en su cuerpo pero siempre opacados por su estado. Mientras su madre se veía cada vez más destruida, sin vida social, casi sin dormir y 100% del tiempo ocupada trabajando o cuidandola. Veronica llegó a una conclusión: aceptó que su vida no iba a cambiar pero sí podía hacer que la de su madre cambiara. Quitándose la vida ella por fin ambas podrían descansar. 

Un día que su madre salió a trabajar por un par de horas Verónica reunió el valor y las fuerzas que le quedaban. Fué al baño y con un gran esfuerzo y dolor abrió el grifo de la bañera y puso el tapón. Cuando se hubo llenado lo suficiente se lanzó dentro de cabeza, para su sorpresa, cuando estaba a punto de ahogarse su cuerpo luchó pese al dolor pero ya era demasiado tarde, estaba en una posición demasiado complicada como para poder salir y allí quedó.

Al tiempo llegó su madre y allí la encontró con más de medio cuerpo sumergido en el agua de cabeza. Fué demasiado para Nora, nunca pudo recuperarse de aquello. La enfermedad de Verónica era durísima pero llevadera. Tenía a su hija consigo. Ahora no tenía nada, soledad y vacío.

Notas de Verónica (10):
Nota del padre: carta que deja el padre de Verónica cuando las abandona.
Explica el trasfondo y situación de Veronica. (Prescindible)
Panfleto enfermedad rara aun por diagnosticar: Panfleto explicativo sobre la enfermedad. 
Explica la enfermedad de Verónica y sus impedimentos y dolores.
Carta de renuncia laboral de Nora: Carta que escribe Nora para renunciar a su trabajo.
Explica cuando empezó la enfermedad y la nueva situación de Nora.
Nota en la nevera: Nota de Nora a Veronica diciendo que se ha ido a trabajar que se ven esta noche para una noche de tele y palomitas.
Carta de Veronica sobre la vista: Página del diario de Verónica.
Explica la pérdida de visión y muestra el icono.
Nota por debajo de la puerta: Nota que dejan los niños del parque bajo la puerta de casa de Verónica.
Explica las ansias de Verónica por salir pero no puede desde la perspectiva de los niños que la ven desde fuera. (se puede apoyar con material ambiental)
Diario personal de Verónica: Página del diario hablando sobre los cambios en su cuerpo.
Humaniza al personaje.
Informe médico: Informe de situación sobre la enfermedad de Veronica.
Da contexto sobre el futuro de Verónica y cuánto tiempo ha pasado.
Informe de cuentas: Cuentas hechas por Nora. 
Explica la situación tan ajustada de la familia.
Nota de suicidio: Página del diario donde Verónica explica su decisión de morir.
Explica por qué y cómo se suicida.

Morgan
Morgan se graduó con honores en la carrera de arquitectura a finales de los 90 para una prestigiosa universidad y cursó dos masters finalizando a la edad de 27 años. En la carrera conoció a Julia una chica de su clase de Geometría Descriptiva con la con la que se fué a vivir poco después de finalizar los estudios. Julia dió el gran paso de dejar una buena carrera en una prestigiosa universidad para perseguir su sueño abriendo una tienda de ropa confeccionada por ella misma aunque a Morgan no le pareció buena idea. Tras finalizar los estudios Morgan empieza a trabajar en un pequeño estudio de arquitectos donde, como becario no le pagan demasiado. La pareja puede vivir bien pero sin comodidades, Morgan culpa a Julia de no tener más ambición mientras él se mata a trabajar. Julia por su parte le reprocha vivir sólo pensando en el trabajo.

Pasan 4 años, Morgan consigue un trabajo en un estudio de arquitectos muy reputado. Es entonces cuando Julia espera que le proponga matrimonio y empiece a pasar más tiempo con ella. En cambio Morgan pasa los dias en el despacho y las noches en su estudio descuidando la relación por completo. Durante los siguientes tres años Morgan asciende en su empresa gracias a una dedicación total a la vez que hace de menos el pequeño negocio de su novia. Un día, después de una gran bronca Julia se emborracha, engaña a Morgan y termina dejándolo. Morgan se traga su odio y depresión de la única manera que sabe, trabajando. Trabaja durante jornadas de 14 horas, 6 o a veces 7 días a la semana. Tras casi un año a este ritmo y dependiendo en ocasiones de medicación para poder continuar ocurre la tragedia. Reuniones con clientes, con jefes y con ingenieros, visitas a edificios y planos, muchos planos. Las personas se mezclan, los edificios, las perspectivas, las medidas. ¿Esta era la columna del cuadrante 28 o la del 18? Entregas ajustadas y presión desde seguridad del ayuntamiento. La medicación ayuda pero juraría haber visto a Julia en el salón bebiendo vino y viendo la tele. Durante una visita a un edificio en obras diseñado por él en el que también hacía de director de obra, un error de cálculo y uno de los pilares de carga colapsa derrumbándose una parte del edificio. Mueren 7 personas él incluido y otras tantas heridas.

Notas de Morgan (11):
Diploma de graduación: Diploma de graduado como arquitecto. 
Explica el contexto de Morgan como arquitecto. (mejor como material ambiental)
Transcripción mensajes msn messenger: Conversación entre Julia y Morgan tras su primera cita. 
Explica cómo y cuándo empezaron a salir.
Octavillas apertura de tienda: Panfletos anunciando la apertura de la tienda de Julia.
Explica el cambio de rumbo de Julia hacia su pasión. (mejor como material ambiental)
Conversación Julia y amiga: Conversación entre Julia y una amiga explicando la última gran bronca entre ella y Morgan acerca del dinero y la ambición.
Carta de contratación: Carta de contratación del nuevo y prestigioso estudio a Morgan.
Explica el cambio de trabajo y las nuevas perspectivas laborales de Morgan.
Diario de Julia: Página del diario de Julia donde habla de sus esperanzas de matrimonio gracias a las nuevas perspectivas.
Explica que Julia aún quiere a Morgan y lo que espera de él.
Agenda de Morgan: Agenda del nuevo trabajo de Morgan donde se ve que todo su tiempo está dedicado a la empresa. Se ven citas con Julia tachadas y reemplazadas por temas de trabajo.
Explica su vuelco total en el trabajo y desprecio a la pareja.
Conversación Morgan y un amigo: Morgan hablando muy mal de Julia a un amigo, explicando que le ha puesto los cuernos pero que no importa que está muy ocupado y no puede hablar.
Explica la ruptura y deja entrever que su adicción por el trabajo es más importante.
Prospecto médico: Prospecto de medicamento ilegal para aumentar el rendimiento laboral.
Explica la vorágine de la adicción al trabajo donde está metido Morgan. (mejor ambiental)
Planos de la habitación que colapsa: Varios planos de la habitación que colapsará. No se sabe cual es el correcto. En algunos se ve una columna, en otros no. Esto tendrá repercusión jugable a modo de puzle.
Recorte de periódico: Recorte de periodico con la noticia de la tragedia. Morgan era el arquitecto y jefe de obra, en los planos se observa un error de cálculo con una de las columnas de carga. No fue correctamente supervisado 
y finalmente cedió.
Muestra a Morgan como culpable del accidente y por tanto de la muerte de sus compañeros.

David
Año 2025, David conoció a Elena de fiesta y fué amor a primera vista. Ambos compartían casa así que no duraron mucho en irse a vivir juntos. Al poco, David consiguió trabajo como ingeniero informático y a Elena no le iba mal como enfermera así que como pareja joven que eran, vivían la vida al máximo: fiestas con amigos, comidas en los mejores restaurantes, viajes a lugares exóticos, visitas culturales, compras de todo tipo… Tenían la vida que querían pero David ya empezaba a tener un resquemor. Empezaba a sentirse inquieto, ansioso por la siguiente fiesta. por la siguiente compra.

Un día llegó una noticia inesperada pero bienvenida, iban a ser padres. Elena vivió un buen embarazo haciéndose a la idea de lo que venía. David siguió con su vida aplazando lo que vendría. “No me cambiará mucho la vida”, pensaba él. 9 meses después, en 2028, llegó el pequeño Liam. Los primeros meses fueron duros para David, un bebé lleva mucho trabajo y empezó a tener luto por su anterior vida y con ello ese resquemor que sentía se convirtió en ansiedad. En lugar de tratarlo con un profesional, trató de sentirse mejor a base de recuperar su anterior vida intentando no descuidar a su mujer y a su hijo. El primer año de vida de Liam fué más o menos bien. David se encargaba poco pero Liam era un niño muy tranquilo y solo necesitaba a su madre. El segundo año la cosa se empezó a torcer. Varias guerras estallaron y parte de la familia de Elena se fue a vivir con ellos. A David le pareció genial porque más gente se podría ocupar del niño y le dejaba más espacio para él. Elena cada vez estaba más harta y cansada. David salía de noche y volvía tardísimo y borracho. Al día siguiente trataba de compensarlo estando con ellos pero muchas veces la resaca lo impedía. La guerra se acrecentaba, las noticias no eran esperanzadoras y David se iba de viaje con sus amigos mientras Elena y su familia quedaban asustados y cuidando a Liam. 

David muchas veces se arrepentía. Se decía a sí mismo que esta era la última fiesta, que ya no haría ningún otro viaje. Prometía cosas que luego no cumplía y cuando había grandes broncas con Elena se defendía diciendo que trabajaba mucho y que necesitaba tiempo para él. Sus amigos más cercanos le increpaban por su comportamiento. “Tienes lo que muchos desean y lo estás arruinando todo” le decían pero David no lo veía. Solo veía ataduras y obligaciones.

La guerra se acrecentó. Mucha gente construía refugios nucleares o compraba puestos en los que había vacíos. Elena vivía muerta de miedo, en ocasiones normales habría dejado a David pero en esta situación lo necesitaba. Él decía que estuviera tranquila que no pasaría nada y con esta desidia no daba ningún paso en pos de defender lo único importante que tenía. 

Un día como cualquier otro David cogió el coche y condujo durante la hora que le separaba del trabajo. A media mañana, hubo una gran sacudida y se fué la luz, algunos compañeros corrieron a poner la radio. Había caído una bomba nuclear cerca del centro de la ciudad, gran parte quedó arrasada. David no podía creer lo que oía, su casa estaba en esa zona. Paralizado por el miedo, ni tan siquiera lágrimas salían de sus ojos tratando de comprender lo que pasaba. Así se quedó cuando una segunda bomba impactó no muy lejos del complejo de oficinas donde él trabajaba. Un destello cegador por las ventanas y de repente, la nada.

Notas de David (18):
Fotos de fiesta: Fotos de la fiesta donde se conocieron Elena y David. (Material ambiental)
Contrato de alquiler: Contrato de alquiler de la casa donde se fueron a vivir David y Elena.
Fotos de viaje, recibos de restaurantes y ropa: Fotos de fiestas, de destinos paradisiacos, recibos de compras.
Explican la vida que tenían Elena y David antes de tener a Liam (Material ambiental)
Conversación corta entre David y un amigo: Conversación en la que David explica a un amigo que la última fiesta fué un poco aburrida y que la próxima vez hay que hacer algo mucho más grande.
Explica el ansia que empieza a crecer dentro de David.
Prueba de embarazo positiva junto a carta de Elena a sus padres: Elena cuenta a sus padres la buena noticia de su embarazo y que están muy contentos por lo que viene.
Mensaje de texto: David le dice a un amigo en referencia al bebé que viene. “Estoy muy contento, no creo que un bebé me cambie tanto la vida”.
Partida de nacimiento: Partida de nacimiento de Liam con Elena y David como padres.
Mensaje de chat: David en un grupo de chat con sus amigos les confiesa que echa de menos salir de fiesta, que cuando se monta una gorda que está muerto por salir.
Conversación de Elena y una amiga: Elena cuenta a su amiga que Liam es un niño tranquilísimo, duerme bien y lo único que pide es pecho. También comenta que David podría estar un poco más con ellos que espera que cambie.
Explica la distancia que empieza a haber entre ellos y David.
Carta del padre de Elena: El padre de Elena les pide mudarse con ellos, están asustados por la creciente crisis y cree que han de permanecer unidos.
Transcripción de una pelea: Bronca entre David y Elena. Esta le increpa sus salidas de fiesta, las borracheras y los intentos fallidos de compensación.
Explica el pasotismo durante el segundo año de vida de Liam.
Mensaje de Elena: Elena agradece a David haber salido con ellos al zoo. Lamenta que este estuviera apagado debido a la resaca.
Recordatorio de viaje: Correo de un amigo recordando a David un viaje de fin de semana. Comenta que se escape de su familia un finde.
Texto de arrepentimiento: Texto de David a Elena arrepentido por no pasar tiempo con ellos, prometiendo compensarlo y cambiar.
Mensaje de un amigo de verdad: Un verdadero amigo tratando que David vea la realidad, que está descuidando lo más importante.
Conversación entre David y el padre de Elena: David dice que un refugio nuclear es una bobería, que no pasará nada y es carísimo.
Informe de bajas 1: Informe militar sobre las bajas producidas por la primera bomba. Entre ellas se encuentran Elena y Liam.
Informe de bajas 2: Informe militar sobre las bajas producidas por la segunda bomba. Entre ellas se encuentran David.


Point,  Ok,  Pistola, Cuernitos, Fuck you, Perro, Paz+meñique


Idea global
¿Qué quiero que sienta el jugador?
Miedo/ Suspense: Encerrado en una casa antigua, extraña, oscura. Sentimiento de no estar solo.
Humor: Pequeñas pinceladas, notas, documentos…
Sentimiento de pérdida: Separado de su familia, no podrá ver crecer a su hijo pequeño. Historias de otras personas. 
Crecimiento personal: Siempre pude salir de la casa, solo que no estaba preparado.

¿Por qué el jugador está encerrado en la casa?
El jugador ha muerto y no lo sabe. Se ha desatado el caos en la tierra y gran parte de su población ha muerto.

¿Qué es esta casa, por qué estoy aquí y qué me impide marcharme? 
La casa es una representación del mundo al que van algunas almas que aún no están listas para ascender. En la casa se entremezclan historias de almas perdidas como la del jugador.
Aún no puedes marcharte de la casa porque todavía no has sido capaz de aceptar tu propia vida. 
 
¿Qué tiene que conseguir el jugador para ascender?
Comprender que la vida es pasajera.
No vivir en el futuro, disfrutar el presente y abrazar el pasado.
Aceptarse a sí mismo y a sus acciones.

Notas (A partir de aquí son todo ideas, no tienen por que entrar en el juego)
Ideas sobre bloqueos
Dos puertas oscuras, una al lado de otra. Al entrar en cualquiera se vuelve a la posición inicial. Mediante el signo Ok se revela que secuencia de entrada se ha de hacer para finalmente acceder.
Colores como números.
Acontecimientos en horas pares o impares.
Habitaciones en las que se puede viajar al pasado. Se descubre una regla: Por ejemplo: Al hacer un gesto frente al espejo se viaja X atras en el tiempo. Afecta solo a esa habitación, al salir o volver a interactuar se vuelve al tiempo presente.
El personaje llega a una estancia donde una de las puertas está abierta pero en el techo de la pared. A la altura del jugador, “encima” de la puerta, hay una placa vacía, al verla a través del gesto OK vemos el icono para poder traspasar la pared.. De esa manera unimos a Morgan, Veronica y el protagonista. 

Gestos.
Ok: Revelas cosas que de otra forma no ves. Como por ejemplo un icono de traspasar pared. O quitas paredes para poder pasar. O puedes ver algo solo a través de eso pero no lo destapas para siempre.
Pistola: Hace de linterna. Puede haber un ventanuco extraño y todo oscuro al otro lado. Con la linterna alumbras al otro lado y ves una pista.
Cuernitos: Captan una vibración, al seguirla te lleva hasta una pista.
Fuck you: Disparas el texto fuck you hacia adelante. No tiene uso, es solo una mecánica de risas.
Perro: Puedes hacer la sombra de un perro y este te habla y te da consejos.
Paz+meñique: Signo extraño, se puede usar para cosas misticas. Tipo viajar en el tiempo, teleportarse o algo así.

Las habitaciones de la casa en principio parecen que pertenecen todas a una misma casa pero poco a poco se va notando que algunas habitaciones pertenecen a diferentes personas. En una misma habitación podemos encontrar notas que hablan de personas ajenas a nosotros. Y poco a poco iremos hilando que esas habitaciones han existido en casa totalmente distintas. Por ejemplo: podremos encontrar una nota que hable de un determinado objeto de la habitación, de un país determinado o vivencias completamente separadas.

Grandes misterios:
La puerta cerrada de las campanas.
Unas escaleras “infinitas” tras la ducha.
Un pasillo con un viento que te empuja y no puedes pasar.



Prueba del pasado presente y futuro.
Un pasillo con tres estancias. La primera, el pasado aprendes algo para la siguiente y un puzle. La siguiente, el presente, necesitas algo del pasado, aprendes algo nuevo y un puzle. La última el futuro pones en práctica lo aprendido. Cada estancia tiene un texto: la estancia en la que estás dice: disfruta el presente; la que has pasado dice: este es tu pasado; la de delante dice: este es tu futuro. El objetivo de la prueba es aprender del pasado, disfrutar el presente y no adelantar tu futuro.

El gesto del OK revela cosas que de otra manera no se podrían ver.

Final del prototipo: se abre la puerta de la campana y solo hay una pared con un documento que pone: “...Si solo hubiera tirado del tapón de esa bañera…” Al ir a la bañera y tirar del tapón, baja el agua y luego la bañera revelando un pasadizo secreto. Al bajar, termina el prototipo.

Las habitaciones donde muere cada uno han de ser claves para la resolución de cada historia. El baño para Veronica con la bañera. Pueden ocurrir diferentes cosas con la bañera que el jugador tiene que descubrir. La sala del derrumbamiento de Morgan puede tener 6 columnas y pintados los puntos cardinales en la sala. Las 6 columnas pueden ser una referencia a las 6 personas muertas por su culpa. Puede que solo hubiera una columna pero Morgan todo el rato trata de pensar en columnas y fallos cuando lo importante son las personas.

Puedo ponerle un reloj hexagonal o muy característico al jugador en la mano. De esta forma puedo luego identificarlo como el propio jugador cuando quiera revelar que has estado hablando de él durante la historia.


Conocimiento también es aprender cómo se comporta algo. Por ejemplo: la arena en gemelo brasa sube y te puede matar. En el juego puedo poner habitaciones que se comporten de ciertas maneras.

En la tv al principio del juego tengo que poner algo que incita la curiosidad del jugador. Algo que plantee una de las grandes preguntas del juego. Se puede poner un noticiero donde insta a la población a quedarse en casa, cerrar puertas y ventanas, buscar refugio. De esa forma el jugador piensa que el protagonista se ha metido en la casa huyendo de algo.

Humaniza a Veronica y Morgan. Que hagan chistes o hablen de cosas comunes, objetivos, pequeñas cosas

Debería de además del mapa y descubrimientos tener un diario para ir apuntando las intrahistorias de los NPCs y la propia








Baños de Verónica
Salas de Morgan
Regla principal
Percepción y ausencia
Estructura y geometría
Qué aprende inicialmente
Cómo influye la observación
Cómo interpretar espacios imposibles
Elemento recurrente
Bañeras
Columnas y planos
Revelación narrativa
La muerte de Verónica
La negligencia que provocó el derrumbe
Descubrimiento jugable
Una nueva aplicación de la regla visual
Una contradicción entre planos y espacio real
Ascenso
Comprender el valor que tenía para Nora
Reconocer su responsabilidad sin excusarla


Personajes
¿Cómo te pone a prueba la casa?
Para todos los que pasan por ella debería de ser igual.
Te muestra varias historias, tú no sabes cual es la tuya para que empatices con todas. No te juzga, te deja a ti hacerlo. 
Primero te introduce el desarrollo de cada historia y personaje
Luego te confronta con lo que ha hecho y sus consecuencias
Luego muestra la culpa
Por último redención y ascenso.

 Veronica, la culpa de existir:
Era una niña normal. Empezó con la enfermedad poco a poco. Su madre se desvivía por ella. Se culpa del malvivir de su madre. Decide morir para así liberar a su madre de la carga que ella misma suponía.
Consigue suicidarse. Su madre no puede soportarlo y se destroza la vida a base de medicamentos y alcohol.
Veronica entiende el sufrimiento de su madre ante la pérdida y valora su propia existencia.
Comprende que su dolor era real pero el de su madre también. Lamenta su decisión al aprender el valor de su vida y se libera de culpa por existir.
Relación con las reglas de la casa:
Incapacidad física: No poder llegar a ciertos lugares? Ver cosas pero no alcanzarlas?
Incapacidad visual. Poder traspasar paredes u objetos al no verlas. 
Culpa por existir. Suicidio para avanzar por ciertos lugares?

Morgan: La culpa de haber causado daño.
Se refugiaba en su trabajo para ocultar su soledad. Muchas horas ocupado. Total productividad. Sentimiento de profundo vacío.
Demasiado estrés. Un fallo decisivo en un plano provoca un derrumbe que mata a 6 trabajadores y a él mismo.
Morgan entiende que si no hubiera forzado tanto su vida a base de trabajo, esto no hubiera pasado y no sería un asesino.
Entiende el valor de la vida, el peligro de los límites y acepta esas 6 vidas como su penitencia.
Relación con las reglas de la casa:
Mediciones complejas: Relacionar números con colores? ¿Cantidad de objetos en una habitación como indicadores para avanzar?
Relación con los espacios: Reglas abstractas sobre habitaciones? Habitaciones dadas la vuelta, geometrías imposibles, mobiliario cambiante…
Conocimiento sobre puertas distintas, diferentes sistemas de apertura o existencia?

Protagonista
Vida perfecta. Mujer encantadora e hijo joven. Trabajo acomodado y sin falta de dinero. Quiere a su familia pero necesita más. Más diversión, excesos, placer, más dinero. La vida sabe a poco cuando lo tienes todo.
El mundo está convulsionando, es momento de estar con los tuyos pero decide otro camino. Mínima atención a su familia y máxima por placeres inmediatos con chutes de dopamina. Como fiestas, otras mujeres y drogas seguidas de sentimiento de culpa en bucle. Finalmente el mundo se rompe, las guerras se acrecientan y algo que él jamás pensó que pasaría ocurre. Una bomba nuclear estalla en su ciudad barriendo todo, amigos, familia y él mismo.
El personaje contempla su vida y nada tiene sentido, se siente inmensamente vacío.
Tenía lo verdaderamente importante delante y no supo apreciarlo. Ya nada puede cambiarlo, solo queda aceptarlo.
Relación con las reglas de la casa:
Mecánica principal de la mano y gestos. Desde el principio tienes algo que vale oro, tu mano. No la valoras (porque no sabes como usarla) pero desde el principio tiene alto potencial. Varios gestos que cambian la interacción con la casa: interactuar con todo tipo de cosas; ver cosas que de otra manera no se puede ver; defenderte o parar cosas que te impiden avanzar, etc.





Bugs o mejoras
Ajustar el tamaño de los textos y la fuente dinámicamente según el documento.
Efecto del televisor
Las pestañas del mapa han de ser más grandes. Un cuadrado para cada una quedaría mejor.
Zoom tanto en las habitaciones como en los descubrimientos
Repensar como diseñar los nodos con la info porque actualmente cabe muy poca información cuando estos se expanden


Prototipo
Una puerta sin pomo, cerrada.
Varias campanas esparcidas por la habitación.
Un recibidor grande, un dormitorio, un despacho, cocina, baño y un pasadizo secreto.
Elementos necesarios para solucionar el puzzle:
Cómo tocar las campanas.
En qué orden.
Por qué las campanas abren la puerta.
En la cocina hay una nota diciendo que el sonido de las campanas abre puertas que no tienen pomo.
En el dormitorio hay una especie de plano con la ubicación de las campanas y un orden.
(El jugador ha de descifrar el mapa).
En el pasadizo secreto se encuentra la manera de cómo tocar las campanas. Se revela que pulsando R2 + X se puede interactuar con el escenario.
Cómo acceder al pasadizo secreto:
En un pasillo hay este icono: Ø aprox.
En el despacho hay una pequeña nota que dice:
“Algunas paredes, cuando no las miras, desaparecen”
y el mismo icono en una esquina.
Volviendo al pasillo con el icono hay que caminar hacia la pared de espaldas; de esa forma la pared se puede atravesar.
Opciones

Por ahora mantener saltar con espacio y shift correr. Sin botones asignados en el gamepad.

## Cuaderno narrativo

`NotebookNote` representa conocimiento narrativo. `MapDiscoveryDefinition` representa conocimiento jugable. Un documento o una observación puede conceder los dos en una sola operación del diario, como ocurre con el documento de campanas. El índice muestra los temas con notas adquiridas y su contador de pendientes.

- **Topic.** En notas normales y automáticas, selecciona Veronica, David, Morgan u Other Notes. El índice usa los títulos localizados de la escena. Los nombres del desplegable solo aparecen en el Inspector.
- **Normal.** Crea un asset en **Create > Metroidbrainia > Notebook > Note** y configura **ID**, **Topic**, **Text** y **Unlock Mode > Normal**. Regístralo en **MapSystem > Map Journal State > Notebook Notes**. Asigna el asset a **Normal Notes** en `NotebookNoteAction`, `MapDiscoveryDiscoverAction` o `EnvironmentalObservationTarget`.
- **Automatic.** Usa el mismo asset con **Unlock Mode > Automatic**. Registra la deducción y todas sus notas normales en el catálogo. En **Required Notes**, asigna cada requisito una sola vez. **Strike Through** empieza desmarcado y permite tachar esa nota al desbloquear la deducción. **New Topic Title** permite elegir un título localizado del mismo tema. El cambio conserva la posición del tema, su contenido y sus pendientes. El índice y el encabezado muestran el título anterior tachado junto al nuevo. El índice permite ocultar y volver a mostrar el título anterior.

La escritura completa marca una nota como leída, tanto al terminar de forma natural como al completarla sobre su fila con clic o con el botón inferior del mando. Cerrar el cuaderno o navegar antes de completarla deja la nota pendiente. Al leer una nota normal se desbloquean las deducciones que ya tienen todos sus requisitos leídos. Si se desbloquean varias, el cuaderno lleva a la primera del catálogo y las demás quedan pendientes. La deducción interactiva sigue congelada.

**MapSystem > Map Screen Controller > Notebook > Deduction Transition Delay** se mide en segundos de tiempo no escalado y vale 1 por defecto. El cuaderno mantiene visible la última nota leída y bloquea el cierre, las pestañas, los temas y el desplazamiento durante la espera. Después enfoca la nueva fila, inicia su escritura y devuelve el control. La desactivación de la interfaz cancela la transición y libera el bloqueo. Al terminar la escritura de una nota automática aparece **Mostrar notas relacionadas**, plegado por defecto. Al expandirlo se ven los textos de sus requisitos en el orden configurado, con las tachaduras vigentes. Consultarlos ahí no marca lecturas.

Para una observación ambiental, añade `EnvironmentalObservationTarget` al objeto padre y un Collider en una capa incluida en la máscara del detector. Puede ser Trigger y estar en un hijo. El detector mantiene la selección por distancia, cono y visibilidad, con preferencia por el candidato más centrado y tolerancia a interrupciones breves. Los objetos de prueba usan 3 m y 0,6 s. La pausa, el cuaderno y la edición de mano reinician la observación.

El guardado v2 conserva los IDs de las notas adquiridas en orden, sus lecturas y la apertura contextual pendiente. Las relaciones, tachaduras y títulos se obtienen de las definiciones. Al cargar se respetan los desbloqueos guardados y una deducción pendiente puede abrirse en contexto al volver al cuaderno. La carga no evalúa requisitos ni reanuda temporizadores. Los campos históricos de procedencia se ignoran. Se descartan las notas y las dos Discoveries experimentales retiradas. Las partidas anteriores al cuaderno conservan su Discovery de campanas y pueden volver a leer el documento para obtener la nota normal.

### Validación en Prototype_3DIntegration

1. En una copia con una partida de prueba separada, activa el objeto raíz **Environmental Observation Tests (enable for testing)**. En la escena está desactivado por defecto. Localiza sus hijos **A - Veronica Bells**, **B - Veronica Complains** y **C - Veronica Medical Report** con **Frame Selected** en la vista Scene. En Play, acércate a cada uno y mantén la mirada centrada durante 0,6 s.
2. Observa los tres objetos sin abrir el cuaderno. Comprueba que las notas normales aparecen en **Cuaderno Rosa** (A y B) y **Otras notas** (C). Lee A y B por completo. Si la primera apertura lleva a C, sal al índice antes de completar su escritura. Verifica que Illness sigue ausente.
3. En **Otras notas**, deja terminar C. Durante un segundo debe seguir visible y deben quedar bloqueados el cierre con **M** o **View/Select**, las pestañas y el retorno al índice. Después debe abrirse el mismo tema de Cuaderno Rosa, ahora **Verónica**, desplazarse hasta Illness e iniciar su escritura. En ese momento puedes volver a cerrar o navegar. Repite con otro orden y termina la última nota mediante clic. En otra prueba sitúa el cursor del mando sobre la fila y usa el botón inferior (A/Cruz).
4. Termina Illness, despliega y pliega **Mostrar notas relacionadas** y comprueba el orden A, B y C. Alterna los títulos tachados en el índice y comprueba también el encabezado. Para probar una tachadura, activa una sola casilla en **Veronica_Illness > Required Notes**, comprueba la misma nota en su tema y en el desplegable, y vuelve a desmarcarla.
5. Con partidas de prueba, recarga tras descubrir todo con una lectura pendiente, tras desbloquear Illness con su escritura pendiente y después de leerla. Comprueba los pendientes, el contexto y el título. En otra partida de prueba, deja desactivados A/B/C y abre el documento de campanas. Debe conceder la Discovery jugable y una sola nota normal de campanas.
