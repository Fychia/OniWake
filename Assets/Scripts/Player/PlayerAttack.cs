using UnityEngine;
using UnityEngine.InputSystem;

namespace OniWake
{
    // Convert a fresh pointer press into one directed attack. The equipped
    // visual/projectile component handles its own effect and collision.
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private ArenaWaves waves = null;
        [SerializeField, Min(0f)] private float cooldown = 0.2f;
        public event System.Action<Vector2> Attacked;
        private float readyAt;

        private void LateUpdate()
        {
            if (!waves.Fighting || Time.time < readyAt) return;

            Vector2 point;
            var touch = Touchscreen.current?.primaryTouch;
            if (touch != null && touch.press.wasPressedThisFrame)
                point = touch.startPosition.ReadValue();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                point = Mouse.current.position.ReadValue();
            else
                return;

            if (!waves.PlayArea.Contains(point)) return;
            Vector2 offset = arenaCamera.ScreenToWorldPoint(point) - transform.position;
            if (offset.sqrMagnitude < 0.0001f) return;
            readyAt = Time.time + cooldown;
            Attacked?.Invoke(offset.normalized);
        }
    }
}
