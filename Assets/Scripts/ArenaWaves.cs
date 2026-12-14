using UnityEngine;

namespace OniWake
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        public const int Total = 3;
        private const float Delay = 2f;
        private const int Lanes = 3;
        private const int Count = Lanes * 2;
        private const float Gap = 1.25f;

        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;
        [SerializeField] private EnemyHealth enemy = null;

        // Entries 0..2 lead their lanes. Each subsequent entry follows i - Lanes.
        private readonly EnemyHealth[] enemies = new EnemyHealth[Count];
        private readonly EnemyChase[] chasers = new EnemyChase[Count];
        private readonly float[] enterAt = new float[Count];
        private float? nextWaveAt;
        private DefenseLine defense;
        public Rect Field { get; private set; }

        public int Current { get; private set; } = 1;
        public int Health { get; private set; }
        public int MaxHealth => enemy.MaxHealth * enemies.Length;
        public bool Won => Current == Total && Health == 0;
        public bool Fighting => Health > 0 && player.CurrentHealth > 0;
        public Rect PlayArea { get; private set; }
        public System.Collections.Generic.IReadOnlyList<EnemyHealth> Enemies => enemies;

        private void Start()
        {
            // The scene instance already carries the prefab overrides and player target.
            for (int i = 0; i < Count; i++)
            {
                enemies[i] = i == 0 ? enemy : Instantiate(enemy);
                chasers[i] = enemies[i].GetComponent<EnemyChase>();
            }
            defense = new GameObject("Defense Line").AddComponent<DefenseLine>();
            FitArena();
            StartWave();
        }

        private void Update() => FitArena();

        private void FitArena()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0)
                safe = arenaCamera.pixelRect;

            safe.yMax -= ArenaHud.HeaderHeight(safe);
            Vector2 min = arenaCamera.ScreenToWorldPoint(safe.min);
            Vector2 max = arenaCamera.ScreenToWorldPoint(safe.max);
            var bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            if (Field == bounds && PlayArea == safe) return;
            Field = bounds;
            PlayArea = safe;

            float playerY = min.y + 0.75f;
            float defenseY = playerY + 0.85f;
            float spacing = Mathf.Min(3.6f, bounds.width * 0.32f, bounds.width * 0.5f - 0.6f);
            player.transform.position = new Vector3(bounds.center.x, playerY, 0f);
            defense.Fit(bounds, defenseY, spacing);
            for (int i = 0; i < Count; i++)
            {
                float x = bounds.center.x + (i % Lanes - 1) * spacing;
                chasers[i].FitLane(x, max.y - 0.65f, defenseY);
            }
        }

        private void StartWave()
        {
            Health = 0;
            for (int i = 0; i < Count; i++)
            {
                chasers[i].ResetLane();
                if (Current > 1) enemies[i].Respawn(chasers[i].transform.position);
                Health += enemies[i].CurrentHealth;
                int lane = i % Lanes;
                // Start in the center, then alternate the sides. Stagger the second arrivals.
                float delay = lane == 1 ? 0f : lane == 0 ? 0.24f : 0.48f;
                if (i >= Lanes) delay += 1.15f + lane * 0.18f;
                enterAt[i] = Time.time + delay;
                if (delay > 0f) enemies[i].gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (player.CurrentHealth <= 0 || Won) return;

            Health = 0;
            for (int i = 0; i < Count; i++)
            {
                if (enemies[i].CurrentHealth <= 0) continue;
                // Queued onis count toward wave health but cannot be hit before entering.
                Health += enemies[i].CurrentHealth;
                float minimumY = Field.yMin;
                if (i >= Lanes && enemies[i - Lanes].CurrentHealth > 0)
                    minimumY = chasers[i - Lanes].transform.position.y + Gap;

                if (!enemies[i].gameObject.activeSelf)
                {
                    if (Time.time < enterAt[i] || minimumY > chasers[i].transform.position.y)
                        continue;
                    enemies[i].gameObject.SetActive(true);
                }
                chasers[i].Advance(minimumY);
            }

            if (Health > 0 || Won || player.CurrentHealth <= 0) return;
            nextWaveAt ??= Time.time + Delay;
            if (Time.time < nextWaveAt.Value) return;

            nextWaveAt = null;
            Current++;
            StartWave();
        }
    }
}
