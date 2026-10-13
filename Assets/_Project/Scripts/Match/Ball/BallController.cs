using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    public enum BallState
    {
        Held,       // un jugador lo lleva (dribla)
        Loose,      // suelto: gravedad, botes y rodadura
        InFlight    // controlado por otro sistema (pase / tiro, FASES 4-5)
    }

    /// <summary>
    /// Física y estado del balón. Trabaja con posición en el suelo (x,y) + ALTURA virtual (z).
    /// El aspecto lo dibuja BallView. Quién lo tiene lo decide PossessionManager.
    /// </summary>
    public class BallController : MonoBehaviour, IMatchSystem, IOrderedSystem
    {
        public int Order => 10;

        [Header("Física (balón suelto)")]
        [SerializeField] private float gravity = 34f;             // u/s^2 sobre la altura virtual
        [SerializeField] private float bounceRestitution = 0.62f; // cuánta altura conserva en cada bote
        [SerializeField] private float rollFriction = 2.4f;       // frenado al rodar
        [SerializeField] private float wallRestitution = 0.6f;

        [Header("Dribleo (balón sujeto)")]
        [SerializeField] private float dribbleMaxHeight = 0.9f;
        [SerializeField] private float holdDistance = 0.55f;
        [SerializeField] private float dribbleRunFrequency = 2.6f;    // botes por segundo corriendo
        [SerializeField] private float dribbleIdleFrequency = 1.8f;   // botes por segundo parado

        /// <summary>Se lanza cuando el balón suelto cruza una línea. Si nadie escucha, rebota en el borde.</summary>
        public event System.Action<Vector2> WentOutOfBounds;

        public BallState State { get; private set; } = BallState.Loose;
        public PlayerController Holder { get; private set; }
        public PlayerController LastHolder { get; private set; }
        public float ReleasedTime { get; private set; } = -99f;

        /// <summary>Posición del balón proyectada en el suelo.</summary>
        public Vector2 Position { get; private set; }
        /// <summary>Altura sobre el suelo (unidades). 0 = tocando el suelo.</summary>
        public float Height { get; private set; }
        public Vector2 Velocity { get; private set; }
        public float VerticalVelocity { get; private set; }

        private float dribblePhase;
        private PlayerAnimationController holderAnim;   // si el portador tiene animación con mano de bote, el balón la sigue

        public void Initialize(MatchManager match)
        {
            Place(Vector2.zero, 0f);
        }

        // ------------------------------------------------------------ API
        public void AttachTo(PlayerController player)
        {
            State = BallState.Held;
            Holder = player;
            LastHolder = player;
            holderAnim = player != null ? player.GetComponent<PlayerAnimationController>() : null;
            Velocity = Vector2.zero;
            VerticalVelocity = 0f;
            dribblePhase = 0f;
        }

        /// <summary>El portador suelta el balón con una velocidad (pase corto, pérdida, etc.).</summary>
        public void Release(Vector2 velocity, float verticalVelocity)
        {
            LastHolder = Holder;
            ReleasedTime = Time.time;
            Holder = null;
            Launch(velocity, verticalVelocity);
        }

        /// <summary>Lanza el balón sin dueño (salto inicial, rebotes...).</summary>
        public void Launch(Vector2 velocity, float verticalVelocity)
        {
            State = BallState.Loose;
            Holder = null;
            Velocity = velocity;
            VerticalVelocity = verticalVelocity;
        }

        public void Place(Vector2 groundPosition, float height)
        {
            State = BallState.Loose;
            Holder = null;
            Position = groundPosition;
            Height = height;
            Velocity = Vector2.zero;
            VerticalVelocity = 0f;
            transform.position = new Vector3(Position.x, Position.y, 0f);
        }

        /// <summary>Para pases y tiros: otro sistema mueve el balón a mano cada frame.</summary>
        public void SetInFlight(Vector2 groundPosition, float height)
        {
            State = BallState.InFlight;
            Holder = null;
            Position = groundPosition;
            Height = height;
            transform.position = new Vector3(Position.x, Position.y, 0f);
        }

        // ------------------------------------------------------------ Tick
        public void Tick(float dt)
        {
            switch (State)
            {
                case BallState.Held: TickHeld(dt); break;
                case BallState.Loose: TickLoose(dt); break;
            }
            transform.position = new Vector3(Position.x, Position.y, 0f);
        }

        private void TickHeld(float dt)
        {
            if (Holder == null) { State = BallState.Loose; return; }

            // Balón SINCRONIZADO con la animación de bote (hojas con fila Dribble/DribbleStand): sigue el punto BallHandPoint y su altura.
            if (holderAnim != null && holderAnim.BallSynced)
            {
                Position = Holder.Position + holderAnim.BallGroundOffset;
                Height = holderAnim.DribbleBallHeight;
                if (holderAnim.DribbleBounceThisFrame) Sfx.Dribble(Holder.IsMoving ? 0.6f : 0.45f);   // toca el suelo
                return;
            }

            Vector2 face = Holder.Facing.sqrMagnitude > 0.01f ? Holder.Facing.normalized : Vector2.up;
            // El balón se lleva a un lado del cuerpo (derecha si mira hacia arriba/abajo).
            float side = Mathf.Abs(face.x) > 0.25f ? Mathf.Sign(face.x) : 1f;
            Position = Holder.Position + new Vector2(side * holdDistance, -0.08f);

            float freq = Holder.IsMoving ? dribbleRunFrequency : dribbleIdleFrequency;
            float prevPhase = dribblePhase;
            dribblePhase = (dribblePhase + dt * freq) % 1f;
            if (dribblePhase < prevPhase) Sfx.Dribble(Holder.IsMoving ? 0.6f : 0.45f);   // el balón toca el suelo
            Height = dribbleMaxHeight * 4f * dribblePhase * (1f - dribblePhase);   // arco parabólico: 0 -> máx -> 0
        }

        private void TickLoose(float dt)
        {
            // Vertical
            VerticalVelocity -= gravity * dt;
            Height += VerticalVelocity * dt;
            bool onGround = false;
            if (Height <= 0f)
            {
                Height = 0f;
                if (VerticalVelocity < -2.5f)
                {
                    if (VerticalVelocity < -4f) Sfx.Dribble(Mathf.Clamp01(-VerticalVelocity / 12f) * 0.7f);
                    VerticalVelocity = -VerticalVelocity * bounceRestitution;   // bote
                    Velocity *= 0.88f;
                }
                else
                {
                    VerticalVelocity = 0f;
                    onGround = true;
                }
            }

            // Horizontal
            if (onGround)
            {
                Velocity *= Mathf.Exp(-rollFriction * dt);
                if (Velocity.sqrMagnitude < 0.01f) Velocity = Vector2.zero;
            }
            Position += Velocity * dt;

            // Fuera de banda (FASE 9): si hay un árbitro escuchando, avisa; si no, rebota en el borde.
            if (WentOutOfBounds != null)
            {
                if (Mathf.Abs(Position.x) > CourtGeometry.HalfWidth + 0.15f || Mathf.Abs(Position.y) > CourtGeometry.HalfLength + 0.15f)
                {
                    Vector2 outPos = Position;
                    Velocity = Vector2.zero;
                    VerticalVelocity = 0f;
                    WentOutOfBounds.Invoke(outPos);
                    return;
                }
            }
            const float m = 0.3f;
            float maxX = CourtGeometry.HalfWidth - m, maxY = CourtGeometry.HalfLength - m;
            Vector2 p = Position, v = Velocity;
            if (p.x > maxX) { p.x = maxX; v.x = -Mathf.Abs(v.x) * wallRestitution; }
            if (p.x < -maxX) { p.x = -maxX; v.x = Mathf.Abs(v.x) * wallRestitution; }
            if (p.y > maxY) { p.y = maxY; v.y = -Mathf.Abs(v.y) * wallRestitution; }
            if (p.y < -maxY) { p.y = -maxY; v.y = Mathf.Abs(v.y) * wallRestitution; }
            Position = p;
            Velocity = v;
        }
    }
}
