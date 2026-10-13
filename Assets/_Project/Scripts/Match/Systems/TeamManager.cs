using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// Uno por equipo (TeamManager_Home / TeamManager_Away). Crea a los 9 jugadores en cancha.
    /// En fases posteriores también gestionará roles, formación y quién marca a quién.
    /// </summary>
    public class TeamManager : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => -100;

        [SerializeField] private TeamSide side;

        public TeamSide Side => side;
        public TeamData Team { get; private set; }
        public readonly List<PlayerController> Players = new List<PlayerController>();
        private readonly List<Vector2> slots = new List<Vector2>();

        /// <summary>Devuelve a cada jugador a su posición de inicio (saques, inicio de cuarto...).</summary>
        public void ResetFormation()
        {
            for (int i = 0; i < Players.Count && i < slots.Count; i++)
                if (Players[i] != null) Players[i].Teleport(slots[i]);
        }

        public void Initialize(MatchManager match)
        {
            Team = side == TeamSide.Home ? match.Config.homeTeam : match.Config.awayTeam;
            if (Team == null || Team.roster == null || Team.roster.Count == 0)
            {
                Debug.LogWarning($"[TeamManager] {side}: no hay equipo/plantilla asignado (revisa MatchManager > Debug Teams).");
                return;
            }
            Spawn(match.Config);
        }

        public void Tick(float dt) { }

        private void Spawn(MatchConfig config)
        {
            var root = GameObject.Find("Players");
            Transform parent = root != null ? root.transform : transform;

            Color jersey = Team.primaryColor;
            Color shorts = Team.secondaryColor;
            // Si las camisetas de los dos equipos se parecen, el visitante usa su color secundario.
            if (side == TeamSide.Away && config.homeTeam != null && ColorDistance(jersey, config.homeTeam.primaryColor) < 0.45f)
            {
                jersey = Team.secondaryColor;
                shorts = Team.primaryColor;
            }

            // Plantilla: la del RPG (con niveles) para el equipo humano, o la del TeamData con el nivel del rival.
            var instances = new List<PlayerInstance>();
            bool humanSide = (side == TeamSide.Home) == config.playerControlsHome;
            if (humanSide && config.homeInstances != null && config.homeInstances.Count > 0)
                instances.AddRange(config.homeInstances);
            else
                foreach (var d in Team.roster) if (d != null) instances.Add(new PlayerInstance(d, humanSide ? 1 : Mathf.Max(1, config.awayLevel)));

            FillToOnCourt(instances, config, humanSide);

            int count = Mathf.Min(Formation.OnCourt, instances.Count);
            for (int i = 0; i < count; i++)
            {
                PlayerInstance inst = instances[i];
                PlayerData pd = inst.data;
                if (pd == null) continue;

                var go = new GameObject($"{side}_{i}_{pd.displayName}");
                go.transform.SetParent(parent, false);

                var pc = go.AddComponent<PlayerController>();
                pc.Slot = i;
                Vector2 slot = Formation.StartFor(i, side);
                slots.Add(slot);
                pc.Init(inst, side, slot);

                var view = go.AddComponent<PlayerView>();
                Sprite sprite = pd.matchSprite != null ? pd.matchSprite : PlaceholderArt.Player(pd, jersey, shorts);
                Sprite back = pd.matchSprite != null ? null : PlaceholderArt.PlayerBack(pd, jersey, shorts);
                view.Build(pc, sprite, back);
                view.UseSheet(PlayerSheetLibrary.Get(pd, jersey, shorts));

                Players.Add(pc);
                PlayerRegistry.Register(pc);
            }
        }

        /// <summary>Completa hasta 9 jugadores: primero con el resto de la plantilla y, si no alcanza, con suplentes clonados.</summary>
        private void FillToOnCourt(List<PlayerInstance> instances, MatchConfig config, bool humanSide)
        {
            int level = 1;
            if (instances.Count > 0) { level = 0; foreach (var i in instances) level += i.level; level = Mathf.Max(1, level / instances.Count); }

            foreach (var d in Team.roster)
            {
                if (instances.Count >= Formation.OnCourt) break;
                if (d == null) continue;
                bool used = false;
                foreach (var i in instances) if (i.data != null && (i.data == d || i.data.id == d.id)) { used = true; break; }
                if (!used) instances.Add(new PlayerInstance(d, level));
            }

            int n = 1;
            while (instances.Count < Formation.OnCourt && instances.Count > 0)
            {
                var src = instances[(n - 1) % Mathf.Min(5, instances.Count)].data;
                var clone = Object.Instantiate(src);
                clone.name = src.name + "_sub" + n;
                clone.displayName = "Suplente " + n;
                clone.id = src.id + "_sub" + n;
                instances.Add(new PlayerInstance(clone, level));
                n++;
            }
        }

        private static float ColorDistance(Color a, Color b)
        {
            return Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));
        }
    }
}
