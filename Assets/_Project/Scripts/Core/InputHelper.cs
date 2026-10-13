using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HoopQuest.Core
{
    /// <summary>
    /// Único punto de acceso al ratón/teclado. Funciona con el Input System nuevo
    /// o con el Input Manager clásico, según lo que tenga activo el proyecto.
    /// </summary>
    public static class InputHelper
    {
        public static Vector2 MouseScreen
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.mousePosition;
#else
                return Vector2.zero;
#endif
            }
        }

        public static bool LeftDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetMouseButtonDown(0);
#else
                return false;
#endif
            }
        }

        public static bool LeftHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetMouseButton(0);
#else
                return false;
#endif
            }
        }

        public static bool LeftUp
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetMouseButtonUp(0);
#else
                return false;
#endif
            }
        }

        /// <summary>DEBUG (Fase 3): Espacio = soltar el balón.</summary>
        public static bool DropBallDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.Space);
#else
                return false;
#endif
            }
        }

        /// <summary>DEBUG (Fase 3): R = salto inicial (balón al aire en el centro).</summary>
        public static bool TipOffDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.R);
#else
                return false;
#endif
            }
        }

        public static bool RightDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetMouseButtonDown(1);
#else
                return false;
#endif
            }
        }

        /// <summary>Eje vertical de la cámara del partido: W = +1 (subir), S = -1 (bajar).</summary>
        public static float CameraPanAxis
        {
            get
            {
                float v = 0f;
#if ENABLE_INPUT_SYSTEM
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.wKey.isPressed) v += 1f;
                    if (Keyboard.current.sKey.isPressed) v -= 1f;
                }
#elif ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKey(KeyCode.W)) v += 1f;
                if (Input.GetKey(KeyCode.S)) v -= 1f;
#endif
                return v;
            }
        }

        /// <summary>Z = robar</summary>
        public static bool StealDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.Z);
#else
                return false;
#endif
            }
        }

        /// <summary>X = taponar</summary>
        public static bool BlockDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.X);
#else
                return false;
#endif
            }
        }

        /// <summary>C = presionar</summary>
        public static bool PressDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.C);
#else
                return false;
#endif
            }
        }
    
        /// <summary>` (tecla bajo Esc): cámara lenta de depuración (alterna).</summary>
        public static bool SlowMoDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.BackQuote);
#else
                return false;
#endif
            }
        }

        /// <summary>\ (depuración): tu base aparece con el balón dentro del área.</summary>
        public static bool DebugZoneDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.P);
#else
                return false;
#endif
            }
        }

        public static bool ShiftHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
                return false;
#endif
            }
        }

        public static bool ShootKeyDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.vKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.V);
#else
                return false;
#endif
            }
        }

        /// <summary>Teclas 1..9 (parte alta del teclado).</summary>
        public static bool NumberDown(int n)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return false;
            switch (n)
            {
                case 1: return Keyboard.current.digit1Key.wasPressedThisFrame;
                case 2: return Keyboard.current.digit2Key.wasPressedThisFrame;
                case 3: return Keyboard.current.digit3Key.wasPressedThisFrame;
                case 4: return Keyboard.current.digit4Key.wasPressedThisFrame;
                default: return false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Alpha0 + n);
#else
            return false;
#endif
        }

        public static bool EscapeDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.Escape);
#else
                return false;
#endif
            }
        }

        /// <summary>E / Espacio / Intro: interactuar o avanzar diálogo.</summary>
        public static bool InteractDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                return k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#else
                return false;
#endif
            }
        }

        /// <summary>M = menú de equipo (plantilla) en el mapa.</summary>
        public static bool MenuDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
                return Input.GetKeyDown(KeyCode.M);
#else
                return false;
#endif
            }
        }

        /// <summary>WASD / flechas.</summary>
        public static Vector2 MoveAxis
        {
            get
            {
                Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return v;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
#elif ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
#endif
                return v.normalized;
            }
        }

        // ---- Navegación de menús (teclado + mando) ----

        /// <summary>Pulsación de navegación vertical este frame: +1 = abajo, -1 = arriba, 0 = nada.</summary>
        public static int NavVertical
        {
            get
            {
                int v = 0;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) v++;
                    if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) v--;
                }
                var g = Gamepad.current;
                if (g != null)
                {
                    if (g.dpad.down.wasPressedThisFrame) v++;
                    if (g.dpad.up.wasPressedThisFrame) v--;
                }
#elif ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) v++;
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) v--;
#endif
                return Mathf.Clamp(v, -1, 1);
            }
        }

        /// <summary>Pulsación de navegación horizontal este frame: +1 = derecha, -1 = izquierda.</summary>
        public static int NavHorizontal
        {
            get
            {
                int v = 0;
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) v++;
                    if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) v--;
                }
                var g = Gamepad.current;
                if (g != null)
                {
                    if (g.dpad.right.wasPressedThisFrame) v++;
                    if (g.dpad.left.wasPressedThisFrame) v--;
                }
#elif ENABLE_LEGACY_INPUT_MANAGER
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) v++;
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) v--;
#endif
                return Mathf.Clamp(v, -1, 1);
            }
        }

        /// <summary>Confirmar en menús: Intro / Espacio / E / botón sur del mando (A).</summary>
        public static bool NavConfirm
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var g = Gamepad.current;
                if (g != null && g.buttonSouth.wasPressedThisFrame) return true;
#endif
                return InteractDown;
            }
        }

        /// <summary>Cancelar en menús: Esc / Retroceso / botón este del mando (B) / clic derecho.</summary>
        public static bool NavCancel
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null && k.backspaceKey.wasPressedThisFrame) return true;
                var g = Gamepad.current;
                if (g != null && g.buttonEast.wasPressedThisFrame) return true;
#endif
                return EscapeDown || RightDown;
            }
        }
}
}
