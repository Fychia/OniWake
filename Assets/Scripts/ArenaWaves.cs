using UnityEngine;

namespace OniWake
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        public const int Total = 3;
        private const float Delay = 2f;
        private const int Count = 6;
        private const float Gap = 1.25f;
        private const float DefenseHeight = 1.6f;

        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;
        [SerializeField] private EnemyHealth enemy = null;

        [Header("Rotas | X: esquerda a direita, Y: defesa ao topo (0 a 1)")]
        [SerializeField] private Vector2[] wave1 = null;
        [SerializeField] private Vector2[] wave2 = null;
        [SerializeField] private Vector2[] wave3 = null;
        [SerializeField, Range(1, Total)] private int previewWave = 1;
        [SerializeField] private bool showRouteInPlay = false;

        private readonly EnemyHealth[] enemies = new EnemyHealth[Count];
        private readonly EnemyChase[] chasers = new EnemyChase[Count];
        private float? nextWaveAt;
        private DefenseLine defense;
        private OniRoute route;
        private LineRenderer guide;
        private bool dirty;
        public Rect Field { get; private set; }

        public int Current { get; private set; } = 1;
        public PlayerExperience Experience { get; private set; }
        public KunaiUpgrades Upgrades { get; } = new KunaiUpgrades();
        public bool Choosing => Upgrades.Pending > 0;
        private float previousScale;
        public int Health { get; private set; }
        public int MaxHealth => enemy.MaxHealth * enemies.Length;
        public bool Won => Current == Total && Health == 0;
        public bool Fighting => Health > 0 && player.CurrentHealth > 0;
        public Rect PlayArea { get; private set; }
        public System.Collections.Generic.IReadOnlyList<EnemyHealth> Enemies => enemies;

        private void Start()
        {
            Experience = player.GetComponent<PlayerExperience>();
            Experience.LevelUp += OnLevelUp;
            for (int i = 0; i < Count; i++)
            {
                enemies[i] = i == 0 ? enemy : Instantiate(enemy);
                enemies[i].Defeated += Experience.Gain;
                chasers[i] = enemies[i].GetComponent<EnemyChase>();
            }
            defense = new GameObject("Defense Line").AddComponent<DefenseLine>();
            guide = new GameObject("Route Guide").AddComponent<LineRenderer>();
            guide.transform.SetParent(transform, false);
            guide.sharedMaterial = enemy.GetComponent<SpriteRenderer>().sharedMaterial;
            guide.sortingOrder = -20;
            guide.startColor = guide.endColor = new Color32(255, 224, 42, 215);
            guide.widthMultiplier = 0.055f;
            guide.numCornerVertices = 4;
            guide.numCapVertices = 3;
            FitArena();
            StartWave();
        }

        private void OnLevelUp(int level)
        {
            bool paused = Choosing;
            Upgrades.QueueLevel(level);
            if (paused || !Choosing) return;
            previousScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        public void Choose(KunaiBranch branch)
        {
            if (Upgrades.Choose(branch) && !Choosing)
                Time.timeScale = previousScale;
        }

        private void OnDestroy()
        {
            if (Experience) Experience.LevelUp -= OnLevelUp;
            if (Choosing) Time.timeScale = previousScale;
        }

        private void OnValidate() => dirty = true;

        private void Update()
        {
            FitArena();
            guide.enabled = showRouteInPlay;
        }

        private Rect GetField(out Rect safe)
        {
            safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0)
                safe = arenaCamera.pixelRect;

            safe.yMax -= ArenaHud.HeaderHeight(safe);
            Vector2 min = arenaCamera.ScreenToWorldPoint(safe.min);
            Vector2 max = arenaCamera.ScreenToWorldPoint(safe.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private OniRoute BuildRoute(int wave, Rect bounds)
        {
            Vector2[] points = wave == 1 ? wave1 : wave == 2 ? wave2 : wave3;
            float stopY = bounds.yMin + DefenseHeight + enemy.GetComponent<EnemyChase>().DefenseOffset;
            return new OniRoute(points, bounds, stopY);
        }

        private void FitArena()
        {
            Rect bounds = GetField(out Rect safe);
            bool resized = Field != bounds || PlayArea != safe;
            if (!resized && !dirty) return;
            dirty = false;
            if (resized)
            {
                Field = bounds;
                PlayArea = safe;
                float spacing = Mathf.Min(3.6f, bounds.width * 0.32f, bounds.width * 0.5f - 0.6f);
                player.transform.position = new Vector3(bounds.center.x, bounds.yMin + 0.75f, 0f);
                defense.Fit(bounds, bounds.yMin + DefenseHeight, spacing);
            }
            if (route == null) return;

            var previous = route;
            SetRoute();
            float limit = route.Length;
            for (int i = 0; i < Count; i++)
            {
                if (!enemies[i].gameObject.activeSelf) continue;
                float distance = Mathf.Min(limit, route.Remap(previous, chasers[i].Distance));
                if (distance < 0f)
                {
                    // A shorter route may not have room for the tail yet.
                    enemies[i].gameObject.SetActive(false);
                    continue;
                }
                chasers[i].Place(route, distance);
                limit = distance - Gap;
            }
        }

        private void SetRoute()
        {
            route = BuildRoute(Current, Field);
            guide.positionCount = route.Points.Length;
            guide.SetPositions(route.Points);
            guide.enabled = showRouteInPlay;
        }

        private void StartWave()
        {
            SetRoute();
            Health = 0;
            for (int i = 0; i < Count; i++)
            {
                chasers[i].Place(route, 0f);
                if (Current > 1) enemies[i].Respawn(route.Points[0]);
                Health += enemies[i].CurrentHealth;
                enemies[i].gameObject.SetActive(i == 0);
            }
        }

        private void LateUpdate()
        {
            if (player.CurrentHealth <= 0 || Won) return;

            Health = 0;
            float limit = route.Length;
            for (int i = 0; i < Count; i++)
            {
                if (enemies[i].CurrentHealth <= 0) continue;
                Health += enemies[i].CurrentHealth;
                if (Choosing || limit < 0f) continue;

                if (!enemies[i].gameObject.activeSelf)
                {
                    chasers[i].Place(route, 0f);
                    enemies[i].gameObject.SetActive(true);
                }
                chasers[i].Advance(route, limit);
                limit = chasers[i].Distance - Gap;
            }

            if (Choosing || Health > 0 || Won || player.CurrentHealth <= 0) return;
            nextWaveAt ??= Time.time + Delay;
            if (Time.time < nextWaveAt.Value) return;

            nextWaveAt = null;
            Current++;
            StartWave();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!arenaCamera || !enemy || !Camera.current ||
                Camera.current.cameraType != CameraType.SceneView) return;

            var preview = Application.isPlaying ? route : BuildRoute(previewWave, GetField(out _));
            if (preview == null) return;
            var points = preview.Points;
            Color old = Gizmos.color;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < points.Length; i++)
            {
                if (i > 0) Gizmos.DrawLine(points[i - 1], points[i]);
                Gizmos.DrawSphere(points[i], 0.075f);
                UnityEditor.Handles.Label(points[i] + Vector3.up * 0.14f,
                    i == points.Length - 1 ? "Defesa" : i.ToString());
            }
            Gizmos.color = old;
        }
#endif
    }
}
