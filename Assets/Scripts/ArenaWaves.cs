using UnityEngine;

namespace OniWake
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        public const int Total = 3;
        private const float Delay = 2f;
        private const int Columns = 3;
        private const int Rows = 2;
        private const float RowGap = 1.25f;

        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;
        [SerializeField] private EnemyHealth enemy = null;

        private readonly EnemyHealth[] enemies = new EnemyHealth[Rows * Columns];
        private readonly EnemyChase[] chasers = new EnemyChase[Rows * Columns];
        private float? nextWaveAt;
        private Rect field;
        public Rect Field => field;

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
            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i] = i == 0 ? enemy : Instantiate(enemy);
                chasers[i] = enemies[i].GetComponent<EnemyChase>();
            }
            FitArena();
            StartWave();
        }

        private void Update()
        {
            FitArena();
        }

        private void FitArena()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0)
                safe = arenaCamera.pixelRect;

            safe.yMax -= ArenaHud.HeaderHeight(safe);
            Vector2 min = arenaCamera.ScreenToWorldPoint(safe.min);
            Vector2 max = arenaCamera.ScreenToWorldPoint(safe.max);
            var bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            if (field == bounds) return;
            field = bounds;
            PlayArea = safe;
            player.transform.position = new Vector3(field.center.x, field.yMin + 1.05f, 0f);
            for (int i = 0; i < chasers.Length; i++)
                chasers[i].FitLane(field, i % Columns - 1, i / Columns, RowGap);
        }

        private void StartWave()
        {
            Health = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                chasers[i].ResetLane();
                if (Current > 1) enemies[i].Respawn(chasers[i].transform.position);
                Health += enemies[i].CurrentHealth;
            }
        }

        private void LateUpdate()
        {
            if (player.CurrentHealth <= 0 || Won) return;

            Health = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].CurrentHealth <= 0) continue;
                Health += enemies[i].CurrentHealth;
                // Advance the leading row first. A rear oni fills an empty lane.
                bool blocked = i >= Columns && enemies[i - Columns].CurrentHealth > 0;
                chasers[i].Advance(blocked ? chasers[i - Columns].transform.position.y + RowGap : field.yMin);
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
