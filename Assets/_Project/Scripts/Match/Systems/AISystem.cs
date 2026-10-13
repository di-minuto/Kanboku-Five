using System.Collections.Generic;
using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// IA de compañeros y rivales. Controla a TODOS los jugadores excepto el que tú tienes seleccionado.
    ///
    /// Ataque:   el portador decide entre tirar, pasar o avanzar; los demás ocupan posiciones (espaciado).
    /// Defensa:  marcaje al hombre, siempre entre su par y su propio aro (lado de canasta).
    /// Balón suelto: el más cercano de cada equipo va a por él.
    ///
    /// La dificultad NO solo cambia las estadísticas: cambia cómo DECIDE la IA
    /// (tiempo de reacción, qué tiros acepta, si busca pases, si sabe soltar en la zona perfecta,
    /// cuánto se pega al rival y si anticipa hacia dónde corre).
    /// </summary>
    public class AISystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => -15;

        [Header("Activar / desactivar (para depurar)")]
        public bool aiControlsRivals = true;
        public bool aiControlsTeammates = true;

        private struct Profile
        {
            public float reaction;        // segundos entre decisiones
            public float shotThreshold;   // probabilidad mínima para aceptar un tiro
            public float passChance;      // probabilidad de buscar un pase en cada decisión
            public float passMargin;      // cuánto mejor debe ser el pase que tirar
            public float perfectChance;   // probabilidad de soltar en la zona perfecta
            public float stand;           // distancia de marcaje (más pegado = más difícil)
            public float anticipation;    // segundos que anticipa el movimiento del rival
            public float holdMin;         // tiempo mínimo con balón antes de tirar
            public float stealChance;     // prob. de intentar robar por decisión si está pegado al portador
            public float blockChance;     // prob. de saltar a taponar un tiro cercano
            public float pressChance;     // prob. de activar presión sobre el portador
        }

        private static Profile For(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Easy:
                    return new Profile { reaction = 0.60f, shotThreshold = 0.26f, passChance = 0.45f, passMargin = 2.0f, perfectChance = 0.30f, stand = 2.6f, anticipation = 0.0f, holdMin = 1.0f, stealChance = 0.04f, blockChance = 0.20f, pressChance = 0.02f };
                case Difficulty.Hard:
                    return new Profile { reaction = 0.18f, shotThreshold = 0.42f, passChance = 1.00f, passMargin = 0.6f, perfectChance = 0.80f, stand = 1.3f, anticipation = 0.45f, holdMin = 0.5f, stealChance = 0.14f, blockChance = 0.65f, pressChance = 0.20f };
                default:
                    return new Profile { reaction = 0.35f, shotThreshold = 0.35f, passChance = 0.75f, passMargin = 1.2f, perfectChance = 0.55f, stand = 1.8f, anticipation = 0.20f, holdMin = 0.7f, stealChance = 0.08f, blockChance = 0.40f, pressChance = 0.08f };
            }
        }

        private MatchManager match;
        private BallController ball;
        private PossessionManager possession;
        private PassSystem pass;
        private ShotSystem shot;
        private HumanInputSystem human;
        private DefenseSystem defense;
        private Profile prof;
        private TeamSide humanSide;

        private readonly Dictionary<PlayerController, float> nextThink = new Dictionary<PlayerController, float>();
        private readonly HashSet<PlayerController> chasers = new HashSet<PlayerController>();
        private TeamSide? lastOffense;
        private float possessionStart;
        private PlayerController lastPasser;
        private float lastPassTime = -99f;

        public void Initialize(MatchManager m)
        {
            match = m;
            prof = For(m.Config.difficulty);
            humanSide = m.Config.playerControlsHome ? TeamSide.Home : TeamSide.Away;
        }

        private void Resolve()
        {
            if (ball == null) ball = FindFirstObjectByType<BallController>();
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (pass == null) pass = FindFirstObjectByType<PassSystem>();
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
            if (human == null) human = FindFirstObjectByType<HumanInputSystem>();
            if (defense == null) defense = FindFirstObjectByType<DefenseSystem>();
        }

        public void Tick(float dt)
        {
            Resolve();
            if (ball == null || possession == null || PlayerRegistry.All.Count == 0) return;

            TeamSide offense = possession.TeamWithBall ?? possession.LastPossessionSide ?? humanSide;
            if (lastOffense != offense) { lastOffense = offense; possessionStart = Time.time; }

            BuildRoles();
            BuildMarks();
            UpdateChasers();
            UpdatePrimary(offense);

            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || !ControlledByAI(p)) continue;
                if (pass != null && pass.IsChasing(p)) continue;   // el receptor / quien persigue el pase al aire ya va a por él

                if (nextThink.TryGetValue(p, out float t) && Time.time < t) continue;
                nextThink[p] = Time.time + prof.reaction * Random.Range(0.8f, 1.25f);

                if (p.IsLocked) continue;
                if (chasers.Contains(p)) { Chase(p); continue; }
                if (p.Side == offense)
                {
                    if (ball.Holder == p) ThinkCarrier(p);
                    else ThinkOffBall(p);
                }
                else ThinkDefender(p);
            }
        }

        private PlayerController primary, helper;
        /// <summary>Defensor "sobre balón" (el asignado al portador, salvo que otro esté mucho más cerca) y UN solo defensor de ayuda si el portador penetra.</summary>
        private void UpdatePrimary(TeamSide offense)
        {
            primary = null; helper = null;
            var h = ball.Holder;
            if (h == null || h.Side != offense) return;
            PlayerController assigned = null, nearest = null; float bd = float.MaxValue;
            foreach (var d in PlayerRegistry.All)
            {
                if (d == null || d.Side == offense || !ControlledByAI(d)) continue;
                float dist = Vector2.Distance(d.Position, h.Position);
                if (dist < bd) { bd = dist; nearest = d; }
                if (MarkFor(d) == h) assigned = d;
            }
            primary = assigned;
            if (primary == null || (nearest != null && nearest != primary &&
                Vector2.Distance(primary.Position, h.Position) - bd > 4f)) primary = nearest;
            if (primary == null) return;

            // Ayuda: solo si el portador está cerca del aro y se ha deshecho de su par.
            Vector2 defHoop = CourtGeometry.DefendHoop(primary.Side);
            if (Vector2.Distance(h.Position, defHoop) < 11f && Vector2.Distance(h.Position, primary.Position) > 2.2f)
            {
                Vector2 helpSpot = defHoop + (h.Position - defHoop).normalized * 3.4f;
                float best = 8f;
                foreach (var d in PlayerRegistry.All)
                {
                    if (d == null || d.Side == offense || d == primary || !ControlledByAI(d)) continue;
                    float dd = Vector2.Distance(d.Position, helpSpot);
                    if (dd < best) { best = dd; helper = d; }
                }
            }
        }

        private float lastShotTry = -99f;

        private bool ControlledByAI(PlayerController p)
        {
            if (p.Side == humanSide)
            {
                if (!aiControlsTeammates) return false;
                if (p.HumanOrdered && p.IsMoving) return false;            // tiene una ruta tuya (flecha verde)
                return true;
            }
            return aiControlsRivals;
        }

        // ------------------------------------------------------------ balón suelto
        private void UpdateChasers()
        {
            chasers.Clear();
            if (ball.State != BallState.Loose || ball.Holder != null) return;
            Vector2 spot = ball.Position + ball.Velocity * 0.4f;
            for (int s = 0; s < 2; s++)
            {
                var side = (TeamSide)s;
                PlayerController best = null; float bd = float.MaxValue;
                foreach (var p in PlayerRegistry.All)
                {
                    if (p == null || p.Side != side) continue;
                    float d = Vector2.Distance(p.Position, spot);
                    if (d < bd) { bd = d; best = p; }
                }
                if (best != null) chasers.Add(best);
            }
        }

        private void Chase(PlayerController p)
        {
            p.MoveTo(ball.Position + ball.Velocity * 0.4f);
        }

        // ------------------------------------------------------------ portador
        private void ThinkCarrier(PlayerController p)
        {
            if (shot == null || pass == null) return;
            if (shot.IsShotInFlight || pass.IsPassInFlight) return;

            Vector2 hoop = CourtGeometry.AttackHoop(p.Side);
            float d = Vector2.Distance(p.Position, hoop);
            float open = NearestOpponent(p.Position, p.Side);
            float held = Time.time - possessionStart;

            // 1) ¿Tiro?
            if (p.Side != humanSide && d <= ShotSystem.ShootZone && held >= prof.holdMin && Time.time - lastShotTry > 2.5f)   // tu equipo NUNCA tira solo
            {
                var type = shot.Classify(p);
                float chance = shot.ComputeChance(p, type, 0.8f, out _);
                bool good = chance >= prof.shotThreshold && open > 1.6f;
                bool point = d < 4.5f && open > 0.9f;
                bool desperate = held > 6f;
                if (good || point || desperate)
                {
                    float charge = Random.value < prof.perfectChance
                        ? Random.Range(shot.perfectMin + 0.02f, shot.perfectMax - 0.02f)
                        : Random.Range(0.2f, 0.65f);
                    lastShotTry = Time.time;
                    shot.TryShoot(p, charge);
                    return;
                }
            }

            // 2) ¿Pase a alguien mejor colocado?
            if (p.Side != humanSide && held >= prof.holdMin * 0.7f && Random.value < prof.passChance && Time.time - lastPassTime > 0.9f)
            {
                float myValue = Value(p, open) - (d > 16f ? 2f : 0f);
                PlayerController best = null; float bestValue = float.MinValue;
                foreach (var t in PlayerRegistry.All)
                {
                    if (t == null || t == p || t.Side != p.Side) continue;
                    float v = Value(t, NearestOpponent(t.Position, t.Side));
                    v -= Vector2.Distance(p.Position, t.Position) * 0.05f;
                    if (LaneBlocked(p.Position, t.Position, p.Side)) v -= 4f;
                    if (t == lastPasser && Time.time - lastPassTime < 2.5f) v -= 3f;
                    if (v > bestValue) { bestValue = v; best = t; }
                }
                bool pressured = open < 1.4f;
                if (best != null && (bestValue > myValue + prof.passMargin || (pressured && bestValue > myValue - 1f)))
                {
                    lastPasser = p; lastPassTime = Time.time;
                    pass.TryPass(p, best);
                    return;
                }
            }

            // 3) Avanzar hacia el aro rodeando al defensor más cercano
            p.MoveTo(DriveTarget(p, hoop, d));
        }

        private float Value(PlayerController p, float open)
        {
            float chance = shot.ComputeChance(p, shot.Classify(p), 0.8f, out _);
            return chance * 10f + Mathf.Min(open, 4f) * 0.5f;
        }

        private Vector2 DriveTarget(PlayerController p, Vector2 hoop, float d)
        {
            if (d <= 6.5f) return p.Position;                       // ya está en zona de tiro: espera hueco
            Vector2 dir = (hoop - p.Position).normalized;
            Vector2 target = hoop - dir * 6f;
            PlayerController blocker = null; float bd = 4.5f;
            foreach (var o in PlayerRegistry.All)
            {
                if (o == null || o.Side == p.Side) continue;
                Vector2 to = o.Position - p.Position;
                if (Vector2.Dot(to, dir) < 0f) continue;            // solo los que están por delante
                float dist = to.magnitude;
                if (dist < bd) { bd = dist; blocker = o; }
            }
            if (blocker != null)
            {
                Vector2 perp = new Vector2(-dir.y, dir.x);
                float side = -Mathf.Sign(Vector2.Dot(perp, blocker.Position - p.Position));
                if (side == 0f) side = 1f;
                target += perp * side * 3.5f;
            }
            return CourtGeometry.Clamp(target);
        }

        // ------------------------------------------------------------ roles y emparejamientos
        // Anclas de ataque por posición: x = lateral, y = distancia al aro (hacia el centro de la cancha).
        // Cada posición tiene 3 anclas (para cuando hay varios jugadores con el mismo puesto).
        private static readonly Vector2[][] Anchors =
        {
            /* PG */ new[] { new Vector2(0f, 12.5f),   new Vector2(-4.8f, 14.8f), new Vector2(6f, 15.8f) },
            /* SG */ new[] { new Vector2(7.8f, 7.6f),  new Vector2(11.8f, 2.8f),  new Vector2(11.8f, 12.5f) },
            /* SF */ new[] { new Vector2(-7.8f, 7.6f), new Vector2(-11.8f, 2.8f), new Vector2(-11.8f, 12.5f) },
            /* PF */ new[] { new Vector2(4.4f, 5.8f),  new Vector2(-4.6f, 5.8f),  new Vector2(-8.8f, 4f) },
            /* C  */ new[] { new Vector2(-2.4f, 2.4f), new Vector2(2.9f, 2.2f),   new Vector2(0f, 8.5f) },
        };

        private readonly Dictionary<PlayerController, int> roleIdx = new Dictionary<PlayerController, int>();
        private readonly Dictionary<PlayerController, PlayerController> marks = new Dictionary<PlayerController, PlayerController>();
        private readonly List<PlayerController>[,] byRole = new List<PlayerController>[2, 5];
        private float marksBuilt = -99f;
        private int marksCount = -1;

        private void BuildRoles()
        {
            for (int s = 0; s < 2; s++)
                for (int r = 0; r < 5; r++)
                {
                    if (byRole[s, r] == null) byRole[s, r] = new List<PlayerController>();
                    byRole[s, r].Clear();
                }
            foreach (var p in PlayerRegistry.All)
                if (p != null) byRole[(int)p.Side, Mathf.Clamp((int)p.Role, 0, 4)].Add(p);
            roleIdx.Clear();
            for (int s = 0; s < 2; s++)
                for (int r = 0; r < 5; r++)
                {
                    var l = byRole[s, r];
                    l.Sort((a, b) => a.Slot.CompareTo(b.Slot));
                    for (int k = 0; k < l.Count; k++) roleIdx[l[k]] = k;
                }
        }

        /// <summary>Cada defensor marca al rival de SU posición (PG con PG, C con C...). Los que sobran se emparejan por posición parecida.</summary>
        private void BuildMarks()
        {
            if (Time.time - marksBuilt < 2f && marksCount == PlayerRegistry.All.Count) return;
            marksBuilt = Time.time; marksCount = PlayerRegistry.All.Count;
            marks.Clear();
            for (int ds = 0; ds < 2; ds++)
            {
                int os = 1 - ds;
                var freeDef = new List<PlayerController>();
                var freeAtt = new List<PlayerController>();
                for (int r = 0; r < 5; r++)
                {
                    var D = byRole[ds, r]; var A = byRole[os, r];
                    int n = Mathf.Min(D.Count, A.Count);
                    for (int k = 0; k < n; k++) marks[D[k]] = A[k];
                    for (int k = n; k < D.Count; k++) freeDef.Add(D[k]);
                    for (int k = n; k < A.Count; k++) freeAtt.Add(A[k]);
                }
                foreach (var d in freeDef)
                {
                    if (freeAtt.Count == 0) break;
                    PlayerController best = null; float bs = float.MaxValue;
                    foreach (var a in freeAtt)
                    {
                        float sc = Mathf.Abs((int)d.Role - (int)a.Role) * 10f + Vector2.Distance(d.Position, a.Position);
                        if (sc < bs) { bs = sc; best = a; }
                    }
                    marks[d] = best; freeAtt.Remove(best);
                }
            }
        }

        // ------------------------------------------------------------ sin balón (ataque)
        private struct Cut { public Vector2 target; public float until; }
        private readonly Dictionary<PlayerController, Cut> cuts = new Dictionary<PlayerController, Cut>();
        private float nextCutAllowed;

        private void ThinkOffBall(PlayerController p)
        {
            // Desmarque en curso
            if (cuts.TryGetValue(p, out var c))
            {
                if (Time.time < c.until)
                {
                    if (Vector2.Distance(p.Position, c.target) > 0.8f) p.MoveTo(c.target);
                    return;
                }
                cuts.Remove(p);
            }
            Vector2 spot = OffenseSpot(p);
            TryStartCut(p, spot);
            if (cuts.ContainsKey(p)) return;
            if (Vector2.Distance(p.Position, spot) > 1.2f) p.MoveTo(spot);
        }

        /// <summary>Desmarque ocasional hacia el aro (puerta atrás). Solo uno a la vez por la IA y con pausa entre cortes.</summary>
        private void TryStartCut(PlayerController p, Vector2 spot)
        {
            if (Time.time < nextCutAllowed || ball.Holder == null || ball.Holder.Side != p.Side || ball.Holder == p) return;
            if (p.Role == PlayerPosition.PG) return;
            if (Time.time - possessionStart < 1.6f) return;
            Vector2 hoop = CourtGeometry.AttackHoop(p.Side), dir = CourtGeometry.AttackDirection(p.Side);
            float dh = Vector2.Distance(p.Position, hoop);
            if (dh < 5f || dh > 15f) return;
            if (Random.value > (p.Role == PlayerPosition.C ? 0.04f : 0.08f)) return;
            float side = spot.x >= 0f ? -1f : 1f;
            Vector2 tgt = hoop - dir * 2.6f + new Vector2(side * 2.4f, 0f);
            cuts[p] = new Cut { target = CourtGeometry.Clamp(tgt), until = Time.time + 1.5f };
            nextCutAllowed = Time.time + Random.Range(4f, 6.5f);
        }

        /// <summary>Punto dinámico de un jugador sin balón: ancla de su posición + desplazamiento según el balón, líneas de pase y espaciado.</summary>
        private Vector2 OffenseSpot(PlayerController p)
        {
            Vector2 hoop = CourtGeometry.AttackHoop(p.Side);
            Vector2 dir = CourtGeometry.AttackDirection(p.Side);
            int r = Mathf.Clamp((int)p.Role, 0, 4);
            roleIdx.TryGetValue(p, out int k);
            Vector2 a = Anchors[r][k % 3];
            bool big = r >= 3;
            Vector2 ballPos = ball.Holder != null ? ball.Holder.Position : ball.Position;

            // El equipo se mueve con el balón: sube con él (los exteriores más, los interiores poco) y se inclina hacia su lado.
            float D = Vector2.Dot(hoop - ballPos, dir);
            float depth = a.y + Mathf.Clamp((D - 12f) * (big ? 0.15f : 0.45f), big ? -1f : -2f, big ? 3f : 9f);
            float x = a.x + Mathf.Clamp(ballPos.x * 0.25f, -2.5f, 2.5f) * (big ? 0.5f : 1f);
            if (Mathf.Abs(ballPos.x) > 5f && Mathf.Abs(a.x) > 6f && Mathf.Sign(a.x) != Mathf.Sign(ballPos.x)) x += Mathf.Sign(a.x) * 1.2f;   // lado débil: se abre
            Vector2 spot = hoop - dir * depth + new Vector2(x, 0f);

            // Ofrecer línea de pase: si un rival tapa la línea con el portador, se desplaza al hueco más cercano.
            var holder = ball.Holder;
            if (holder != null && holder.Side == p.Side && holder != p && LaneBlocked(holder.Position, spot, p.Side))
            {
                float[] offs = { 2.5f, -2.5f, 4.5f, -4.5f };
                foreach (var o in offs)
                {
                    Vector2 s2 = CourtGeometry.Clamp(spot + new Vector2(o, 0f));
                    if (!LaneBlocked(holder.Position, s2, p.Side)) { spot = s2; break; }
                }
            }

            float ph = (p.name.GetHashCode() & 0xFF) * 0.13f;
            spot += new Vector2(Mathf.Sin(Time.time * 0.6f + ph), Mathf.Cos(Time.time * 0.5f + ph)) * 0.8f;
            return CourtGeometry.Clamp(Separate(p, Separate(p, CourtGeometry.Clamp(spot), 5.6f), 5.6f));
        }

        // ------------------------------------------------------------ defensa (al hombre, con ayudas)
        private void ThinkDefender(PlayerController p)
        {
            var mark = MarkFor(p);
            Vector2 defHoop = CourtGeometry.DefendHoop(p.Side);
            var holder = ball.Holder != null && ball.Holder.Side != p.Side ? ball.Holder : null;
            Vector2 ballPos = holder != null ? holder.Position : ball.Position;
            bool onBall = holder != null && p == primary;
            bool big = p.Role == PlayerPosition.PF || p.Role == PlayerPosition.C;
            Vector2 target;

            if (onBall)
            {
                // Presión al balón: entre el portador y su aro, adelantándose a hacia dónde corre.
                Vector2 hp = holder.Position + holder.Velocity * prof.anticipation;
                Vector2 toHoop = (defHoop - hp).normalized;
                target = hp + toHoop * Mathf.Max(1.1f, prof.stand * 0.7f);
            }
            else if (holder != null && p == helper)
            {
                // Ayuda: se planta entre el balón y el aro; en cuanto el par recupera, vuelve a su hombre.
                target = defHoop + (holder.Position - defHoop).normalized * 3.2f;
            }
            else if (mark != null)
            {
                bool markIsCarrier = holder != null && mark == holder;   // su par ya lo defiende otro: se queda cerrando la pintura
                Vector2 markPos = mark.Position + mark.Velocity * prof.anticipation;
                Vector2 toHoop = defHoop - markPos;
                float dh = Mathf.Max(0.01f, toHoop.magnitude);
                Vector2 dirH = toHoop / dh;
                if (markIsCarrier)
                {
                    target = defHoop + (markPos - defHoop).normalized * 5.5f;
                }
                else
                {
                    Vector2 toBall = ballPos - markPos;
                    float db = toBall.magnitude;
                    Vector2 dirB = db > 0.01f ? toBall / db : dirH;
                    // Con el balón cerca de su par, se pone en línea de pase (entre par y balón, sin perder el lado de canasta).
                    float deny = Mathf.Clamp01(1f - (db - 6f) / 10f);
                    Vector2 off = (dirH * (1f - deny * 0.4f) + dirB * deny * 0.4f).normalized;
                    target = markPos + off * Mathf.Min(prof.stand + 0.6f, dh * 0.5f);

                    // Lado débil: cuanto más lejos del balón está su par, más se hunde hacia la pintura.
                    float far = Mathf.Clamp01((db - 11f) / 14f);
                    float sag = far * (big ? 0.8f : 0.65f);
                    sag += Mathf.Clamp01(Mathf.InverseLerp(30f, 9f, Vector2.Distance(ballPos, defHoop))) * 0.3f;
                    Vector2 paint = defHoop + (markPos - defHoop).normalized * Mathf.Clamp(dh * 0.5f, 3.5f, 8f);
                    target = Vector2.Lerp(target, paint, Mathf.Clamp01(sag));
                }
            }
            else return;

            if (!onBall) target = Separate(p, target, 3.4f);
            if (Vector2.Distance(p.Position, target) > 0.6f) p.MoveTo(CourtGeometry.Clamp(target));

            // Acciones defensivas
            if (defense != null)
            {
                if (onBall)
                {
                    float dMark = Vector2.Distance(p.Position, holder.Position);
                    if (dMark < 1.6f && Random.value < prof.stealChance) defense.TrySteal(p);
                    else if (dMark < 5f && Random.value < prof.pressChance) defense.Press(p);
                }
                if (shot != null && shot.CanBeBlocked && shot.Shooter != null && shot.Shooter.Side != p.Side
                    && Vector2.Distance(p.Position, shot.Shooter.Position) < defense.blockRange - 0.3f
                    && Random.value < prof.blockChance)
                    defense.TryBlock(p);
            }
        }

        private PlayerController MarkFor(PlayerController p)
        {
            if (marks.TryGetValue(p, out var m) && m != null) return m;
            var other = p.Side == TeamSide.Home ? TeamSide.Away : TeamSide.Home;
            return PlayerRegistry.FindNearest(p.Position, 100f, other);
        }

        // ------------------------------------------------------------ utilidades
        /// <summary>Aparta el punto objetivo de los compañeros cercanos para que no se apelotonen.</summary>
        private static Vector2 Separate(PlayerController me, Vector2 target, float Min = 4.2f)
        {
            Vector2 push = Vector2.zero;
            foreach (var o in PlayerRegistry.All)
            {
                if (o == null || o == me || o.Side != me.Side) continue;
                Vector2 otherSpot = o.IsMoving ? o.FinalTarget : o.Position;
                Vector2 d = target - otherSpot;
                float m = d.magnitude;
                if (m < Min)
                {
                    if (m < 0.05f) d = new Vector2(Mathf.Sign(Formation.Lateral(me.Slot) + 0.01f), 0f);
                    else d /= m;
                    push += d * (Min - m) * 0.6f;
                }
            }
            return target + Vector2.ClampMagnitude(push, 3.5f);
        }

        private static float NearestOpponent(Vector2 pos, TeamSide mySide)
        {
            float best = 99f;
            foreach (var o in PlayerRegistry.All)
            {
                if (o == null || o.Side == mySide) continue;
                best = Mathf.Min(best, Vector2.Distance(o.Position, pos));
            }
            return best;
        }

        private static bool LaneBlocked(Vector2 a, Vector2 b, TeamSide mySide)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.01f) return false;
            foreach (var o in PlayerRegistry.All)
            {
                if (o == null || o.Side == mySide) continue;
                float t = Mathf.Clamp01(Vector2.Dot(o.Position - a, ab) / len2);
                if (Vector2.Distance(o.Position, a + ab * t) < 1.6f) return true;
            }
            return false;
        }
    }
}
