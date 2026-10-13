#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/8: añade el PassSystem a la escena Match.</summary>
    public static class Phase4SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/8 - Setup Phase 4 in Match Scene (Passes)")]
        public static void SetupPhase4()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            var go = GameObject.Find("PassSystem");
            if (go == null)
            {
                go = new GameObject("PassSystem");
                var systems = GameObject.Find("Systems");
                if (systems != null) go.transform.SetParent(systems.transform, false);
            }
            if (!go.TryGetComponent(out PassSystem _)) go.AddComponent<PassSystem>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] FASE 4 montada (PassSystem). Pulsa Play y haz clic en un compañero para pasar.");
        }
    }
}
#endif
