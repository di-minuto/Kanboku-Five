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
    /// Menú Kanboku Five/... : crea carpetas, escenas, tags/layers y datos de ejemplo con un clic.
    /// Ejecuta los pasos 1, 2, 3 y 4 en orden.
    /// </summary>
    public static class ProjectSetupTool
    {
        private const string Root = "Assets/_Project";

        private static readonly string[] Folders =
        {
            "Art/Sprites/Players", "Art/Sprites/Court", "Art/Sprites/Ball", "Art/Sprites/UI",
            "Art/Sprites/Portraits", "Art/Sprites/Maps", "Art/Animations", "Art/Effects", "Art/Fonts",
            "Audio/Music", "Audio/SFX",
            "Data/Players", "Data/Teams", "Data/Techniques", "Data/Items", "Data/Story",
            "Data/Tournaments", "Data/Courts",
            "Prefabs/Match", "Prefabs/Overworld", "Prefabs/UI", "Prefabs/Effects",
            "Scenes",
            "Scripts/Core", "Scripts/Data", "Scripts/Match", "Scripts/Match/Players",
            "Scripts/Match/Ball", "Scripts/Match/AI", "Scripts/Match/Systems",
            "Scripts/Techniques", "Scripts/RPG", "Scripts/UI", "Scripts/Editor",
            "Settings"
        };

        // ------------------------------------------------------------------ 1. CARPETAS
        [MenuItem("Kanboku Five/1 - Create Folder Structure")]
        public static void CreateFolders()
        {
            foreach (var f in Folders) Directory.CreateDirectory($"{Root}/{f}");
            AssetDatabase.Refresh();
            Debug.Log("[Kanboku Five] Estructura de carpetas creada.");
        }

        // ------------------------------------------------------------------ 2. ESCENAS
        [MenuItem("Kanboku Five/2 - Create Scenes + Build Settings")]
        public static void CreateScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory($"{Root}/Scenes");

            var build = new List<EditorBuildSettingsScene>();
            foreach (var sceneName in SceneNames.All)
            {
                string path = $"{Root}/Scenes/{sceneName}.unity";
                if (!File.Exists(path))
                {
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                    PopulateScene(sceneName);
                    EditorSceneManager.SaveScene(scene, path);
                }
                build.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = build.ToArray();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene($"{Root}/Scenes/{SceneNames.Boot}.unity");
            Debug.Log("[Kanboku Five] Escenas creadas y añadidas al Build Settings (Boot = índice 0).");
        }

        private static void PopulateScene(string sceneName)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 11.25f;              // 360 px / 16 PPU / 2
                cam.backgroundColor = new Color(0.08f, 0.09f, 0.14f);
            }

            switch (sceneName)
            {
                case SceneNames.Boot:
                    var boot = Empty("Bootstrap");
                    boot.AddComponent<GameBootstrap>();
                    break;

                case SceneNames.MainMenu:
                    Empty("MainMenuUI");
                    break;

                case SceneNames.Overworld:
                    Empty("Grid_Map");
                    Empty("Player_Protagonist");
                    Empty("NPCs");
                    Empty("Buildings_Triggers");
                    Empty("OverworldUI");
                    break;

                case SceneNames.TeamManagement:
                    Empty("LineupUI");
                    break;

                case SceneNames.Match:
                    BuildMatchHierarchy();
                    break;

                case SceneNames.Prologue:
                    Empty("PrologueRoot").AddComponent<PrologueController>();
                    break;
            }
        }

        private static void BuildMatchHierarchy()
        {
            var mm = Empty("MatchManager");
            mm.AddComponent<MatchManager>();

            var systems = Empty("Systems", mm.transform);
            foreach (var n in new[]
            {
                "MatchClock", "ScoreManager", "PossessionManager", "PassSystem", "ShotSystem",
                "DefenseSystem", "ReboundSystem", "DuelSystem", "TechniqueSystem", "StatsSystem"
            }) Empty(n, systems.transform);

            var court = Empty("Court");
            Empty("Court_Sprite", court.transform);
            Empty("Hoop_Home", court.transform);
            Empty("Hoop_Away", court.transform);
            Empty("Bounds", court.transform);

            var teams = Empty("Teams");
            Empty("TeamManager_Home", teams.transform);
            Empty("TeamManager_Away", teams.transform);

            Empty("Ball");
            Empty("Players");
            Empty("MatchUI");
        }

        private static GameObject Empty(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        // ------------------------------------------------------------------ 3. TAGS / LAYERS
        [MenuItem("Kanboku Five/3 - Setup Tags, Layers, Sorting Layers")]
        public static void SetupTagsAndLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) { Debug.LogError("No se pudo abrir TagManager."); return; }
            var so = new SerializedObject(assets[0]);

            // Tags
            var tags = so.FindProperty("tags");
            foreach (var t in new[] { "Ball", "Hoop", "NPC" })
            {
                bool exists = false;
                for (int i = 0; i < tags.arraySize; i++)
                    if (tags.GetArrayElementAtIndex(i).stringValue == t) { exists = true; break; }
                if (exists) continue;
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = t;
            }

            // Layers (slots de usuario: 8..31)
            var layers = so.FindProperty("layers");
            foreach (var l in new[] { "Court", "Players", "Ball", "Hoop" })
            {
                bool exists = false;
                for (int i = 8; i < layers.arraySize; i++)
                    if (layers.GetArrayElementAtIndex(i).stringValue == l) { exists = true; break; }
                if (exists) continue;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    var el = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(el.stringValue)) { el.stringValue = l; break; }
                }
            }

            // Sorting layers
            var sorting = so.FindProperty("m_SortingLayers");
            foreach (var s in new[] { "Background", "Court", "Shadows", "Characters", "Ball", "Effects", "UI" })
            {
                bool exists = false;
                for (int i = 0; i < sorting.arraySize; i++)
                    if (sorting.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == s) { exists = true; break; }
                if (exists) continue;
                sorting.InsertArrayElementAtIndex(sorting.arraySize);
                var el = sorting.GetArrayElementAtIndex(sorting.arraySize - 1);
                el.FindPropertyRelative("name").stringValue = s;
                el.FindPropertyRelative("uniqueID").uintValue = (uint)(s.GetHashCode() | 1);
                el.FindPropertyRelative("locked").boolValue = false;
            }

            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("[Kanboku Five] Tags, Layers y Sorting Layers configurados.");
        }

        // ------------------------------------------------------------------ 4. DATOS DE EJEMPLO
        [MenuItem("Kanboku Five/4 - Create Sample Data (2 teams, 10 players, 6 techniques)")]
        public static void CreateSampleData()
        {
            CreateFolders();

            // ---- Técnicas (6) ----
            var meteor  = Tech("meteor_dunk",        "Meteor Dunk",        TechniqueCategory.Shot,    Element.Fire,  120, 40, ShotType.Dunk,    "Un mate que cae como un meteorito.");
            var phantom = Tech("phantom_crossover",  "Phantom Crossover",  TechniqueCategory.Dribble, Element.Lightning,   90, 25, ShotType.Special, "Un cambio de mano que deja una imagen residual.");
            var thunder = Tech("thunder_block",      "Thunder Block",      TechniqueCategory.Block,   Element.Earth, 100, 30, ShotType.Special, "Un tapón que suena como un trueno.");
            var cyclone = Tech("cyclone_pass",       "Cyclone Pass",       TechniqueCategory.Pass,    Element.Lightning,   80, 20, ShotType.Special, "Un pase en espiral imposible de interceptar.");
            var gravity = Tech("gravity_shot",       "Gravity Shot",       TechniqueCategory.Shot,    Element.Earth, 110, 35, ShotType.Special, "Un tiro que curva la trayectoria hacia el aro.");
            var shadow  = Tech("shadow_steal",       "Shadow Steal",       TechniqueCategory.Steal,   Element.Water,  95, 25, ShotType.Special, "Un robo desde el ángulo ciego.");

            // ---- Aurora High (jugador) ----
            // Ryu Rubio: protagonista. Valores de las 8 estadísticas explícitos (sin conversión). Su hoja de sprites se busca por id (Resources/PlayerSheets/Players/ryu_rubio.png).
            var aRyu   = Player("ryu_rubio",     "Ryu Rubio",     PlayerPosition.PG, 178, Element.Dark,  Rarity.Rare,     Personality.Fiery,
                PlayerStats.Make(68, 82, 55, 78, 52, 70, 72, 55), RyuGrowth(),
                (phantom, 1), (meteor, 5));
            aRyu.number = 10;
            // Leo Marín: personaje independiente (ya no es el protagonista ni está en ningún equipo).
            var aLeo   = Player("leo_marin",     "Leo Marín",     PlayerPosition.PG, 178, Element.Fire,  Rarity.Rare,     Personality.Fiery,
                PlayerStats.FromLegacy(90, 50, 78, 55, 80, 78, 65, 55, 60, 30, 60, 70), Growth(PlayerPosition.PG),
                (phantom, 1), (meteor, 5));
            var aNico  = Player("nico_vega",     "Nico Vega",     PlayerPosition.SG, 184, Element.Lightning,  Rarity.Uncommon, Personality.Cheerful,
                PlayerStats.FromLegacy(88, 45, 74, 55, 68, 62, 80, 50, 55, 35, 65, 68), Growth(PlayerPosition.SG),
                (cyclone, 3));
            var aIvan  = Player("ivan_roca",     "Iván Roca",     PlayerPosition.SF, 192, Element.Earth, Rarity.Common,   Personality.Calm,
                PlayerStats.FromLegacy(95, 40, 66, 68, 60, 58, 68, 62, 52, 48, 66, 72), Growth(PlayerPosition.SF),
                (gravity, 4));
            var aBruno = Player("bruno_salas",   "Bruno Salas",   PlayerPosition.PF, 197, Element.Water, Rarity.Common,   Personality.Loyal,
                PlayerStats.FromLegacy(105, 35, 58, 78, 45, 50, 58, 70, 48, 62, 62, 76), Growth(PlayerPosition.PF),
                (shadow, 4));
            var aTomas = Player("tomas_duarte",  "Tomás Duarte",  PlayerPosition.C,  208, Element.Earth, Rarity.Rare,     Personality.Shy,
                PlayerStats.FromLegacy(115, 30, 48, 88, 35, 45, 52, 78, 40, 80, 58, 80), Growth(PlayerPosition.C),
                (thunder, 3));

            // ---- Bulwark Tech (rival defensivo) ----
            var bDario = Player("dario_kent",    "Dario Kent",    PlayerPosition.PG, 180, Element.Earth, Rarity.Common,   Personality.Proud,
                PlayerStats.FromLegacy(95, 40, 64, 62, 62, 66, 55, 76, 70, 38, 55, 78), Growth(PlayerPosition.PG));
            var bMarc  = Player("marc_olsen",    "Marc Olsen",    PlayerPosition.SG, 186, Element.Water, Rarity.Common,   Personality.Calm,
                PlayerStats.FromLegacy(92, 38, 62, 66, 55, 55, 60, 78, 66, 42, 58, 76), Growth(PlayerPosition.SG));
            var bFelix = Player("felix_brandt",  "Felix Brandt",  PlayerPosition.SF, 193, Element.Earth, Rarity.Uncommon, Personality.Loyal,
                PlayerStats.FromLegacy(100, 36, 58, 74, 48, 52, 56, 80, 58, 54, 60, 80), Growth(PlayerPosition.SF));
            var bOtto  = Player("otto_krane",    "Otto Krane",    PlayerPosition.PF, 200, Element.Fire,  Rarity.Uncommon, Personality.Fiery,
                PlayerStats.FromLegacy(108, 34, 54, 82, 40, 44, 52, 82, 50, 68, 60, 82), Growth(PlayerPosition.PF),
                (thunder, 5));
            var bHugo  = Player("hugo_steel",    "Hugo Steel",    PlayerPosition.C,  212, Element.Earth, Rarity.Rare,     Personality.Proud,
                PlayerStats.FromLegacy(120, 28, 44, 92, 32, 40, 48, 86, 42, 88, 54, 84), Growth(PlayerPosition.C),
                (gravity, 6));

            // ---- Equipos ----
            var aurora = Team("aurora_high", "Aurora High", "AUR", new Color(0.98f, 0.62f, 0.15f), new Color(0.1f, 0.1f, 0.2f),
                TeamStyle.Balanced, DefensiveFormation.ManToMan, TeamStrategy.Balanced,
                "Instituto en horas bajas. El club está a punto de desaparecer.",
                aRyu, aNico, aIvan, aBruno, aTomas);
            var bulwark = Team("bulwark_tech", "Bulwark Tech", "BUL", new Color(0.25f, 0.45f, 0.75f), new Color(0.85f, 0.85f, 0.9f),
                TeamStyle.Defensive, DefensiveFormation.Zone23, TeamStrategy.LockDown,
                "Muro defensivo. Ganan partidos 48-45.",
                bDario, bMarc, bFelix, bOtto, bHugo);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = aurora;
            Debug.Log("[Kanboku Five] Datos de ejemplo creados en Assets/_Project/Data (Aurora High vs Bulwark Tech).");
        }

        // ------------------------------------------------------------------ 5. EQUIPOS DEBUG
        [MenuItem("Kanboku Five/5 - Assign Debug Teams to Match Scene")]
        public static void AssignDebugTeams()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene($"{Root}/Scenes/{SceneNames.Match}.unity");
            var mm = Object.FindFirstObjectByType<MatchManager>();
            var home = AssetDatabase.LoadAssetAtPath<TeamData>($"{Root}/Data/Teams/Team_aurora_high.asset");
            var away = AssetDatabase.LoadAssetAtPath<TeamData>($"{Root}/Data/Teams/Team_bulwark_tech.asset");
            if (mm == null || home == null || away == null)
            {
                Debug.LogError("[Kanboku Five] Falta MatchManager o los equipos de ejemplo (ejecuta los pasos 2 y 4).");
                return;
            }
            var so = new SerializedObject(mm);
            so.FindProperty("debugHomeTeam").objectReferenceValue = home;
            so.FindProperty("debugAwayTeam").objectReferenceValue = away;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene($"{Root}/Scenes/{SceneNames.Boot}.unity");
            Debug.Log("[Kanboku Five] Equipos debug asignados en la escena Match.");
        }

        // ------------------------------------------------------------------ helpers de creación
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
            t.id = id; t.displayName = name; t.category = cat; t.element = el;
            t.power = power; t.spCost = sp; t.shotType = st; t.description = desc;
            t.animationKey = id;
            EditorUtility.SetDirty(t);
            return t;
        }

        private static PlayerStats RyuGrowth() { return PlayerStats.Make(1.0f, 1.6f, 0.9f, 1.4f, 0.8f, 1.0f, 1.2f, 0.3f); }

        private static PlayerStats Growth(PlayerPosition pos)
        {
            switch (pos)
            {
                case PlayerPosition.PG: return PlayerStats.GrowthFromLegacy(4, 3, 1.5f, 0.8f, 1.6f, 1.6f, 1.0f, 0.8f, 1.2f, 0.4f, 0.8f, 1.0f);
                case PlayerPosition.SG: return PlayerStats.GrowthFromLegacy(4, 3, 1.3f, 0.8f, 1.2f, 1.0f, 1.6f, 0.8f, 1.0f, 0.5f, 1.0f, 1.0f);
                case PlayerPosition.SF: return PlayerStats.GrowthFromLegacy(5, 2, 1.0f, 1.1f, 1.0f, 1.0f, 1.2f, 1.1f, 0.9f, 0.8f, 1.1f, 1.1f);
                case PlayerPosition.PF: return PlayerStats.GrowthFromLegacy(6, 2, 0.8f, 1.5f, 0.6f, 0.7f, 0.9f, 1.4f, 0.8f, 1.2f, 1.0f, 1.2f);
                default:                return PlayerStats.GrowthFromLegacy(7, 2, 0.6f, 1.7f, 0.5f, 0.6f, 0.7f, 1.5f, 0.6f, 1.6f, 0.9f, 1.3f);
            }
        }

        private static PlayerData Player(string id, string name, PlayerPosition pos, int height, Element el, Rarity rar,
                                         Personality per, PlayerStats stats, PlayerStats growth,
                                         params (TechniqueData tech, int level)[] techs)
        {
            var p = CreateOrLoad<PlayerData>($"{Root}/Data/Players/Player_{id}.asset");
            p.id = id; p.displayName = name; p.position = pos; p.heightCm = height;
            p.element = el; p.rarity = rar; p.personality = per; p.potential = 50 + (int)rar * 10;
            p.stats = stats; p.growth = growth; p.legacyBaseStats = default; p.legacyGrowth = default;
            p.learnset = new List<TechniqueUnlock>();
            foreach (var (tech, level) in techs)
                p.learnset.Add(new TechniqueUnlock { technique = tech, level = level });
            EditorUtility.SetDirty(p);
            return p;
        }

        private static TeamData Team(string id, string name, string shortName, Color c1, Color c2,
                                     TeamStyle style, DefensiveFormation form, TeamStrategy strat, string desc,
                                     params PlayerData[] players)
        {
            var t = CreateOrLoad<TeamData>($"{Root}/Data/Teams/Team_{id}.asset");
            t.id = id; t.displayName = name; t.shortName = shortName;
            t.primaryColor = c1; t.secondaryColor = c2; t.style = style;
            t.defaultFormation = form; t.defaultStrategy = strat; t.description = desc;
            t.roster = new List<PlayerData>(players);
            EditorUtility.SetDirty(t);
            return t;
        }
    }
}
#endif
