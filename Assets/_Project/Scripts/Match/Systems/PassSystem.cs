using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Pases: el portador lanza el balón a un compañero. El balón vuela en arco hacia donde
    /// el receptor ESTARÁ (pase adelantado). Un rival cercano a la trayectoria puede interceptarlo
    /// (tirada con azar, no gana siempre el mayor). Un pase impreciso puede acabar suelto.
    /// </summary>
    public class PassSystem : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 12;

        [Header("Vuelo")]
        [SerializeField] private float baseSpeed = 11f;          // u/s con Pass bajo
        [SerializeField] private float speedPerPassPoint = 0.05f; // extra por punto de Pass
        [SerializeField] private float releaseHeight = 1.2f;
        [SerializeField] private float arcHeight = 0.9f;         // altura extra por pase largo
        [SerializeField] private float maxPassDistance = 30f;

        [Header("Precisión / intercepción")]
        [SerializeField] private float maxErrorRadius = 1.6f;    // error máximo con Pass 0 a larga distancia
        [SerializeField] private float interceptRadius = 1.0f;
        [SerializeField] private float interceptMaxHeight = 2.4f;
        [SerializeField] private float catchRadius = 1.0f;

        private MatchManager match;
        private BallController ball;
        private PossessionManager possession;

        private PlayerController passer, receiver;
        private Vector2 start, target;
        private float duration, elapsed, peak;
        private readonly System.Collections.Generic.HashSet<PlayerController> rolled =
            new System.Collections.Generic.HashSet<PlayerController>();

        private PassMarker marker;
        private void ShowMarker(Vector2 pos) { HideMarker(); marker = PassMarker.Create(pos, null, 8f); }
        private void HideMarker() { if (marker != null) { marker.Remove(); marker = null; } }
        /// <summary>Anula el pase en vuelo (y quita la marca). El balón queda suelto donde esté.</summary>
        public void Cancel() { if (!IsPassInFlight) { HideMarker(); return; } Finish("Pase cancelado"); }
        public bool IsPassInFlight { get; private set; }
        /// <summary>true si el pase va a un PUNTO del campo (no a un jugador concreto).</summary>
        public bool IsAirPass { get; private set; }
        private PlayerController airChaser;
        public bool IsChasing(PlayerController p) { return IsPassInFlight && (p == receiver || p == airChaser); }
        public PlayerController Receiver => receiver;
        public PlayerController Passer => passer;
        public TeamSide PassingSide => passer != null ? passer.Side : TeamSide.Home;
        public string LastResult { get; private set; } = "";
        /// <summary>Técnica de pase: el próximo pase no falla ni se puede interceptar.</summary>
        public bool NextPassPerfect { get; set; }
        public float PerfectUntil { get; set; }
        private bool perfectPass;

        public void Initialize(MatchManager m)
        {
            match = m;
            Resolve();   // (el resto de sistemas puede no estar registrado aún: se reintenta más tarde)
        }

        private void Resolve()
        {
            if (ball == null) ball = match.GetSystem<BallController>();
            if (possession == null) possession = match.GetSystem<PossessionManager>();
            if (possession == null) possession = FindFirstObjectByType<PossessionManager>();
            if (ball == null) ball = FindFirstObjectByType<BallController>();
        }

        /// <summary>Intenta un pase. Devuelve false si no se puede (no eres el portador, ya hay un pase...).</summary>
        public bool TryPass(PlayerController from, PlayerController to)
        {
            Resolve();
            if (ball == null || possession == null) { Debug.LogWarning($"[Pase] sin ball/possession ({ball == null}/{possession == null})"); return false; }
            if (IsPassInFlight || from == null || to == null || from == to) return false;
            if (possession.Holder != from || from.Side != to.Side) { Debug.LogWarning("[Pase] portador no coincide"); return false; }

            float dist = Vector2.Distance(from.Position, to.Position);
            if (dist > maxPassDistance) { LastResult = "Pase demasiado largo"; return false; }

            float passStat = from.Stats.PassAccuracy;
            float speed = baseSpeed + passStat * speedPerPassPoint;

            // Pase adelantado: iteramos para estimar dónde estará el receptor al llegar el balón.
            Vector2 origin = ball.Position;
            Vector2 aim = to.Position;
            for (int i = 0; i < 3; i++)
            {
                float t = Vector2.Distance(origin, aim) / speed;
                aim = to.PredictPosition(t);
            }

            // Error de puntería: crece con la distancia y baja con la estadística Pass.
            float skill = Mathf.Clamp01(passStat / 100f);
            float distK = Mathf.Clamp01(dist / 20f);
            float err = maxErrorRadius * (1f - skill * 0.85f) * (0.25f + 0.75f * distK);
            perfectPass = NextPassPerfect && Time.time < PerfectUntil;
            NextPassPerfect = false;
            if (!perfectPass) aim += Random.insideUnitCircle * err * Random.value;

            passer = from; receiver = to; IsAirPass = false; airChaser = null;
            start = origin; target = aim;
            float len = Vector2.Distance(start, target);
            duration = Mathf.Max(0.12f, len / speed);
            elapsed = 0f;
            peak = arcHeight * Mathf.Clamp01(len / 14f);
            rolled.Clear();

            from.FaceTowards(target - from.Position);
            ball.Release(Vector2.zero, 0f);          // deja de ser del portador
            Sfx.Play("pass", 0.9f);
            ball.SetInFlight(start, releaseHeight);
            IsPassInFlight = true;

            // El receptor corre hacia el punto de encuentro.
            to.MoveTo(target);
            LastResult = $"Pase: {from.Data.displayName} -> {to.Data.displayName}";
            ShowMarker(target);
            return true;
        }


        /// <summary>Pase "al aire": el balón vuela a un punto del campo. El compañero más cercano (y el rival más cercano)
        /// corren a por él; quien llegue antes se lo queda.</summary>
        public bool TryPassToPoint(PlayerController from, Vector2 point)
        {
            Resolve();
            if (ball == null || possession == null || from == null) return false;
            if (IsPassInFlight || possession.Holder != from) return false;

            Vector2 dir = point - from.Position;
            if (dir.magnitude > maxPassDistance) point = from.Position + dir.normalized * maxPassDistance;
            point = CourtGeometry.Clamp(point, 0.8f);
            if (Vector2.Distance(point, from.Position) < 1.5f) { LastResult = "Pase demasiado corto"; return false; }

            float passStat = from.Stats.PassAccuracy;
            float speed = baseSpeed + passStat * speedPerPassPoint;
            float dist = Vector2.Distance(from.Position, point);
            float skill = Mathf.Clamp01(passStat / 100f);
            float err = maxErrorRadius * 0.5f * (1f - skill * 0.85f) * Mathf.Clamp01(dist / 20f);
            perfectPass = NextPassPerfect && Time.time < PerfectUntil;
            NextPassPerfect = false;
            Vector2 aim = point;
            if (!perfectPass) aim += Random.insideUnitCircle * err * Random.value;

            // quién irá a por él
            PlayerController mate = null, foe = null; float bm = float.MaxValue, bf = float.MaxValue;
            foreach (var p in PlayerRegistry.All)
            {
                if (p == null || p == from) continue;
                float d = Vector2.Distance(p.Position, aim);
                if (p.Side == from.Side) { if (d < bm) { bm = d; mate = p; } }
                else if (d < bf) { bf = d; foe = p; }
            }

            passer = from; receiver = mate; airChaser = foe;
            start = ball.Position; target = aim;
            float len = Vector2.Distance(start, target);
            duration = Mathf.Max(0.15f, len / speed);
            elapsed = 0f;
            peak = arcHeight * Mathf.Clamp01(len / 12f) + 0.3f;
            rolled.Clear();

            from.FaceTowards(target - from.Position);
            ball.Release(Vector2.zero, 0f);
            Sfx.Play("pass", 0.9f);
            ball.SetInFlight(start, releaseHeight);
            IsPassInFlight = true;
            IsAirPass = true;

            if (mate != null && bm > 9f) mate = null;      // solo reacciona un compañero que esté cerca del destino
            receiver = mate;
            if (mate != null) mate.MoveTo(target);
            if (foe != null) foe.MoveTo(target);
            ShowMarker(point);
            LastResult = "Pase al aire";
            return true;
        }

        public void Tick(float dt)
        {
            if (!IsPassInFlight) return;
            if (ball.State != BallState.InFlight) { IsPassInFlight = false; HideMarker(); return; }
            if (elapsed > duration + 3f) { Finish("Pase perdido"); return; }   // otro sistema lo cogió

            elapsed += dt;
            float k = Mathf.Clamp01(elapsed / duration);
            Vector2 pos = Vector2.Lerp(start, target, k);
            float h = Mathf.Lerp(releaseHeight, 1.0f, k) + peak * 4f * k * (1f - k);
            ball.SetInFlight(pos, h);

            // 1) Intercepciones
            foreach (var d in PlayerRegistry.All)
            {
                if (d == null || d.Side == passer.Side || rolled.Contains(d) || perfectPass) continue;
                if (h > interceptMaxHeight) continue;
                if (Vector2.Distance(d.Position, pos) > interceptRadius) continue;
                rolled.Add(d);
                float chance = Mathf.Clamp(0.30f + (d.Stats.StealPower - passer.Stats.PassAccuracy) * 0.006f, 0.08f, 0.80f);
                if (Random.value < chance)
                {
                    Finish($"¡Interceptado por {d.Data.displayName}!");
                    Sfx.Play("steal", 0.9f);
                    possession.GiveBall(d);
                    return;
                }
            }

            // 2) Recepción (en cuanto un compañero toca el balón, o al llegar)
            if (IsAirPass)
            {
                if (elapsed > 0.2f && h <= interceptMaxHeight)
                {
                    PlayerController catcher = null; float cd = catchRadius + 0.2f;
                    foreach (var p in PlayerRegistry.All)
                    {
                        if (p == null || p.Side != passer.Side || p == passer && elapsed < 0.6f) continue;
                        float dd = Vector2.Distance(p.Position, pos);
                        if (dd < cd) { cd = dd; catcher = p; }
                    }
                    if (catcher != null)
                    {
                        Finish($"Pase al aire cogido por {catcher.Data.displayName}");
                        Sfx.Play("receive", 0.9f);
                        possession.GiveBall(catcher);
                        catcher.Stop();
                        return;
                    }
                }
            }
            else
            {
                float rd = Vector2.Distance(receiver.Position, pos);
                if (rd <= catchRadius && h <= interceptMaxHeight)
                {
                    Finish($"Pase completado a {receiver.Data.displayName}");
                    Sfx.Play("receive", 0.9f);
                    possession.GiveBall(receiver);
                    receiver.Stop();
                    return;
                }
            }

            // 3) Llegó al destino y nadie lo cogió: balón suelto siguiendo su inercia.
            if (k >= 1f)
            {
                Vector2 v = (target - start).normalized * 4f;
                Finish("Pase fallido: balón suelto");
                ball.Place(pos, h);
                ball.Launch(v, 0f);
            }
        }

        private void Finish(string result)
        {
            LastResult = result;
            IsPassInFlight = false;
            IsAirPass = false;
            airChaser = null;
            HideMarker();
            Debug.Log("[Pase] " + result);
        }
    }
}
