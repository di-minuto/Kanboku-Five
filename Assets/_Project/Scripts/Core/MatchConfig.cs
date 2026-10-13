using System;
using System.Collections.Generic;
using HoopQuest.Data;

namespace HoopQuest.Core
{
    /// <summary>Todo lo que MatchManager necesita saber para montar un partido.</summary>
    [Serializable]
    public class MatchConfig
    {
        public TeamData homeTeam;
        public TeamData awayTeam;
        public Difficulty difficulty = Difficulty.Normal;
        public bool playerControlsHome = true;
        public int quarters = 4;
        public float quarterSeconds = 60f;   // segundos de juego por cuarto
        public bool isTournamentMatch;

        // ---- RPG (FASE 14) ----
        public string title = "Amistoso";
        public List<PlayerInstance> homeInstances;   // plantilla real del jugador (con niveles); si es null se usa homeTeam.roster
        public int awayLevel = 1;                    // nivel de los rivales
        public string opponentId;                    // id del equipo rival (para marcarlo como derrotado)
        public int rewardXp = 0;
        public int rewardCoins = 0;
        public bool fromCampaign;                    // true si viene del mapa (al terminar se vuelve al mapa)
    }

    [Serializable]
    public struct MatchResult
    {
        public TeamSide winner;
        public int homeScore;
        public int awayScore;
        public bool playerWon;
        public string opponentId;
        public int rewardXp;
        public int rewardCoins;
        public bool fromCampaign;
    }
}
