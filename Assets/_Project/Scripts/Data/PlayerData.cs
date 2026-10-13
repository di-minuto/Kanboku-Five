using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using HoopQuest.Core;

namespace HoopQuest.Data
{
    /// <summary>
    /// Ficha BASE de un jugador (asset inmutable). Para añadir un jugador nuevo:
    /// clic derecho en Data/Players > Create > Kanboku Five > Player Data. Sin tocar código.
    /// Estadísticas: solo las 8 de <see cref="PlayerStats"/> (escala 1-100). Los sistemas de partido NO leen este
    /// asset directamente: usan <c>PlayerController.Stats</c> (PlayerRuntimeStats), que trabaja con una copia.
    /// </summary>
    [CreateAssetMenu(menuName = "Kanboku Five/Player Data", fileName = "Player_New")]
    public class PlayerData : ScriptableObject
    {
        [Header("Identidad")]
        public string id;
        public string displayName;
        [Tooltip("Dorsal")] [Range(0, 99)] public int number = 0;
        public Sprite portrait;        // retrato para menús / diálogos
        public Sprite matchSprite;     // sprite pequeño en cancha (antiguo, de una sola imagen)
        [Tooltip("Spritesheet animado (formato de hoja de Kanboku Five, ver SheetLayout). Vacío = se elige uno de Resources/PlayerSheets.")]
        public Texture2D spriteSheet;
        [Tooltip("Animator Controller opcional (la animación actual la hace PlayerAnimationController por código).")]
        public RuntimeAnimatorController animator;
        [TextArea] public string bio;

        [Header("Perfil")]
        public PlayerPosition position = PlayerPosition.PG;
        [Range(150, 230)] public int heightCm = 180;
        public Element element = Element.None;
        public Rarity rarity = Rarity.Common;
        public Personality personality = Personality.Calm;
        [Range(1, 100)] public int potential = 50;

        [Header("Progresión inicial")]
        [Min(1)] public int level = 1;
        [Min(0)] public int xp = 0;

        [Header("Estadísticas base (nivel 1, escala 1-100) y crecimiento por nivel")]
        public PlayerStats stats;
        public PlayerStats growth;

        // Formato antiguo (12 valores). Solo se LEE si el asset aún no tiene las 8 estadísticas nuevas.
        [HideInInspector, FormerlySerializedAs("baseStats")] public LegacyStatBlock legacyBaseStats;
        [HideInInspector, FormerlySerializedAs("growthPerLevel")] public LegacyStatBlock legacyGrowth;

        [Header("Técnicas que aprende")]
        public List<TechniqueUnlock> learnset = new List<TechniqueUnlock>();

        [Header("Reclutamiento (FASE 14)")]
        public RecruitMethod recruitMethod = RecruitMethod.Talk;
        public string recruitParam;    // p.ej. id de misión, nivel requerido, id de equipo...

        // ------------------------------------------------------------ Alias de lectura
        public string ID => id;
        public string Name => displayName;
        public int Number => number;
        public int Height => heightCm;
        public int Potential => potential;

        /// <summary>true si el asset ya usa las 8 estadísticas nuevas (si no, se convierten al vuelo desde el formato antiguo).</summary>
        public bool HasNewStats => !stats.IsEmpty;

        /// <summary>Estadísticas base del nivel 1 (siempre en formato nuevo, 1-100).</summary>
        public PlayerStats BaseStats
        {
            get
            {
                if (HasNewStats) return stats.Clamped(PlayerStats.Min, PlayerStats.Max);
                if (!legacyBaseStats.IsEmpty) return PlayerStats.FromLegacy(legacyBaseStats).Clamped(PlayerStats.Min, PlayerStats.Max);
                return PlayerStats.Uniform(50f);
            }
        }

        /// <summary>Crecimiento por nivel (siempre en formato nuevo).</summary>
        public PlayerStats GrowthPerLevel
        {
            get
            {
                if (HasNewStats) return growth;
                if (!legacyGrowth.IsEmpty) return PlayerStats.GrowthFromLegacy(legacyGrowth);
                return default;
            }
        }

        /// <summary>Convierte el asset al formato nuevo (lo usa la herramienta de editor de migración).</summary>
        public bool MigrateToEightStats()
        {
            if (HasNewStats) return false;
            stats = BaseStats;
            growth = GrowthPerLevel;
            legacyBaseStats = default;
            legacyGrowth = default;
            return true;
        }

        private void Reset()
        {
            stats = PlayerStats.Uniform(50f);
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(displayName))
                id = displayName.ToLowerInvariant().Replace(' ', '_');
            if (HasNewStats) stats = stats.Clamped(PlayerStats.Min, 999f);
        }
    }
}
