using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Medidas de la cancha en UNIDADES DE MUNDO (1 unidad = 16 px). Cancha VERTICAL y grande:
    /// 26 de ancho (eje X) x 60 de largo (eje Y); un jugador mide ~2 unidades, así que hay que
    /// correr de verdad para cruzarla y la cámara sigue al balón (como el campo de Inazuma Eleven).
    /// Centro de la cancha = (0,0). El equipo LOCAL (Home) ataca hacia ARRIBA (+Y).
    /// </summary>
    public static class CourtGeometry
    {
        public const float HalfLength = 30f;        // largo total 60 (eje Y)
        public const float HalfWidth = 13f;         // ancho total 26 (eje X)
        public const float BasketY = 27.9f;         // centro del aro (distancia al centro, en Y)
        public const float ThreePointRadius = 9.16f;
        public const float CornerThreeX = 8.8f;     // líneas rectas de triple (a cada lado, en X)
        public const float KeyHalfWidth = 3.3f;
        public const float FreeThrowY = 22.1f;      // línea de tiro libre (distancia al centro, en Y)
        public const float CenterCircleRadius = 2.4f;

        /// <summary>Canasta que ATACA el equipo indicado.</summary>
        public static Vector2 AttackHoop(TeamSide side)
            => side == TeamSide.Home ? new Vector2(0f, BasketY) : new Vector2(0f, -BasketY);

        /// <summary>Canasta que DEFIENDE el equipo indicado.</summary>
        public static Vector2 DefendHoop(TeamSide side)
            => AttackHoop(side == TeamSide.Home ? TeamSide.Away : TeamSide.Home);

        /// <summary>Dirección de ataque del equipo (Home = arriba, Away = abajo).</summary>
        public static Vector2 AttackDirection(TeamSide side)
            => side == TeamSide.Home ? Vector2.up : Vector2.down;

        public static Vector2 Clamp(Vector2 p, float margin = 0.4f)
        {
            return new Vector2(
                Mathf.Clamp(p.x, -HalfWidth + margin, HalfWidth - margin),
                Mathf.Clamp(p.y, -HalfLength + margin, HalfLength - margin));
        }

        public static bool IsInBounds(Vector2 p)
            => Mathf.Abs(p.x) <= HalfWidth && Mathf.Abs(p.y) <= HalfLength;
    }
}
