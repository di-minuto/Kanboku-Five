using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Data;
using HoopQuest.Match;

namespace HoopQuest.Core
{
    /// <summary>
    /// Escena jugable del PRÓLOGO: la casa de Ryu por la mañana (dormitorio, pasillo, escaleras, salón).
    /// Usa la arquitectura existente: RpgState (etapa + banderas + guardado), DialogueBox (diálogo compartido con el mapa),
    /// UiKit/InputHelper (UI y control) y el spritesheet de Ryu (PlayerSheetLibrary). Los textos viven en PrologueStory.
    /// Máquina de estados: PrologueStage. Las cinemáticas son corrutinas; el control libre se resuelve en Update().
    /// </summary>
    public class PrologueController : MonoBehaviour
    {
        private const float WalkSpeed = 4.6f, NpcSpeed = 3.4f;

        private HomeLayout home;
        private Camera cam;
        private readonly DialogueBox dialogue = new DialogueBox();

        // ---------------------------------------------------------------- Actores
        private class HomeActor
        {
            public string id;
            public SpriteRenderer sr, shadow;
            public PlayerSpriteSet set; public Sprite still;
            public Vector2 pos; public int floor; public bool visible = true, moving;
            public AnimDir dir = AnimDir.Down; public bool flip;
            private float t;

            public void Face(Vector2 v)
            {
                if (v.sqrMagnitude < 0.0001f) return;
                if (Mathf.Abs(v.x) >= Mathf.Abs(v.y)) { dir = AnimDir.Side; flip = v.x < 0f; }
                else { dir = v.y > 0f ? AnimDir.Up : AnimDir.Down; }
            }

            public void Tick(float dt, int currentFloor)
            {
                t += dt;
                bool show = visible && floor == currentFloor;
                sr.enabled = show; shadow.enabled = show;
                if (!show) return;
                sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                SortingUtil.Apply(sr, "Characters", -Mathf.RoundToInt(pos.y * 100f));
                if (set != null)
                {
                    var a = moving ? PlayerAction.Run : PlayerAction.Idle;
                    var clip = SheetLayout.Clips[(int)a];
                    int f = Mathf.FloorToInt(t * clip.fps) % clip.frames;
                    sr.sprite = set.Get(a, dir, f);
                    sr.flipX = dir == AnimDir.Side && flip;
                }
                else { sr.sprite = still; sr.flipX = flip; }
            }
        }

        private HomeActor ryu, mother, father;
        private readonly List<HomeActor> actors = new List<HomeActor>();

        // ---------------------------------------------------------------- Objetos interactivos
        private class Hot
        {
            public string id, name; public int floor; public Vector2 pos; public float radius;
            public SpriteRenderer icon; public HomeActor follow; public bool item;
        }
        private readonly List<Hot> hots = new List<Hot>();
        private readonly SpriteRenderer[] floorSprites = new SpriteRenderer[2];
        private SpriteRenderer sleeperSr;
        private bool sleeping;

        // ---------------------------------------------------------------- Estado de la escena
        private int floor;                       // 0 = planta alta, 1 = planta baja
        private PrologueStage stage;
        private bool cutscene, menuOpen, stairArmed = true;
        private float fade = 1f;                 // 0 = escena visible, 1 = negro
        private string toast; private float toastUntil;
        private int choice;

        // ============================================================ Inicio
        private void Start()
        {
            RpgState.EnsureLoaded();
            if (!RpgState.PrologueActive) RpgState.BeginPrologue();   // Play directo en esta escena = empezar el prólogo
            cam = Camera.main;
            if (cam != null) { cam.orthographic = true; cam.backgroundColor = new Color(0.05f, 0.06f, 0.10f); }

            home = new HomeLayout();
            BuildFloors();
            BuildActors();
            BuildHots();
            stage = PrologueStageInfo.ResumeFrom(RpgState.Prologue);
            StartCoroutine(Begin(stage));
        }

        private void BuildFloors()
        {
            for (int f = 0; f < 2; f++)
            {
                var go = new GameObject("HomeFloor" + f);
                go.transform.position = new Vector3(f == 0 ? 0f : HomeLayout.GroundX, 0f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = home.RenderFloor(f);
                SortingUtil.Apply(sr, "Court", -5000);
                floorSprites[f] = sr;
            }
            // Ryu durmiendo: cabeza sobre la almohada y bulto de manta (se dibuja encima de la cama)
            var sl = new GameObject("RyuSleeping");
            sl.transform.position = new Vector3(1f, 9f, 0f);
            sleeperSr = sl.AddComponent<SpriteRenderer>();
            sleeperSr.sprite = MakeSleeper();
            SortingUtil.Apply(sleeperSr, "Characters", -1190);
        }

        private static Sprite MakeSleeper()
        {
            const int W = 48, H = 64;
            var px = new Color32[W * H];
            Color32 skin = new Color32(247, 206, 160, 255), hair = new Color32(54, 36, 40, 255), hair2 = new Color32(82, 56, 58, 255);
            Color32 b1 = new Color32(66, 114, 190, 255), b2 = new Color32(92, 140, 218, 255), b3 = new Color32(48, 88, 156, 255);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // bulto de manta (óvalo grande)
                    float bx = (x - 24f) / 20f, by = (y - 28f) / 22f;
                    if (bx * bx + by * by < 1f) px[y * W + x] = by > 0.55f ? b2 : (bx < -0.6f ? b3 : b1);
                    // cabeza
                    float hx = x - 24f, hy = y - 49f;
                    if (hx * hx + hy * hy < 49f) px[y * W + x] = hy > 1f ? (((x + y) & 3) == 0 ? hair2 : hair) : skin;
                    // ojos cerrados
                    if (y == 47 && (x == 21 || x == 22 || x == 26 || x == 27)) px[y * W + x] = new Color32(40, 28, 34, 255);
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), Vector2.zero, HomeLayout.Tile);
        }

        private HomeActor MakeActor(string id, PlayerData data, Color jersey, Color shorts)
        {
            var a = new HomeActor { id = id };
            var go = new GameObject("Actor_" + id);
            a.sr = go.AddComponent<SpriteRenderer>();
            a.set = PlayerSheetLibrary.Get(data, jersey, shorts);
            if (a.set == null) a.still = PlaceholderArt.Player(data, jersey, shorts);
            var sh = new GameObject("Shadow"); sh.transform.SetParent(go.transform, false);
            a.shadow = sh.AddComponent<SpriteRenderer>(); a.shadow.sprite = PlaceholderArt.Shadow();
            SortingUtil.Apply(a.shadow, "Shadows", 0);
            actors.Add(a);
            return a;
        }

        private static PlayerData MakeNpcData(string id, string name, int heightCm)
        {
            var pd = ScriptableObject.CreateInstance<PlayerData>();
            pd.id = id; pd.displayName = name; pd.heightCm = heightCm;
            return pd;
        }

        private void BuildActors()
        {
            var db = GameDatabase.Instance;
            var aurora = db != null ? db.Team("aurora_high") : null;
            Color rj = aurora != null ? aurora.primaryColor : new Color(0.2f, 0.4f, 0.9f), rs = aurora != null ? aurora.secondaryColor : Color.white;
            // Ryu usa una hoja derivada solo para el prólogo (prologue_ryu: ciclo de andar con piernas y cabeza estable);
            // la hoja original ryu_rubio.png de los partidos NO se toca.
            ryu = MakeActor("ryu", MakeNpcData("prologue_ryu", "Ryu", 175), rj, rs);
            // Padres: sprites PROVISIONALES (hojas genéricas teñidas). Se sustituirán por su arte propio.
            mother = MakeActor("mother", MakeNpcData("prologue_mother", PrologueStory.MotherName, 166), new Color(0.80f, 0.35f, 0.50f), new Color(0.25f, 0.30f, 0.45f));
            father = MakeActor("father", MakeNpcData("prologue_father", PrologueStory.FatherName, 176), new Color(0.40f, 0.45f, 0.55f), new Color(0.22f, 0.22f, 0.28f));
            ryu.visible = false; mother.visible = false; father.visible = false;
        }

        // ---------------------------------------------------------------- Objetos
        private static Sprite MakeIcon(string[] rows, Dictionary<char, Color32> pal)
        {
            int h = rows.Length, w = rows[0].Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = rows[h - 1 - y][x];
                    px[y * w + x] = pal.ContainsKey(c) ? pal[c] : new Color32(0, 0, 0, 0);
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), HomeLayout.Tile);
        }

        private static Sprite BagSprite()
        {
            var pal = new Dictionary<char, Color32>
            {
                { 'o', new Color32(40, 18, 22, 255) }, { 'r', new Color32(206, 62, 58, 255) },
                { 'd', new Color32(150, 36, 40, 255) }, { 'y', new Color32(242, 200, 60, 255) }
            };
            return MakeIcon(new[]
            {
                "...oooooo...", "..orrrrrro..", ".orrrrrrrro.", ".orrrrrrrro.", ".orddddddro.", ".orddyyddro.",
                ".orddddddro.", ".orrrrrrrro.", ".orrrrrrrro.", ".oddddddddo.", "..oooooooo.."
            }, pal);
        }

        private static Sprite ShoesSprite()
        {
            var pal = new Dictionary<char, Color32>
            {
                { 'o', new Color32(30, 30, 50, 255) }, { 'w', new Color32(245, 245, 250, 255) }, { 'b', new Color32(60, 100, 200, 255) }
            };
            return MakeIcon(new[]
            {
                "..oooooo......", ".owwwwwwoooo..", ".owbbwwwwwwwo.", ".owwwwwwwwwwo.", ".oooooooooooo."
            }, pal);
        }

        private void AddHot(string id, string name, int floorIdx, Vector2 pos, float radius, SpriteRenderer icon = null, bool item = false, HomeActor follow = null)
        {
            hots.Add(new Hot { id = id, name = name, floor = floorIdx, pos = pos, radius = radius, icon = icon, item = item, follow = follow });
        }

        private SpriteRenderer MakeItemIcon(string id, Sprite sprite, Vector2 pos)
        {
            var go = new GameObject("Item_" + id);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            SortingUtil.Apply(sr, "Characters", -Mathf.RoundToInt(pos.y * 100f) + 5);
            return sr;
        }

        private void BuildHots()
        {
            // Planta alta (dormitorio)
            AddHot("bed", PrologueStory.Bed.name, 0, new Vector2(3.0f, 9.4f), 2.7f);
            AddHot("desk", PrologueStory.Desk.name, 0, new Vector2(8.5f, 10.4f), 1.7f);
            AddHot("window", PrologueStory.Window.name, 0, new Vector2(12.0f, 11.2f), 1.9f);
            AddHot("photo", PrologueStory.Photo.name, 0, new Vector2(5.5f, 11.2f), 1.7f);
            if (!RpgState.Flags.Contains(PrologueStory.FlagBall))
            {
                var p = new Vector2(6.5f, 5.0f);
                AddHot("ball", PrologueStory.Ball.name, 0, p, 1.4f, MakeItemIcon("ball", PlaceholderArt.Ball(), p), true);
            }
            if (!RpgState.Flags.Contains(PrologueStory.FlagBag))
            {
                var p = new Vector2(11.4f, 10.2f);
                AddHot("bag", PrologueStory.Bag.name, 0, p, 1.5f, MakeItemIcon("bag", BagSprite(), p), true);
            }
            if (!RpgState.Flags.Contains(PrologueStory.FlagShoes))
            {
                var p = new Vector2(2.4f, 8.5f);
                AddHot("shoes", PrologueStory.Shoes.name, 0, p, 1.5f, MakeItemIcon("shoes", ShoesSprite(), p), true);
            }
            // Planta baja
            AddHot("door", "Puerta de la calle", 1, HomeLayout.G(4.0f, 1.0f), 1.9f);
            AddHot("mother", PrologueStory.Mother, 1, Vector2.zero, 1.9f, null, false, mother);
        }

        private static PrologueStory.Thing ThingFor(string id)
        {
            switch (id)
            {
                case "bed": return PrologueStory.Bed;
                case "desk": return PrologueStory.Desk;
                case "window": return PrologueStory.Window;
                case "photo": return PrologueStory.Photo;
                case "ball": return PrologueStory.Ball;
                case "bag": return PrologueStory.Bag;
                case "shoes": return PrologueStory.Shoes;
            }
            return null;
        }

        private static string ItemFlag(string id)
        {
            switch (id)
            {
                case "ball": return PrologueStory.FlagBall;
                case "bag": return PrologueStory.FlagBag;
                case "shoes": return PrologueStory.FlagShoes;
            }
            return null;
        }

        private static bool AllItemsCollected()
        {
            return RpgState.Flags.Contains(PrologueStory.FlagBall) && RpgState.Flags.Contains(PrologueStory.FlagBag) && RpgState.Flags.Contains(PrologueStory.FlagShoes);
        }

        // ============================================================ Etapas
        private void SetStage(PrologueStage s)
        {
            stage = s;
            RpgState.SetPrologue(s);
        }

        private void SetBedOccupied(bool occupied) { sleeping = occupied; }

        private void PlaceParents(bool fatherHome)
        {
            mother.floor = 1; mother.pos = HomeLayout.G(11.5f, 9.6f); mother.visible = true; mother.moving = false; mother.Face(Vector2.down);
            father.floor = 1; father.pos = HomeLayout.G(13.6f, 9.6f); father.visible = fatherHome; father.moving = false; father.Face(Vector2.down);
        }

        private void PlaceRyu(int f, Vector2 pos, Vector2 facing)
        {
            floor = f; ryu.floor = f; ryu.pos = pos; ryu.visible = true; ryu.moving = false; ryu.Face(facing);
        }

        private IEnumerator Begin(PrologueStage s)
        {
            switch (s)
            {
                case PrologueStage.PlayerControlBedroom:
                    SetBedOccupied(false); PlaceParents(true);
                    PlaceRyu(0, new Vector2(5.4f, 9.2f), Vector2.down);
                    SetStage(PrologueStage.PlayerControlBedroom);
                    break;
                case PrologueStage.GoDownstairs:
                    SetBedOccupied(false); PlaceParents(true);
                    PlaceRyu(1, HomeLayout.G(2.5f, 7.6f), Vector2.down);   // cae dentro de la zona de las voces
                    SetStage(PrologueStage.GoDownstairs);
                    break;
                case PrologueStage.TalkWithMother:
                    SetBedOccupied(false); PlaceParents(false);
                    PlaceRyu(1, HomeLayout.G(9.6f, 8.4f), Vector2.up);
                    yield return Fade(0f, 0.5f);
                    yield return Cut_TalkWithMother();
                    yield break;
                case PrologueStage.CollectThings:
                    SetBedOccupied(false); PlaceParents(false);
                    if (AllItemsCollected())   // partida guardada con todo recogido: pasa directo a la puerta
                    {
                        PlaceRyu(1, HomeLayout.G(4.0f, 3.0f), Vector2.down);
                        SetStage(PrologueStage.ReadyToLeaveHouse);
                        break;
                    }
                    PlaceRyu(0, new Vector2(21.2f, 2.6f), Vector2.left);
                    SetStage(PrologueStage.CollectThings);
                    break;
                case PrologueStage.ReadyToLeaveHouse:
                    SetBedOccupied(false); PlaceParents(false);
                    PlaceRyu(1, HomeLayout.G(4.0f, 3.0f), Vector2.down);
                    SetStage(PrologueStage.ReadyToLeaveHouse);
                    break;
                default:
                    yield return Cut_Wake();
                    yield break;
            }
            yield return Fade(0f, 0.5f);
        }

        // ============================================================ Cinemáticas
        private IEnumerator Cut_Wake()
        {
            cutscene = true; fade = 1f; floor = 0;
            SetBedOccupied(true); PlaceParents(true);
            ryu.visible = false;
            mother.floor = 0; mother.visible = false;
            SetStage(PrologueStage.RyuSleeping);
            yield return new WaitForSeconds(1.0f);
            yield return Fade(0f, 1.2f);
            yield return new WaitForSeconds(0.9f);

            SetStage(PrologueStage.MotherWakesRyu);
            mother.floor = 0; mother.pos = new Vector2(13.6f, 5.6f); mother.visible = true;
            yield return Walk(mother, new Vector2(6.0f, 5.6f), new Vector2(5.9f, 10.2f));
            mother.Face(Vector2.left);
            yield return SayLines(PrologueStory.WakeUp);

            // Ryu se incorpora y su madre baja a la cocina (en segundo plano)
            SetBedOccupied(false);
            PlaceRyu(0, new Vector2(5.4f, 9.0f), Vector2.down);
            StartCoroutine(MotherGoesDown());
            yield return SayLines(PrologueStory.AfterWakeUp);

            cutscene = false;
            SetStage(PrologueStage.PlayerControlBedroom);
        }

        private IEnumerator MotherGoesDown()
        {
            yield return Walk(mother, new Vector2(6.0f, 5.6f), new Vector2(13.6f, 5.6f), new Vector2(18.5f, 5.6f), new Vector2(21.5f, 2.8f), new Vector2(23.2f, 2.2f));
            mother.visible = false;
            mother.floor = 1; mother.pos = HomeLayout.G(11.5f, 9.6f); mother.Face(Vector2.down); mother.visible = true;
        }

        private IEnumerator Cut_LivingRoom()
        {
            cutscene = true;
            SetStage(PrologueStage.OverhearParents);
            ryu.moving = false; ryu.Face(Vector2.right);
            yield return new WaitForSeconds(0.5f);
            yield return SayLines(PrologueStory.Overheard);

            // Ryu entra en el salón y la conversación se corta
            yield return Walk(ryu, HomeLayout.G(5.5f, 8.0f), HomeLayout.G(6.4f, 6.6f), HomeLayout.G(9.4f, 6.6f));
            SetStage(PrologueStage.EnterLivingRoom);
            mother.Face(Vector2.left + Vector2.down); father.Face(Vector2.left + Vector2.down);
            ryu.Face(Vector2.right);
            yield return new WaitForSeconds(0.7f);
            yield return SayLines(PrologueStory.EnterLiving);
            yield return Ask(PrologueStory.Ryu, "¿Qué dices?", PrologueStory.EnterChoices);
            if (choice == 0)
            {
                RpgState.Flags.Add(PrologueStory.FlagAskedParents);
                yield return SayLines(PrologueStory.EnterAnswerAsk);
            }
            else yield return SayLines(PrologueStory.EnterAnswerJoke);

            // Papá se va a trabajar
            SetStage(PrologueStage.FatherLeaves);
            father.Face(Vector2.down);
            yield return SayLines(PrologueStory.FatherGoes);
            yield return Ask(PrologueStory.Ryu, "(Tu padre ya se va.) ¿Cómo te despides?", PrologueStory.FarewellChoices);
            if (choice == 1)
            {
                RpgState.Flags.Add(PrologueStory.FlagHuggedDad);
                yield return SayLines(PrologueStory.FarewellHug);
            }
            else yield return SayLines(PrologueStory.FarewellHighFive);
            yield return SayLines(PrologueStory.FatherBye);

            yield return Walk(father, HomeLayout.G(9.5f, 9.6f), HomeLayout.G(9.5f, 6.6f), HomeLayout.G(4.5f, 6.6f), HomeLayout.G(4.0f, 1.6f), HomeLayout.G(3.9f, 0.6f));
            father.visible = false;
            yield return new WaitForSeconds(0.9f);

            yield return Cut_TalkWithMother();
        }

        private IEnumerator Cut_TalkWithMother()
        {
            cutscene = true;
            SetStage(PrologueStage.TalkWithMother);
            father.visible = false;
            yield return Walk(ryu, HomeLayout.G(9.6f, 8.4f));
            ryu.Face(Vector2.up); mother.Face(Vector2.down);
            yield return SayLines(PrologueStory.MotherTalk);
            cutscene = false;
            SetStage(PrologueStage.CollectThings);
            Toast("Objetivo: " + PrologueStageInfo.Objective(PrologueStage.CollectThings));
        }

        private IEnumerator Cut_Leave()
        {
            cutscene = true;
            ryu.moving = false;
            yield return SayLines(PrologueStory.DoorReady);
            yield return Ask(PrologueStory.EndTitle, PrologueStory.EndText, PrologueStory.EndChoices);
            if (choice == 1)
            {
                RpgState.Save();
                GameManager.Instance.GoTo(GameState.MainMenu);
                yield break;
            }
            if (choice == 2)
            {
                // Atajo de pruebas: sale del prólogo y entra en el mapa de Riatu que ya existe.
                RpgState.SetPrologue(PrologueStage.None);
                GameManager.Instance.GoTo(GameState.Overworld);
                yield break;
            }
            cutscene = false;
        }

        private IEnumerator UseStairs()
        {
            cutscene = true; stairArmed = false; ryu.moving = false;
            yield return Fade(1f, 0.18f);
            if (floor == 0) PlaceRyu(1, HomeLayout.G(2.5f, 7.6f), Vector2.down);
            else PlaceRyu(0, new Vector2(21.2f, 2.6f), Vector2.left);
            if (floor == 1 && stage == PrologueStage.PlayerControlBedroom) SetStage(PrologueStage.GoDownstairs);
            yield return Fade(0f, 0.18f);
            cutscene = false;
        }

        // ---------------------------------------------------------------- Utilidades de corrutina
        private IEnumerator Say(string who, string text)
        {
            bool done = false;
            dialogue.Say(who, text, () => done = true);
            while (!done) yield return null;
        }

        private IEnumerator SayLines(string[][] lines)
        {
            foreach (var l in lines) yield return Say(l[0], l[1]);
        }

        private IEnumerator Ask(string who, string text, string[] options)
        {
            choice = -1;
            dialogue.Choose(who, text, options, i => choice = i);
            while (choice < 0) yield return null;
        }

        private IEnumerator Fade(float to, float duration)
        {
            float from = fade, t = 0f;
            while (t < duration) { t += Time.deltaTime; fade = Mathf.Lerp(from, to, t / duration); yield return null; }
            fade = to;
        }

        private IEnumerator Walk(HomeActor a, params Vector2[] points)
        {
            float speed = a == ryu ? WalkSpeed : NpcSpeed;
            foreach (var p in points)
            {
                while (Vector2.Distance(a.pos, p) > 0.02f)
                {
                    Vector2 to = p - a.pos;
                    float step = speed * Time.deltaTime;
                    a.Face(to); a.moving = true;
                    a.pos = to.magnitude <= step ? p : a.pos + to.normalized * step;
                    yield return null;
                }
            }
            a.moving = false;
        }

        private void Toast(string t) { toast = t; toastUntil = Time.unscaledTime + 3f; }

        // ============================================================ Bucle principal
        private void Update()
        {
            if (ryu == null) return;
            float dt = Time.deltaTime;
            foreach (var a in actors) a.Tick(dt, floor);
            for (int f = 0; f < 2; f++) if (floorSprites[f] != null) floorSprites[f].enabled = floor == f;
            if (sleeperSr != null) sleeperSr.enabled = sleeping && floor == 0;
            foreach (var h in hots) if (h.icon != null) h.icon.enabled = h.floor == floor;

            if (dialogue.Update()) { ryu.moving = false; return; }
            if (cutscene) return;
            if (menuOpen) { if (InputHelper.EscapeDown) menuOpen = false; return; }
            if (InputHelper.EscapeDown) { menuOpen = true; ryu.moving = false; return; }

            // ---- movimiento libre
            Vector2 axis = InputHelper.MoveAxis;
            if (axis.sqrMagnitude > 0.01f)
            {
                TryMove(axis * WalkSpeed * dt);
                ryu.Face(axis); ryu.moving = true;
            }
            else ryu.moving = false;

            // ---- transiciones por zona
            if (stage == PrologueStage.PlayerControlBedroom && floor == 0 && ryu.pos.x > HomeLayout.BedroomExitX)
                SetStage(PrologueStage.GoDownstairs);

            bool onStairs = floor == 0 ? HomeLayout.StairsDown.Contains(ryu.pos) : HomeLayout.StairsUp.Contains(ryu.pos);
            if (!onStairs) stairArmed = true;
            else if (stairArmed) { StartCoroutine(UseStairs()); return; }

            if (stage == PrologueStage.GoDownstairs && floor == 1 && HomeLayout.OverhearZone.Contains(ryu.pos))
            {
                StartCoroutine(Cut_LivingRoom());
                return;
            }

            // ---- interacción
            if (InputHelper.InteractDown)
            {
                var h = NearestHot();
                if (h != null) Interact(h);
            }
        }

        private void TryMove(Vector2 delta)
        {
            var nx = new Vector2(ryu.pos.x + delta.x, ryu.pos.y);
            if (!Blocked(nx)) ryu.pos = nx;
            var ny = new Vector2(ryu.pos.x, ryu.pos.y + delta.y);
            if (!Blocked(ny)) ryu.pos = ny;
        }

        private bool Blocked(Vector2 p)
        {
            const float r = 0.28f;
            return home.Solid(Mathf.FloorToInt(p.x - r), Mathf.FloorToInt(p.y - 0.1f)) || home.Solid(Mathf.FloorToInt(p.x + r), Mathf.FloorToInt(p.y - 0.1f))
                || home.Solid(Mathf.FloorToInt(p.x - r), Mathf.FloorToInt(p.y + 0.4f)) || home.Solid(Mathf.FloorToInt(p.x + r), Mathf.FloorToInt(p.y + 0.4f));
        }

        // ---------------------------------------------------------------- Interacción
        private bool HotAvailable(Hot h)
        {
            if (h.floor != floor) return false;
            if (h.id == "mother") return mother.visible && (stage == PrologueStage.CollectThings || stage == PrologueStage.ReadyToLeaveHouse);
            return true;
        }

        private Vector2 HotPos(Hot h) { return h.follow != null ? h.follow.pos : h.pos; }

        private Hot NearestHot()
        {
            Hot best = null; float bd = float.MaxValue;
            foreach (var h in hots)
            {
                if (!HotAvailable(h)) continue;
                float d = Vector2.Distance(HotPos(h), ryu.pos);
                if (d <= h.radius && d < bd) { bd = d; best = h; }
            }
            return best;
        }

        private void Interact(Hot h)
        {
            ryu.Face(HotPos(h) - ryu.pos);
            switch (h.id)
            {
                case "door":
                    if (stage == PrologueStage.ReadyToLeaveHouse) StartCoroutine(Cut_Leave());
                    else dialogue.Say(PrologueStory.Ryu, PrologueStory.DoorTooSoon);
                    return;
                case "mother":
                    mother.Face(ryu.pos - mother.pos);
                    dialogue.Say(PrologueStory.Mother, stage == PrologueStage.CollectThings ? PrologueStory.MotherCollectHint : PrologueStory.MotherReadyHint);
                    return;
            }
            var thing = ThingFor(h.id);
            if (thing == null) return;
            if (h.item && stage == PrologueStage.CollectThings) { Collect(h, thing); return; }
            RpgState.Flags.Add(PrologueStory.FlagSeenPrefix + h.id);
            dialogue.Say(PrologueStory.Ryu, thing.line);
        }

        private void Collect(Hot h, PrologueStory.Thing thing)
        {
            string flag = ItemFlag(h.id);
            RpgState.Flags.Add(flag);
            if (h.icon != null) h.icon.gameObject.SetActive(false);
            hots.Remove(h);
            RpgState.Save();
            dialogue.Say(PrologueStory.Ryu, thing.lineLater ?? thing.line, () =>
            {
                if (!AllItemsCollected()) return;
                dialogue.Say(PrologueStory.Ryu, PrologueStory.AllCollected, () => SetStage(PrologueStage.ReadyToLeaveHouse));
            });
        }

        // ============================================================ Cámara
        private void LateUpdate()
        {
            if (cam == null || ryu == null) return;
            // Escala entera de píxeles: cada píxel del arte ocupa un número entero de píxeles de pantalla
            int k = Mathf.Max(1, Mathf.RoundToInt(Screen.height / (HomeLayout.FloorH * (float)HomeLayout.Tile)));
            cam.orthographicSize = Screen.height / (2f * HomeLayout.Tile * k);
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            float ox = floor == 0 ? 0f : HomeLayout.GroundX;
            float cx = ryu.pos.x, cy = ryu.pos.y;
            cx = HomeLayout.FloorW > halfW * 2f ? Mathf.Clamp(cx, ox + halfW, ox + HomeLayout.FloorW - halfW) : ox + HomeLayout.FloorW * 0.5f;
            cy = HomeLayout.FloorH > halfH * 2f ? Mathf.Clamp(cy, halfH, HomeLayout.FloorH - halfH) : HomeLayout.FloorH * 0.5f;
            cx = Mathf.Round(cx * HomeLayout.Tile) / HomeLayout.Tile; cy = Mathf.Round(cy * HomeLayout.Tile) / HomeLayout.Tile;
            cam.transform.position = new Vector3(cx, cy, cam.transform.position.z);
        }

        // ============================================================ UI
        private void OnGUI()
        {
            if (ryu == null) return;
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS();

            // Zzz sobre la cama mientras Ryu duerme
            if (sleeping && floor == 0 && cam != null)
            {
                Vector3 s = cam.WorldToScreenPoint(new Vector3(2.5f, 13.2f, 0f));
                string z = new string('z', 1 + (int)(Time.time * 1.5f) % 3);
                UiKit.Label(new Rect(s.x - 60, H - s.y - fs, 120, fs * 1.6f), z.ToUpper(), Mathf.RoundToInt(fs * 1.4f), new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter, true);
            }

            bool free = !cutscene && !dialogue.Active && !menuOpen;

            // Marca "?" sobre lo que falta por coger
            if (cam != null && stage == PrologueStage.CollectThings && floor == 0)
                foreach (var h in hots)
                    if (h.item && h.floor == floor)
                    {
                        Vector3 s = cam.WorldToScreenPoint(new Vector3(h.pos.x, h.pos.y + 1.1f, 0f));
                        UiKit.Label(new Rect(s.x - 30, H - s.y - fs, 60, fs * 1.4f), "?", Mathf.RoundToInt(fs * 1.4f), UiKit.Accent, TextAnchor.MiddleCenter, true);
                    }

            // HUD: objetivo (se oculta en las escenas dirigidas)
            string obj = PrologueStageInfo.Objective(stage);
            if (!cutscene && obj != "")
            {
                UiKit.Box(new Rect(8, 8, fs * 17f, fs * 3.4f), UiKit.Panel);
                UiKit.Label(new Rect(16, 10, fs * 16f, fs * 1.3f), "Prólogo · Una mañana en casa", Mathf.RoundToInt(fs * 0.8f), new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, true);
                UiKit.Label(new Rect(16, 10 + fs * 1.2f, fs * 16f, fs * 1.2f), "Objetivo: " + obj, Mathf.RoundToInt(fs * 0.95f), UiKit.Accent, TextAnchor.MiddleLeft, true);
                UiKit.Label(new Rect(16, 10 + fs * 2.3f, fs * 16f, fs * 1.0f), "WASD mover · E interactuar · Esc menú", Mathf.RoundToInt(fs * 0.65f), new Color(1, 1, 1, 0.7f));
            }

            if (free)
            {
                var near = NearestHot();
                if (near != null) UiKit.Label(new Rect(0, H - fs * 5f, W, fs * 1.5f), $"[E] {near.name}", fs, Color.white, TextAnchor.MiddleCenter, true);
            }

            if (Time.unscaledTime < toastUntil)
            {
                var r = new Rect(W * 0.5f - fs * 10f, H * 0.12f, fs * 20f, fs * 1.8f);
                UiKit.Box(r, UiKit.Panel); UiKit.Outline(r, UiKit.Good, 2f);
                UiKit.Label(r, toast, fs, Color.white, TextAnchor.MiddleCenter, true);
            }

            dialogue.Draw(W, H, fs);
            if (menuOpen) DrawMenu(W, H, fs);
            if (fade > 0.001f) UiKit.Box(new Rect(0, 0, W, H), new Color(0, 0, 0, Mathf.Clamp01(fade)));
        }

        private void DrawMenu(float W, float H, int fs)
        {
            UiKit.Box(new Rect(0, 0, W, H), new Color(0, 0, 0.05f, 0.6f));
            var p = new Rect(W * 0.36f, H * 0.3f, W * 0.28f, H * 0.36f);
            UiKit.Box(p, UiKit.Panel); UiKit.Outline(p, UiKit.Accent, 3f);
            UiKit.Label(new Rect(p.x, p.y + 6, p.width, fs * 2f), "PAUSA", Mathf.RoundToInt(fs * 1.5f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            float bh = fs * 2.1f, y = p.y + fs * 2.8f;
            if (UiKit.Button(new Rect(p.x + 20, y, p.width - 40, bh), "Continuar", fs)) menuOpen = false; y += bh + 10;
            if (UiKit.Button(new Rect(p.x + 20, y, p.width - 40, bh), "Menú principal", fs, true, new Color(0.45f, 0.18f, 0.18f)))
            {
                RpgState.Save();
                GameManager.Instance.GoTo(GameState.MainMenu);
            }
        }
    }
}
