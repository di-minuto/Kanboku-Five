using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Acciones defensivas:
    ///   ROBAR     (Z)  intenta quitar el balón al portador si está muy cerca. Es una tirada con azar
    ///                  (Steal del defensor vs Dribble del portador); si falla, el defensor se queda
    ///                  un momento fuera de posición.
    ///   TAPONAR   (X)  el defensor salta; si el rival lanza mientras está en el aire y cerca, tirada de tapón
    ///                  (Block + Jump vs Shoot). Si salta pronto o tarde, se queda sin nada.
    ///   PRESIONAR (C)  durante unos segundos corre más y molesta más el tiro del rival.
    ///   MARCAJE        quién marca a quién (por defecto, el del mismo puesto). Se cambia haciendo clic
    ///                  en un rival cuando controlas a un defensor.
    /// La IA usa estas mismas acciones.
    /// </summary>
    public class DefenseSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 16;

        [Header("Robo")]
        public float stealRange = 1.8f;
        public float stealCooldown = 2.5f;
        public float stealFailLock = 0.7f;
        [Header("Tapón")]
        public float blockJumpTime = 0.7f;
        public float blockRange = 2.6f;
        public float blockCooldown = 1.5f;
        [Header("Presión")]
        public float pressTime = 3f;
        public float pressCooldown = 6f;
        public float pressSpeedBoost = 1.15f;
        [Header("Portador")]
        public float CarrierSpeed = 0.95f;

        private MatchManager match;
        private BallController ball;
        private PossessionManager possession;
        private ShotSystem shot;

        private readonly Dictionary<PlayerController, PlayerController> marks = new Dictionary<PlayerController, PlayerController>();
        private readonly Dictionary<PlayerController, float> stealReady = new Dictionary<PlayerController, float>();
        private readonly Dictionary<PlayerController, float> blockReady = new Dictionary<PlayerController, float>();
        private readonly Dictionary<PlayerController, float> blockUntil = new Dictionary<PlayerController, float>();
        private readonly Dictionary<PlayerController, float> pressUntil = new Dictionary<PlayerController, float>();
        private readonly Dictionary<PlayerController, float> pressReady = new Dictionary<PlayerController, float>();
        private readonly HashSet<PlayerController> rolled = new HashSet<PlayerController>();
        private int rolledShotId = -1;

        public string LastResult { get; private set; } = "";
        public float LastResultTime { get; private set; } = -99f;

        public void Initialize(MatchManager m) { match = m; }

        private void Resolve()
        {
            if (ball == null) ball = FindFirstObjectByType<BallController>();
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
        }

        private void Say(string text)
        {
            LastResult = text; LastResultTime = Time.time;
            Debug.Log("[Defensa] " + text);
        }

        // ------------------------------------------------------------ Marcaje
        public PlayerController GetMark(PlayerController defender)
        {
            if (marks.TryGetValue(defender, out var m) && m != null && m.Side != defender.Side) return m;
            var other = defender.Side == TeamSide.Home ? TeamSide.Away : TeamSide.Home;
            var same = PlayerRegistry.FindSlot(other, defender.Slot);
            return same != null ? same : PlayerRegistry.FindNearest(defender.Position, 100f, other);
        }

        public void SetMark(PlayerController defender, PlayerController rival)
        {
            if (defender == null || rival == null || defender.Side == rival.Side) return;
            marks[defender] = rival;
            Say($"{defender.Data.displayName} marca a {rival.Data.displayName}");
        }

        // ------------------------------------------------------------ Estado
        public bool IsPressing(PlayerController p) => p != null && pressUntil.TryGetValue(p, out var t) && Time.time < t;
        public bool IsJumping(PlayerController p) => p != null && blockUntil.TryGetValue(p, out var t) && Time.time < t;
        public bool CanSteal(PlayerController p) => !stealReady.TryGetValue(p, out var t) || Time.time >= t;
        public bool CanBlock(PlayerController p) => !blockReady.TryGetValue(p, out var t) || Time.time >= t;
        public bool CanPress(PlayerController p) => !pressReady.TryGetValue(p, out var t) || Time.time >= t;

        // ------------------------------------------------------------ Robar
        public bool TrySteal(PlayerController d)
        {
            Resolve();
            if (d == null || possession == null || d.IsLocked || !CanSteal(d)) return false;
            var holder = possession.Holder;
            if (holder == null || holder.Side == d.Side) { Say("No hay balón que robar"); return false; }
            if (shot != null && shot.IsShotInFlight) return false;

            float dist = Vector2.Distance(d.Position, holder.Position);
            if (dist > stealRange) { Say("Demasiado lejos para robar"); return false; }

            stealReady[d] = Time.time + stealCooldown;
            d.PlayAction(PlayerAction.Steal, 0.45f);
            bool behind = Vector2.Dot(holder.Facing, d.Position - holder.Position) < 0f;
            float chance = 0.30f + (d.Stats.StealPower - holder.Stats.DribblePower) * 0.006f
                         + (IsPressing(d) ? 0.10f : 0f) + (behind ? 0.10f : 0f);
            chance = Mathf.Clamp(chance * ElementChart.GetMultiplier(d.Data.element, holder.Data.element), 0.05f, 0.65f);
            if (TechniqueSystem.Instance != null && TechniqueSystem.Instance.IsProtected(holder)) chance *= 0.15f;

            if (Random.value < chance)
            {
                Say($"¡ROBO de {d.Data.displayName}! ({chance * 100f:0}%)");
                Sfx.Play("steal");
                holder.Stop();
                holder.LockedUntil = Time.time + 0.5f;
                possession.GiveBall(d);
                d.Stop();
                StatsSystem.Instance?.AddSteal(d);
                return true;
            }
            Say($"Robo fallido de {d.Data.displayName} ({chance * 100f:0}%)");
            d.Stop();
            d.LockedUntil = Time.time + stealFailLock;    // se lanzó y quedó fuera de posición
            return false;
        }

        /// <summary>Robo de técnica: el defensor se lanza sobre el portador y roba con la probabilidad dada.</summary>
        public bool ForceSteal(PlayerController d, PlayerController holder, float chance)
        {
            Resolve();
            if (d == null || holder == null || possession == null || possession.Holder != holder) return false;
            Vector2 behind = holder.Position - holder.Facing * 0.9f;
            d.Teleport(behind);
            d.PlayAction(PlayerAction.Steal, 0.45f);
            if (Random.value < chance)
            {
                Say($"¡ROBO ESPECIAL de {d.Data.displayName}!");
                Sfx.Play("steal");
                holder.Stop(); holder.LockedUntil = Time.time + 0.7f;
                possession.GiveBall(d);
                StatsSystem.Instance?.AddSteal(d);
                return true;
            }
            Say($"{d.Data.displayName} falla el robo especial");
            d.LockedUntil = Time.time + 0.6f;
            return false;
        }

        // ------------------------------------------------------------ Taponar
        public bool TryBlock(PlayerController d)
        {
            if (d == null || d.IsLocked || !CanBlock(d)) return false;
            blockUntil[d] = Time.time + blockJumpTime;
            blockReady[d] = Time.time + blockCooldown;
            d.Stop();
            d.LockedUntil = Time.time + blockJumpTime;    // en el aire no puedes moverte
            return true;
        }

        // ------------------------------------------------------------ Presionar
        public bool Press(PlayerController d)
        {
            if (d == null || !CanPress(d)) return false;
            pressUntil[d] = Time.time + pressTime;
            pressReady[d] = Time.time + pressCooldown;
            Say($"{d.Data.displayName} presiona");
            return true;
        }

        // ------------------------------------------------------------ Tick
        public void Tick(float dt)
        {
            Resolve();
            if (shot == null) return;

            // Efectos de presión y salto sobre los jugadores.
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null) continue;
                p.SpeedMultiplier = IsPressing(p) ? pressSpeedBoost : 1f;   // los buffs de técnicas ya van dentro de Stats (PlayerRuntimeStats)
                if (possession != null && possession.Holder == p) p.SpeedMultiplier *= CarrierSpeed;   // con balón corre al 95%
                if (blockUntil.TryGetValue(p, out float bu) && Time.time < bu)
                {
                    float k = 1f - (bu - Time.time) / blockJumpTime;            // 0..1
                    p.JumpHeight = Mathf.Sin(k * Mathf.PI) * (0.9f + p.Stats.JumpPower * 0.012f);
                }
                else p.JumpHeight = 0f;
            }

            // Tiradas de tapón sobre un tiro en el aire.
            if (shot.ShotId != rolledShotId) { rolledShotId = shot.ShotId; rolled.Clear(); }
            if (!shot.CanBeBlocked || shot.Shooter == null) return;

            var shooter = shot.Shooter;
            Vector2 ballPos = ball != null ? ball.Position : shooter.Position;
            float ballH = ball != null ? ball.Height : 2f;
            Vector2 a0 = shot.ShotStart, a1 = shot.ShotHoop;
            Vector2 seg = a1 - a0; float segLen = Mathf.Max(0.01f, seg.magnitude);
            foreach (var d in PlayerRegistry.All)
            {
                if (d == null || d.Side == shooter.Side || rolled.Contains(d) || d.IsStunned) continue;
                // Solo interviene quien está REALMENTE en la trayectoria: cerca de la línea tirador→aro,
                // por delante del tirador (no detrás) y cerca del balón en este instante.
                Vector2 rel = d.Position - a0;
                float along = Vector2.Dot(rel, seg) / segLen;                 // distancia a lo largo del tiro
                if (along < -0.3f || along > segLen * 0.7f) continue;       // detrás del tirador o demasiado cerca del aro
                float lateral = Mathf.Abs(rel.x * seg.y - rel.y * seg.x) / segLen;   // distancia a la línea
                bool jumping = IsJumping(d);
                float reach = jumping ? blockRange : 1.5f;
                if (lateral > reach) continue;
                if (Vector2.Distance(d.Position, ballPos) > reach + 1.0f) continue;
                // Altura: el balón debe estar al alcance de sus manos (más alto si salta).
                float handsH = 2.0f + d.Stats.JumpPower * 0.01f + (jumping ? d.JumpHeight : 0f);
                if (ballH > handsH + 0.3f) continue;
                rolled.Add(d);

                float chance = 0.13f + (d.Stats.BlockPower - shooter.Stats.ShotPower) * 0.004f + (d.Stats.JumpPower - 50f) * 0.002f + (jumping ? 0.22f : 0f);
                chance *= Mathf.Lerp(1f, 0.55f, lateral / reach);              // cuanto más lejos de la línea, peor
                if (shot.CurrentType == ShotType.Dunk) chance -= 0.10f;
                chance = Mathf.Clamp(chance * shot.BlockChanceMultiplier * ElementChart.GetMultiplier(d.Data.element, shooter.Data.element), 0.03f, 0.65f);
                if (Random.value < chance)
                {
                    shot.Block(d);
                    Say($"¡TAPÓN de {d.Data.displayName}! ({chance * 100f:0}%)");
                    return;
                }
                if (jumping) Say($"{d.Data.displayName} salta pero no llega ({chance * 100f:0}%)");
            }
        }
    }
}
