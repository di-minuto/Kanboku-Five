using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>Lista global de los 10 jugadores en cancha y búsquedas espaciales básicas.</summary>
    public static class PlayerRegistry
    {
        public static readonly List<PlayerController> All = new List<PlayerController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => All.Clear();

        public static void Register(PlayerController p)
        {
            if (!All.Contains(p)) All.Add(p);
        }

        public static PlayerController FindNearest(Vector2 point, float maxDistance, TeamSide? side = null)
        {
            PlayerController best = null;
            float bestD = maxDistance;
            foreach (var p in All)
            {
                if (p == null) continue;
                if (side.HasValue && p.Side != side.Value) continue;
                float d = Vector2.Distance(p.Position, point);
                if (d <= bestD) { bestD = d; best = p; }
            }
            return best;
        }

        /// <summary>El "base" del equipo: el PG si existe, si no el primer jugador de ese equipo (sirve para los saques).</summary>
        public static PlayerController Playmaker(TeamSide side)
        {
            var pg = Find(side, PlayerPosition.PG);
            if (pg != null) return pg;
            foreach (var p in All) if (p != null && p.Side == side) return p;
            return null;
        }

        public static PlayerController FindSlot(TeamSide side, int slot)
        {
            foreach (var p in All)
                if (p != null && p.Side == side && p.Slot == slot) return p;
            return null;
        }

        public static PlayerController Find(TeamSide side, PlayerPosition role)
        {
            foreach (var p in All)
                if (p != null && p.Side == side && p.Role == role) return p;
            return null;
        }
    }
}
