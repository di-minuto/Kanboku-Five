#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/12: añade el DefenseSystem (robar, taponar, presionar, marcaje).</summary>
    public static class Phase8SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/12 - Setup Phase 7 in Match Scene (Defense)")]
        public static void SetupPhase7()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            var go = GameObject.Find("DefenseSystem");
            if (go == null)
            {
                go = new GameObject("DefenseSystem");
                var systems = GameObject.Find("Systems");
                if (systems != null) go.transform.SetParent(systems.transform, false);
            }
            if (!go.TryGetComponent(out DefenseSystem _)) go.AddComponent<DefenseSystem>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] FASE 7 montada (DefenseSystem). Teclas: Z robar, X tapón, C presionar (o los botones de pantalla).");
        }
    }
}
#endif
