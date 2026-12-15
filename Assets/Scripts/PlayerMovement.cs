using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OniWake
{
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private ArenaWaves waves = null;
        [SerializeField, Min(0)] private float speed = 5f;

        private InputAction move;
        private TouchControl movement;
        private TouchControl aiming;
        public Vector2? AimPoint => aiming?.position.ReadValue();
        public bool TouchActive { get; private set; }

        private void Awake()
        {
            move = InputSystem.actions.FindAction("Player/Move", true);
            move.Enable();
        }

        private void ReadTouches()
        {
            TouchActive = false;
            var screen = Touchscreen.current;
            if (screen == null || waves.Choosing || !waves.Fighting)
            {
                movement = aiming = null;
                return;
            }
            // Acquire a contact only on its first frame. Crossing the middle
            // never changes its role, and UI gestures cannot enter gameplay.
            foreach (var finger in screen.touches)
            {
                bool began = finger.press.wasPressedThisFrame;
                bool held = finger.press.isPressed;
                TouchActive |= held || finger.press.wasReleasedThisFrame;
                if (!held || began)
                {
                    if (movement == finger) movement = null;
                    if (aiming == finger) aiming = null;
                }
                if (!began || !held) continue;
                Vector2 start = finger.startPosition.ReadValue();
                if (!waves.PlayArea.Contains(start)) continue;
                if (start.x < waves.PlayArea.center.x) movement ??= finger;
                else aiming ??= finger;
            }
        }

        private void Update()
        {
            ReadTouches();
            if (waves.Choosing || !waves.Fighting) return;
            float axis = move.ReadValue<Vector2>().x;
            if (movement != null)
            {
                float drag = movement.position.ReadValue().x - movement.startPosition.ReadValue().x;
                axis = Mathf.Clamp(drag / Mathf.Max(1f, waves.PlayArea.width * .12f), -1f, 1f);
            }
            Vector3 position = transform.position;
            position.x = ClampX(position.x + axis * speed * Time.deltaTime, waves.Field);
            transform.position = position;
        }

        public static float ClampX(float x, Rect field)
        {
            float inset = Mathf.Min(.5f, field.width * .5f);
            return Mathf.Clamp(x, field.xMin + inset, field.xMax - inset);
        }
    }
}
