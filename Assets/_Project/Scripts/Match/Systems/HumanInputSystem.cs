using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Control táctil-ratón (pensado para pantalla táctil) del jugador humano. Puedes dar órdenes a VARIOS
    /// jugadores a la vez: cada ruta dibujada se queda en su jugador (flecha verde) hasta que la termina.
    ///
    /// No hay ningún jugador seleccionado: controlas a todo el equipo.
    ///  - Mantener pulsado sobre un compañero y ARRASTRAR = dibuja su ruta (línea verde); al soltar, la recorre.
    ///  - Un clic simple NO mueve a nadie.
    ///  - CLIC en un compañero con tu equipo con balón = PASE a ese jugador.
    ///  - CLIC en el campo con balón = PASE AÉREO a ese punto (los más cercanos irán a por él).
    ///  - CLIC DERECHO sobre un compañero: lo detiene.  W / S: mueven la cámara.
    ///  - ESPACIO / botón TIRAR: menú de tiro (dentro del área).  Z / X / C: robar, taponar, presionar
    ///    (los hace el compañero tuyo más cercano al balón).
    ///  - En un duelo, clic en un compañero = PREPARA un pase que se ejecuta al ganar el duelo.
    /// </summary>
    public class HumanInputSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => -20;

        private const float PickRadius = 1.4f;
        private const float SampleDistance = 0.7f;
        private const float ClickThreshold = 0.9f;

        private MatchManager match;
        private PossessionManager possession;
        private PassSystem pass;
        private ShotSystem shot;
        private DefenseSystem defense;
        private Camera cam;
        private TeamSide humanSide;
        private PlayerController selected, hover;
        private BallController ball;
        private bool pressing;
        private PlayerController pressPlayer;
        private Vector2 pressWorld;
        private readonly List<Vector2> drawn = new List<Vector2>();
        private PlayerController dragOwner;

        // Azul celeste brillante (#35CFFF) con ligera transparencia
        private static readonly Color PathColor = new Color(0.208f, 0.812f, 1f, 0.85f);
        private class PathVis { public LineRenderer line; public SpriteRenderer head; }
        private readonly Dictionary<PlayerController, PathVis> vis = new Dictionary<PlayerController, PathVis>();
        private readonly List<Vector2> tmp = new List<Vector2>();
        private PathVis dragVis, passVis;
        private readonly List<Vector2> passLine = new List<Vector2>(2);
        private string hint;
        private float hintUntil;

        /// <summary>Jugador "de turno" (no es una selección fija): el portador si el balón es tuyo, si no tu jugador más cercano al balón. Lo usan Z/X/C, las teclas 1-4 y la ficha.</summary>
        public PlayerController Selected => selected;

        private PlayerController CarrierIfMine
        {
            get
            {
                var h = possession != null ? possession.Holder : null;
                return h != null && h.Side == humanSide ? h : null;
            }
        }

        public void Initialize(MatchManager m)
        {
            match = m;
            cam = Camera.main;
            humanSide = m.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away;
            dragVis = NewVis("DragPath");
            passVis = NewVis("PreparedPass");
            passVis.line.startColor = passVis.line.endColor = new Color(0.4f, 0.9f, 1f, 0.95f);
            passVis.head.color = PathColor;
            passVis.line.widthMultiplier = 0.28f;
        }

        private PathVis NewVis(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var v = new PathVis();
            v.line = go.AddComponent<LineRenderer>();
            v.line.useWorldSpace = true;
            v.line.widthMultiplier = 0.2f;
            v.line.numCapVertices = 0;
            v.line.numCornerVertices = 2;
            v.line.material = new Material(Shader.Find("Sprites/Default"));
            v.line.startColor = v.line.endColor = PathColor;
            v.line.positionCount = 0;
            SortingUtil.Apply(v.line, "Effects", 10);
            var hg = new GameObject("Head");
            hg.transform.SetParent(go.transform, false);
            v.head = hg.AddComponent<SpriteRenderer>();
            v.head.sprite = PlaceholderArt.ArrowHead();
            v.head.transform.localScale = Vector3.one * 1.5f;
            SortingUtil.Apply(v.head, "Effects", 11);
            v.head.enabled = false;
            v.head.color = PathColor;
            return v;
        }

        private static void ShowPath(PathVis v, List<Vector2> pts)
        {
            if (pts == null || pts.Count < 2) { v.line.positionCount = 0; v.head.enabled = false; return; }
            v.line.positionCount = pts.Count - 0;
            for (int i = 0; i < pts.Count; i++) v.line.SetPosition(i, new Vector3(pts[i].x, pts[i].y, 0f));
            Vector2 a = pts[pts.Count - 2], b = pts[pts.Count - 1];
            Vector2 d = b - a;
            if (d.sqrMagnitude < 0.0001f) d = Vector2.up;
            v.head.enabled = true;
            v.head.transform.position = new Vector3(b.x, b.y, 0f);
            v.head.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        }

        public void Tick(float dt)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (possession == null) possession = match.GetSystem<PossessionManager>();
            if (pass == null) pass = match.GetSystem<PassSystem>();
            if (shot == null) shot = match.GetSystem<ShotSystem>();
            if (defense == null) defense = match.GetSystem<DefenseSystem>();

            UpdateActor();

            HandleInput(false);
        }

        private bool planning;

        /// <summary>Durante un duelo el tiempo está parado, pero puedes dibujar las rutas que seguirán tus jugadores al terminar.</summary>
        private void Update()
        {
            if (match == null || match.State != MatchState.Duel) { if (planning) { planning = false; pressing = false; ShowPath(dragVis, null); } return; }
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            planning = true;
            UpdateActor();
            HandleInput(true);
        }

        private void HandleInput(bool plan)
        {
            planning = plan;
            Vector2 world = ScreenToWorld(InputHelper.MouseScreen);

            if (!plan && InputHelper.ShootKeyDown) DoShoot();
            if (InputHelper.RightDown)
            {
                if (plan) DuelSystem.CancelPending();
                var target = PlayerRegistry.FindNearest(world, PickRadius, humanSide);
                if (target != null) target.Stop();
            }

            if (InputHelper.LeftDown) OnPress(world);
            else if (pressing && InputHelper.LeftHeld) OnHold(world);
            if (pressing && InputHelper.LeftUp) OnRelease(world);

            UpdatePathVisuals();
        }

        /// <summary>Jugador bajo el ratón (para la ficha de información). No hay jugador seleccionado: nadie se resalta.</summary>
        private void UpdateActor()
        {
            PlayerController h = null;
            if (cam != null && !OverButtons(InputHelper.MouseScreen))
                h = PlayerRegistry.FindNearest(ScreenToWorld(InputHelper.MouseScreen), PickRadius, humanSide);
            if (pressing && dragOwner != null) h = dragOwner;
            hover = h;
            selected = CarrierIfMine != null ? CarrierIfMine : hover;
        }

        // ------------------------------------------------------------ Acciones
        private void DoShoot()
        {
            var c = CarrierIfMine;
            if (c == null || shot == null || match.State != MatchState.Playing) return;
            if (!shot.InShootZone(c)) { Hint("Entra en el área para tirar"); return; }
            shot.OpenMenu(c);
        }

        private Rect[] ButtonRects()
        {
            float w = Screen.width * 0.13f, h = Screen.height * 0.065f, gap = h * 0.25f;
            float x = Screen.width - w - 12f;
            float y = Screen.height - (h + gap) * 3f - 12f;
            return new[] { new Rect(x, y, w, h), new Rect(x, y + h + gap, w, h), new Rect(x, y + (h + gap) * 2f, w, h) };
        }

        private bool OverButtons(Vector2 screen)
        {
            var p = new Vector2(screen.x, Screen.height - screen.y);
            foreach (var r in ButtonRects()) if (r.Contains(p)) return true;
            return MatchUI.IsOverUi(p) || DuelSystem.OverUi(p);
        }

        // ------------------------------------------------------------ Ratón / táctil
        private void OnPress(Vector2 world)
        {
            if (OverButtons(InputHelper.MouseScreen)) return;
            pressing = true;
            pressWorld = world;
            pressPlayer = PlayerRegistry.FindNearest(world, PickRadius, humanSide);
            dragOwner = pressPlayer;
            drawn.Clear();
            if (dragOwner != null) drawn.Add(dragOwner.Position);
        }

        private void OnHold(Vector2 world)
        {
            if (dragOwner == null || drawn.Count == 0) return;
            if (Vector2.Distance(world, drawn[drawn.Count - 1]) >= SampleDistance) drawn.Add(world);
        }

        private void OnRelease(Vector2 world)
        {
            pressing = false;
            ShowPath(dragVis, null);
            var carrier = CarrierIfMine;
            bool wasDrag = Vector2.Distance(pressWorld, world) >= ClickThreshold && dragOwner != null && drawn.Count >= 1;

            if (wasDrag)
            {
                drawn.Add(world);
                drawn.RemoveAt(0);
                dragOwner.OrderPath(drawn);
                dragOwner = null;
                return;
            }
            dragOwner = null;

            // ---- Clic (un clic nunca mueve a un jugador)
            if (planning)
            {
                DuelSystem.PrepareAt(world, pressPlayer);
                return;
            }
            // Clic directo en la canasta rival con balón = tiro (portador vs canasta)
            if (carrier != null && pressPlayer == null && shot != null && !shot.IsShotInFlight
                && Vector2.Distance(world, CourtGeometry.AttackHoop(humanSide)) <= 2.2f)
            {
                DoShoot();
                return;
            }
            if (pressPlayer != null)
            {
                if (carrier != null && pressPlayer != carrier)
                {
                    if (pass == null) Hint("Falta PassSystem");
                    else pass.TryPass(carrier, pressPlayer);
                }
                return;
            }

            if (carrier != null && pass != null)
            {
                // Pase al aire: el balón va a ese punto y los más cercanos intentan cogerlo.
                pass.TryPassToPoint(carrier, world);
            }
        }

        // ------------------------------------------------------------ Flechas verdes
        private void UpdatePathVisuals()
        {
            // ruta que se está dibujando
            if (pressing && dragOwner != null && drawn.Count > 0)
            {
                tmp.Clear(); tmp.AddRange(drawn);
                Vector2 cur = ScreenToWorld(InputHelper.MouseScreen);
                if (Vector2.Distance(cur, tmp[tmp.Count - 1]) > 0.1f) tmp.Add(cur);
                ShowPath(dragVis, Vector2.Distance(pressWorld, cur) >= ClickThreshold ? tmp : null);
            }

            // pase preparado durante un duelo: línea fina hasta la marca del suelo
            if (DuelSystem.Running && DuelSystem.Attacker != null && DuelSystem.PendingDestination(out var dest))
            {
                passLine.Clear(); passLine.Add(DuelSystem.Attacker.Position); passLine.Add(dest);
                ShowPath(passVis, passLine);
                passVis.head.enabled = false;      // la marca del suelo ya indica el destino
            }
            else ShowPath(passVis, null);

            // rutas ya ordenadas de tus jugadores
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || p.Side != humanSide) continue;
                vis.TryGetValue(p, out var v);
                bool show = p.HumanOrdered && p.IsMoving;
                if (!show)
                {
                    if (v != null) ShowPath(v, null);
                    continue;
                }
                if (v == null) { v = NewVis("Path_" + p.Data.displayName); vis[p] = v; }
                p.GetRemainingPath(tmp);
                ShowPath(v, tmp);
            }
        }

        private void Hint(string text) { hint = text; hintUntil = Time.time + 2f; }

        private Vector2 ScreenToWorld(Vector2 screen)
        {
            var w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(cam.transform.position.z)));
            return new Vector2(w.x, w.y);
        }

        // ------------------------------------------------------------ Botones
        private void DrawButtons()
        {
            var carrier = CarrierIfMine;
            if (carrier == null || (shot != null && shot.MenuOpen) || DuelSystem.Running) return;
            var r = ButtonRects();
            int fs = Mathf.Max(12, Screen.height / 55);
            bool playing = match != null && match.State == MatchState.Playing;
            bool inZone = shot != null && shot.InShootZone(carrier) && !shot.IsShotInFlight;
            if (UiKit.Button(r[2], "TIRAR [Espacio]", fs, playing && inZone, inZone ? new Color(0.75f, 0.2f, 0.18f) : (Color?)null)) DoShoot();
        }

        private void OnGUI()
        {
            int fs = Mathf.Max(14, Screen.height / 45);
            var style = new GUIStyle(GUI.skin.label) { fontSize = fs };
            float lh = fs * 1.5f;
            style.alignment = TextAnchor.MiddleRight;
            float rw = Screen.width - 16f;
            float y = Screen.height - (Screen.height * 0.065f * 1.25f * 3f) - 12f - lh * 4.2f;
            style.normal.textColor = style.hover.textColor = new Color(1f, 1f, 1f, 0.9f);
            if (pass != null && !string.IsNullOrEmpty(pass.LastResult))
                GUI.Label(new Rect(0f, y + lh, rw, lh), pass.LastResult, style);
            if (shot != null && !string.IsNullOrEmpty(shot.LastResult))
                GUI.Label(new Rect(0f, y + lh * 2f, rw, lh), shot.LastResult, style);
            if (defense != null && Time.time - defense.LastResultTime < 3f)
                GUI.Label(new Rect(0f, y + lh * 3f, rw, lh), defense.LastResult, style);
            style.alignment = TextAnchor.UpperLeft;

            DrawButtons();

            if (!string.IsNullOrEmpty(hint) && Time.time < hintUntil)
            {
                style.normal.textColor = style.hover.textColor = new Color(1f, 0.9f, 0.3f);
                GUI.Label(new Rect(10, Screen.height * 0.30f, Screen.width, lh), hint, style);
            }
        }
    }
}
