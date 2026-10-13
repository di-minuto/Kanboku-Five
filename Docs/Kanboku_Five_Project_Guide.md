---
title: "KANBOKU FIVE — Documentación del proyecto"
---

<div class="cover">
<div class="logo-box">ESPACIO PARA LOGO</div>
<img src="img/ryu_master_x8.png" class="cover-ryu">
<h1 class="cover-title">KANBOKU FIVE</h1>
<p class="cover-sub">RPG táctico de baloncesto</p>
<p class="cover-doc">Documentación del proyecto</p>
<table class="cover-meta">
<tr><td>Versión de la documentación</td><td>1.2</td></tr>
<tr><td>Fecha</td><td>02/10/2026</td></tr>
<tr><td>Motor</td><td>Unity 6 (6000.6.1f1) · URP 2D · Input System</td></tr>
<tr><td>Estado</td><td>Prototipo jugable en desarrollo</td></tr>
</table>
</div>

<div class="pagebreak"></div>

# Índice {.unnumbered}

<div id="toc-slot"></div>

<div class="pagebreak"></div>

# 1. Cómo usar este documento

Este documento describe **el estado real** del proyecto en la fecha indicada. Reglas que sigue:

- Todas las rutas, scripts y nombres proceden del proyecto real. No se inventa nada.
- Lo que no existe se marca como **«Pendiente de implementar»**.
- Las imágenes proceden de archivos reales del proyecto (cada una indica su ruta). Las capturas de pantalla del juego en ejecución están marcadas como *pendientes* cuando no se han podido obtener.
- La raíz del proyecto en el equipo de desarrollo es `C:\Users\luisl\Unity proyects\HoopQuest\` (la carpeta conserva el nombre antiguo; ver sección 6).
- Cuando una ruta se escribe sin prefijo, es relativa a la raíz del proyecto.

> **Nombre oficial: KANBOKU FIVE.** El nombre «HoopQuest» sobrevive solo como *identificador interno heredado* (namespaces, clave de guardado, nombre de carpeta). Ver sección 6.3.

# 2. Descripción del juego

KANBOKU FIVE es un **RPG táctico de baloncesto 2D** con partidos 5 contra 5, estética pixel art y control táctico por trazado de rutas. El objetivo de diseño es conseguir partidos rápidos y espectaculares que se combinan con elementos de RPG: plantilla, niveles, estadísticas, elementos y técnicas especiales.

Pilares de diseño (permanentes):

1. **Control de todo el equipo, sin jugador seleccionado.** El usuario mantiene clic sobre un jugador y arrastra para dibujar una trayectoria (flecha cian `#35CFFF`); al soltar, el jugador la recorre con un bonus de velocidad del 10 %.
2. **Duelos** cuando hay una interacción real entre rivales, con opciones según la situación.
3. **Tiro = tirador contra canasta.** Los defensores solo intervienen si están en posición válida respecto a la trayectoria.
4. **Seis elementos** con ventaja/desventaja del ±20 %.
5. **Técnicas especiales** integradas en los duelos y tiros.
6. Contenido (personajes, gráficos, nombres, música y código) **original**.

Protagonista actual: **Ryu Rubio**, base español (n.º 10, PG, elemento Eclipse) que acaba de llegar a Japón; la historia arranca allí.

# 3. Cómo abrir y ejecutar el proyecto

## 3.1 Requisitos

- Unity **6000.6.1f1** (Unity 6), con los paquetes ya declarados en `Packages/manifest.json` (URP 2D 17.6.0, Input System 1.20.0).
- Windows (entorno de desarrollo actual).

## 3.2 Abrir

1. Abre **Unity Hub → Add → Add project from disk** y selecciona la carpeta `C:\Users\luisl\Unity proyects\HoopQuest`. (Si Unity Hub aún apunta a la ruta antigua `...\Proyecto Riatu\HoopQuest`, ese proyecto ya no existe ahí: elimínalo de la lista y añade la ruta nueva.)
2. Espera a que Unity importe y compile. Si aparecen errores rojos en la consola, no ejecutes el juego hasta resolverlos.
3. Comprueba en *Edit → Project Settings → Player* que **Product Name = Kanboku Five** (lo fuerza el script `Assets/_Project/Scripts/Editor/ProjectIdentity.cs` al cargar el editor).

## 3.3 Ejecutar

- Abre la escena `Boot` (índice 0 del Build Settings) y pulsa **Play**. El flujo es *Boot → MainMenu → Overworld / TeamManagement → Match*.
- Para saltar entre escenas durante el desarrollo (solo en el Editor): **F1** Boot · **F2** MainMenu · **F3** Overworld · **F4** TeamManagement · **F5** Match · **F6** da el balón al protagonista (script `Core/DevSceneSwitcher.cs`).

## 3.4 Menú del editor

Las herramientas de montaje cuelgan del menú **Kanboku Five/…** (antes «HoopQuest/…»): pasos 1–14 de preparación de carpetas, escenas, datos y sistemas; *Estadísticas* (migración al sistema de 8 estadísticas); *Audio*; *Elementos* (crear/repartir reglas de elementos). Estas herramientas son idempotentes en lo posible, pero **no hace falta volver a ejecutarlas** en un proyecto ya montado.

# 4. Estructura real de carpetas

```text
HoopQuest/                       ← raíz (nombre heredado)
├── ARQUITECTURA.md              ← nota de arquitectura previa (pendiente de revisar)
├── Docs/                        ← esta documentación
├── Assets/
│   ├── _Project/
│   │   ├── Art/                 Characters/RyuRubio, Sprites/{Ball,Court,Maps,Players,Portraits,UI}, Animations/ (vacía), Effects/, Fonts/
│   │   ├── Audio/               (vacía; el audio real está en Assets/Resources/Audio)
│   │   ├── Data/                Players/, Teams/, Techniques/ (ScriptableObjects)
│   │   ├── Prefabs/             (vacía)
│   │   ├── Resources/           GameDatabase.asset
│   │   ├── Scenes/              Boot, MainMenu, Overworld, TeamManagement, Match
│   │   ├── Scripts/             Core, Data, Match, RPG, Editor
│   │   └── Settings/
│   ├── Resources/               ElementRules.asset, ElementIcons/, PlayerSheets/, Audio/
│   ├── Scenes/SampleScene.unity ← escena de plantilla, no está en el Build
│   ├── _Recovery/               copia de recuperación automática de Unity
│   ├── Settings/, Welcome/
├── Packages/ · ProjectSettings/ · Library/ · Logs/ · UserSettings/
└── Claude outputs/              paquetes y previews antiguos generados durante el desarrollo
```

| Carpeta | Qué contiene | Cuándo usarla | Qué no mover |
|---|---|---|---|
| `Assets/_Project/Scripts/Core` | Infraestructura global (GameManager, audio, input, UI base, enums) | Para servicios usados por todas las escenas | Nada: los namespaces dependen de los nombres de clase |
| `Assets/_Project/Scripts/Data` | Definiciones de datos (PlayerData, TeamData, TechniqueData, PlayerStats…) | Al añadir campos o tipos de datos | Los `.asset` serializados referencian estas clases por GUID del script |
| `Assets/_Project/Scripts/Match` | Todo el partido (sistemas, jugadores, balón, cámara, UI) | Al tocar jugabilidad | Los sistemas se descubren automáticamente en `Match.unity` |
| `Assets/_Project/Scripts/RPG` | Menú, mundo, plantilla, historia, guardado | Al tocar la capa RPG | `GameDatabase` debe seguir cargable desde `Resources` |
| `Assets/_Project/Scripts/Editor` | Herramientas de editor | Para montar/migrar datos | No incluir en builds |
| `Assets/_Project/Data` | ScriptableObjects de jugadores, equipos y técnicas | Al crear contenido | Los GUID de los `.asset` (los referencian equipos y la base de datos) |
| `Assets/Resources` | Todo lo cargado por código con `Resources.Load` | Audio, hojas de jugadores, iconos de elementos, reglas | **Nombres y rutas**: el código carga por ruta (`PlayerSheets/Players/<id>`, `ElementRules`, `Audio/...`) |
| `Assets/_Project/Art/Characters/RyuRubio` | Arte de origen de Ryu (retrato, paleta, hojas) | Referencia de arte | La hoja usada en juego es la de `Resources/PlayerSheets/Players/ryu_rubio.png` |

# 5. Controles actuales

Solo se listan los controles que **funcionan** en el código actual (`Match/Systems/HumanInputSystem.cs`, `Core/InputHelper.cs`, `Core/AudioManager.cs`, `Core/DevSceneSwitcher.cs`).

## 5.1 Partido

| Acción | Control |
|---|---|
| Mover a un jugador | Mantener clic izquierdo sobre él y **arrastrar** (línea cian); al soltar recorre la ruta con +10 % de velocidad |
| Clic simple sobre un compañero (sin balón propio) | No mueve a nadie |
| Pase a un compañero | Clic en un compañero cuando tu equipo tiene el balón |
| Pase a un punto de la cancha | Clic en el campo con tu equipo con balón (aparece una marca animada; los cercanos reaccionan) |
| Detener a un jugador | Clic derecho sobre él |
| Cámara arriba / abajo | **W / S** |
| Menú de tiro | **Espacio**, botón TIRAR, o clic sobre la canasta rival con posesión |
| Opciones de menú de tiro / duelo / técnica | Teclas **1–4** o clic en los botones |
| Preparar un pase durante un duelo | Clic en un compañero (se ejecuta solo si se gana el duelo) |
| Cancelar un pase pendiente | **Esc**, clic derecho o botón Volver (el duelo continúa) |
| Pausa / menú | **Esc** (`MatchUI`) |
| Zona de depuración | **P** (`PossessionManager`) |

## 5.2 General

| Acción | Control |
|---|---|
| Silenciar audio | **M** |
| Panel de volúmenes | **F10** |
| Mapa del mundo | **W A S D** / flechas; **E**/**Espacio**/**Intro** interactúan; **Esc** menú; tecla de plantilla (`MenuDown`) abre la alineación |
| Saltar escena (solo Editor) | F1–F6 (sección 3.3) |

## 5.3 Código/comentarios obsoletos pendientes de limpieza

Estos elementos **no funcionan** aunque aparezcan en comentarios o en `InputHelper`:

- **Z / X / C (robar, taponar, presionar):** solo aparecen en el comentario de cabecera de `HumanInputSystem.cs`, en el log de `Phase8SetupTool.cs`, en un comentario de `HumanInputSystem` y como propiedades `StealDown`, `BlockDown`, `PressDown` de `InputHelper.cs` que **ningún script usa**. Contradicen la regla de diseño: *no hay botones permanentes de Robo/Tapón fuera de los duelos*.
- `InputHelper.DropBallDown` (R), `TipOffDown`, `SlowMoDown` (tecla `` ` ``) y `ShiftHeld`: definidos pero sin uso detectado.
- Textos de ayuda de la fase 4/5 en `Phase4SetupTool`/`Phase5SetupTool` que describen controles antiguos.

# 6. Identidad del proyecto y nombres internos

## 6.1 Nombre oficial

**KANBOKU FIVE** (Unity Product Name: `Kanboku Five`, definido en `ProjectSettings/ProjectSettings.asset` y forzado por `Editor/ProjectIdentity.cs`).

## 6.2 Dónde se ve ya el nombre oficial

- Título del menú principal «KANBOKU FIVE» y subtítulo «RPG táctico de baloncesto» (`RPG/MainMenuScreen.cs`).
- Menús del editor `Kanboku Five/…` y `Create → Kanboku Five → …` (renombrados el 02/10/2026); logs con prefijo `[Kanboku Five]`.
- Metadatos de `ProjectSettings.asset`: `productName`, `projectName`, `metroPackageName`.
- Log de arranque (`Core/GameBootstrap.cs`).
- Texto de historia (`RPG/Story.cs`) y esta documentación.

## 6.3 Legacy internal identifier: HoopQuest

Se mantiene **a propósito** para no romper serialización, scripts ni datos:

| Identificador heredado | Dónde |
|---|---|
| Namespaces `HoopQuest.Core`, `.Data`, `.Match`, `.RPG` | Todos los scripts de `Assets/_Project/Scripts` |
| Clave de guardado `HoopQuestSave_v1` | `RPG/RpgState.cs` |
| Nombre de la carpeta raíz | `C:\Users\luisl\Unity proyects\HoopQuest\` |

> **Aviso:** al cambiar el *Product Name* de Unity cambia la ubicación de `PlayerPrefs` en Windows; los volúmenes y el guardado anteriores (registrados bajo el nombre antiguo) no se encontrarán y el juego empezará con valores por defecto.

# 7. Arquitectura

## 7.1 Visión general

```text
                   ┌────────────────────────┐
                   │ GameManager (singleton │   Core: estado global, cambio de escena
                   │ auto-creado, persiste) │
                   └───────────┬────────────┘
        Boot → MainMenu → Overworld / TeamManagement → Match
                                                         │
                          ┌──────────────────────────────▼───────────────────────┐
                          │ MatchManager  (descubre todos los IMatchSystem de la  │
                          │ escena, los ordena por IOrderedSystem.Order y los     │
                          │ actualiza solo en MatchState.Playing)                 │
                          └──────────────────────────────────────────────────────┘
```

`MatchManager` gestiona los estados `NotStarted, Intro, Playing, Paused, TechniqueCutscene, Duel, ShotMenu, Timeout, Ended`. La velocidad global del partido es `gameSpeed = 0.7` (se aplica a `Time.timeScale`).

## 7.2 Sistemas del partido y orden de ejecución

| Orden | Sistema (clase real) | Archivo | Responsabilidad |
|---:|---|---|---|
| −100 | `TeamManager` | `Match/Systems/TeamManager.cs` | Crea los 10 jugadores en cancha desde `TeamData`/`PlayerInstance` |
| −20 | `HumanInputSystem` | `Match/Systems/HumanInputSystem.cs` | Rutas por arrastre, pases, clic en canasta |
| −15 | `AISystem` | `Match/Systems/AISystem.cs` | IA de rivales y de compañeros (posiciones, spacing, defensa) |
| 0 | `MovementSystem` | `Match/Systems/MovementSystem.cs` | Sigue las rutas y aplica velocidad (sin interfaz de orden) |
| 10 | `BallController` | `Match/Ball/BallController.cs` | Física/estado del balón |
| 12 | `PassSystem` | `Match/Systems/PassSystem.cs` | Pases a jugador o punto |
| 13 | `TechniqueSystem` | `Match/Systems/TechniqueSystem.cs` | Técnicas especiales |
| 14 | `ShotSystem` | `Match/Systems/ShotSystem.cs` | Tiros: estilos, menú, fases |
| 16 | `DefenseSystem` | `Match/Systems/DefenseSystem.cs` | Comprobaciones de tapón según trayectoria |
| 17 | `DuelSystem` | `Match/Systems/DuelSystem.cs` | Duelos por proximidad |
| 18 | `ReboundSystem` | `Match/Systems/ReboundSystem.cs` | Rebotes |
| 20 | `PossessionManager` | `Match/Systems/PossessionManager.cs` | **Única fuente de verdad** de la posesión |
| 22 | `MatchFlowSystem` | `Match/Systems/MatchFlowSystem.cs` | Reloj, reloj de posesión de 20 s, cuartos, saques |
| 30 | `StatsSystem` | `Match/Systems/StatsSystem.cs` | Estadísticas del partido |

Otros componentes del partido: `CameraFollow` (cámara pixel-perfect vertical, W/S), `CourtGeometry` (cancha 26×60; aros en y=±27.9; línea de tres a 9.16), `Formation`, `MatchUI`, `PlaceholderArt`, `SortingUtil`, `PassMarker`, `PlayerController`, `PlayerRegistry`, `PlayerRuntimeStats`, `PlayerView`, `CourtView`, `BallView`, `PostDuelActions` (`IPostDuelAction`/`PostDuelPass`).

## 7.3 Nombres reales (importante)

| Concepto | Nombre REAL en el código | No existe |
|---|---|---|
| Base de datos de contenido | `GameDatabase` (`RPG/GameDatabase.cs`, asset en `Assets/_Project/Resources/GameDatabase.asset`, acceso `GameDatabase.Instance`) | `PlayerDatabase` |
| IA | `AISystem` | `PlayerAI` |
| Cámara | `CameraFollow` | `CameraController` |
| Animación | `PlayerAnimationController` + `PlayerSpriteSheet` (código) | **No hay Animator Controller** |

## 7.4 Scripts por carpeta

**Core:** `AudioManager`, `DevSceneSwitcher`, `ElementChart`, `ElementRules`, `Enums`, `ErrorOverlay`, `GameBootstrap`, `GameEvents`, `GameManager`, `InputHelper`, `MatchConfig` (+`MatchResult`), `SceneNames`, `UiKit`.

**Data:** `PlayerData`, `PlayerInstance`, `PlayerStats`, `StatBlock.cs` (contiene `LegacyStatBlock`), `StatFormulas`, `TeamData`, `TechniqueData` (+`TechniqueProgress`, `TechniqueUnlock`).

**RPG:** `GameDatabase`, `LineupScreen`, `MainMenuScreen`, `OverworldController`, `RpgState`, `Story`.

**Editor:** `ElementIconImporter`, `ElementRulesMenu`, `HoopAudioPostprocessor`, `Phase14DataTool`, `Phase2…8SetupTool`, `PlayerSheetImporter`, `ProjectSetupTool`, `StatMigrationTool`, `ProjectIdentity`.

## 7.5 Ficha de los componentes principales

| Componente | Ruta | Responsabilidad | Usa | Vive en | Datos |
|---|---|---|---|---|---|
| `GameManager` | `Core/GameManager.cs` | Estado global, transición de escenas | `SceneNames`, `GameState`, `GameEvents` | Singleton auto-creado (DontDestroyOnLoad) | Entrada: `MatchConfig`; salida: `MatchResult` |
| `MatchManager` | `Match/MatchManager.cs` | Orquesta sistemas y estados | `IMatchSystem`, `IOrderedSystem` | Escena `Match` | Entrada: `MatchConfig`/equipos; salida: `MatchResult` |
| `TeamManager` | `Match/Systems/TeamManager.cs` | Instancia jugadores | `TeamData`, `PlayerInstance`, `Formation` | GameObject `Systems` de `Match` | Lee ScriptableObjects |
| `PlayerController` | `Match/Players/PlayerController.cs` | Estado de un jugador (stats runtime, stun, ruta) | `PlayerRuntimeStats` | GameObject por jugador (creado por código; no hay prefab) | `PlayerInstance.GetStats()` |
| `PossessionManager` | `Match/Systems/PossessionManager.cs` | Quién tiene el balón | `BallController` | Escena `Match` | — |
| `ElementChart` | `Core/ElementChart.cs` | Multiplicadores elementales | `ElementRules` | Estático | `Resources/ElementRules.asset` |
| `RpgState` | `RPG/RpgState.cs` | Plantilla, titulares, derrotados, flags, monedas, guardado | `GameDatabase` | Estático | `PlayerPrefs` JSON, clave `HoopQuestSave_v1` |
| `AudioManager` | `Core/AudioManager.cs` | Música y SFX | `Sfx` (estático) | Singleton | `Resources/Audio/...`, volúmenes en `PlayerPrefs` |

# 8. Flujo de partido

```text
Menú → Overworld → (reto) → MatchConfig → Match
 │
 ├─ Intro (saque inicial)  → Playing
 │     ├─ HumanInputSystem lee ratón → rutas / pases / tiro
 │     ├─ AISystem decide posiciones y defensa
 │     ├─ MovementSystem mueve; BallController/PossessionManager sincronizan balón
 │     ├─ DuelSystem detecta contactos → estado Duel → vuelve a Playing
 │     ├─ ShotSystem → estado ShotMenu → tiro → Rebound / canasta
 │     └─ MatchFlowSystem: reloj, posesión de 20 s, cuartos, saque
 └─ Ended → MatchResult → vuelta a Overworld (RpgState: XP, monedas, derrotados)
```

Un balón suelto o un cambio de posesión siempre pasan por `PossessionManager`; los demás sistemas consultan, no duplican, ese estado.

# 9. Sistema de jugadores

## 9.1 Capas de datos

```text
PlayerData (ScriptableObject)  ──►  PlayerInstance (nivel, XP, técnicas)  ──►  PlayerStats (struct, 8 stats)
        │                                                                          │
        └────────────── TeamData.roster ───────────────────────────────────────────┘
                                                                  ▼
                                           PlayerRuntimeStats (en PlayerController: fatiga + modificadores)
```

- `PlayerData` (`Scripts/Data/PlayerData.cs`): `id`, `displayName`, `number`, `portrait`, `matchSprite`, `spriteSheet`, `bio`, `position`, `heightCm`, `element`, `rarity`, `personality`, `potential`, `level`, `xp`, `stats`, `growth`, técnicas.
- `RpgState` guarda plantilla/titulares; XP necesaria por nivel = `40 + 30·nivel`; nivel máximo 30.

## 9.2 Cómo crear un jugador

1. En Unity: *Create → Kanboku Five → Player Data* (nombre de menú heredado) dentro de `Assets/_Project/Data/Players/`; nómbralo `Player_<id>`.
2. Rellena `id` (único, minúsculas con `_`), nombre, número, posición, elemento, 8 estadísticas base (1–100) y `growth`.
3. Opcional: asigna `spriteSheet`; si no, el juego usa el sprite genérico recoloreado.
4. Añádelo a `GameDatabase` (`Assets/_Project/Resources/GameDatabase.asset`, lista `players`) y a un `TeamData`.
5. Sprite: coloca `Assets/Resources/PlayerSheets/Players/<id>.png` (ver sección 13).

## 9.3 Plantilla actual

Equipo `Team_aurora_high` (`Assets/_Project/Data/Teams/`). Jugadores definidos en `Assets/_Project/Data/Players/`: `Player_ryu_rubio`, `Player_leo_marin`, `Player_nico_vega` (y los de la base de datos creados por la herramienta 13). Hojas de sprite existentes en `Assets/Resources/PlayerSheets/Players/` para ~35 ids.

# 10. Estadísticas y fórmulas

## 10.1 Las 8 estadísticas

`Attack, Control, Defense, Speed, Physical, Stamina, Courage, Luck` (rango base 1–100; con crecimiento hasta 999). Definidas en `Data/PlayerStats.cs`; toda fórmula vive en **`Data/StatFormulas.cs`** (no calcular estadísticas derivadas en otros scripts).

## 10.2 Fórmulas

| Valor | Fórmula |
|---|---|
| ShotPower | Attack |
| PassAccuracy | Control |
| DribblePower | Control·0.7 + Speed·0.3 |
| StealPower | Defense·0.7 + Speed·0.3 |
| BlockPower | Defense·0.6 + Physical·0.25 + Courage·0.15 |
| PhysicalDuel | Physical·0.7 + Courage·0.3 |
| LooseBallRace | Speed·0.7 + Control·0.2 + Luck·0.1 |
| ReboundPower | Physical·0.45 + Defense·0.25 + Control·0.15 + Luck·0.15 |
| MoveSpeed | 2.3 + Speed·0.036 |
| ManualSpeed | MoveSpeed · 1.10 (mientras sigue una orden manual) |

También existen derivados (`DunkPower`, `JumpPower`, `EvadePower`, `ShieldPower`, `ContestPower`, `MaxTension`, `TensionRegenMultiplier`, `StunMultiplier`, `LuckNudge`, `LuckChance`, `LuckPoints`). `PlayerRuntimeStats` añade **fatiga** (energía 0–1 que penaliza Attack/Control/Defense/Speed/Physical) y una lista de modificadores. El aturdimiento se escala con Courage.

## 10.3 Migración

`LegacyStatBlock` (`Data/StatBlock.cs`) conserva el modelo antiguo; `PlayerData.MigrateToEightStats` y el menú *Kanboku Five/Estadísticas* migran los datos antiguos.

# 11. Elementos

**Ciclo oficial:**

```text
Blaze → Frost → Gaia → Tide → Volt → Eclipse → Blaze
```

Cada elemento tiene **ventaja (+20 %)** sobre el siguiente y **desventaja (−20 %)** frente al anterior; el resto es neutral (0 %).

| Elemento | Nombre interno (`Element`) | Icono |
|---|---|---|
| Blaze (fuego) | `Fire` | ![](../Assets/Resources/ElementIcons/element_blaze.png){.ico} |
| Frost (hielo) | `Ice` | ![](../Assets/Resources/ElementIcons/element_frost.png){.ico} |
| Gaia (naturaleza) | `Earth` | ![](../Assets/Resources/ElementIcons/element_gaia.png){.ico} |
| Tide (agua) | `Water` | ![](../Assets/Resources/ElementIcons/element_tide.png){.ico} |
| Volt (rayo) | `Lightning` | ![](../Assets/Resources/ElementIcons/element_volt.png){.ico} |
| Eclipse (oscuridad) | `Dark` | ![](../Assets/Resources/ElementIcons/element_eclipse.png){.ico} |

*Figura: iconos reales de elementos (`Assets/Resources/ElementIcons/`).*

Implementación: `Core/Enums.cs` (enum con alias `Fire=Blaze`…), `Core/ElementRules.cs` (ScriptableObject con la lista `cycle`; cada elemento vence al siguiente de la lista; `advantageBonus = 0.2`), `Core/ElementChart.cs` (`GetMultiplier`, `Beats`) y el asset **`Assets/Resources/ElementRules.asset`**, que guarda el ciclo explícito `Fire, Ice, Earth, Water, Lightning, Dark`.

# 12. Ryu Rubio (protagonista)

| Campo | Valor |
|---|---|
| ID | `ryu_rubio` |
| Nombre | Ryu Rubio |
| Dorsal | 10 |
| Posición | PG |
| Elemento | Eclipse |
| Origen | España (la historia empieza en Japón) |
| Altura | 178 cm |
| Stats base | Attack 68 · Control 82 · Defense 55 · Speed 78 · Physical 52 · Stamina 70 · Courage 72 · Luck 55 |
| Asset | `Assets/_Project/Data/Players/Player_ryu_rubio.asset` |
| ID del protagonista en código | `RpgState.ProtagonistId = "ryu_rubio"`; las partidas antiguas con `leo_marin` se migran al cargar |

Leo Marín **no se ha borrado**: sigue siendo un `PlayerData` independiente (`Player_leo_marin.asset`).

![Sprite maestro de Ryu Rubio (24×43, ampliado ×8)](img/ryu_master_x8.png){.portrait}

*Figura: sprite maestro vigente `Assets/_Project/Art/Characters/RyuRubio/ryu_master_24x43.png` (ampliado ×8 en `Docs/img/ryu_master_x8.png`).*

> **Referencia visual vigente de Ryu:** `ryu_master_24x43.png` (maestro) y la hoja de juego `Assets/Resources/PlayerSheets/Players/ryu_rubio.png` (252×2160, preview `ryu_sheet_v2_preview_x4.png`). Los archivos `RyuRubio_Portrait*.png`, `RyuRubio_Palette.png`, `RyuRubio_Icon.png`, `RyuRubio_Expressions.png`, `RyuRubio_Aura_Poses.png`, `RyuRubio_Sheet_Presentacion.png`, `RyuRubio_SpriteSheet_Blue.png` y `ryu_rubio_game_sheet.png` pertenecen al diseño **anterior (obsoleto)**: siguen en la carpeta pero **no se usan como referencia** ni aparecen en este documento.

**Técnicas:** Ryu usa de momento las técnicas de Leo (`Tech_phantom_crossover`, `Tech_meteor_dunk`; `Rally Cry`). Las **técnicas propias de Eclipse están pendientes de implementar**.

# 13. Sprites y animaciones

## 13.1 Cómo funciona (todo por código)

- No existe Animator Controller ni prefabs de personaje. La lógica de animación está en `Match/Animation/PlayerAnimationController.cs` y las hojas se interpretan con `PlayerSpriteSheet` / `PlayerSpriteSet` / `PlayerSheetLibrary`.
- Las hojas se cargan de `Assets/Resources/PlayerSheets/Players/<id>.png`; si falta, se usa una hoja genérica `char_XX_*.png` (en `Assets/Resources/PlayerSheets/`) recoloreada con colores clave (magenta/cian/verde).
- La lógica de gameplay (`PlayerController`) está separada de lo visual (`PlayerView`, `PlayerAnimationController`).
- Importación pixel art: filtro Point (herramienta `Editor/PlayerSheetImporter.cs`).

## 13.2 Dos formatos de hoja conviven (decisión visual actual)

| | Hojas genéricas (resto de jugadores) | Hoja de Ryu Rubio |
|---|---|---|
| Archivo | 168×1320 px | 252×2160 px |
| Frame | **28×40** | **42×60** |
| Filas | 33 (11 acciones × 3 vistas) | 36 |
| PPU | 16 (cámara pixel-perfect) | 24 |
| Extras | — | `SupportsBallSync`, `DribbleStand`, anclas `BallHandPoint`/`PassReleasePoint`/`ShotReleasePoint` |

> Es una **decisión visual actual, no el estándar final**. Está previsto **normalizar** el tamaño de frame y PPU de todos los personajes más adelante.

![Hoja de Ryu: una fila por acción](img/ryu_actions.png){.tall}

*Figura: vista frontal de las 12 acciones de la hoja vigente `Resources/PlayerSheets/Players/ryu_rubio.png` (×2; composición generada a partir del archivo real, `Docs/img/ryu_actions.png`). La hoja completa tiene 36 filas = 12 acciones × 3 vistas.*

## 13.3 Animaciones

La hoja vigente de Ryu contiene **las 12 acciones** (3 vistas cada una) y `PlayerSpriteSheet` define el mismo orden y número de frames (`SheetLayout.Clips`); `Has(accion)` indica si la hoja trae esa fila.

| # | Acción | Frames | fps | Bucle |
|--:|---|--:|--:|:-:|
| 0 | Idle | 4 | 5 | sí |
| 1 | Run | 6 | 12 | sí |
| 2 | Dribble | 6 | 12 | sí |
| 3 | Pass | 4 | 14 | no |
| 4 | Shoot | 5 | 11 | no |
| 5 | Dunk | 5 | 10 | no |
| 6 | Steal | 4 | 14 | no |
| 7 | Block | 4 | 10 | no |
| 8 | Receive | 3 | 10 | no |
| 9 | Hit (Stunned) | 3 | 8 | no |
| 10 | Victory | 4 | 8 | sí |
| 11 | DribbleStand | 6 | 12 | sí |

`PlayerAction` (usado en `PlayerAnimationController`) cubre Idle, Run, Dribble, DribbleStand, Pass, Shoot, Dunk, Steal, Block, Receive, Hit y Victory. **Pendiente de verificar en ejecución:** que cada acción se dispare en el momento correcto y que las poses de la hoja (algunas filas se parecen mucho entre sí) tengan la calidad artística deseada. Las hojas genéricas traen el mismo layout con 28×40.

## 13.4 Añadir un personaje visual

1. Crea la hoja siguiendo el formato (genérico 28×40 o Ryu 42×60; ver tabla) en PNG con fondo transparente.
2. Guárdala como `Assets/Resources/PlayerSheets/Players/<id>.png` (mismo `id` que `PlayerData`).
3. Deja que `PlayerSheetImporter` fije filtro Point y sin compresión; verifica en Inspector.
4. Entra en el partido: `PlayerView` carga la hoja por `id`. Si no aparece, comprueba el nombre y la consola.

# 14. Balón y posesión

- **`PossessionManager`** es la única fuente de verdad de quién posee el balón; `BallController` mueve/representa el balón y `BallView` lo dibuja (debe ser siempre visible: posesión, bote, pase, tiro).
- Un jugador aturdido no conserva posesión protegida.
- Secuencia al perder un duelo con balón: `Duel Lost → Remove Possession → Transfer Ball / Loose Ball → Stun`.
- Balón suelto: carrera por `LooseBallRace`.

# 15. Pases

- `PassSystem` (orden 12) soporta pases a jugador o a un punto de la cancha; muestra `PassMarker` animado.
- Los compañeros cercanos reaccionan e intentan recibir.
- **PendingPass** durante un duelo: `Duel Win → ejecuta PendingPass`; `Duel Lost → cancela`. Implementado con `IPostDuelAction`/`PostDuelPass`. Cancelar la selección (Esc, clic derecho, botón) **no cancela el duelo**.

# 16. Tiros

- `ShotSystem` (orden 14): enfrentamiento **tirador vs canasta**; clic sobre la canasta rival con posesión abre el sistema de tiro (menú con teclas 1–3).
- Estilos: `Lob` («Tiro bombeado») y `Scoop` («Vaselina»); zona de tiro `ShootZone = 10.5`; hay protección de racha («pity»).
- Presión por rivales cercanos y fases `Idle / Flying / Falling / Wait`.
- `DefenseSystem` valida taponadores por geometría de trayectoria (alcance, distancia a lo largo y lateral, altura del balón). Un defensor alejado no puede bloquear.
- El equipo humano **no tira automáticamente**.

# 17. IA

`AISystem` (`Match/Systems/AISystem.cs`) coordina posicionamiento por rol (PG, SG, SF, PF, C) dinámico según balón y rivales: spacing, líneas de pase y desmarques en ataque; asignaciones, protección de aro y ayudas en defensa. No se usan colisiones físicas para separar jugadores.

**Limitaciones conocidas (ver sección 22):** necesita ajuste fino de comportamiento; las ayudas defensivas y el desmarque son mejorables; no hay niveles de dificultad de IA.

# 18. Duelos

`DuelSystem` (orden 17) se activa por proximidad entre rivales (`triggerDistance = 1.5`, `contactTime = 0.25`).

| Rol | Opciones |
|---|---|
| Atacante | Esquivar · Regate · Supertécnica |
| Defensor | Robo · Carga · Supertécnica |

Resolución: matriz de ventajas `{{1,−1},{−1,1}}`, multiplicador elemental, puntos de suerte; empate si la diferencia es ≤ 3. El perdedor sufre `Stun` (2.6 s); si tenía balón, lo pierde antes.

```text
        contacto rival (≥0.25 s, ≤1.5)
              │
         [Duelo: elegir opciones]──Esc/pase pendiente──► PendingPass
              │
        resolver (stats·elemento·suerte)
        ┌─────┼──────────┐
     Gana A   Empate    Gana D
        │       │          │
  PendingPass  sigue   posesión→D, Stun A
  (si procede)
              ▼
         vuelve a Playing
```

# 19. Técnicas especiales

- Definidas por `TechniqueData` (ScriptableObject) con progreso `TechniqueProgress` y desbloqueos `TechniqueUnlock`; se ejecutan en `TechniqueSystem` (orden 13), con cinemática (`MatchState.TechniqueCutscene`).
- Existentes: `Tech_phantom_crossover` y `Tech_meteor_dunk` (más las generadas por la herramienta 13).
- Pueden usarse dentro de duelos (Supertécnica) y en el menú de tiro (opción 3).

**Cómo crear una técnica:** *Create → Kanboku Five → Technique Data* en `Assets/_Project/Data/Techniques/`; define nombre, elemento, tipo/uso, coste de tensión y efecto; añádela a `GameDatabase.techniques`; asígnala a un `PlayerData`. Los efectos nuevos requieren soporte en `TechniqueSystem`.

# 20. Audio

- `AudioManager` (singleton) y la clase estática `Sfx` cargan de `Assets/Resources/Audio/`.
- Música (`Music/`): `menu`, `explore`, `match_normal`, `match_boss`, `victory`, `defeat`.
- SFX (`SFX/`, 28 archivos): `dribble_1-4`, `pass`, `receive`, `shoot`, `net`, `rim`, `backboard`, `dunk`, `steal`, `block`, `whistle`, `duel_start/win/lose`, `tech_appear/charge/impact`, `ui_select/cancel`, elementales `el_fire/ice/earth/water/volt/dark`.
- Controles: **M** silencia, **F10** panel de volumen. Importación configurada por `Editor/HoopAudioPostprocessor.cs`.

# 21. Cómo añadir un equipo

1. *Create → Kanboku Five → Team Data* en `Assets/_Project/Data/Teams/` (`Team_<id>`).
2. Rellena nombre y `roster` (≥ 5 jugadores; `Formation.OnCourt = 5`).
3. Regístralo en `GameDatabase.teams`.
4. Para enfrentarlo, añade el reto en `RPG/OverworldController.cs`/`Story.cs` (fuente de los rivales del mundo).

# 22. Cómo añadir un personaje jugable

Seguir secciones 9.2 y 13.4: `PlayerData` → `GameDatabase` → `TeamData` → hoja de sprite → (si se desea) técnicas propias.

# 23. Estado del desarrollo

Leyenda: ✅ funciona de extremo a extremo y razonablemente estable · ⚠️ funciona pero incompleto / necesita ajuste · ❌ no implementado · 🐛 existe con bug importante conocido.

> Esta tabla es **conservadora**: el código que existe no basta para marcar ✅. Ninguna parte ha sido verificada con compilación ni pruebas automáticas en esta fecha.

| Área | Estado | Comentario |
|---|:---:|---|
| Flujo de escenas Boot→Menú→Mundo→Partido | ⚠️ | Existe; sin verificación de compilación reciente |
| Movimiento por trayectoria + bonus 10 % | ⚠️ | Implementado; ajuste de sensación pendiente |
| Cámara W/S | ⚠️ | Funciona; ajuste pendiente |
| Posesión (fuente única) | ⚠️ | Centralizada; casos límite sin probar |
| Pases (jugador/punto/PendingPass) | ⚠️ | Implementados; ajuste pendiente |
| Tiros y rebotes | ⚠️ | Implementados; ajuste de probabilidades pendiente |
| Tapones por trayectoria | ⚠️ | Implementado |
| Duelos | ⚠️ | Implementados; equilibrio pendiente |
| IA de equipo | ⚠️ | Funcional pero mejorable |
| Elementos (ciclo corregido) | ⚠️ | Código y asset corregidos; sin probar en ejecución |
| Sistema de 8 estadísticas | ⚠️ | Refactor reciente sin verificar compilación |
| Técnicas especiales | ⚠️ | Solo 2–3 técnicas genéricas |
| Técnicas propias por elemento/personaje | ❌ | Pendiente (Eclipse de Ryu incluido) |
| RPG: mundo, plantilla, guardado | ⚠️ | Existe; guardado afectado por cambio de Product Name |
| Audio | ⚠️ | Archivos e integración presentes |
| Ryu: 12 acciones (hoja v2 42×60) | ⚠️ | Hoja completa y acciones referenciadas en código; sin verificar en ejecución |
| Ryu: revisión artística de poses de acción | ⚠️ | Algunas filas son muy parecidas entre sí |
| Animator Controller | ❌ | No existe (animación por código) |
| Prefabs | ❌ | Carpeta vacía; todo se crea por código |
| Estándar único de sprites | ❌ | 28×40 y 42×60 conviven |
| Documentación / PDF | ⚠️ | Esta versión |
| Controles obsoletos Z/X/C | 🐛 | Código huérfano que contradice el diseño |

# 24. Bugs y limitaciones reales

- La **compilación en Unity no ha sido verificada** tras el refactor de estadísticas ni tras las correcciones del 02/10/2026.
- Dos estándares de sprite (28×40 / 42×60).
- Comentarios y funciones de `InputHelper` obsoletos (sección 5.3).
- `Assets/_Project/Art/Characters/RyuRubio/README.md` describe una hoja 28×40 antigua del diseño anterior (desactualizado).
- Quedan archivos de Ryu del diseño antiguo en `Art/Characters/RyuRubio/` (Portrait, Palette, Presentacion, SpriteSheet_Blue, ryu_rubio_game_sheet…); conviene moverlos a una carpeta `_Obsoleto`.
- Ryu usa técnicas de Leo; no hay técnicas Eclipse propias.
- Cambiar el Product Name reinicia `PlayerPrefs` (volúmenes/guardado previos).
- Carpetas vacías (`Art/Animations`, `Prefabs`, `Audio`) y `ARQUITECTURA.md` previo sin revisar; carpeta `_Recovery` y `Claude outputs` son basura de proceso.
- Capturas de pantalla del partido: **pendientes** (no se pudo abrir el editor durante la generación de este documento).

# 25. Próximos pasos

1. Abrir en Unity, verificar compilación y recorrer Boot→Partido.
2. Eliminar el código/comentarios obsoletos (Z/X/C, `InputHelper` sin uso).
3. Verificar en partido que las 12 animaciones de Ryu se disparan bien y pulir las poses de acción.
4. Normalizar el formato de sprites (frame y PPU) de todos los personajes.
5. Crear técnicas Eclipse propias para Ryu y técnicas por elemento.
6. Convertir jugadores y balón en prefabs; valorar un Animator Controller o mantener el sistema por código.
7. Ajustar IA, duelos y probabilidades de tiro con partidas reales.
8. Decidir si se renombran namespaces `HoopQuest.*`, la clave de guardado y la carpeta raíz a Kanboku Five (con migración de guardado).
9. Añadir capturas reales a este documento.

# 26. Changelog

| Versión doc. | Fecha | Cambios |
|---|---|---|
| 1.0 | 02/10/2026 | **Creación de la documentación.** Proyecto renombrado oficialmente a **Kanboku Five** (Product Name, título del menú, textos, log; identificadores internos «HoopQuest» conservados). **Ciclo de elementos corregido** al oficial `Blaze → Frost → Gaia → Tide → Volt → Eclipse → Blaze` (ciclo anterior, incorrecto: `Blaze → Gaia → Eclipse → Frost → Volt → Tide → Blaze`); corregidos `ElementRules.cs`, `ElementRules.asset`, comentarios de `TechniqueSystem` y `Enums`. **Ryu Rubio** pasa a `PlayerData` independiente (`ryu_rubio`, n.º 10, PG, Eclipse, España), añadido a `Team_aurora_high` y `GameDatabase`; Leo Marín se conserva; protagonista de historia/overworld/`RpgState` cambiado de Leo a Ryu con migración de guardados. **Sistema de 8 estadísticas** (Attack, Control, Defense, Speed, Physical, Stamina, Courage, Luck) con `StatFormulas` centralizadas y `PlayerRuntimeStats` (fatiga/modificadores). Documentados nombres reales (`GameDatabase`, `AISystem`, `CameraFollow`, `PlayerAnimationController`+`PlayerSpriteSheet`), controles vigentes y obsoletos, y las dos escalas de sprite. |
| 1.1 | 02/10/2026 | **Mejora visual del PDF** (portada con sprite, tablas y diagramas más claros). **Referencia de Ryu actualizada** al sprite vigente (`ryu_master_24x43.png` + hoja v2 42×60 con 12 acciones); retratos, paleta y hojas antiguas marcados como obsoletos y retirados del documento. Corregido: las 12 animaciones sí existen en la hoja de Ryu (antes se indicaba que solo 3). |
| 1.2 | 02/10/2026 | **Renombrado visible a Kanboku Five:** menús del editor (`HoopQuest/…` → `Kanboku Five/…`, también *Create → Kanboku Five → …*), prefijo de logs, mensajes, subtítulo del menú principal («RPG táctico de baloncesto»; ya no «La Copa Riatu», que sigue siendo el nombre del torneo en la historia) y metadatos de `ProjectSettings.asset`. Se mantienen los namespaces `HoopQuest.*`, la clave `HoopQuestSave_v1` y la carpeta raíz. |
