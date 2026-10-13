using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Elige y reproduce la animación de un jugador a partir de SU ESTADO (movimiento, dirección, balón, acción actual).
    /// No toca la lógica de juego: solo la lee. Para cambiar de personaje basta con darle otro PlayerSpriteSet.
    ///
    /// Prioridad: acción forzada (PlayerController.PlayAction) > aturdido (Hit) > tiro/mate > tapón (salto) > pase > recibir > correr/regatear > reposo.
    /// </summary>
    public class PlayerAnimationController : MonoBehaviour
    {
        private PlayerController pc;
        private SpriteRenderer body;
        private PlayerSpriteSet set;
        private PassSystem pass;
        private ShotSystem shot;
        private PossessionManager poss;

        private PlayerAction current = PlayerAction.Idle;
        private float clipStart;
        private AnimDir dir = AnimDir.Down;
        private bool flip;
        private readonly bool[] was = new bool[SheetLayout.Clips.Length];
        private readonly float[] edge = new float[SheetLayout.Clips.Length];
        private float frameClock;     // fotogramas acumulados del clip actual (sigue la velocidad de carrera sin saltos)
        private int lastFrame = -1;

        public bool Active => set != null && body != null;
        public PlayerAction Current => current;
        public AnimDir Direction => dir;
        public PlayerSpriteSet Set => set;

        // ---- Puntos de anclaje (hijos del jugador). El balón y los efectos se enganchan a ellos, NO al sprite. ----
        public Transform BallHandPoint { get; private set; }       // mano que bota
        public Transform PassReleasePoint { get; private set; }    // donde el balón sale en un pase
        public Transform ShotReleasePoint { get; private set; }    // donde el balón sale en un tiro
        /// <summary>Altura (unidades) del balón sobre el suelo durante el bote sincronizado con la animación.</summary>
        public float DribbleBallHeight { get; private set; }
        /// <summary>Se activa durante un fotograma cuando el balón toca el suelo en la animación de bote.</summary>
        public bool DribbleBounceThisFrame { get; private set; }
        public bool BallSynced => Active && set.SupportsBallSync && (current == PlayerAction.Dribble || current == PlayerAction.DribbleStand);

        public void Init(PlayerController controller, SpriteRenderer target, PlayerSpriteSet sheet)
        {
            pc = controller; body = target; set = sheet;
            BallHandPoint = MakePoint("BallHandPoint");
            PassReleasePoint = MakePoint("PassReleasePoint");
            ShotReleasePoint = MakePoint("ShotReleasePoint");
            GameEvents.ScoreChanged += OnScore;
            LateUpdateNow();
        }

        /// <summary>Cambiar de personaje en caliente (otra hoja con el mismo formato).</summary>
        public void SetSheet(PlayerSpriteSet sheet) { set = sheet; }

        private Transform MakePoint(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        private void OnDestroy() { GameEvents.ScoreChanged -= OnScore; }

        private void OnScore(TeamSide side, int score)
        {
            if (pc != null && pc.Side == side) pc.PlayAction(PlayerAction.Victory, 1.6f);
        }

        private void LateUpdate() { LateUpdateNow(); }

        private bool Cond(PlayerAction a, bool cond)
        {
            int i = (int)a;
            if (!cond) { was[i] = false; return false; }
            if (!was[i]) { was[i] = true; edge[i] = Time.time; }
            return Time.time - edge[i] < SheetLayout.Duration(a) + 0.3f;   // el gesto dura lo que su clip (+ un respiro)
        }

        private PlayerAction Choose(out Vector2 look)
        {
            look = pc.Facing;
            if (shot == null) shot = FindFirstObjectByType<ShotSystem>();
            if (pass == null) pass = FindFirstObjectByType<PassSystem>();
            if (poss == null) poss = FindFirstObjectByType<PossessionManager>();

            bool shooting = shot != null && shot.IsShotInFlight && shot.Shooter == pc;
            bool dunk = shooting && shot.CurrentType == ShotType.Dunk;
            bool jumping = pc.JumpHeight > 0.05f;
            bool passer = pass != null && pass.IsPassInFlight && pass.Passer == pc;
            bool receiver = pass != null && pass.IsPassInFlight && pass.Receiver == pc && !passer;

            bool cDunk = Cond(PlayerAction.Dunk, dunk);
            bool cShoot = Cond(PlayerAction.Shoot, shooting && !dunk);
            bool cBlock = Cond(PlayerAction.Block, jumping && !shooting);
            bool cPass = Cond(PlayerAction.Pass, passer);
            bool cRecv = Cond(PlayerAction.Receive, receiver);

            if (Time.time < pc.ForcedUntil) return pc.ForcedAction;
            if (pc.IsStunned) return PlayerAction.Hit;
            if (cDunk || cShoot)
            {
                look = CourtGeometry.AttackHoop(pc.Side) - pc.Position;
                return cDunk ? PlayerAction.Dunk : PlayerAction.Shoot;
            }
            if (cBlock) return PlayerAction.Block;
            if (cPass && pass.Receiver != null) { look = pass.Receiver.Position - pc.Position; return PlayerAction.Pass; }
            if (cRecv && pass.Passer != null) { look = pass.Passer.Position - pc.Position; return PlayerAction.Receive; }

            bool moving = pc.IsMoving && !pc.IsLocked;
            bool carrier = poss != null && poss.Holder == pc;
            if (moving) return carrier ? PlayerAction.Dribble : PlayerAction.Run;
            if (carrier && set != null && set.Has(PlayerAction.DribbleStand)) return PlayerAction.DribbleStand;   // parado con balón: bota en el sitio
            return PlayerAction.Idle;
        }

        private void LateUpdateNow()
        {
            if (!Active || pc == null) return;
            var action = Choose(out Vector2 look);
            if (action != current) { current = action; clipStart = Time.time; frameClock = 0f; lastFrame = -1; }

            // dirección (con histéresis para que no parpadee en diagonales)
            if (look.sqrMagnitude > 0.0001f)
            {
                float ax = Mathf.Abs(look.x), ay = Mathf.Abs(look.y);
                if (dir == AnimDir.Side) { if (ay > ax * 1.3f) dir = look.y > 0f ? AnimDir.Up : AnimDir.Down; }
                else { if (ax > ay * 1.3f) dir = AnimDir.Side; else dir = look.y > 0f ? AnimDir.Up : AnimDir.Down; }
                if (dir == AnimDir.Side && ax > 0.05f) flip = look.x < 0f;
            }

            var clip = SheetLayout.Clips[(int)current];
            float fps = clip.fps;
            // Run / Dribble: la cadencia sigue la velocidad REAL (incluye el +10% de una orden manual), así los pasos acompañan al desplazamiento.
            if (current == PlayerAction.Run || current == PlayerAction.Dribble)
                fps *= Mathf.Clamp(pc.EffectiveSpeed / SheetLayout.RunReferenceSpeed, 0.6f, 1.8f);
            frameClock += Time.deltaTime * fps;
            int frame = Mathf.FloorToInt(frameClock);
            frame = clip.loop ? frame % clip.frames : Mathf.Min(frame, clip.frames - 1);

            body.sprite = set.Get(current, dir, frame);
            body.flipX = dir == AnimDir.Side && flip;
            UpdateAnchors(clip.frames, frame);
            lastFrame = frame;
        }

        // Altura del balón (u) en cada fotograma del bote (6 fotogramas; el contacto con el suelo es el fotograma 2) y
        // posición de la mano que bota respecto al jugador (x lateral, y en el suelo). Coincide con el arte de Ryu.
        private static readonly float[] BallH = { 0.40f, 0.22f, 0.00f, 0.16f, 0.32f, 0.42f };
        private const int BounceFrame = 2;

        private void UpdateAnchors(int frames, int frame)
        {
            Vector2 f = pc.Facing.sqrMagnitude > 0.01f ? pc.Facing.normalized : Vector2.up;
            float sgn = body.flipX ? -1f : 1f;
            // puntos de suelta por defecto (delante del cuerpo, a la altura del pecho); se afinarán cuando existan Pass/Shoot
            PassReleasePoint.localPosition = new Vector3(f.x * 0.35f, 0.75f + f.y * 0.1f, 0f);
            ShotReleasePoint.localPosition = new Vector3(f.x * 0.2f, 1.45f, 0f);

            DribbleBounceThisFrame = false;
            if (!BallSynced) { BallHandPoint.localPosition = new Vector3(0.3f * (f.x >= 0f ? 1f : -1f), 0.5f, 0f); return; }

            // mano que bota: lado derecho de la pantalla (arriba/abajo) o la mano adelantada (lateral)
            Vector2 off;
            switch (dir)
            {
                case AnimDir.Up:   off = new Vector2(0.38f, 0.12f); break;
                case AnimDir.Side: off = new Vector2(0.40f * sgn, -0.02f); break;
                default:           off = new Vector2(0.38f, -0.12f); break;
            }
            // interpolación continua entre fotogramas para que la bola no vaya a saltos
            float t = frameClock % frames;
            int i0 = Mathf.FloorToInt(t) % BallH.Length, i1 = (i0 + 1) % BallH.Length;
            DribbleBallHeight = Mathf.Lerp(BallH[i0], BallH[i1], t - Mathf.Floor(t));
            if (frame == BounceFrame && lastFrame != BounceFrame) DribbleBounceThisFrame = true;
            BallHandPoint.localPosition = new Vector3(off.x, DribbleBallHeight, 0f);
            BallGroundOffset = off;
        }

        /// <summary>Desplazamiento en el SUELO del balón respecto al portador mientras se bota (hecho a partir de BallHandPoint).</summary>
        public Vector2 BallGroundOffset { get; private set; }
    }
}
