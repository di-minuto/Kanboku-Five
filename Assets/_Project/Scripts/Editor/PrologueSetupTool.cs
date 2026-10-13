#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.EditorTools
{
    /// <summary>
    /// Menú Kanboku Five/15 - Create Prologue Scene: crea (o repara) la escena Prologue,
    /// le pone el PrologueController y la añade al Build Settings sin reordenar las demás.
    /// </summary>
    public static class PrologueSetupTool
    {
        private const string ScenePath = "Assets/_Project/Scenes/Prologue.unity";

        [MenuItem("Kanboku Five/15 - Create Prologue Scene")]
        public static void CreatePrologueScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/_Project/Scenes");

            UnityEngine.SceneManagement.Scene scene;
            if (File.Exists(ScenePath)) scene = EditorSceneManager.OpenScene(ScenePath);
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                var cam = Camera.main;
                if (cam != null)
                {
                    cam.orthographic = true;
                    cam.orthographicSize = 11.25f;
                    cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
                }
            }

            var root = GameObject.Find("PrologueRoot");
            if (root == null) root = new GameObject("PrologueRoot");
            if (!root.TryGetComponent(out PrologueController _)) root.AddComponent<PrologueController>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            foreach (var s in list) if (s.path == ScenePath) { s.enabled = true; found = true; }
            if (!found) list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.Refresh();
            Debug.Log("[Kanboku Five] Escena Prologue lista y añadida al Build Settings. Prueba: Play desde Boot → Nueva partida (o F7).");
        }
    }
}
#endif
