#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/9: añade el ShotSystem (tiros y canastas) a la escena Match.</summary>
    public static class Phase5SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/9 - Setup Phase 5 in Match Scene (Shots + Baskets)")]
        public static void SetupPhase5()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            var go = GameObject.Find("ShotSystem");
            if (go == null)
            {
                go = new GameObject("ShotSystem");
                var systems = GameObject.Find("Systems");
                if (systems != null) go.transform.SetParent(systems.transform, false);
            }
            if (!go.TryGetComponent(out ShotSystem _)) go.AddComponent<ShotSystem>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] FASE 5 montada (ShotSystem). Pulsa Play, lleva el balón cerca del aro rival y mantén el clic sobre el aro.");
        }
    }
}
#endif
