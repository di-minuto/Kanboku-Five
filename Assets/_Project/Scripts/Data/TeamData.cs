using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Data
{
    /// <summary>Equipo (instituto). Define identidad, estilo de juego y plantilla inicial.</summary>
    [CreateAssetMenu(menuName = "Kanboku Five/Team Data", fileName = "Team_New")]
    public class TeamData : ScriptableObject
    {
        public const int MaxRoster = 15;
        public const int Starters = 5;
        public const int Bench = 7;

        [Header("Identidad")]
        public string id;
        public string displayName;
        [Tooltip("3 letras para el marcador")] public string shortName = "TEA";
        public Sprite logo;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.black;
        [TextArea] public string description;

        [Header("Estilo de juego (la IA lo lee)")]
        public TeamStyle style = TeamStyle.Balanced;
        public DefensiveFormation defaultFormation = DefensiveFormation.ManToMan;
        public TeamStrategy defaultStrategy = TeamStrategy.Balanced;

        [Header("Plantilla inicial (máx. 15). Orden: 5 titulares, luego suplentes")]
        public List<PlayerData> roster = new List<PlayerData>();

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(displayName))
                id = displayName.ToLowerInvariant().Replace(' ', '_');
            if (roster != null && roster.Count > MaxRoster)
                Debug.LogWarning($"[TeamData] {name}: la plantilla supera {MaxRoster} jugadores.", this);
        }
    }
}
