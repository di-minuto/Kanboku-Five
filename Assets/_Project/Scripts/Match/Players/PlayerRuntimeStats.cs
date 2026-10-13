using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Data;

namespace HoopQuest.Match
{
    /// <summary>
    /// Estadísticas de un jugador DURANTE el partido. Trabaja siempre con una COPIA de las stats base
    /// (PlayerData + nivel): cansancio, buffs, debuffs, técnicas y estados temporales se aplican aquí
    /// y jamás modifican el PlayerData original.
    ///
    ///   Current = (Base  ->  modificadores temporales  ->  penalización por cansancio)  limitado a [1, 999]
    ///
    /// Los sistemas leen <see cref="Current"/> (o los atajos ShotPower, StealPower...) y nunca el PlayerData.
    /// </summary>
    public class PlayerRuntimeStats
    {
        // ------------------------------------------------------------ Parámetros de cansancio (ajustables)
        public const float DrainPerSecond = 0.006f;        // energía (0-1) por segundo corriendo a velocidad de referencia
        public const float DrainStaminaScale = 1.5f;       // el drenaje se multiplica por (1.5 - Stamina/100)
        public const float RecoverPerSecond = 0.020f;      // parado
        public const float RecoverWalkFactor = 0.35f;      // recupera algo si no está corriendo a tope
        public const float FatigueStartEnergy = 0.70f;     // por encima de esta energía no hay penalización
        public const float MaxFatiguePenaltyLow = 0.35f;   // penalización máxima con Stamina 0
        public const float MaxFatiguePenaltyHigh = 0.15f;  // penalización máxima con Stamina 100
        public const float MaxStat = 999f;

        /// <summary>Modificador temporal (buff/debuff/técnica/estado) sobre una estadística.</summary>
        private class Modifier
        {
            public object source;
            public StatType stat;
            public float add;
            public float mult = 1f;
            public float until;     // Time.time; float.MaxValue = permanente hasta Remove
        }

        private PlayerStats baseStats;
        private readonly List<Modifier> mods = new List<Modifier>();
        private PlayerStats cached;
        private int cachedFrame = -1;
        private int version;
        private int cachedVersion = -1;

        /// <summary>Energía física 0-1 (1 = descansado).</summary>
        public float Energy { get; private set; } = 1f;

        public PlayerRuntimeStats(PlayerStats baseCopy)
        {
            baseStats = baseCopy;       // struct: ya es una copia
        }

        /// <summary>Copia de las stats base (con nivel). Solo lectura: cambiarla no toca el PlayerData.</summary>
        public PlayerStats Base => baseStats;

        // ------------------------------------------------------------ Valores efectivos
        /// <summary>Stats actuales: base + modificadores + cansancio. Se cachea por frame.</summary>
        public PlayerStats Current
        {
            get
            {
                if (cachedFrame != Time.frameCount || cachedVersion != version)
                {
                    cached = Compute();
                    cachedFrame = Time.frameCount;
                    cachedVersion = version;
                }
                return cached;
            }
        }

        public float Get(StatType t) { return Current.Get(t); }

        /// <summary>Multiplicador de rendimiento por cansancio (1 = fresco). Afecta a Attack/Control/Defense/Speed/Physical.</summary>
        public float FatigueFactor
        {
            get
            {
                float maxPenalty = Mathf.Lerp(MaxFatiguePenaltyLow, MaxFatiguePenaltyHigh, Mathf.Clamp01(baseStats.stamina / 100f));
                float k = Mathf.Clamp01((FatigueStartEnergy - Energy) / FatigueStartEnergy);
                return 1f - maxPenalty * k;
            }
        }

        private PlayerStats Compute()
        {
            var s = baseStats;
            for (int i = mods.Count - 1; i >= 0; i--)
            {
                var m = mods[i];
                if (Time.time >= m.until) { mods.RemoveAt(i); continue; }
            }
            // primero sumas, luego multiplicadores
            foreach (var m in mods) s.Set(m.stat, s.Get(m.stat) + m.add);
            foreach (var m in mods) if (m.mult != 1f) s.Set(m.stat, s.Get(m.stat) * m.mult);

            float f = FatigueFactor;
            s.attack *= f; s.control *= f; s.defense *= f; s.speed *= f; s.physical *= f;
            return s.Clamped(PlayerStats.Min, MaxStat);
        }

        // ------------------------------------------------------------ Modificadores
        /// <summary>Añade (o reemplaza el del mismo source+stat) un modificador temporal. seconds <= 0 = permanente hasta Remove.</summary>
        public void AddModifier(object source, StatType stat, float add, float mult, float seconds)
        {
            mods.RemoveAll(m => m.source == source && m.stat == stat);
            mods.Add(new Modifier { source = source, stat = stat, add = add, mult = mult, until = seconds > 0f ? Time.time + seconds : float.MaxValue });
            version++;
        }

        /// <summary>Modificador multiplicativo sobre TODAS las estadísticas salvo Luck/Stamina (p. ej. un buff de equipo).</summary>
        public void AddAllMultiplier(object source, float mult, float seconds)
        {
            foreach (var t in PlayerStats.All)
                if (t != StatType.Luck && t != StatType.Stamina) AddModifier(source, t, 0f, mult, seconds);
        }

        public void RemoveModifiers(object source)
        {
            if (mods.RemoveAll(m => m.source == source) > 0) version++;
        }

        public void ClearModifiers() { if (mods.Count > 0) { mods.Clear(); version++; } }
        public bool HasModifier(object source) { return mods.Exists(m => m.source == source && Time.time < m.until); }

        // ------------------------------------------------------------ Energía
        /// <summary>
        /// Avanza la energía. speedFraction = velocidad actual / velocidad de referencia (0 = parado, 1 = corriendo).
        /// </summary>
        public void Tick(float dt, float speedFraction)
        {
            float st = Mathf.Clamp01(baseStats.stamina / 100f);
            if (speedFraction > 0.05f)
            {
                float drain = DrainPerSecond * (DrainStaminaScale - st) * speedFraction;
                Energy = Mathf.Max(0f, Energy - drain * dt);
            }
            else
            {
                float rec = RecoverPerSecond * (0.6f + st * 0.8f) * (1f + baseStats.courage * 0.004f);
                Energy = Mathf.Min(1f, Energy + rec * dt);
            }
            if (speedFraction > 0.05f && speedFraction < 0.5f)
                Energy = Mathf.Min(1f, Energy + RecoverPerSecond * RecoverWalkFactor * dt);
        }

        public void RestoreEnergy(float amount01) { Energy = Mathf.Clamp01(Energy + amount01); }
        public void SetEnergy(float value01) { Energy = Mathf.Clamp01(value01); }

        // ------------------------------------------------------------ Atajos (fórmulas centralizadas en StatFormulas)
        public float Attack => Current.attack;
        public float Control => Current.control;
        public float Defense => Current.defense;
        public float Speed => Current.speed;
        public float Physical => Current.physical;
        public float Stamina => Current.stamina;
        public float Courage => Current.courage;
        public float Luck => Current.luck;

        public float ShotPower => StatFormulas.ShotPower(Current);
        public float DunkPower => StatFormulas.DunkPower(Current);
        public float JumpPower => StatFormulas.JumpPower(Current);
        public float PassAccuracy => StatFormulas.PassAccuracy(Current);
        public float DribblePower => StatFormulas.DribblePower(Current);
        public float StealPower => StatFormulas.StealPower(Current);
        public float BlockPower => StatFormulas.BlockPower(Current);
        public float PhysicalDuel => StatFormulas.PhysicalDuel(Current);
        public float LooseBallRace => StatFormulas.LooseBallRace(Current);
        public float ReboundPower => StatFormulas.ReboundPower(Current);
        public float EvadePower => StatFormulas.EvadePower(Current);
        public float ShieldPower => StatFormulas.ShieldPower(Current);
        public float ContestPower => StatFormulas.ContestPower(Current);
        public float MoveSpeed => StatFormulas.MoveSpeed(Current);
        public float JumpHeight => StatFormulas.JumpHeight(Current);
        public bool CanDunk => StatFormulas.CanDunk(Current);
        public float MaxTension => StatFormulas.MaxTension(Current);
    }
}
