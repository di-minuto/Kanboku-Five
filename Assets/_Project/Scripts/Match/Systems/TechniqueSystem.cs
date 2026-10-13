using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// FASE 11 - Técnicas especiales. Cada jugador tiene SP (puntos de técnica) que se recargan con el tiempo.
    /// Usar una técnica: pausa el partido con una mini-cinemática (MatchState.TechniqueCutscene) y aplica su efecto
    /// según la categoría. La potencia depende del nivel de la técnica y de la ventaja elemental
    /// (ciclo oficial: Blaze &gt; Frost &gt; Gaia &gt; Tide &gt; Volt &gt; Eclipse &gt; Blaze; ver ElementRules). Cuanto más se usa, más sube de nivel.
    ///
    ///  Shot     : tiro especial con gran bonus de acierto.      Dribble : 7 s de protección contra robos + velocidad.
    ///  Pass     : el siguiente pase es perfecto.                Defense/Steal : te lanzas sobre el portador y robas.
    ///  Block    : salto forzado que tapa un tiro rival.         TeamBuff : todo tu equipo corre más durante 9 s.
    /// </summary>
    public class TechniqueSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 13;
        public static TechniqueSystem Instance { get; private set; }

        public float spRegenPerSecond = 2.2f;

        private MatchManager match;
        private PossessionManager possession;
        private ShotSystem shot;
        private PassSystem pass;
        private DefenseSystem defense;
        private HumanInputSystem human;
        private readonly Dictionary<PlayerController, float> sp = new Dictionary<PlayerController, float>();
        // Los buffs de velocidad son modificadores temporales de PlayerRuntimeStats (clave: esta instancia + origen).
        private readonly object buffSource = new object();
        private readonly Dictionary<PlayerController, float> protectedUntil = new Dictionary<PlayerController, float>();
        private float nextAi;

        // Cinemática
        public bool InCutscene { get; private set; }
        public PlayerController CutUser { get; private set; }
        public TechniqueProgress CutTech { get; private set; }
        public float CutStart { get; private set; }
        private float cutEnd;
        public string LastResult { get; private set; } = "";

        public void Initialize(MatchManager m) { match = m; Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Resolve()
        {
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
            if (pass == null) pass = FindFirstObjectByType<PassSystem>();
            if (defense == null) defense = FindFirstObjectByType<DefenseSystem>();
            if (human == null) human = FindFirstObjectByType<HumanInputSystem>();
        }

        // ------------------------------------------------------------ SP
        /// <summary>Reserva máxima de tensión (SP): sale de Valor y Aguante (StatFormulas.MaxTension).</summary>
        public float MaxSp(PlayerController p) { return p.Stats.MaxTension; }
        public float GetSp(PlayerController p)
        {
            if (p == null) return 0f;
            if (!sp.TryGetValue(p, out float v)) { v = MaxSp(p); sp[p] = v; }
            return v;
        }
        public bool IsProtected(PlayerController p)
        {
            return p != null && protectedUntil.TryGetValue(p, out float t) && Time.time < t;
        }

        public List<TechniqueProgress> Techniques(PlayerController p)
        {
            return p != null && p.Instance != null ? p.Instance.techniques : new List<TechniqueProgress>();
        }

        // ------------------------------------------------------------ Condiciones
        public bool CanUse(PlayerController p, TechniqueProgress tp, out string why)
        {
            why = "";
            Resolve();
            if (p == null || tp == null || tp.technique == null) { why = "Sin técnica"; return false; }
            if (match.State != MatchState.Playing) { why = "Ahora no"; return false; }
            if (GetSp(p) < tp.technique.spCost) { why = "SP insuficiente"; return false; }
            var holder = possession != null ? possession.Holder : null;
            switch (tp.technique.category)
            {
                case TechniqueCategory.Shot:
                    if (holder != p || shot.IsShotInFlight || pass.IsPassInFlight) { why = "Necesitas el balón"; return false; }
                    if (!shot.InShootZone(p)) { why = "Fuera del área"; return false; }
                    return true;
                case TechniqueCategory.Dribble:
                case TechniqueCategory.Pass:
                    if (holder != p) { why = "Necesitas el balón"; return false; }
                    return true;
                case TechniqueCategory.Defense:
                case TechniqueCategory.Steal:
                    if (holder == null || holder.Side == p.Side) { why = "El rival debe tener el balón"; return false; }
                    if (Vector2.Distance(holder.Position, p.Position) > 9f) { why = "Demasiado lejos"; return false; }
                    return true;
                case TechniqueCategory.Block:
                    if (!shot.IsShotInFlight || shot.Shooter == null || shot.Shooter.Side == p.Side || !shot.CanBeBlocked) { why = "No hay tiro rival que tapar"; return false; }
                    if (Vector2.Distance(shot.Shooter.Position, p.Position) > 8f) { why = "Demasiado lejos"; return false; }
                    return true;
                default:
                    return true;
            }
        }

        public bool UseByIndex(PlayerController p, int index)
        {
            var list = Techniques(p);
            if (index < 0 || index >= list.Count) return false;
            if (!CanUse(p, list[index], out string why))
            {
                if (p != null && p.Side == HumanSide()) MatchUI.Banner(why, 1.2f);
                return false;
            }
            Begin(p, list[index]);
            return true;
        }

        private TeamSide HumanSide() { return match.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away; }

        /// <summary>Multiplicador elemental contra el rival más relevante.</summary>
        public float ElementFactor(PlayerController user, PlayerController target, TechniqueData t)
        {
            if (target == null) return 1f;
            Element e = t != null && t.element != Element.None ? t.element : user.Data.element;
            return ElementChart.GetMultiplier(e, target.Data.element);
        }

        // ------------------------------------------------------------ Uso
        private void Begin(PlayerController p, TechniqueProgress tp)
        {
            sp[p] = GetSp(p) - tp.technique.spCost;
            var before = tp.Level;
            tp.uses++;
            if (tp.Level != before) MatchUI.Banner($"¡{tp.technique.displayName} sube a {tp.Level}!", 2f);
            InCutscene = true;
            CutUser = p; CutTech = tp;
            Sfx.Play("tech_appear");
            Sfx.Play("tech_charge", 0.9f, 0.02f, 0.25f);
            CutStart = Time.unscaledTime;
            cutEnd = CutStart + Mathf.Max(0.6f, tp.technique.cutsceneDuration);
            match.SetState(MatchState.TechniqueCutscene);
        }

        /// <summary>Uso dentro de un duelo: gasta SP y sube usos, sin cinemática propia.</summary>
        public TechniqueProgress FindDuelTechnique(PlayerController p, bool attacker)
        {
            foreach (var tp in Techniques(p))
            {
                if (tp.technique == null || GetSp(p) < tp.technique.spCost) continue;
                var c = tp.technique.category;
                bool ok = attacker ? c == TechniqueCategory.Dribble
                                   : (c == TechniqueCategory.Steal || c == TechniqueCategory.Defense);
                if (ok) return tp;
            }
            return null;
        }

        public void SpendForDuel(PlayerController p, TechniqueProgress tp)
        {
            sp[p] = GetSp(p) - tp.technique.spCost;
            tp.uses++;
        }

        private void Update()
        {
            if (!InCutscene) return;
            if (Time.unscaledTime < cutEnd) return;
            InCutscene = false;
            var user = CutUser; var tp = CutTech;
            match.SetState(MatchState.Playing);
            Apply(user, tp);
        }

        private void Apply(PlayerController p, TechniqueProgress tp)
        {
            Resolve();
            var t = tp.technique;
            float power = tp.Power;
            var holder = possession.Holder;
            string name = t.displayName;
            LastResult = $"¡{p.Data.displayName} usa {name}!";
            MatchUI.Banner(LastResult, 1.6f);
            Sfx.Play("tech_impact");
            Sfx.Elemental(t.element != Element.None ? t.element : p.Data.element, 0.95f, 0.05f);

            switch (t.category)
            {
                case TechniqueCategory.Shot:
                {
                    if (possession.Holder != p) return;
                    var target = PlayerRegistry.FindNearest(p.Position, 6f, p.Side == TeamSide.Home ? TeamSide.Away : TeamSide.Home);
                    float bonus = (0.10f + power / 500f) * ElementFactor(p, target, t);
                    shot.TryShoot(p, 0.8f, bonus, t);
                    break;
                }
                case TechniqueCategory.Dribble:
                    protectedUntil[p] = Time.time + 7f;
                    Buff(p, 1.3f, 7f);
                    break;
                case TechniqueCategory.Pass:
                    pass.NextPassPerfect = true;
                    pass.PerfectUntil = Time.time + 10f;
                    break;
                case TechniqueCategory.Defense:
                case TechniqueCategory.Steal:
                {
                    Buff(p, 1.2f, 8f);
                    if (holder != null && holder.Side != p.Side)
                    {
                        float chance = Mathf.Clamp(0.45f + power / 450f, 0.3f, 0.9f) * ElementFactor(p, holder, t);
                        if (IsProtected(holder)) chance *= 0.3f;
                        defense.ForceSteal(p, holder, Mathf.Clamp(chance, 0.1f, 0.95f));
                    }
                    break;
                }
                case TechniqueCategory.Block:
                {
                    if (!shot.IsShotInFlight || shot.Shooter == null) return;
                    float chance = Mathf.Clamp(0.55f + power / 600f, 0.4f, 0.92f) * ElementFactor(p, shot.Shooter, t);
                    defense.TryBlock(p);   // animación de salto
                    if (Random.value < Mathf.Clamp(chance, 0.2f, 0.95f)) shot.Block(p);
                    else MatchUI.Banner($"{p.Data.displayName} no llega...", 1.3f);
                    break;
                }
                case TechniqueCategory.TeamBuff:
                    foreach (var q in PlayerRegistry.All) if (q != null && q.Side == p.Side) Buff(q, 1.2f, 9f);
                    break;
            }
        }

        private void Buff(PlayerController p, float mult, float seconds)
        {
            // mult era un multiplicador de velocidad de movimiento; sobre la estadística Rapidez equivale a ~x1.7 del bonus.
            float statMult = 1f + (mult - 1f) * 1.7f;
            p.Stats.AddModifier(buffSource, StatType.Speed, 0f, statMult, seconds);
        }

        // ------------------------------------------------------------ Tick
        public void Tick(float dt)
        {
            Resolve();
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null) continue;
                float cur = GetSp(p);
                sp[p] = Mathf.Min(MaxSp(p), cur + spRegenPerSecond * StatFormulas.TensionRegenMultiplier(p.Stats.Current) * dt);
            }

            // Teclas 1..4 para el jugador humano seleccionado
            var sel = human != null ? human.Selected : null;
            if (sel != null)
                for (int i = 0; i < 4; i++)
                    if (InputHelper.NumberDown(i + 1)) UseByIndex(sel, i);

            // IA: de vez en cuando usa una técnica si la situación lo pide
            if (Time.time >= nextAi)
            {
                nextAi = Time.time + 1.5f;
                TeamSide aiSide = HumanSide() == TeamSide.Home ? TeamSide.Away : TeamSide.Home;
                float prob = match.Config.difficulty == Difficulty.Easy ? 0.06f : (match.Config.difficulty == Difficulty.Hard ? 0.28f : 0.14f);
                foreach (var p in PlayerRegistry.All)
                {
                    if (p == null || p.Side != aiSide || p.IsLocked) continue;
                    if (Random.value > prob) continue;
                    var list = Techniques(p);
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (!CanUse(p, list[i], out _)) continue;
                        var c = list[i].technique.category;
                        if (c == TechniqueCategory.Shot && Vector2.Distance(p.Position, CourtGeometry.AttackHoop(p.Side)) > 14f) continue;
                        if (c == TechniqueCategory.Pass) continue;   // la IA no gasta SP en pases
                        Begin(p, list[i]);
                        return;
                    }
                }
            }
        }
    }
}
