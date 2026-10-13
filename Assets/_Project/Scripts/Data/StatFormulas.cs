using UnityEngine;

namespace HoopQuest.Data
{
    /// <summary>
    /// TODAS las fórmulas derivadas de las 8 estadísticas, con sus pesos, en un único sitio.
    /// Para reequilibrar el juego basta con tocar las constantes de aquí.
    /// Cada fórmula recibe un <see cref="PlayerStats"/> (normalmente <c>PlayerRuntimeStats.Current</c>, que ya
    /// incluye cansancio y buffs) y devuelve un valor en la misma escala 0-100.
    /// Suerte (Luck) NUNCA decide una acción: solo aparece como pequeño peso en LooseBallRace/ReboundPower
    /// y como <see cref="LuckNudge"/> (variación mínima).
    /// </summary>
    public static class StatFormulas
    {
        // ------------------------------------------------------------ Pesos
        // DribblePower = Control*0.7 + Speed*0.3
        public const float DribbleControl = 0.7f, DribbleSpeed = 0.3f;
        // StealPower = Defense*0.7 + Speed*0.3
        public const float StealDefense = 0.7f, StealSpeed = 0.3f;
        // BlockPower = Defense*0.6 + Physical*0.25 + Courage*0.15
        public const float BlockDefense = 0.6f, BlockPhysical = 0.25f, BlockCourage = 0.15f;
        // PhysicalDuel = Physical*0.7 + Courage*0.3
        public const float DuelPhysical = 0.7f, DuelCourage = 0.3f;
        // LooseBallRace = Speed*0.7 + Control*0.2 + Luck*0.1
        public const float RaceSpeed = 0.7f, RaceControl = 0.2f, RaceLuck = 0.1f;
        // ReboundPower = Physical*0.45 + Defense*0.25 + Control*0.15 + Luck*0.15
        public const float ReboundPhysical = 0.45f, ReboundDefense = 0.25f, ReboundControl = 0.15f, ReboundLuck = 0.15f;
        // Derivadas adicionales (mismo criterio)
        public const float DunkAttack = 0.7f, DunkPhysical = 0.3f;             // DunkPower
        public const float JumpPhysical = 0.6f, JumpSpeed = 0.4f;              // JumpPower (altura de salto)
        public const float EvadeSpeed = 0.6f, EvadeControl = 0.4f;             // EvadePower (esquivar)
        public const float ShieldControl = 0.6f, ShieldPhysical = 0.4f;        // ShieldPower (proteger balón con contacto)
        public const float ContestDefense = 0.7f, ContestSpeed = 0.3f;         // ContestPower (molestar un tiro)

        // ------------------------------------------------------------ Otros parámetros
        public const float MoveSpeedBase = 2.3f, MoveSpeedPerPoint = 0.036f;   // Speed 78 -> ~5.1 u/s
        public const float DunkMinPower = 45f;                                  // JumpPower mínimo para poder machacar
        public const float TensionBase = 25f, TensionPerCourage = 0.30f, TensionPerStamina = 0.10f;   // reserva de "tensión" (SP) para técnicas
        public const float TensionRegenBase = 0.5f, TensionRegenPerCourage = 0.010f;                  // x spRegenPerSecond
        public const float StunMaxFactor = 1.15f, StunMinFactor = 0.85f;        // Courage 0 -> x1.15, Courage 100 -> x0.85
        public const float LuckMaxNudge = 0.03f;                                // máx. variación (±) que aporta Luck a una probabilidad 0-1
        public const float LuckPointNudge = 3f;                                 // idem en puntos de duelo (escala 0-100)

        // ------------------------------------------------------------ Fórmulas del enunciado
        public static float ShotPower(PlayerStats s) { return s.attack; }
        public static float PassAccuracy(PlayerStats s) { return s.control; }
        public static float DribblePower(PlayerStats s) { return s.control * DribbleControl + s.speed * DribbleSpeed; }
        public static float StealPower(PlayerStats s) { return s.defense * StealDefense + s.speed * StealSpeed; }
        public static float BlockPower(PlayerStats s) { return s.defense * BlockDefense + s.physical * BlockPhysical + s.courage * BlockCourage; }
        public static float PhysicalDuel(PlayerStats s) { return s.physical * DuelPhysical + s.courage * DuelCourage; }
        public static float LooseBallRace(PlayerStats s) { return s.speed * RaceSpeed + s.control * RaceControl + s.luck * RaceLuck; }
        public static float ReboundPower(PlayerStats s)
        {
            return s.physical * ReboundPhysical + s.defense * ReboundDefense + s.control * ReboundControl + s.luck * ReboundLuck;
        }

        // ------------------------------------------------------------ Derivadas
        public static float DunkPower(PlayerStats s) { return s.attack * DunkAttack + s.physical * DunkPhysical; }
        public static float JumpPower(PlayerStats s) { return s.physical * JumpPhysical + s.speed * JumpSpeed; }
        public static float EvadePower(PlayerStats s) { return s.speed * EvadeSpeed + s.control * EvadeControl; }
        public static float ShieldPower(PlayerStats s) { return s.control * ShieldControl + s.physical * ShieldPhysical; }
        public static float ContestPower(PlayerStats s) { return s.defense * ContestDefense + s.speed * ContestSpeed; }

        /// <summary>¿Puede machacar? Requiere salto/físico suficiente.</summary>
        public static bool CanDunk(PlayerStats s) { return JumpPower(s) >= DunkMinPower; }

        /// <summary>Velocidad de movimiento en unidades/segundo a partir de Speed.</summary>
        public static float MoveSpeed(PlayerStats s) { return MoveSpeedBase + s.speed * MoveSpeedPerPoint; }

        /// <summary>Altura del salto (visual y alcance de manos): 0.9-1.9 aprox.</summary>
        public static float JumpHeight(PlayerStats s) { return 0.9f + JumpPower(s) * 0.01f; }

        /// <summary>Reserva máxima de tensión (SP) para técnicas especiales.</summary>
        public static float MaxTension(PlayerStats s) { return Mathf.Max(30f, TensionBase + s.courage * TensionPerCourage + s.stamina * TensionPerStamina); }
        public static float TensionRegenMultiplier(PlayerStats s) { return TensionRegenBase + s.courage * TensionRegenPerCourage; }

        /// <summary>Multiplicador de la duración de un aturdimiento (Valor alto = se recupera antes).</summary>
        public static float StunMultiplier(PlayerStats s)
        {
            return Mathf.Lerp(StunMaxFactor, StunMinFactor, Mathf.Clamp01(s.courage / 100f));
        }

        /// <summary>Presión: el Valor reduce el castigo por defensa/ambiente (0 = sin reducción, 1 = máxima).</summary>
        public static float PressureResistance(PlayerStats s) { return Mathf.Clamp01(s.courage / 100f); }

        // ------------------------------------------------------------ Suerte
        /// <summary>Variación aleatoria pequeña centrada en 0 (±max). Luck sesga ligeramente a favor.</summary>
        public static float LuckNudge(PlayerStats s, float max)
        {
            float bias = (s.luck - 50f) / 50f;                 // -1..1
            return Mathf.Clamp(Random.Range(-1f, 1f) * 0.6f + bias * 0.4f, -1f, 1f) * max;
        }

        /// <summary>Variación para probabilidades 0-1.</summary>
        public static float LuckChance(PlayerStats s) { return LuckNudge(s, LuckMaxNudge); }
        /// <summary>Variación para puntuaciones de duelo (0-100).</summary>
        public static float LuckPoints(PlayerStats s) { return LuckNudge(s, LuckPointNudge); }
    }
}
