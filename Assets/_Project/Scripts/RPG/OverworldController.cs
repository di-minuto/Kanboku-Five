using System;
using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Data;
using HoopQuest.Match;

namespace HoopQuest.Core
{
    /// <summary>
    /// FASE 14 - Mapa de Riatu (pixel art procedural). Camina con WASD/flechas o haz clic (busca ruta).
    /// E / Espacio / clic en NPC = interactuar. Gimnasios = partidos de la Copa. NPCs = fichajes.
    /// Objetos brillantes = misiones. M = plantilla.
    /// </summary>
    public class OverworldController : MonoBehaviour
    {
        // ---------- Mapa ----------
        private const int MapW = 60, MapH = 40, Tile = 16;
        private enum T : byte { Grass, Path, Water, Tree, Wall, Roof, Door, Flower }
        private T[,] map = new T[MapW, MapH];
        private static readonly Vector2Int[] ClearSpots =
        {
            new Vector2Int(11, 22), new Vector2Int(18, 21), new Vector2Int(24, 16), new Vector2Int(36, 21), new Vector2Int(40, 16),
            new Vector2Int(42, 21), new Vector2Int(34, 16), new Vector2Int(55, 21), new Vector2Int(12, 14), new Vector2Int(30, 19)
        };

        private class Building
        {
            public string label; public RectInt rect; public Vector2Int door; public bool doorOnTop;
            public Color color; public string kind; public string teamId; public int rivalIndex = -1;
        }
        private readonly List<Building> buildings = new List<Building>();

        private class Actor
        {
            public string id, name, kind;         // kind: coach | recruit | item
            public Vector2 pos;
            public PlayerData data;
            public SpriteRenderer sr;
            public string flag;
        }
        private readonly List<Actor> actors = new List<Actor>();

        // ---------- Jugador ----------
        private Transform player;
        private SpriteRenderer playerSr;
        private Vector2 pos;
        private readonly List<Vector2> path = new List<Vector2>();
        private Actor autoTarget;
        private Building autoDoor;
        private Camera cam;
        private float speed = 6.2f;

        // ---------- Diálogo ----------
        private readonly DialogueBox dialogue = new DialogueBox();   // compartido con el prólogo (RPG/DialogueBox.cs)
        private bool menuOpen;
        private string toast; private float toastUntil;
        private bool afterInit;

        private bool InDialogue => dialogue.Active;

        // ============================================================ Inicio
        private void Start()
        {
            RpgState.EnsureLoaded();
            cam = Camera.main;
            if (cam != null) { cam.orthographic = true; cam.orthographicSize = 11.25f; cam.backgroundColor = new Color(0.1f, 0.14f, 0.2f); }
            BuildLayout();
            RenderMap();
            SpawnActors();
            SpawnPlayer();
            ShowPostMatchStory();
        }

        private void BuildLayout()
        {
            var db = GameDatabase.Instance;
            // Edificios: casa (Aurora) y los 5 gimnasios rivales
            buildings.Add(new Building { label = "Aurora High", kind = "home", rect = new RectInt(6, 24, 8, 6), door = new Vector2Int(9, 24), color = new Color(0.98f, 0.62f, 0.15f) });
            var rects = new[] { new RectInt(20, 30, 8, 6), new RectInt(44, 26, 8, 6), new RectInt(44, 6, 8, 6), new RectInt(6, 6, 8, 6), new RectInt(26, 6, 8, 6) };
            var top = new[] { false, false, true, true, true };
            for (int i = 0; i < Story.Rivals.Length; i++)
            {
                var rv = Story.Rivals[i];
                var team = db != null ? db.Team(rv.teamId) : null;
                buildings.Add(new Building
                {
                    label = rv.gym, kind = "gym", rect = rects[i], door = rv.door, doorOnTop = top[i],
                    color = team != null ? team.primaryColor : Color.gray, teamId = rv.teamId, rivalIndex = i
                });
            }

            // Hierba base
            var rng = new System.Random(12345);
            for (int x = 0; x < MapW; x++)
                for (int y = 0; y < MapH; y++)
                    map[x, y] = T.Grass;

            // Lago (SE)
            for (int x = 53; x < 59; x++) for (int y = 3; y < 15; y++) map[x, y] = T.Water;

            // Caminos principales
            for (int x = 3; x <= 57; x++) { map[x, 18] = T.Path; map[x, 19] = T.Path; }
            for (int y = 12; y <= 36; y++) { map[29, y] = T.Path; map[30, y] = T.Path; }

            // Edificios y ramales de camino
            foreach (var b in buildings)
            {
                for (int x = b.rect.xMin; x < b.rect.xMax; x++)
                    for (int y = b.rect.yMin; y < b.rect.yMax; y++)
                    {
                        bool front = b.doorOnTop ? y == b.rect.yMax - 1 : y == b.rect.yMin;
                        map[x, y] = front ? T.Wall : T.Roof;
                    }
                map[b.door.x, b.door.y] = T.Door;
                if (b.doorOnTop) for (int y = b.door.y + 1; y <= 18; y++) if (map[b.door.x, y] == T.Grass) map[b.door.x, y] = T.Path;
                if (!b.doorOnTop) for (int y = b.door.y - 1; y >= 19; y--) if (map[b.door.x, y] == T.Grass) map[b.door.x, y] = T.Path;
            }

            // Árboles y flores (se despejan los sitios donde estarán los NPC y objetos)
            for (int x = 0; x < MapW; x++)
                for (int y = 0; y < MapH; y++)
                {
                    if (map[x, y] != T.Grass) continue;
                    bool nearPath = false;
                    for (int dx = -2; dx <= 2 && !nearPath; dx++)
                        for (int dy = -2; dy <= 2; dy++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= MapW || ny >= MapH) continue;
                            if (map[nx, ny] == T.Path || map[nx, ny] == T.Door || map[nx, ny] == T.Wall) { nearPath = true; break; }
                        }
                    bool spot = false;
                    foreach (var sp in ClearSpots) if (Mathf.Abs(x - sp.x) <= 1 && Mathf.Abs(y - sp.y) <= 1) { spot = true; break; }
                    if (spot) continue;
                    bool border = x < 2 || y < 2 || x >= MapW - 2 || y >= MapH - 2;
                    double r = rng.NextDouble();
                    if (border && r < 0.8) map[x, y] = T.Tree;
                    else if (!nearPath && r < 0.09) map[x, y] = T.Tree;
                    else if (r > 0.94) map[x, y] = T.Flower;
                }
        }

        private bool Solid(int x, int y)
        {
            if (x < 0 || y < 0 || x >= MapW || y >= MapH) return true;
            var t = map[x, y];
            return t == T.Water || t == T.Tree || t == T.Wall || t == T.Roof;
        }

        // ============================================================ Render
        private void RenderMap()
        {
            var tex = new Texture2D(MapW * Tile, MapH * Tile, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[tex.width * tex.height];
            var rng = new System.Random(777);
            for (int tx = 0; tx < MapW; tx++)
                for (int ty = 0; ty < MapH; ty++)
                    PaintTile(px, tex.width, tx, ty, map[tx, ty], rng);
            foreach (var b in buildings) PaintBuildingDetails(px, tex.width, b);
            tex.SetPixels(px); tex.Apply();
            var go = new GameObject("MapSprite");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, Tile);
            SortingUtil.Apply(sr, "Court", -5000);
        }

        private Building BuildingAt(int x, int y)
        {
            foreach (var b in buildings) if (x >= b.rect.xMin && x < b.rect.xMax && y >= b.rect.yMin && y < b.rect.yMax) return b;
            return null;
        }

        private void PaintTile(Color[] px, int stride, int tx, int ty, T t, System.Random rng)
        {
            Color grass = new Color(0.32f, 0.60f, 0.30f);
            for (int i = 0; i < Tile; i++)
                for (int j = 0; j < Tile; j++)
                {
                    float n = (float)rng.NextDouble() * 0.06f - 0.03f;
                    Color c = grass;
                    switch (t)
                    {
                        case T.Path:
                            c = new Color(0.78f, 0.68f, 0.50f); if ((i + j + tx + ty) % 7 == 0) c *= 0.93f; break;
                        case T.Water:
                            c = new Color(0.20f, 0.45f, 0.75f); if (((i + tx * 3) / 3 + j / 4) % 2 == 0 && j % 5 == 1) c = new Color(0.4f, 0.65f, 0.9f); break;
                        case T.Tree:
                        {
                            float dx = i - 7.5f, dy = j - 9f;
                            if (dx * dx + dy * dy < 30f) c = new Color(0.13f, 0.40f, 0.18f) * (dy > 1 ? 1.15f : 0.9f);
                            else if (i >= 7 && i <= 8 && j < 4) c = new Color(0.42f, 0.28f, 0.16f);
                            break;
                        }
                        case T.Flower:
                            if ((i == 5 && j == 5) || (i == 11 && j == 9)) c = new Color(1f, 0.8f, 0.3f);
                            else if ((i == 9 && j == 3) || (i == 3 && j == 12)) c = new Color(0.95f, 0.5f, 0.6f);
                            break;
                        case T.Wall:
                        case T.Roof:
                        case T.Door:
                            c = new Color(0.5f, 0.5f, 0.55f); break;
                    }
                    c += new Color(n, n, n, 0f);
                    c.a = 1f;
                    px[(ty * Tile + j) * stride + tx * Tile + i] = c;
                }
        }

        private void PaintBuildingDetails(Color[] px, int stride, Building b)
        {
            Color roof = Color.Lerp(b.color, Color.black, 0.15f);
            Color roof2 = Color.Lerp(b.color, Color.white, 0.2f);
            Color wall = Color.Lerp(b.color, new Color(0.9f, 0.88f, 0.82f), 0.65f);
            for (int tx = b.rect.xMin; tx < b.rect.xMax; tx++)
                for (int ty = b.rect.yMin; ty < b.rect.yMax; ty++)
                {
                    bool isWall = b.doorOnTop ? ty == b.rect.yMax - 1 : ty == b.rect.yMin;
                    for (int i = 0; i < Tile; i++)
                        for (int j = 0; j < Tile; j++)
                        {
                            Color c;
                            if (isWall)
                            {
                                c = wall;
                                bool window = tx != b.door.x && (i >= 4 && i <= 11 && j >= 6 && j <= 12) && (tx - b.rect.xMin) % 2 == 1;
                                if (window) c = new Color(0.3f, 0.5f, 0.7f);
                                if (j == 0 || j == Tile - 1) c *= 0.85f;
                            }
                            else
                            {
                                c = ((i + j) / 4) % 2 == 0 ? roof : roof2;
                                if (tx == b.rect.xMin && i == 0 || tx == b.rect.xMax - 1 && i == Tile - 1) c *= 0.8f;
                            }
                            if (tx == b.door.x && ty == b.door.y)
                            {
                                c = new Color(0.25f, 0.16f, 0.1f);
                                if (i < 2 || i > 13 || (b.doorOnTop ? j < 2 : j > 13)) c = new Color(0.9f, 0.8f, 0.5f);
                            }
                            px[(ty * Tile + j) * stride + tx * Tile + i] = c;
                        }
                }
        }

        // ============================================================ Actores
        private void SpawnActors()
        {
            var db = GameDatabase.Instance;
            if (db == null) return;

            AddActor(new Actor { id = "coach", name = "Entrenadora Marisol", kind = "coach", pos = new Vector2(11.5f, 22.5f) }, null, new Color(0.7f, 0.2f, 0.5f));
            SpawnRecruit(db, "kai_mendes", 18.5f, 21f);
            SpawnRecruit(db, "sara_lund", 24.5f, 16f);
            SpawnRecruit(db, "rin_okabe", 36.5f, 21f);
            SpawnRecruit(db, "tobias_ruiz", 40.5f, 16f);
            SpawnRecruit(db, "elena_costa", 42.5f, 21f);
            SpawnRecruit(db, "mateo_blanco", 34.5f, 16f);

            AddItem("found_wristband", "Muñequera perdida", 55.5f, 21.5f);
            AddItem("found_lost_ball", "Balón perdido", 12.5f, 14.5f);
        }

        private void SpawnRecruit(GameDatabase db, string id, float x, float y)
        {
            var pd = db.Player(id);
            if (pd == null) return;
            AddActor(new Actor { id = id, name = pd.displayName, kind = "recruit", pos = new Vector2(x, y), data = pd }, pd, Color.white);
        }

        private void AddItem(string flag, string name, float x, float y)
        {
            if (RpgState.Flags.Contains(flag)) return;
            var a = new Actor { id = flag, name = name, kind = "item", pos = new Vector2(x, y), flag = flag };
            var go = new GameObject("Item_" + flag);
            go.transform.position = new Vector3(x, y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderArt.Ball();
            SortingUtil.Apply(sr, "Characters", 100);
            a.sr = sr;
            actors.Add(a);
        }

        private void AddActor(Actor a, PlayerData pd, Color tint)
        {
            var go = new GameObject("Actor_" + a.id);
            go.transform.position = new Vector3(a.pos.x, a.pos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            PlayerData look = pd;
            if (look == null)
            {
                var db = GameDatabase.Instance;
                look = db != null ? db.Player("nico_vega") : null;
            }
            if (look != null) sr.sprite = PlaceholderArt.Player(look, a.kind == "coach" ? tint : PickColor(a.id), new Color(0.15f, 0.15f, 0.25f));
            SortingUtil.Apply(sr, "Characters", -Mathf.RoundToInt(a.pos.y * 100f));
            a.sr = sr;
            actors.Add(a);
        }

        private static Color PickColor(string id)
        {
            int h = Mathf.Abs(id.GetHashCode());
            return Color.HSVToRGB((h % 100) / 100f, 0.55f, 0.85f);
        }

        private void SpawnPlayer()
        {
            var db = GameDatabase.Instance;
            var go = new GameObject("Player_Protagonist");
            player = go.transform;
            playerSr = go.AddComponent<SpriteRenderer>();
            var hero = db != null ? db.Player(RpgState.ProtagonistId) : null;
            var aurora = db != null ? db.Team("aurora_high") : null;
            if (hero != null && aurora != null) playerSr.sprite = PlaceholderArt.Player(hero, aurora.primaryColor, aurora.secondaryColor);

            var sh = new GameObject("Shadow"); sh.transform.SetParent(player, false);
            var ssr = sh.AddComponent<SpriteRenderer>(); ssr.sprite = PlaceholderArt.Shadow();
            SortingUtil.Apply(ssr, "Shadows", 0);

            pos = RpgState.ReturnPos.x > 0f ? RpgState.ReturnPos : new Vector2(30f, 19f);
            player.position = new Vector3(pos.x, pos.y, 0f);
            SnapCamera();
        }

        // ============================================================ Diálogo
        private void Say(string speaker, string text, Action done = null) { dialogue.Say(speaker, text, done); }

        private void Choose(string speaker, string text, string[] options, Action<int> onChoice) { dialogue.Choose(speaker, text, options, onChoice); }

        private void ShowPostMatchStory()
        {
            if (RpgState.PostMatchStory.Count == 0) return;
            foreach (var s in RpgState.PostMatchStory) Say("Historia", s);
            RpgState.PostMatchStory.Clear();
        }

        private void Toast(string t) { toast = t; toastUntil = Time.unscaledTime + 2.5f; }

        // ============================================================ Interacciones
        private void InteractWith(Actor a)
        {
            path.Clear(); autoTarget = null;
            switch (a.kind)
            {
                case "coach": TalkCoach(); break;
                case "recruit": TalkRecruit(a); break;
                case "item":
                    RpgState.Flags.Add(a.flag); RpgState.Save();
                    if (a.sr != null) a.sr.enabled = false;
                    actors.Remove(a);
                    Say("", $"¡Encontraste: {a.name}! Alguien de la ciudad estará muy agradecido.");
                    break;
            }
        }

        private void TalkCoach()
        {
            Say("Entrenadora Marisol", Story.CoachLine(RpgState.Step, RpgState.Champion), () =>
                Choose("Entrenadora Marisol", "¿Qué necesitas?", new[] { "Ver la plantilla", "Guardar partida", "Nada, gracias" }, i =>
                {
                    if (i == 0) OpenLineup();
                    else if (i == 1) { RpgState.ReturnPos = pos; RpgState.Save(); Say("", "Partida guardada."); }
                }));
        }

        private void TalkRecruit(Actor a)
        {
            var pd = a.data;
            if (RpgState.IsRecruited(pd)) { Say(pd.displayName, "¡Vamos a por esa copa, capitán!"); return; }
            string intro = string.IsNullOrEmpty(pd.bio) ? "Hola, ¿tú eres el capitán de Aurora High?" : pd.bio;
            Say(pd.displayName, $"{intro}\n\n<size={UiKit.FS(0.8f)}>[{UiKit.PositionName(pd.position)} · {UiKit.ElementName(pd.element)} · {pd.rarity}]</size>", () =>
            {
                if (RpgState.CanRecruit(pd, out string why))
                    Choose(pd.displayName, "¿Quieres que me una a tu equipo?", new[] { "¡Bienvenido!", "Ahora no" }, i =>
                    {
                        if (i == 0 && RpgState.Recruit(pd))
                        {
                            Say(pd.displayName, "¡Cuenta conmigo! Ya estoy en la plantilla.");
                            Toast($"{pd.displayName} se une al equipo");
                            RemoveActor(a);
                        }
                    });
                else Say(pd.displayName, why);
            });
        }

        private void RemoveActor(Actor a)
        {
            if (a.sr != null) a.sr.enabled = false;
            actors.Remove(a);
        }

        private void EnterBuilding(Building b)
        {
            path.Clear(); autoDoor = null;
            if (b.kind == "home")
            {
                Choose("Aurora High", "El vestuario de Aurora High.", new[] { "Gestionar plantilla", "Salir" }, i => { if (i == 0) OpenLineup(); StepOutside(b); });
                return;
            }
            var rv = Story.Rivals[b.rivalIndex];
            bool defeated = RpgState.Defeated.Contains(rv.teamId);
            if (b.rivalIndex > RpgState.Step)
            {
                var prev = Story.Rivals[RpgState.Step];
                Say(rv.gym, $"La puerta está cerrada. Aún no estás preparado: primero derrota a {prev.gym}.", () => StepOutside(b));
                return;
            }
            string text = defeated ? $"{rv.gym}: ya los derrotaste. ¿Quieres una revancha (recompensa reducida)?" : rv.intro;
            var avg = RpgState.AverageStarterLevel();
            Choose(rv.gym, $"{text}\n\n<size={UiKit.FS(0.8f)}>Nivel rival: {rv.level}    Tu nivel medio: {avg}    Dificultad: {GameManager.Instance.Difficulty}</size>",
                new[] { defeated ? "¡Revancha!" : "¡A jugar!", "Ahora no" }, i =>
                {
                    if (i == 0) StartMatch(b, rv); else StepOutside(b);
                });
        }

        private void StepOutside(Building b)
        {
            pos = new Vector2(b.door.x + 0.5f, b.doorOnTop ? b.door.y + 1.6f : b.door.y - 1.6f);
            player.position = new Vector3(pos.x, pos.y, 0f);
        }

        private void StartMatch(Building b, Story.Rival rv)
        {
            var db = GameDatabase.Instance;
            var cfg = new MatchConfig
            {
                homeTeam = db.Team("aurora_high"),
                awayTeam = db.Team(rv.teamId),
                difficulty = GameManager.Instance.Difficulty,
                homeInstances = RpgState.Starters(),
                awayLevel = rv.level,
                opponentId = rv.teamId,
                rewardXp = rv.xp,
                rewardCoins = rv.coins,
                fromCampaign = true,
                isTournamentMatch = true,
                title = "Copa Riatu · " + rv.gym
            };
            Vector2 outside = new Vector2(b.door.x + 0.5f, b.doorOnTop ? b.door.y + 1.6f : b.door.y - 1.6f);
            RpgState.ReturnPos = outside;
            RpgState.Save();
            GameManager.Instance.StartMatch(cfg);
        }

        private void OpenLineup()
        {
            RpgState.ReturnPos = pos;
            RpgState.Save();
            GameManager.Instance.GoTo(GameState.TeamManagement);
        }

        // ============================================================ Movimiento y pathfinding
        private void Update()
        {
            if (player == null) return;

            if (dialogue.Update()) return;
            if (menuOpen) { if (InputHelper.EscapeDown) menuOpen = false; return; }
            if (InputHelper.EscapeDown) { menuOpen = true; return; }
            if (InputHelper.MenuDown) { OpenLineup(); return; }

            Vector2 axis = InputHelper.MoveAxis;
            if (axis.sqrMagnitude > 0.01f) { path.Clear(); autoTarget = null; autoDoor = null; TryMove(axis * speed * Time.deltaTime); }
            else FollowPath();

            if (InputHelper.LeftDown && !PointerOverUi()) OnClick();

            // Interacción con E / Espacio
            if (InputHelper.InteractDown)
            {
                var a = NearestActor(1.8f);
                if (a != null) InteractWith(a);
            }

            // Puertas
            int tx = Mathf.FloorToInt(pos.x), ty = Mathf.FloorToInt(pos.y);
            foreach (var b in buildings)
                if (tx == b.door.x && ty == b.door.y) { EnterBuilding(b); return; }
            if (autoTarget != null && Vector2.Distance(pos, autoTarget.pos) < 1.5f) { var t = autoTarget; autoTarget = null; InteractWith(t); }

            player.position = new Vector3(pos.x, pos.y, 0f);
            SortingUtil.Apply(playerSr, "Characters", -Mathf.RoundToInt(pos.y * 100f));
            foreach (var a in actors) if (a.sr != null && a.kind != "item") SortingUtil.Apply(a.sr, "Characters", -Mathf.RoundToInt(a.pos.y * 100f));
        }

        private void LateUpdate() { if (player != null) SnapCamera(); }

        private void SnapCamera()
        {
            if (cam == null || player == null) return;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            float cx = Mathf.Clamp(pos.x, halfW, Mathf.Max(halfW, MapW - halfW));
            float cy = Mathf.Clamp(pos.y, halfH, Mathf.Max(halfH, MapH - halfH));
            if (MapW < halfW * 2) cx = MapW * 0.5f;
            cx = Mathf.Round(cx * Tile) / Tile; cy = Mathf.Round(cy * Tile) / Tile;
            cam.transform.position = new Vector3(cx, cy, cam.transform.position.z);
        }

        private void TryMove(Vector2 delta)
        {
            var nx = new Vector2(pos.x + delta.x, pos.y);
            if (!Blocked(nx)) pos = nx;
            var ny = new Vector2(pos.x, pos.y + delta.y);
            if (!Blocked(ny)) pos = ny;
            if (delta.x != 0f) playerSr.flipX = delta.x < 0f;
        }

        private bool Blocked(Vector2 p)
        {
            const float r = 0.28f;
            return Solid(Mathf.FloorToInt(p.x - r), Mathf.FloorToInt(p.y - 0.1f)) || Solid(Mathf.FloorToInt(p.x + r), Mathf.FloorToInt(p.y - 0.1f))
                || Solid(Mathf.FloorToInt(p.x - r), Mathf.FloorToInt(p.y + 0.4f)) || Solid(Mathf.FloorToInt(p.x + r), Mathf.FloorToInt(p.y + 0.4f));
        }

        private void FollowPath()
        {
            if (path.Count == 0) return;
            Vector2 target = path[0];
            Vector2 to = target - pos;
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step) { pos = target; path.RemoveAt(0); }
            else { pos += to.normalized * step; playerSr.flipX = to.x < 0f; }
        }

        private void OnClick()
        {
            if (cam == null) return;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(InputHelper.MouseScreen.x, InputHelper.MouseScreen.y, Mathf.Abs(cam.transform.position.z)));
            Vector2 world = new Vector2(w.x, w.y);
            autoTarget = null; autoDoor = null;

            // ¿Clic sobre un actor?
            foreach (var a in actors)
                if (Vector2.Distance(a.pos + Vector2.up * 0.6f, world) < 1.0f) { autoTarget = a; BuildPath(a.pos); return; }
            BuildPath(world);
        }

        private void BuildPath(Vector2 goalWorld)
        {
            var start = new Vector2Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y));
            var goal = new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(goalWorld.x), 0, MapW - 1), Mathf.Clamp(Mathf.FloorToInt(goalWorld.y), 0, MapH - 1));
            path.Clear();
            var tiles = Bfs(start, goal);
            if (tiles == null) return;
            foreach (var t in tiles) path.Add(new Vector2(t.x + 0.5f, t.y + 0.5f));
            if (path.Count > 0 && !Solid(goal.x, goal.y) && autoTarget == null) path[path.Count - 1] = new Vector2(goalWorld.x, goalWorld.y);
        }

        private List<Vector2Int> Bfs(Vector2Int start, Vector2Int goal)
        {
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var q = new Queue<Vector2Int>();
            q.Enqueue(start); prev[start] = start;
            Vector2Int best = start; int bestD = Manhattan(start, goal);
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            int guard = 0;
            while (q.Count > 0 && guard++ < 4000)
            {
                var c = q.Dequeue();
                int d = Manhattan(c, goal);
                if (d < bestD) { bestD = d; best = c; }
                if (c == goal) { best = c; break; }
                foreach (var dir in dirs)
                {
                    var n = c + dir;
                    if (prev.ContainsKey(n) || Solid(n.x, n.y)) continue;
                    prev[n] = c; q.Enqueue(n);
                }
            }
            var list = new List<Vector2Int>();
            var cur = best;
            while (cur != start) { list.Add(cur); cur = prev[cur]; }
            list.Reverse();
            return list;
        }

        private static int Manhattan(Vector2Int a, Vector2Int b) { return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y); }

        private Actor NearestActor(float range)
        {
            Actor best = null; float bd = range;
            foreach (var a in actors) { float d = Vector2.Distance(a.pos, pos); if (d < bd) { bd = d; best = a; } }
            return best;
        }

        // ============================================================ UI
        private bool PointerOverUi()
        {
            var p = new Vector2(InputHelper.MouseScreen.x, Screen.height - InputHelper.MouseScreen.y);
            return menuOpen || new Rect(Screen.width - 210, 6, 204, 34).Contains(p);
        }

        private void OnGUI()
        {
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS();
            if (player == null) return;

            // Nombres de edificios y marcadores de NPC
            foreach (var b in buildings)
            {
                Vector3 s = cam.WorldToScreenPoint(new Vector3(b.rect.center.x, b.rect.yMax + 0.2f, 0f));
                if (s.z < 0 || s.x < -200 || s.x > W + 200) continue;
                bool locked = b.kind == "gym" && b.rivalIndex > RpgState.Step;
                bool done = b.kind == "gym" && RpgState.Defeated.Contains(b.teamId);
                string tag = b.label + (done ? "  (ganado)" : (locked ? "  (cerrado)" : ""));
                UiKit.Label(new Rect(s.x - 400, H - s.y - fs * 1.6f, 800, fs * 1.4f), tag, Mathf.RoundToInt(fs * 0.9f), locked ? new Color(1, 1, 1, 0.55f) : Color.white, TextAnchor.MiddleCenter, true);
            }
            foreach (var a in actors)
            {
                Vector3 s = cam.WorldToScreenPoint(new Vector3(a.pos.x, a.pos.y + 2.1f, 0f));
                if (s.x < -100 || s.x > W + 100) continue;
                string mark = a.kind == "item" ? "?" : (a.kind == "coach" ? "!" : (a.data != null && RpgState.IsRecruited(a.data) ? "" : "!"));
                if (mark != "") UiKit.Label(new Rect(s.x - 30, H - s.y - fs, 60, fs * 1.4f), mark, Mathf.RoundToInt(fs * 1.4f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            }
            var near = NearestActor(1.8f);
            if (near != null && !InDialogue)
                UiKit.Label(new Rect(0, H - fs * 5f, W, fs * 1.5f), $"[E] Hablar / recoger: {near.name}", fs, Color.white, TextAnchor.MiddleCenter, true);

            // HUD superior
            UiKit.Box(new Rect(8, 8, fs * 17f, fs * 3.4f), UiKit.Panel);
            UiKit.Label(new Rect(16, 10, fs * 16f, fs * 1.3f), $"Copa Riatu: {Mathf.Min(RpgState.Step, 5)}/5   ·   Monedas {RpgState.Coins}", Mathf.RoundToInt(fs * 0.9f), Color.white, TextAnchor.MiddleLeft, true);
            string obj = RpgState.Champion ? "¡Campeones! Sigue fichando y subiendo nivel." : "Objetivo: " + Story.Rivals[Mathf.Min(RpgState.Step, 4)].gym;
            UiKit.Label(new Rect(16, 10 + fs * 1.2f, fs * 16f, fs * 1.2f), obj, Mathf.RoundToInt(fs * 0.85f), UiKit.Accent);
            UiKit.Label(new Rect(16, 10 + fs * 2.2f, fs * 16f, fs * 1.0f), "WASD/clic mover · E hablar · M plantilla · Esc menú", Mathf.RoundToInt(fs * 0.65f), new Color(1, 1, 1, 0.7f));

            if (Time.unscaledTime < toastUntil)
            {
                var r = new Rect(W * 0.5f - fs * 10f, H * 0.12f, fs * 20f, fs * 1.8f);
                UiKit.Box(r, UiKit.Panel); UiKit.Outline(r, UiKit.Good, 2f);
                UiKit.Label(r, toast, fs, Color.white, TextAnchor.MiddleCenter, true);
            }

            dialogue.Draw(W, H, fs);
            if (menuOpen) DrawMenu(W, H, fs);
        }

        private void DrawMenu(float W, float H, int fs)
        {
            UiKit.Box(new Rect(0, 0, W, H), new Color(0, 0, 0.05f, 0.6f));
            var p = new Rect(W * 0.36f, H * 0.25f, W * 0.28f, H * 0.5f);
            UiKit.Box(p, UiKit.Panel); UiKit.Outline(p, UiKit.Accent, 3f);
            UiKit.Label(new Rect(p.x, p.y + 6, p.width, fs * 2f), "MENÚ", Mathf.RoundToInt(fs * 1.5f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            float bh = fs * 2.1f, y = p.y + fs * 2.8f;
            if (UiKit.Button(new Rect(p.x + 20, y, p.width - 40, bh), "Continuar", fs)) menuOpen = false; y += bh + 10;
            if (UiKit.Button(new Rect(p.x + 20, y, p.width - 40, bh), "Plantilla (M)", fs)) OpenLineup(); y += bh + 10;
            if (UiKit.Button(new Rect(p.x + 20, y, p.width - 40, bh), "Guardar partida", fs)) { RpgState.ReturnPos = pos; RpgState.Save(); Toast("Partida guardada"); menuOpen = false; } y += bh + 10;
            if (UiKit.Button(new Rect(p.x + 20, y, p.width - 40, bh), "Menú principal", fs, true, new Color(0.45f, 0.18f, 0.18f))) { RpgState.ReturnPos = pos; RpgState.Save(); GameManager.Instance.GoTo(GameState.MainMenu); }
        }
    }
}
