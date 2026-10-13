using System;
using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Data;

namespace HoopQuest.Core
{
    /// <summary>
    /// FASE 14 - Estado del RPG: plantilla, alineación, niveles y XP, monedas, historia, banderas de misión
    /// y guardado (PlayerPrefs + JSON). También aplica las recompensas cuando termina un partido.
    /// </summary>
    public static class RpgState
    {
        // Legacy internal identifier: HoopQuest (clave de guardado; se mantiene para no perder partidas existentes)
        private const string Key = "HoopQuestSave_v1";
        /// <summary>Id del protagonista (Ryu Rubio). Las partidas antiguas guardaban "leo_marin" y se migran al cargar.</summary>
        public const string ProtagonistId = "ryu_rubio";
        private const string LegacyProtagonistId = "leo_marin";
        public const int MaxLevel = 30;

        [Serializable] private class TechSave { public string id; public int uses; }
        [Serializable] private class RosterSave { public string playerId; public int level; public int xp; public List<TechSave> techs = new List<TechSave>(); }
        [Serializable] private class SaveFile
        {
            public List<RosterSave> roster = new List<RosterSave>();
            public List<string> starters = new List<string>();
            public List<string> defeated = new List<string>();
            public List<string> flags = new List<string>();
            public int coins, step, difficulty;
            public float px, py;
            /// <summary>Etapa del prólogo (PrologueStage). 0 = sin datos: guardados antiguos = prólogo ya terminado.</summary>
            public int prologue;
        }

        public static readonly List<PlayerInstance> Roster = new List<PlayerInstance>();
        public static readonly List<string> StarterIds = new List<string>();
        public static readonly HashSet<string> Defeated = new HashSet<string>();
        public static readonly HashSet<string> Flags = new HashSet<string>();
        public static readonly List<string> LastReport = new List<string>();
        public static int Coins, Step;
        /// <summary>Etapa actual del prólogo en casa de Ryu. None = no hay prólogo en curso (o ya terminó).</summary>
        public static PrologueStage Prologue = PrologueStage.None;
        public static bool PrologueActive { get { return Prologue != PrologueStage.None; } }
        public static Vector2 ReturnPos = new Vector2(-1f, -1f);
        public static readonly List<string> PostMatchStory = new List<string>();
        public static bool Loaded;

        public static bool HasSave { get { return PlayerPrefs.HasKey(Key); } }
        public static bool Champion { get { return Defeated.Contains("riatu_kings"); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Loaded = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Hook()
        {
            GameEvents.MatchFinished -= OnMatchFinished;
            GameEvents.MatchFinished += OnMatchFinished;
        }

        // ------------------------------------------------------------ Partida nueva / guardado
        public static void NewGame()
        {
            Roster.Clear(); StarterIds.Clear(); Defeated.Clear(); Flags.Clear(); LastReport.Clear(); PostMatchStory.Clear();
            Coins = 0; Step = 0; ReturnPos = new Vector2(-1f, -1f);
            Prologue = PrologueStage.None;
            var db = GameDatabase.Instance;
            var aurora = db != null ? db.Team("aurora_high") : null;
            if (aurora != null)
                foreach (var pd in aurora.roster)
                    if (pd != null) { Roster.Add(new PlayerInstance(pd, 1)); if (StarterIds.Count < TeamData.Starters) StarterIds.Add(pd.id); }
            Loaded = true;
            Save();
        }

        public static void EnsureLoaded()
        {
            if (Loaded) return;
            if (HasSave) Load(); else NewGame();
        }

        /// <summary>Empieza el prólogo (se llama justo después de NewGame desde el menú principal).</summary>
        public static void BeginPrologue()
        {
            Prologue = PrologueStage.RyuSleeping;
            Save();
        }

        /// <summary>Cambia de etapa y guarda. Solo se llama al entrar en estados con control del jugador (ver PrologueStage.IsCheckpoint).</summary>
        public static void SetPrologue(PrologueStage stage)
        {
            Prologue = stage;
            Save();
        }

        public static void Save()
        {
            var f = new SaveFile { coins = Coins, step = Step, px = ReturnPos.x, py = ReturnPos.y, prologue = (int)Prologue };
            f.difficulty = GameManager.Instance != null ? (int)GameManager.Instance.Difficulty : 1;
            foreach (var p in Roster)
            {
                var r = new RosterSave { playerId = p.data.id, level = p.level, xp = p.xp };
                foreach (var t in p.techniques) r.techs.Add(new TechSave { id = t.technique.id, uses = t.uses });
                f.roster.Add(r);
            }
            f.starters.AddRange(StarterIds);
            f.defeated.AddRange(Defeated);
            f.flags.AddRange(Flags);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(f));
            PlayerPrefs.Save();
        }

        public static void Load()
        {
            var db = GameDatabase.Instance;
            if (db == null || !HasSave) { NewGame(); return; }
            var f = JsonUtility.FromJson<SaveFile>(PlayerPrefs.GetString(Key));
            Roster.Clear(); StarterIds.Clear(); Defeated.Clear(); Flags.Clear();
            foreach (var r in f.roster)
            {
                string pid = r.playerId == LegacyProtagonistId && !f.roster.Exists(x => x.playerId == ProtagonistId) ? ProtagonistId : r.playerId;
                var pd = db.Player(pid);
                if (pd == null) continue;
                var inst = new PlayerInstance(pd, Mathf.Max(1, r.level)) { xp = r.xp };
                foreach (var ts in r.techs)
                {
                    var tp = inst.techniques.Find(t => t.technique != null && t.technique.id == ts.id);
                    if (tp != null) tp.uses = ts.uses;
                }
                Roster.Add(inst);
            }
            foreach (var s0 in f.starters)
            {
                string s = s0 == LegacyProtagonistId && Roster.Exists(p => p.data.id == ProtagonistId) ? ProtagonistId : s0;
                if (Roster.Exists(p => p.data.id == s) && !StarterIds.Contains(s)) StarterIds.Add(s);
            }
            FixStarters();
            foreach (var d in f.defeated) Defeated.Add(d);
            foreach (var fl in f.flags) Flags.Add(fl);
            Coins = f.coins; Step = f.step;
            Prologue = Enum.IsDefined(typeof(PrologueStage), f.prologue) ? (PrologueStage)f.prologue : PrologueStage.None;
            ReturnPos = new Vector2(f.px, f.py);
            if (GameManager.Instance != null) GameManager.Instance.Difficulty = (Difficulty)Mathf.Clamp(f.difficulty, 0, 2);
            Loaded = true;
        }

        public static void DeleteSave() { PlayerPrefs.DeleteKey(Key); Loaded = false; }

        /// <summary>Garantiza exactamente 5 titulares válidos.</summary>
        public static void FixStarters()
        {
            StarterIds.RemoveAll(id => !Roster.Exists(p => p.data.id == id));
            foreach (var p in Roster)
            {
                if (StarterIds.Count >= TeamData.Starters) break;
                if (!StarterIds.Contains(p.data.id)) StarterIds.Add(p.data.id);
            }
            while (StarterIds.Count > TeamData.Starters) StarterIds.RemoveAt(StarterIds.Count - 1);
        }

        public static PlayerInstance Get(string id) { return Roster.Find(p => p.data.id == id); }

        public static List<PlayerInstance> Starters()
        {
            FixStarters();
            var list = new List<PlayerInstance>();
            foreach (var id in StarterIds) { var p = Get(id); if (p != null) list.Add(p); }
            return list;
        }

        public static int LeaderLevel { get { var p = Get(ProtagonistId); return p != null ? p.level : 1; } }

        public static int AverageStarterLevel()
        {
            var s = Starters();
            if (s.Count == 0) return 1;
            int sum = 0; foreach (var p in s) sum += p.level;
            return Mathf.Max(1, Mathf.RoundToInt((float)sum / s.Count));
        }

        // ------------------------------------------------------------ Reclutamiento
        public static bool IsRecruited(PlayerData pd) { return Roster.Exists(p => p.data == pd); }

        public static bool CanRecruit(PlayerData pd, out string why)
        {
            why = "";
            if (Roster.Count >= TeamData.MaxRoster) { why = "Tu plantilla está llena."; return false; }
            var db = GameDatabase.Instance;
            switch (pd.recruitMethod)
            {
                case RecruitMethod.Talk: return true;
                case RecruitMethod.WinMatch:
                case RecruitMethod.DefeatTeam:
                {
                    var team = db != null ? db.Team(pd.recruitParam) : null;
                    string n = team != null ? team.displayName : pd.recruitParam;
                    if (Defeated.Contains(pd.recruitParam)) return true;
                    why = $"Solo jugaré contigo si derrotas a {n} en la Copa.";
                    return false;
                }
                case RecruitMethod.CompleteQuest:
                case RecruitMethod.FindItem:
                    if (Flags.Contains(pd.recruitParam)) return true;
                    why = pd.recruitMethod == RecruitMethod.FindItem
                        ? "Perdí algo importante por la ciudad... si lo encuentras, me uno a ti."
                        : "Antes tienes que hacerme un favor: recorre la ciudad y encuentra lo que perdí.";
                    return false;
                case RecruitMethod.ReachLevel:
                {
                    int need; int.TryParse(pd.recruitParam, out need);
                    if (LeaderLevel >= need) return true;
                    why = $"Vuelve cuando Ryu sea nivel {need} (ahora {LeaderLevel}).";
                    return false;
                }
            }
            return true;
        }

        public static bool Recruit(PlayerData pd)
        {
            if (IsRecruited(pd) || !CanRecruit(pd, out _)) return false;
            int lvl = Mathf.Max(1, AverageStarterLevel() - 1);
            Roster.Add(new PlayerInstance(pd, lvl));
            Save();
            return true;
        }

        // ------------------------------------------------------------ XP y niveles
        public static int XpNeeded(int level) { return 40 + level * 30; }

        private static void AddXp(PlayerInstance p, int xp, List<string> report)
        {
            if (p.level >= MaxLevel) return;
            p.xp += xp;
            while (p.level < MaxLevel && p.xp >= XpNeeded(p.level))
            {
                p.xp -= XpNeeded(p.level);
                p.level++;
                var known = new HashSet<TechniqueData>();
                foreach (var t in p.techniques) known.Add(t.technique);
                p.RefreshTechniques();
                report.Add($"{p.data.displayName} sube a nivel {p.level}");
                foreach (var t in p.techniques)
                    if (!known.Contains(t.technique)) report.Add($"   ¡aprende {t.technique.displayName}!");
            }
        }

        // ------------------------------------------------------------ Fin de partido
        private static void OnMatchFinished(MatchResult r)
        {
            LastReport.Clear();
            PostMatchStory.Clear();
            if (!r.fromCampaign) return;
            EnsureLoaded();

            int xp = r.playerWon ? r.rewardXp : Mathf.RoundToInt(r.rewardXp * 0.35f);
            int coins = r.playerWon ? r.rewardCoins : Mathf.RoundToInt(r.rewardCoins * 0.2f);
            bool first = false;

            if (r.playerWon)
            {
                first = !Defeated.Contains(r.opponentId);
                if (first)
                {
                    Defeated.Add(r.opponentId);
                    int idx = System.Array.FindIndex(Story.Rivals, x => x.teamId == r.opponentId);
                    if (idx >= 0)
                    {
                        Step = Mathf.Max(Step, idx + 1);
                        PostMatchStory.Add(Story.Rivals[idx].win);
                    }
                }
                else { xp = Mathf.RoundToInt(xp * 0.5f); coins = Mathf.RoundToInt(coins * 0.5f); }
            }
            else
            {
                int idx = System.Array.FindIndex(Story.Rivals, x => x.teamId == r.opponentId);
                if (idx >= 0) PostMatchStory.Add(Story.Rivals[idx].lose);
            }

            Coins += coins;
            LastReport.Add(r.playerWon ? (first ? "¡Primera victoria contra este rival!" : "Revancha ganada") : "Derrota: experiencia reducida");
            LastReport.Add($"+{xp} XP (titulares)   +{coins} monedas");
            var starters = Starters();
            foreach (var p in Roster)
            {
                int gain = starters.Contains(p) ? xp : xp / 2;
                AddXp(p, gain, LastReport);
            }
            if (r.playerWon && Champion && first) PostMatchStory.AddRange(Story.Epilogue);
            Save();
        }
    }
}
