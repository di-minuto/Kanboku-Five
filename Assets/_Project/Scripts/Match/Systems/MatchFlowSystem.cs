using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// FASE 9 y 13 - Reloj, marcador, cuartos y flujo del partido.
    ///  - Reloj de cuarto y reloj de posesión (24s reducidos). Si se agota la posesión: pérdida.
    ///  - Balón fuera de banda: saque del rival.
    ///  - Tras canasta: los equipos vuelven a su posición y saca el rival.
    ///  - Intro, descanso entre cuartos, prórroga si hay empate, final y resultado.
    /// </summary>
    public class MatchFlowSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 22;

        [Header("Relojes (segundos de juego)")]
        public float shotClockSeconds = 20f;
        public float reboundShotClock = 12f;
        public float overtimeSeconds = 30f;

        private MatchManager match;
        private BallController ball;
        private PossessionManager possession;
        private ShotSystem shot;
        private PassSystem pass;
        private TeamManager[] teams;

        private float introEnd, breakEnd;
        private bool started, ending;
        private bool pendingQuarterEnd;

        public int Quarter { get; private set; } = 1;
        public int TotalQuarters { get; private set; } = 4;
        public bool IsOvertime => Quarter > TotalQuarters;
        public float ClockRemaining { get; private set; }
        public float ShotClock { get; private set; }
        public bool Finished { get; private set; }
        public MatchResult Result { get; private set; }
        public string BreakText { get; private set; } = "";
        public int HomeScore => shot != null ? shot.HomeScore : 0;
        public int AwayScore => shot != null ? shot.AwayScore : 0;
        public int[] QuarterHome = new int[12], QuarterAway = new int[12];

        public void Initialize(MatchManager m)
        {
            match = m;
            TotalQuarters = Mathf.Max(1, m.Config.quarters);
            ClockRemaining = m.Config.quarterSeconds;
            ShotClock = shotClockSeconds;
            introEnd = Time.unscaledTime + 3.2f;
            GameEvents.PossessionChanged += OnPossessionChanged;
        }

        private void OnDestroy()
        {
            GameEvents.PossessionChanged -= OnPossessionChanged;
            if (ball != null) ball.WentOutOfBounds -= OnOut;
        }

        private void Resolve()
        {
            if (ball == null)
            {
                ball = FindFirstObjectByType<BallController>();
                if (ball != null) ball.WentOutOfBounds += OnOut;
            }
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
            if (pass == null) pass = FindFirstObjectByType<PassSystem>();
            if (teams == null || teams.Length == 0) teams = FindObjectsByType<TeamManager>(FindObjectsSortMode.None);
        }

        private void OnPossessionChanged(TeamSide side) { ShotClock = shotClockSeconds; }

        public void ResetShotClock(float s) { ShotClock = s; }

        public void OnRebound(bool offensive) { ShotClock = offensive ? reboundShotClock : shotClockSeconds; }

        // ------------------------------------------------------------ Estados fuera de juego (intro, descansos, fin)
        private void Update()
        {
            if (match == null) return;
            if (match.State == MatchState.Intro && Time.unscaledTime >= introEnd)
                match.SetState(MatchState.Playing);
            else if (match.State == MatchState.Timeout && Time.unscaledTime >= breakEnd)
                StartQuarter();
        }

        // ------------------------------------------------------------ Tick (solo en Playing)
        public void Tick(float dt)
        {
            Resolve();
            if (ball == null || possession == null || shot == null || Finished) return;
            if (!started) { started = true; }

            bool busy = shot.IsShotInFlight || (pass != null && pass.IsPassInFlight);
            ClockRemaining -= dt;
            if (possession.Holder != null && !busy) ShotClock -= dt;

            if (ShotClock <= 0f && possession.Holder != null && !busy)
            {
                var holder = possession.Holder;
                MatchUI.Banner("¡Violación de reloj de posesión!", 1.8f);
                Inbound(Other(holder.Side), holder.Position);
                return;
            }

            if (ClockRemaining <= 0f)
            {
                ClockRemaining = 0f;
                if (!busy && !ending) EndQuarter();
            }
        }

        private static TeamSide Other(TeamSide s) { return s == TeamSide.Home ? TeamSide.Away : TeamSide.Home; }

        // ------------------------------------------------------------ Saques
        private void OnOut(Vector2 outPos)
        {
            if (match == null || match.State != MatchState.Playing || Finished) return;
            var last = ball.LastHolder;
            TeamSide receiver = last != null ? Other(last.Side) : TeamSide.Home;
            MatchUI.Banner("Fuera de banda", 1.3f);
            Sfx.Play("whistle", 0.6f, 0.03f);
            Vector2 spot = new Vector2(Mathf.Clamp(outPos.x, -CourtGeometry.HalfWidth + 0.8f, CourtGeometry.HalfWidth - 0.8f),
                                       Mathf.Clamp(outPos.y, -CourtGeometry.HalfLength + 1.5f, CourtGeometry.HalfLength - 1.5f));
            Inbound(receiver, spot);
        }

        /// <summary>Saque desde un punto: el jugador más cercano del equipo que saca recibe el balón allí.</summary>
        public void Inbound(TeamSide receiver, Vector2 spot)
        {
            PlayerController taker = null; float bd = float.MaxValue;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || p.Side != receiver) continue;
                float d = Vector2.Distance(p.Position, spot);
                if (d < bd) { bd = d; taker = p; }
            }
            if (taker == null) return;
            taker.Teleport(spot);
            ball.Place(spot, 0f);
            possession.GiveBall(taker);
            ShotClock = shotClockSeconds;
        }

        /// <summary>Tras una canasta: formación inicial y saca el equipo que la recibió.</summary>
        public void AfterBasket(TeamSide scorer)
        {
            Resolve();
            if (Finished) return;
            ResetFormations();
            var pg = PlayerRegistry.Playmaker(Other(scorer));
            if (pg != null) possession.GiveBall(pg);
            ShotClock = shotClockSeconds;
        }

        private void ResetFormations()
        {
            if (teams == null || teams.Length == 0) teams = FindObjectsByType<TeamManager>(FindObjectsSortMode.None);
            foreach (var t in teams) t.ResetFormation();
        }

        // ------------------------------------------------------------ Cuartos
        private void EndQuarter()
        {
            ending = true;
            Sfx.Play("whistle", 0.9f, 0.02f);
            int q = Mathf.Clamp(Quarter - 1, 0, QuarterHome.Length - 1);
            QuarterHome[q] = HomeScore; QuarterAway[q] = AwayScore;

            bool lastRegular = Quarter >= TotalQuarters;
            if (lastRegular && HomeScore != AwayScore) { Finish(); return; }

            BreakText = lastRegular
                ? $"¡EMPATE {HomeScore}-{AwayScore}! Prórroga"
                : $"FIN DEL CUARTO {Quarter}   {HomeScore} - {AwayScore}";
            Quarter++;
            match.SetState(MatchState.Timeout);
            breakEnd = Time.unscaledTime + 3f;
        }

        private void StartQuarter()
        {
            ending = false;
            ClockRemaining = IsOvertime ? overtimeSeconds : match.Config.quarterSeconds;
            ShotClock = shotClockSeconds;
            ResetFormations();
            // Los cuartos pares saca el visitante, los impares el local (alternancia).
            var side = (Quarter % 2 == 1) ? TeamSide.Home : TeamSide.Away;
            var pg = PlayerRegistry.Playmaker(side);
            if (pg != null) { ball.Place(pg.Position, 0f); possession.GiveBall(pg); }
            match.SetState(MatchState.Playing);
            Sfx.Play("whistle", 0.8f, 0.02f);
        }

        private void Finish()
        {
            Finished = true;
            var cfg = match.Config;
            bool homeWon = HomeScore > AwayScore;
            bool playerHome = cfg.playerControlsHome;
            Result = new MatchResult
            {
                winner = homeWon ? TeamSide.Home : TeamSide.Away,
                homeScore = HomeScore,
                awayScore = AwayScore,
                playerWon = homeWon == playerHome,
                opponentId = cfg.opponentId,
                rewardXp = cfg.rewardXp,
                rewardCoins = cfg.rewardCoins,
                fromCampaign = cfg.fromCampaign
            };
            match.SetState(MatchState.Ended);
            if (GameManager.Instance != null) GameManager.Instance.FinishMatch(Result);
        }
    }
}
