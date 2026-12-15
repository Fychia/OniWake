using UnityEngine;

namespace OniWake
{
    [DefaultExecutionOrder(50)]
    public sealed class ArenaWaves : MonoBehaviour
    {
        private const int RouteCount = 3;
        private const float DefenseHeight = 1.42f;

        [SerializeField] private Camera arenaCamera = null;
        [SerializeField] private PlayerHealth player = null;

        [Header("Chefe | Serpente do Trovão")]
        [SerializeField] private EnemyHealth bossTemplate = null;
        [SerializeField] private Sprite headSprite = null;
        [SerializeField] private Sprite segmentSprite = null;
        [SerializeField, Min(1)] private int bodySegments = 10;
        [SerializeField, Min(0)] private int additionalSegments = 55;
        [Tooltip("Distância entre centros. Reduzida automaticamente se o corpo não couber.")]
        [SerializeField, Range(.2f, .8f)] private float bodySpacing = .5f;
        [SerializeField, Min(1)] private int firstSegmentHealth = 100;
        [SerializeField, Min(1)] private int segmentHealthIncrement = 5;
        [SerializeField, Min(1)] private int contactDamage = 15;
        [SerializeField, Min(.1f)] private float contactInterval = 3f;
        [SerializeField, Min(.001f)] private float advanceSpeed = .105f;
        [SerializeField, Min(.01f)] private float speedMultiplier = 2f;
        [SerializeField, Min(0f)] private float recoilDistance = .8f;
        [SerializeField, Min(.05f)] private float recoilDuration = .52f;
        // At most 14 offers, leaving at least three eligible branches even
        // when the player focuses all choices on maxing individual branches.
        [Tooltip("Percentual de vida máxima perdido entre escolhas")]
        [SerializeField, Range(7, 50)] private int rewardPercent = 10;

        [Header("Rotas | X: esquerda a direita, Y: samurai ao topo (0 a 1)")]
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
        public int RewardCount => 99 / rewardPercent;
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
                bodySegments + additionalSegments, firstSegmentHealth, segmentHealthIncrement);
            foreach (var part in Boss.Parts) part.Defeated += OnFragmentDestroyed;
            FitArena();
        }

        private void OnFragmentDestroyed(int unusedXp)
        {
            Defeated++;
        }

        private bool OfferUpgrades()
        {
            int lost = Boss.MaxHealth - Boss.CurrentHealth;
            while (RewardsEarned < RewardCount &&
                   (long)lost * 100 >= (long)(RewardsEarned + 1) * rewardPercent * Boss.MaxHealth)
            {
                RewardsEarned++;
                Upgrades.QueueReward();
            }
            if (!Choosing) return false;
            previousScale = Time.timeScale;
            Time.timeScale = 0f;
            return true;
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
                float x = Field.width > 0f ? PlayerMovement.ClampX(player.transform.position.x, bounds) : bounds.center.x;
                Field = bounds;
                PlayArea = safe;
                float spacing = Mathf.Min(3.6f, bounds.width * 0.32f, bounds.width * 0.5f - 0.6f);
                player.transform.position = new Vector3(x, bounds.yMin + 0.75f, 0f);
                defense.Fit(bounds, bounds.yMin + DefenseHeight, spacing);
            }
            var route = OniBoss.BuildRoute(Path, bounds);
            Boss.Fit(route, bodySpacing);
            guide.positionCount = route.Points.Length;
            guide.SetPositions(route.Points);
            guide.enabled = showRouteInPlay;
        }

        private void LateUpdate()
        {
            if (!Choosing && Fighting && !OfferUpgrades())
                Boss.Tick(player, contactDamage, contactInterval, advanceSpeed * speedMultiplier,
                    recoilDistance, recoilDuration);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!arenaCamera || !Camera.current || Camera.current.cameraType != CameraType.SceneView) return;
            var bounds = GetField(out _);
            var preview = OniBoss.BuildRoute(Path, bounds);
            if (preview == null) return;
            Color old = Gizmos.color;
            Gizmos.color = Color.yellow;
            for (int i = 1; i < preview.Points.Length; i++)
                Gizmos.DrawLine(preview.Points[i - 1], preview.Points[i]);
            var points = preview.Waypoints;
            for (int i = 0; i < points.Length; i++)
            {
                Gizmos.DrawSphere(points[i], 0.075f);
                UnityEditor.Handles.Label(points[i] + Vector3.up * 0.14f,
                    i == points.Length - 1 ? "Samurai" : i == 0 ? "Início" : i.ToString());
            }
            Gizmos.color = old;
        }
#endif
    }
}
