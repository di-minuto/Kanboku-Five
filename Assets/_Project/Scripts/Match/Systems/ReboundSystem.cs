using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// FASE 8 - Rebotes. Cuando un tiro falla, los jugadores cercanos al aro corren hacia el balón y saltan.
    /// Al caer el balón se hace una "pelea" con azar: gana más puntos quien tenga más Salto, Fuerza, Altura,
    /// mejor posición (cerca del balón) y los defensores tienen una ligera ventaja de posición.
    /// </summary>
    public class ReboundSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 18;

        [SerializeField] private float contestTime = 0.85f;
        [SerializeField] private float radius = 4.8f;
        [SerializeField] private float chaseRange = 10f;

        private MatchManager match;
        private BallController ball;
        private PossessionManager possession;
        private HumanInputSystem human;
        private MatchFlowSystem flow;

        private bool active;
        private float endTime, nextMove;
        private TeamSide shooterSide;
        private Vector2 hoop;

        private PlayerController jumper;
        private float jumpStart;
        private const float JumpDuration = 0.5f;

        public bool IsContesting => active;
        public string LastResult { get; private set; } = "";

        public void Initialize(MatchManager m) { match = m; }

        private void Resolve()
        {
            if (ball == null) ball = FindFirstObjectByType<BallController>();
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (human == null) human = FindFirstObjectByType<HumanInputSystem>();
            if (flow == null) flow = FindFirstObjectByType<MatchFlowSystem>();
        }

        /// <summary>Lo llama ShotSystem cuando el tiro no entra.</summary>
        public void OnMiss(Vector2 hoopPos, TeamSide shooter)
        {
            Resolve();
            active = true;
            hoop = hoopPos;
            shooterSide = shooter;
            endTime = Time.time + contestTime;
            nextMove = 0f;
        }

        public void Tick(float dt)
        {
            // animación de salto del que captura el rebote (después de DefenseSystem, que pone el salto a 0)
            if (jumper != null)
            {
                float k = (Time.time - jumpStart) / JumpDuration;
                if (k >= 1f) { jumper.JumpHeight = 0f; jumper = null; }
                else jumper.JumpHeight = Mathf.Sin(k * Mathf.PI) * (0.1f + jumper.Stats.JumpHeight);
            }

            if (!active) return;
            Resolve();
            if (ball == null || possession == null) { active = false; return; }

            if (ball.State == BallState.Held)
            {
                // alguien lo cogió en el aire
                Grab(ball.Holder, false);
                active = false;
                return;
            }
            if (ball.State == BallState.InFlight) { active = false; return; }

            // Todos los cercanos corren hacia donde va a caer el balón.
            if (Time.time >= nextMove)
            {
                nextMove = Time.time + 0.2f;
                Vector2 landing = ball.Position + ball.Velocity * 0.35f;
                var sel = human != null ? human.Selected : null;
                foreach (var p in PlayerRegistry.All)
                {
                    if (p == null || p.IsLocked) continue;
                    if (Vector2.Distance(p.Position, hoop) > chaseRange) continue;
                    p.MoveTo(landing + Random.insideUnitCircle * 0.8f);
                }
            }

            if (Time.time < endTime) return;
            active = false;

            // Pelea por el rebote
            PlayerController winner = null;
            float best = float.MinValue;
            Vector2 at = ball.Position;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null) continue;
                float d = Vector2.Distance(p.Position, at);
                if (d > radius) continue;
                float s = p.Stats.ReboundPower + (p.Data.heightCm - 170f) * 0.4f;
                s += (1f - d / radius) * 35f;
                s += Random.Range(0f, 30f);
                if (p.Side == shooterSide) s -= 6f;
                if (s > best) { best = s; winner = p; }
            }
            if (winner != null) Grab(winner, true);
        }

        private void Grab(PlayerController p, bool giveBall)
        {
            if (p == null) return;
            bool offensive = p.Side == shooterSide;
            LastResult = $"Rebote {(offensive ? "ofensivo" : "defensivo")} de {p.Data.displayName}";
            Debug.Log("[Rebote] " + LastResult);
            if (giveBall)
            {
                p.Stop();
                possession.GiveBall(p);
            }
            StatsSystem.Instance?.AddRebound(p);
            jumper = p; jumpStart = Time.time;
            if (flow != null) flow.OnRebound(offensive);
            MatchUI.Banner(LastResult, 1.4f);
        }
    }
}
