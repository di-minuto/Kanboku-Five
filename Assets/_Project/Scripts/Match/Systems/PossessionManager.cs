using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Decide QUIÉN tiene el balón: da el balón inicial, recoge balones sueltos y avisa
    /// de los cambios de posesión (GameEvents.PossessionChanged).
    /// </summary>
    public class PossessionManager : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 20;

        [SerializeField] private float pickupRadius = 1.0f;       // distancia para coger un balón suelto
        [SerializeField] private float pickupMaxHeight = 1.3f;    // el balón debe estar a esta altura o menos
        [SerializeField] private float ownerCooldown = 0.6f;      // el que lo soltó no puede recogerlo al instante

        private MatchManager match;
        private BallController ball;
        private bool started;

        public BallController Ball => ball;
        public PlayerController Holder => ball != null ? ball.Holder : null;
        public TeamSide? TeamWithBall => Holder != null ? Holder.Side : (TeamSide?)null;
        /// <summary>Último equipo que tuvo el balón en sus manos (se mantiene aunque ruede suelto).</summary>
        public TeamSide? LastPossessionSide { get; private set; }

        public void Initialize(MatchManager m)
        {
            match = m;
            ball = m.GetSystem<BallController>();
            if (ball == null) Debug.LogWarning("[PossessionManager] No hay BallController (¿ejecutaste el paso 7 del menú Kanboku Five?).");
        }

        public void Tick(float dt)
        {
            if (ball == null) return;

            // Los jugadores se crean en Initialize (TeamManager), así que el balón inicial se da en el primer Tick.
            if (!started)
            {
                started = true;
                var side = match.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away;
                var pg = PlayerRegistry.Find(side, PlayerPosition.PG);
                if (pg != null) GiveBall(pg);
            }

            // Seguridad: un jugador aturdido NUNCA conserva el balón (única fuente de verdad: ball.Holder).
            if (ball.State == BallState.Held && ball.Holder != null && !CanHold(ball.Holder)) StripFrom(ball.Holder);

            if (ball.State == BallState.Loose && ball.Height <= pickupMaxHeight) TryPickup();

            // DEPURACIÓN: tecla P = tu base aparece con el balón en el área rival.
            if (InputHelper.DebugZoneDown)
            {
                var side = match.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away;
                var pg = PlayerRegistry.Find(side, PlayerPosition.PG);
                if (pg != null)
                {
                    Vector2 hoop = CourtGeometry.AttackHoop(side);
                    pg.Teleport(hoop - CourtGeometry.AttackDirection(side) * 7f);
                    GiveBall(pg);
                }
            }

            // ---- DEBUG (FASE 3): se quitarán cuando existan robos, pases y tiros ----
        }

        /// <summary>Solo puede sostener el balón quien no está aturdido.</summary>
        public bool CanHold(PlayerController p) { return p != null && !p.IsStunned; }

        /// <summary>
        /// Quita la posesión a un jugador que no puede conservarla: pasa al rival no aturdido más cercano (si está a mano)
        /// o queda suelto para que lo coja cualquiera.
        /// </summary>
        private void StripFrom(PlayerController loser)
        {
            PlayerController taker = null; float bd = 2.6f;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || p.Side == loser.Side || !CanHold(p)) continue;
                float d = Vector2.Distance(p.Position, loser.Position);
                if (d < bd) { bd = d; taker = p; }
            }
            if (taker != null) { GiveBall(taker); return; }
            Vector2 pos = ball.Position; float h = Mathf.Max(ball.Height, 0.3f);
            ball.Release(Vector2.zero, 0f);
            ball.Place(pos, h);
            ball.Launch(Random.insideUnitCircle.normalized * Random.Range(1.5f, 3f), 3f);
            loser.Stop();
            Debug.Log($"[Posesión] {loser.Data.displayName} aturdido: balón suelto");
        }

        public void GiveBall(PlayerController player)
        {
            if (!CanHold(player))
            {
                // Un aturdido no puede recibir el balón (pase, intercepción, rebote...): rueda suelto.
                Vector2 pos = ball.Position; float h = Mathf.Max(ball.Height, 0.3f);
                ball.Place(pos, h);
                ball.Launch(Random.insideUnitCircle.normalized * Random.Range(1f, 2.5f), 2.5f);
                return;
            }
            ball.AttachTo(player);
            if (LastPossessionSide != player.Side)
            {
                LastPossessionSide = player.Side;
                GameEvents.RaisePossessionChanged(player.Side);
            }
            Debug.Log($"[Posesión] {player.Data.displayName} ({player.Side})");
        }

        private void TryPickup()
        {
            PlayerController best = null;
            float bestDist = float.MaxValue;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || !CanHold(p)) continue;      // un aturdido no recoge balones
                if (p == ball.LastHolder && Time.time - ball.ReleasedTime < ownerCooldown) continue;
                float d = Vector2.Distance(p.Position, ball.Position);
                if (d > pickupRadius) continue;
                // Carrera por el balón suelto: LooseBallRace (Rapidez/Control/Suerte) acorta o alarga la distancia efectiva.
                float eff = d / (0.75f + 0.5f * Mathf.Clamp01(p.Stats.LooseBallRace / 100f));
                if (eff <= bestDist) { bestDist = eff; best = p; }
            }
            if (best != null) GiveBall(best);
        }

        // ------------------------------------------------------------ DEBUG
        private void DebugDropBall()
        {
            var h = Holder;
            if (h == null) return;
            Vector2 v = h.Facing * 3.5f + Random.insideUnitCircle * 1.5f;
            ball.Release(v, 7f);
        }

        private void DebugTipOff()
        {
            ball.Place(new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f)), 0.2f);
            ball.Launch(Vector2.zero, 13f);
        }
    }
}
