using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// Estado y movimiento de UN jugador en cancha. No lee input ni decide nada:
    /// otros sistemas (HumanInputSystem, PlayerAI) le dicen a dónde ir con MoveTo / FollowPath.
    /// Lo mueve MovementSystem llamando a Tick().
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public PlayerInstance Instance { get; private set; }
        public PlayerData Data => Instance.data;
        public TeamSide Side { get; private set; }
        public PlayerPosition Role => Instance.data.position;
        /// <summary>Estadísticas de partido: COPIA de las del jugador + cansancio, buffs y estados (no toca el PlayerData).</summary>
        public PlayerRuntimeStats Stats { get; private set; }
        /// <summary>Velocidad base en u/s, derivada de la Rapidez actual (incluye cansancio y buffs).</summary>
        public float MoveSpeed => Stats.MoveSpeed;

        /// <summary>Bonus de velocidad mientras sigue una ruta dibujada a mano por el usuario (+10 % sobre la velocidad normal).</summary>
        public const float ManualSpeedBonus = 1.10f;
        /// <summary>Velocidad real: Speed base x multiplicadores temporales x (1.10 si lleva una orden manual). El bonus NO se acumula: es un factor fijo.</summary>
        public float EffectiveSpeed => MoveSpeed * SpeedMultiplier * (HumanOrdered ? ManualSpeedBonus : 1f);

        /// <summary>Puesto en la formación de 9 (0-8). Sirve para marcajes y posiciones.</summary>
        public int Slot { get; set; }
        public bool IsSelected { get; private set; }
        /// <summary>true si el jugador humano le dio una ruta (la IA no lo toca hasta que termine).</summary>
        public bool HumanOrdered { get; private set; }
        public bool IsMoving => pathIndex < path.Count;
        public Vector2 Facing { get; private set; } = Vector2.up;
        public Vector2 Position => transform.position;

        /// <summary>Punto final de la ruta actual (o la posición actual si está parado).</summary>
        public Vector2 FinalTarget => path.Count > 0 ? path[path.Count - 1] : Position;

        private readonly List<Vector2> path = new List<Vector2>();
        private int pathIndex;

        public void Init(PlayerInstance instance, TeamSide side, Vector2 startPosition)
        {
            Instance = instance;
            Side = side;
            Stats = new PlayerRuntimeStats(instance.GetStats());   // copia: el PlayerData original no se modifica
            transform.position = CourtGeometry.Clamp(startPosition);
            Facing = CourtGeometry.AttackDirection(side);
        }

        /// <summary>Velocidad actual (0 si está parado).</summary>
        /// <summary>Mientras Time.time sea menor que esto, el jugador no puede moverse (robo fallido, salto de tapón...).</summary>
        public float LockedUntil { get; set; }
        /// <summary>Multiplicador temporal de velocidad (presión defensiva).</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        /// <summary>Altura del salto (visual). La pone DefenseSystem.</summary>
        public float JumpHeight { get; set; }
        /// <summary>Aturdido hasta este instante (Time.time): no se mueve ni entra en duelos.</summary>
        public float StunUntil { get; private set; }
        public bool IsStunned => Time.time < StunUntil;
        /// <summary>Aturde al jugador. La duración se reduce con Valor (Courage) alto.</summary>
        public void Stun(float seconds) { seconds *= StatFormulas.StunMultiplier(Stats.Current); StunUntil = Time.time + seconds; if (LockedUntil < StunUntil) LockedUntil = StunUntil; Stop(); }
        /// <summary>Momento del último gesto (pase, tiro, regate) para animar el sprite.</summary>
        public float PulseTime { get; private set; } = -99f;
        public void Pulse() { PulseTime = Time.time; }
        /// <summary>Acción de animación forzada (robo, celebración...). Solo afecta a cómo se ve, no a la lógica.</summary>
        public PlayerAction ForcedAction { get; private set; }
        public float ForcedUntil { get; private set; }
        public void PlayAction(PlayerAction action, float seconds) { ForcedAction = action; ForcedUntil = Time.time + seconds; }
        /// <summary>Al terminar una pausa del juego (duelo) los bloqueos/aturdimientos que seguían vivos no deben haberse gastado.</summary>
        public void ShiftTimers(float sinceTime, float delta)
        {
            if (LockedUntil > sinceTime) LockedUntil += delta;
            if (StunUntil > sinceTime) StunUntil += delta;
        }
        public bool IsLocked => Time.time < LockedUntil;

        public Vector2 Velocity => IsMoving && !IsLocked ? Facing * EffectiveSpeed : Vector2.zero;

        public void FaceTowards(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f) Facing = direction.normalized;
        }

        /// <summary>Dónde estará este jugador dentro de "seconds" segundos si sigue su ruta actual.</summary>
        public Vector2 PredictPosition(float seconds)
        {
            Vector2 pos = Position;
            float budget = EffectiveSpeed * seconds;
            int i = pathIndex;
            while (budget > 0f && i < path.Count)
            {
                Vector2 to = path[i] - pos;
                float d = to.magnitude;
                if (d <= budget) { pos = path[i]; budget -= d; i++; }
                else { pos += to / d * budget; budget = 0f; }
            }
            return pos;
        }

        public void SetSelected(bool selected) => IsSelected = selected;

        public void MoveTo(Vector2 target)
        {
            HumanOrdered = false;
            path.Clear();
            path.Add(CourtGeometry.Clamp(target));
            pathIndex = 0;
        }

        /// <summary>Órdenes del jugador humano (la IA respeta estas rutas hasta que se completen).</summary>
        public void OrderMoveTo(Vector2 target) { MoveTo(target); HumanOrdered = true; }
        public void OrderPath(IEnumerable<Vector2> points) { FollowPath(points); HumanOrdered = IsMoving; }
        public void ClearOrder() { HumanOrdered = false; }

        /// <summary>Copia la ruta que le queda (empezando en su posición actual).</summary>
        public void GetRemainingPath(List<Vector2> into)
        {
            into.Clear();
            into.Add(Position);
            for (int i = pathIndex; i < path.Count; i++) into.Add(path[i]);
        }

        public void FollowPath(IEnumerable<Vector2> points)
        {
            HumanOrdered = false;
            path.Clear();
            foreach (var p in points) path.Add(CourtGeometry.Clamp(p));
            pathIndex = 0;
        }

        /// <summary>Coloca al jugador en un punto (saques, formaciones) y le quita cualquier ruta/bloqueo.</summary>
        public void Teleport(Vector2 pos)
        {
            path.Clear();
            pathIndex = 0;
            HumanOrdered = false;
            LockedUntil = 0f;
            transform.position = new Vector3(CourtGeometry.Clamp(pos).x, CourtGeometry.Clamp(pos).y, 0f);
        }

        public void Stop()
        {
            path.Clear();
            pathIndex = 0;
            HumanOrdered = false;
        }

        /// <summary>Velocidad a la que se considera "correr" para el gasto de energía.</summary>
        private const float EnergyReferenceSpeed = 5f;

        public void Tick(float dt)
        {
            bool running = IsMoving && !IsLocked;
            Stats.Tick(dt, running ? Mathf.Clamp(EffectiveSpeed / EnergyReferenceSpeed, 0f, 1.5f) : 0f);
            if (!running) return;

            Vector2 pos = Position;
            float budget = EffectiveSpeed * dt;

            while (budget > 0f && pathIndex < path.Count)
            {
                Vector2 to = path[pathIndex] - pos;
                float dist = to.magnitude;
                if (dist <= budget)
                {
                    pos = path[pathIndex];
                    budget -= dist;
                    pathIndex++;
                }
                else
                {
                    Vector2 dir = to / dist;
                    pos += dir * budget;
                    Facing = dir;
                    budget = 0f;
                }
            }

            transform.position = new Vector3(pos.x, pos.y, 0f);
            if (!IsMoving) Stop();
        }

        /// <summary>Empujón (separación entre jugadores). No cambia la ruta.</summary>
        public void ApplyPush(Vector2 delta)
        {
            Vector2 p = CourtGeometry.Clamp(Position + delta);
            transform.position = new Vector3(p.x, p.y, 0f);
        }
    }
}
