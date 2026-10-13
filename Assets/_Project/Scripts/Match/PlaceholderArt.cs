using UnityEngine;
using HoopQuest.Core;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// Arte provisional generado por código (pixel art 16 PPU): cancha, jugadores, sombras...
    /// Cuando tengas sprites reales solo tienes que asignarlos (PlayerData.matchSprite,
    /// SpriteRenderer de Court_Sprite) y esto deja de usarse.
    /// </summary>
    public static class PlaceholderArt
    {
        public const float PPU = 16f;

        private static Sprite shadow, ring, dot, court, ball, marker, arrowHead;

        private static readonly Color32[] Skins =
        {
            new Color32(255, 219, 172, 255), new Color32(241, 194, 125, 255), new Color32(198, 134, 66, 255),
            new Color32(141, 85, 36, 255), new Color32(96, 60, 30, 255)
        };

        private static readonly Color32[] Hairs =
        {
            new Color32(24, 20, 20, 255), new Color32(70, 42, 20, 255), new Color32(150, 90, 30, 255),
            new Color32(220, 180, 70, 255), new Color32(170, 40, 30, 255), new Color32(60, 60, 70, 255)
        };

        // ------------------------------------------------------------------ helpers
        private static Texture2D NewTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static Sprite MakeSprite(Texture2D t, Vector2 pivot)
            => Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, PPU);

        private static Sprite Ellipse(int w, int h, Color32 fill, bool outlineOnly)
        {
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float ny = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = nx * nx + ny * ny;
                    bool on = outlineOnly ? (d <= 1f && d >= 0.55f) : d <= 1f;
                    px[y * w + x] = on ? fill : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            return MakeSprite(tex, new Vector2(0.5f, 0.5f));
        }

        public static Sprite Shadow()
        {
            if (shadow == null) shadow = Ellipse(14, 6, new Color32(0, 0, 0, 90), false);
            return shadow;
        }

        public static Sprite Ring()
        {
            if (ring == null) ring = Ellipse(22, 11, new Color32(255, 230, 60, 255), true);
            return ring;
        }

        /// <summary>Balón 8x8 px (naranja con costuras).</summary>
        public static Sprite Ball()
        {
            if (ball != null) return ball;
            const int N = 8;
            var tex = NewTex(N, N);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N * 0.5f, dy = y + 0.5f - N * 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (d <= 4.0f) c = new Color32(30, 18, 12, 255);                    // contorno
                    if (d <= 3.1f) c = new Color32(238, 116, 32, 255);                  // cuerpo
                    if (d <= 3.1f && (x == 3 || x == 4 || y == 3 || y == 4)) c = new Color32(96, 44, 12, 255); // costuras
                    if (x == 2 && y == 5) c = new Color32(255, 170, 90, 255);           // brillo
                    px[y * N + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            ball = MakeSprite(tex, new Vector2(0.5f, 0.5f));
            return ball;
        }

        public static Sprite Dot()
        {
            if (dot == null) dot = Ellipse(6, 6, new Color32(255, 230, 60, 255), false);
            return dot;
        }

        // ------------------------------------------------------------------ marcadores
        /// <summary>Triángulo amarillo invertido que flota sobre el jugador controlado (estilo DS).</summary>
        public static Sprite Marker()
        {
            if (marker != null) return marker;
            const int W = 9, H = 7;
            var tex = NewTex(W, H);
            var px = new Color32[W * H];
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            for (int y = 0; y < H; y++)
            {
                int half = y; // y=0 (abajo) es la punta
                for (int x = 0; x < W; x++)
                {
                    int dx = Mathf.Abs(x - 4);
                    if (dx <= half && y < H - 1) px[y * W + x] = new Color32(255, 214, 40, 255);
                    else if (dx <= half + 1 && y < H) px[y * W + x] = px[y * W + x].a == 0 ? new Color32(70, 40, 10, 255) : px[y * W + x];
                }
            }
            for (int x = 0; x < W; x++) px[(H - 1) * W + x] = new Color32(70, 40, 10, 255);
            tex.SetPixels32(px); tex.Apply(false);
            marker = MakeSprite(tex, new Vector2(0.5f, 0f));
            return marker;
        }

        /// <summary>Punta de flecha verde (apunta hacia ARRIBA; se rota en el juego).</summary>
        public static Sprite ArrowHead()
        {
            if (arrowHead != null) return arrowHead;
            const int N = 11;
            var tex = NewTex(N, N);
            var px = new Color32[N * N];
            var clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            for (int y = 0; y < N; y++)
            {
                int half = (N - 1 - y) / 2;      // ancho máximo abajo, punta arriba
                for (int x = 0; x < N; x++)
                {
                    int dx = Mathf.Abs(x - 5);
                    if (dx <= half + 1 && y >= 1)
                        px[y * N + x] = dx >= half ? new Color32(150, 150, 150, 255) : new Color32(255, 255, 255, 255);
                }
            }
            tex.SetPixels32(px); tex.Apply(false);
            arrowHead = MakeSprite(tex, new Vector2(0.5f, 0.5f));
            return arrowHead;
        }

        // ------------------------------------------------------------------ cancha
        private static uint H2(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }

        public static Sprite Court()
        {
            if (court != null) return court;
            const int W = (int)((CourtGeometry.HalfWidth + 2f) * 2f * PPU), H = (int)((CourtGeometry.HalfLength + 2f) * 2f * PPU);
            var tex = NewTex(W, H);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float wx = (x + 0.5f - W * 0.5f) / PPU;
                    float wy = (y + 0.5f - H * 0.5f) / PPU;
                    px[y * W + x] = CourtPixel(wx, wy, x, y);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            court = MakeSprite(tex, new Vector2(0.5f, 0.5f));
            return court;
        }

        private static Color32 Noise(int x, int y, Color32 a, Color32 b, Color32 speck)
        {
            uint h = H2(x / 2, y / 2);
            uint f = H2(x, y);
            if ((f & 63u) == 0u) return speck;
            return (h & 3u) < 2u ? a : b;
        }

        private static Color32 CourtPixel(float wx, float wy, int x, int y)
        {
            const float T = 1.5f / PPU;    // semigrosor de línea (=> líneas de 3 px)
            // La cancha es vertical: 'u' = eje largo (Y del mundo), 'v' = eje ancho (X del mundo).
            float ax = Mathf.Abs(wy), ay = Mathf.Abs(wx);

            // Fuera de la cancha: césped con ruido (como los patios del mapa).
            if (ax > CourtGeometry.HalfLength + 0.3f || ay > CourtGeometry.HalfWidth + 0.3f)
                return Noise(x, y, new Color32(78, 156, 62, 255), new Color32(68, 142, 56, 255), new Color32(52, 118, 46, 255));
            if (ax > CourtGeometry.HalfLength || ay > CourtGeometry.HalfWidth)
                return new Color32(226, 208, 150, 255);        // bordillo claro

            var line = new Color32(252, 248, 238, 255);
            bool inPaint = ax >= CourtGeometry.FreeThrowY && ay <= CourtGeometry.KeyHalfWidth;

            // borde
            if (CourtGeometry.HalfLength - ax <= 2 * T || CourtGeometry.HalfWidth - ay <= 2 * T) return line;
            // línea central y círculo central
            if (ax <= T) return line;
            if (Mathf.Abs(Mathf.Sqrt(ax * ax + ay * ay) - CourtGeometry.CenterCircleRadius) <= T) return line;

            // canasta, tablero y arco restringido
            float bx = ax - CourtGeometry.BasketY;
            float dr = Mathf.Sqrt(bx * bx + ay * ay);
            if (dr <= 0.55f && dr >= 0.55f - 2 * T) return new Color32(255, 90, 30, 255);
            if (ax >= CourtGeometry.BasketY + 0.8f && ax <= CourtGeometry.BasketY + 0.8f + 2 * T && ay <= 1.6f) return new Color32(225, 228, 238, 255);
            if (ax <= CourtGeometry.BasketY && Mathf.Abs(dr - 1.7f) <= T) return line;

            // zona (pintura): líneas blancas y fondo algo más rojizo
            if (ax >= CourtGeometry.FreeThrowY - T && ay <= CourtGeometry.KeyHalfWidth + T)
            {
                bool edge = Mathf.Abs(ax - CourtGeometry.FreeThrowY) <= T
                         || Mathf.Abs(ay - CourtGeometry.KeyHalfWidth) <= T;
                if (edge) return line;
            }
            float dft = Mathf.Sqrt((ax - CourtGeometry.FreeThrowY) * (ax - CourtGeometry.FreeThrowY) + ay * ay);
            if (ax <= CourtGeometry.FreeThrowY && Mathf.Abs(dft - CourtGeometry.CenterCircleRadius) <= T) return line;

            // línea de triple
            float R = CourtGeometry.ThreePointRadius;
            float cy = CourtGeometry.CornerThreeX;
            float join = CourtGeometry.BasketY - Mathf.Sqrt(R * R - cy * cy);
            if (ax >= join) { if (Mathf.Abs(ay - cy) <= T) return line; }
            else if (Mathf.Abs(dr - R) <= T) return line;

            // suelo naranja con ruido de píxeles (como las calles del juego DS)
            if (inPaint)
                return Noise(x, y, new Color32(218, 122, 62, 255), new Color32(208, 112, 56, 255), new Color32(190, 98, 48, 255));
            return Noise(x, y, new Color32(238, 156, 80, 255), new Color32(230, 146, 70, 255), new Color32(210, 126, 58, 255));
        }

        // ------------------------------------------------------------------ jugador (chibi, cabezón, contorno oscuro)
        private static uint Hash(string s)
        {
            uint h = 2166136261;
            if (s == null) return h;
            foreach (char c in s) { h ^= c; h *= 16777619; }
            return h;
        }

        public static Sprite Player(PlayerData d, Color jersey, Color shorts) { return PlayerSprite(d, jersey, shorts, false); }
        public static Sprite PlayerBack(PlayerData d, Color jersey, Color shorts) { return PlayerSprite(d, jersey, shorts, true); }

        private static Sprite PlayerSprite(PlayerData d, Color jersey, Color shorts, bool back)
        {
            const int W = 16, TH = 30;
            uint hash = Hash(d != null ? d.id : "x");
            Color32 skin = Skins[hash % (uint)Skins.Length];
            Color32 hair = Hairs[(hash / 7) % (uint)Hairs.Length];
            int style = (int)((hash / 53) % 4);
            int heightCm = d != null ? d.heightCm : 180;
            int legsH = Mathf.Clamp(3 + (heightCm - 165) / 14, 3, 5);

            Color32 jer = jersey, sho = shorts;
            Color32 jerLight = Color32.Lerp(jer, new Color32(255, 255, 255, 255), 0.4f);
            Color32 jerDark = Color32.Lerp(jer, new Color32(0, 0, 0, 255), 0.28f);
            Color32 skinDark = Color32.Lerp(skin, new Color32(120, 60, 30, 255), 0.25f);
            Color32 hairLight = Color32.Lerp(hair, new Color32(255, 255, 255, 255), 0.3f);
            var clear = new Color32(0, 0, 0, 0);
            var px = new Color32[W * TH];
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            void Fill(int x0, int y0, int w, int h, Color32 c)
            {
                for (int yy = y0; yy < y0 + h; yy++)
                    for (int xx = x0; xx < x0 + w; xx++)
                        if (xx >= 0 && xx < W && yy >= 0 && yy < TH) px[yy * W + xx] = c;
            }

            int y0 = 1;
            // zapatillas + piernas
            Fill(5, y0, 3, 2, new Color32(245, 245, 245, 255)); Fill(9, y0, 3, 2, new Color32(245, 245, 245, 255));
            Fill(5, y0, 3, 1, new Color32(60, 60, 90, 255));    Fill(9, y0, 3, 1, new Color32(60, 60, 90, 255));
            Fill(6, y0 + 2, 2, legsH - 1, skin);                 Fill(9, y0 + 2, 2, legsH - 1, skin);
            int yS = y0 + 1 + legsH;                             // pantalón
            Fill(4, yS, 8, 3, sho);
            Fill(4, yS, 1, 3, Color32.Lerp(sho, new Color32(0, 0, 0, 255), 0.25f));
            int yT = yS + 3;                                     // torso
            Fill(4, yT, 8, 6, jer);
            Fill(4, yT, 2, 6, jerDark);
            Fill(9, yT + 1, 2, 4, jerLight);
            Fill(7, yT + 2, 2, 2, jerLight);
            // brazos
            Fill(2, yT + 1, 2, 5, skin); Fill(12, yT + 1, 2, 5, skin);
            Fill(2, yT + 5, 2, 1, jer);  Fill(12, yT + 5, 2, 1, jer);
            Fill(2, yT + 1, 2, 1, skinDark); Fill(12, yT + 1, 2, 1, skinDark);
            // cabeza grande
            int yH = yT + 6;
            Fill(3, yH, 10, 9, back ? hair : skin);
            Fill(3, yH, 1, 1, clear); Fill(12, yH, 1, 1, clear);
            if (!back)
            {
                Fill(3, yH + 6, 10, 3, hair);                      // flequillo
                Fill(3, yH + 5, 1, 2, hair); Fill(12, yH + 5, 1, 2, hair);
                if (style == 1) { Fill(5, yH + 5, 2, 1, hair); Fill(9, yH + 5, 3, 1, hair); }
                Fill(5, yH + 3, 2, 2, new Color32(255, 255, 255, 255)); Fill(9, yH + 3, 2, 2, new Color32(255, 255, 255, 255));
                Fill(6, yH + 3, 1, 2, new Color32(30, 25, 40, 255));    Fill(10, yH + 3, 1, 2, new Color32(30, 25, 40, 255));
                Fill(7, yH + 1, 2, 1, skinDark);                   // boca
                if (style == 2) Fill(3, yH + 5, 10, 1, sho);       // cinta
                Fill(3, yH + 1, 1, 3, skinDark);
            }
            else
            {
                Fill(5, yH + 6, 5, 2, hairLight);
                Fill(3, yH, 10, 2, Color32.Lerp(hair, new Color32(0, 0, 0, 255), 0.25f));
                if (style == 2) Fill(3, yH + 4, 10, 1, sho);
            }
            // puntas de pelo (silueta)
            if (style == 0 || style == 3)
            {
                Fill(4, yH + 9, 2, 1, hair); Fill(7, yH + 9, 2, 2, hair); Fill(10, yH + 9, 2, 1, hair);
                if (style == 3) { Fill(5, yH + 10, 1, 1, hair); Fill(10, yH + 10, 1, 1, hair); }
            }
            else Fill(4, yH + 9, 8, 1, hair);

            // contorno oscuro
            var src = (Color32[])px.Clone();
            var outline = new Color32(28, 20, 40, 255);
            for (int y = 0; y < TH; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    if (src[y * W + x].a != 0) continue;
                    bool n = (x > 0 && src[y * W + x - 1].a != 0) || (x < W - 1 && src[y * W + x + 1].a != 0)
                          || (y > 0 && src[(y - 1) * W + x].a != 0) || (y < TH - 1 && src[(y + 1) * W + x].a != 0);
                    if (n) px[y * W + x] = outline;
                }
            }

            var tex = NewTex(W, TH);
            tex.SetPixels32(px);
            tex.Apply(false);
            return MakeSprite(tex, new Vector2(0.5f, 1f / TH));
        }
    }
}
