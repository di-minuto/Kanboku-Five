using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>
    /// Cola de diálogo + opciones + dibujo IMGUI. La comparten el mapa de Riatu (OverworldController) y el
    /// prólogo en casa de Ryu (PrologueController).
    ///  - Efecto máquina de escribir (velocidad en DialogueSettings; configurable por línea con DialogueEntry.TextSpeedOverride).
    ///  - 1.ª pulsación (E / Espacio / Intro / clic) con el texto escribiéndose: muestra la frase entera. 2.ª: siguiente línea.
    ///  - Pestaña con el nombre del personaje, retrato opcional a la izquierda e indicador animado de continuación.
    ///  - Sonido de texto suave cada 2-3 caracteres (desactivable en DialogueSettings.TextSfx).
    /// La API anterior (Say / Choose / Clear / Update / Draw / Active) se mantiene tal cual.
    /// </summary>
    public class DialogueBox
    {
        private class Dlg { public DialogueEntry entry; public string[] options; public Action<int> onChoice; public Action onDone; }
        private readonly Queue<Dlg> queue = new Queue<Dlg>();
        private Dlg current;
        private Rect rect;

        // ---- estado del efecto máquina de escribir
        private string raw = "";            // texto con etiquetas de rich text
        private int[] rawIndex;             // rawIndex[n] = posición en 'raw' del carácter visible n (la última entrada = raw.Length)
        private int total, shown;           // caracteres visibles totales / ya mostrados
        private float acc, delay;           // acumulador de tiempo y retardo hasta el siguiente carácter
        private int blipCount, blipTarget;
        private float indicatorT;
        private Sprite portrait;

        private bool Complete => shown >= total;

        /// <summary>true mientras hay una línea o una elección en pantalla.</summary>
        public bool Active => current != null;

        // ------------------------------------------------------------ API
        public void Say(string speaker, string text, Action done = null)
        {
            queue.Enqueue(new Dlg { entry = new DialogueEntry(speaker, text), onDone = done });
            if (current == null) Next();
        }

        public void Say(DialogueEntry entry, Action done = null)
        {
            queue.Enqueue(new Dlg { entry = entry, onDone = done });
            if (current == null) Next();
        }

        public void Choose(string speaker, string text, string[] options, Action<int> onChoice)
        {
            queue.Enqueue(new Dlg { entry = new DialogueEntry(speaker, text), options = options, onChoice = onChoice });
            if (current == null) Next();
        }

        /// <summary>Descarta todo lo pendiente sin ejecutar callbacks (p. ej. al cambiar de escena).</summary>
        public void Clear() { queue.Clear(); current = null; }

        private void Next()
        {
            current = queue.Count > 0 ? queue.Dequeue() : null;
            if (current != null) BeginLine();
        }

        private void Advance()
        {
            var d = current;
            if (d == null) return;
            Next();
            d.entry.EventAfterDialogue?.Invoke();
            d.onDone?.Invoke();
        }

        private void Pick(int i)
        {
            var d = current;
            if (d == null) return;
            Next();
            d.onChoice?.Invoke(i);
        }

        // ------------------------------------------------------------ Máquina de escribir
        private void BeginLine()
        {
            var e = current.entry;
            raw = e.Text ?? "";
            // índice carácter visible -> posición en el texto (las etiquetas <...> no cuentan)
            var idx = new List<int>(raw.Length + 1);
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == '<')
                {
                    int close = raw.IndexOf('>', i);
                    if (close > i) { i = close; continue; }
                }
                idx.Add(i);
            }
            idx.Add(raw.Length);
            rawIndex = idx.ToArray();
            total = rawIndex.Length - 1;
            shown = 0; acc = 0f; indicatorT = 0f; blipCount = 0;
            blipTarget = UnityEngine.Random.Range(DialogueSettings.BlipEveryMin, DialogueSettings.BlipEveryMax + 1);
            portrait = e.Portrait != null ? e.Portrait : DialogueSpeakers.PortraitFor(e.SpeakerName);

            float spc = DialogueSettings.SecondsPerChar(e.TextSpeedOverride ?? DialogueSettings.TextSpeed);
            delay = spc;
            if (spc <= 0f) shown = total;
            if (!string.IsNullOrEmpty(e.Sfx)) Sfx.Play(e.Sfx);
        }

        private void Tick(float dt)
        {
            var e = current.entry;
            float spc = DialogueSettings.SecondsPerChar(e.TextSpeedOverride ?? DialogueSettings.TextSpeed);
            if (spc <= 0f) { shown = total; return; }
            acc += dt;
            while (shown < total && acc >= delay)
            {
                acc -= delay;
                char c = raw[rawIndex[shown]];
                shown++;
                // sonido de texto: cada 2-3 caracteres con letra, nunca por espacios ni signos
                if (char.IsLetterOrDigit(c) && DialogueSettings.TextSfx && ++blipCount >= blipTarget)
                {
                    blipCount = 0;
                    blipTarget = UnityEngine.Random.Range(DialogueSettings.BlipEveryMin, DialogueSettings.BlipEveryMax + 1);
                    Sfx.Play(DialogueSettings.BlipSfx, DialogueSettings.BlipVolume, DialogueSettings.BlipPitchVar);
                }
                // pausa al final de coma / frase (no entre los puntos de "...")
                float extra = 0f;
                char nxt = shown < total ? raw[rawIndex[shown]] : ' ';
                if (c == ',' || c == ';' || c == ':') extra = DialogueSettings.CommaPause;
                else if ((c == '.' || c == '!' || c == '?' || c == '…') && nxt != '.' && nxt != '!' && nxt != '?') extra = DialogueSettings.StopPause;
                delay = spc + extra;
            }
        }

        /// <summary>Texto para dibujar: lo mostrado + el resto invisible, así el ajuste de línea no salta mientras se escribe.</summary>
        private string VisibleText()
        {
            if (Complete) return raw;
            int cut = rawIndex[shown];
            return raw.Substring(0, cut) + "<color=#00000000>" + raw.Substring(cut) + "</color>";
        }

        /// <summary>
        /// Procesa la entrada del diálogo. Devuelve true si había un diálogo activo al empezar el frame:
        /// en ese caso el llamador no debe procesar movimiento ni interacciones.
        /// </summary>
        public bool Update()
        {
            if (current == null) return false;
            bool press = InputHelper.InteractDown || InputHelper.LeftDown && !ClickOnButtonArea();
            if (!Complete)
            {
                Tick(Time.unscaledDeltaTime);
                if (press) shown = total;           // 1.ª pulsación: frase completa al instante
            }
            else
            {
                indicatorT += Time.unscaledDeltaTime;
                if (press && current.options == null) Advance();   // 2.ª pulsación: siguiente línea
            }
            if (current != null && current.options != null && Complete)
                for (int i = 0; i < current.options.Length; i++) if (InputHelper.NumberDown(i + 1)) { Pick(i); break; }
            return true;
        }

        private bool ClickOnButtonArea()
        {
            if (current == null || current.options == null) return false;
            var p = new Vector2(InputHelper.MouseScreen.x, Screen.height - InputHelper.MouseScreen.y);
            return p.y > rect.y;
        }

        // ------------------------------------------------------------ Dibujo (estilo RPG portátil, azul marino + dorado)
        private static readonly Color Ink = new Color(0.01f, 0.02f, 0.10f, 1f);
        private static readonly Color NavyTop = new Color(0.10f, 0.22f, 0.62f, 0.97f);
        private static readonly Color NavyBottom = new Color(0.04f, 0.09f, 0.34f, 0.97f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.25f, 1f);
        private static readonly Color GoldDark = new Color(0.72f, 0.5f, 0.1f, 1f);
        private static readonly Color Bone = new Color(0.96f, 0.97f, 1f, 1f);

        private static Rect Inset(Rect r, float d) { return new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d); }

        /// <summary>Marco: sombra oscura, borde blanco, relleno azul con degradado de dos tonos, filete dorado y remaches en las esquinas.</summary>
        private static void Frame(Rect r, float t)
        {
            UiKit.Box(new Rect(r.x - t, r.y - t, r.width + 2 * t, r.height + 2 * t), Ink);
            UiKit.Box(r, Bone);
            var inner = Inset(r, t);
            UiKit.Box(inner, NavyBottom);
            UiKit.Box(new Rect(inner.x, inner.y, inner.width, inner.height * 0.5f), NavyTop);
            UiKit.Outline(Inset(inner, t * 1.4f), new Color(Gold.r, Gold.g, Gold.b, 0.65f), Mathf.Max(1f, t * 0.5f));
            float p = t * 2.4f;
            foreach (var c in new[] { new Vector2(r.x, r.y), new Vector2(r.xMax - p, r.y), new Vector2(r.x, r.yMax - p), new Vector2(r.xMax - p, r.yMax - p) })
            { UiKit.Box(new Rect(c.x, c.y, p, p), GoldDark); UiKit.Box(new Rect(c.x + 1, c.y + 1, p - 2, p - 2), Gold); }
        }

        /// <summary>Dibuja la caja (llamar desde OnGUI). No hace nada si no hay diálogo.</summary>
        public void Draw(float W, float H, int fs)
        {
            if (current == null) return;
            var e = current.entry;
            bool hasOptions = current.options != null;
            float t = Mathf.Max(3f, fs * 0.2f);
            float h = fs * (hasOptions ? 9.4f : 6.6f);
            var r = new Rect(W * 0.05f, H - h - fs * 0.6f, W * 0.9f, h);
            rect = r;
            Frame(r, t);

            // ---- retrato (opcional): a la izquierda, el texto se desplaza para no solaparse
            float left = r.x + fs * 1.1f;
            if (portrait != null)
            {
                float ps = h - fs * 1.5f;
                var pr = new Rect(r.x + fs * 0.8f, r.y + fs * 0.75f, ps, ps);
                UiKit.Box(new Rect(pr.x - 3, pr.y - 3, pr.width + 6, pr.height + 6), Gold);
                UiKit.Box(pr, Ink);
                var tr = portrait.textureRect; var tex = portrait.texture;
                GUI.DrawTextureWithTexCoords(pr, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
                left = pr.xMax + fs * 1.0f;
            }

            // ---- pestaña con el nombre (arriba a la izquierda, integrada en el borde)
            if (!string.IsNullOrEmpty(e.SpeakerName))
            {
                int nfs = Mathf.RoundToInt(fs * 1.05f);
                var st = new GUIStyle(GUI.skin.label) { fontSize = nfs, fontStyle = FontStyle.Bold };
                float tw = Mathf.Max(fs * 5f, st.CalcSize(new GUIContent(e.SpeakerName)).x + fs * 1.8f);
                var tab = new Rect(r.x + fs * 1.4f, r.y - fs * 1.15f, tw, fs * 1.9f);
                UiKit.Box(new Rect(tab.x - t, tab.y - t, tab.width + 2 * t, tab.height + 2 * t), Ink);
                UiKit.Box(tab, Gold);
                UiKit.Box(Inset(tab, 2f), new Color(0.07f, 0.17f, 0.55f, 1f));
                UiKit.Label(tab, e.SpeakerName, nfs, Color.white, TextAnchor.MiddleCenter, true);
            }

            // ---- texto
            float textTop = r.y + fs * 1.1f;
            float textH = hasOptions ? fs * 3.6f : h - fs * 1.9f;
            UiKit.Label(new Rect(left, textTop, r.xMax - left - fs * 1.6f, textH), VisibleText(), fs, Color.white, TextAnchor.UpperLeft, false, true);

            if (!hasOptions)
            {
                if (Complete) DrawContinueArrow(r, fs);
            }
            else if (Complete)
            {
                float avail = r.xMax - left - fs * 1.1f;
                float bw = Mathf.Min(fs * 12f, avail / current.options.Length - 8);
                for (int i = 0; i < current.options.Length; i++)
                    if (UiKit.Button(new Rect(left + i * (bw + 8), r.yMax - fs * 3.1f, bw, fs * 2.2f), $"{i + 1}. {current.options[i]}", Mathf.RoundToInt(fs * 0.9f))) { Pick(i); return; }
            }
        }

        /// <summary>Triángulo dorado en esquina inferior derecha que sube y baja; solo cuando el texto ya está entero.</summary>
        private void DrawContinueArrow(Rect r, int fs)
        {
            float u = Mathf.Max(2f, fs * 0.2f);
            float bounce = Mathf.Abs(Mathf.Sin(indicatorT * 5f)) * fs * 0.4f;
            float cx = r.xMax - fs * 1.7f, y0 = r.yMax - fs * 1.9f - bounce;
            for (int pass = 0; pass < 2; pass++)
            {
                Color col = pass == 0 ? Ink : Gold;
                float off = pass == 0 ? 1.5f : 0f;
                for (int i = 0; i < 5; i++)
                {
                    float w = (2 * (4 - i) + 1) * u;
                    UiKit.Box(new Rect(cx - w * 0.5f + off, y0 + i * u + off, w, u), col);
                }
            }
        }
    }
}
