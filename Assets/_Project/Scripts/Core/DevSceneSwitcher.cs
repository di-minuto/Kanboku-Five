#if UNITY_EDITOR
using UnityEngine;
using HoopQuest.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoopQuest.Core
{
    /// <summary>
    /// Herramienta de desarrollo (solo Editor): F1..F5 cambian de escena.
    /// Funciona con el Input System nuevo o con el Input Manager clásico.
    /// F1 Boot | F2 MainMenu | F3 Overworld | F4 TeamManagement | F5 Match | F7 Prologue | F6 (en partido) da el balón al protagonista
    /// </summary>
    public class DevSceneSwitcher : MonoBehaviour
    {
        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (Pressed(1)) gm.GoTo(GameState.Boot);
            if (Pressed(2)) gm.GoTo(GameState.MainMenu);
            if (Pressed(3)) gm.GoTo(GameState.Overworld);
            if (Pressed(4)) gm.GoTo(GameState.TeamManagement);
            if (Pressed(5)) gm.GoTo(GameState.Match);
            if (Pressed(7)) gm.GoTo(GameState.Prologue);
            if (Pressed(6))
            {
                // Atajo de pruebas: el primer jugador local (el protagonista) recibe el balón
                var poss = FindFirstObjectByType<PossessionManager>();
                if (poss != null)
                    foreach (var p in PlayerRegistry.All)
                        if (p != null && p.Side == TeamSide.Home && p.Data != null && p.Data.id == RpgState.ProtagonistId) { poss.GiveBall(p); break; }
            }
        }

        private static bool Pressed(int n)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (n)
            {
                case 1: return kb.f1Key.wasPressedThisFrame;
                case 2: return kb.f2Key.wasPressedThisFrame;
                case 3: return kb.f3Key.wasPressedThisFrame;
                case 4: return kb.f4Key.wasPressedThisFrame;
                case 5: return kb.f5Key.wasPressedThisFrame;
                case 7: return kb.f7Key.wasPressedThisFrame;
                default: return kb.f6Key.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F1 + (n - 1));
#else
            return false;
#endif
        }
    }
}
#endif
