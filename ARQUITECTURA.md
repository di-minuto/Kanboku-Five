# HoopQuest — Arquitectura (Fase 1)

Juego 2D de baloncesto + RPG. Unity 6 (2D URP), C#. Resolución base 640x360, PPU 16.

## Decisiones clave
- **Lógica plana 2D + altura virtual.** Jugadores y balón viven en un plano (x, y) en metros (cancha 28 x 15). La altura (salto, vuelo del balón) es una variable aparte (`z`) que solo afecta a la sombra y al offset del sprite. Se dibuja con vista 3/4 y orden por Y.
- **Datos = ScriptableObjects (inmutables). Estado = clases normales** (`PlayerInstance`, `TechniqueProgress`). Así el guardado solo serializa estado.
- **Sistemas pequeños con un contrato** (`IMatchSystem`), hijos de `MatchManager`. El manager solo llama a `Tick` cuando el estado es `Playing`; pausa, duelos y cutscenes de técnica = dejar de tickear (sin tocar `Time.timeScale`).
- **Comunicación por eventos** (`GameEvents`). La UI y el audio escuchan; los sistemas no se conocen entre sí más de lo necesario.
- **Una escena por contexto**, `GameManager` persistente (autocreado).

## Escenas
Boot -> MainMenu -> Overworld <-> TeamManagement -> Match -> (vuelta a Overworld)

## Carpetas (Assets/_Project)
Art, Audio, Data (Players, Teams, Techniques, Items, Story, Tournaments, Courts), Prefabs, Scenes, Scripts (Core, Data, Match, Techniques, RPG, UI, Editor), Settings.

## Sistemas de partido y fase en que se implementan
| Sistema | Función | Fase |
|---|---|---|
| GameManager | estado global, cambio de escena, partido pendiente | 1 |
| MatchManager | director del partido, MatchState, tick de sistemas | 1 |
| PlayerController / PlayerAI | movimiento, control humano / decisiones IA | 2 / 6 |
| BallController | física de balón + altura virtual | 3 |
| PossessionManager | quién tiene el balón, cambios de posesión | 3 |
| PassSystem | pases, interceptaciones | 4 |
| ShotSystem | tiros, % de acierto, canastas | 5 |
| TeamManager | roles, formación, marcaje | 6 |
| DefenseSystem | marcaje, robo, tapón, presión | 7 |
| ReboundSystem | caída del balón y disputa | 8 |
| MatchClock / ScoreManager | reloj, marcador, faltas | 9 |
| DuelSystem | duelo táctico atacante vs defensor | 10 |
| TechniqueSystem | técnicas, SP, cutscene | 11 |
| MatchUI | HUD, menús de duelo/técnicas | 12 |
| StatsSystem | XP, niveles, fórmulas | 11-14 |
| RPG (Overworld) | mapas, NPC, tienda, reclutamiento, historia | 14 |

## ScriptableObjects
- `PlayerData`: id, nombre, sprites, posición, altura, elemento, rareza, personalidad, potencial, stats base + crecimiento, learnset, reclutamiento.
- `TeamData`: identidad, colores, estilo, formación/estrategia por defecto, plantilla.
- `TechniqueData`: categoría, elemento, potencia, coste SP, multiplicadores por nivel (LV1..MAX), usos por nivel, presentación (VFX, sfx, duración).
- Futuros: `ItemData`, `ChapterData`, `TournamentData`, `CourtData`.
