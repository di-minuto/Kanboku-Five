#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/11: añade el AISystem (IA de compañeros y rivales) a la escena Match.</summary>
    public static class Phase7SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/11 - Setup Phase 6 in Match Scene (AI)")]
        public static void SetupPhase6()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            var go = GameObject.Find("AISystem");
            if (go == null)
            {
                go = new GameObject("AISystem");
                var systems = GameObject.Find("Systems");
                if (systems != null) go.transform.SetParent(systems.transform, false);
            }
            if (!go.TryGetComponent(out AISystem _)) go.AddComponent<AISystem>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] FASE 6 montada (AISystem). Pulsa Play: los rivales y tus compañeros juegan solos.");
        }
    }
}
#endif
