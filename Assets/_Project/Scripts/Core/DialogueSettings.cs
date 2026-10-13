using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>Velocidad del texto de los cuadros de diálogo (se conectará a Opciones más adelante).</summary>
    public enum DialogueTextSpeed { Slow, Normal, Fast, Instant }

    /// <summary>
    /// Ajustes globales del cuadro de diálogo: velocidad del efecto máquina de escribir y sonido de texto.
    /// Se guardan en PlayerPrefs. Todo es configurable desde aquí (o desde el panel F10 del AudioManager).
    /// </summary>
    public static class DialogueSettings
    {
        private const string KeySpeed = "hq_dlg_speed", KeySfx = "hq_dlg_sfx";

        /// <summary>Segundos por carácter en velocidad Normal (rango recomendado 0.025 – 0.035).</summary>
        public static float NormalSecondsPerChar = 0.03f;
        /// <summary>Pausa extra tras una coma / tras . ? ! (en segundos), para que el texto respire.</summary>
        public static float CommaPause = 0.09f, StopPause = 0.2f;
        /// <summary>Un sonido de texto cada N caracteres visibles (se elige al azar entre Min y Max).</summary>
        public static int BlipEveryMin = 2, BlipEveryMax = 3;
        public static float BlipVolume = 0.22f, BlipPitchVar = 0.12f;
        public const string BlipSfx = "text_blip";

        private static bool loaded;
        private static DialogueTextSpeed speed = DialogueTextSpeed.Normal;
        private static bool sfx = true;

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            speed = (DialogueTextSpeed)Mathf.Clamp(PlayerPrefs.GetInt(KeySpeed, (int)DialogueTextSpeed.Normal), 0, 3);
            sfx = PlayerPrefs.GetInt(KeySfx, 1) == 1;
        }

        public static DialogueTextSpeed TextSpeed
        {
            get { Load(); return speed; }
            set { Load(); speed = value; PlayerPrefs.SetInt(KeySpeed, (int)value); }
        }

        public static bool TextSfx
        {
            get { Load(); return sfx; }
            set { Load(); sfx = value; PlayerPrefs.SetInt(KeySfx, value ? 1 : 0); }
        }

        public static float SecondsPerChar(DialogueTextSpeed s)
        {
            switch (s)
            {
                case DialogueTextSpeed.Slow: return NormalSecondsPerChar * 1.8f;
                case DialogueTextSpeed.Fast: return NormalSecondsPerChar * 0.4f;
                case DialogueTextSpeed.Instant: return 0f;
                default: return NormalSecondsPerChar;
            }
        }

        public static string Label(DialogueTextSpeed s)
        {
            switch (s)
            {
                case DialogueTextSpeed.Slow: return "Lenta";
                case DialogueTextSpeed.Fast: return "Rápida";
                case DialogueTextSpeed.Instant: return "Instantánea";
                default: return "Normal";
            }
        }

        public static void CycleSpeed() { TextSpeed = (DialogueTextSpeed)(((int)TextSpeed + 1) % 4); }
    }
}
