using UnityEngine;

namespace HoopQuest.Match
{
    /// <summary>
    /// Marca de destino de un pase, pegada al suelo de la cancha: anillo hexagonal aplastado (perspectiva) con pulso y una onda que se expande.
    /// Diseño propio, en la línea de los iconos hexagonales de los elementos. Se crea con PassMarker.Create y se quita con Remove().
    /// Se destruye sola pasado un tiempo (por si el pase se pierde).
    /// </summary>
    public class PassMarker : MonoBehaviour
    {
        private static Sprite ringSprite, rippleSprite;
        private SpriteRenderer main, ripple;
        private Transform follow;
        private float born;
        private float maxLife = 6f;
        private Color tint = new Color(0.55f, 0.95f, 1f, 1f);

        public static PassMarker Create(Vector2 position, Transform follow = null, float maxLife = 6f)
        {
            Build();
            var go = new GameObject("PassMarker");
            var m = go.AddComponent<PassMarker>();
            m.follow = follow;
            m.maxLife = maxLife;
            m.born = Time.unscaledTime;
            go.transform.position = new Vector3(position.x, position.y, 0f);
            m.main = go.AddComponent<SpriteRenderer>();
            m.main.sprite = ringSprite;
            SortingUtil.Apply(m.main, "Shadows", 3);          // sobre el suelo y las sombras, debajo de los jugadores
            var rg = new GameObject("Ripple");
            rg.transform.SetParent(go.transform, false);
            m.ripple = rg.AddComponent<SpriteRenderer>();
            m.ripple.sprite = rippleSprite;
            SortingUtil.Apply(m.ripple, "Shadows", 2);
            return m;
        }

        public void SetPosition(Vector2 p) { follow = null; transform.position = new Vector3(p.x, p.y, 0f); }
        public void Remove() { if (this != null) Destroy(gameObject); }

        private void Update()
        {
            float t = Time.unscaledTime - born;
            if (t > maxLife) { Destroy(gameObject); return; }
            if (follow != null) transform.position = new Vector3(follow.position.x, follow.position.y, 0f);

            float pulse = 1f + 0.10f * Mathf.Sin(t * 8f);
            main.transform.localScale = new Vector3(pulse, pulse, 1f);
            float appear = Mathf.Clamp01(t / 0.12f);
            float fadeOut = Mathf.Clamp01((maxLife - t) / 0.6f);
            float a = (0.78f + 0.22f * Mathf.Sin(t * 8f)) * appear * fadeOut;
            main.color = new Color(1f, 1f, 1f, a);

            float r = (t * 1.3f) % 1f;                       // onda que se expande desde el centro
            ripple.transform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.6f, r);
            ripple.color = new Color(tint.r, tint.g, tint.b, (1f - r) * 0.55f * appear * fadeOut);
        }

        // ------------------------------------------------------------ sprites generados
        private static void Build()
        {
            if (ringSprite != null) return;
            const int W = 52, H = 34;
            ringSprite = MakeHex(W, H, true);
            rippleSprite = MakeHex(W, H, false);
        }

        private static float HexNorm(float ux, float uy)
        {
            ux = Mathf.Abs(ux); uy = Mathf.Abs(uy);
            return Mathf.Max(ux * 0.866f + uy * 0.5f, uy);
        }

        private static Sprite MakeHex(int W, int H, bool full)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            Color32 clear = new Color32(0, 0, 0, 0), white = new Color32(255, 255, 255, 255), cyan = new Color32(70, 220, 255, 255),
                    navy = new Color32(18, 30, 70, 255), deep = new Color32(30, 120, 190, 255);
            float cx = (W - 1) * 0.5f, cy = (H - 1) * 0.5f, rx = W * 0.5f - 1.5f, ry = H * 0.5f - 1.5f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float ux = (x - cx) / rx, uy = (y - cy) / ry;
                    float h = HexNorm(ux, uy);
                    Color32 c = clear;
                    if (!full)
                    {
                        if (h > 0.92f && h <= 1.0f) c = white;
                    }
                    else
                    {
                        if (h > 1.0f && h <= 1.07f) c = navy;                 // contorno exterior
                        else if (h > 0.86f && h <= 1.0f) c = white;           // aro blanco
                        else if (h > 0.78f && h <= 0.86f) c = navy;           // contorno interior
                        else if (h > 0.5f && h <= 0.78f) c = new Color32(70, 220, 255, 70);  // relleno translúcido
                        // aro fino interior
                        if (h > 0.46f && h <= 0.54f) c = cyan;
                        // rombo central
                        float dm = Mathf.Abs(ux) * 0.55f + Mathf.Abs(uy) * 0.95f;
                        if (dm <= 0.22f) c = white;
                        else if (dm <= 0.32f) c = deep;
                        // marcas en los 4 puntos cardinales (flechas hacia dentro)
                        if (Mathf.Abs(uy) < 0.05f && Mathf.Abs(ux) > 0.58f && Mathf.Abs(ux) < 0.74f) c = cyan;
                        if (Mathf.Abs(ux) < 0.05f && Mathf.Abs(uy) > 0.58f && Mathf.Abs(uy) < 0.74f) c = cyan;
                    }
                    px[y * W + x] = c;
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
