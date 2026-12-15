using UnityEngine;
using UnityEngine.InputSystem;

namespace OniWake
{
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private ArenaWaves waves = null;
        [SerializeField, Min(0.01f)] private float cooldown = 0.3f;
        public double UntilShot => readyAt - Time.timeAsDouble;
        public bool AimLeft => aim.x < 0f;
        public event System.Action<Vector2> Attacked;

        private Vector2 aim = Vector2.up;
        private double readyAt = double.NegativeInfinity;
        private bool aimingByTouch;
        private PlayerMovement controls;
        private Vector2 lastMousePosition;

        private void Awake() => controls = GetComponent<PlayerMovement>();

        private void LateUpdate()
        {
            if (waves.Choosing)
            {
                aimingByTouch = true;
                if (Mouse.current != null) lastMousePosition = Mouse.current.position.ReadValue();
                return;
            }
            ReadAim();
            if (!waves.Fighting)
            {
                readyAt = double.NegativeInfinity;
                return;
            }
            double now = Time.timeAsDouble;
            if (now + 0.00001 < readyAt) return;

            // Keep the cadence across frame boundaries without bursts after a stall.
            readyAt = (now - readyAt < cooldown ? readyAt : now) + cooldown;
            Attacked?.Invoke(aim);
        }

        private void ReadAim()
        {
            var mouse = Mouse.current;
            Vector2 cursor = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool mouseMoved = cursor != lastMousePosition;
            lastMousePosition = cursor;

            if (controls.TouchActive)
            {
                aimingByTouch = true;
                if (controls.AimPoint is Vector2 point) AimAt(point);
                return;
            }

            if (mouse == null || cursor == Vector2.zero || (aimingByTouch && !mouseMoved)) return;
            aimingByTouch = false;
            AimAt(cursor);
        }

        private void AimAt(Vector2 point)
        {
            if (!waves.PlayArea.Contains(point)) return;
            Vector2 offset = arenaCamera.ScreenToWorldPoint(point) - transform.position;
            if (offset.sqrMagnitude > 0.0001f)
                aim = offset.normalized;
        }
    }
}
