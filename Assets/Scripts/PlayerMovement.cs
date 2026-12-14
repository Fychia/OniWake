using UnityEngine;
using UnityEngine.InputSystem;

namespace OniWake
{
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private Camera arenaCamera = null;
        [SerializeField, Min(0)] private float speed = 5f;

        private InputAction move;

        private void Awake()
        {
            move = InputSystem.actions.FindAction("Player/Move", true);
            move.Enable();
        }

        private void Update()
        {
            Vector2 direction = move.ReadValue<Vector2>();
            var touch = Touchscreen.current?.primaryTouch;
            if (touch != null && touch.press.isPressed)
            {
                Vector2 drag = touch.position.ReadValue() - touch.startPosition.ReadValue();
                float radius = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) * 0.12f);
                direction = drag / radius;
            }

            Vector2 next = (Vector2)transform.position +
                Vector2.ClampMagnitude(direction, 1f) * (speed * Time.deltaTime);
            float halfHeight = arenaCamera.orthographicSize;
            float limitX = Mathf.Max(0f, halfHeight * arenaCamera.aspect - 0.5f);
            float limitY = Mathf.Max(0f, halfHeight - 0.5f);
            transform.position = new Vector3(Mathf.Clamp(next.x, -limitX, limitX),
                Mathf.Clamp(next.y, -limitY, limitY), 0f);
        }
    }
}
