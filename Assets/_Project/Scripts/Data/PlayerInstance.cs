using System;
using System.Collections.Generic;

namespace HoopQuest.Data
{
    /// <summary>
    /// Jugador "vivo": PlayerData (plantilla) + nivel, XP y técnicas aprendidas.
    /// Esto es lo que se guardará en la partida y lo que usan los sistemas en el partido.
    /// La cuenta de XP/subida de nivel se implementa en la FASE de progresión (StatsSystem).
    /// </summary>
    [Serializable]
    public class PlayerInstance
    {
        public PlayerData data;
        public int level = 1;
        public int xp;
        public List<TechniqueProgress> techniques = new List<TechniqueProgress>();

        public PlayerInstance(PlayerData data, int level = 1)
        {
            this.data = data;
            this.level = level;
            this.xp = data != null && level == data.level ? data.xp : 0;
            RefreshTechniques();
        }

        /// <summary>Estadísticas base de este jugador a su nivel actual (valor puro; el partido trabaja con una copia en PlayerRuntimeStats).</summary>
        public PlayerStats GetStats() => data.BaseStats.Plus(data.GrowthPerLevel.Scaled(level - 1)).Clamped(PlayerStats.Min, 999f);

        /// <summary>Añade las técnicas cuyo nivel de desbloqueo ya se ha alcanzado.</summary>
        public void RefreshTechniques()
        {
            foreach (var unlock in data.learnset)
            {
                if (unlock.technique == null || unlock.level > level) continue;
                if (techniques.Exists(t => t.technique == unlock.technique)) continue;
                techniques.Add(new TechniqueProgress(unlock.technique));
            }
        }
    }
}
