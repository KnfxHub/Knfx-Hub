# Registro de cambios

Basado en la versión 0.15.5 de un proyecto MIT de Falcomfr. Su historial está en el repositorio original.

## [Unreleased]

## [1.1.8] - 2026-11-29

### Cambiado

- Un solo PokeMMO por tableta. PokeMMO solo permite un juego por dispositivo y puede banear por manipulación del cliente: el «+» ya no ofrece clonar el juego en una cuenta nueva, un PokeMMO encontrado en un segundo perfil ya no se muestra (con un mensaje), y nunca se abre un segundo PokeMMO en una tableta que ya está jugando.

### Añadido

- Pestaña «Captura»: elige un Pokémon, sus PS, su estado, su nivel, el turno y el lugar del combate, y todas las Balls de PokeMMO se ordenan por probabilidad de captura, con el número de lanzamientos para el 90 %.

## [1.1.7] - 2026-11-29

### Cambiado

- La aplicación se llama ahora PkmHub: nombre, icono, ejecutable (PkmHub.exe), carpeta de datos (%LOCALAPPDATA%\PkmHub), proyectos y espacios de nombres (`PkmHub.slnx`, `src/PkmHub.*`).
- La carpeta %LOCALAPPDATA%\KnfxHub se mueve una vez al nuevo nombre en el primer arranque: ajustes, dispositivos, perfiles e imágenes la siguen.
- Las versiones ya instaladas se actualizan como antes: cada versión se publica también con el nombre antiguo KnfxHub.exe.
- El repositorio es ahora github.com/KnfxHub/PkmHub. La dirección antigua sigue redirigiendo.
- Los accesos directos «Knfx-Hub» del escritorio y del menú Inicio se sustituyen por accesos «PkmHub», con el nuevo icono.

## [1.1.3] - 2026-11-29

### Corregido

- Event: un solo alfa a la vez, como en el juego. Un nuevo anuncio de alfa sustituye al anterior, un error que el sitio corrigió. Un anuncio que el sitio retira también desaparece de la pestaña.

## [1.1.2] - 2026-11-28

### Corregido

- Cada pestaña, incluidos los Ajustes, se abre arriba de su página en lugar de conservar la posición de la pestaña anterior.

## [1.1.1] - 2026-11-28

### Cambiado

- Bayas: un clic en el título «Riego» o «Lista» pasa la columna del tiempo restante a la hora, y al revés. La elección se guarda.
- Bayas: «Lista en:» en dos líneas, como «Riego en:».

## [1.1.0] - 2026-11-28

### Añadido

- Bayas: un enlace a PokeMMO Hub, de donde vienen los tiempos y las cosechas. Las fuentes también se citan en el README.
- Actualizaciones automáticas desde GitHub, con una casilla en los ajustes para activarlas o no. Desmarcada, la app solo avisa de que existe una versión.
- Bayas: una columna Riego con un temporizador. En azul, el tiempo antes de poder regar; en naranja, el tiempo que queda para regar; en rojo, con retraso.
- Notificaciones: un clic derecho las cierra como leídas, sin abrir la pestaña. Para el Event, el distintivo rojo baja un anuncio.
- Ajustes, Event: tres casillas, Enjambres, Alfas y Fenómenos. Una casilla desmarcada quita sus anuncios de la pestaña Event y corta sus notificaciones y su sonido.
- Ajustes: un control deslizante de volumen junto a «Sonido activado», de 0 a 100 %, para los sonidos del Event y de las bayas. Las bayas también suenan con el sonido elegido para el Event, y ya no siempre con Asterisco.
- Event: un aviso abajo a la derecha de la pantalla por cada nuevo enjambre, alfa o fenómeno, como para las bayas; un clic abre la pestaña Event. El registro anota además cada lugar aún sin traducir («Lugar por traducir»).
- Pestaña Dispositivos: un contador de sesión junto a «Lanzar todo», desde que se abre la primera tableta. Empieza en 0 min, sigue mientras haya una ventana abierta y vuelve a cero dos minutos después de cerrar la última. Tras 1 minuto de sesión, las pantallas de las tabletas se apagan una tras otra, como con la bombilla «Todas», una vez por sesión.

### Cambiado

- Event: los enjambres y los alfas vienen ahora de pokemmotools.org. Ya no hay bot ni clave de Discord que configurar: la pestaña funciona sola, para todos los jugadores. Se quitan los fenómenos y se borra de los ajustes la antigua clave del bot.
- El repositorio es ahora github.com/KnfxHub/Knfx-Hub: actualizaciones automáticas y botón «Informar de un problema» activos.
- Bayas: las columnas Riego y Lista muestran la hora (regar desde, lista a las). La cuenta atrás pasa a la burbuja de ayuda.
- Las ventanas de las tabletas ya no muestran el tiempo de juego en su título. El tiempo de cada aparato sigue en su línea en la pestaña Dispositivos.
- Event: los fenómenos están en francés (Tourbillons, Herbe mouvante, Poussières, Ombre · lugar · región), con solo el Pokémon posible, su posición, las MO y el aviso «Suicida». Corregida la Grotte Cyclopéenne y añadidos quince lugares de Unova. Un fenómeno desaparece 15 min después de su aviso, con el tiempo restante a la vista.
- Los proyectos, espacios de nombres y archivos se llaman KnfxHub (`KnfxHub.slnx`, `src/KnfxHub.*`).

### Corregido

- Sesión: el contador avanza y las pantallas se apagan tras 1 min aunque la app esté en otra pestaña u oculta.
- Bayas: las gotas se vacían al ritmo del juego. Las 5 gotas de un riego duran hasta el siguiente riego (12 o 15 h), en lugar de más de 17 h. Como en el juego, 2 gotas al plantar y 5 justo después de regar.
- Ventana de problema: el botón «Informar de un problema» se oculta hasta que se ajuste la dirección del repositorio de GitHub; abría una página inexistente. Copiar el informe y abrir los registros sigue siendo posible.
- Event: un aviso publicado dos veces (una línea corta y luego una tarjeta) ya no cuenta doble en la insignia y suena una sola vez, aunque la tarjeta llegue en la lectura siguiente.
- Event: cuando Discord pide ir más despacio, Knfx-Hub espera el tiempo que indica antes de volver a leer los canales.
- Event: guardar los ajustes durante una lectura ya no puede cerrar la aplicación ni traer de vuelta los avisos de los canales anteriores.

### Eliminado

- La compatibilidad con iPhone y iPad: sus ventanas, la imagen HD y su controlador USB, el ajuste `IosApp`, y la descarga de Python, uv y libusb que necesitaba. Knfx-Hub ya solo funciona con Android.
- El servicio de actualización ya no se carga al iniciar en el PC, ni su ventana de novedades.
- Los últimos restos del juego del proyecto original: textos, la alerta de batería de sus apps complementarias, el script del icono, los ejemplos de las pruebas.

## [1.0.0] - 2026-11-25

Primera versión oficial de Knfx-Hub.

### Añadido

- Barra superior: Dispositivos, Guías, Bayas y Event siempre visibles, un clic para pasar de uno a otro. En una guía, un botón fijo «Todas las guías» los sustituye.
- Guías: la lista en mosaicos, 3 por fila, con el lugar y el tiempo antes de la revancha.
- Guías: seis incursiones 6☆ traducidas al francés, turno a turno, con los equipos P1 a P4, el objetivo de cada ataque, los PS del jefe y los puntos de atención: Heatran, Cresselia, Meloetta, Cobalion, Terrakion y Virizion.
- Incursiones: el jefe en el centro, un aliado a cada lado, sus fichas al pasar el ratón; un menú para elegir el add cuando cambia de un combate a otro (Heatran, Terrakion, Virizion). El add y los P elegidos se olvidan tras Vencido, al volver o al cerrar.
- Incursiones: casilla «Vencido» y tiempo antes de la revancha arriba a la derecha; la ventana solo se agranda para una incursión.
- Gym Rerun 6 Pillars: añadidos de la guía oficial, y paso automático al gimnasio siguiente, centrado, cuando se marca un gimnasio.
- Event: los enjambres, alfas y fenómenos que Alphapedia publica en tu servidor de Discord, leídos por tu bot cada 30 s o a petición, traducidos al francés: Pokémon, lugar, región, desde cuándo, tiempo restante, proporción macho/hembra y grupo huevo. Un aviso desaparece solo una vez terminado.
- Event: un sonido con cada aviso nuevo, a elegir entre los sonidos de Windows o un archivo tuyo, y una insignia con el número en el icono de Knfx-Hub de la barra de tareas.
- Event: la clave del bot cifrada para tu cuenta de Windows y nunca vuelta a mostrar.
- Lanzar todo: un menú para marcar las tabletas y PokeMMO PC que abrir, lanzados uno a uno y luego devueltos a su sitio.
- Botón para devolver la ventana a su tamaño original, en la página Dispositivos.
- PokeMMO PC: colocado en su sitio en cuanto aparece su ventana, incluso sin ninguna tableta abierta.
- Candado de posición: una ventana de tableta bloqueada, y PokeMMO PC con candado, ya no se mueven con el ratón.
- Ajustes: la clave del bot, los canales y el sonido de la pestaña Event se ajustan con el resto de los ajustes de la aplicación.

### Cambiado

- Cada pestaña llega hasta el fondo de la ventana, con el mismo margen que a los lados; la barra inferior solo queda en Dispositivos.
- Bayas: tabla centrada, información de riego al pasar sobre las gotas.
- La rueda del ratón desplaza la página en todas partes; una guía siempre se abre arriba.
- Textos explicativos retirados o convertidos en información emergente.
- Registros y copia de seguridad de los ajustes con el nombre «knfxhub».

### Eliminado

- Las actualizaciones automáticas y la pantalla de novedades: una nueva versión llega en forma de zip.

## [0.1.0] - 2026-11-23

### Añadido

- Pestaña Ventanas: el control deslizante de tamaño deja paso a un candado de tamaño junto a la lista de ventanas: encendido, la ventana conserva su tamaño y solo se puede mover.
- Una elección «Columna / Ventana» encima de las flechas: mover todas las ventanas abiertas o solo la elegida en la lista.
- Una lista «Paso» (de 2 a 16 píxeles) ajusta cuánto mueve cada clic en las flechas.
- Pestaña Ventanas: los botones de columna están a la derecha de la cuadrícula, con flechas debajo que mueven todas las ventanas abiertas juntas, en pasos pequeños.
- Pestaña Ventanas: «Columna a la izquierda / a la derecha» alinea las ventanas abiertas contra un borde, con un ligero espacio, cada una con su tamaño.
- Pestaña Ventanas: «Redimensionar libremente las ventanas» separa ancho y alto; pueden aparecer bandas negras hasta que se reinicie la ventana.
- Pestaña Ventanas: elige una ventana abierta encima de la cuadrícula de colocación y haz clic en una casilla para colocar solo esa ventana allí.
- Mientras una aplicación está abierta en un dispositivo, KnfxHub mantiene su Wi-Fi en modo de baja latencia: el juego ya no se retrasa con la pantalla apagada.
- Un botón de pantalla en la línea de cada dispositivo muestra su pantalla real en una ventana.
- KnfxHub protege él mismo cada aplicación abierta del ahorro de energía de Android: el aviso de batería ya no pide un ajuste manual en la mayoría de las tabletas.
- Un botón de encendido en la línea de cada dispositivo apaga el propio dispositivo, tras una confirmación.
- La ventana se redimensiona desde cualquier borde o esquina, y el logotipo de su cabecera es más grande.
- La bombilla de la pantalla está con los botones del dispositivo.
- El icono de cada aplicación aparece en su línea para muchas más apps: ahora se leen otros nombres de icono, las carpetas «drawable» y las imágenes WebP.
- Una bombilla (encendida o apagada) para la pantalla está siempre en la línea de un dispositivo, incluso sin ventana abierta: la tableta entonces se suspende o se despierta.
- Flechas arriba y abajo en la línea de cada dispositivo lo mueven en la lista, con todas sus cuentas.
- Se puede mostrar cualquier aplicación Android: márcala en la lista «+» de un teléfono, en cualquier perfil.
- Aplicación principal opcional (ajuste `PackageName`), encontrada sola en todos los perfiles.

### Modificado

- La bombilla lee la pantalla real de la tableta: bloqueada con su botón o con un doble toque, se muestra apagada y la vuelve a encender; encendida a mano, propone apagarla.
- La bombilla mantiene la pantalla encendida con el ajuste «permanecer activo» de Android: ya no se vuelve a apagar en la pantalla de bloqueo a los diez segundos. El ajuste se restablece al apagar con la bombilla y al salir.
- Tras encender una pantalla con la bombilla, KnfxHub ya no la mantiene encendida un minuto con despertares, lo que anulaba una pulsación del botón de la tableta. La opción de apagado automático indica que se puede desmarcar para usar solo la bombilla.
- Al salir, cada tableta cuya pantalla había apagado KnfxHub se vuelve a encender de verdad: una podía quedarse en negro.
- Renombrado KnfxHub: nombre, carpeta de datos (%LOCALAPPDATA%\KnfxHub) y ejecutable (KnfxHub.exe).

### Eliminado

- Todo lo propio del juego del proyecto original: sus guías, sus herramientas web y sus apps complementarias.
- Los enlaces al Discord, al sitio y al canal de actualización originales.
