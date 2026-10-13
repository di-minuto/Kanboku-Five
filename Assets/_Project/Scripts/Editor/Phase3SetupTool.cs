#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/7: añade el balón y la posesión a la escena Match.</summary>
    public static class Phase3SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/7 - Setup Phase 3 in Match Scene (Ball + Possession)")]
        public static void SetupPhase3()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            var ball = GameObject.Find("Ball");
            if (ball == null) { Debug.LogError("[Kanboku Five] No hay objeto 'Ball' en la escena Match (¿ejecutaste el paso 2?)."); return; }
            Ensure<BallController>(ball);
            Ensure<BallView>(ball);

            var poss = GameObject.Find("PossessionManager");
            if (poss == null) { Debug.LogError("[Kanboku Five] No hay 'PossessionManager' bajo Systems."); return; }
            Ensure<PossessionManager>(poss);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] FASE 3 montada en la escena Match (Ball + PossessionManager). Pulsa Play.");
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T c)) c = go.AddComponent<T>();
            return c;
        }
    }
}
#endif
