using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoopQuest.Core
{
    /// <summary>
    /// Singleton persistente. Guarda el estado global (en qué pantalla estamos, dificultad,
    /// partido pendiente, último resultado) y cambia de escena.
    /// Se crea AUTOMÁTICAMENTE antes de cargar cualquier escena, así puedes dar Play
    /// desde la escena que quieras sin pasar por Boot.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Boot;
        public Difficulty Difficulty = Difficulty.Normal;

        /// <summary>Partido preparado para la escena Match (null si no hay ninguno).</summary>
        public MatchConfig PendingMatch { get; private set; }
        public MatchResult? LastResult { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            var go = new GameObject("[GameManager]");
            go.AddComponent<GameManager>();
#if UNITY_EDITOR
            go.AddComponent<DevSceneSwitcher>();
#endif
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // Si empiezas Play directamente en una escena, el estado se sincroniza con ella.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (GameState s in System.Enum.GetValues(typeof(GameState)))
            {
                if (SceneNames.For(s) == scene.name) { SetState(s); return; }
            }
        }

        public void SetState(GameState newState)
        {
            if (State == newState) return;
            State = newState;
            Debug.Log($"[GameManager] Estado -> {State}");
            GameEvents.RaiseGameStateChanged(State);
        }

        /// <summary>Cambia de pantalla (carga la escena correspondiente).</summary>
        public void GoTo(GameState state)
        {
            SetState(state);
            SceneManager.LoadScene(SceneNames.For(state));
        }

        public void StartMatch(MatchConfig config)
        {
            PendingMatch = config;
            LastResult = null;
            GoTo(GameState.Match);
        }

        public void FinishMatch(MatchResult result)
        {
            LastResult = result;
            PendingMatch = null;
            GameEvents.RaiseMatchFinished(result);
        }
    }
}
