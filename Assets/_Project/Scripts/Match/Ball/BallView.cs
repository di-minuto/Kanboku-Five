using UnityEngine;

namespace HoopQuest.Match
{
    /// <summary>Dibuja el balón (sprite a la altura virtual) y su sombra en el suelo. Va en el objeto "Ball".</summary>
    [RequireComponent(typeof(BallController))]
    public class BallView : MonoBehaviour
    {
        private const float BallRadius = 0.25f;   // 8 px / 16 PPU / 2

        private BallController ball;
        private SpriteRenderer ballSprite, shadowSprite;

        private void Awake()
        {
            ball = GetComponent<BallController>();

            var b = new GameObject("BallSprite");
            b.transform.SetParent(transform, false);
            ballSprite = b.AddComponent<SpriteRenderer>();
            ballSprite.sprite = PlaceholderArt.Ball();

            var s = new GameObject("BallShadow");
            s.transform.SetParent(transform, false);
            shadowSprite = s.AddComponent<SpriteRenderer>();
            shadowSprite.sprite = PlaceholderArt.Shadow();
            SortingUtil.Apply(shadowSprite, "Shadows", 2);
        }

        private void LateUpdate()
        {
            float h = ball.Height;

            // El sprite sube con la altura; la sombra se queda en el suelo y se achica al subir.
            ballSprite.transform.localPosition = new Vector3(0f, h + BallRadius, 0f);
            float k = Mathf.Lerp(0.55f, 0.25f, Mathf.Clamp01(h / 4f));
            shadowSprite.transform.localScale = new Vector3(k, k, 1f);
            shadowSprite.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            // Se ordena por su posición en el suelo; +2 para quedar delante de un jugador en la misma Y.
            // Con altura se ordena como si estuviera más arriba en pantalla (y + h), y NUNCA queda detrás de un jugador cercano:
            // siempre se dibuja por encima de los sprites de quienes lo rodean (poseedor, defensores, receptor).
            int order = -Mathf.RoundToInt((ball.Position.y + h * 0.5f) * 100f) + 2;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null) continue;
                if ((p.Position - ball.Position).sqrMagnitude > 2.5f * 2.5f) continue;
                int po = -Mathf.RoundToInt(p.Position.y * 100f) + 3;
                if (po > order) order = po;
            }
            SortingUtil.Apply(ballSprite, "Characters", order);
        }
    }
}
