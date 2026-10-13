using UnityEngine;

namespace HoopQuest.Core
{
    /// <summary>Posiciones de baloncesto (5 por equipo).</summary>
    public enum PlayerPosition { PG, SG, SF, PF, C }

    /// <summary>
    /// Los 6 elementos. Ciclo de ventajas (editable en Resources/ElementRules):
    /// Blaze &gt; Frost &gt; Gaia &gt; Tide &gt; Volt &gt; Eclipse &gt; Blaze.
    /// Los valores numéricos se mantienen por compatibilidad con los assets ya creados
    /// (Fire=Blaze, Water=Tide, Lightning=Volt [antes Wind], Earth=Gaia, Ice=Frost, Dark=Eclipse).
    /// </summary>
    public enum Element
    {
        None = 0,
        [InspectorName("Blaze (Fuego)")] Fire = 1,
        [InspectorName("Tide (Agua)")] Water = 2,
        [InspectorName("Volt (Rayo)")] Lightning = 3,
        [InspectorName("Gaia (Naturaleza)")] Earth = 4,
        [InspectorName("Frost (Hielo)")] Ice = 5,
        [InspectorName("Eclipse (Oscuridad)")] Dark = 6
    }

    public enum TechniqueCategory { Shot, Dribble, Pass, Defense, Block, Steal, TeamBuff }

    public enum ShotType { Layup, MidRange, ThreePointer, Dunk, Special }

    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    public enum Personality { Calm, Fiery, Cheerful, Shy, Proud, Loyal }

    public enum Difficulty { Easy, Normal, Hard }

    public enum DefensiveFormation { ManToMan, Zone23, Zone32, FullCourtPress }

    public enum TeamStrategy { Balanced, FastBreak, InsideGame, PerimeterShooting, LockDown }

    /// <summary>Identidad de juego de un equipo (rivales con personalidad marcada).</summary>
    public enum TeamStyle { Balanced, Defensive, ThreePoint, Physical, Fast, Technical }

    public enum TeamSide { Home, Away }

    /// <summary>Estado global del juego = "en qué pantalla estamos".</summary>
    public enum GameState { Boot, MainMenu, Overworld, TeamManagement, Match, Prologue }

    /// <summary>Estado interno de un partido.</summary>
    public enum MatchState { NotStarted, Intro, Playing, Paused, TechniqueCutscene, Duel, ShotMenu, Timeout, Ended }

    /// <summary>Cómo se consigue reclutar a un jugador (se usará en la FASE 14).</summary>
    public enum RecruitMethod { Talk, WinMatch, CompleteQuest, FindItem, ReachLevel, DefeatTeam }
}
