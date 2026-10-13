using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// FASE 12 - Interfaz del partido (IMGUI, sin dependencias de prefabs):
    /// marcador con cuarto y relojes, ficha del jugador con SP y técnicas, minimapa, avisos,
    /// cinemática de técnicas, intro, descansos, pausa (Esc) y pantalla final con estadísticas.
    /// </summary>
    public class MatchUI : MonoBehaviour
    {
        // ---- Avisos estáticos (cualquier sistema puede llamar a MatchUI.Banner) ----
        private struct Note { public string text; public float until; }
        private static readonly List<Note> notes = new List<Note>();
        private static readonly List<Rect> blockRects = new List<Rect>();

        public static void Banner(string text, float seconds = 1.5f)
        {
            notes.Add(new Note { text = text, until = Time.unscaledTime + seconds });
            if (notes.Count > 4) notes.RemoveAt(0);
        }

        /// <summary>true si el punto (coordenadas de IMGUI, origen arriba-izquierda) está sobre un botón de la UI.</summary>
        public static bool IsOverUi(Vector2 guiPoint)
        {
            for (int i = 0; i < blockRects.Count; i++) if (blockRects[i].Contains(guiPoint)) return true;
            return false;
        }

        private MatchManager match;
        private MatchFlowSystem flow;
        private ShotSystem shot;
        private HumanInputSystem human;
        private TechniqueSystem tech;
        private StatsSystem stats;
        private readonly List<Rect> nextRects = new List<Rect>();
        private int lastHome, lastAway;
        private float scoreFlash;
        private TeamSide lastScorer;

        private void Awake() { notes.Clear(); blockRects.Clear(); }

        private void Update()
        {
            if (match == null) match = MatchManager.Instance;
            if (match == null) return;
            if (InputHelper.EscapeDown)
            {
                if (match.State == MatchState.Playing) match.Pause(true);
                else if (match.State == MatchState.Paused) match.Pause(false);
            }
        }

        private void Resolve()
        {
            if (match == null) match = MatchManager.Instance;
            if (flow == null) flow = FindFirstObjectByType<MatchFlowSystem>();
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
            if (human == null) human = FindFirstObjectByType<HumanInputSystem>();
            if (tech == null) tech = TechniqueSystem.Instance;
            if (stats == null) stats = StatsSystem.Instance;
        }

        private void OnGUI()
        {
            Resolve();
            if (match == null || flow == null || shot == null) return;
            nextRects.Clear();

            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS();

            DrawScoreboard(W, H, fs);
            DrawMinimap(W, H, fs);
            if (!shot.MenuOpen && !DuelSystem.Running) DrawPlayerCard(W, H, fs);
            DrawNotes(W, H, fs);
            DrawScoreFlash(W, H, fs);

            if (tech != null && tech.InCutscene) DrawCutscene(W, H, fs);
            if (match.State == MatchState.Intro) DrawIntro(W, H, fs);
            if (match.State == MatchState.Timeout) DrawBreak(W, H, fs);
            if (match.State == MatchState.Paused) DrawPause(W, H, fs);
            if (match.State == MatchState.Ended) DrawEnd(W, H, fs);

            blockRects.Clear();
            blockRects.AddRange(nextRects);
        }

        // ------------------------------------------------------------ Marcador
        private void DrawScoreboard(float W, float H, int fs)
        {
            var cfg = match.Config;
            string hs = cfg.homeTeam != null ? cfg.homeTeam.shortName : "LOC";
            string aws = cfg.awayTeam != null ? cfg.awayTeam.shortName : "VIS";
            Color hc = cfg.homeTeam != null ? cfg.homeTeam.primaryColor : Color.blue;
            Color ac = cfg.awayTeam != null ? cfg.awayTeam.primaryColor : Color.red;

            float w = Mathf.Min(W * 0.5f, fs * 24f), h = fs * 2.5f;
            var r = new Rect(W * 0.5f - w * 0.5f, 6, w, h);
            UiKit.Box(r, UiKit.Panel);
            UiKit.Box(new Rect(r.x, r.y, w * 0.06f, h), hc);
            UiKit.Box(new Rect(r.xMax - w * 0.06f, r.y, w * 0.06f, h), ac);
            UiKit.Outline(r, new Color(1, 1, 1, 0.25f), 2f);

            UiKit.Label(new Rect(r.x + w * 0.08f, r.y, w * 0.2f, h), hs, fs, Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(r.x + w * 0.24f, r.y, w * 0.12f, h), flow.HomeScore.ToString(), Mathf.RoundToInt(fs * 1.7f), new Color(1f, 0.92f, 0.3f), TextAnchor.MiddleCenter, true);

            string q = flow.IsOvertime ? "PRÓRROGA" : $"CUARTO {Mathf.Min(flow.Quarter, flow.TotalQuarters)}";
            UiKit.Label(new Rect(r.x + w * 0.38f, r.y + 2, w * 0.24f, h * 0.4f), q, Mathf.RoundToInt(fs * 0.75f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(r.x + w * 0.38f, r.y + h * 0.32f, w * 0.24f, h * 0.65f), UiKit.Clock(flow.ClockRemaining), Mathf.RoundToInt(fs * 1.3f), Color.white, TextAnchor.MiddleCenter, true);

            UiKit.Label(new Rect(r.x + w * 0.64f, r.y, w * 0.12f, h), flow.AwayScore.ToString(), Mathf.RoundToInt(fs * 1.7f), new Color(1f, 0.92f, 0.3f), TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(r.x + w * 0.72f, r.y, w * 0.2f, h), aws, fs, Color.white, TextAnchor.MiddleRight, true);

            // reloj de posesión
            float sc = Mathf.Max(0f, flow.ShotClock);
            var sr = new Rect(W * 0.5f - fs * 2f, r.yMax + 4, fs * 4f, fs * 1.5f);
            UiKit.Box(sr, UiKit.Panel);
            Color scc = sc < 5f ? UiKit.Bad : Color.white;
            UiKit.Label(sr, Mathf.CeilToInt(sc).ToString(), fs, scc, TextAnchor.MiddleCenter, true);

            if (shot.HomeScore != lastHome || shot.AwayScore != lastAway)
            {
                if (shot.HomeScore > lastHome) lastScorer = TeamSide.Home; else if (shot.AwayScore > lastAway) lastScorer = TeamSide.Away;
                if (shot.HomeScore + shot.AwayScore > lastHome + lastAway) scoreFlash = Time.unscaledTime + 1.6f;
                lastHome = shot.HomeScore; lastAway = shot.AwayScore;
            }
        }

        private void DrawScoreFlash(float W, float H, int fs)
        {
            if (Time.unscaledTime > scoreFlash) return;
            float a = Mathf.Clamp01((scoreFlash - Time.unscaledTime) / 0.6f);
            var c = UiKit.Accent; c.a = a;
            UiKit.Label(new Rect(0, H * 0.28f, W, fs * 3f), "¡CANASTA!", Mathf.RoundToInt(fs * 2.6f), c, TextAnchor.MiddleCenter, true);
        }

        // ------------------------------------------------------------ Minimapa
        private void DrawMinimap(float W, float H, int fs)
        {
            float mw = fs * 4.2f, mh = mw * (CourtGeometry.HalfLength / CourtGeometry.HalfWidth);
            var r = new Rect(W - mw - 12, fs * 1.5f + 6, mw, mh);
            UiKit.Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0, 0, 0, 0.55f));
            UiKit.Box(r, new Color(0.75f, 0.5f, 0.25f, 0.85f));
            UiKit.Outline(r, Color.white, 1.5f);
            UiKit.Box(new Rect(r.x, r.center.y - 0.5f, r.width, 1f), new Color(1, 1, 1, 0.7f));
            UiKit.Box(new Rect(r.center.x - r.width * 0.2f, r.y, r.width * 0.4f, r.height * 0.18f), new Color(0.6f, 0.25f, 0.15f, 0.7f));
            UiKit.Box(new Rect(r.center.x - r.width * 0.2f, r.yMax - r.height * 0.18f, r.width * 0.4f, r.height * 0.18f), new Color(0.6f, 0.25f, 0.15f, 0.7f));

            var cfg = match.Config;
            Color hc = cfg.homeTeam != null ? cfg.homeTeam.primaryColor : Color.blue;
            Color ac = cfg.awayTeam != null ? cfg.awayTeam.primaryColor : Color.red;
            if (cfg.homeTeam != null && cfg.awayTeam != null && Vector3.Distance(new Vector3(hc.r, hc.g, hc.b), new Vector3(ac.r, ac.g, ac.b)) < 0.45f)
                ac = cfg.awayTeam.secondaryColor;
            PlayerController sel = null;   // sin jugador seleccionado: el minimapa no resalta a nadie
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null) continue;
                Vector2 m = ToMap(r, p.Position);
                float s = p == sel ? 7f : 5f;
                if (p == sel) UiKit.Box(new Rect(m.x - s * 0.5f - 1.5f, m.y - s * 0.5f - 1.5f, s + 3f, s + 3f), Color.yellow);
                UiKit.Box(new Rect(m.x - s * 0.5f, m.y - s * 0.5f, s, s), p.Side == TeamSide.Home ? hc : ac);
            }
            var ball = FindFirstObjectByType<BallController>();
            if (ball != null)
            {
                Vector2 m = ToMap(r, ball.Position);
                UiKit.Box(new Rect(m.x - 2, m.y - 2, 4, 4), new Color(1f, 0.55f, 0.1f));
            }
        }

        private static Vector2 ToMap(Rect r, Vector2 world)
        {
            float nx = (world.x / CourtGeometry.HalfWidth) * 0.5f + 0.5f;
            float ny = (world.y / CourtGeometry.HalfLength) * 0.5f + 0.5f;
            return new Vector2(r.x + nx * r.width, r.yMax - ny * r.height);
        }

        // ------------------------------------------------------------ Ficha del jugador y técnicas
        private void DrawPlayerCard(float W, float H, int fs)
        {
            var p = human != null ? human.Selected : null;
            if (p == null) return;

            float w = fs * 15f, h = fs * 4.4f;
            var r = new Rect(10, H - h - fs * 4.6f, w, h);
            UiKit.Box(r, UiKit.Panel);
            UiKit.Box(new Rect(r.x, r.y, 5, r.height), UiKit.ElementColor(p.Data.element));
            UiKit.Label(new Rect(r.x + 12, r.y + 2, w - 16, fs * 1.4f), $"{p.Data.displayName}  <size={Mathf.RoundToInt(fs * 0.75f)}>Nv{p.Instance.level} · {UiKit.PositionName(p.Role)}</size>", fs, Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(r.x + 12, r.y + fs * 1.4f, w - 16, fs * 1.1f), UiKit.ElementName(p.Data.element), Mathf.RoundToInt(fs * 0.8f), UiKit.ElementColor(p.Data.element));

            UiKit.ElementIcon(new Rect(r.xMax - fs * 2.9f, r.y + fs * 0.25f, fs * 2.6f, fs * 2.6f), p.Data.element);

            float spNow = tech != null ? tech.GetSp(p) : 0f, spMax = tech != null ? tech.MaxSp(p) : 1f;
            UiKit.Label(new Rect(r.x + 12, r.y + fs * 2.5f, fs * 2f, fs * 1.1f), "SP", Mathf.RoundToInt(fs * 0.8f), Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Bar(new Rect(r.x + 12 + fs * 1.8f, r.y + fs * 2.75f, w - fs * 2.6f - 24, fs * 0.7f), spNow / spMax, new Color(0.3f, 0.75f, 1f));
            UiKit.Label(new Rect(r.x + 12, r.y + fs * 3.3f, w - 16, fs * 1.0f),
                $"Tiro {p.Stats.Attack:0}  Ctl {p.Stats.Control:0}  Def {p.Stats.Defense:0}  Vel {p.Stats.Speed:0}  Fís {p.Stats.Physical:0}  Energía {p.Stats.Energy * 100f:0}%", Mathf.RoundToInt(fs * 0.7f), new Color(1, 1, 1, 0.8f));
            nextRects.Add(r);

            // botones de técnica
            if (tech == null) return;
            var list = tech.Techniques(p);
            for (int i = 0; i < list.Count && i < 4; i++)
            {
                var tp = list[i];
                var br = new Rect(10 + i * (fs * 7.6f + 6), H - fs * 4.2f, fs * 7.6f, fs * 3.4f);
                bool can = tech.CanUse(p, tp, out string why);
                Color tint = Color.Lerp(UiKit.PanelLight, UiKit.ElementColor(tp.technique.element), can ? 0.5f : 0.12f);
                if (UiKit.Button(br, "", fs, can, tint)) tech.UseByIndex(p, i);
                UiKit.ElementIcon(new Rect(br.x + 3, br.y + 3, fs * 1.5f, fs * 1.5f), tp.technique.element, can ? 1f : 0.45f);
                UiKit.Label(new Rect(br.x + 4, br.y + 2, br.width - 8, fs * 1.5f), $"{i + 1}. {tp.technique.displayName}", Mathf.RoundToInt(fs * 0.85f), Color.white, TextAnchor.MiddleCenter, true);
                UiKit.Label(new Rect(br.x + 4, br.y + fs * 1.5f, br.width - 8, fs * 1.7f),
                    can ? $"{tp.technique.category} · {tp.technique.spCost} SP · {tp.Level}" : why, Mathf.RoundToInt(fs * 0.65f), new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, false, true);
                nextRects.Add(br);
            }
        }

        // ------------------------------------------------------------ Avisos
        private void DrawNotes(float W, float H, int fs)
        {
            notes.RemoveAll(n => Time.unscaledTime > n.until);
            float y = H * 0.18f;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                float a = Mathf.Clamp01((n.until - Time.unscaledTime) / 0.4f);
                var box = new Rect(W * 0.5f - fs * 11f, y, fs * 22f, fs * 1.7f);
                UiKit.Box(box, new Color(0.05f, 0.07f, 0.12f, 0.75f * a));
                var c = Color.white; c.a = a;
                UiKit.Label(box, n.text, fs, c, TextAnchor.MiddleCenter, true);
                y += fs * 1.9f;
            }
        }

        // ------------------------------------------------------------ Cinemática de técnica
        private void DrawCutscene(float W, float H, int fs)
        {
            var t = tech.CutTech.technique;
            float k = Mathf.Clamp01((Time.unscaledTime - tech.CutStart) / Mathf.Max(0.5f, t.cutsceneDuration));
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 4f));
            Color ec = t.element == Element.None ? t.cutsceneColor : UiKit.ElementColor(t.element);
            UiKit.Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.55f));
            float bandH = H * 0.26f;
            var band = new Rect(0, H * 0.5f - bandH * 0.5f, W, bandH);
            UiKit.Box(band, new Color(ec.r * 0.5f, ec.g * 0.5f, ec.b * 0.5f, 0.92f));
            UiKit.Box(new Rect(0, band.y - 6, W * slide, 6), ec);
            UiKit.Box(new Rect(W - W * slide, band.yMax, W * slide, 6), ec);

            float offs = (1f - slide) * W * 0.5f;
            UiKit.Label(new Rect(-offs, band.y + 6, W, fs * 1.6f), $"{tech.CutUser.Data.displayName}  ·  Nv{tech.CutTech.Level}", Mathf.RoundToInt(fs * 1.2f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(offs, band.y + fs * 1.8f, W, bandH * 0.5f), t.displayName.ToUpper(), Mathf.RoundToInt(fs * 2.6f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(0, band.yMax - fs * 2f, W, fs * 1.6f), $"{UiKit.ElementName(t.element)} · {t.category} · Potencia {tech.CutTech.Power:0}", fs, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------ Pantallas
        private void DrawIntro(float W, float H, int fs)
        {
            var cfg = match.Config;
            UiKit.Box(new Rect(0, 0, W, H), new Color(0, 0, 0.05f, 0.7f));
            string a = cfg.homeTeam != null ? cfg.homeTeam.displayName : "Local";
            string b = cfg.awayTeam != null ? cfg.awayTeam.displayName : "Visitante";
            UiKit.Label(new Rect(0, H * 0.22f, W, fs * 2f), cfg.title.ToUpper(), Mathf.RoundToInt(fs * 1.1f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(0, H * 0.32f, W, fs * 4f), $"{a}   VS   {b}", Mathf.RoundToInt(fs * 2.6f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(0, H * 0.5f, W, fs * 1.6f), $"Dificultad: {cfg.difficulty}   ·   {cfg.quarters} cuartos de {UiKit.Clock(cfg.quarterSeconds)}", fs, Color.white, TextAnchor.MiddleCenter);
            UiKit.Label(new Rect(0, H * 0.6f, W, fs * 4f),
                "Arrastra desde un jugador para dibujar su ruta (puedes mover varios a la vez)\nClic en un compañero: pase  ·  Clic en el campo: pase al aire  ·  Espacio dentro del área: tirar\nDuelo: Esquivar / Regate  vs  Robo / Carga  ·  Esc: pausa", Mathf.RoundToInt(fs * 0.85f), new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, false, true);
        }

        private void DrawBreak(float W, float H, int fs)
        {
            UiKit.Box(new Rect(0, H * 0.34f, W, H * 0.22f), new Color(0, 0, 0.05f, 0.8f));
            UiKit.Label(new Rect(0, H * 0.36f, W, fs * 3f), flow.BreakText, Mathf.RoundToInt(fs * 2.2f), Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Label(new Rect(0, H * 0.47f, W, fs * 1.6f), "Los equipos vuelven a sus posiciones...", fs, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
        }

        private void DrawPause(float W, float H, int fs)
        {
            UiKit.Box(new Rect(0, 0, W, H), new Color(0, 0, 0.05f, 0.65f));
            var p = new Rect(W * 0.35f, H * 0.28f, W * 0.3f, H * 0.42f);
            UiKit.Box(p, UiKit.Panel); UiKit.Outline(p, UiKit.Accent, 3f);
            UiKit.Label(new Rect(p.x, p.y + 8, p.width, fs * 2f), "PAUSA", Mathf.RoundToInt(fs * 1.6f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            float bh = fs * 2.2f;
            if (UiKit.Button(new Rect(p.x + 20, p.y + fs * 3.2f, p.width - 40, bh), "Continuar", fs)) match.Pause(false);
            if (UiKit.Button(new Rect(p.x + 20, p.y + fs * 6f, p.width - 40, bh), "Reiniciar partido", fs)) Restart();
            if (UiKit.Button(new Rect(p.x + 20, p.y + fs * 8.8f, p.width - 40, bh), "Abandonar", fs, true, new Color(0.45f, 0.18f, 0.18f))) Leave(false);
        }

        private void Restart()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) { GameManager.Instance.StartMatch(match.Config); }
            else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Match);
        }

        private void Leave(bool campaignResult)
        {
            Time.timeScale = 1f;
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.GoTo(match.Config.fromCampaign ? GameState.Overworld : GameState.MainMenu);
        }

        private void DrawEnd(float W, float H, int fs)
        {
            var res = flow.Result;
            UiKit.Box(new Rect(0, 0, W, H), new Color(0, 0, 0.05f, 0.8f));
            var p = new Rect(W * 0.16f, H * 0.08f, W * 0.68f, H * 0.84f);
            UiKit.Box(p, UiKit.Panel); UiKit.Outline(p, res.playerWon ? UiKit.Good : UiKit.Bad, 4f);
            UiKit.Label(new Rect(p.x, p.y + 8, p.width, fs * 3f), res.playerWon ? "¡VICTORIA!" : "DERROTA", Mathf.RoundToInt(fs * 2.6f), res.playerWon ? UiKit.Good : UiKit.Bad, TextAnchor.MiddleCenter, true);
            var cfg = match.Config;
            string a = cfg.homeTeam != null ? cfg.homeTeam.displayName : "Local";
            string b = cfg.awayTeam != null ? cfg.awayTeam.displayName : "Visitante";
            UiKit.Label(new Rect(p.x, p.y + fs * 3.2f, p.width, fs * 3f), $"{a}  {res.homeScore}  -  {res.awayScore}  {b}", Mathf.RoundToInt(fs * 1.6f), Color.white, TextAnchor.MiddleCenter, true);

            // Estadísticas por jugador
            float y = p.y + fs * 6.6f;
            UiKit.Label(new Rect(p.x + 20, y, p.width * 0.4f, fs * 1.2f), "Jugador", Mathf.RoundToInt(fs * 0.8f), UiKit.Accent, TextAnchor.MiddleLeft, true);
            string[] heads = { "PTS", "TIROS", "REB", "ROB", "TAP" };
            float cw = (p.width - 40 - p.width * 0.4f) / heads.Length;
            for (int i = 0; i < heads.Length; i++)
                UiKit.Label(new Rect(p.x + 20 + p.width * 0.4f + cw * i, y, cw, fs * 1.2f), heads[i], Mathf.RoundToInt(fs * 0.8f), UiKit.Accent, TextAnchor.MiddleCenter, true);
            y += fs * 1.3f;
            foreach (TeamSide side in new[] { TeamSide.Home, TeamSide.Away })
            {
                foreach (var pl in PlayerRegistry.All)
                {
                    if (pl == null || pl.Side != side || stats == null) continue;
                    var l = stats.Get(pl);
                    Color c = side == TeamSide.Home ? Color.white : new Color(1, 1, 1, 0.7f);
                    int f = Mathf.RoundToInt(fs * 0.8f);
                    UiKit.Label(new Rect(p.x + 20, y, p.width * 0.4f, fs * 1.0f), pl.Data.displayName, f, c);
                    string[] vals = { l.points.ToString(), $"{l.made}/{l.shots}", l.rebounds.ToString(), l.steals.ToString(), l.blocks.ToString() };
                    for (int i = 0; i < vals.Length; i++)
                        UiKit.Label(new Rect(p.x + 20 + p.width * 0.4f + cw * i, y, cw, fs * 1.0f), vals[i], f, c, TextAnchor.MiddleCenter);
                    y += fs * 1.0f;
                }
                y += fs * 0.4f;
            }

            // Recompensas (RPG)
            if (RpgState.LastReport.Count > 0)
            {
                y += fs * 0.2f;
                UiKit.Label(new Rect(p.x + 20, y, p.width - 40, fs * 1.2f), "RECOMPENSAS", Mathf.RoundToInt(fs * 0.85f), UiKit.Accent, TextAnchor.MiddleLeft, true);
                y += fs * 1.2f;
                foreach (var line in RpgState.LastReport)
                {
                    UiKit.Label(new Rect(p.x + 30, y, p.width - 60, fs * 0.95f), line, Mathf.RoundToInt(fs * 0.78f), Color.white);
                    y += fs * 0.95f;
                    if (y > p.yMax - fs * 3.6f) break;
                }
            }

            float bw = p.width * 0.3f, by = p.yMax - fs * 2.9f;
            if (UiKit.Button(new Rect(p.center.x - bw - 10, by, bw, fs * 2.2f), res.fromCampaign ? "Volver al mapa" : "Menú principal", fs)) Leave(true);
            if (!res.fromCampaign && UiKit.Button(new Rect(p.center.x + 10, by, bw, fs * 2.2f), "Revancha", fs, true, new Color(0.2f, 0.4f, 0.25f))) Restart();
        }
    }
}
