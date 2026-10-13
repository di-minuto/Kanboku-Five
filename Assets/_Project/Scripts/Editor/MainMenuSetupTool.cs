#if UNITY_EDITOR
using HoopQuest.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HoopQuest.EditorTools
{
    /// <summary>Kanboku Five/16 - Build Main Menu: guarda la jerarquía uGUI del menú dentro de la escena MainMenu.</summary>
    public static class MainMenuSetupTool
    {
        [MenuItem("Kanboku Five/16 - Build Main Menu")]
        public static void Build()
        {
            var screen = Object.FindFirstObjectByType<MainMenuScreen>();
            if (screen == null)
            {
                Debug.LogWarning("[MainMenu] Abre la escena MainMenu (con MainMenuUI) antes de ejecutar esta opción.");
                return;
            }
            var existing = screen.GetComponentInChildren<MainMenuView>(true);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var view = MainMenuBuilder.Build(screen.transform);
            EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
            Selection.activeGameObject = view.gameObject;
            Debug.Log("[MainMenu] Menú construido en la escena. Guarda con Ctrl+S.");
        }
    }
}
#endif
