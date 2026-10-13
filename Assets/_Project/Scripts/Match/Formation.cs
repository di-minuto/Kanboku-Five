using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Formación de 9 jugadores por equipo (estilo fútbol: delanteros, medios y defensas).
    /// Todo está pensado para el equipo que ataca hacia +Y; el otro lo refleja.
    /// Edita las tablas para cambiar la táctica base.
    /// </summary>
    public static class Formation
    {
        /// <summary>Jugadores por equipo en cancha: 5 (baloncesto). Pon 9 para volver al modo "fútbol" (las tablas de abajo ya tienen 9 puestos).</summary>
        public static int OnCourt = 5;

        // Posición de saque (mitad propia, y &lt; 0 para Home).
        public static readonly Vector2[] Start =
        {
            new Vector2(0f, -4f),      // 0 base
            new Vector2(-8f, -7f),     // 1 delantero izq.
            new Vector2(8f, -7f),      // 2 delantero der.
            new Vector2(-4f, -11f),    // 3 medio izq.
            new Vector2(4f, -11f),     // 4 medio der.
            new Vector2(-10.5f, -15f), // 5 banda izq.
            new Vector2(10.5f, -15f),  // 6 banda der.
            new Vector2(-4.5f, -20f),  // 7 defensa izq.
            new Vector2(4.5f, -20f),   // 8 defensa der.
        };

        // Ataque: x lateral y distancia al aro rival (mayor = más atrás).
        public static readonly Vector2[] Offense =
        {
            new Vector2(0f, 15f),
            new Vector2(-9.5f, 10f),
            new Vector2(9.5f, 10f),
            new Vector2(-4.5f, 6.5f),
            new Vector2(4.5f, 6.5f),
            new Vector2(-11.5f, 19f),
            new Vector2(11.5f, 19f),
            new Vector2(-5.5f, 26f),
            new Vector2(5.5f, 26f),
        };

        // Cuánto pueden quedarse por detrás del balón (los defensas acompañan de lejos, los delanteros no se despegan).
        public static readonly float[] MaxBehind = { 6f, 8f, 8f, 8f, 8f, 11f, 11f, 15f, 15f };

        // Nunca se adelantan más de esto respecto al balón.
        public static readonly float[] MaxAhead = { 10f, 15f, 15f, 12f, 12f, 11f, 11f, 6f, 6f };

        public static float Lateral(int slot) { return Offense[Mathf.Clamp(slot, 0, OnCourt - 1)].x; }

        /// <summary>Posición de saque para el lado dado.</summary>
        public static Vector2 StartFor(int slot, TeamSide side)
        {
            var p = Start[Mathf.Clamp(slot, 0, OnCourt - 1)];
            return side == TeamSide.Home ? p : new Vector2(-p.x, -p.y);
        }
    }
}
