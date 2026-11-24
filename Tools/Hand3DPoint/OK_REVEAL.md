# OK View — revelación temporal y permanencia de sesión (etapas 1–2)

Instalación manual en Prototype_3DIntegration o TestArmScene. Ninguna herramienta instala componentes en escenas, guarda prefabs, cambia poses o modifica el pipeline automáticamente.

## Instalación

1. En el mismo GameObject que Hand3DOKView e Input, añadir Hand3DOKReveal. Asignar OK View y la cámara real del mundo (MainCamera, no la cámara virtual de Cinemachine ni ArmCamera).
2. Conservar OKOpeningAnchor y toda la calibración del visor. Si el mundo se presenta en otra RenderTexture, asignar su RawImage a World Display. La presentación de ArmCamera se obtiene de OK View.
3. En el Universal Renderer Data que utiliza MainCamera (en la configuración PC actual, Assets/Settings/PC_Renderer.asset), añadir manualmente el Renderer Feature Hand3DOKRevealFeature, conservando SSAO y los demás features. Asignar el shader Hand3DOKReveal.shader en Composite Shader para conservar su referencia en una futura build. No cambiar render pipeline, calidad, compatibilidad de RenderGraph ni RenderTextures. El feature solo encola trabajo para la cámara asignada por un Hand3DOKReveal activo en las dos escenas permitidas; no interviene en Prototype. Si se utiliza un renderer experimental separado, instalarlo allí y mantener su selección de cámara, sin sustituir el renderer compartido.
4. En un objeto oculto añadir Hand3DOKRevealable y arrastrar sus Renderer a Renderers. Configurar antes de Play. Pueden pertenecer a varios hijos de la misma escena. No incluir el marco, la pista visible ni otros elementos normales. Un renderer solo puede pertenecer a un componente revelable.

Un cuadro puede tener hijos Frame (normal), Hint (normal, opcional) y Drawing (Quad con material URP Unlit opaco o alpha-clipped). Solo el renderer de Drawing se asigna al revelable. El mismo componente admite MeshRenderer y SkinnedMeshRenderer con pases forward URP compatibles, sin sustituir sus materiales por assets nuevos. No se copia ni mueve el objeto.

## Máscara

Aperture Radii son los semiejes de la elipse, expresados como fracciones de la altura de Game View; radios iguales producen un círculo. Empezar con una abertura pequeña y aumentar hasta quedar estrictamente dentro del hueco visible. Aperture Angle gira solo la elipse en pantalla. No modifica dedos, anchor, orientación de mano, FOV ni controles. Se pueden ajustar estos parámetros durante Play; para conservarlos usar los mecanismos normales de copiar valores del componente en Unity y pegarlos fuera de Play (la herramienta Copy Calibration de OK View no incluye este componente nuevo).

El centro se calcula desde OKOpeningAnchor ya transformado, mediante la proyección ArmCamera/RenderTexture/UV/Canvas existente. La elipse en píxeles de pantalla se convierte a coordenadas de la cámara del mundo, teniendo en cuenta su viewport o su RawImage. Si falta el anchor, falla la proyección o no se representa la abertura, no se revela contenido. Requiere la entrada completa del visor y se oculta desde el inicio de la salida. Durante pausa/mapa o input inactivo se suspende sin modificar ningún estado del menú o del visor.

## Renderizado

RenderGraph ejecuta dos pases antes de los transparentes del mundo. Primero copia la profundidad opaca del mundo a una profundidad privada y dibuja los renderers ocultos en color temporal con sus materiales/pases forward originales. Después compone ese color en MainCamera mediante la máscara elíptica. La profundidad privada evita contaminar la del mundo fuera del hueco. Se utiliza la misma perspectiva y posición del mundo; no hay segunda cámara ni duplicados visibles. Los buffers transitorios los reutiliza RenderGraph. El único material adicional pertenece al feature y se destruye al descartarlo.

Los renderers asignados utilizan forceRenderingOff mientras el componente está activo en Play, también fuera del visor: no entran en el renderizado normal ni generan sombras normales. Se guardan y restauran sus valores anteriores al desactivar el componente. No se tocan renderer.enabled, materiales compartidos ni datos de los assets. Los componentes se registran al habilitarse; no hay búsquedas globales por frame. El feature recorre únicamente ese conjunto, en la misma escena y solo al revelar.

## Límites de esta etapa

- URP RenderGraph, cámara de juego PC estándar; no se implementa Compatibility Mode, XR, multipantalla ni una política para stacks complejos de cámaras.
- Materiales opacos/alpha-clipped con pases UniversalForward, UniversalForwardOnly o SRPDefaultUnlit (también implícito). No se reproduce la ordenación de transparencias; materiales transparentes se excluyen. Para dibujos con fondo transparente usar alpha clipping en un material opaco compatible.
- No se garantizan shaders personalizados con ZTest Always, escrituras de profundidad especiales, efectos multipass, refracción ni lighting dependiente de listas de luces por objeto fuera del pase forward normal. Revisar visualmente materiales Lit y sombras/probes; no se cambia su shader para aproximarlos.
- Las paredes opacas que escriben profundidad bloquean. Vidrios o materiales sin escritura de profundidad no actúan como paredes opacas. El contenido oculto no contribuye al GBuffer/SSAO normal ni debe haber sido horneado como luz/sombra visible en el escenario.
- La máscara es una elipse manual, no el contorno anatómico. Mantenerla dentro de la abertura a todos los tamaños relevantes. El pulgar/mano siguen dibujándose en su UI de primer plano existente.
- Cambiar Renderers durante Play requiere desactivar/reactivar el componente; no se realiza un escaneo de jerarquía automático ni se sobrescriben otros scripts que también pretendan controlar forceRenderingOff.
- La desactivación/eliminación del componente restaura la visibilidad anterior; no constituye una revelación permanente de gameplay. No hay guardado en disco, mapa ni partículas. Los modos permanentes de sesión se describen en la etapa 2.

## Validación

Pruebas enfocadas: Tools/Hand3DPoint/Run.ps1 -PointOnly -CaseFilter 'ok_reveal_*'. Se ejecutan en la copia marcada aislada. Los tests preparan temporalmente el feature y objetos allí, sin guardar escenas del proyecto original. Separan comprobaciones numéricas de proyección/estado de las lecturas de píxeles GPU. No ejecutan fases históricas ni build.

Prueba manual: instalar el feature y un cuadro como arriba; comprobar dibujo invisible en Exploration y HandEdit, visible solo por la elipse en OK View, oculto tras pared/puerta y fuera del hueco. Girar y desplazarse para confirmar que el dibujo permanece en el mundo. Probar varios objetos y tamaños/aspectos de Game View; revisar dedos y orden de la UI. Entrar/salir varias veces, abrir/cerrar pausa y mapa, desactivar/reactivar el componente y revisar Console. Verificar también material Lit/SkinnedMeshRenderer si se utilizarán en el contenido final.
## Etapa 2: modos permanentes

Hand3DOKRevealable conserva Renderers y añade Reveal Mode (WhileViewing por defecto), Required Observation Time (0,5 s), Observation Surfaces, Observation Obstacle Mask, On Revealed y On Hidden. El Inspector muestra Is Permanently Resolved y Observation Progress como solo lectura. Configurar el modo y las superficies antes de Play.

- WhileViewing: comportamiento de etapa 1, sin colliders de observación ni temporizador.
- RevealPermanent: empieza oculto, se dibuja mediante la abertura mientras no está resuelto y después vuelve al renderizado normal sin máscara.
- HidePermanent: empieza con su visibilidad normal; al resolver se oculta y nunca entra en la lista de dibujo del feature. No reaparece por entrar/salir del visor.

Para RevealPermanent, seleccionar ese modo y asignar el dibujo a Renderers. En Observation Surfaces añadir un par Renderer/Collider: el renderer debe pertenecer a la lista y el collider debe seguir su superficie visible. Para HidePermanent, repetir con la geometría normalmente visible. No añadir un collider sobre un marco completo si solo el dibujo debe contar como superficie. Para formas con huecos, usar geometría de colisión ajustada (por ejemplo MeshCollider), no una caja que rellene los huecos. No se crean colliders automáticamente.

La observación se evalúa después del rig en LateUpdate. Se reutiliza la elipse proyectada de OK View: hasta 29 rayos dentro de ella y un rayo adicional hacia el centro proyectado del collider para objetos pequeños. El centro o bounds solo propone un rayo: es obligatorio que interseque una superficie asignada y que no exista otro collider delante. Se comprueban cámara/escena, renderer activo, máscara de cámara y material forward opaco compatible. Physics.SyncTransforms se ejecuta una vez por actualización del observador, únicamente con visor válido y candidatos permanentes pendientes. No hay búsquedas globales ni lecturas GPU por frame.

Las paredes/puertas opacas que bloqueen observación deben tener colliders habilitados y estar incluidas en Observation Obstacle Mask. Los triggers no bloquean; una superficie objetivo trigger sí puede observarse mediante su referencia explícita. La física no lee el alpha de una textura ni la deformación GPU: el collider debe representar las zonas realmente visibles, incluidos los recortes. Una caja excesiva, un collider desactualizado respecto a una malla animada o una pared sin collider pueden dar una observación incorrecta. Las rendijas muy pequeñas pueden quedar entre muestras y requerir ajustar la mirada. No se sustituye la oclusión gráfica validada de etapa 1: la física decide únicamente el temporizador permanente.

El tiempo exige observación continua. Un rechazo o salir del visor reinicia a cero; pausa, mapa, falta de foco o input de juego no disponible suspenden el progreso. Tras resolver no se vuelve a evaluar el temporizador. Se confirma el estado y la visibilidad antes de invocar el evento correspondiente una sola vez. Keep Original conserva Collider.enabled; la política física opcional descrita abajo puede sincronizarlo. No se modifican Renderer.enabled, materiales ni otros componentes. Un puzzle puede desactivar explícitamente un collider desde On Hidden si quiere abrir un paso; mientras siga activo, ese collider también puede bloquear otras comprobaciones físicas de observación.

El estado dura la sesión: IsPermanentlyResolved permite consultarlo y RestorePermanentState(bool) permite restaurarlo en el futuro sin disparar eventos. No hay IDs, guardado en disco ni gestor nuevo. Desactivar/destruir el componente restaura técnicamente los forceRenderingOff originales; desactivarlo no borra su estado de gameplay. Al reactivarlo aplica de nuevo el estado resuelto. Esto significa que quitar/desactivar el componente deliberadamente deja de imponer su ocultación. Un componente nuevo en una sesión nueva comienza sin resolver. Si un renderer ya estaba oculto mediante forceRenderingOff antes de registrarlo, se respeta ese estado previo.

Validación manual adicional: preparar un objeto de cada modo con colliders ajustados; mantener el visor 0,5 s, probar observación parcial, pared, apartar la mirada, pausa/mapa y eventos de contador. Comprobar mezcla de modos, reactivación de componentes y un nuevo Play. Revisar especialmente geometrías con alpha clipping, superficies pequeñas y colliders de obstáculos; la prueba automatizada no valida automáticamente los colliders que se configuren en la escena real. No se ha modificado el shader ni el Renderer Feature.
## Colisiones y visibilidad normal

La sección Collisions de Hand3DOKRevealable contiene Physics Visibility Policy y Physical Colliders. El valor predeterminado es Keep Original para conservar las escenas ya configuradas. Follow Visibility es la opción recomendada cuando el objeto debe aparecer/desaparecer físicamente. La lista es explícita: no se buscan colliders en hijos ni se modifican prefabs.

Con Follow Visibility:

| Modo 				| Inicial 							| Tras resolverse |
| --- 				| --- 								| --- |
| WhileViewing 		| Colliders físicos desactivados 	| Permanecen desactivados, incluso durante OK View |
| RevealPermanent 	| Desactivados 						| Se recuperan los que originalmente estaban habilitados |
| HidePermanent 	| Conservan su estado inicial 		| Desactivados |

Preparación: usar un collider sólido (o varios) en Physical Colliders para el volumen que bloquea al jugador. Usar OTRO collider ajustado a la superficie visible, con Is Trigger activado, en Observation Surfaces. Este trigger debe estar habilitado; no incluirlo en Physical Colliders. Si es un MeshCollider trigger, Unity exige una configuración física compatible, normalmente Convex; para huecos o formas cóncavas usar geometría/partes apropiadas y revisar su ajuste visual. El sistema no cambia Is Trigger ni Convex, Rigidbody, joints o CharacterController.

Los triggers de observación permiten detectar el contenido aunque sus colliders sólidos estén desactivados. No son bloqueadores de los rayos de oclusión. Los colliders sólidos asignados al mismo objeto no se confunden con una pared externa; si un rayo encuentra primero un volumen propio, se comprueban todos los impactos hasta la superficie para no ignorar obstáculos interpuestos después. Se reutiliza un buffer de impactos, que solo crece si se llena. Los obstáculos ajenos siguen sujetos a la máscara y las reglas existentes.

Si un collider está en Physical Colliders y Observation Surfaces, el Inspector muestra una advertencia y, con sincronización activa, también se registra en Console. Ese collider se excluye de la sincronización y se conserva su estado previo, sin habilitarlo si ya estaba desactivado. También se protegen superficies de observación registradas por otro componente, incluso cuando se registra después del propietario físico. No compartir colliders entre revelables: corregir esas referencias y reactivar los componentes tras configurar fuera de Play.

Los valores enabled originales se capturan al registrar. Referencias duplicadas se procesan una sola vez; un collider inicialmente desactivado nunca se activa por resolver el objeto. Las actualizaciones se producen al registrar, resolver o llamar RestorePermanentState(bool), antes de los eventos; no por frame ni por transiciones del visor. Al desactivar/destruir el componente se restauran los estados técnicos originales de los colliders gestionados. La resolución de gameplay se conserva al desactivar y se reaplica al reactivar; por tanto, desactivar deliberadamente el componente deja de imponer la intangibilidad. Keep Original no escribe en los colliders.

Configurar listas y política antes de Play. La sincronización sigue el estado normal del modo, no la oclusión por una pared ni cambios arbitrarios de Renderer.enabled realizados por otros scripts. Desactivar colliders de objetos dinámicos puede hacer que un Rigidbody caiga, pierda apoyos o genere callbacks de salida de contacto: el componente no congela ni restaura velocidades. Colocar un objeto sólido alrededor del jugador al revelarlo puede causar solapamiento; no hay lógica de expulsión del jugador en esta funcionalidad.

Prueba manual: un objeto de cada modo con sólido y trigger separados; recorrer su posición antes/después de resolver y durante OK View. Revisar cuerpos dinámicos, varias formas sólidas, colliders inicialmente desactivados, reactivación y Console. Los casos automatizados ok_reveal_physics_* verifican flags, rayos sólidos, observación por trigger, obstáculos, eventos, restauración y conflictos; no sustituyen la prueba real de movimiento del CharacterController.
## Debug Observation: rechazo de observación permanente

Activar Debug Observation en Hand3DOKRevealable. El Inspector muestra un resumen seleccionable y actualizable en Play, sin logs por frame. No cambia rayos, temporizador, colliders, alcance ni elipse. Desactivado por defecto; las cadenas detalladas se forman al dibujar el Inspector.

El panel distingue visor inactivo/transición, proyección rechazada (con el motivo disponible de la proyección existente), suspensión por input/pausa/mapa, referencias ausentes, collider/renderer desactivados, escena/capa incorrectas, renderer no registrado, material incompatible, centro fuera de la abertura, rayos sin impacto y obstáculos. Muestra el collider evaluado y el bloqueador, tipo/trigger/escala/bounds, centro proyectado, rayos centrales y muestreados, número de impactos, distancias, planos de cámara y máscaras. Un rechazo real por obstáculo no se reemplaza por los fallos de los rayos de rejilla siguientes de esa superficie. Al aceptar una superficie se limpia el bloqueador anterior.

Los valores de rayos son la última evaluación física; cuando el diagnóstico indica suspensión se retienen como referencia, con su antigüedad. No interpretar esos valores retenidos como una consulta nueva. WhileViewing no tiene temporizador permanente y los objetos ya resueltos no siguen observándose. Si no llegan actualizaciones, comprobar el observador Hand3DOKReveal, su cámara, input y el registro del objeto.

Prueba breve: iniciar Play, activar Debug Observation, entrar por completo en OK View y mantener el objeto dentro del hueco. Leer el primer motivo con Observation Progress=0 y copiar el texto seleccionable. Revisar Evaluated Collider y Blocking Collider. Si aparece un collider grande de bañera/pared, comprobar si realmente coincide con la geometría visible; que el shader revele algunos píxeles no demuestra que un rayo físico pueda alcanzar el centro o las muestras del trigger. No quitar obstáculos ni ampliar la máscara para ocultar el fallo. Si aparece un fallo de impacto, revisar el bounds y la escala física efectiva de la cápsula, no solo el gizmo visual de la malla.

Los tests ok_reveal_diagnostic_* incluyen cápsulas trigger pequeñas con escala (0.092545964, 0.010901919, 0.092545964), sólido padre separado, RevealPermanent/HidePermanent, cámaras ortográfica/perspectiva, pared interpuesta, filtros, suspensión y equivalencia con Debug Observation desactivado. No reproducen la posición de cámara ni todos los obstáculos de una sesión manual concreta; para un caso que solo falle en la escena real se necesita el resumen de ese intento antes de cambiar reglas de observación.
## Secuencia de la bañera

Añadir BathtubPuzzleController a BathroomBathtub, no a BathRoom_Room. BathPlug, Water_surface y los dos ParticleSystems asignados deben ser descendientes de ese root. El script no cambia jerarquías ni escenas. Mantener el reveal de BathPlug en RevealPermanent y conectar su On Revealed a BathroomBathtub → BathtubPuzzleController.StartSequence(). El evento ya existía; no se modifica el reconocimiento OK.

Asignar Bath Plug al transform que tiene Hand3DOKRevealable; Water Surface al Quad horizontal existente; First Water Stream al ParticleSystem que debe parar tras encajar el tapón; Second Water Stream al que debe parar al acabar de llenar. No se cambian materiales, escala, Drain ni ParticleSystem modules.

Calibrar Plug Target Local Y como el Y inicial menos aproximadamente 0,01–0,02 unidades, según Drain; duración 0,5 s. Water Target Local Y debe ser mayor o igual al inicial: empezar con +0,05 unidades (por ejemplo 0,773 si parte de 0,723), duración 3 s. Sink Delay 0,1 s, Sink Distance 2, Sink Duration 2 s, Final Negative Z Offset 3, Final Move Duration 2 s. Targets son coordenadas locales absolutas; las distancias/offsets son magnitudes positivas.

Excluded Colliders vacío por defecto: se recogen una vez los colliders internos, incluidos los inactivos, y antes del hundimiento se desactivan los no excluidos. El estado inicial de colisiones se toma después de Awake/OnEnable de otros componentes para respetar Follow Visibility del tapón. No se modifica el collider externo de BathRoom_Room. Una exclusión dentro de un root que se mueve puede empujar al jugador: usarla solo si existe una razón deliberada.

En SaveGameController asignar Bathtub Puzzle a ese controlador. On Completed puede quedar vacío: SaveGameController ya se suscribe como hace con Bells, marca dirty y autosalva en LateUpdate. No añadir además SaveNow como listener. El campo world.bathtubPuzzleCompleted usa el save existente; las partidas anteriores lo interpretan como false. No se guardan fases intermedias.

RestoreCompletedState aplica posiciones y estado del tapón mediante su API silenciosa existente, sin OnRevealed ni OnCompleted. Después impone el estado de colliders de la bañera, evitando que revelar el tapón reactive su sólido al cargar Completed. Las partículas se detienen con StopEmitting durante la secuencia; solo el restore usa StopEmittingAndClear para no dejar residuos de una sesión previa. Restore(false) recupera los estados iniciales de escena y rearma el reveal. New Game ya recarga la escena desde TitleScreen.

Validación enfocada: Run.ps1 -PointOnly -CaseFilter 'bathtub_*'. Comprueba fases/ejes, pausa, duplicados, streams, colliders/exclusiones, save real en directorio aislado, compatibilidad de JSON antiguo y restores sin eventos. Verificar manualmente A–J en la escena cableada: nivel de agua bajo el borde, encaje del tapón, desaparición Y antes de Z, espacio libre para el CharacterController, Continue y New Game desde el menú real. No se han automatizado modificaciones de escenas ni el wiring del Inspector.