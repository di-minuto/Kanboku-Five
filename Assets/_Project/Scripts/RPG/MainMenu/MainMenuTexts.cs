namespace HoopQuest.Core
{
    /// <summary>Textos del menú principal (un único sitio para editarlos / traducirlos).</summary>
    public static class MainMenuTexts
    {
        public const string PanelSpeaker = "Menú";

        public static readonly string[] Labels = { "Nueva partida", "Continuar", "Opciones", "Créditos", "Salir" };
        public static readonly string[] Descriptions =
        {
            "Empieza una nueva historia en la cancha.",
            "Continúa tu aventura desde tu último progreso.",
            "Ajusta el sonido, la velocidad del texto y la dificultad. Aquí también está el partido rápido.",
            "Conoce al equipo que hay detrás de Kanboku Five.",
            "Cierra el juego y vuelve al escritorio."
        };
        public const string ContinueDisabled = "Todavía no hay ninguna partida guardada.";

        public const string HelpConfirm = "Confirmar", HelpBack = "Atrás";

        public const string ConfirmTitle = "Nueva partida";
        public const string ConfirmBody = "Ya tienes una partida guardada. Si empiezas de nuevo se borrará todo tu progreso.";
        public const string ConfirmYes = "Sí, empezar de nuevo";
        public const string ConfirmNo = "No, volver";

        public const string OptionsTitle = "Opciones";
        public const string OptMusic = "Música", OptSfx = "Efectos", OptTextSpeed = "Velocidad del texto", OptTextSfx = "Sonido de texto",
                            OptDifficulty = "Dificultad de la IA", OptQuickMatch = "Partido rápido", OptBack = "Volver";
        public static readonly string[] DifficultyNames = { "Fácil", "Normal", "Difícil" };

        public const string CreditsTitle = "Créditos";
        public const string CreditsBody =
            "KANBOKU FIVE\n\n" +
            "Diseño y dirección: Luis\n" +
            "Desarrollo: Luis y Claude\n" +
            "Arte, música y efectos: creados originalmente para el juego\n\n" +
            "Gracias por jugar.";
    }
}
