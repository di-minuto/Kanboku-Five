#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HoopQuest.EditorTools
{
    /// <summary>
    /// Nombre oficial del videojuego: KANBOKU FIVE. Se asegura aquí (una sola vez, al abrir/compilar) que el
    /// Product Name de Unity coincide. Los namespaces HoopQuest.* y la clave de guardado siguen
    /// llamándose HoopQuest: es el "Legacy internal identifier: HoopQuest" (se mantiene para no romper serialización).
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectIdentity
    {
        public const string OfficialName = "Kanboku Five";

        static ProjectIdentity()
        {
            if (PlayerSettings.productName == OfficialName) return;
            PlayerSettings.productName = OfficialName;
            Debug.Log("[Kanboku Five] Product Name actualizado a '" + OfficialName + "'.");
        }
    }
}
#endif
