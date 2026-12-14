using UnityEngine;

namespace OniWake
{
    // The arena ticks the encounter after the last kunai impact of each frame.
    public sealed class OniBoss
    {
        public const float HitRadius = 0.68f;
        private const float WarningDuration = 1.25f;
        private const float Speed = 1.15f;
        private static readonly Color Violet = new Color32(201, 128, 255, 255);
        private static readonly Color Danger = new Color32(255, 64, 52, 255);
        private readonly EnemyChase movement;
        private readonly LineRenderer seal;
        private readonly LineRenderer warning;
        private readonly LineRenderer bolt;
        private OniRoute route;
        private Vector3 defense;
        private float elapsed;
        private float flash;

        public EnemyHealth Health { get; }
        public bool Charging => warning.enabled && Health.isActiveAndEnabled;

        public OniBoss(EnemyHealth body, int health)
        {
            Health = body;
            body.name = "Oni do Trovão";
            body.InitializeBoss(health);
            body.GetComponent<EnemyContactDamage>().enabled = false;
            movement = body.GetComponent<EnemyChase>();
            var frames = body.GetComponent<CharacterFrames>();
            frames.SetPortraitScale(1.45f);
            frames.Visual.color = new Color32(230, 184, 255, 255);
            var material = frames.Visual.sharedMaterial;
            seal = Line("Selo", material, 32, -1, .043f);
            seal.useWorldSpace = false;
            seal.loop = true;
            for (int i = 0; i < seal.positionCount; i++)
            {
                float angle = i * Mathf.PI / 16f;
                float radius = i % 4 == 0 ? .92f : .75f;
                seal.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius);
            }
            warning = Line("Aviso", material, 2, -2, .12f);
            bolt = Line("Raio", material, 13, 3, .085f);
            warning.enabled = bolt.enabled = false;
        }

        private LineRenderer Line(string name, Material material, int points, int order, float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(Health.transform, false);
            line.sharedMaterial = material;
            line.sortingOrder = order;
            line.widthMultiplier = width;
            line.positionCount = points;
            line.numCornerVertices = 3;
            return line;
        }

        public void Fit(Vector2[] points, Rect bounds, Vector3 defensePosition)
        {
            defense = defensePosition;
            // Reserve the edge of the seal without changing the normal oni routes.
            bounds.xMin += .36f;
            bounds.xMax -= .36f;
            bounds.yMax -= .32f;
            var next = new OniRoute(points, bounds, defense.y + 1.05f);
            movement.Place(next, route == null ? 0f : next.Remap(route, movement.Distance));
            route = next;
            float half = bounds.width * .5f;
            warning.SetPosition(0, defense - Vector3.right * half);
            warning.SetPosition(1, defense + Vector3.right * half);
        }

        public void Tick(PlayerHealth player, int damage, float interval)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            flash -= dt;
            bolt.enabled = flash > 0f;
            float charge = Mathf.Clamp01(1f - (interval - elapsed) / WarningDuration);
            seal.transform.Rotate(0, 0, dt * (32f + 160f * charge));
            seal.startColor = seal.endColor = Color.Lerp(Violet, Color.yellow, charge);
            if (charge <= 0f)
            {
                movement.Place(route, Mathf.Min(route.Length, movement.Distance + Speed * dt));
                return;
            }

            // A frame hitch must never skip the warning.
            if (!warning.enabled)
            {
                warning.enabled = true;
                elapsed = interval - WarningDuration;
            }
            warning.widthMultiplier = .12f + .15f * charge;
            warning.startColor = warning.endColor =
                Color.Lerp(Danger, Color.yellow, Mathf.PingPong(elapsed * 5f, 1f));
            if (elapsed < interval) return;

            elapsed = 0f;
            warning.enabled = false;
            flash = .18f;
            bolt.enabled = true;
            bolt.startColor = Color.white;
            bolt.endColor = Color.yellow;
            for (int i = 0; i < bolt.positionCount; i++)
            {
                float t = i / (bolt.positionCount - 1f);
                float offset = i % 2 == 0 ? 0f : (i % 4 == 1 ? .16f : -.16f);
                bolt.SetPosition(i, Vector3.Lerp(Health.transform.position, defense, t) + Vector3.right * offset);
            }
            player.TakeDamage(damage);
            if (player.CurrentHealth <= 0) bolt.enabled = false;
        }
    }
}
