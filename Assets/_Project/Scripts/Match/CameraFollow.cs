using UnityEngine;
using HoopQuest.Core;

namespace HoopQuest.Match
{
    /// <summary>
    /// Va en la Main Camera. Sigue al balón a lo largo de la cancha vertical (eje Y), con un poco de
    /// anticipación hacia donde va el balón, suavizado y sin salirse de la cancha. Ajustada a la
    /// rejilla de píxeles (1/16) para que el pixel art no "tiemble".
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private float smoothTime = 0.18f;
        [SerializeField] private float lookAhead = 0.35f;     // segundos de velocidad del balón que se anticipan
        [SerializeField] private float maxLookAhead = 4f;

        private Camera cam;
        private BallController ball;
        [SerializeField] private float panSpeed = 16f;        // unidades/s al mantener W o S
        [SerializeField] private float returnDelay = 2.5f;    // segundos sin tocar W/S antes de volver a seguir el balón
        private float pan, lastPanInput = -99f;
        private float velY;
        private float y;
        private bool started;

        // Vista más cercana (estilo DS): 480x270 px de referencia => 16.9 unidades de alto x 30 de ancho.
        private const int RefX = 480, RefY = 270;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = RefY / PlaceholderArt.PPU / 2f;
            foreach (var c in GetComponents<Component>())
            {
                if (c == null || c.GetType().Name != "PixelPerfectCamera") continue;
                var t = c.GetType();
                t.GetProperty("refResolutionX")?.SetValue(c, RefX);
                t.GetProperty("refResolutionY")?.SetValue(c, RefY);
            }
        }

        private void LateUpdate()
        {
            if (ball == null) ball = FindFirstObjectByType<BallController>();
            if (ball == null) return;

            float ahead = Mathf.Clamp(ball.Velocity.y * lookAhead, -maxLookAhead, maxLookAhead);
            if (ball.Holder != null) ahead = Mathf.Clamp(ball.Holder.Velocity.y * lookAhead, -maxLookAhead, maxLookAhead);
            float targetY = ball.Position.y + ahead;
            // El portador queda algo detrás del centro para ver hacia dónde ataca.
            if (ball.Holder != null) targetY += CourtGeometry.AttackDirection(ball.Holder.Side).y * 2.2f;

            float half = cam != null ? cam.orthographicSize : 8.4f;
            float limit = Mathf.Max(0f, CourtGeometry.HalfLength + 1.5f - half);

            // Pan manual: W sube, S baja. Sin tocar nada vuelve a seguir el balón.
            float axis = InputHelper.CameraPanAxis;
            if (Mathf.Abs(axis) > 0.01f)
            {
                lastPanInput = Time.unscaledTime;
                float baseY = Mathf.Clamp(targetY, -limit, limit);
                pan = Mathf.Clamp(baseY + pan + axis * panSpeed * Time.unscaledDeltaTime, -limit, limit) - baseY;
            }
            else if (Time.unscaledTime - lastPanInput > returnDelay) pan = Mathf.MoveTowards(pan, 0f, 12f * Time.unscaledDeltaTime);
            targetY = Mathf.Clamp(targetY + pan, -limit, limit);

            if (!started) { y = targetY; started = true; }
            else y = Mathf.SmoothDamp(y, targetY, ref velY, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            float snapped = Mathf.Round(y * PlaceholderArt.PPU) / PlaceholderArt.PPU;
            transform.position = new Vector3(0f, snapped, transform.position.z);
        }
    }
}
