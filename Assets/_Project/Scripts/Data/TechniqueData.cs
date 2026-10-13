using System;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Data
{
    public enum TechniqueLevel { Lv1, Lv2, Lv3, Max }

    /// <summary>Técnica especial. Es un ASSET (no cambia en partida). El progreso vive en TechniqueProgress.</summary>
    [CreateAssetMenu(menuName = "Kanboku Five/Technique Data", fileName = "Tech_New")]
    public class TechniqueData : ScriptableObject
    {
        [Header("Identidad")]
        public string id;
        public string displayName;
        [TextArea] public string description;

        [Header("Clasificación")]
        public TechniqueCategory category;
        public Element element = Element.None;
        [Tooltip("Solo se usa si la categoría es Shot")]
        public ShotType shotType = ShotType.Special;

        [Header("Números")]
        [Range(1, 300)] public int power = 60;
        [Range(0, 100)] public int spCost = 20;
        [Tooltip("Multiplicador de potencia para Lv1, Lv2, Lv3, Max")]
        public float[] levelPowerMultiplier = { 1f, 1.15f, 1.3f, 1.5f };
        [Tooltip("Usos necesarios para alcanzar Lv2, Lv3 y Max")]
        public int[] usesToReachLevel = { 10, 30, 60 };

        [Header("Presentación (cutscene de la técnica)")]
        public string animationKey;
        public GameObject vfxPrefab;
        public AudioClip sfx;
        public Color cutsceneColor = Color.white;
        [Min(0.2f)] public float cutsceneDuration = 1.2f;

        public float GetPower(TechniqueLevel level)
        {
            int i = Mathf.Clamp((int)level, 0, levelPowerMultiplier.Length - 1);
            return power * levelPowerMultiplier[i];
        }

        public TechniqueLevel GetLevelFromUses(int uses)
        {
            if (uses >= usesToReachLevel[2]) return TechniqueLevel.Max;
            if (uses >= usesToReachLevel[1]) return TechniqueLevel.Lv3;
            if (uses >= usesToReachLevel[0]) return TechniqueLevel.Lv2;
            return TechniqueLevel.Lv1;
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(displayName))
                id = displayName.ToLowerInvariant().Replace(' ', '_');
            if (levelPowerMultiplier == null || levelPowerMultiplier.Length != 4)
                levelPowerMultiplier = new[] { 1f, 1.15f, 1.3f, 1.5f };
            if (usesToReachLevel == null || usesToReachLevel.Length != 3)
                usesToReachLevel = new[] { 10, 30, 60 };
        }
    }

    /// <summary>Técnica que un jugador aprende al llegar a cierto nivel.</summary>
    [Serializable]
    public struct TechniqueUnlock
    {
        public TechniqueData technique;
        [Min(1)] public int level;
    }

    /// <summary>Progreso de UN jugador con UNA técnica (sube de nivel usándola).</summary>
    [Serializable]
    public class TechniqueProgress
    {
        public TechniqueData technique;
        public int uses;

        public TechniqueProgress(TechniqueData t) { technique = t; }
        public TechniqueLevel Level => technique.GetLevelFromUses(uses);
        public float Power => technique.GetPower(Level);
    }
}
