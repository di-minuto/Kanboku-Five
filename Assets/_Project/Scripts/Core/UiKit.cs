using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>Pequeña caja de herramientas IMGUI (cajas, textos, botones, barras) usada por todas las pantallas.</summary>
    public static class UiKit
    {
        private static Texture2D white;
        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                }
                return white;
            }
        }

        public static readonly Color Panel = new Color(0.04f, 0.13f, 0.12f, 0.9f);
        public static readonly Color PanelLight = new Color(0.10f, 0.24f, 0.22f, 0.94f);
        public static readonly Color Accent = new Color(1f, 0.72f, 0.2f, 1f);
        public static readonly Color Good = new Color(0.35f, 0.85f, 0.45f, 1f);
        public static readonly Color Bad = new Color(0.95f, 0.35f, 0.3f, 1f);

        /// <summary>Tamaño de fuente que escala con la altura de la pantalla (k = factor).</summary>
        public static int FS(float k = 1f) { return Mathf.Max(10, Mathf.RoundToInt(Screen.height / 38f * k)); }

        public static void Box(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = prev;
        }

        public static void Outline(Rect r, Color c, float t = 2f)
        {
            Box(new Rect(r.x, r.y, r.width, t), c);
            Box(new Rect(r.x, r.yMax - t, r.width, t), c);
            Box(new Rect(r.x, r.y, t, r.height), c);
            Box(new Rect(r.xMax - t, r.y, t, r.height), c);
        }

        public static void Label(Rect r, string text, int fs, Color col, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
        {
            var st = new GUIStyle(GUI.skin.label) { fontSize = fs, alignment = anchor, wordWrap = wrap, richText = true };
            st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            // sombra para que se lea sobre cualquier fondo
            // todos los estados con el mismo color: si no, al pasar el ratón por encima IMGUI usa el color 'hover' y la sombra se ve como texto duplicado
            SetAllColors(st, new Color(0f, 0f, 0f, 0.75f));
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, st);
            SetAllColors(st, col);
            GUI.Label(r, text, st);
        }

        private static void SetAllColors(GUIStyle st, Color c)
        {
            st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = c;
            st.onNormal.textColor = st.onHover.textColor = st.onActive.textColor = st.onFocused.textColor = c;
        }

        public static bool Button(Rect r, string text, int fs, bool enabled = true, Color? tint = null)
        {
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Color baseC = tint ?? PanelLight;
            Color c = !enabled ? new Color(0.2f, 0.2f, 0.24f, 0.8f) : (hover ? Color.Lerp(baseC, Color.white, 0.25f) : baseC);
            Box(r, c);
            Outline(r, hover ? Accent : new Color(1f, 1f, 1f, 0.25f), 2f);
            Label(r, text, fs, enabled ? Color.white : new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleCenter, true);
            bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (clicked && (text == null || text.IndexOf("CANCEL", System.StringComparison.OrdinalIgnoreCase) < 0)) Sfx.Select();
            return clicked;
        }

        public static void Bar(Rect r, float t, Color fill)
        {
            Box(r, new Color(0f, 0f, 0f, 0.6f));
            Box(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(t), r.height - 2), fill);
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{(s % 60):00}";
        }

        public static string ElementName(Element e)
        {
            var i = ElementChart.Info(e);
            return i == null ? "Neutro" : $"{i.englishName} · {i.spanishName}";
        }

        /// <summary>Dibuja el icono hexagonal del elemento (nada si es Neutro).</summary>
        public static void ElementIcon(Rect r, Element e, float alpha = 1f)
        {
            var t = ElementChart.Icon(e);
            if (t == null) return;
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
        }

        public static string ElementShort(Element e)
        {
            var i = ElementChart.Info(e);
            return i == null ? "-" : i.englishName;
        }

        public static Color ElementColor(Element e)
        {
            var i = ElementChart.Info(e);
            return i == null ? new Color(0.8f, 0.8f, 0.85f) : i.color;
        }

        public static string PositionName(PlayerPosition p)
        {
            switch (p)
            {
                case PlayerPosition.PG: return "Base";
                case PlayerPosition.SG: return "Escolta";
                case PlayerPosition.SF: return "Alero";
                case PlayerPosition.PF: return "Ala-pívot";
                default: return "Pívot";
            }
        }
    }
}
