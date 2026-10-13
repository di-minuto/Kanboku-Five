using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>Acciones que puede mostrar un jugador. El ORDEN es el de las filas del spritesheet.</summary>
    public enum PlayerAction { Idle = 0, Run, Dribble, Pass, Shoot, Dunk, Steal, Block, Receive, Hit, Victory,
        /// <summary>Botar el balón parado (portador sin moverse). Hojas antiguas de 33 filas no la tienen: usan Idle.</summary>
        DribbleStand }

    /// <summary>Direcciones del spritesheet. Izquierda = Side con flipX (el arte mira a la DERECHA).</summary>
    public enum AnimDir { Down = 0, Up = 1, Side = 2 }

    /// <summary>
    /// FORMATO ÚNICO de spritesheet (igual para todos los personajes, así se pueden intercambiar sin tocar nada):
    ///  - Celda BASE de 28 x 40 px (hojas antiguas), hasta 6 fotogramas por fila (columnas), 33 filas = 11 acciones x 3 direcciones.
    ///  - Las hojas de mayor detalle (p. ej. Ryu: celdas de 42 x 60 px, 36 filas) se detectan solas por el tamaño de la textura:
    ///    ancho/6 = ancho de celda, alto de celda = ancho * 40/28, y se escalan a la misma altura en pantalla (PPU proporcional).
    ///  - Fila = acción * 3 + dirección (Down, Up, Side). Los pies tocan la fila (alto de celda - 3) (pivote abajo-centro).
    ///  - Colores clave (se sustituyen por los del equipo): camiseta magenta, detalles cian, pantalón verde.
    /// </summary>
    public static class SheetLayout
    {
        public const int CellW = 28, CellH = 40, MaxFrames = 6, FeetRow = 37;   // celda BASE
        public const float RunReferenceSpeed = 5f;   // u/s a los que Run/Dribble se reproducen a su fps nominal
        public const float PixelsPerUnit = 16f;

        public struct Clip { public int frames; public float fps; public bool loop; public Clip(int n, float f, bool l) { frames = n; fps = f; loop = l; } }

        // mismo orden que PlayerAction
        public static readonly Clip[] Clips =
        {
            new Clip(4, 5f,  true),   // Idle
            new Clip(6, 12f, true),   // Run
            new Clip(6, 12f, true),   // Dribble
            new Clip(4, 14f, false),  // Pass
            new Clip(5, 11f, false),  // Shoot
            new Clip(5, 10f, false),  // Dunk
            new Clip(4, 14f, false),  // Steal
            new Clip(4, 10f, false),  // Block
            new Clip(3, 10f, false),  // Receive
            new Clip(3, 8f,  false),  // Hit
            new Clip(4, 8f,  true),   // Victory
            new Clip(6, 12f, true),   // DribbleStand
        };
        public static int Rows => Clips.Length * 3;   // filas de la hoja más completa (36)
        public static float Duration(PlayerAction a) { var c = Clips[(int)a]; return c.frames / c.fps; }
    }

    /// <summary>Sprites ya cortados y teñidos con los colores de un equipo para UN personaje.</summary>
    public class PlayerSpriteSet
    {
        public readonly string name;
        private readonly Texture2D tex;
        private readonly Sprite[] sprites = new Sprite[SheetLayout.Rows * SheetLayout.MaxFrames];
        public float SpriteHeight => 29f / SheetLayout.PixelsPerUnit;   // altura visible común: todos los personajes miden lo mismo en pantalla
        private readonly int cellW, cellH, feetRow, rowsAvailable;
        private readonly float ppu;
        /// <summary>true si la hoja trae la fila DribbleStand (hojas nuevas): sólo entonces el balón se sincroniza con la mano de la animación.</summary>
        public bool SupportsBallSync => rowsAvailable >= ((int)PlayerAction.DribbleStand + 1) * 3;
        public float PixelsPerUnit => ppu;

        // colores clave del spritesheet
        private static readonly Color32 KJersey = new Color32(230, 0, 230, 255), KJerseyL = new Color32(255, 130, 255, 255), KJerseyD = new Color32(140, 0, 140, 255);
        private static readonly Color32 KTrim = new Color32(0, 230, 230, 255), KShorts = new Color32(0, 200, 0, 255), KShortsD = new Color32(0, 120, 0, 255);

        public PlayerSpriteSet(string name, Texture2D source, Color jersey, Color shorts)
        {
            this.name = name;
            var src = ReadableCopy(source);
            var px = src.GetPixels32();
            Color32 j = jersey, jl = Color.Lerp(jersey, Color.white, 0.35f), jd = Color.Lerp(jersey, Color.black, 0.3f);
            Color32 s = shorts, sd = Color.Lerp(shorts, Color.black, 0.3f);
            float lum = jersey.r * 0.3f + jersey.g * 0.59f + jersey.b * 0.11f;
            Color32 trim = lum < 0.55f ? new Color32(255, 255, 255, 255) : new Color32(30, 30, 60, 255);
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a < 200) continue;
                if (Near(c, KJersey)) px[i] = j; else if (Near(c, KJerseyL)) px[i] = jl; else if (Near(c, KJerseyD)) px[i] = jd;
                else if (Near(c, KTrim)) px[i] = trim;
                else if (Near(c, KShorts)) px[i] = s; else if (Near(c, KShortsD)) px[i] = sd;
            }
            src.SetPixels32(px); src.Apply();
            // tamaño de celda según la textura (hojas antiguas 168 px de ancho -> 28x40; Ryu 252 -> 42x60)
            cellW = Mathf.Max(1, src.width / SheetLayout.MaxFrames);
            cellH = Mathf.RoundToInt(cellW * (float)SheetLayout.CellH / SheetLayout.CellW);
            rowsAvailable = Mathf.Min(SheetLayout.Rows, src.height / cellH);
            feetRow = cellH - (SheetLayout.CellH - SheetLayout.FeetRow);
            ppu = SheetLayout.PixelsPerUnit * cellH / SheetLayout.CellH;
            src.filterMode = FilterMode.Point; src.wrapMode = TextureWrapMode.Clamp;
            tex = src;
        }

        private static bool Near(Color32 a, Color32 b) { return Mathf.Abs(a.r - b.r) < 9 && Mathf.Abs(a.g - b.g) < 9 && Mathf.Abs(a.b - b.b) < 9; }

        private static Texture2D ReadableCopy(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        public bool Has(PlayerAction a) { return ((int)a * 3 + 2) < rowsAvailable; }

        public Sprite Get(PlayerAction a, AnimDir d, int frame)
        {
            if (!Has(a)) a = PlayerAction.Idle;   // hoja antigua sin esa fila (solo DribbleStand)
            int n = SheetLayout.Clips[(int)a].frames;
            frame = Mathf.Clamp(frame, 0, n - 1);
            int row = (int)a * 3 + (int)d;
            int idx = row * SheetLayout.MaxFrames + frame;
            var sp = sprites[idx];
            if (sp == null)
            {
                float y = tex.height - (row + 1) * cellH;
                var rect = new Rect(frame * cellW, y, cellW, cellH);
                var pivot = new Vector2(0.5f, (cellH - 1 - feetRow - 0.5f) / cellH + 0.01f);
                sp = Sprite.Create(tex, rect, pivot, ppu);
                sp.name = $"{name}_{a}_{d}_{frame}";
                sprites[idx] = sp;
            }
            return sp;
        }
    }

    /// <summary>Elige la hoja de sprites de cada jugador (PlayerData.spriteSheet, o una de Resources/PlayerSheets según su id) y la tiñe con los colores del equipo.</summary>
    public static class PlayerSheetLibrary
    {
        private static Texture2D[] all;
        private static readonly Dictionary<string, Texture2D> own = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, PlayerSpriteSet> cache = new Dictionary<string, PlayerSpriteSet>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { all = null; cache.Clear(); own.Clear(); }

        public static PlayerSpriteSet Get(PlayerData pd, Color jersey, Color shorts)
        {
            Texture2D t = pd != null ? pd.spriteSheet : null;
            // hoja propia del jugador: Resources/PlayerSheets/Players/<id>.png
            if (t == null && pd != null && !string.IsNullOrEmpty(pd.id))
            {
                if (!own.TryGetValue(pd.id, out t)) { t = Resources.Load<Texture2D>("PlayerSheets/Players/" + pd.id); own[pd.id] = t; }
            }
            if (t == null)
            {
                if (all == null)
                {
                    var pool = new List<Texture2D>();
                    foreach (var x in Resources.LoadAll<Texture2D>("PlayerSheets")) if (x.name.StartsWith("char_")) pool.Add(x);
                    all = pool.ToArray();
                    System.Array.Sort(all, (a, b) => string.CompareOrdinal(a.name, b.name));
                }
                if (all.Length == 0) return null;
                uint h = 2166136261;
                string id = pd != null ? (string.IsNullOrEmpty(pd.id) ? pd.name : pd.id) : "x";
                foreach (char ch in id) { h ^= ch; h *= 16777619; }
                t = all[h % (uint)all.Length];
            }
            string key = t.name + "|" + ColorUtility.ToHtmlStringRGB(jersey) + "|" + ColorUtility.ToHtmlStringRGB(shorts);
            if (!cache.TryGetValue(key, out var set) || set == null)
            {
                set = new PlayerSpriteSet(t.name, t, jersey, shorts);
                cache[key] = set;
            }
            return set;
        }
    }
}
