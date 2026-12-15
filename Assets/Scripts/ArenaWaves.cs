using UnityEngine;

namespace OniWake
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        private const int RouteCount = 3;
        private const float DefenseHeight = 1.6f;

        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;

        [Header("Chefe | Serpente do Trovão")]
        [SerializeField] private EnemyHealth bossTemplate = null;
        [SerializeField] private Sprite headSprite = null;
        [SerializeField] private Sprite segmentSprite = null;
        [SerializeField, Min(1)] private int bodySegments = 10;
        [SerializeField, Min(1)] private int firstSegmentHealth = 100;
        [SerializeField, Min(1)] private int segmentHealthIncrement = 100;
        [SerializeField, Min(1)] private int bossDamage = 15;
        [SerializeField, Min(1.5f)] private float bossAttackInterval = 42f;
        [SerializeField, Min(.001f)] private float advanceSpeed = .042f;
        [SerializeField, Min(0f)] private float recoilDistance = .8f;
        [SerializeField, Min(.05f)] private float recoilDuration = .52f;
        private const int RewardInterval = 3;

        [Header("Rotas | X: esquerda a direita, Y: defesa ao topo (0 a 1)")]
        [SerializeField] private Vector2[] route1 = null;
        [SerializeField] private Vector2[] route2 = null;
        [SerializeField] private Vector2[] route3 = null;
        [SerializeField, Range(1, RouteCount)] private int activeRoute = 3;
        [SerializeField] private bool showRouteInPlay = false;

        private DefenseLine defense;
        private LineRenderer guide;
        private Vector2[] Path => activeRoute == 1 ? route1 : activeRoute == 2 ? route2 : route3;
        private bool dirty;
        public Rect Field { get; private set; }

        public int Total => Boss.Parts.Length;
        public int Defeated { get; private set; }
        public int RewardsEarned { get; private set; }
        public int RewardCount => Mathf.Min((Total - 1) / RewardInterval, 3 * KunaiUpgrades.MaxLevel);
        public KunaiUpgrades Upgrades { get; } = new KunaiUpgrades();
        public bool Choosing => Upgrades.Pending > 0;
        private float previousScale;
        public OniBoss Boss { get; private set; }
        public bool Won => Boss != null && Boss.CurrentHealth == 0;
        public bool Fighting => !Won && player.CurrentHealth > 0;
        public Rect PlayArea { get; private set; }
        public System.Collections.Generic.IReadOnlyList<EnemyHealth> Targets => Boss.Parts;

        private void Start()
        {
            defense = new GameObject("Defense Line").AddComponent<DefenseLine>();
            guide = new GameObject("Route Guide").AddComponent<LineRenderer>();
            guide.transform.SetParent(transform, false);
            guide.sharedMaterial = bossTemplate.GetComponent<CharacterFrames>().Visual.sharedMaterial;
            guide.sortingOrder = -20;
            guide.startColor = guide.endColor = new Color32(255, 224, 42, 215);
            guide.widthMultiplier = 0.055f;
            guide.numCornerVertices = guide.numCapVertices = 4;

            Boss = new OniBoss(bossTemplate, headSprite, segmentSprite,
                bodySegments, firstSegmentHealth, segmentHealthIncrement);
            foreach (var part in Boss.Parts) part.Defeated += OnFragmentDestroyed;
            FitArena();
        }

        private void OnFragmentDestroyed(int unusedXp)
        {
            Defeated++;
            if (Defeated % RewardInterval != 0 || RewardsEarned >= RewardCount) return;
            RewardsEarned++;
            Upgrades.QueueReward();
            if (Upgrades.Pending > 1) return;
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
            if (Boss != null)
                foreach (var part in Boss.Parts) part.Defeated -= OnFragmentDestroyed;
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
            var route = OniBoss.BuildRoute(Path, bounds, defense.transform.position.y);
            Boss.Fit(route, defense.transform.position, bounds.width);
            guide.positionCount = route.Points.Length;
            guide.SetPositions(route.Points);
            guide.enabled = showRouteInPlay;
        }

        private void LateUpdate()
        {
            if (!Choosing && Fighting)
                Boss.Tick(player, bossDamage, bossAttackInterval, advanceSpeed, recoilDistance, recoilDuration);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!arenaCamera || !Camera.current || Camera.current.cameraType != CameraType.SceneView) return;
            var bounds = GetField(out _);
            var preview = OniBoss.BuildRoute(Path, bounds, bounds.yMin + DefenseHeight);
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
