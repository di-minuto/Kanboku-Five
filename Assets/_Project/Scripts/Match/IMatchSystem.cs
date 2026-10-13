namespace HoopQuest.Match
{
    /// <summary>
    /// Contrato de todo sistema de partido (Possession, Pass, Shot, Defense, Rebound, Technique...).
    /// MatchManager los descubre y los "tickea" SOLO mientras el partido está en estado Playing,
    /// así pausar / cutscene de técnica / duelo = dejar de llamar a Tick (sin tocar Time.timeScale).
    /// </summary>
    public interface IMatchSystem
    {
        void Initialize(MatchManager match);
        void Tick(float deltaTime);
    }

    /// <summary>
    /// Opcional: fija el orden de ejecución (menor = antes). Sin esta interfaz el orden es 0.
    /// TeamManager -100 | HumanInput -20 | Movement 0 | Ball 10 | Possession 20
    /// </summary>
    public interface IOrderedSystem
    {
        int Order { get; }
    }
}
