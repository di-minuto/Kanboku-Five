using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Data;

namespace HoopQuest.Core
{
    /// <summary>Catálogo de todos los jugadores, equipos y técnicas (se carga desde Resources/GameDatabase).</summary>
    [CreateAssetMenu(menuName = "Kanboku Five/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public List<PlayerData> players = new List<PlayerData>();
        public List<TeamData> teams = new List<TeamData>();
        public List<TechniqueData> techniques = new List<TechniqueData>();

        private static GameDatabase instance;
        public static GameDatabase Instance
        {
            get
            {
                if (instance == null) instance = Resources.Load<GameDatabase>("GameDatabase");
                if (instance == null) Debug.LogError("[GameDatabase] No existe Resources/GameDatabase. Ejecuta el menú Kanboku Five > 13 - Create RPG World Data.");
                return instance;
            }
        }

        public PlayerData Player(string id) { return players.Find(p => p != null && p.id == id); }
        public TeamData Team(string id) { return teams.Find(t => t != null && t.id == id); }
        public TechniqueData Technique(string id) { return techniques.Find(t => t != null && t.id == id); }
    }
}
