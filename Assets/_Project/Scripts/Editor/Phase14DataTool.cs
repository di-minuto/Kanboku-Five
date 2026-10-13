#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>
    /// Menú Kanboku Five/13: crea el mundo RPG (3 equipos rivales más, jugadores fichables, técnicas nuevas y la GameDatabase).
    /// Menú Kanboku Five/14: monta TODAS las escenas de las fases 8-14 (sistemas del partido, menú, mapa y plantilla).
    /// </summary>
    public static class Phase14DataTool
    {
        private const string Root = "Assets/_Project";

        // ------------------------------------------------------------------ 13. DATOS
        [MenuItem("Kanboku Five/13 - Create RPG World Data (teams, players, techniques, database)")]
        public static void CreateWorldData()
        {
            if (AssetDatabase.LoadAssetAtPath<PlayerData>($"{Root}/Data/Players/Player_ryu_rubio.asset") == null)
                ProjectSetupTool.CreateSampleData();
            foreach (var f in new[] { "Data/Players", "Data/Teams", "Data/Techniques", "Resources" })
                if (!AssetDatabase.IsValidFolder($"{Root}/{f}")) Directory.CreateDirectory($"{Application.dataPath}/_Project/{f}");
            AssetDatabase.Refresh();

            TechniqueData Tq(string id) => AssetDatabase.LoadAssetAtPath<TechniqueData>($"{Root}/Data/Techniques/Tech_{id}.asset");

            // ---- Técnicas nuevas ----
            var blaze  = Tech("blaze_step",  "Blaze Step",  TechniqueCategory.Dribble,  Element.Fire,  100, 25, ShotType.Special, "Un cambio de dirección envuelto en llamas.");
            var tidal  = Tech("tidal_wall",  "Tidal Wall",  TechniqueCategory.Defense,  Element.Water, 100, 30, ShotType.Special, "Una ola defensiva que corta el paso.");
            var rally  = Tech("rally_cry",   "Rally Cry",   TechniqueCategory.TeamBuff, Element.None,   60, 35, ShotType.Special, "Un grito que acelera a todo el equipo.");
            var skyhk  = Tech("sky_hook",    "Sky Hook",    TechniqueCategory.Shot,     Element.Lightning,  105, 30, ShotType.Special, "Un gancho que flota en el viento.");
            var meteor = Tq("meteor_dunk"); var phantom = Tq("phantom_crossover"); var thunder = Tq("thunder_block");
            var cyclone = Tq("cyclone_pass"); var gravity = Tq("gravity_shot"); var shadow = Tq("shadow_steal");

            // Ryu también aprende Rally Cry a nivel 8 (recompensa de progresión)
            var ryu = AssetDatabase.LoadAssetAtPath<PlayerData>($"{Root}/Data/Players/Player_ryu_rubio.asset");
            if (ryu != null && !ryu.learnset.Exists(u => u.technique == rally)) { ryu.learnset.Add(new TechniqueUnlock { technique = rally, level = 8 }); EditorUtility.SetDirty(ryu); }
            var nico = AssetDatabase.LoadAssetAtPath<PlayerData>($"{Root}/Data/Players/Player_nico_vega.asset");
            if (nico != null && !nico.learnset.Exists(u => u.technique == skyhk)) { nico.learnset.Add(new TechniqueUnlock { technique = skyhk, level = 6 }); EditorUtility.SetDirty(nico); }

            // ---- Equipos rivales ----
            var ember = Team("ember_academy", "Ember Academy", "EMB", new Color(0.86f, 0.22f, 0.12f), new Color(1f, 0.75f, 0.2f), TeamStyle.Fast, DefensiveFormation.ManToMan, TeamStrategy.FastBreak,
                "Corren, tiran y celebran. El equipo del Fuego.",
                P("kaito_ardent", "Kaito Ardent", PlayerPosition.PG, 181, Element.Fire, Rarity.Rare, Personality.Fiery, 1.02f, 0, (blaze, 1), (meteor, 5)),
                P("rex_cinder", "Rex Cinder", PlayerPosition.SG, 186, Element.Fire, Rarity.Uncommon, Personality.Proud, 1.0f, 1),
                P("mira_flare", "Mira Flare", PlayerPosition.SF, 190, Element.Lightning, Rarity.Uncommon, Personality.Cheerful, 1.0f, 2, (skyhk, 4)),
                P("bram_ashford", "Bram Ashford", PlayerPosition.PF, 199, Element.Earth, Rarity.Common, Personality.Loyal, 0.98f, 3),
                P("tor_magma", "Tor Magma", PlayerPosition.C, 209, Element.Fire, Rarity.Rare, Personality.Fiery, 1.0f, 4, (thunder, 4)));

            var tide = Team("tidecrest", "Tidecrest Institute", "TDC", new Color(0.10f, 0.55f, 0.70f), new Color(0.90f, 0.97f, 1f), TeamStyle.Technical, DefensiveFormation.Zone23, TeamStrategy.Balanced,
                "Pases fluidos y defensa que se adapta. El equipo del Agua.",
                P("nerea_marlow", "Nerea Marlow", PlayerPosition.PG, 176, Element.Water, Rarity.Rare, Personality.Calm, 1.04f, 5, (shadow, 1), (tidal, 4)),
                P("coral_vance", "Coral Vance", PlayerPosition.SG, 183, Element.Water, Rarity.Uncommon, Personality.Cheerful, 1.0f, 6),
                P("finn_tidewell", "Finn Tidewell", PlayerPosition.SF, 191, Element.Water, Rarity.Common, Personality.Calm, 1.0f, 7, (cyclone, 3)),
                P("bo_brine", "Bo Brine", PlayerPosition.PF, 198, Element.Earth, Rarity.Common, Personality.Shy, 0.98f, 8),
                P("dorian_reef", "Dorian Reef", PlayerPosition.C, 210, Element.Water, Rarity.Uncommon, Personality.Proud, 1.0f, 9, (thunder, 5)));

            var gale = Team("gale_point", "Gale Point", "GAL", new Color(0.35f, 0.75f, 0.55f), new Color(0.95f, 0.98f, 0.9f), TeamStyle.ThreePoint, DefensiveFormation.FullCourtPress, TeamStrategy.PerimeterShooting,
                "Velocidad pura y triples. El equipo del Viento.",
                P("aiko_storm", "Aiko Storm", PlayerPosition.PG, 175, Element.Lightning, Rarity.Rare, Personality.Cheerful, 1.05f, 10, (phantom, 1), (skyhk, 3)),
                P("zephyr_lane", "Zephyr Lane", PlayerPosition.SG, 185, Element.Lightning, Rarity.Rare, Personality.Fiery, 1.03f, 11, (skyhk, 2)),
                P("sora_vento", "Sora Vento", PlayerPosition.SF, 192, Element.Lightning, Rarity.Uncommon, Personality.Calm, 1.0f, 12),
                P("ludo_breeze", "Ludo Breeze", PlayerPosition.PF, 199, Element.Fire, Rarity.Common, Personality.Loyal, 1.0f, 13),
                P("gust_harlow", "Gust Harlow", PlayerPosition.C, 211, Element.Earth, Rarity.Uncommon, Personality.Shy, 1.0f, 14, (thunder, 6)));

            var kings = Team("riatu_kings", "Riatu Kings", "KNG", new Color(0.55f, 0.20f, 0.65f), new Color(1f, 0.85f, 0.25f), TeamStyle.Balanced, DefensiveFormation.ManToMan, TeamStrategy.Balanced,
                "Los campeones vigentes. Dominan los cuatro elementos.",
                P("damian_rey", "Damián Rey", PlayerPosition.PG, 184, Element.Fire, Rarity.Legendary, Personality.Proud, 1.08f, 15, (meteor, 1), (blaze, 1), (rally, 1)),
                P("isla_crown", "Isla Crown", PlayerPosition.SG, 187, Element.Water, Rarity.Epic, Personality.Calm, 1.06f, 16, (tidal, 1), (shadow, 1)),
                P("kane_zenith", "Kane Zenith", PlayerPosition.SF, 195, Element.Lightning, Rarity.Epic, Personality.Fiery, 1.06f, 17, (skyhk, 1), (cyclone, 1)),
                P("orso_stone", "Orso Stone", PlayerPosition.PF, 202, Element.Earth, Rarity.Epic, Personality.Loyal, 1.05f, 18, (gravity, 1), (thunder, 1)),
                P("magnus_rex", "Magnus Rex", PlayerPosition.C, 214, Element.Earth, Rarity.Legendary, Personality.Proud, 1.08f, 19, (thunder, 1), (gravity, 1)));

            // ---- Jugadores fichables ----
            F("kai_mendes", "Kai Mendes", PlayerPosition.SG, 183, Element.Lightning, Rarity.Uncommon, Personality.Cheerful, 0.98f, 20, RecruitMethod.Talk, "", "¡Eh, capitán! Llevo semanas tirando triples sola en esta cancha. Si necesitas una escolta, aquí estoy.", (skyhk, 3));
            F("sara_lund", "Sara Lund", PlayerPosition.PF, 196, Element.Earth, Rarity.Uncommon, Personality.Loyal, 1.0f, 21, RecruitMethod.WinMatch, "bulwark_tech", "Soy de las que no se mueven de debajo del aro. Si le ganas a Bulwark, me apunto.", (gravity, 3));
            F("rin_okabe", "Rin Okabe", PlayerPosition.PG, 173, Element.Water, Rarity.Rare, Personality.Shy, 1.0f, 22, RecruitMethod.CompleteQuest, "found_wristband", "Perdí mi muñequera de la suerte por el este de la ciudad... sin ella no juego.", (tidal, 2), (shadow, 4));
            F("tobias_ruiz", "Tobías Ruiz", PlayerPosition.C, 207, Element.Earth, Rarity.Rare, Personality.Calm, 1.02f, 23, RecruitMethod.ReachLevel, "4", "Solo juego con quien me demuestre que sabe lo que hace. Vuelve cuando Ryu tenga nivel 4.", (thunder, 3));
            F("elena_costa", "Elena Costa", PlayerPosition.SF, 189, Element.Fire, Rarity.Rare, Personality.Fiery, 1.02f, 24, RecruitMethod.DefeatTeam, "ember_academy", "Quiero jugar contra los mejores. Derrota a Ember Academy y seré tu alero.", (blaze, 4));
            F("mateo_blanco", "Mateo Blanco", PlayerPosition.SG, 185, Element.Water, Rarity.Uncommon, Personality.Cheerful, 0.98f, 25, RecruitMethod.FindItem, "found_lost_ball", "¡Se me perdió el balón de mi hermano pequeño por el barrio! Si lo encuentras, te lo agradezco jugando.", (cyclone, 5));

            AssetDatabase.SaveAssets();

            // ---- Base de datos ----
            var db = CreateOrLoad<GameDatabase>($"{Root}/Resources/GameDatabase.asset");
            db.players.Clear(); db.teams.Clear(); db.techniques.Clear();
            foreach (var g in AssetDatabase.FindAssets("t:PlayerData", new[] { $"{Root}/Data" })) db.players.Add(AssetDatabase.LoadAssetAtPath<PlayerData>(AssetDatabase.GUIDToAssetPath(g)));
            foreach (var g in AssetDatabase.FindAssets("t:TeamData", new[] { $"{Root}/Data" })) db.teams.Add(AssetDatabase.LoadAssetAtPath<TeamData>(AssetDatabase.GUIDToAssetPath(g)));
            foreach (var g in AssetDatabase.FindAssets("t:TechniqueData", new[] { $"{Root}/Data" })) db.techniques.Add(AssetDatabase.LoadAssetAtPath<TechniqueData>(AssetDatabase.GUIDToAssetPath(g)));
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Kanboku Five] Mundo RPG creado: {db.teams.Count} equipos, {db.players.Count} jugadores, {db.techniques.Count} técnicas (GameDatabase en Resources).");
        }

        // ------------------------------------------------------------------ 14. ESCENAS
        [MenuItem("Kanboku Five/14 - Setup Phases 8-14 in All Scenes")]
        public static void SetupAllScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // ---- Match ----
            var match = EditorSceneManager.OpenScene($"{Root}/Scenes/Match.unity");
            var systems = GameObject.Find("Systems");
            AddSystem<ReboundSystem>(systems, "ReboundSystem");
            AddSystem<DuelSystem>(systems, "DuelSystem");
            AddSystem<TechniqueSystem>(systems, "TechniqueSystem");
            AddSystem<StatsSystem>(systems, "StatsSystem");
            AddSystem<MatchFlowSystem>(systems, "MatchFlowSystem");
            var ui = GameObject.Find("MatchUI");
            if (ui == null) ui = new GameObject("MatchUI");
            if (!ui.TryGetComponent(out MatchUI _)) ui.AddComponent<MatchUI>();
            EditorSceneManager.MarkSceneDirty(match);
            EditorSceneManager.SaveScene(match);

            // ---- Menú, Mapa, Plantilla ----
            AttachTo<MainMenuScreen>($"{Root}/Scenes/MainMenu.unity", "MainMenuUI");
            AttachTo<OverworldController>($"{Root}/Scenes/Overworld.unity", "Grid_Map");
            AttachTo<LineupScreen>($"{Root}/Scenes/TeamManagement.unity", "LineupUI");

            EditorSceneManager.OpenScene($"{Root}/Scenes/Boot.unity");
            Debug.Log("[Kanboku Five] Fases 8-14 montadas en todas las escenas. Abre la escena Boot y pulsa Play.");
        }

        private static void AddSystem<T>(GameObject parent, string name) where T : Component
        {
            var go = GameObject.Find(name);
            if (go == null) { go = new GameObject(name); if (parent != null) go.transform.SetParent(parent.transform, false); }
            if (!go.TryGetComponent(out T _)) go.AddComponent<T>();
        }

        private static void AttachTo<T>(string scenePath, string objectName) where T : Component
        {
            var scene = EditorSceneManager.OpenScene(scenePath);
            var go = GameObject.Find(objectName);
            if (go == null) go = new GameObject(objectName);
            if (!go.TryGetComponent(out T _)) go.AddComponent<T>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ------------------------------------------------------------------ helpers de datos
        private static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var so = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(so, path);
            return so;
        }

        private static TechniqueData Tech(string id, string name, TechniqueCategory cat, Element el, int power, int sp, ShotType st, string desc)
        {
            var t = CreateOrLoad<TechniqueData>($"{Root}/Data/Techniques/Tech_{id}.asset");
            t.id = id; t.displayName = name; t.category = cat; t.element = el; t.power = power; t.spCost = sp; t.shotType = st;
            t.description = desc; t.animationKey = id;
            EditorUtility.SetDirty(t);
            return t;
        }

        private static readonly float[][] Template =
        {   //        hp   sp  spd  str  dri  pas  sht  def  stl  blk  jmp  sta
            new[] {  90f, 50f, 74f, 58f, 74f, 72f, 62f, 58f, 64f, 32f, 58f, 72f },   // PG
            new[] {  88f, 45f, 70f, 58f, 64f, 60f, 74f, 52f, 56f, 36f, 62f, 70f },   // SG
            new[] {  96f, 40f, 64f, 68f, 58f, 56f, 64f, 64f, 54f, 50f, 62f, 74f },   // SF
            new[] { 104f, 36f, 56f, 80f, 44f, 48f, 54f, 76f, 50f, 64f, 60f, 78f },   // PF
            new[] { 114f, 30f, 46f, 88f, 34f, 42f, 50f, 82f, 42f, 80f, 56f, 82f }    // C
        };

        private static PlayerStats Stats(PlayerPosition pos, float mult, Element el, int salt)
        {
            var t = (float[])Template[(int)pos].Clone();
            var rng = new System.Random(salt * 977 + 13);
            for (int i = 2; i < 12; i++) t[i] = t[i] * mult + rng.Next(-4, 5);
            t[0] *= Mathf.Sqrt(mult);
            switch (el)
            {
                case Element.Fire: t[2] += 3; t[6] += 4; break;
                case Element.Water: t[5] += 4; t[8] += 4; break;
                case Element.Lightning: t[2] += 5; t[4] += 4; break;
                case Element.Earth: t[7] += 4; t[3] += 4; break;
            }
            return PlayerStats.FromLegacy(t[0], t[1], t[2], t[3], t[4], t[5], t[6], t[7], t[8], t[9], t[10], t[11]);
        }

        private static PlayerStats Growth(PlayerPosition pos)
        {
            switch (pos)
            {
                case PlayerPosition.PG: return PlayerStats.GrowthFromLegacy(4, 3, 1.5f, 0.8f, 1.6f, 1.6f, 1.0f, 0.8f, 1.2f, 0.4f, 0.8f, 1.0f);
                case PlayerPosition.SG: return PlayerStats.GrowthFromLegacy(4, 3, 1.3f, 0.8f, 1.2f, 1.0f, 1.6f, 0.8f, 1.0f, 0.5f, 1.0f, 1.0f);
                case PlayerPosition.SF: return PlayerStats.GrowthFromLegacy(5, 2, 1.0f, 1.1f, 1.0f, 1.0f, 1.2f, 1.1f, 0.9f, 0.8f, 1.1f, 1.1f);
                case PlayerPosition.PF: return PlayerStats.GrowthFromLegacy(6, 2, 0.8f, 1.5f, 0.6f, 0.7f, 0.9f, 1.4f, 0.8f, 1.2f, 1.0f, 1.2f);
                default: return PlayerStats.GrowthFromLegacy(7, 2, 0.6f, 1.7f, 0.5f, 0.6f, 0.7f, 1.5f, 0.6f, 1.6f, 0.9f, 1.3f);
            }
        }

        private static PlayerData P(string id, string name, PlayerPosition pos, int height, Element el, Rarity rar, Personality per, float mult, int salt,
                                    params (TechniqueData tech, int level)[] techs)
        {
            var p = CreateOrLoad<PlayerData>($"{Root}/Data/Players/Player_{id}.asset");
            p.id = id; p.displayName = name; p.position = pos; p.heightCm = height; p.element = el; p.rarity = rar; p.personality = per;
            p.potential = 50 + (int)rar * 10;
            p.stats = Stats(pos, mult, el, salt); p.growth = Growth(pos); p.legacyBaseStats = default; p.legacyGrowth = default;
            p.learnset = new List<TechniqueUnlock>();
            foreach (var (tech, level) in techs) if (tech != null) p.learnset.Add(new TechniqueUnlock { technique = tech, level = level });
            EditorUtility.SetDirty(p);
            return p;
        }

        private static PlayerData F(string id, string name, PlayerPosition pos, int height, Element el, Rarity rar, Personality per, float mult, int salt,
                                    RecruitMethod method, string param, string greeting, params (TechniqueData tech, int level)[] techs)
        {
            var p = P(id, name, pos, height, el, rar, per, mult, salt, techs);
            p.recruitMethod = method; p.recruitParam = param; p.bio = greeting;
            EditorUtility.SetDirty(p);
            return p;
        }

        private static TeamData Team(string id, string name, string shortName, Color c1, Color c2, TeamStyle style, DefensiveFormation form,
                                     TeamStrategy strat, string desc, params PlayerData[] players)
        {
            var t = CreateOrLoad<TeamData>($"{Root}/Data/Teams/Team_{id}.asset");
            t.id = id; t.displayName = name; t.shortName = shortName; t.primaryColor = c1; t.secondaryColor = c2;
            t.style = style; t.defaultFormation = form; t.defaultStrategy = strat; t.description = desc;
            t.roster = new List<PlayerData>(players);
            EditorUtility.SetDirty(t);
            return t;
        }
    }
}
#endif
