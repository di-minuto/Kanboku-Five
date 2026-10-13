using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>Estadísticas del partido por jugador: puntos, tiros, rebotes, robos y tapones.</summary>
    public class StatsSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 30;
        public static StatsSystem Instance { get; private set; }

        public class Line { public int points, shots, made, rebounds, steals, blocks; }

        private readonly Dictionary<PlayerController, Line> lines = new Dictionary<PlayerController, Line>();

        public void Initialize(MatchManager m) { Instance = this; lines.Clear(); }
        public void Tick(float dt) { }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public Line Get(PlayerController p)
        {
            if (p == null) return new Line();
            if (!lines.TryGetValue(p, out var l)) { l = new Line(); lines[p] = l; }
            return l;
        }

        public void AddShot(PlayerController p, bool made, int points)
        {
            var l = Get(p); l.shots++;
            if (made) { l.made++; l.points += points; }
        }
        public void AddRebound(PlayerController p) { Get(p).rebounds++; }
        public void AddSteal(PlayerController p) { Get(p).steals++; }
        public void AddBlock(PlayerController p) { Get(p).blocks++; }

        public PlayerController Best(TeamSide side)
        {
            PlayerController best = null; int bp = -1;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || p.Side != side) continue;
                int pts = Get(p).points;
                if (pts > bp) { bp = pts; best = p; }
            }
            return best;
        }
    }
}
