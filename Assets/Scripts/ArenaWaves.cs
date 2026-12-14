using UnityEngine;

namespace OniWake
{
    // Resolve each wave after combat and before the HUD reads the result.
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        public const int Total = 3;
        private const float Delay = 2f;
        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;
        [SerializeField] private EnemyHealth enemy = null;

        public int Current { get; private set; } = 1;
        public bool Won => Current == Total && enemy.CurrentHealth == 0;
        private float? nextWaveAt;

        private void Start()
        {
            enemy.transform.position = SpawnPosition();
        }

        private void LateUpdate()
        {
            if (player.CurrentHealth == 0 || Won || enemy.CurrentHealth > 0)
                return;

            nextWaveAt ??= Time.time + Delay;
            if (Time.time < nextWaveAt.Value)
                return;

            nextWaveAt = null;
            Current++;
            enemy.Respawn(SpawnPosition());
        }

        private Vector3 SpawnPosition()
        {
            // Stay in view and use the opposite half of the arena on both axes.
            Vector2 center = arenaCamera.transform.position;
            Vector2 offset = (Vector2)player.transform.position - center;
            float height = arenaCamera.orthographicSize;
            float x = Mathf.Clamp(height * arenaCamera.aspect - 0.6f, 0f, 1.5f);
            float y = Mathf.Clamp(height - 0.6f, 0f, 3f);
            return center + new Vector2(offset.x >= 0 ? -x : x, offset.y > 0 ? -y : y);
        }
    }
}
