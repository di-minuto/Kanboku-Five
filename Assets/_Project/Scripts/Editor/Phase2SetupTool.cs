#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/6: monta la FASE 2 (cancha + jugadores + movimiento) en la escena Match.</summary>
    public static class Phase2SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/6 - Setup Phase 2 in Match Scene (Court + Players + Movement)")]
        public static void SetupPhase2()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            SetupCamera();

            // Cancha
            var courtSprite = Find("Court_Sprite");
            if (courtSprite != null)
            {
                Ensure<SpriteRenderer>(courtSprite);
                Ensure<CourtView>(courtSprite);
                courtSprite.transform.position = Vector3.zero;
            }
            var hoopHome = Find("Hoop_Home");   // la canasta que DEFIENDE Home (izquierda)
            var hoopAway = Find("Hoop_Away");   // la canasta que DEFIENDE Away (derecha)
            if (hoopHome != null) hoopHome.transform.position = CourtGeometry.DefendHoop(TeamSide.Home);
            if (hoopAway != null) hoopAway.transform.position = CourtGeometry.DefendHoop(TeamSide.Away);

            // Equipos
            SetupTeam("TeamManager_Home", TeamSide.Home);
            SetupTeam("TeamManager_Away", TeamSide.Away);

            // Sistemas
            var systems = Find("Systems");
            if (systems != null)
            {
                Ensure<MovementSystem>(GetOrCreateChild(systems.transform, "MovementSystem"));
                Ensure<HumanInputSystem>(GetOrCreateChild(systems.transform, "HumanInputSystem"));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] FASE 2 montada en la escena Match. Pulsa Play.");
        }

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null) { Debug.LogWarning("[Kanboku Five] No hay Main Camera en la escena Match."); return; }

            cam.orthographic = true;
            cam.orthographicSize = 11.25f;                       // 360 px / 16 PPU / 2
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.14f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            // Pixel Perfect Camera (URP) por reflexión, así no depende del nombre exacto del ensamblado.
            try
            {
                var type = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.Name == "PixelPerfectCamera" && typeof(Component).IsAssignableFrom(t));
                if (type == null) { Debug.LogWarning("[Kanboku Five] PixelPerfectCamera no encontrado; se usa orthographicSize 11.25."); return; }

                Component comp = cam.GetComponent(type);
                if (comp == null) comp = cam.gameObject.AddComponent(type);
                type.GetProperty("assetsPPU")?.SetValue(comp, 16);
                type.GetProperty("refResolutionX")?.SetValue(comp, 640);
                type.GetProperty("refResolutionY")?.SetValue(comp, 360);
                EditorUtility.SetDirty(comp);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kanboku Five] No se pudo configurar Pixel Perfect Camera: " + e.Message);
            }
        }

        private static void SetupTeam(string objectName, TeamSide side)
        {
            var go = Find(objectName);
            if (go == null) return;
            var tm = Ensure<TeamManager>(go);
            var so = new SerializedObject(tm);
            so.FindProperty("side").enumValueIndex = (int)side;
            so.ApplyModifiedProperties();
        }

        // ---- helpers
        private static GameObject Find(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) Debug.LogWarning($"[Kanboku Five] No encuentro '{name}' en la escena (¿ejecutaste el paso 2?).");
            return go;
        }

        private static GameObject GetOrCreateChild(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t != null) return t.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T c)) c = go.AddComponent<T>();
            return c;
        }
    }
}
#endif
