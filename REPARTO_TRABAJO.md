# Blackout Squad — Reparto del trabajo

**Blackout Squad** es un *Run & Gun* 2D de desplazamiento lateral hecho en **Unity 6** (URP 2D, nuevo Input System).
Funciona en **PC (Windows)**, **celular (Android)** y en el **navegador** (PC y celular), con teclado, mando de
Xbox/PlayStation o pantalla táctil. El jugador elige entre dos comandos (Alfa o Bravo) y atraviesa tres misiones,
cada una con su propio jefe:

| Misión | Escena | Tema | Objetivo | Jefe |
|---|---|---|---|---|
| 1 | `Assets/Scenes/Nivel1.unity` | Selva hostil | Llegar al campamento enemigo | Jefe del Campamento |
| 2 | `Assets/Scenes/Nivel2.unity` | Base militar | Destruir el punto de control | Tanque (mini-jefe) |
| 3 | `Assets/Scenes/Nivel3.unity` | La fortaleza | Derrotar al Comandante Kruger | Kruger (2 fases) |

| Plataforma | Cómo se juega | Dónde |
|---|---|---|
| PC (Windows) | Teclado y mouse o mando | Menú `Blackout Squad > Compilar build Windows` |
| Celular (Android) | Controles táctiles (o mando Bluetooth) | https://ruuizor.github.io/BlackoutSquad/BlackoutSquad.apk |
| Web (PC y celular) | Teclado/mando o táctil | https://ruuizor.github.io/BlackoutSquad/ |

El trabajo se dividió en **cuatro áreas**, una por integrante. Cada quien programó los scripts de su área, preparó sus
recursos (prefabs, sprites, audio) y la parte de la herramienta de construcción (`Assets/Editor/`) que genera su contenido.

| Integrante | Área | Primera etapa (juego base) | Segunda etapa (multiplataforma y mejoras) |
|---|---|---|---|
| **Orlando** | Jugador, armas y sistemas base | Movimiento, disparo, armas, controles, cámara, efectos, constructor del juego y builds | Controles táctiles, builds de Android y Web, publicación en GitHub Pages |
| **Astrid** | Enemigos y jefes | IA de soldados, torreta, 3 jefes, vida y drops de enemigos, prefabs | Sensación de impacto, cámara lenta de jefes, destello de daño y vibración |
| **Ángel** | Niveles, escenario y arte | 3 mapas, mecánicas del escenario, arte y constructor de niveles | Luces dinámicas, post-procesado, clima, ícono de la app y arte del cómic |
| **Abril** | Interfaz, música y sonido | Menús, HUD, pausa, selección de comando, audio y créditos | Intro tipo cómic, pantalla de carga, fondos desenfocados y opciones para celular |

En cada sección, la **primera etapa** es el juego base y la **segunda etapa** es lo que se agregó después para llevarlo
a celular y navegador y mejorar su presentación. Todo lo de la segunda etapa se crea por código al cargar cada escena:
**no modifica escenas ni prefabs**, así que el menú "Construir juego" no lo borra.

---

## 1. Orlando — Jugador, armas y sistemas base

Se encargó del "esqueleto" del juego: todo lo que hace que el jugador se mueva y dispare, que los controles funcionen
en cualquier dispositivo y que las escenas se conecten entre sí.

### Primera etapa

**Control del jugador** (`Assets/Scripts/Jugador/`)
- **Movimiento** — `Assets/Scripts/Jugador/JugadorMovimiento.cs`: es una **máquina de estados** (un `enum` con
  quieto, correr, saltar, agachado, rodar y muerto, y un `switch` que decide qué hacer en cada uno). Cada cuadro lee la
  dirección de `ControlesJuego` y le da velocidad al `Rigidbody2D` hacia la izquierda o la derecha, y voltea al soldado
  hacia donde camina. El salto usa *coyote time* (puedes saltar unos milisegundos después de salir de una orilla),
  *buffer* (si presionas saltar justo antes de tocar el piso, salta al aterrizar) y altura variable (si sueltas el botón,
  se corta la subida). Rodar empuja al jugador hacia adelante y lo hace invulnerable 0.2 s.
- **Disparo** — `Assets/Scripts/Jugador/JugadorDisparo.cs`: calcula hacia dónde apunta (8 direcciones) combinando
  hacia dónde mira y la dirección del control (arriba, abajo en el aire, diagonales). Saca la bala del *pool* desde la
  punta del arma de cada comando, respeta la cadencia del arma, descuenta munición y al acabarse regresa a la pistola.
  También lanza granadas y guarda el arma para el siguiente nivel.
- **Vida** — `Assets/Scripts/Jugador/VidaJugador.cs`: al recibir daño resta vida, hace parpadear el sprite en rojo,
  empuja al jugador hacia atrás, suena y sacude la cámara; después queda invulnerable un momento con parpadeo. Si cae a
  un foso o al agua pierde la vida al instante.
- **Animaciones** — `Assets/Scripts/Jugador/AnimacionJugador.cs`: según el estado (correr, saltar, agachado, apuntar
  arriba, disparando) elige qué animación mostrar en `AnimadorSprites`, y al iniciar cambia la "skin" por la del comando
  elegido.
- **Datos de cada comando** — `Assets/Scripts/Jugador/PersonajeDatos.cs` (*ScriptableObject*), con los assets
  `Assets/Datos/Personajes/comando_alfa.asset` y `Assets/Datos/Personajes/comando_bravo.asset`: nombre, descripción,
  cuadros de animación, retrato del HUD y posición de la punta del arma.
- **Prefab del jugador** — `Assets/Prefabs/Jugador/ComandoAlfa.prefab`.

**Armas** (`Assets/Scripts/Armas/` y `Assets/Datos/Armas/`)
- **Datos de armas** — `Assets/Scripts/Armas/ArmaDatos.cs` (*ScriptableObject*): cadencia, daño, munición, velocidad,
  número de balas y dispersión. Así se crearon las 4 armas sin escribir código nuevo para cada una:
  `Assets/Datos/Armas/Pistola.asset`, `Ametralladora.asset`, `Escopeta.asset` (varias balas abiertas en abanico) y
  `Lanzallamas.asset` (llamas cortas y rápidas).
- **Bala** — `Assets/Scripts/Armas/Bala.cs`: avanza en línea recta; la **capa** (Layer) del objeto decide a quién le
  puede pegar (las balas del jugador chocan con enemigos y suelo; las enemigas con el jugador y suelo). Al chocar busca
  la interfaz `IDañable` y le aplica daño.
- **Granadas y morteros** — `Assets/Scripts/Armas/ProyectilExplosivo.cs`: usa la física (gravedad) para volar en arco
  y al tocar algo explota llamando a `Assets/Scripts/Armas/DañoArea.cs`, que daña todo lo que esté dentro de un círculo.
- **Objetos que se recogen** — `Assets/Scripts/Armas/ItemRecogible.cs`: flotan subiendo y bajando, y al tocarlos dan
  arma, botiquín, vida extra o granadas.
- **Prefabs de proyectiles** — `Assets/Prefabs/Proyectiles/` (BalaJugador, Perdigon, Llama, Granada, BalaPesada,
  OndaChoque, BalaEnemiga y Mortero).

**Sistemas base** (`Assets/Scripts/Core/`)
- **Controles** — `Assets/Scripts/Core/ControlesJuego.cs`: es el **único lugar** donde se leen teclado, mouse y mando
  con el **Input System**. Crea las acciones (mover, saltar, disparar, granada, rodar, pausa, aceptar, cancelar) y les
  asigna teclas y botones de mando; el resto de los scripts solo pregunta "¿se presionó saltar?". También detecta si se
  juega con teclado, Xbox o PlayStation para mostrar las ayudas correctas.
- **Mandos** — `Assets/Scripts/Core/GestorMando.cs`: escucha cuándo se conecta o desconecta un mando (USB o Bluetooth),
  avisa en pantalla y pausa el juego si se desconecta el único mando.
- **Partida** — `Assets/Scripts/Core/GameManager.cs`: guarda vidas, puntos, nivel actual, comando elegido y arma
  conservada, y tiene las funciones para empezar partida, pasar de nivel, reiniciar o volver al menú. Persiste entre
  escenas (`DontDestroyOnLoad`). También hace el *hit stop*: congela el tiempo un instante para darle peso a un golpe.
- **Arranque** — `Assets/Scripts/Core/Arranque.cs`: antes de cargar cualquier escena instancia
  `Assets/Resources/SistemasJuego.prefab` (GameManager, AudioManager, Efectos y Transición), así cualquier nivel se
  puede probar directo con Play.
- **Cámara** — `Assets/Scripts/Core/CamaraSeguimiento.cs`: sigue al jugador con suavizado, se adelanta hacia donde mira,
  no sale de los límites del nivel, se bloquea en la arena del jefe y sabe sacudirse (la sacudida se suma encima de la
  posición base para que no se acumule).
- **Pool de objetos** — `Assets/Scripts/Core/PoolObjetos.cs` y `Assets/Scripts/Core/AutoDevolver.cs`: en lugar de crear
  y destruir balas y efectos todo el tiempo, los guarda desactivados y los reutiliza (mejor rendimiento).
- **Efectos** — `Assets/Scripts/Core/Efectos.cs`: biblioteca con funciones de una línea (explosión, chispas, polvo,
  humo, fogonazo, casquillo, texto flotante) que sacan el efecto del pool. Se apoya en
  `Assets/Scripts/Core/EfectoAnimado.cs` (reproduce los cuadros y regresa al pool) y
  `Assets/Scripts/Core/PopupTexto.cs` (texto "+100" que sube y se desvanece). Prefabs en `Assets/Prefabs/Efectos/`.
- **Animador** — `Assets/Scripts/Core/AnimadorSprites.cs`: animador propio basado en listas de sprites; cambiar la
  "skin" es solo arrastrar otros sprites.
- **Transición** — `Assets/Scripts/Core/Transicion.cs`: fundido a negro, carga la escena nueva de forma asíncrona y
  vuelve a aclarar.
- **Apoyo** — `Assets/Scripts/Core/Capas.cs` (números de las capas de física) y `Assets/Scripts/Core/IDañable.cs`
  (interfaz que implementa todo lo que recibe daño).

**Integración y entrega**
- **Constructor del juego** — `Assets/Editor/ConstructorJuego.cs`: agrega el menú **Blackout Squad > Construir juego**.
  Crea las capas y la matriz de colisiones y manda llamar a los constructores de las demás áreas (importación, prefabs,
  niveles e interfaz), así todo el juego se puede regenerar con un clic.
- **Build de PC** — `Assets/Editor/CompilarBuild.cs` (menú *Compilar build Windows*): usa `BuildPipeline` con las 5
  escenas en orden y genera `Build/Windows/BlackoutSquad.exe`.
- **Repositorio** en GitHub con `.gitignore` de Unity (plantilla oficial) y el paquete **MCP for Unity** instalado
  (`Packages/manifest.json`).
- **Guía del proyecto** — `LEEME_BlackoutSquad.md`.

### Segunda etapa
- **Controles táctiles** — `Assets/Scripts/Core/ControlesTactiles.cs`: crea por código un *canvas* con un joystick a la
  izquierda y botones a la derecha (SALTAR, DISPARAR, RODAR, GRANADA) y pausa arriba al centro, con círculos dibujados
  por código. Lee los toques directamente con *EnhancedTouch* (sin el EventSystem, para no chocar con los menús): si un
  dedo empieza cerca de un botón lo "presiona"; si empieza en la zona izquierda, el joystick aparece donde tocó
  (joystick flotante) y la distancia del dedo al centro da la dirección. Cada dedo se rastrea por su número, así se
  puede mover y disparar a la vez. Solo aparece en celular, durante el juego y sin pausa.
- **Conexión con los controles** — `Assets/Scripts/Core/ControlesJuego.cs`: se agregó el tipo de control "Táctil";
  la dirección y cada botón suman lo táctil a lo del teclado y el mando, así el jugador, la pausa y los menús
  funcionan sin cambiar sus scripts. Tocar la pantalla cuenta como "aceptar" en el splash y el briefing.
- `Assets/Scripts/Core/GestorMando.cs`: ajustado para no pausar por error al jugar con la pantalla táctil.
- `Assets/Scripts/Core/Arranque.cs`: en celular fija **60 FPS**, evita que la pantalla se apague y crea los controles
  táctiles.
- **Ajustes guardados** — `Assets/Scripts/Core/AjustesJuego.cs`: guarda en el dispositivo (*PlayerPrefs*) el tamaño y
  la opacidad de los controles y si la vibración está encendida, y avisa con un evento cuando cambian para que los
  controles se redibujen.
- **Build de Android** — `Assets/Editor/CompilarBuild.cs` (menú *Compilar build Android*): configura el identificador
  de la app, IL2CPP con ARM64 y pantalla solo horizontal, y genera `Build/Android/BlackoutSquad.apk`.
- **Build Web** — mismo archivo (menú *Compilar build Web*): genera la versión WebGL sin compresión en `Build/Web/`.
- **Publicación** en **GitHub Pages**: la versión web y el APK se suben a la rama `gh-pages` del repositorio, que
  GitHub publica como página para jugar o descargar desde el celular.

---

## 2. Astrid — Enemigos y jefes

Diseñó y programó a todos los rivales: su inteligencia artificial, su vida, lo que sueltan al morir y cómo se siente
pegarles.

### Primera etapa

**Enemigos comunes** (`Assets/Scripts/Enemigos/`)
- **Base de enemigos** — `Assets/Scripts/Enemigos/EnemigoBase.cs`: funciones que comparten todos: revisar si el
  jugador está en rango y sin paredes de por medio (con un *raycast*), voltear hacia él y disparar una bala desde la
  boca del arma. La agresividad (qué tan seguido disparan) aumenta con la dificultad del nivel.
- **Soldados** — `Assets/Scripts/Enemigos/EnemigoSoldado.cs`: máquina de estados **Patrulla → Persecución → Disparo →
  Regreso**: camina de un lado a otro, al ver al jugador lo persigue y dispara en ráfagas, y si lo pierde de vista un
  rato lo olvida y regresa a su puesto. El mismo script sirve para tres soldados cambiando solo los valores del prefab:
  - **Soldado raso** — `Assets/Prefabs/Enemigos/SoldadoRaso.prefab`.
  - **Soldado con escudo** — `Assets/Prefabs/Enemigos/SoldadoEscudo.prefab` (bloquea balas de frente).
  - **Soldado élite** — `Assets/Prefabs/Enemigos/SoldadoElite.prefab` (más vida y más agresivo).
- **Torreta** — `Assets/Scripts/Enemigos/TorretaEnemiga.cs` y `Assets/Prefabs/Enemigos/Torreta.prefab`: fija en su
  lugar; cuando ve al jugador dispara ráfagas en línea recta hacia él cada cierto tiempo.
- **Vida de enemigos** — `Assets/Scripts/Enemigos/SaludEnemigo.cs`: resta vida, hace un destello blanco al recibir
  daño, da puntos con texto flotante y tiene **escudo frontal** opcional (compara la dirección de la bala con hacia dónde
  mira el enemigo; si le pegan de frente reduce o bloquea el daño). Al morir explota o cae sin sangre.
- **Drops** — `Assets/Scripts/Enemigos/SoltarObjeto.cs`: al morir revisa una lista de objetos con probabilidad y suelta
  el primero que salga (en niveles difíciles salen menos botiquines).

**Jefes**
- **Base de jefes** — `Assets/Scripts/Enemigos/JefeBase.cs`: el jefe es invulnerable hasta que la arena lo activa; al
  morir hace una secuencia de explosiones, sacudida y *hit stop*. También tiene funciones para lanzar morteros en arco
  y hacer daño por contacto.
- **Jefe del Campamento (Misión 1)** — `Assets/Scripts/Enemigos/JefeCampamento.cs` y
  `Assets/Prefabs/Enemigos/JefeCampamento.prefab`: torreta pesada con un patrón fácil de leer que se repite: ráfaga alta
  (hay que agacharse), ráfaga baja (hay que saltar) y lluvia de morteros (hay que moverse).
- **Tanque (Misión 2)** — `Assets/Scripts/Enemigos/VehiculoMiniJefe.cs` y `Assets/Prefabs/Enemigos/TanqueMiniJefe.prefab`:
  persigue al jugador dentro de la arena, dispara obuses y embiste (antes tiembla y parpadea como aviso). Su frente
  está blindado, así que hay que darle por detrás, desde arriba o con granadas. Después hay que destruir el
  `Assets/Prefabs/Enemigos/PuntoControl.prefab`.
- **Comandante Kruger (Misión 3)** — `Assets/Scripts/Enemigos/JefeKruger.cs` y
  `Assets/Prefabs/Enemigos/ComandanteKruger.prefab`: **dos fases según su vida**. Fase 1 (100%–50%): camina lento y
  dispara directo. Fase 2 (50%–0%): se pone rojo, es más rápido, dispara en abanico, lanza morteros y salta; al
  aterrizar suelta una onda de choque hacia ambos lados que hay que saltar.

**Prefabs y configuración**
- **Constructor de prefabs** — `Assets/Editor/ConstructorPrefabs.cs`: genera automáticamente los prefabs de enemigos,
  jugador, objetos, proyectiles y efectos con sus colisionadores, animaciones y valores.
- Recoloreo de los sprites del pack *Fierce Soldier* para distinguir raso, escudo, élite y Kruger
  (`Assets/Art/Generado/Personajes/`).

### Segunda etapa
- **Enemigos que salen volando** — `Assets/Scripts/Enemigos/SaludEnemigo.cs`: ahora guarda la dirección del último
  golpe; al morir el enemigo se vuelve un cuerpo físico con velocidad hacia esa dirección y hacia arriba, gira y
  parpadea antes de desaparecer.
- **Cámara lenta al derrotar un jefe** — `Assets/Scripts/Enemigos/JefeBase.cs`: en la explosión final reutiliza el
  *hit stop* del GameManager pero con el tiempo al 30% durante 1.2 s, y agrega un fogonazo de luz enorme.
- **Destello rojo de daño** — `Assets/Scripts/Core/GestorVisual.cs`: crea por código una imagen de pantalla completa
  con una textura generada (rojo en las orillas, transparente al centro) que aparece al recibir daño y se desvanece.
  Se llama desde `Assets/Scripts/Jugador/VidaJugador.cs`.
- **Vibración** — `Assets/Scripts/Core/Vibracion.cs` y `Assets/Plugins/WebGL/Vibracion.jslib`: en Android llama al
  vibrador del sistema por JNI (`AndroidJavaObject`) con una duración en milisegundos; en el navegador del celular usa
  `navigator.vibrate` mediante un plugin de JavaScript; en PC no hace nada. Vibra al recibir daño, morir, caer a un
  foso, con explosiones grandes y fuerte al derrotar jefes, y respeta la opción de Vibración Sí/No.

---

## 3. Ángel — Niveles, escenario y arte

Construyó los tres mundos del juego: cómo se ven, cómo están armados, qué peligros tienen y su ambiente visual.

### Primera etapa

**Diseño de las tres misiones**
- **Mapas en texto** — `Assets/Niveles/Mapas/Nivel1.txt`, `Nivel2.txt` y `Nivel3.txt`: cada carácter es una celda de
  1×1 (`#` suelo, `=` plataforma, `~` agua, `^` púas, `s`/`e`/`l`/`t` enemigos, `C` checkpoint, `J` jefe, etc.). Así
  se diseña un nivel escribiendo, sin acomodar objetos a mano.
- Acomodo de enemigos, cofres, botiquines y armas, y curva de dificultad entre misiones.
- Textos de cada misión (título, subtítulo y briefing), dentro de `Assets/Editor/ConstructorNiveles.cs`.

**Mecánicas del escenario** (`Assets/Scripts/Niveles/`)
- **Controlador del nivel** — `Assets/Scripts/Niveles/ControladorNivel.cs`: dirige el nivel con una corrutina: muestra
  el briefing y la tarjeta de título, desbloquea al jugador, lo hace reaparecer en el último checkpoint al morir,
  inicia la pelea del jefe, da los bonos y termina con Victoria o Game Over. También guarda la dificultad del nivel
  (vida de enemigos, agresividad y frecuencia de botiquines).
- **Checkpoint** — `Assets/Scripts/Niveles/Checkpoint.cs`: bandera que al pasar guarda el punto de reaparición.
- **Zonas de muerte** — `Assets/Scripts/Niveles/ZonaMuerte.cs`: fosos y agua; el jugador pierde una vida y los enemigos mueren.
- **Alambre de púas** — `Assets/Scripts/Niveles/AlambrePuas.cs`: daño por contacto cada cierto tiempo y empuja hacia afuera.
- **Bloques destructibles** — `Assets/Scripts/Niveles/PlataformaDestructible.cs`: se rompen a balazos o con granadas.
- **Cofres** — `Assets/Scripts/Niveles/Cofre.cs`: se rompen al dispararles y sueltan su objeto
  (`Assets/Prefabs/Objetos/CofreBotiquin.prefab`, `CofreAmetralladora.prefab`, `CofreGranadas.prefab`).
- **Arena del jefe** — `Assets/Scripts/Niveles/ArenaJefe.cs`: al entrar el jugador cierra la arena, bloquea la
  cámara, cambia la música, muestra la barra del jefe y lo activa.
- **Colisiones** — `Assets/Scripts/Niveles/GenerarColisionTilemap.cs`: genera las formas del `TilemapCollider2D` y las
  une en un `CompositeCollider2D` para que el suelo sea una sola pieza.
- **Parallax** — `Assets/Scripts/Niveles/ParallaxCapa.cs`: cada capa de fondo se mueve más lento que la cámara según
  su "factor", lo que da profundidad.

**Arte y escenario**
- **Preparación del arte** — `Herramientas/preparar_arte.py` (Python con Pillow): corta, escala y recolorea los packs
  de sprites y dibuja el arte propio (escudo, púas, contenedores, cajas, bandera, botiquín, granada, escopeta,
  lanzallamas, tiles de la base militar). El resultado queda en `Assets/Art/Generado/`.
- **Primera versión de los mapas** — `Herramientas/generar_mapas.py`.
- **Constructor de niveles** — `Assets/Editor/ConstructorNiveles.cs`: lee cada mapa de texto y arma la escena: pinta
  los tiles en el *Tilemap*, coloca los prefabs según cada carácter, pone fondos parallax y decoración, y configura el
  ControladorNivel.
- **Importación** — `Assets/Editor/ConstructorImportacion.cs`: configura la importación de todo el arte (pixel art,
  filtro *Point*, sin compresión, cuadrícula de cada hoja de sprites), del audio y de las fuentes.
- **Tiles** en `Assets/Niveles/Tiles/` y prefabs de escenario en `Assets/Prefabs/Escenario/` (bloques, contenedores,
  púas y checkpoint).

### Segunda etapa
- **Luces dinámicas** — `Assets/Scripts/Core/AmbienteNivel.cs`: crea por código luces 2D de URP (`Light2D` puntuales).
  Tiene un grupo de 10 luces que se reutilizan: cuando hay un fogonazo o una explosión (llamadas agregadas en
  `Assets/Scripts/Core/Efectos.cs`) prende una luz cálida en ese punto y la apaga poco a poco. Además busca las
  antorchas del nivel y les pone una luz que parpadea con ruido *Perlin*.
- **Post-procesado** — `Assets/Resources/PostProceso.asset` (perfil de *Volume* con Bloom, Vignette, Color Adjustments y
  White Balance). Al cargar el nivel se crea un *Volume* global y se ajusta el color según la misión: selva cálida y
  saturada, base militar fría y metálica, fortaleza rojiza con más contraste. El *bloom* hace brillar las zonas
  iluminadas por las luces.
- **Clima** — en el mismo `AmbienteNivel.cs`: sistemas de partículas creados por código y pegados a la cámara (para que
  siempre cubran la pantalla) con texturas dibujadas por código: lluvia y hojas que caen girando en la selva, polvo
  flotando en la base militar, brasas que suben y ceniza que cae en la fortaleza.
- **Sistema que lo activa** — `Assets/Scripts/Core/GestorVisual.cs`: al cargar cada nivel crea su `AmbienteNivel`.
- **Ícono de la app** — `Herramientas/generar_icono.py`: arma el ícono con el sprite del Comando Alfa disparando sobre
  un atardecer naranja con palmeras. Imágenes en `Assets/Art/Icono/` (ícono completo y las dos capas del ícono
  adaptable de Android), asignadas en la configuración del proyecto.
- **Arte del cómic** — `Herramientas/generar_intro.py`: arma cada viñeta en baja resolución (320×200) con los sprites
  y fondos del juego, le pone contorno, trama de puntos y marco de cómic, y la escala ×3 sin suavizado para conservar
  el pixel art. Imágenes en `Assets/Resources/Intro/` (Kruger, el apagón, el escuadrón y la selva, con versión para
  Alfa y para Bravo).

---

## 4. Abril — Interfaz, música y sonido

Hizo todo lo que el jugador ve y escucha fuera de la acción: menús, HUD, música, efectos y la presentación del juego.

### Primera etapa

**Menús y pantallas** (`Assets/Scripts/UI/`)
- **Splash** — `Assets/Scripts/UI/Splash.cs` y `Assets/Scenes/Splash.unity`: título con aparición y desvanecimiento;
  cualquier botón de aceptar lo salta.
- **Menú principal** — `Assets/Scripts/UI/MenuPrincipal.cs` y `Assets/Scenes/MainMenu.unity`: botones JUGAR, OPCIONES
  y SALIR que muestran u ocultan paneles. El fondo se mueve solo con `Assets/Scripts/UI/FondoAnimadoUI.cs` (cada capa
  desplaza su imagen a distinta velocidad) y los soldados se animan con `Assets/Scripts/UI/AnimadorImagenUI.cs`.
- **Elige tu comando** — `Assets/Scripts/UI/SeleccionPersonaje.cs`: muestra una tarjeta por comando; el seleccionado
  corre dentro de su tarjeta (cambia sus cuadros con el tiempo) y al confirmarlo le dice al GameManager cuál se eligió
  y empieza la partida.
- **Opciones** — `Assets/Scripts/UI/PanelOpciones.cs`: sliders de volumen de música y efectos conectados al AudioManager.
- **Pausa** — `Assets/Scripts/UI/MenuPausa.cs`: ESC o Start detiene el tiempo (`Time.timeScale = 0`) y muestra la
  ventana de pausa; ESC de nuevo reanuda.
- **Final** — `Assets/Scripts/UI/PantallaFinal.cs`: ventana de GAME OVER o VICTORIA con la puntuación final.
- **Botones** — `Assets/Scripts/UI/BotonAnimado.cs`: crecen y cambian de color al pasar el mouse o seleccionarlos con
  mando, con sonido; funcionan aunque el juego esté en pausa.
- **HUD** — `Assets/Scripts/UI/HUD.cs`: barra de vida, vidas con la cara del comando elegido, arma y munición, granadas,
  puntos que "cuentan" hacia arriba, barra del jefe, tarjeta de título, avisos y briefing.
- **Constructor de la interfaz** — `Assets/Editor/ConstructorUI.cs`: genera por código toda la interfaz de las escenas
  (HUD, pausa, final, splash y menú) con la paleta militar del juego.
- **Fuentes** — `Assets/Fuentes/`: Black Ops One (títulos) y Press Start 2P (HUD) como fuentes de TextMesh Pro.

**Comando Bravo**
- `Herramientas/preparar_escuadron.py`: elige los cuadros del pack *Open Gunner*, arma la hoja de sprites del segundo
  comando en el mismo orden que la de Alfa (para que use las mismas animaciones) y dibuja su cara para el HUD.

**Música y sonido** (`Assets/Scripts/Audio/` y `Assets/Audio/`)
- **AudioManager** — `Assets/Scripts/Audio/AudioManager.cs`: tiene canales separados para música y efectos; la música
  cambia con fundido cruzado, los efectos varían un poco el tono para no sonar repetidos, baja la música en pausa y
  guarda los volúmenes.
- **9 pistas** en `Assets/Audio/Musica/`: menú, nivel 1, nivel 2, nivel 3, jefe, final y jingles de inicio de nivel,
  victoria y game over.
- **Efectos de sonido** en `Assets/Audio/SFX/`: disparos de cada arma, explosiones, pasos, salto, aterrizaje, daño,
  objetos, cofres, checkpoint, alarma del jefe, cambio de fase y UI. Dos se sintetizaron (lanzallamas y rodar).
- **Créditos** — `CREDITOS.md` y `Assets/Audio/Licencias/`: todos los recursos con autor, enlace y licencia
  (CC0, CC-BY y SIL OFL).

### Segunda etapa
- **Intro tipo cómic** — `Assets/Scripts/UI/IntroComic.cs`: al empezar una partida nueva, antes del briefing de la
  Misión 1, crea por código una pantalla con 4 viñetas (`Assets/Resources/Intro/`). Cada viñeta aparece con un pequeño
  acercamiento y su texto se escribe letra por letra (`maxVisibleCharacters`). Aceptar completa el texto o pasa a la
  siguiente; el botón **SALTAR** (o ESC) termina. La última viñeta y el texto muestran al comando elegido. La conecta
  `Assets/Scripts/Niveles/ControladorNivel.cs` usando la marca `IntroPendiente` del GameManager (así no se repite al
  reintentar).
- **Pantalla de carga** — `Assets/Scripts/UI/PantallaCarga.cs`, conectada a `Assets/Scripts/Core/Transicion.cs`: al
  entrar a cada misión, sobre el fundido a negro muestra "MISIÓN N", su nombre, uno de 14 consejos al azar (sin repetir
  el anterior) y una barra con el progreso de la carga asíncrona. Espera al menos 2.4 s para alcanzar a leer el consejo.
- **Fondos desenfocados** — `Assets/Scripts/UI/FondoDesenfocado.cs`: en lugar de un fondo negro, toma una foto de la
  pantalla (`ScreenCapture`), la reduce a 1/8 en varios pasos, le aplica un desenfoque de caja y la pone de fondo con
  una capa oscura. Se usa en la selección de comando (detrás se ve el menú desenfocado) y en la intro (detrás se ve el
  nivel sin el HUD).
- **Opciones para celular** — `Assets/Scripts/UI/PanelOpciones.cs`: en celular copia las filas de sliders que ya
  existen para agregar *Tamaño de controles*, *Opacidad de controles* y un botón *Vibración: Sí/No*; agranda la
  ventana y la encoge sola si la pantalla es muy ancha.
- **Menú en la versión web** — `Assets/Scripts/UI/MenuPrincipal.cs`: en el navegador se oculta SALIR (una página no se
  puede cerrar desde el juego) y el recuadro de los botones se ajusta para no dejar un espacio vacío.

---

## Trabajo en conjunto

- **Pruebas de juego** de las tres misiones y ajuste de dificultad.
- **Pruebas en celular y navegador**: controles táctiles, vibración, APK y versión web.
- **Revisión de las escenas y la consola de Unity** antes de cada entrega (0 errores en los tres niveles).
- **Control de versiones** en GitHub con commits descriptivos por funcionalidad.
