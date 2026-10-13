using System;
using UnityEngine;

namespace HoopQuest.Data
{
    /// <summary>Las 8 estadísticas base de un jugador (escala inicial 1-100).</summary>
    public enum StatType { Attack, Control, Defense, Speed, Physical, Stamina, Courage, Luck }

    /// <summary>
    /// Las 8 estadísticas base: Tiro/Attack, Control, Defensa/Defense, Rapidez/Speed, Físico/Physical,
    /// Aguante/Stamina, Valor/Courage, Suerte/Luck. Es un valor puro (struct): copiarlo no afecta al original.
    /// Los cálculos derivados (ShotPower, StealPower...) viven en <see cref="StatFormulas"/>.
    /// </summary>
    [Serializable]
    public struct PlayerStats
    {
        public float attack, control, defense, speed, physical, stamina, courage, luck;

        public const float Min = 1f;
        public const float Max = 100f;
        public const string AttackLabel = "Tiro", ControlLabel = "Control", DefenseLabel = "Defensa", SpeedLabel = "Rapidez",
                            PhysicalLabel = "Físico", StaminaLabel = "Aguante", CourageLabel = "Valor", LuckLabel = "Suerte";

        public static readonly StatType[] All =
            { StatType.Attack, StatType.Control, StatType.Defense, StatType.Speed, StatType.Physical, StatType.Stamina, StatType.Courage, StatType.Luck };

        public static string Label(StatType t)
        {
            switch (t)
            {
                case StatType.Attack: return AttackLabel;
                case StatType.Control: return ControlLabel;
                case StatType.Defense: return DefenseLabel;
                case StatType.Speed: return SpeedLabel;
                case StatType.Physical: return PhysicalLabel;
                case StatType.Stamina: return StaminaLabel;
                case StatType.Courage: return CourageLabel;
                default: return LuckLabel;
            }
        }

        public float Get(StatType t)
        {
            switch (t)
            {
                case StatType.Attack: return attack;
                case StatType.Control: return control;
                case StatType.Defense: return defense;
                case StatType.Speed: return speed;
                case StatType.Physical: return physical;
                case StatType.Stamina: return stamina;
                case StatType.Courage: return courage;
                default: return luck;
            }
        }

        public void Set(StatType t, float v)
        {
            switch (t)
            {
                case StatType.Attack: attack = v; break;
                case StatType.Control: control = v; break;
                case StatType.Defense: defense = v; break;
                case StatType.Speed: speed = v; break;
                case StatType.Physical: physical = v; break;
                case StatType.Stamina: stamina = v; break;
                case StatType.Courage: courage = v; break;
                default: luck = v; break;
            }
        }

        public static PlayerStats Make(float attack, float control, float defense, float speed,
                                       float physical, float stamina, float courage, float luck)
        {
            return new PlayerStats
            {
                attack = attack, control = control, defense = defense, speed = speed,
                physical = physical, stamina = stamina, courage = courage, luck = luck
            };
        }

        /// <summary>Todas las estadísticas al mismo valor.</summary>
        public static PlayerStats Uniform(float v) { return Make(v, v, v, v, v, v, v, v); }

        public PlayerStats Plus(PlayerStats o)
        {
            return Make(attack + o.attack, control + o.control, defense + o.defense, speed + o.speed,
                        physical + o.physical, stamina + o.stamina, courage + o.courage, luck + o.luck);
        }

        public PlayerStats Scaled(float k)
        {
            return Make(attack * k, control * k, defense * k, speed * k, physical * k, stamina * k, courage * k, luck * k);
        }

        public PlayerStats Clamped(float min, float max)
        {
            return Make(Mathf.Clamp(attack, min, max), Mathf.Clamp(control, min, max), Mathf.Clamp(defense, min, max),
                        Mathf.Clamp(speed, min, max), Mathf.Clamp(physical, min, max), Mathf.Clamp(stamina, min, max),
                        Mathf.Clamp(courage, min, max), Mathf.Clamp(luck, min, max));
        }

        public bool IsEmpty => attack == 0f && control == 0f && defense == 0f && speed == 0f
                               && physical == 0f && stamina == 0f && courage == 0f && luck == 0f;

        /// <summary>
        /// ÚNICO punto de conversión desde el formato antiguo de 12 valores (assets sin migrar).
        /// Conserva las diferencias relativas entre los personajes existentes.
        /// </summary>
        public static PlayerStats FromLegacy(LegacyStatBlock l)
        {
            return Make(
                l.shoot * 0.75f + l.strength * 0.15f + l.jump * 0.10f,
                (l.dribble + l.pass) * 0.5f,
                l.defense * 0.45f + l.steal * 0.35f + l.block * 0.20f,
                l.speed,
                l.strength * 0.85f + l.jump * 0.15f,
                l.stamina,
                l.sp * 1.4f,
                50f);
        }

        /// <summary>Atajo con los 12 valores antiguos (usado por las herramientas de editor que generan datos).</summary>
        public static PlayerStats FromLegacy(float hp, float sp, float speed, float strength, float dribble, float pass,
                                             float shoot, float defense, float steal, float block, float jump, float stamina)
        {
            return FromLegacy(LegacyStatBlock.Make(hp, sp, speed, strength, dribble, pass, shoot, defense, steal, block, jump, stamina));
        }

        public static PlayerStats GrowthFromLegacy(float hp, float sp, float speed, float strength, float dribble, float pass,
                                                   float shoot, float defense, float steal, float block, float jump, float stamina)
        {
            return GrowthFromLegacy(LegacyStatBlock.Make(hp, sp, speed, strength, dribble, pass, shoot, defense, steal, block, jump, stamina));
        }

        /// <summary>Conversión del crecimiento por nivel antiguo (sin mínimos; Luck no crece).</summary>
        public static PlayerStats GrowthFromLegacy(LegacyStatBlock l)
        {
            var g = FromLegacy(l);
            g.luck = 0f;
            return g;
        }
    }
}
