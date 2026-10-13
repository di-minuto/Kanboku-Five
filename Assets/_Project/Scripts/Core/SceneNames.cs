namespace HoopQuest.Core
{
    /// <summary>Nombres de escena en un solo sitio. Nunca escribas "Match" a mano en otro script.</summary>
    public static class SceneNames
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Overworld = "Overworld";
        public const string TeamManagement = "TeamManagement";
        public const string Match = "Match";
        public const string Prologue = "Prologue";

        public static readonly string[] All = { Boot, MainMenu, Overworld, TeamManagement, Match, Prologue };

        public static string For(GameState state)
        {
            switch (state)
            {
                case GameState.Boot: return Boot;
                case GameState.MainMenu: return MainMenu;
                case GameState.Overworld: return Overworld;
                case GameState.TeamManagement: return TeamManagement;
                case GameState.Match: return Match;
                case GameState.Prologue: return Prologue;
                default: return Boot;
            }
        }
    }
}
