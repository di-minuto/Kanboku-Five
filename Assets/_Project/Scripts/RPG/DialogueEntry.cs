using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>
    /// Una línea de diálogo. Los nombres NO se escriben en la UI: llegan siempre de los datos de la historia
    /// (PrologueStory, Story...). Si no se indica Portrait se busca el del personaje en DialogueSpeakers.
    /// </summary>
    public class DialogueEntry
    {
        public string SpeakerName;                      // "" = narración sin pestaña de nombre
        public string Text;
        public Sprite Portrait;                         // opcional (null = sin retrato)
        public DialogueTextSpeed? TextSpeedOverride;    // opcional: ignora el ajuste global solo para esta línea
        public string Sfx;                              // opcional: efecto que suena al aparecer la línea
        public Action EventAfterDialogue;               // opcional: se ejecuta al cerrar la línea

        public DialogueEntry(string speaker, string text) { SpeakerName = speaker; Text = text; }
    }

    /// <summary>
    /// Registro de retratos de diálogo (DialoguePortrait) por nombre de personaje. Opcional: sin retrato el cuadro usa todo el ancho.
    /// Se pueden registrar por código (Register) o dejando un Sprite en Resources/Portraits/&lt;nombre-sin-acentos&gt; (p. ej. "ryu", "mama").
    /// </summary>
    public static class DialogueSpeakers
    {
        private static readonly Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();

        public static string Key(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var sb = new StringBuilder();
            foreach (char c in name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c == ' ' ? '_' : c);
            return sb.ToString();
        }

        public static void Register(string name, Sprite portrait) { map[Key(name)] = portrait; }

        public static Sprite PortraitFor(string name)
        {
            string k = Key(name);
            if (k.Length == 0) return null;
            if (!map.TryGetValue(k, out var s)) { s = Resources.Load<Sprite>("Portraits/" + k); map[k] = s; }
            return s;
        }
    }
}
