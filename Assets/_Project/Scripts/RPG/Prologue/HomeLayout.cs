using System.Collections.Generic;
using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>
    /// Plano procedural de la casa de Ryu (pixel art, tiles de 16 px, filtro Point). Dos plantas en la misma
    /// cuadrícula: planta alta (x 0..25: dormitorio + pasillo con escaleras) y planta baja (x 32..57: recibidor
    /// con puerta de entrada + salón-cocina). Solo guarda datos y dibuja; la lógica está en PrologueController.
    /// Las coordenadas de mundo son unidades de tile (1 unidad = 1 tile = 16 px).
    /// </summary>
    public class HomeLayout
    {
        public const int Tile = 16;
        public const int FloorW = 26, FloorH = 14;
        public const int GroundX = 32;                 // desplazamiento X de la planta baja
        public const int MapW = GroundX + FloorW, MapH = FloorH;

        public enum T : byte { Void, Wood, Tiles, Wall, Stairs, FrontDoor }

        public class Furn
        {
            public string name; public RectInt r; public Color color; public bool solid = true;
            public Furn(string name, int x, int y, int w, int h, Color c, bool solid = true) { this.name = name; r = new RectInt(x, y, w, h); color = c; this.solid = solid; }
        }

        public readonly T[,] tiles = new T[MapW, MapH];
        public readonly List<Furn> furniture = new List<Furn>();
        private readonly bool[,] blocked = new bool[MapW, MapH];

        // ---------------------------------------------------------------- Zonas y puntos clave (mundo)
        public static Rect Ground(Rect r) { return new Rect(r.x + GroundX, r.y, r.width, r.height); }
        public static Vector2 G(float x, float y) { return new Vector2(x + GroundX, y); }

        /// <summary>Puerta del dormitorio (al cruzarla Ryu "sale" de la habitación).</summary>
        public static readonly float BedroomExitX = 13.6f;
        /// <summary>Escaleras de la planta alta (bajan).</summary>
        public static readonly Rect StairsDown = new Rect(22, 1, 3, 3);
        /// <summary>Escaleras de la planta baja (suben).</summary>
        public static readonly Rect StairsUp = Ground(new Rect(1, 9, 3, 3));
        /// <summary>Pie de las escaleras: aquí empiezan las voces del salón.</summary>
        public static readonly Rect OverhearZone = Ground(new Rect(1, 6, 6, 3));

        public HomeLayout()
        {
            BuildTiles();
            BuildFurniture();
            for (int x = 0; x < MapW; x++)
                for (int y = 0; y < MapH; y++)
                    blocked[x, y] = tiles[x, y] == T.Void || tiles[x, y] == T.Wall;
            foreach (var f in furniture)
                if (f.solid)
                    for (int x = f.r.xMin; x < f.r.xMax; x++)
                        for (int y = f.r.yMin; y < f.r.yMax; y++)
                            if (x >= 0 && y >= 0 && x < MapW && y < MapH) blocked[x, y] = true;
        }

        public bool Solid(int x, int y)
        {
            if (x < 0 || y < 0 || x >= MapW || y >= MapH) return true;
            return blocked[x, y];
        }

        // ---------------------------------------------------------------- Construcción del plano
        private void Fill(int x, int y, int w, int h, T t)
        {
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++)
                    if (i >= 0 && j >= 0 && i < MapW && j < MapH) tiles[i, j] = t;
        }

        private void BuildTiles()
        {
            Fill(0, 0, MapW, MapH, T.Void);

            // ---- Planta alta: dormitorio (x1..12, y1..12) + pasillo (x14..24, y1..7)
            Fill(0, 0, 14, 14, T.Wall);
            Fill(1, 1, 12, 12, T.Wood);
            Fill(13, 0, 13, 9, T.Wall);
            Fill(14, 1, 11, 7, T.Wood);
            Fill(14, 7, 11, 1, T.Wall);         // pared de 2 tiles: la fila de abajo (y7) es muro
            Fill(13, 5, 1, 2, T.Wood);          // puerta del dormitorio
            Fill(22, 1, 3, 3, T.Stairs);        // escaleras (bajan)

            // ---- Planta baja: recibidor (x1..6) + salón-cocina (x8..24)
            int gx = GroundX;
            Fill(gx, 0, FloorW, FloorH, T.Wall);
            Fill(gx + 1, 1, 6, 12, T.Wood);
            Fill(gx + 8, 1, 17, 12, T.Wood);
            Fill(gx + 7, 5, 1, 3, T.Wood);      // hueco entre recibidor y salón
            Fill(gx + 8, 9, 9, 4, T.Tiles);     // cocina
            Fill(gx + 1, 9, 3, 3, T.Stairs);    // escaleras (suben)
            Fill(gx + 3, 0, 2, 1, T.FrontDoor); // puerta de entrada
            // paredes de 2 tiles de alto (y12-13): la fila y12 es muro, no se puede pisar
            Fill(1, 12, 12, 1, T.Wall);
            Fill(gx + 1, 12, 6, 1, T.Wall);
            Fill(gx + 8, 12, 17, 1, T.Wall);
        }

        private static readonly Color Blue = new Color(0.25f, 0.45f, 0.75f);
        private static readonly Color Wood2 = new Color(0.50f, 0.34f, 0.22f);
        private static readonly Color Cream = new Color(0.90f, 0.86f, 0.74f);

        private void BuildFurniture()
        {
            // ---- Dormitorio
            furniture.Add(new Furn("rug", 4, 4, 6, 4, new Color(0.78f, 0.34f, 0.30f), false));
            furniture.Add(new Furn("bed", 1, 9, 3, 4, Blue));
            furniture.Add(new Furn("desk", 7, 11, 4, 2, Wood2));
            furniture.Add(new Furn("chair", 8, 10, 1, 1, new Color(0.40f, 0.30f, 0.25f), false));
            furniture.Add(new Furn("shelf", 1, 1, 1, 4, new Color(0.45f, 0.30f, 0.20f)));
            furniture.Add(new Furn("wardrobe", 11, 1, 2, 3, new Color(0.62f, 0.50f, 0.38f)));
            // ---- Pasillo
            furniture.Add(new Furn("rug", 15, 3, 6, 2, new Color(0.35f, 0.50f, 0.62f), false));
            furniture.Add(new Furn("cabinet", 16, 7, 3, 1, Wood2));
            furniture.Add(new Furn("plant", 24, 7, 1, 1, new Color(0.25f, 0.55f, 0.28f)));
            // ---- Recibidor y salón (coordenadas locales de la planta baja)
            furniture.Add(new Furn("shoes", GX(5), 1, 2, 1, new Color(0.55f, 0.42f, 0.32f)));
            furniture.Add(new Furn("rack", GX(1), 1, 1, 2, new Color(0.45f, 0.30f, 0.20f)));
            furniture.Add(new Furn("rug", GX(10), 2, 7, 3, new Color(0.55f, 0.65f, 0.45f), false));
            furniture.Add(new Furn("counter", GX(9), 12, 7, 1, new Color(0.85f, 0.85f, 0.88f)));
            furniture.Add(new Furn("fridge", GX(16), 11, 2, 2, new Color(0.88f, 0.90f, 0.93f)));
            furniture.Add(new Furn("table", GX(12), 6, 4, 2, Wood2));
            furniture.Add(new Furn("chair", GX(11), 6, 1, 1, new Color(0.40f, 0.30f, 0.25f), false));
            furniture.Add(new Furn("chair", GX(16), 7, 1, 1, new Color(0.40f, 0.30f, 0.25f), false));
            furniture.Add(new Furn("tv", GX(19), 12, 4, 1, new Color(0.15f, 0.16f, 0.22f)));
            furniture.Add(new Furn("coffee", GX(19), 10, 4, 1, new Color(0.55f, 0.38f, 0.28f)));
            furniture.Add(new Furn("sofa", GX(19), 8, 4, 1, new Color(0.70f, 0.32f, 0.30f)));
            furniture.Add(new Furn("plant", GX(24), 12, 1, 1, new Color(0.25f, 0.55f, 0.28f)));
            furniture.Add(new Furn("plant", GX(8), 1, 1, 1, new Color(0.25f, 0.55f, 0.28f)));
        }

        private static int GX(int x) { return x + GroundX; }

        // ---------------------------------------------------------------- Dibujo
        /// <summary>Genera el sprite de una planta (0 = alta, 1 = baja). Pivote abajo-izquierda, 16 px por unidad.</summary>
        public Sprite RenderFloor(int floor)
        {
            int ox = floor == 0 ? 0 : GroundX;
            int w = FloorW * Tile, h = FloorH * Tile;
            var px = new Color[w * h];
            for (int tx = 0; tx < FloorW; tx++)
                for (int ty = 0; ty < FloorH; ty++)
                    PaintTile(px, w, tx, ty, tiles[ox + tx, ty], ox + tx);
            PaintWallDecor(px, w, floor);
            // 1º alfombras, 2º sombras de los muebles, 3º muebles (así la sombra cae sobre suelo y alfombra)
            foreach (var f in furniture)
                if (f.name == "rug" && InFloor(f, ox)) PaintFurn(px, w, f, ox);
            foreach (var f in furniture)
                if (f.name != "rug" && f.solid && InFloor(f, ox)) PaintShadow(px, w, f, ox);
            foreach (var f in furniture)
                if (f.name != "rug" && InFloor(f, ox)) PaintFurn(px, w, f, ox);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "HomeFloor" + floor };
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, Tile);
        }

        private static bool InFloor(Furn f, int ox) { return f.r.xMin >= ox && f.r.xMax <= ox + FloorW; }

        private T At(int x, int y) { return (x < 0 || y < 0 || x >= MapW || y >= MapH) ? T.Void : tiles[x, y]; }

        private static bool Walkable(T t) { return t == T.Wood || t == T.Tiles || t == T.Stairs || t == T.FrontDoor; }

        private static float Hash(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; return ((h & 0xFFFF) / 65535f); } }

        private static void Px(Color[] px, int stride, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= stride || y * stride + x >= px.Length) return;
            c.a = 1f; px[y * stride + x] = c;
        }

        private static void Rectf(Color[] px, int stride, int x, int y, int w, int h, Color c)
        {
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++) Px(px, stride, i, j, c);
        }

        private static void Dim(Color[] px, int stride, int x, int y, float k)
        {
            if (x < 0 || y < 0 || x >= stride || y * stride + x >= px.Length) return;
            var c = px[y * stride + x];
            px[y * stride + x] = new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        private static Color Shade(Color c, float k) { return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f); }
        private static Color Col(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        // ---------------------------------------------------------------- Tiles
        private void PaintTile(Color[] px, int stride, int tx, int ty, T t, int gx)
        {
            int x0 = tx * Tile, y0 = ty * Tile;
            bool wallN = At(gx, ty + 1) == T.Wall, wallW = At(gx - 1, ty) == T.Wall, wallE = At(gx + 1, ty) == T.Wall;
            for (int i = 0; i < Tile; i++)
                for (int j = 0; j < Tile; j++)
                {
                    Color c;
                    switch (t)
                    {
                        case T.Wood:
                        {
                            int plank = ty * 2 + j / 8;
                            int gxp = gx * 16 + i;
                            int offs = (int)(Hash(plank, 5) * 48f);
                            int seg = (gxp + offs) / 48;
                            float tone = 0.94f + Hash(seg, plank) * 0.13f;                          // cada tabla un tono
                            c = Col(158, 98, 64) * tone;
                            if (j % 8 == 0) c = Col(128, 78, 52);                                   // junta entre tablas
                            else if (j % 8 == 7) c *= 1.08f;                                        // brillo de borde
                            if ((gxp + offs) % 48 == 0 && j % 8 != 0) c = Col(130, 80, 54);         // junta de testa
                            if (Hash(gxp, ty * 16 + j) < 0.05f) c *= 0.88f;                         // veta
                            else if (Hash(gxp, ty * 16 + j + 77) < 0.03f) c *= 1.12f;
                            break;
                        }
                        case T.Tiles:
                        {
                            bool alt = ((i / 8) + (j / 8) + gx + ty) % 2 == 0;
                            c = alt ? Col(228, 232, 224) : Col(196, 214, 210);
                            if (i % 8 == 0 || j % 8 == 0) c *= 0.88f;                               // junta
                            else if (i % 8 == 1 && j % 8 == 6 && alt) c = Col(250, 252, 248);       // destello
                            break;
                        }
                        case T.Stairs:
                        {
                            int sj = j % 4;
                            c = sj == 3 ? Col(214, 162, 104) : (sj == 2 ? Col(188, 134, 84) : Col(120, 78, 48));   // huella clara + contrahuella
                            if (sj == 0) c = Col(86, 54, 34);
                            if (i <= 1 || i >= Tile - 2) c = (i == 0 || i == Tile - 1) ? Col(52, 32, 22) : Col(110, 70, 44);   // barandilla
                            break;
                        }
                        case T.FrontDoor:
                        {
                            c = Col(98, 58, 38);
                            if (i < 2 || i > 13 || j > 13) c = Col(224, 208, 152);                  // marco
                            else if ((i >= 3 && i <= 12 && j >= 7 && j <= 12)) c = Col(150, 200, 224); // ventanuco
                            else if (i == 7 || i == 8) c *= 0.9f;
                            if (i >= 3 && i <= 12 && j >= 7 && j <= 12 && (i == 7 || i == 8 || j == 9)) c = Col(224, 208, 152);
                            if (i == 12 && j >= 3 && j <= 5) c = Col(250, 220, 90);                  // pomo
                            if (j < 2) c = Col(60, 38, 28);                                           // umbral
                            break;
                        }
                        case T.Wall:
                        {
                            bool lower = Walkable(At(gx, ty - 1));
                            bool upper = !lower && At(gx, ty - 1) == T.Wall && Walkable(At(gx, ty - 2)) && At(gx - 1, ty) != T.Void;
                            bool face = lower || upper;
                            if (face)
                            {
                                // pared de 2 tiles: papel azul con tablones, friso de madera con paneles abajo, moldura oscura arriba
                                int wy = lower ? j : j + Tile;          // altura dentro de la pared (0..31)
                                c = Col(98, 140, 182);
                                if (wy % 6 == 0) c = Col(84, 124, 166);                                // tablón
                                if ((i + (wy / 6) * 7) % 13 == 0 && wy % 6 != 0) c = Col(108, 152, 194);
                                if (Hash(gx * 16 + i, ty * 16 + j) < 0.05f) c = Col(124, 168, 208);
                                if (wy >= 29) c = wy == 31 ? Col(54, 32, 24) : (wy == 30 ? Col(150, 100, 68) : Col(110, 70, 48));   // moldura superior
                                if (wy <= 11)                                                            // friso
                                {
                                    c = Col(142, 90, 60);
                                    int pi = i % 16;
                                    if (wy == 11) c = Col(200, 138, 92);                                // remate claro
                                    else if (wy == 10) c = Col(96, 58, 40);
                                    if (wy >= 2 && wy <= 8 && (pi == 2 || pi == 13)) c = Col(104, 64, 44);
                                    if ((wy == 2 || wy == 8) && pi >= 2 && pi <= 13) c = Col(104, 64, 44);
                                    if (wy >= 3 && wy <= 7 && pi >= 3 && pi <= 6) c = Col(156, 100, 68);   // relieve del panel
                                    if (wy == 0) c = Col(70, 42, 30);
                                }
                            }
                            else
                            {
                                // grosor del muro visto desde arriba: marco de madera clara con contorno
                                c = Col(176, 118, 76);
                                bool eN = Walkable(At(gx, ty - 1)), eE = Walkable(At(gx + 1, ty)), eW = Walkable(At(gx - 1, ty)), eS = Walkable(At(gx, ty + 1));
                                if (eS && j >= 14) c = Col(60, 36, 26);
                                if (eE && i >= 14) c = Col(60, 36, 26);
                                if (eW && i <= 1) c = Col(60, 36, 26);
                                if (eS && j >= 12 && j < 14) c = Col(206, 148, 100);
                                if (eE && i >= 12 && i < 14) c = Col(206, 148, 100);
                                if (eW && i >= 2 && i < 4) c = Col(206, 148, 100);
                                if (Hash(gx * 16 + i, ty * 16 + j) < 0.06f) c *= 0.92f;
                            }
                            break;
                        }
                        default:
                            c = Col(12, 14, 24);
                            break;
                    }
                    // oclusión ambiental: el suelo se oscurece junto a las paredes
                    if (t == T.Wood || t == T.Tiles)
                    {
                        float k = 1f;
                        if (wallN) { if (j >= 14) k *= 0.70f; else if (j >= 12) k *= 0.82f; else if (j >= 10) k *= 0.93f; }
                        if (wallW) { if (i <= 0) k *= 0.76f; else if (i <= 2) k *= 0.88f; }
                        if (wallE) { if (i >= 15) k *= 0.76f; else if (i >= 13) k *= 0.88f; }
                        c *= k;
                    }
                    Px(px, stride, x0 + i, y0 + j, c);
                }
        }

        // ---------------------------------------------------------------- Muebles
        private void PaintShadow(Color[] px, int stride, Furn f, int ox)
        {
            int x0 = (f.r.xMin - ox) * Tile, y0 = f.r.yMin * Tile, w = f.r.width * Tile;
            for (int i = 2; i < w + 3; i++)
                for (int j = 1; j <= 4; j++)
                    Dim(px, stride, x0 + i, y0 - j + 2, j <= 2 ? 0.66f : 0.82f);
            for (int j = 2; j < f.r.height * Tile - 2; j++)
                Dim(px, stride, x0 + w, y0 + j, 0.80f);
        }

        // caja con tapa clara, frente y contorno (base de casi todos los muebles)
        private static void Block(Color[] px, int stride, int x, int y, int w, int h, Color c, int cap)
        {
            Rectf(px, stride, x, y, w, h, Shade(c, 0.42f));                                // contorno
            Rectf(px, stride, x + 1, y + 1, w - 2, h - 2, c);                              // frente
            Rectf(px, stride, x + 1, y + h - 1 - cap, w - 2, cap, Shade(c, 1.22f));        // tapa
            Rectf(px, stride, x + 1, y + h - 2 - cap, w - 2, 1, Shade(c, 0.78f));          // arista
            Rectf(px, stride, x + 1, y + 1, w - 2, 1, Shade(c, 0.72f));                    // base
            Rectf(px, stride, x + w - 3, y + 2, 2, h - 4 - cap, Shade(c, 0.88f));          // lado en sombra
        }

        private void PaintFurn(Color[] px, int stride, Furn f, int ox)
        {
            int x0 = (f.r.xMin - ox) * Tile, y0 = f.r.yMin * Tile, w = f.r.width * Tile, h = f.r.height * Tile;
            Color c = f.color;

            switch (f.name)
            {
                case "rug":
                {
                    Rectf(px, stride, x0 + 2, y0 + 2, w - 4, h - 4, Shade(c, 0.78f));              // borde
                    Rectf(px, stride, x0 + 4, y0 + 4, w - 8, h - 8, c);
                    Rectf(px, stride, x0 + 7, y0 + 7, w - 14, h - 14, Shade(c, 1.12f));
                    for (int i = x0 + 9; i < x0 + w - 9; i += 6)                                    // dibujo de rombos
                        for (int j = y0 + 9; j < y0 + h - 9; j += 6) { Px(px, stride, i, j, Shade(c, 0.82f)); Px(px, stride, i + 1, j, Shade(c, 0.82f)); Px(px, stride, i, j + 1, Shade(c, 0.82f)); }
                    for (int i = x0 + 3; i < x0 + w - 3; i += 2) { Px(px, stride, i, y0 + 1, Shade(c, 0.7f)); Px(px, stride, i, y0 + h - 2, Shade(c, 0.7f)); }   // flecos
                    return;
                }
                case "plant":
                {
                    Rectf(px, stride, x0 + 3, y0 + 1, 10, 7, Col(70, 36, 28));                      // maceta roja con contorno
                    Rectf(px, stride, x0 + 4, y0 + 2, 8, 5, Col(176, 70, 52));
                    Rectf(px, stride, x0 + 4, y0 + 6, 8, 2, Col(214, 104, 76));
                    Rectf(px, stride, x0 + 4, y0 + 2, 8, 1, Col(120, 44, 36));
                    Color d = Col(30, 80, 40), m = Col(64, 160, 70), l = Col(132, 214, 96);
                    int[][] leaf = { new[]{ -6, 4, 4 }, new[]{ 6, 4, 4 }, new[]{ 0, 8, 5 }, new[]{ -3, 11, 4 }, new[]{ 4, 11, 4 } };  // dx, dy, radio
                    foreach (var lf in leaf)
                        for (int i = -lf[2]; i <= lf[2]; i++)
                            for (int j = -lf[2]; j <= lf[2]; j++)
                                if (i * i * 0.8f + j * j <= lf[2] * lf[2])
                                {
                                    int px_ = x0 + 8 + lf[0] + i, py_ = y0 + 7 + lf[1] + j;
                                    Color lc = (i * i * 0.8f + j * j > (lf[2] - 1) * (lf[2] - 1)) ? d : ((i < 0 && j > 0) ? l : m);
                                    Px(px, stride, px_, py_, lc);
                                }
                    return;
                }
                case "chair":
                {
                    Rectf(px, stride, x0 + 3, y0 + 3, 10, 8, Shade(c, 0.5f));
                    Rectf(px, stride, x0 + 4, y0 + 4, 8, 6, c);                                     // asiento
                    Rectf(px, stride, x0 + 4, y0 + 10, 8, 3, Shade(c, 0.75f));                       // respaldo
                    Rectf(px, stride, x0 + 4, y0 + 12, 8, 1, Shade(c, 1.2f));
                    Rectf(px, stride, x0 + 4, y0 + 1, 2, 3, Shade(c, 0.5f)); Rectf(px, stride, x0 + 10, y0 + 1, 2, 3, Shade(c, 0.5f));   // patas
                    return;
                }
            }

            switch (f.name)
            {
                case "bed":
                {
                    Rectf(px, stride, x0, y0, w, h, Col(70, 44, 32));                                // marco
                    Rectf(px, stride, x0 + 1, y0 + 1, w - 2, h - 2, Col(126, 84, 56));
                    Rectf(px, stride, x0 + 1, y0 + h - 7, w - 2, 6, Col(150, 100, 66));              // cabecero
                    Rectf(px, stride, x0 + 1, y0 + h - 7, w - 2, 1, Col(176, 124, 84));
                    Rectf(px, stride, x0 + 4, y0 + 5, w - 8, h - 14, Col(238, 238, 244));           // sábana
                    Color mt = Col(70, 120, 196);
                    Rectf(px, stride, x0 + 4, y0 + 3, w - 8, h - 27, mt);                             // manta
                    Rectf(px, stride, x0 + 4, y0 + h - 25, w - 8, 3, Shade(mt, 1.3f));              // dobladillo
                    Rectf(px, stride, x0 + 4, y0 + h - 26, w - 8, 1, Shade(mt, 0.7f));
                    for (int i = x0 + 8; i < x0 + w - 6; i += 8) Rectf(px, stride, i, y0 + 5, 2, h - 31, Shade(mt, 0.86f));   // rayas
                    Rectf(px, stride, x0 + 4, y0 + 3, w - 8, 1, Shade(mt, 0.6f));
                    Rectf(px, stride, x0 + 6, y0 + h - 20, 16, 10, Col(250, 250, 255));             // almohadas
                    Rectf(px, stride, x0 + 25, y0 + h - 20, 16, 10, Col(250, 250, 255));
                    Rectf(px, stride, x0 + 6, y0 + h - 20, 16, 1, Col(190, 194, 214)); Rectf(px, stride, x0 + 25, y0 + h - 20, 16, 1, Col(190, 194, 214));
                    Rectf(px, stride, x0 + 20, y0 + h - 18, 2, 7, Col(214, 218, 232)); Rectf(px, stride, x0 + 39, y0 + h - 18, 2, 7, Col(214, 218, 232));
                    return;
                }
                case "desk":
                {
                    Block(px, stride, x0, y0, w, h, c, 10);
                    Rectf(px, stride, x0 + 18, y0 + 1, w - 38, h - 12, Shade(c, 0.35f));            // hueco para las piernas
                    Rectf(px, stride, x0 + w - 18, y0 + 3, 14, 7, Shade(c, 1.05f));                  // cajones
                    Rectf(px, stride, x0 + w - 18, y0 + 3, 14, 1, Shade(c, 0.6f)); Rectf(px, stride, x0 + w - 18, y0 + 9, 14, 1, Shade(c, 0.6f));
                    Rectf(px, stride, x0 + w - 13, y0 + 6, 4, 1, Col(246, 214, 110)); Rectf(px, stride, x0 + w - 13, y0 + 4, 4, 1, Col(246, 214, 110));
                    Rectf(px, stride, x0 + 6, y0 + h - 9, 20, 7, Col(250, 248, 238));                // cuaderno de jugadas
                    Rectf(px, stride, x0 + 6, y0 + h - 9, 20, 1, Col(200, 196, 180));
                    Rectf(px, stride, x0 + 6, y0 + h - 9, 2, 7, Col(220, 60, 50));
                    for (int k = 0; k < 4; k++) Px(px, stride, x0 + 11 + k * 3, y0 + h - 6 + (k % 2), Col(220, 70, 50));
                    Rectf(px, stride, x0 + 32, y0 + h - 8, 5, 6, Col(74, 110, 190)); Rectf(px, stride, x0 + 33, y0 + h - 3, 1, 3, Col(240, 210, 60)); Rectf(px, stride, x0 + 35, y0 + h - 3, 1, 4, Col(232, 80, 70));   // taza con lápices
                    Rectf(px, stride, x0 + 44, y0 + h - 7, 8, 4, Col(60, 66, 80)); Rectf(px, stride, x0 + 46, y0 + h - 4, 4, 3, Col(230, 220, 120));   // lámpara
                    return;
                }
                case "shelf":
                {
                    Rectf(px, stride, x0, y0, w, h, Col(70, 44, 30));
                    Rectf(px, stride, x0 + 1, y0 + 1, w - 2, h - 2, Col(96, 62, 42));
                    for (int row = 0; row < 4; row++)
                    {
                        int sy = y0 + 2 + row * 15;
                        Rectf(px, stride, x0 + 2, sy + 12, w - 4, 2, Col(150, 104, 70));             // balda
                        int bx = x0 + 2;
                        int n = 0;
                        while (bx < x0 + w - 3)
                        {
                            float r1 = Hash(row * 7 + n, 3), r2 = Hash(n, row * 5 + 1);
                            int bw = 2 + (int)(r1 * 2f), bh = 7 + (int)(r2 * 4f);
                            if (row == 3 && n == 2) { Rectf(px, stride, bx, sy, 5, 5, Col(226, 112, 40)); bx += 6; n++; continue; }   // balón de adorno
                            Color bc = Color.HSVToRGB(Hash(n * 3, row + 9), 0.55f, 0.85f);
                            Rectf(px, stride, bx, sy, bw, bh, bc); Rectf(px, stride, bx, sy, bw, 1, Shade(bc, 0.7f)); Rectf(px, stride, bx, sy + bh - 1, bw, 1, Shade(bc, 1.2f));
                            bx += bw + (Hash(n, 11) < 0.25f ? 1 : 0); n++;
                        }
                    }
                    return;
                }
                case "wardrobe":
                {
                    Block(px, stride, x0, y0, w, h, c, 4);
                    int dw = w / 2 - 3;
                    for (int d = 0; d < 2; d++)
                    {
                        int dx = x0 + 3 + d * (dw + 2);
                        Rectf(px, stride, dx, y0 + 4, dw, h - 12, Shade(c, 0.78f));
                        Rectf(px, stride, dx + 1, y0 + 5, dw - 2, h - 14, Shade(c, 1.0f));
                        Rectf(px, stride, dx + 2, y0 + h - 16, dw - 4, 1, Shade(c, 1.18f));
                    }
                    Rectf(px, stride, x0 + w / 2 - 4, y0 + h / 2 - 2, 2, 5, Col(246, 214, 110)); Rectf(px, stride, x0 + w / 2 + 2, y0 + h / 2 - 2, 2, 5, Col(246, 214, 110));
                    return;
                }
                case "cabinet":
                {
                    Block(px, stride, x0, y0, w, h, c, 4);
                    for (int d = 0; d < 3; d++)
                    {
                        Rectf(px, stride, x0 + 3 + d * 15, y0 + 2, 13, h - 8, Shade(c, 0.9f));
                        Rectf(px, stride, x0 + 8 + d * 15, y0 + 4, 4, 1, Col(246, 214, 110));
                    }
                    Rectf(px, stride, x0 + 6, y0 + h - 4, 4, 2, Col(250, 244, 220));                  // marco de fotos
                    Rectf(px, stride, x0 + 30, y0 + h - 4, 6, 3, Col(226, 112, 40));                  // pelota pequeña
                    return;
                }
                case "shoes":
                {
                    Block(px, stride, x0, y0, w, h, c, 3);
                    Rectf(px, stride, x0 + 3, y0 + 7, w - 6, 1, Shade(c, 0.6f));
                    for (int i = 0; i < 3; i++)
                    {
                        Rectf(px, stride, x0 + 4 + i * 9, y0 + 2, 7, 4, i == 1 ? Col(214, 60, 50) : Col(244, 244, 250));
                        Rectf(px, stride, x0 + 4 + i * 9, y0 + 2, 7, 1, Col(60, 60, 80));
                        Rectf(px, stride, x0 + 7 + i * 9, y0 + 4, 3, 1, Col(90, 130, 220));
                    }
                    return;
                }
                case "rack":
                {
                    Rectf(px, stride, x0 + 6, y0 + 2, 4, h - 4, Col(96, 62, 42));                    // perchero
                    Rectf(px, stride, x0 + 2, y0 + h - 6, 12, 2, Col(120, 80, 54));
                    Rectf(px, stride, x0 + 3, y0 + 10, 5, 14, Col(70, 100, 160)); Rectf(px, stride, x0 + 9, y0 + 12, 4, 12, Col(190, 80, 70));   // chaquetas
                    Rectf(px, stride, x0 + 3, y0 + 10, 5, 1, Col(40, 60, 100));
                    return;
                }
                case "counter":
                {
                    Block(px, stride, x0, y0, w, h, Col(236, 236, 240), 5);
                    Rectf(px, stride, x0 + 1, y0 + h - 6, w - 2, 5, Col(176, 156, 130));            // encimera
                    Rectf(px, stride, x0 + 1, y0 + h - 2, w - 2, 1, Col(204, 186, 160));
                    for (int d = 0; d < 7; d++)                                                       // puertas de armario
                    {
                        Rectf(px, stride, x0 + 2 + d * 16, y0 + 2, 13, h - 9, Col(214, 218, 226));
                        Rectf(px, stride, x0 + 11 + d * 16, y0 + 6, 2, 3, Col(120, 126, 140));
                    }
                    Rectf(px, stride, x0 + 20, y0 + h - 5, 22, 4, Col(150, 170, 196));             // fregadero
                    Rectf(px, stride, x0 + 21, y0 + h - 4, 20, 2, Col(190, 210, 232));
                    Rectf(px, stride, x0 + 30, y0 + h - 2, 2, 2, Col(170, 176, 190));                  // grifo
                    for (int b = 0; b < 2; b++) Rectf(px, stride, x0 + 66 + b * 14, y0 + h - 5, 8, 4, Col(40, 40, 48));   // fogones
                    Rectf(px, stride, x0 + 68, y0 + h - 4, 4, 2, Col(250, 120, 50));
                    return;
                }
                case "fridge":
                {
                    Block(px, stride, x0, y0, w, h, Col(222, 232, 240), 3);
                    Rectf(px, stride, x0 + 2, y0 + h / 2 - 1, w - 4, 1, Col(120, 134, 150));         // división puertas
                    Rectf(px, stride, x0 + w - 7, y0 + h / 2 + 3, 2, 9, Col(130, 140, 156)); Rectf(px, stride, x0 + w - 7, y0 + 4, 2, 9, Col(130, 140, 156));
                    Rectf(px, stride, x0 + 5, y0 + h / 2 + 5, 4, 4, Col(226, 80, 70)); Rectf(px, stride, x0 + 10, y0 + h / 2 + 8, 4, 3, Col(250, 214, 90));   // imanes
                    return;
                }
                case "table":
                {
                    Block(px, stride, x0, y0, w, h, c, 12);
                    Rectf(px, stride, x0 + 2, y0 + 5, 3, 7, Shade(c, 0.5f)); Rectf(px, stride, x0 + w - 5, y0 + 5, 3, 7, Shade(c, 0.5f));   // patas
                    Rectf(px, stride, x0 + 3, y0 + h - 12, w - 6, 9, Col(246, 236, 214));             // mantel
                    Rectf(px, stride, x0 + 3, y0 + h - 12, w - 6, 1, Col(214, 80, 70));
                    Rectf(px, stride, x0 + 3, y0 + h - 4, w - 6, 1, Col(214, 80, 70));
                    Rectf(px, stride, x0 + 9, y0 + h - 9, 8, 5, Col(252, 252, 252)); Rectf(px, stride, x0 + 47, y0 + h - 9, 8, 5, Col(252, 252, 252));          // platos
                    Rectf(px, stride, x0 + 10, y0 + h - 8, 6, 3, Col(238, 238, 244)); Rectf(px, stride, x0 + 48, y0 + h - 8, 6, 3, Col(238, 238, 244));
                    Rectf(px, stride, x0 + 26, y0 + h - 9, 10, 5, Col(214, 150, 70)); Rectf(px, stride, x0 + 27, y0 + h - 8, 8, 2, Col(238, 188, 100));   // cesta de pan
                    return;
                }
                case "tv":
                {
                    Block(px, stride, x0, y0, w, h, Col(70, 52, 44), 2);
                    Rectf(px, stride, x0 + 6, y0 + 5, w - 12, 9, Col(24, 26, 34));
                    Rectf(px, stride, x0 + 7, y0 + 6, w - 14, 7, Col(40, 62, 96));                    // pantalla
                    Rectf(px, stride, x0 + 9, y0 + 11, 12, 1, Col(120, 156, 200)); Rectf(px, stride, x0 + 9, y0 + 10, 6, 1, Col(90, 124, 170));   // reflejo
                    return;
                }
                case "coffee":
                {
                    Block(px, stride, x0, y0, w, h, c, 6);
                    Rectf(px, stride, x0 + 6, y0 + 5, 7, 5, Col(246, 246, 250)); Rectf(px, stride, x0 + 7, y0 + 7, 5, 2, Col(110, 66, 40));       // taza
                    Rectf(px, stride, x0 + 26, y0 + 5, 10, 5, Col(60, 130, 200)); Rectf(px, stride, x0 + 26, y0 + 5, 10, 1, Col(30, 80, 140));       // revista
                    return;
                }
                case "sofa":
                {
                    Rectf(px, stride, x0, y0, w, h, Shade(c, 0.42f));
                    Rectf(px, stride, x0 + 1, y0 + 1, w - 2, h - 2, Shade(c, 0.9f));
                    Rectf(px, stride, x0 + 1, y0 + h - 6, w - 2, 5, Shade(c, 0.74f));                   // respaldo
                    Rectf(px, stride, x0 + 1, y0 + h - 2, w - 2, 1, Shade(c, 1.2f));
                    for (int s = 0; s < 3; s++)                                                         // cojines del asiento
                    {
                        Rectf(px, stride, x0 + 5 + s * 18, y0 + 2, 17, 8, Shade(c, 1.12f));
                        Rectf(px, stride, x0 + 5 + s * 18, y0 + 2, 17, 1, Shade(c, 0.7f));
                        Rectf(px, stride, x0 + 6 + s * 18, y0 + 9, 15, 1, Shade(c, 1.3f));
                    }
                    Rectf(px, stride, x0 + 1, y0 + 1, 4, h - 3, Shade(c, 1.0f)); Rectf(px, stride, x0 + w - 5, y0 + 1, 4, h - 3, Shade(c, 0.8f));   // reposabrazos
                    return;
                }
                default:
                    Block(px, stride, x0, y0, w, h, c, 4);
                    return;
            }
        }

        // ---------------------------------------------------------------- Decoración de pared
        private void PaintWallDecor(Color[] px, int stride, int floor)
        {
            if (floor == 0)
            {
                PaintWindow(px, stride, 11, 12);       // ventana del dormitorio (2 tiles de ancho: x11..12)
                PaintPhoto(px, stride, 5, 12);         // foto familiar
                PaintPoster(px, stride, 8, 12);        // póster de baloncesto
                PaintPhotoSmall(px, stride, 16, 7);    // cuadros del pasillo
                PaintPhotoSmall(px, stride, 22, 7);
                PaintLamp(px, stride, 4, 12); PaintLamp(px, stride, 10, 12); PaintLamp(px, stride, 19, 7);
            }
            else
            {
                PaintWindow(px, stride, 10, 12);       // ventanas del salón
                PaintWindow(px, stride, 20, 12);
                PaintClock(px, stride, 15, 12);
                PaintPhotoSmall(px, stride, 4, 12);
                PaintLamp(px, stride, 3, 12); PaintLamp(px, stride, 13, 12); PaintLamp(px, stride, 17, 12); PaintLamp(px, stride, 24, 12);
            }
        }

        private void PaintLamp(Color[] px, int stride, int tx, int ty)
        {
            int x0 = tx * Tile + 5, y0 = ty * Tile + 13;
            Rectf(px, stride, x0 + 2, y0 + 7, 2, 4, Col(60, 36, 26));                            // soporte
            Rectf(px, stride, x0, y0 + 5, 6, 3, Col(44, 40, 52));                                // pantalla
            Rectf(px, stride, x0 + 1, y0 + 8, 4, 1, Col(30, 26, 36));
            Rectf(px, stride, x0 + 1, y0 + 2, 4, 3, Col(255, 226, 120));                         // luz
            Rectf(px, stride, x0 + 2, y0 + 3, 2, 1, Col(255, 252, 214));
        }

        private void PaintWindow(Color[] px, int stride, int tx, int ty)
        {
            int x0 = tx * Tile + 2, y0 = ty * Tile + 12, w = 2 * Tile - 4, h = 15;
            Rectf(px, stride, x0 - 1, y0 - 1, w + 2, h + 2, Col(120, 84, 60));                  // marco
            Rectf(px, stride, x0, y0, w, h, Col(142, 202, 244));
            Rectf(px, stride, x0, y0 + h - 4, w, 4, Col(190, 230, 252));                         // cielo claro
            Rectf(px, stride, x0 + 3, y0 + h - 5, 6, 2, Col(255, 255, 255)); Rectf(px, stride, x0 + 5, y0 + h - 4, 7, 2, Col(255, 255, 255));   // nube
            Rectf(px, stride, x0 + w / 2 - 1, y0, 2, h, Col(250, 244, 226));                     // travesaño
            Rectf(px, stride, x0 - 2, y0 - 2, w + 4, 1, Col(250, 244, 226));
            Rectf(px, stride, x0 - 1, y0 - 3, 5, h + 4, Col(214, 96, 90)); Rectf(px, stride, x0 + w - 4, y0 - 3, 5, h + 4, Col(214, 96, 90));   // cortinas
            Rectf(px, stride, x0 + 1, y0 - 3, 1, h + 4, Col(160, 64, 62)); Rectf(px, stride, x0 + w - 2, y0 - 3, 1, h + 4, Col(160, 64, 62));
        }

        private void PaintPhoto(Color[] px, int stride, int tx, int ty)
        {
            int x0 = tx * Tile + 2, y0 = ty * Tile + 13, w = 12, h = 9;
            Rectf(px, stride, x0 - 1, y0 - 1, w + 2, h + 2, Col(96, 62, 42));
            Rectf(px, stride, x0, y0, w, h, Col(236, 226, 200));
            Rectf(px, stride, x0 + 1, y0 + 1, 2, 5, Col(214, 84, 76)); Rectf(px, stride, x0 + 1, y0 + 6, 2, 1, Col(250, 214, 170));                  // figuras
            Rectf(px, stride, x0 + 5, y0 + 1, 2, 6, Col(60, 64, 96)); Rectf(px, stride, x0 + 5, y0 + 7, 2, 1, Col(250, 214, 170));
            Rectf(px, stride, x0 + 9, y0 + 1, 2, 3, Col(250, 190, 120)); Rectf(px, stride, x0 + 9, y0 + 4, 2, 1, Col(250, 214, 170));
            Rectf(px, stride, x0 + 8, y0 + 7, 3, 1, Col(226, 70, 70));                                                                              // farolillo
        }

        private void PaintPhotoSmall(Color[] px, int stride, int tx, int ty)
        {
            int x0 = tx * Tile + 4, y0 = ty * Tile + 14, w = 8, h = 7;
            Rectf(px, stride, x0 - 1, y0 - 1, w + 2, h + 2, Col(120, 84, 60));
            Rectf(px, stride, x0, y0, w, h, Col(190, 214, 190));
            Rectf(px, stride, x0, y0, w, 3, Col(170, 206, 236)); Rectf(px, stride, x0 + 1, y0 + 3, 3, 2, Col(90, 150, 90));
        }

        private void PaintPoster(Color[] px, int stride, int tx, int ty)
        {
            int x0 = tx * Tile + 3, y0 = ty * Tile + 12, w = 10, h = 13;
            Rectf(px, stride, x0, y0, w, h, Col(36, 44, 92));
            Rectf(px, stride, x0, y0 + h - 1, w, 1, Col(250, 244, 226));
            Rectf(px, stride, x0 + 3, y0 + h - 4, 4, 1, Col(250, 244, 226)); Rectf(px, stride, x0 + 3, y0 + h - 5, 1, 1, Col(250, 244, 226)); Rectf(px, stride, x0 + 6, y0 + h - 5, 1, 1, Col(250, 244, 226));    // aro
            Rectf(px, stride, x0 + 4, y0 + 3, 3, 3, Col(238, 122, 50)); Rectf(px, stride, x0 + 5, y0 + 4, 1, 1, Col(60, 30, 20));                          // balón
        }

        private void PaintClock(Color[] px, int stride, int tx, int ty)
        {
            int cx = tx * Tile + 8, cy = ty * Tile + 19;
            for (int i = -4; i <= 4; i++)
                for (int j = -4; j <= 4; j++)
                {
                    float d = i * i + j * j;
                    if (d <= 20) Px(px, stride, cx + i, cy + j, d > 14 ? Col(96, 62, 42) : Col(250, 246, 232));
                }
            Rectf(px, stride, cx, cy, 1, 3, Col(40, 40, 50)); Rectf(px, stride, cx, cy, 2, 1, Col(40, 40, 50));
        }
    }
}
