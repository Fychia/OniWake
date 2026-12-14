using UnityEngine;

namespace OniWake
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        private const int RouteCount = 3;
        private const float Gap = 1.25f;
        private const float DefenseHeight = 1.6f;

        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;
        [SerializeField] private EnemyHealth enemy = null;

        [Header("Fase")]
        [SerializeField, Min(1)] private int totalOnis = 60;
        [SerializeField, Min(0.05f)] private float spawnInterval = 1f;

        [Header("Chefe | Oni do Trovão")]
        [SerializeField] private EnemyHealth bossTemplate = null;
        [SerializeField] private Sprite headSprite = null;
        [SerializeField] private Sprite segmentSprite = null;
        [SerializeField, Min(1)] private int headHealth = 100;
        [SerializeField, Min(1)] private int bodySegments = 5;
        [SerializeField, Min(1)] private int firstSegmentHealth = 40;
        [SerializeField, Min(1)] private int segmentHealthIncrement = 10;
        [SerializeField, Min(1)] private int bossDamage = 15;
        [SerializeField, Min(1.5f)] private float bossAttackInterval = 4f;

        [Header("Rotas | X: esquerda a direita, Y: defesa ao topo (0 a 1)")]
        [SerializeField] private Vector2[] route1 = null;
        [SerializeField] private Vector2[] route2 = null;
        [SerializeField] private Vector2[] route3 = null;
        [SerializeField, Range(1, RouteCount)] private int previewRoute = 1;
        [SerializeField] private bool showRouteInPlay = false;

        private EnemyHealth[] enemies;
        private EnemyChase[] chasers;
        private int spawned;
        private double nextSpawn;
        private DefenseLine defense;
        private readonly OniRoute[] routes = new OniRoute[RouteCount];
        private readonly LineRenderer[] guides = new LineRenderer[RouteCount];
        private readonly float[] limits = new float[RouteCount];
        private bool dirty;
        public Rect Field { get; private set; }

        public int Total => enemies.Length;
        public int Defeated { get; private set; }
        public PlayerExperience Experience { get; private set; }
        public KunaiUpgrades Upgrades { get; } = new KunaiUpgrades();
        public bool Choosing => Upgrades.Pending > 0;
        private float previousScale;
        public int Health { get; private set; }
        public int MaxHealth => enemy.MaxHealth * enemies.Length;
        public OniBoss Boss { get; private set; }
        public bool Won => Boss != null && Boss.CurrentHealth == 0;
        public bool Fighting => !Won && player.CurrentHealth > 0;
        public Rect PlayArea { get; private set; }
        public System.Collections.Generic.IReadOnlyList<EnemyHealth> Enemies => enemies;
        public System.Collections.Generic.IReadOnlyList<EnemyHealth> Targets => Boss?.Parts ?? enemies;

        private void Start()
        {
            Experience = player.GetComponent<PlayerExperience>();
            Experience.LevelUp += OnLevelUp;
            // Each oni has one identity for the whole run, including projectile hit tracking.
            enemies = new EnemyHealth[totalOnis];
            chasers = new EnemyChase[totalOnis];
            enemy.gameObject.SetActive(false);
            for (int i = 0; i < Total; i++)
            {
                enemies[i] = i == 0 ? enemy : Instantiate(enemy);
                enemies[i].Defeated += OnDefeated;
                chasers[i] = enemies[i].GetComponent<EnemyChase>();
            }
            Health = MaxHealth;
            defense = new GameObject("Defense Line").AddComponent<DefenseLine>();
            for (int i = 0; i < RouteCount; i++)
            {
                var guide = new GameObject($"Route Guide {i + 1}").AddComponent<LineRenderer>();
                guides[i] = guide;
                guide.transform.SetParent(transform, false);
                guide.sharedMaterial = enemy.GetComponent<CharacterFrames>().Visual.sharedMaterial;
                guide.sortingOrder = -20;
                guide.startColor = guide.endColor = new Color32(255, 224, 42, 215);
                guide.widthMultiplier = 0.055f;
                guide.numCornerVertices = 4;
                guide.numCapVertices = 3;
            }
            FitArena();
            Spawn();
        }

        private void OnDefeated(int xp)
        {
            Defeated++;
            Experience.Gain(xp);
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
            foreach (var guide in guides) guide.enabled = showRouteInPlay;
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

        private OniRoute BuildRoute(int number, Rect bounds)
        {
            Vector2[] points = number == 1 ? route1 : number == 2 ? route2 : route3;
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
            Boss?.Fit(route3, bounds, defense.transform.position);
            for (int lane = 0; lane < RouteCount; lane++)
            {
                var previous = routes[lane];
                var route = routes[lane] = BuildRoute(lane + 1, Field);
                guides[lane].positionCount = route.Points.Length;
                guides[lane].SetPositions(route.Points);
                guides[lane].enabled = showRouteInPlay;
                float limit = route.Length;
                for (int i = lane; i < spawned; i += RouteCount)
                {
                    if (!enemies[i].gameObject.activeSelf) continue;
                    float distance = Mathf.Min(limit, route.Remap(previous, chasers[i].Distance));
                    if (distance < 0f)
                    {
                        // On a shorter screen the tail waits off the board until space opens.
                        enemies[i].gameObject.SetActive(false);
                        continue;
                    }
                    chasers[i].Place(route, distance);
                    limit = distance - Gap;
                }
            }
        }

        private void Spawn()
        {
            int index = spawned++;
            chasers[index].Place(routes[index % RouteCount], 0f);
            enemies[index].gameObject.SetActive(true);
            nextSpawn = Time.timeAsDouble + spawnInterval;
        }

        private void LateUpdate()
        {
            if (player.CurrentHealth <= 0) return;

            // Resolve this after projectile impacts, before the HUD decides the result.
            if (Defeated == Total)
            {
                Health = 0;
                if (Choosing || Won) return;
                if (Boss == null)
                {
                    Boss = new OniBoss(bossTemplate, headSprite, segmentSprite, headHealth,
                        bodySegments, firstSegmentHealth, segmentHealthIncrement);
                    Boss.Fit(route3, Field, defense.transform.position);
                }
                Boss.Tick(player, bossDamage, bossAttackInterval);
                return;
            }

            // Include the unspawned reserve so the health bar never refills on entry.
            Health = (Total - spawned) * enemy.MaxHealth;
            for (int lane = 0; lane < RouteCount; lane++)
            {
                var route = routes[lane];
                float limit = route.Length;
                for (int i = lane; i < spawned; i += RouteCount)
                {
                    if (enemies[i].CurrentHealth <= 0) continue;
                    Health += enemies[i].CurrentHealth;
                    if (Choosing || limit < 0f || player.CurrentHealth <= 0) continue;
                    if (!enemies[i].gameObject.activeSelf)
                    {
                        chasers[i].Place(route, 0f);
                        enemies[i].gameObject.SetActive(true);
                    }
                    chasers[i].Advance(route, limit);
                    limit = chasers[i].Distance - Gap;
                }
                limits[lane] = limit;
            }

            if (!Choosing && Fighting && spawned < Total && Time.timeAsDouble >= nextSpawn &&
                limits[spawned % RouteCount] >= 0f)
                Spawn();
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!arenaCamera || !enemy || !Camera.current ||
                Camera.current.cameraType != CameraType.SceneView) return;

            var preview = Application.isPlaying ? routes[previewRoute - 1] : BuildRoute(previewRoute, GetField(out _));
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
