using System;

namespace HoopQuest.Data
{
    /// <summary>
    /// FORMATO ANTIGUO de estadísticas (12 valores). Ya NO lo usa ningún sistema de juego:
    /// solo sirve para leer los assets antiguos (campos serializados baseStats/growthPerLevel) y convertirlos
    /// a <see cref="PlayerStats"/> mediante <see cref="PlayerStats.FromLegacy"/>.
    /// </summary>
    [Serializable]
    public struct LegacyStatBlock
    {
        public float hp, sp;
        public float speed, strength, dribble, pass, shoot, defense, steal, block, jump, stamina;

        public bool IsEmpty => hp == 0f && sp == 0f && speed == 0f && strength == 0f && dribble == 0f && pass == 0f
                               && shoot == 0f && defense == 0f && steal == 0f && block == 0f && jump == 0f && stamina == 0f;

        public static LegacyStatBlock Make(float hp, float sp, float speed, float strength, float dribble, float pass,
                                           float shoot, float defense, float steal, float block, float jump, float stamina)
        {
            return new LegacyStatBlock
            {
                hp = hp, sp = sp, speed = speed, strength = strength, dribble = dribble, pass = pass,
                shoot = shoot, defense = defense, steal = steal, block = block, jump = jump, stamina = stamina
            };
        }
    }
}
