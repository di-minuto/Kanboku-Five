using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>Va en la escena Boot. Su único trabajo: pasar al menú principal.</summary>
    public class GameBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("[Boot] Arrancando Kanboku Five...");
            GameManager.Instance.GoTo(GameState.MainMenu);
        }
    }
}
