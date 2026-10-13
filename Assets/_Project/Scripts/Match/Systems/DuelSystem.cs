using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// FASE 10 - Duelos tácticos. Cuando el portador del balón y un defensor rival quedan cara a cara,
    /// se congela el partido y cada uno elige una jugada (piedra-papel-tijera con estadísticas):
    ///
    ///   ATAQUE: Esquivar / Regate / Supertécnica      DEFENSA: Robo / Carga / Supertécnica
    ///   Esquivar > Robo > Regate > Carga > Esquivar
    ///
    /// La potencia final = estadística de la jugada x ventaja de jugada x ventaja elemental + azar.
    /// Si tienes una técnica de Regate (atacante) o de Robo/Defensa (defensor) aparece como 4ª opción.
    /// Si ningún humano participa, el duelo se resuelve al instante entre las IAs.
    /// </summary>
    public class DuelSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 17;

        public static readonly string[] AttackNames = { "Esquivar", "Regate" };
        public static readonly string[] DefenseNames = { "Robo", "Carga" };
        // bonus[ataque, defensa]: +1 ventaja del atacante, -1 ventaja del defensor
        // Esquivar gana a Robo (te apartas del manotazo) · Robo gana a Regate (le quitas el balón mientras lo mueves)
        // Regate gana a Carga (pasas por el lado del choque) · Carga gana a Esquivar (te frena antes de que te apartes)
        private static readonly int[,] Bonus = { { 1, -1 }, { -1, 1 } };

        [SerializeField] private float triggerDistance = 1.5f;
        [SerializeField] private float contactTime = 0.25f;
        [SerializeField] private float stunSeconds = 2.6f;
        
        private enum Phase { None, Choosing, Result }
        private Phase phase;
        private MatchManager match;
        private PossessionManager possession;
        private ShotSystem shot;
        private PassSystem pass;
        private TeamSide humanSide;
        private PlayerController att, def;
        private bool humanAtt, humanDef;
        private int attChoice = -1, defChoice = -1;
        private TechniqueProgress attTech, defTech;
        private float contact, resultEnd, lastPairTime = -99f;
        private PlayerController lastAtt, lastDef;
        private float beginTime;
        private static void ShiftAll(float since)
        {
            float delta = Time.time - since;
            if (delta <= 0f) return;
            foreach (var p in PlayerRegistry.All) if (p != null) p.ShiftTimers(since, delta);
        }
        private string resultText = "";
        private float attScore, defScore;
        private bool attHadPath; private Vector2 attDest;

        public bool IsActive => phase != Phase.None;
        public static bool Running => instance != null && instance.phase != Phase.None;

        // ---- Acción preparada durante el duelo (pase, y en el futuro otras). Se ejecuta SOLO si ganas.
        private IPostDuelAction pending;
        private bool passArmed;
        private bool shotDuel;                  // el duelo es un intento de tiro (la acción preparada es el tiro)
        private PlayerController pendingOwner;  // quién ejecutará la acción preparada si gana el duelo
        private int outcome;   // 1 gana el atacante, -1 gana el defensor, 0 empate
        public static string PendingLabel => instance != null && instance.pending != null ? instance.pending.Label : null;
        public static bool PendingDestination(out Vector2 pos)
        {
            pos = Vector2.zero;
            return instance != null && instance.phase != Phase.None && instance.pending != null && instance.pending.TryGetDestination(out pos);
        }
        public static Vector2? PendingDestinationOrNull() { return PendingDestination(out var p) ? p : (Vector2?)null; }
        public static PlayerController Attacker => instance != null && instance.phase != Phase.None ? instance.Actor : null;
        /// <summary>Jugador humano que puede preparar una acción (atacante con balón, o defensor que quiere pasar si lo roba).</summary>
        private PlayerController Actor => humanAtt ? att : (humanDef ? def : null);
        public static bool CanPrepare => instance != null && instance.phase != Phase.None && !instance.shotDuel && instance.Actor != null;

        /// <summary>Registra una acción para después del duelo (sustituye a la anterior).</summary>
        public static void Prepare(IPostDuelAction action)
        {
            var d = instance;
            if (d == null || action == null) return;
            if (d.shotDuel) return;
            d.pending?.Cancel();
            d.pending = action;
            d.pendingOwner = d.Actor;
            d.passArmed = false;
        }

        public static void CancelPending()
        {
            if (instance == null) return;
            if (instance.pending != null || instance.passArmed) Sfx.Cancel();
            instance.pending?.Cancel(); instance.pending = null; instance.passArmed = false;
        }

        /// <summary>Clic en el campo durante el duelo: prepara un pase a ese compañero, o al punto indicado (pase al espacio).</summary>
        public static void PrepareAt(Vector2 world, PlayerController clickedMate)
        {
            var d = instance;
            if (d == null || !CanPrepare) return;
            var actor = d.Actor;
            if (clickedMate == actor) return;
            if (clickedMate != null && clickedMate.Side != actor.Side) clickedMate = null;
            if (clickedMate != null && d.pending is PostDuelPass pp && pp.Mate == clickedMate) { CancelPending(); return; }   // mismo compañero: cancela
            if (d.pass == null) d.pass = FindFirstObjectByType<PassSystem>();
            Prepare(new PostDuelPass(d.pass, clickedMate, CourtGeometry.Clamp(world, 0.8f)));
        }

        public void Initialize(MatchManager m)
        {
            match = m;
            humanSide = m.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away;
        }

        public void Tick(float dt)
        {
            if (phase != Phase.None) return;
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
            if (pass == null) pass = FindFirstObjectByType<PassSystem>();
            if (possession == null || shot == null) return;

            var holder = possession.Holder;
            if (holder == null || shot.IsShotInFlight || (pass != null && pass.IsPassInFlight) || holder.IsLocked) { contact = 0f; return; }

            PlayerController rival = null; float bd = triggerDistance;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || p.Side == holder.Side || p.IsLocked) continue;
                if ((p == lastDef || p == lastAtt) && (holder == lastDef || holder == lastAtt) && Time.time - lastPairTime < 3f) continue;   // misma pareja: no se repite al instante
                float d = Vector2.Distance(p.Position, holder.Position);
                if (d < bd) { bd = d; rival = p; }
            }
            if (rival == null) { contact = 0f; return; }

            contact += dt;
            if (contact >= contactTime) { contact = 0f; Begin(holder, rival); }
        }

        // ------------------------------------------------------------ Inicio
        private void Begin(PlayerController a, PlayerController d, IPostDuelAction forced = null)
        {
            att = a; def = d; lastAtt = a; lastDef = d; beginTime = Time.time; pending?.Cancel(); pending = forced; pendingOwner = forced != null ? a : null; shotDuel = forced != null; passArmed = false;
            attHadPath = a.IsMoving; attDest = a.FinalTarget;
            humanAtt = a.Side == humanSide;
            humanDef = d.Side == humanSide;
            attChoice = defChoice = -1;
            var ts = TechniqueSystem.Instance;
            attTech = ts != null ? ts.FindDuelTechnique(a, true) : null;
            defTech = ts != null ? ts.FindDuelTechnique(d, false) : null;

            // La IA elige siempre al momento.
            if (!humanAtt) attChoice = AiPick(a, true, attTech != null);
            if (!humanDef) defChoice = AiPick(d, false, defTech != null);

            if (!humanAtt && !humanDef) { Resolve(); phase = Phase.None; lastPairTime = Time.time; FinishPending(); return; }

            a.Stop(); d.Stop();
            Sfx.Play("duel_start");
            match.SetState(MatchState.Duel);
            phase = Phase.Choosing;
            
        }

        private int AiPick(PlayerController p, bool attacker, bool hasTech)
        {
            float smart = match.Config.difficulty == Difficulty.Easy ? 0.35f : (match.Config.difficulty == Difficulty.Hard ? 0.85f : 0.6f);
            if (hasTech && Random.value < 0.45f * smart) return 2;
            if (Random.value > smart) return Random.Range(0, 2);
            int best = 0; float bs = -1f;
            for (int i = 0; i < 2; i++)
            {
                float s = OptionStat(p, i, attacker) + Random.Range(0f, 25f);
                if (s > bs) { bs = s; best = i; }
            }
            return best;
        }

        private static float OptionStat(PlayerController p, int option, bool attacker)
        {
            // Fórmulas centralizadas en StatFormulas (Esquivar/Regate atacando; Robo/Carga defendiendo).
            var s = p.Stats;
            if (attacker) return option == 0 ? s.EvadePower : s.DribblePower;
            return option == 0 ? s.StealPower : s.PhysicalDuel;
        }

        // ------------------------------------------------------------ Resolución
        // Sonido de victoria / derrota desde el punto de vista del usuario (solo si participa en el duelo) + elemento de la técnica.
        private void DuelSfx(bool attackerWon)
        {
            bool userWon = (attackerWon && humanAtt) || (!attackerWon && humanDef && !humanAtt);
            bool userInvolved = humanAtt || humanDef;
            if (userInvolved) Sfx.Play(userWon ? "duel_win" : "duel_lose", 0.95f, 0.02f, 0.12f);
            var winTech = attackerWon ? attTech : defTech;
            bool usedTech = attackerWon ? attChoice == 2 : defChoice == 2;
            if (usedTech && winTech != null)
            {
                var wp = attackerWon ? att : def;
                var el = winTech.technique.element != Element.None ? winTech.technique.element : wp.Data.element;
                Sfx.Elemental(el, 0.9f, 0.05f);
            }
        }

        private void Resolve()
        {
            ShiftAll(beginTime);
            beginTime = Time.time;
            var ts = TechniqueSystem.Instance;
            int a = attChoice < 0 ? 0 : attChoice, d = defChoice < 0 ? 0 : defChoice;

            float aScore, dScore;
            bool auto = ts != null && ts.IsProtected(att);
            if (a == 2 && attTech != null)
            {
                ts.SpendForDuel(att, attTech);
                aScore = attTech.Power * 0.55f + 25f;
                aScore *= ElementChart.GetMultiplier(attTech.technique.element != Element.None ? attTech.technique.element : att.Data.element, def.Data.element);
            }
            else
            {
                a = Mathf.Min(a, 1);
                aScore = OptionStat(att, a, true) * ElementChart.GetMultiplier(att.Data.element, def.Data.element);
            }
            if (d == 2 && defTech != null)
            {
                ts.SpendForDuel(def, defTech);
                dScore = defTech.Power * 0.55f + 25f;
                dScore *= ElementChart.GetMultiplier(defTech.technique.element != Element.None ? defTech.technique.element : def.Data.element, att.Data.element);
            }
            else
            {
                d = Mathf.Min(d, 1);
                dScore = OptionStat(def, d, false) * ElementChart.GetMultiplier(def.Data.element, att.Data.element);
            }

            if (a < 2 && d < 2)
            {
                int b = Bonus[a, d];
                aScore *= 1f + 0.35f * b;
                dScore *= 1f - 0.35f * b;
            }
            aScore += Random.Range(0f, 16f) + StatFormulas.LuckPoints(att.Stats.Current);   // Suerte: solo un empujoncito en duelos muy igualados
            dScore += Random.Range(0f, 16f) + StatFormulas.LuckPoints(def.Stats.Current);
            attScore = aScore; defScore = dScore;

            string aName = a == 2 ? attTech.technique.displayName : AttackNames[a];
            string dName = d == 2 ? defTech.technique.displayName : DefenseNames[d];

            if (auto) { aScore = dScore + 50f; }
            float diff = aScore - dScore;
            outcome = diff > 3f ? 1 : (diff < -3f ? -1 : 0);
            if (diff > 3f)
            {
                resultText = $"¡{att.Data.displayName} supera a {def.Data.displayName}!\n{aName}  vence a  {dName}";
                def.Stun(stunSeconds); att.Pulse();
                DuelSfx(true);
                if (attHadPath && !att.IsMoving) att.MoveTo(attDest);
                Vector2 perp = new Vector2(-att.Facing.y, att.Facing.x);
                def.ApplyPush(perp * (Random.value < 0.5f ? 1.2f : -1.2f));
                MatchUI.Banner($"¡Regate de {att.Data.displayName}!", 1.4f);
            }
            else if (diff < -3f)
            {
                resultText = $"¡{def.Data.displayName} roba el balón!\n{dName}  vence a  {aName}";
                // Orden: el perdedor deja de tener el balón → pasa al ganador → después se le aplica el stun.
                if (possession != null) possession.GiveBall(def);
                att.Stun(stunSeconds); def.Pulse();
                Sfx.Play("steal", 0.9f);
                DuelSfx(false);
                StatsSystem.Instance?.AddSteal(def);
                MatchUI.Banner($"¡Robo de {def.Data.displayName}!", 1.4f);
            }
            else
            {
                resultText = $"Duelo igualado: {att.Data.displayName} protege el balón\n{aName}  =  {dName}";
                att.Stop(); att.LockedUntil = Time.time + 0.9f;
                def.Stop(); def.LockedUntil = Time.time + 0.9f;
                if (attHadPath) att.MoveTo(attDest);
            }
        }

        // ------------------------------------------------------------ UI y temporizador
        private void Update()
        {
            if (phase == Phase.Choosing)
            {
                // Esc: sale del modo "elegir destino del pase" / descarta el pase preparado, sin resolver el duelo
                if ((passArmed || pending != null) && InputHelper.EscapeDown) CancelPending();
                for (int i = 0; i < 3; i++)
                    if (InputHelper.NumberDown(i + 1)) Choose(i);

                if (attChoice >= 0 && defChoice >= 0)
                {
                    Resolve();
                    phase = Phase.Result;
                    resultEnd = Time.unscaledTime + 1.8f;
                }
            }
            else if (phase == Phase.Result && Time.unscaledTime >= resultEnd)
            {
                phase = Phase.None;
                ShiftAll(beginTime);
                lastPairTime = Time.time;
                match.SetState(MatchState.Playing);

                FinishPending();
            }
        }

        /// <summary>Tras el duelo: la acción preparada sale sola si su dueño ganó y tiene el balón; si no, se cancela.</summary>
        private void FinishPending()
        {
            var act = pending; var owner = pendingOwner;
            pending = null; pendingOwner = null; passArmed = false; shotDuel = false;
            if (act == null) return;
            PlayerController winner = outcome > 0 ? att : (outcome < 0 ? def : null);
            if (owner != null && winner == owner && possession != null && possession.Holder == owner && act.Execute(owner)) return;
            act.Cancel();
            if (owner != null && owner.Side == humanSide) MatchUI.Banner(act.CancelText, 1.2f);
        }

        private void Choose(int option)
        {
            if (humanAtt && attChoice < 0)
            {
                if (option == 2 && attTech == null) return;
                attChoice = option;
            }
            else if (humanDef && defChoice < 0)
            {
                if (option == 2 && defTech == null) return;
                defChoice = option;
            }
        }

        // ------------------------------------------------------------ UI (estilo Inazuma: barra inferior con 2 botones azules y la supertécnica al centro)
        private static DuelSystem instance;
        private void OnEnable() { instance = this; }
        private void OnDisable() { if (instance == this) instance = null; }

        /// <summary>true si el punto (coordenadas GUI) cae sobre la barra del duelo (para que un clic no dé órdenes al campo).</summary>
        public static bool OverUi(Vector2 guiPoint)
        {
            return instance != null && instance.phase != Phase.None && (instance.BarArea().Contains(guiPoint) || (instance.Actor != null && !instance.shotDuel && instance.phase == Phase.Choosing && (instance.PassButtonRect().Contains(guiPoint) || ((instance.passArmed || instance.pending != null) && instance.CancelButtonRect().Contains(guiPoint)))));
        }

        private Rect BarArea()
        {
            float W = Screen.width, H = Screen.height;
            return new Rect(0f, H * 0.78f, W, H * 0.22f);
        }

        private Rect PassButtonRect()
        {
            float W = Screen.width, fs = UiKit.FS();
            return new Rect(W * 0.04f, BarArea().y - fs * 2.5f, W * 0.27f, fs * 2.0f);
        }

        private Rect CancelButtonRect()
        {
            var r = PassButtonRect();
            return new Rect(r.xMax + 6f, r.y, UiKit.FS() * 7f, r.height);
        }

        private static readonly Color BtnBlue = new Color(0.27f, 0.34f, 0.78f, 1f);
        private static readonly Color BtnEdge = new Color(0.82f, 0.86f, 1f, 1f);

        private bool DuelButton(Rect r, string title, string hint, bool enabled, Color? tint = null)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Color c = !enabled ? new Color(0.25f, 0.27f, 0.4f, 0.85f) : Color.Lerp(tint ?? BtnBlue, Color.white, hover ? 0.2f : 0f);
            UiKit.Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0.1f, 0.12f, 0.3f, 0.95f));
            UiKit.Box(r, c);
            UiKit.Box(new Rect(r.x, r.y, r.width, r.height * 0.45f), new Color(1f, 1f, 1f, enabled ? 0.10f : 0.03f));
            UiKit.Outline(r, hover ? UiKit.Accent : BtnEdge, 3f);
            int fs = UiKit.FS(1.25f);
            UiKit.Label(new Rect(r.x + r.width * 0.06f, r.y + r.height * 0.05f, r.width * 0.9f, r.height * 0.6f), title, fs, Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(r.x + r.width * 0.06f, r.y + r.height * 0.58f, r.width * 0.9f, r.height * 0.4f), hint, Mathf.RoundToInt(UiKit.FS() * 0.8f), new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void OnGUI()
        {
            if (phase == Phase.None) return;
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS();

            // Fichas de los duelistas (arriba) con su elemento y la ventaja elemental.
            DrawFighter(new Rect(W * 0.03f, H * 0.2f, W * 0.30f, fs * 3.4f), att, "ATACA", def, true);
            DrawFighter(new Rect(W * 0.67f, H * 0.2f, W * 0.30f, fs * 3.4f), def, "DEFIENDE", att, false);
            UiKit.Label(new Rect(W * 0.5f - 200, H * 0.235f, 400, fs * 2.4f), "¡DUELO!", Mathf.RoundToInt(fs * 1.6f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            if (phase == Phase.Choosing)
                UiKit.Label(new Rect(W * 0.33f, H * 0.235f + fs * 3.2f, W * 0.34f, fs * 2.6f), "Arrastra a tus jugadores para preparar sus movimientos mientras eliges", Mathf.RoundToInt(fs * 0.8f), new Color(1, 1, 1, 0.85f), TextAnchor.UpperCenter, false, true);

            var bar = BarArea();
            if (Actor != null)
            {
                if (phase == Phase.Choosing && !shotDuel)
                {
                    var pr = PassButtonRect();
                    string bt = pending != null ? "PASE LISTO · clic para cancelar" : (passArmed ? "PASE: elige el destino en el campo" : (humanAtt ? "PASE  (prepararlo antes del resultado)" : "PASE si robo  (prepararlo)"));
                    if (UiKit.Button(pr, bt, Mathf.RoundToInt(fs * 0.85f), true, pending != null ? new Color(0.1f, 0.55f, 0.65f) : (passArmed ? new Color(0.75f, 0.55f, 0.1f) : (Color?)null)))
                    {
                        if (pending != null) CancelPending(); else passArmed = !passArmed;
                    }
                    if ((passArmed || pending != null) && UiKit.Button(CancelButtonRect(), "CANCELAR", Mathf.RoundToInt(fs * 0.85f), true, new Color(0.6f, 0.2f, 0.2f)))
                        CancelPending();
                }
                string t = pending != null
                    ? $"<color=#66e6ff>{pending.Label}</color>  <size={Mathf.RoundToInt(fs * 0.75f)}>(sale solo si ganas el duelo)</size>"
                    : (humanAtt
                        ? $"<size={Mathf.RoundToInt(fs * 0.8f)}>Clic en un compañero o en un punto del campo para marcar el pase</size>"
                        : $"<size={Mathf.RoundToInt(fs * 0.8f)}>Si le robas el balón, ¿a dónde pasas? Clic en un compañero o en un punto del campo</size>");
                UiKit.Label(new Rect(0, bar.y - fs * 4.6f, W, fs * 1.6f), t, fs, Color.white, TextAnchor.MiddleCenter, true);
            }
            if (phase == Phase.Choosing)
            {
                bool attackerChooses = humanAtt && attChoice < 0;
                bool defenderChooses = humanDef && defChoice < 0;
                if (attackerChooses || defenderChooses)
                {
                    bool asAtt = attackerChooses;
                    string[] names = asAtt ? AttackNames : DefenseNames;
                    string[] hints = asAtt ? new[] { "Gana a Robo", "Gana a Carga" } : new[] { "Gana a Regate", "Gana a Esquivar" };
                    UiKit.Label(new Rect(0, bar.y - fs * 2.2f, W, fs * 2.2f), asAtt ? "¡Protege el balón!" : "¡Consigue el balón!", Mathf.RoundToInt(fs * 1.7f), Color.white, TextAnchor.MiddleCenter, true);

                    float bh = bar.height * 0.62f, by = bar.y + bar.height * 0.22f;
                    float bw = W * 0.36f;
                    var rl = new Rect(W * 0.04f, by, bw, bh);
                    var rr = new Rect(W * 0.96f - bw, by, bw, bh);
                    if (DuelButton(rl, $"1. {names[0]}", hints[0], true)) Choose(0);
                    if (DuelButton(rr, $"2. {names[1]}", hints[1], true)) Choose(1);

                    // Centro: supertécnica
                    var tp = asAtt ? attTech : defTech;
                    float s = bh * 1.25f;
                    var rc = new Rect(W * 0.5f - s * 0.5f, by + bh * 0.5f - s * 0.5f, s, s);
                    bool has = tp != null;
                    Color tint = has ? Color.Lerp(new Color(0.3f, 0.3f, 0.36f), UiKit.ElementColor(tp.technique.element), 0.75f) : new Color(0.32f, 0.33f, 0.4f);
                    UiKit.Box(new Rect(rc.x - 4, rc.y - 4, rc.width + 8, rc.height + 8), new Color(0.05f, 0.06f, 0.15f, 0.95f));
                    UiKit.Box(rc, tint);
                    UiKit.Outline(rc, has ? UiKit.Accent : BtnEdge, 3f);
                    if (has) UiKit.ElementIcon(new Rect(rc.x + rc.width * 0.62f, rc.y + 2, rc.width * 0.36f, rc.width * 0.36f), tp.technique.element);
                    UiKit.Label(new Rect(rc.x, rc.y + rc.height * 0.08f, rc.width, rc.height * 0.4f), "3", Mathf.RoundToInt(fs * 1.4f), Color.white, TextAnchor.MiddleCenter, true);
                    UiKit.Label(new Rect(rc.x + 3, rc.y + rc.height * 0.44f, rc.width - 6, rc.height * 0.3f), has ? tp.technique.displayName : "Supertécnica", Mathf.RoundToInt(fs * 0.72f), Color.white, TextAnchor.MiddleCenter, true, true);
                    UiKit.Label(new Rect(rc.x, rc.y + rc.height * 0.74f, rc.width, rc.height * 0.22f), has ? $"{tp.technique.spCost} SP · {UiKit.ElementShort(tp.technique.element)}" : "no disponible", Mathf.RoundToInt(fs * 0.66f), new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter);
                    if (has && rc.Contains(Event.current.mousePosition) && GUI.Button(rc, GUIContent.none, GUIStyle.none)) Choose(2);
                }
                else
                {
                    UiKit.Label(new Rect(0, bar.y + bar.height * 0.3f, W, fs * 2f), "Esperando...", Mathf.RoundToInt(fs * 1.4f), Color.white, TextAnchor.MiddleCenter, true);
                }
            }
            else
            {
                UiKit.Box(new Rect(0, bar.y + bar.height * 0.08f, W, bar.height * 0.84f), new Color(0.1f, 0.12f, 0.3f, 0.9f));
                UiKit.Label(new Rect(W * 0.05f, bar.y + bar.height * 0.10f, W * 0.9f, bar.height * 0.55f), resultText, Mathf.RoundToInt(fs * 1.2f), Color.white, TextAnchor.MiddleCenter, true, true);
                UiKit.Label(new Rect(0, bar.y + bar.height * 0.66f, W, bar.height * 0.24f),
                    $"Potencia  {attScore:0}  contra  {defScore:0}", fs, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleCenter);
            }
        }

        private void DrawFighter(Rect r, PlayerController p, string role, PlayerController rival, bool left)
        {
            if (p == null) return;
            int fs = UiKit.FS();
            UiKit.Box(r, new Color(0.08f, 0.1f, 0.28f, 0.85f));
            UiKit.Box(new Rect(r.x, r.y, 6, r.height), UiKit.ElementColor(p.Data.element));
            UiKit.Outline(r, BtnEdge, 2f);
            float ic = r.height * 0.92f;
            UiKit.ElementIcon(new Rect(left ? r.xMax - ic - 4 : r.x + 10, r.y + (r.height - ic) * 0.5f, ic, ic), p.Data.element);
            float tx = left ? r.x + 14 : r.x + 14 + ic;
            float tw = r.width - 24 - ic;
            UiKit.Label(new Rect(tx, r.y, tw, fs * 1.5f), $"{role}  ·  {p.Data.displayName}", fs, Color.white, TextAnchor.MiddleLeft, true);
            string adv = "";
            if (rival != null)
            {
                float m = ElementChart.GetMultiplier(p.Data.element, rival.Data.element);
                if (m > 1f) adv = $"  <color=#66ff88>ventaja +{(m - 1f) * 100f:0}%</color>";
                else if (m < 1f) adv = $"  <color=#ff7766>desventaja -{(1f - m) * 100f:0}%</color>";
            }
            UiKit.Label(new Rect(tx, r.y + fs * 1.5f, tw, fs * 1.4f),
                $"<color=#{ColorUtility.ToHtmlStringRGB(UiKit.ElementColor(p.Data.element))}>{UiKit.ElementShort(p.Data.element)}</color>{adv}", Mathf.RoundToInt(fs * 0.85f), Color.white);
        }
    }
}
