using UnityEngine;
using HoopQuest.Data;

namespace HoopQuest.Core
{
    /// <summary>Gestión de plantilla: titulares en las 5 posiciones de cancha, suplentes, estadísticas y técnicas.</summary>
    public class LineupScreen : MonoBehaviour
    {
        private string selectedId;      // jugador seleccionado (para detalle y para intercambiar)
        private Vector2 scroll;

        private void Start() { RpgState.EnsureLoaded(); if (RpgState.Roster.Count > 0) selectedId = RpgState.Roster[0].data.id; }

        private void OnGUI()
        {
            RpgState.EnsureLoaded();
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS(0.9f);
            UiKit.Box(new Rect(0, 0, W, H), new Color(0.05f, 0.07f, 0.13f, 1f));
            UiKit.Label(new Rect(20, 8, W * 0.5f, fs * 2f), "PLANTILLA · Aurora High", Mathf.RoundToInt(fs * 1.5f), UiKit.Accent, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(W * 0.5f, 8, W * 0.5f - 20, fs * 2f), $"Monedas: {RpgState.Coins}    Jugadores: {RpgState.Roster.Count}/{TeamData.MaxRoster}", fs, Color.white, TextAnchor.MiddleRight);

            // ---- Titulares (5 huecos) ----
            var starters = RpgState.Starters();
            string[] slotNames = { "Base", "Escolta", "Alero", "Ala-pívot", "Pívot" };
            float sy = fs * 2.8f, sw = (W * 0.62f - 20) / 5f, sh = fs * 4.6f;
            UiKit.Label(new Rect(20, sy - fs * 0.2f, 900, fs * 1.4f), "TITULARES (posición en cancha)", Mathf.RoundToInt(fs * 0.8f), UiKit.Accent, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 5; i++)
            {
                var r = new Rect(20 + i * sw, sy + fs * 1.2f, sw - 6, sh);
                var p = i < starters.Count ? starters[i] : null;
                DrawCard(r, p, slotNames[i], p != null && p.data.id == selectedId, fs);
                if (p != null && GUI.Button(r, GUIContent.none, GUIStyle.none)) ClickPlayer(p.data.id);
            }

            // ---- Suplentes ----
            float by = sy + fs * 1.2f + sh + fs * 1.2f;
            UiKit.Label(new Rect(20, by - fs * 0.2f, 1200, fs * 1.4f), "SUPLENTES (clic para seleccionar; clic en un titular para intercambiar)", Mathf.RoundToInt(fs * 0.8f), UiKit.Accent, TextAnchor.MiddleLeft, true);
            float cy = by + fs * 1.2f, cw = (W * 0.62f - 20) / 5f, ch = fs * 3.6f;
            int n = 0;
            foreach (var p in RpgState.Roster)
            {
                if (starters.Contains(p)) continue;
                var r = new Rect(20 + (n % 5) * cw, cy + (n / 5) * (ch + 6), cw - 6, ch);
                DrawCard(r, p, "Banquillo", p.data.id == selectedId, fs);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) ClickPlayer(p.data.id);
                n++;
            }

            // ---- Detalle ----
            DrawDetail(new Rect(W * 0.64f, sy, W * 0.35f, H - sy - fs * 3.5f), fs);

            if (UiKit.Button(new Rect(20, H - fs * 3f, fs * 12f, fs * 2.2f), "Guardar y volver", fs))
            {
                RpgState.Save();
                GameManager.Instance.GoTo(GameState.Overworld);
            }
        }

        private void ClickPlayer(string id)
        {
            var ids = RpgState.StarterIds;
            bool clickedStarter = ids.Contains(id);
            bool selStarter = selectedId != null && ids.Contains(selectedId);
            if (selectedId != null && selectedId != id)
            {
                if (clickedStarter && selStarter)
                {   // intercambiar dos titulares (cambia sus posiciones)
                    int a = ids.IndexOf(selectedId), b = ids.IndexOf(id);
                    ids[a] = id; ids[b] = selectedId;
                    selectedId = id; return;
                }
                if (clickedStarter && !selStarter)
                {   // suplente seleccionado entra por el titular clicado
                    int b = ids.IndexOf(id);
                    ids[b] = selectedId;
                    return;
                }
                if (!clickedStarter && selStarter)
                {   // titular seleccionado sale por el suplente clicado
                    int a = ids.IndexOf(selectedId);
                    ids[a] = id;
                    selectedId = id; return;
                }
            }
            selectedId = id;
        }

        private void DrawCard(Rect r, PlayerInstance p, string slot, bool selected, int fs)
        {
            UiKit.Box(r, selected ? new Color(0.25f, 0.3f, 0.5f, 0.95f) : UiKit.Panel);
            UiKit.Outline(r, selected ? UiKit.Accent : new Color(1, 1, 1, 0.15f), selected ? 3f : 1f);
            UiKit.Label(new Rect(r.x + 6, r.y + 2, r.width - 8, fs * 1.0f), slot, Mathf.RoundToInt(fs * 0.65f), new Color(1, 1, 1, 0.6f));
            if (p == null) return;
            UiKit.Box(new Rect(r.x, r.y, 5, r.height), UiKit.ElementColor(p.data.element));
            UiKit.Label(new Rect(r.x + 8, r.y + fs * 0.9f, r.width - 10, fs * 1.4f), p.data.displayName, fs, Color.white, TextAnchor.MiddleLeft, true);
            UiKit.Label(new Rect(r.x + 8, r.y + fs * 2.1f, r.width - 10, fs * 1.2f), $"Nv{p.level} · {UiKit.PositionName(p.data.position)} · {UiKit.ElementName(p.data.element)}", Mathf.RoundToInt(fs * 0.7f), new Color(1, 1, 1, 0.8f));
        }

        private void DrawDetail(Rect r, int fs)
        {
            UiKit.Box(r, UiKit.Panel); UiKit.Outline(r, new Color(1, 1, 1, 0.2f), 2f);
            var p = selectedId != null ? RpgState.Get(selectedId) : null;
            if (p == null) return;
            float y = r.y + 6;
            UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.8f), p.data.displayName, Mathf.RoundToInt(fs * 1.4f), Color.white, TextAnchor.MiddleLeft, true);
            y += fs * 1.8f;
            UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.2f),
                $"{UiKit.PositionName(p.data.position)} · {p.data.heightCm} cm · {UiKit.ElementName(p.data.element)} · {p.data.rarity} · {p.data.personality}", Mathf.RoundToInt(fs * 0.8f), UiKit.ElementColor(p.data.element));
            y += fs * 1.4f;
            UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.2f), $"Nivel {p.level}  ·  XP {p.xp}/{RpgState.XpNeeded(p.level)}", Mathf.RoundToInt(fs * 0.85f), Color.white);
            y += fs * 1.2f;
            UiKit.Bar(new Rect(r.x + 12, y, r.width - 24, fs * 0.6f), (float)p.xp / RpgState.XpNeeded(p.level), UiKit.Good);
            y += fs * 1.1f;

            var s = p.GetStats();
            var statTypes = PlayerStats.All;
            string[] names = new string[statTypes.Length];
            float[] vals = new float[statTypes.Length];
            for (int i = 0; i < statTypes.Length; i++) { names[i] = PlayerStats.Label(statTypes[i]); vals[i] = s.Get(statTypes[i]); }
            for (int i = 0; i < names.Length; i++)
            {
                UiKit.Label(new Rect(r.x + 12, y, r.width * 0.3f, fs * 0.95f), names[i], Mathf.RoundToInt(fs * 0.75f), new Color(1, 1, 1, 0.85f));
                UiKit.Bar(new Rect(r.x + 12 + r.width * 0.3f, y + fs * 0.2f, r.width * 0.45f, fs * 0.5f), vals[i] / 120f, Color.Lerp(new Color(0.9f, 0.5f, 0.2f), new Color(0.3f, 0.9f, 0.5f), vals[i] / 100f));
                UiKit.Label(new Rect(r.x + r.width * 0.8f, y, r.width * 0.18f, fs * 0.95f), vals[i].ToString("0"), Mathf.RoundToInt(fs * 0.75f), Color.white, TextAnchor.MiddleRight);
                y += fs * 0.95f;
            }
            y += fs * 0.4f;
            UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.2f), "TÉCNICAS", Mathf.RoundToInt(fs * 0.85f), UiKit.Accent, TextAnchor.MiddleLeft, true);
            y += fs * 1.2f;
            if (p.techniques.Count == 0)
                UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.2f), "Aún no conoce técnicas", Mathf.RoundToInt(fs * 0.75f), new Color(1, 1, 1, 0.6f));
            foreach (var t in p.techniques)
            {
                UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.0f),
                    $"<color=#{ColorUtility.ToHtmlStringRGB(UiKit.ElementColor(t.technique.element))}>■</color> {t.technique.displayName}  ·  {t.technique.category}  ·  {t.Level}  ({t.uses} usos)  ·  {t.technique.spCost} SP",
                    Mathf.RoundToInt(fs * 0.75f), Color.white);
                y += fs * 1.0f;
            }
            foreach (var u in p.data.learnset)
                if (u.technique != null && u.level > p.level)
                {
                    UiKit.Label(new Rect(r.x + 12, y, r.width - 24, fs * 1.0f), $"[bloqueada] {u.technique.displayName} (nivel {u.level})", Mathf.RoundToInt(fs * 0.7f), new Color(1, 1, 1, 0.45f));
                    y += fs * 0.95f;
                }
        }
    }
}
