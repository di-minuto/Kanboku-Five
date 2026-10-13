using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// Director del partido. NO contiene reglas de baloncesto: solo lee la configuración,
    /// mantiene el MatchState y coordina a los IMatchSystem que cuelgan de él.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public static MatchManager Instance { get; private set; }

        public MatchState State { get; private set; } = MatchState.NotStarted;
        public MatchConfig Config { get; private set; }

        [Header("DEBUG: solo se usa si abres la escena Match directamente")]
        [SerializeField] private TeamData debugHomeTeam;
        [SerializeField] private TeamData debugAwayTeam;
        [SerializeField] private Difficulty debugDifficulty = Difficulty.Normal;

        [Header("Ritmo del partido")]
        [Tooltip("1 = velocidad original. 0.7 = un 30% más lento (todo: jugadores, balón, IA, relojes).")]
        [SerializeField, Range(0.4f, 1.2f)] private float gameSpeed = 0.7f;

        private readonly List<IMatchSystem> systems = new List<IMatchSystem>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            PlayerRegistry.Clear();
            Config = ResolveConfig();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;   // no dejar el juego ralentizado al salir del partido
        }

        private void OnDisable() { Time.timeScale = 1f; }

        private MatchConfig ResolveConfig()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.PendingMatch != null) return gm.PendingMatch;

            return new MatchConfig
            {
                homeTeam = debugHomeTeam,
                awayTeam = debugAwayTeam,
                difficulty = debugDifficulty
            };
        }

        private void Start()
        {
            Time.timeScale = Mathf.Clamp(gameSpeed, 0.3f, 1.5f);
            // Descubre todos los IMatchSystem de la escena (Systems/..., TeamManager_Home/Away...).
            var found = new List<IMatchSystem>();
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (mb is IMatchSystem sys) found.Add(sys);
            // Orden de ejecución según IOrderedSystem (estable; sin interfaz = 0).
            foreach (var s in found.OrderBy(x => (x as IOrderedSystem)?.Order ?? 0)) Register(s);

            string home = Config.homeTeam != null ? Config.homeTeam.displayName : "(sin equipo local)";
            string away = Config.awayTeam != null ? Config.awayTeam.displayName : "(sin equipo visitante)";
            Debug.Log($"[MatchManager] {home} vs {away} | Dificultad: {Config.difficulty} | Sistemas: {systems.Count}");

            // Con MatchFlowSystem hay presentación (Intro) antes de empezar; sin él, se juega directo.
            SetState(GetSystem<MatchFlowSystem>() != null ? MatchState.Intro : MatchState.Playing);
        }

        /// <summary>Devuelve el primer sistema registrado de ese tipo (o null).</summary>
        public T GetSystem<T>() where T : class
        {
            foreach (var s in systems) if (s is T t) return t;
            return null;
        }

        /// <summary>Permite registrar sistemas creados en runtime.</summary>
        public void Register(IMatchSystem system)
        {
            if (systems.Contains(system)) return;
            systems.Add(system);
            system.Initialize(this);
        }

        private void Update()
        {
            if (State != MatchState.Playing) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < systems.Count; i++) systems[i].Tick(dt);
        }

        public void SetState(MatchState newState)
        {
            if (State == newState) return;
            State = newState;
            Debug.Log($"[MatchManager] MatchState -> {State}");
            GameEvents.RaiseMatchStateChanged(State);
        }

        public void Pause(bool pause) => SetState(pause ? MatchState.Paused : MatchState.Playing);
    }
}
