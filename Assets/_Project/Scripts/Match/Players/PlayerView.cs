using UnityEngine;

namespace HoopQuest.Match
{
    /// <summary>
    /// Todo lo visual de un jugador: sprite (de frente / de espaldas), sombra, triángulo amarillo del jugador
    /// controlado, saltito al andar y orden de dibujado por Y.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerView : MonoBehaviour
    {
        private PlayerController pc;
        private SpriteRenderer body, shadow, marker;
        private Sprite front, back;
        private float markerBase;
        private SpriteRenderer bubble;
        private SpriteRenderer[] stars;
        private PassSystem pass;
        private bool wasPassing;
        private static Sprite bubbleSprite, starSprite;
        private PlayerAnimationController anim;
        private float heightScale = 1f;
        private bool Sheet => anim != null && anim.Active;

        private static Sprite MakeSprite(string[] rows, Color32 on, Color32 edge, float ppu = 16f)
        {
            int h = rows.Length, w = rows[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = rows[h - 1 - y][x];
                    px[y * w + x] = c == '#' ? on : (c == 'o' ? edge : new Color32(0, 0, 0, 0));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), ppu);
        }

        public void Build(PlayerController controller, Sprite frontSprite, Sprite backSprite = null)
        {
            pc = controller;
            front = frontSprite;
            back = backSprite != null ? backSprite : frontSprite;

            // El cuerpo va en un hijo para poder "saltar" (tapón) sin mover al jugador.
            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(transform, false);
            body = bodyGo.AddComponent<SpriteRenderer>();
            body.sprite = front;

            shadow = CreateChild("Shadow", PlaceholderArt.Shadow(), "Shadows", 0, 0.05f);
            markerBase = front != null ? front.bounds.size.y + 0.35f : 2f;
            marker = CreateChild("Marker", PlaceholderArt.Marker(), "Effects", 12, markerBase);
            marker.enabled = false;

            if (bubbleSprite == null)
                bubbleSprite = MakeSprite(new[] {
                    "ooooooooo",
                    "o#######o",
                    "o###o###o",
                    "o###o###o",
                    "o###o###o",
                    "o#######o",
                    "o###o###o",
                    "ooooooooo",
                    "...ooo...",
                    "....o...." }, new Color32(255, 255, 255, 255), new Color32(40, 30, 60, 255));
            if (starSprite == null)
                starSprite = MakeSprite(new[] { ".#.", "###", ".#." }, new Color32(255, 230, 60, 255), new Color32(0, 0, 0, 0));
            bubble = CreateChild("Bubble", bubbleSprite, "Effects", 13, markerBase + 0.1f);
            bubble.enabled = false;
            stars = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++) { stars[i] = CreateChild("Star" + i, starSprite, "Effects", 13, markerBase); stars[i].enabled = false; }
        }

        /// <summary>Activa el spritesheet animado (PlayerAnimationController). Sin hoja, se usa el sprite estático de antes.</summary>
        public void UseSheet(PlayerSpriteSet set)
        {
            if (set == null || body == null) return;
            anim = gameObject.AddComponent<PlayerAnimationController>();
            anim.Init(pc, body, set);
            markerBase = set.SpriteHeight + 0.45f;
            float cm = pc.Data != null ? pc.Data.heightCm : 180f;
            heightScale = Mathf.Lerp(0.9f, 1.1f, Mathf.InverseLerp(160f, 215f, cm));
        }

        private SpriteRenderer CreateChild(string childName, Sprite sprite, string layer, int order, float y)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            SortingUtil.Apply(sr, layer, order);
            return sr;
        }

        private void LateUpdate()
        {
            if (pc == null) return;

            // Más abajo en pantalla (Y menor) = más cerca de la cámara = se dibuja encima.
            int order = -Mathf.RoundToInt(transform.position.y * 100f);
            SortingUtil.Apply(body, "Characters", order);

            // De espaldas si va hacia arriba (se aleja de la cámara), de frente si va hacia abajo.
            Vector2 f = pc.Facing;
            if (!Sheet)
            {
                if (f.y > 0.35f) body.sprite = back; else if (f.y < -0.2f) body.sprite = front;
                if (Mathf.Abs(f.x) > 0.25f) body.flipX = f.x < 0f;
            }

            bool walking = !Sheet && pc.IsMoving && !pc.IsLocked;
            float t = Time.time;
            float ph = t * 12f + transform.position.x * 1.7f;
            float bob = Sheet ? 0f : walking ? Mathf.Abs(Mathf.Sin(ph)) * 0.12f : Mathf.Sin(t * 2.4f + transform.position.x) * 0.012f;
            float rot = 0f, sx = 1f, sy = 1f, ox = 0f;

            if (walking)
            {
                rot = Mathf.Sin(ph) * 6f;                       // balanceo al correr
                sy = 1f + Mathf.Sin(ph * 2f) * 0.05f; sx = 1f - (sy - 1f) * 0.8f;
                ox = Mathf.Sin(ph) * 0.03f;
            }
            // Gesto (pase / tiro / regate): encoge y estira en la dirección mirada.
            if (pass == null) pass = FindFirstObjectByType<PassSystem>();
            bool passing = pass != null && pass.IsPassInFlight && pass.Passer == pc;
            if (passing && !wasPassing) pc.Pulse();
            wasPassing = passing;
            float since = t - pc.PulseTime;
            if (!Sheet && since >= 0f && since < 0.35f)
            {
                float k = since / 0.35f;
                float squash = k < 0.3f ? Mathf.Lerp(0f, -0.18f, k / 0.3f) : Mathf.Lerp(-0.18f, 0.12f, (k - 0.3f) / 0.7f) * (1f - k);
                sy += squash; sx -= squash * 0.7f;
                rot += -Mathf.Clamp(pc.Facing.x, -1f, 1f) * 10f * (1f - k);
                ox += pc.Facing.x * 0.12f * (1f - k);
            }
            bool stunned = pc.IsStunned;
            if (stunned && !Sheet)
            {
                rot = Mathf.Sin(t * 14f) * 9f; ox = Mathf.Sin(t * 22f) * 0.05f; sy = 0.92f;
            }
            body.color = stunned ? new Color(0.8f, 0.8f, 0.9f) : Color.white;
            body.transform.localPosition = new Vector3(ox, pc.JumpHeight + bob, 0f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            body.transform.localScale = new Vector3(sx * heightScale, sy * heightScale, 1f);

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].enabled = stunned;
                if (stunned)
                {
                    float a = t * 6f + i * 2.094f;
                    stars[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 0.45f, markerBase - 0.05f + Mathf.Sin(a) * 0.12f, 0f);
                }
            }
            bool wantsBall = pass != null && pass.IsPassInFlight && pass.Receiver == pc && pc.Side == pass.PassingSide;
            bubble.enabled = wantsBall;
            if (wantsBall) bubble.transform.localPosition = new Vector3(0f, markerBase + 0.25f + Mathf.Abs(Mathf.Sin(t * 8f)) * 0.08f, 0f);

            marker.enabled = pc.IsSelected;
            if (pc.IsSelected)
                marker.transform.localPosition = new Vector3(0f, markerBase + pc.JumpHeight + Mathf.Abs(Mathf.Sin(Time.time * 5f)) * 0.18f, 0f);
        }
    }
}
