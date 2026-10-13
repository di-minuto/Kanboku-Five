using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    public enum ShotStyle { Lob, Scoop }

    /// <summary>
    /// Tiros y canastas.
    ///  - Solo se puede tirar DENTRO DEL ÁREA (InShootZone). Al pulsar TIRAR el partido se detiene y eliges:
    ///      · Tiro bombeado (nombre provisional)  · Vaselina (nombre provisional, solo cerca)  · Supertécnica de tiro.
    ///  - Probabilidad = base según distancia y estilo + habilidad - presión + RACHA (pity): cada fallo del equipo
    ///    suma un bonus al siguiente tiro hasta que un tiro entra; entonces la racha se reinicia.
    ///  - Los defensores que estén en la trayectoria pueden taponar (tirada); si tienen técnica de bloqueo,
    ///    el jugador humano puede activarla cuando el rival tira.
    /// </summary>
    public class ShotSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 14;

        public const float RimHeight = 3.2f;
        public const float ShootZone = 10.5f;        // radio del "área" desde el aro
        public const float ScoopMaxDist = 6.5f;      // la vaselina solo funciona cerca
        // Nombres PROVISIONALES de los estilos de tiro (cámbialos aquí cuando decidas el nombre definitivo).
        public const string LobName = "Tiro bombeado";
        public const string ScoopName = "Vaselina";

        [Header("(sin uso desde el menú de tiro; la IA aún lee estos valores)")]
        public float chargeTime = 1.0f;
        public float perfectMin = 0.72f;
        public float perfectMax = 0.92f;

        [Header("Racha de fallos")]
        public float pityPerMiss = 0.07f;
        public float pityMax = 0.42f;

        private enum Phase { Idle, Flying, Falling, Wait }

        private MatchManager match;
        private BallController ball;
        private PossessionManager possession;

        private Phase phase;
        private PlayerController shooter;
        private ShotType shotType;
        private ShotStyle style;
        private Vector2 start, hoop;
        private float startH, duration, elapsed, peak;
        private bool willScore;
        private float waitUntil;
        private TeamSide scoringSide;
        private string techniqueName;
        private ReboundSystem rebound;
        private MatchFlowSystem flow;
        private DefenseSystem defense;
        private TeamSide humanSide;
        private readonly int[] missStreak = new int[2];

        // menú
        private bool menuOpen, promptOpen;
        private PlayerController menuShooter;
        private PlayerController promptDefender; private int promptTechIndex;
        private float promptDeadline;

        public bool IsShotInFlight => phase != Phase.Idle;
        public bool MenuOpen => menuOpen || promptOpen;
        /// <summary>El balón sube hacia el aro y todavía se puede tapar (primer tramo del vuelo).</summary>
        public bool CanBeBlocked => phase == Phase.Flying && elapsed / Mathf.Max(0.01f, duration) < BlockWindow;
        private float BlockWindow => shotType == ShotType.Dunk ? 0.5f : (style == ShotStyle.Lob ? 0.32f : 0.55f);
        /// <summary>Un tiro bombeado (arco alto) es más difícil de tapar que una vaselina.</summary>
        public float BlockChanceMultiplier => shotType == ShotType.Dunk ? 0.8f : (style == ShotStyle.Lob ? 0.55f : 1f);
        public ShotType CurrentType => shotType;
        /// <summary>Trayectoria real del tiro en curso (origen y aro) y progreso 0..1.</summary>
        public Vector2 ShotStart => start;
        public Vector2 ShotHoop => hoop;
        public float ShotProgress => Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        public int ShotId { get; private set; }
        public PlayerController Shooter => shooter;
        public string LastResult { get; private set; } = "";
        public int HomeScore { get; private set; }
        public int AwayScore { get; private set; }

        public void Initialize(MatchManager m)
        {
            match = m;
            humanSide = m.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away;
            Resolve();
        }

        private void Resolve()
        {
            if (ball == null) ball = match.GetSystem<BallController>();
            if (possession == null) possession = match.GetSystem<PossessionManager>();
            if (ball == null) ball = FindFirstObjectByType<BallController>();
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (defense == null) defense = FindFirstObjectByType<DefenseSystem>();
        }

        /// <summary>Un defensor tapona el tiro: se cancela y el balón sale desviado.</summary>
        public void Block(PlayerController by)
        {
            if (phase != Phase.Flying) return;
            LastResult = $"¡TAPÓN de {by.Data.displayName}!";
            Sfx.Play("block");
            StatsSystem.Instance?.AddBlock(by);
            StatsSystem.Instance?.AddShot(shooter, false, 0);
            Debug.Log("[Tiro] " + LastResult);
            Vector2 dir = ball.Position - by.Position;
            if (dir.sqrMagnitude < 0.01f) dir = -CourtGeometry.AttackDirection(shooter.Side);
            Vector2 v = (dir.normalized + Random.insideUnitCircle * 0.6f).normalized * Random.Range(3f, 5f);
            float h = ball.Height;
            phase = Phase.Idle;
            ball.Place(ball.Position, h);
            ball.Launch(v, 2.5f);
        }

        // ------------------------------------------------------------ Reglas de tiro
        public bool InShootZone(PlayerController p)
        {
            return p != null && Vector2.Distance(p.Position, CourtGeometry.AttackHoop(p.Side)) <= ShootZone;
        }

        public ShotType Classify(PlayerController p)
        {
            float d = Vector2.Distance(p.Position, CourtGeometry.AttackHoop(p.Side));
            if (d <= 2.3f && p.Stats.CanDunk) return ShotType.Dunk;
            if (d <= 3.8f) return ShotType.Layup;
            if (d >= CourtGeometry.ThreePointRadius) return ShotType.ThreePointer;
            return ShotType.MidRange;
        }

        public float PityBonus(TeamSide side) { return Mathf.Min(pityMax, missStreak[(int)side] * pityPerMiss); }

        /// <summary>Probabilidad (0-1) de encestar con un estilo de tiro desde la posición actual. 0 = no disponible.</summary>
        public float StyleChance(PlayerController p, ShotStyle st)
        {
            Vector2 hoopPos = CourtGeometry.AttackHoop(p.Side);
            float d = Vector2.Distance(p.Position, hoopPos);
            float b, skill;
            if (st == ShotStyle.Scoop)
            {
                if (d > ScoopMaxDist) return 0f;
                b = Mathf.Lerp(0.80f, 0.42f, Mathf.InverseLerp(1f, ScoopMaxDist, d));
                skill = ((p.Stats.ShotPower + p.Stats.DunkPower) * 0.5f - 50f) / 100f * 0.4f;
            }
            else
            {
                b = Mathf.Lerp(0.72f, 0.30f, Mathf.InverseLerp(1.5f, ShootZone, d));
                if (d >= CourtGeometry.ThreePointRadius) b -= 0.04f;
                skill = (p.Stats.ShotPower - 50f) / 100f * 0.4f;
            }

            // Presión: el rival más cercano dentro de 3 unidades molesta el tiro.
            float pressure = 0f; Element pressElem = Element.None;
            foreach (var o in PlayerRegistry.All)
            {
                if (o == null || o.Side == p.Side) continue;
                float od = Vector2.Distance(o.Position, p.Position);
                if (od < 3f)
                {
                    float pr = (1f - od / 3f) * 0.28f * (0.5f + o.Stats.ContestPower / 200f);
                    if (defense == null) defense = FindFirstObjectByType<DefenseSystem>();
                    if (defense != null && defense.IsPressing(o)) pr *= 1.5f;
                    if (pr > pressure) { pressure = pr; pressElem = o.Data.element; }
                }
            }
            pressure *= ElementChart.GetMultiplier(pressElem, p.Data.element);   // ventaja elemental del defensor que molesta
            if (st == ShotStyle.Scoop) pressure *= 0.7f;
            // Valor: resiste parte de la presión del defensor. Suerte: variación mínima (nunca decide por sí sola).
            pressure *= 1f - 0.35f * StatFormulas.PressureResistance(p.Stats.Current);
            float luck = StatFormulas.LuckChance(p.Stats.Current);
            return Mathf.Clamp(b + skill - pressure + PityBonus(p.Side) + luck, 0.05f, 0.95f);
        }

        /// <summary>Compat: la IA usa la mejor de las dos opciones.</summary>
        public float ComputeChance(PlayerController p, ShotType type, float charge, out bool perfect)
        {
            perfect = false;
            return Mathf.Max(StyleChance(p, ShotStyle.Lob), StyleChance(p, ShotStyle.Scoop));
        }

        // ------------------------------------------------------------ Menú de tiro (humano)
        public void OpenMenu(PlayerController p)
        {
            Resolve();
            if (p == null || phase != Phase.Idle || possession == null || possession.Holder != p) return;
            if (match.State != MatchState.Playing || !InShootZone(p)) return;
            p.Stop();
            menuShooter = p;
            menuOpen = true;
            match.SetState(MatchState.ShotMenu);
        }

        private void CloseMenu()
        {
            if (menuOpen) Sfx.Cancel();
            menuOpen = false;
            if (match.State == MatchState.ShotMenu) match.SetState(MatchState.Playing);
        }

        private List<int> ShotTechIndexes(PlayerController p)
        {
            var res = new List<int>();
            var ts = TechniqueSystem.Instance;
            if (ts == null) return res;
            var list = ts.Techniques(p);
            for (int i = 0; i < list.Count; i++)
                if (list[i].technique != null && list[i].technique.category == TechniqueCategory.Shot) res.Add(i);
            return res;
        }

        private void Update()
        {
            if (match == null) return;
            if (menuOpen)
            {
                if (menuShooter == null || possession == null || possession.Holder != menuShooter) { CloseMenu(); return; }
                if (InputHelper.EscapeDown || InputHelper.RightDown) { CloseMenu(); return; }
                if (InputHelper.NumberDown(1)) ChooseStyle(ShotStyle.Lob);
                else if (InputHelper.NumberDown(2)) ChooseStyle(ShotStyle.Scoop);
                else if (InputHelper.NumberDown(3)) ChooseTech(0);
            }
            else if (promptOpen)
            {
                if (Time.unscaledTime >= promptDeadline || InputHelper.EscapeDown || InputHelper.RightDown) ClosePrompt(false);
                else if (InputHelper.NumberDown(1)) ClosePrompt(true);
                else if (InputHelper.NumberDown(2)) ClosePrompt(false);
            }
        }

        private void ChooseStyle(ShotStyle st)
        {
            if (menuShooter == null) { CloseMenu(); return; }
            if (StyleChance(menuShooter, st) <= 0f) return;
            var p = menuShooter;
            menuOpen = false;
            match.SetState(MatchState.Playing);
            RequestShot(p, st);
        }

        private void ChooseTech(int n)
        {
            if (menuShooter == null) { CloseMenu(); return; }
            var idx = ShotTechIndexes(menuShooter);
            if (n >= idx.Count) return;
            var ts = TechniqueSystem.Instance;
            var p = menuShooter;
            var tp = ts.Techniques(p)[idx[n]];
            if (!ts.CanUse(p, tp, out _) && match.State != MatchState.ShotMenu) return;
            menuOpen = false;
            match.SetState(MatchState.Playing);
            if (!ts.UseByIndex(p, idx[n])) MatchUI.Banner("No se puede usar ahora", 1.2f);
        }

        private void ClosePrompt(bool use)
        {
            promptOpen = false;
            if (match.State == MatchState.ShotMenu) match.SetState(MatchState.Playing);
            if (use && promptDefender != null && phase == Phase.Flying)
                TechniqueSystem.Instance?.UseByIndex(promptDefender, promptTechIndex);
            promptDefender = null;
        }

        /// <summary>Tras un tiro rival: si tienes un defensor con técnica de bloqueo utilizable, te deja decidir.</summary>
        private void TryOpenBlockPrompt()
        {
            var ts = TechniqueSystem.Instance;
            if (ts == null || shooter == null || shooter.Side == humanSide) return;
            PlayerController best = null; int bi = -1; float bd = 999f;
            foreach (var d in PlayerRegistry.All)
            {
                if (d == null || d.Side != humanSide) continue;
                var list = ts.Techniques(d);
                for (int i = 0; i < list.Count; i++)
                {
                    var tp = list[i];
                    if (tp.technique == null || tp.technique.category != TechniqueCategory.Block) continue;
                    if (!ts.CanUse(d, tp, out _)) continue;
                    float dist = Vector2.Distance(d.Position, shooter.Position);
                    if (dist < bd) { bd = dist; best = d; bi = i; }
                }
            }
            if (best == null) return;
            promptDefender = best; promptTechIndex = bi;
            promptOpen = true;
            promptDeadline = Time.unscaledTime + 4f;
            match.SetState(MatchState.ShotMenu);
        }

        // ------------------------------------------------------------ Lanzar
        /// <summary>Compatibilidad (IA y técnicas): elige el mejor estilo. Con técnica lanza el tiro especial.</summary>
        public bool TryShoot(PlayerController from, float charge01, float extraBonus = 0f, TechniqueData technique = null)
        {
            Resolve();
            if (from == null) return false;
            if (phase != Phase.Idle || possession == null || possession.Holder != from) return false;
            var st = StyleChance(from, ShotStyle.Scoop) >= StyleChance(from, ShotStyle.Lob) && StyleChance(from, ShotStyle.Scoop) > 0f ? ShotStyle.Scoop : ShotStyle.Lob;
            return RequestShot(from, st, extraBonus, technique);
        }

        /// <summary>
        /// Todo tiro (humano o IA, cualquier equipo) pasa por un duelo con el defensor más cercano: el tiro elegido
        /// solo sale si el tirador gana. Si no hay duelo posible, se lanza directamente.
        /// </summary>
        /// <summary>Un tiro es TIRADOR contra CANASTA: no abre ningún duelo con defensores (si alguien está en la trayectoria, DefenseSystem decide el tapón).</summary>
        public bool RequestShot(PlayerController from, ShotStyle st, float extraBonus = 0f, TechniqueData technique = null)
        {
            return Shoot(from, st, extraBonus, technique);
        }

        public bool Shoot(PlayerController from, ShotStyle st, float extraBonus = 0f, TechniqueData technique = null)
        {
            Resolve();
            if (ball == null || possession == null || from == null) return false;
            if (phase != Phase.Idle || possession.Holder != from) return false;

            hoop = CourtGeometry.AttackHoop(from.Side);
            float d = Vector2.Distance(from.Position, hoop);
            style = st;
            if (st == ShotStyle.Scoop && d > ScoopMaxDist) style = ShotStyle.Lob;
            shotType = technique != null ? (technique.shotType == ShotType.Special ? ShotType.Special : technique.shotType)
                     : (style == ShotStyle.Scoop ? (d <= 2.3f && from.Stats.CanDunk ? ShotType.Dunk : ShotType.Layup)
                                                 : (d >= CourtGeometry.ThreePointRadius ? ShotType.ThreePointer : ShotType.MidRange));
            float chance = StyleChance(from, style);
            if (chance <= 0f) chance = StyleChance(from, ShotStyle.Lob);
            chance = Mathf.Clamp(chance + extraBonus, 0.05f, 0.97f);
            techniqueName = technique != null ? technique.displayName : null;
            willScore = Random.value < chance;
            ShotId++;

            shooter = from;
            start = ball.Position;
            startH = Mathf.Max(ball.Height, 1.6f) + 0.6f;
            bool dunk = shotType == ShotType.Dunk;
            duration = dunk ? 0.4f : (style == ShotStyle.Lob ? 0.75f + d * 0.05f : 0.55f + d * 0.05f);
            peak = dunk ? 0.2f : (style == ShotStyle.Lob ? 2.6f + d * 0.16f : 1.1f);
            elapsed = 0f;

            from.Stop();
            from.FaceTowards(hoop - from.Position);
            ball.Release(Vector2.zero, 0f);
            ball.SetInFlight(start, startH);
            phase = Phase.Flying;
            if (!dunk) Sfx.Play("shoot", 0.9f);

            string nm = techniqueName ?? (style == ShotStyle.Scoop ? ScoopName : LobName);
            LastResult = $"{nm} de {from.Data.displayName}  ({chance * 100f:0}%)";
            Debug.Log("[Tiro] " + LastResult);
            TryOpenBlockPrompt();
            return true;
        }

        public void Tick(float dt)
        {
            if (phase == Phase.Idle || ball == null) return;

            switch (phase)
            {
                case Phase.Flying:
                {
                    elapsed += dt;
                    float k = Mathf.Clamp01(elapsed / duration);
                    Vector2 pos = Vector2.Lerp(start, hoop, k);
                    float h = Mathf.Lerp(startH, RimHeight, k) + peak * 4f * k * (1f - k);
                    ball.SetInFlight(pos, h);
                    if (k >= 1f)
                    {
                        if (willScore)
                        {
                            phase = Phase.Falling; elapsed = 0f;
                            if (shotType == ShotType.Dunk) Sfx.Play("dunk");
                            Sfx.Play("net", 0.9f, 0.04f, shotType == ShotType.Dunk ? 0.08f : 0f);
                        }
                        else Miss();
                    }
                    break;
                }
                case Phase.Falling:
                {
                    elapsed += dt;
                    float k = Mathf.Clamp01(elapsed / 0.35f);
                    ball.SetInFlight(hoop, Mathf.Lerp(RimHeight, 0f, k * k));
                    if (k >= 1f) Score();
                    break;
                }
                case Phase.Wait:
                    ball.SetInFlight(hoop, 0f);
                    if (Time.time >= waitUntil) Inbound();
                    break;
            }
        }

        // ------------------------------------------------------------ Menú (dibujo)
        private void OnGUI()
        {
            if (!menuOpen && !promptOpen) return;
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS();
            UiKit.Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0.05f, 0.25f));
            var red = new Color(0.86f, 0.22f, 0.26f, 0.97f);
            var emblem = new Color(0.16f, 0.32f, 0.85f, 0.98f);

            if (promptOpen)
            {
                var tp = TechniqueSystem.Instance.Techniques(promptDefender)[promptTechIndex];
                UiKit.Label(new Rect(0, H * 0.62f, W, fs * 2.4f), $"¡{shooter.Data.displayName} va a tirar!", Mathf.RoundToInt(fs * 1.6f), Color.white, TextAnchor.MiddleCenter, true);
                var a = new Rect(W * 0.12f, H * 0.76f, W * 0.36f, H * 0.16f);
                var b = new Rect(W * 0.52f, H * 0.76f, W * 0.36f, H * 0.16f);
                if (UiKit.Button(a, "", fs, true, red)) ClosePrompt(true);
                UiKit.Label(a, $"1. {tp.technique.displayName}  ({promptDefender.Data.displayName})", Mathf.RoundToInt(fs * 1.2f), Color.white, TextAnchor.MiddleCenter, true);
                if (UiKit.Button(b, "", fs, true, new Color(0.3f, 0.34f, 0.44f, 0.97f))) ClosePrompt(false);
                UiKit.Label(b, "2. Dejar pasar", Mathf.RoundToInt(fs * 1.2f), Color.white, TextAnchor.MiddleCenter, true);
                UiKit.Bar(new Rect(W * 0.3f, H * 0.94f, W * 0.4f, fs * 0.5f), (promptDeadline - Time.unscaledTime) / 4f, UiKit.Accent);
                return;
            }

            var p = menuShooter;
            if (p == null) return;
            DrawShotCards(p, W, H, fs);
            UiKit.Label(new Rect(0, H * 0.66f, W, fs * 2.6f), "¡Elige un tiro!", Mathf.RoundToInt(fs * 2.0f), Color.white, TextAnchor.MiddleCenter, true);
            float pity = PityBonus(p.Side);
            if (pity > 0.001f)
                UiKit.Label(new Rect(0, H * 0.66f + fs * 2.5f, W, fs * 1.4f), $"Racha de fallos: +{pity * 100f:0}% de acierto", Mathf.RoundToInt(fs * 0.9f), UiKit.Accent, TextAnchor.MiddleCenter, true);

            float lob = StyleChance(p, ShotStyle.Lob), sc = StyleChance(p, ShotStyle.Scoop);
            var left = new Rect(W * 0.03f, H * 0.80f, W * 0.40f, H * 0.15f);
            var right = new Rect(W * 0.57f, H * 0.80f, W * 0.40f, H * 0.15f);
            var mid = new Rect(W * 0.44f, H * 0.79f, W * 0.12f, H * 0.17f);

            if (UiKit.Button(left, "", fs, true, red)) ChooseStyle(ShotStyle.Lob);
            UiKit.Label(new Rect(left.x, left.y + 4, left.width, left.height * 0.55f), $"1. {LobName}", Mathf.RoundToInt(fs * 1.5f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(left.x, left.y + left.height * 0.5f, left.width, left.height * 0.45f), $"{lob * 100f:0}%  ·  arco alto, difícil de tapar", Mathf.RoundToInt(fs * 0.95f), new Color(1, 1, 1, 0.92f), TextAnchor.MiddleCenter);

            bool scoopOk = sc > 0f;
            if (UiKit.Button(right, "", fs, scoopOk, red)) ChooseStyle(ShotStyle.Scoop);
            UiKit.Label(new Rect(right.x, right.y + 4, right.width, right.height * 0.55f), $"2. {ScoopName}", Mathf.RoundToInt(fs * 1.5f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(right.x, right.y + right.height * 0.5f, right.width, right.height * 0.45f),
                scoopOk ? $"{sc * 100f:0}%  ·  solo cerca del aro" : "Demasiado lejos", Mathf.RoundToInt(fs * 0.95f), new Color(1, 1, 1, 0.92f), TextAnchor.MiddleCenter);

            // Supertécnica de tiro (emblema central)
            var techs = ShotTechIndexes(p);
            var ts = TechniqueSystem.Instance;
            bool canTech = false; string techLabel = "SUPER";
            if (techs.Count > 0 && ts != null)
            {
                var tp = ts.Techniques(p)[techs[0]];
                canTech = ts.GetSp(p) >= tp.technique.spCost;
                techLabel = tp.technique.displayName;
                UiKit.Label(new Rect(W * 0.3f, mid.y - fs * 1.6f, W * 0.4f, fs * 1.4f), $"{tp.technique.spCost} SP", Mathf.RoundToInt(fs * 0.9f), canTech ? Color.white : UiKit.Bad, TextAnchor.MiddleCenter, true);
            }
            if (UiKit.Button(mid, "", fs, canTech && techs.Count > 0, emblem)) ChooseTech(0);
            UiKit.Label(new Rect(mid.x, mid.y + 2, mid.width, mid.height * 0.5f), "3", Mathf.RoundToInt(fs * 1.6f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(mid.x + 2, mid.y + mid.height * 0.45f, mid.width - 4, mid.height * 0.55f), techs.Count > 0 ? techLabel : "sin técnica", Mathf.RoundToInt(fs * 0.7f), Color.white, TextAnchor.MiddleCenter, true, true);
            UiKit.Label(new Rect(0, H * 0.965f, W, fs * 1.2f), "Esc / clic derecho: cancelar", Mathf.RoundToInt(fs * 0.7f), new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
        }

        private void DrawShotCards(PlayerController p, float W, float H, int fs)
        {
            var edge = new Color(0.82f, 0.86f, 1f, 1f);
            var bg = new Color(0.08f, 0.1f, 0.28f, 0.88f);
            var l = new Rect(W * 0.03f, H * 0.2f, W * 0.30f, fs * 3.4f);
            var r = new Rect(W * 0.67f, H * 0.2f, W * 0.30f, fs * 3.4f);
            UiKit.Box(l, bg); UiKit.Box(new Rect(l.x, l.y, 6, l.height), UiKit.ElementColor(p.Data.element)); UiKit.Outline(l, edge, 2f);
            UiKit.Box(r, bg); UiKit.Box(new Rect(r.x, r.y, 6, r.height), new Color(1f, 0.55f, 0.2f)); UiKit.Outline(r, edge, 2f);
            float dist = Vector2.Distance(p.Position, CourtGeometry.AttackHoop(p.Side));
            UiKit.Label(new Rect(l.x + 14, l.y, l.width - 20, fs * 1.5f), $"TIRA  ·  {p.Data.displayName}", fs, Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(l.x + 14, l.y + fs * 1.5f, l.width - 20, fs * 1.4f), $"Tiro {p.Stats.ShotPower:0}  ·  {UiKit.ElementShort(p.Data.element)}", Mathf.RoundToInt(fs * 0.85f), Color.white);
            UiKit.Label(new Rect(r.x + 14, r.y, r.width - 20, fs * 1.5f), "CANASTA", fs, Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(r.x + 14, r.y + fs * 1.5f, r.width - 20, fs * 1.4f), $"Distancia {dist:0.0} m  ·  {Name(Classify(p))}", Mathf.RoundToInt(fs * 0.85f), Color.white);
            UiKit.Label(new Rect(W * 0.5f - 200, H * 0.235f, 400, fs * 2.4f), "¡TIRO!", Mathf.RoundToInt(fs * 1.6f), UiKit.Accent, TextAnchor.MiddleCenter, true);
        }

        private void Score()
        {
            bool far = Vector2.Distance(start, hoop) >= CourtGeometry.ThreePointRadius;
            int pts = (shotType == ShotType.ThreePointer || (shotType != ShotType.Layup && far)) ? 3 : 2;
            scoringSide = shooter.Side;
            missStreak[(int)scoringSide] = 0;
            StatsSystem.Instance?.AddShot(shooter, true, pts);
            if (scoringSide == TeamSide.Home) HomeScore += pts; else AwayScore += pts;
            GameEvents.RaiseScoreChanged(scoringSide, scoringSide == TeamSide.Home ? HomeScore : AwayScore);
            LastResult = $"¡CANASTA! +{pts}  ({(techniqueName ?? (style == ShotStyle.Scoop ? ScoopName : LobName))} de {shooter.Data.displayName})";
            Debug.Log("[Tiro] " + LastResult);
            phase = Phase.Wait;
            waitUntil = Time.time + 1.0f;
        }

        // Tras la canasta: MatchFlowSystem recoloca a los equipos y saca el rival.
        private void Inbound()
        {
            phase = Phase.Idle;
            if (flow == null) flow = FindFirstObjectByType<MatchFlowSystem>();
            if (flow != null) { flow.AfterBasket(scoringSide); return; }
            var other = scoringSide == TeamSide.Home ? TeamSide.Away : TeamSide.Home;
            var pg = PlayerRegistry.Playmaker(other);
            if (pg != null) possession.GiveBall(pg);
        }

        private void Miss()
        {
            missStreak[(int)shooter.Side]++;
            LastResult = $"Falló el {(techniqueName ?? (style == ShotStyle.Scoop ? ScoopName : LobName)).ToLower()} de {shooter.Data.displayName}  (racha +{PityBonus(shooter.Side) * 100f:0}%)";
            Debug.Log("[Tiro] " + LastResult);
            // Rebota en el aro y sale hacia la cancha (los rebotes reales: FASE 8).
            Vector2 away = new Vector2(0f, -Mathf.Sign(hoop.y));
            Vector2 v = (away + Random.insideUnitCircle * 0.9f).normalized * Random.Range(2.5f, 6f);
            ball.Place(hoop, RimHeight);
            ball.Launch(v, Random.Range(5f, 9f));
            Sfx.Play("rim");
            if (Random.value < 0.4f) Sfx.Play("backboard", 0.8f, 0.05f, 0.09f);
            phase = Phase.Idle;
            StatsSystem.Instance?.AddShot(shooter, false, 0);
            if (rebound == null) rebound = FindFirstObjectByType<ReboundSystem>();
            if (rebound != null) rebound.OnMiss(hoop, shooter.Side);
        }

        public static string Name(ShotType t)
        {
            switch (t)
            {
                case ShotType.Layup: return "Bandeja";
                case ShotType.MidRange: return "Tiro de media distancia";
                case ShotType.ThreePointer: return "Triple";
                case ShotType.Dunk: return "Mate";
                default: return "Tiro especial";
            }
        }
    }
}
