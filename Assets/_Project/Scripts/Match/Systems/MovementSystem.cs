using UnityEngine;

namespace HoopQuest.Match
{
    /// <summary>
    /// Mueve a los 10 jugadores cada frame. NO hay colisión física ni separación forzada entre jugadores:
    /// pueden atravesarse (también un rival aturdido). Mantener las distancias es cosa de la IA de posicionamiento (AISystem.Separate).
    /// Las interacciones (duelos, robos, tapones, clics) usan detección lógica por distancia.
    /// </summary>
    public class MovementSystem : MonoBehaviour, IMatchSystem
    {
        public void Initialize(MatchManager match) { }

        public void Tick(float dt)
        {
            var all = PlayerRegistry.All;
            for (int i = 0; i < all.Count; i++) all[i].Tick(dt);
        }
    }
}
