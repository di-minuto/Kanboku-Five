using System;

namespace HoopQuest.Core
{
    /// <summary>
    /// Bus de eventos global. Los sistemas NO se referencian entre sí para avisar de cosas:
    /// uno dispara el evento y quien le interese se suscribe (UI, sonido, estadísticas...).
    /// Regla: suscríbete en OnEnable y desuscríbete en OnDisable.
    /// Se irá ampliando fase a fase (ShotTaken, ReboundWon, TechniqueUsed...).
    /// </summary>
    public static class GameEvents
    {
        public static event Action<GameState> GameStateChanged;
        public static event Action<MatchState> MatchStateChanged;
        public static event Action<TeamSide, int> ScoreChanged;
        public static event Action<TeamSide> PossessionChanged;
        public static event Action<MatchResult> MatchFinished;

        public static void RaiseGameStateChanged(GameState s) => GameStateChanged?.Invoke(s);
        public static void RaiseMatchStateChanged(MatchState s) => MatchStateChanged?.Invoke(s);
        public static void RaiseScoreChanged(TeamSide side, int score) => ScoreChanged?.Invoke(side, score);
        public static void RaisePossessionChanged(TeamSide side) => PossessionChanged?.Invoke(side);
        public static void RaiseMatchFinished(MatchResult r) => MatchFinished?.Invoke(r);
    }
}
