#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Match;

namespace HoopQuest.EditorTools
{
    /// <summary>Menú Kanboku Five/10: cancha vertical grande (aros + cámara que sigue el balón).</summary>
    public static class Phase6SetupTool
    {
        private const string MatchScenePath = "Assets/_Project/Scenes/Match.unity";

        [MenuItem("Kanboku Five/10 - Setup Vertical Court (Hoops + Camera Follow)")]
        public static void SetupVerticalCourt()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(MatchScenePath);

            var hoopHome = GameObject.Find("Hoop_Home");
            var hoopAway = GameObject.Find("Hoop_Away");
            if (hoopHome != null) hoopHome.transform.position = CourtGeometry.DefendHoop(TeamSide.Home);
            if (hoopAway != null) hoopAway.transform.position = CourtGeometry.DefendHoop(TeamSide.Away);

            var cam = Camera.main;
            if (cam != null && !cam.TryGetComponent(out CameraFollow _)) cam.gameObject.AddComponent<CameraFollow>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Kanboku Five] Cancha vertical montada (aros + CameraFollow). Pulsa Play.");
        }
    }
}
#endif
