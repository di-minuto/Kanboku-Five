namespace HoopQuest.Core
{
    /// <summary>
    /// Etapas del prólogo en casa de Ryu. Los valores numéricos se guardan en la partida (RpgState.Prologue):
    /// NO reordenar ni reutilizar números. None (0) = sin prólogo en curso (partidas antiguas o prólogo terminado).
    /// </summary>
    public enum PrologueStage
    {
        None = 0,
        RyuSleeping = 1,
        MotherWakesRyu = 2,
        PlayerControlBedroom = 3,
        GoDownstairs = 4,
        OverhearParents = 5,
        EnterLivingRoom = 6,
        FatherLeaves = 7,
        TalkWithMother = 8,
        CollectThings = 9,
        ReadyToLeaveHouse = 10
    }

    public static class PrologueStageInfo
    {
        /// <summary>Estados en los que el jugador tiene el control: son los únicos puntos donde se guarda.</summary>
        public static bool HasControl(PrologueStage s)
        {
            return s == PrologueStage.PlayerControlBedroom || s == PrologueStage.GoDownstairs
                || s == PrologueStage.CollectThings || s == PrologueStage.ReadyToLeaveHouse;
        }

        /// <summary>
        /// Etapa desde la que se reanuda al elegir "Continuar". Las cinemáticas no se reanudan a medias:
        /// se vuelve al último punto con control (o al inicio de la cinemática si es la primera).
        /// </summary>
        public static PrologueStage ResumeFrom(PrologueStage s)
        {
            switch (s)
            {
                case PrologueStage.RyuSleeping:
                case PrologueStage.MotherWakesRyu: return PrologueStage.RyuSleeping;
                case PrologueStage.OverhearParents:
                case PrologueStage.EnterLivingRoom:
                case PrologueStage.FatherLeaves: return PrologueStage.GoDownstairs;
                default: return s;
            }
        }

        /// <summary>Texto del objetivo en pantalla ("" = oculto, durante las escenas dirigidas).</summary>
        public static string Objective(PrologueStage s)
        {
            switch (s)
            {
                case PrologueStage.PlayerControlBedroom:
                case PrologueStage.GoDownstairs: return "Baja al salón.";
                case PrologueStage.CollectThings: return "Coge tus cosas.";
                case PrologueStage.ReadyToLeaveHouse: return "Sal de casa.";
                default: return "";
            }
        }
    }
}
