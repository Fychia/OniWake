using UnityEngine;

namespace OniWake
{
    // The arena ticks the encounter after the last kunai impact of each frame.
    public sealed class OniBoss
    {
        private const float Spacing = .74f;
        private const float WarningDuration = 1.25f;
        private const float Speed = 1.15f;
        private static readonly Color Violet = new Color32(201, 128, 255, 255);
        private static readonly Color Danger = new Color32(255, 64, 52, 255);
        private readonly Transform root;
        private readonly float[] distances;
        private Transform leader;
        private readonly LineRenderer seal;
        private readonly LineRenderer warning;
        private readonly LineRenderer bolt;
        private OniRoute route;
        private Vector3 defense;
        private float elapsed;
        private float flash;

        public EnemyHealth[] Parts { get; }
        public int MaxHealth { get; }
        public int CurrentHealth
        {
            get
            {
                int sum = 0;
                foreach (var part in Parts) sum += part.CurrentHealth;
                return sum;
            }
        }
        public bool Charging => warning.enabled && root.gameObject.activeSelf;

        public OniBoss(EnemyHealth template, Sprite head, Sprite body, int headHealth,
            int segments, int initial, int increment)
        {
            root = new GameObject("Serpente do Trovão").transform;
            Parts = new EnemyHealth[segments + 1];
            distances = new float[Parts.Length];
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = Parts[i] = Object.Instantiate(template, root);
                part.name = i == 0 ? "Cabeça" : $"Segmento {i}";
                int hp = i == 0 ? headHealth : initial + (i - 1) * increment;
                MaxHealth += hp;
                part.InitializeBoss(hp, i == 0 ? .53f : .36f);
                part.GetComponent<EnemyContactDamage>().enabled = false;
                var frames = part.GetComponent<CharacterFrames>();
                // Keep health feedback but never switch back to the walking oni frames.
                frames.enabled = false;
                frames.Visual.sprite = i == 0 ? head : body;
                frames.Visual.sortingOrder = i == 0 ? 1 : 0;
                frames.SetPortraitScale(i == 0 ? 1.2f : .89f);
            }
            var material = template.GetComponent<CharacterFrames>().Visual.sharedMaterial;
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
            line.transform.SetParent(root, false);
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
            float gap = Mathf.Min(Spacing, next.Length / (Parts.Length - 1));
            float entry = Mathf.Min(next.Length, gap * (Parts.Length - 1) + .2f);
            for (int i = 0; i < distances.Length; i++)
                distances[i] = route == null ? entry - i * gap : next.Remap(route, distances[i]);
            route = next;
            Move(0f);
            float half = bounds.width * .5f;
            warning.SetPosition(0, defense - Vector3.right * half);
            warning.SetPosition(1, defense + Vector3.right * half);
        }

        // Follow the same arc-length trail through corners. Only surviving links
        // reserve space, so a gap closes smoothly even after losing the head.
        private void Move(float dt)
        {
            int front = -1;
            float gap = Mathf.Min(Spacing, route.Length / (Parts.Length - 1));
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = Parts[i];
                if (part.CurrentHealth == 0) continue;
                if (front < 0)
                {
                    leader = part.transform;
                    distances[i] = Mathf.Min(route.Length, distances[i] + Speed * dt);
                }
                else
                {
                    float target = distances[front] - gap;
                    distances[i] = Mathf.MoveTowards(distances[i], target, Speed * 2.5f * dt);
                }
                var position = route.Position(distances[i]);
                part.transform.position = position;
                if (i != 0)
                {
                    Vector3 tangent = route.Position(distances[i] + .12f) - route.Position(distances[i] - .12f);
                    if (tangent.sqrMagnitude > .0001f)
                        part.transform.rotation = Quaternion.FromToRotation(Vector3.down, tangent);
                }
                front = i;
            }
            seal.transform.position = leader.position;
            seal.transform.localScale = Vector3.one * (leader == Parts[0].transform ? .8f : .53f);
        }

        public void Finish()
        {
            warning.enabled = bolt.enabled = seal.enabled = false;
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
            Move(charge <= 0f ? dt : 0f);
            if (charge <= 0f) return;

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
                bolt.SetPosition(i, Vector3.Lerp(leader.position, defense, t) + Vector3.right * offset);
            }
            player.TakeDamage(damage);
            if (player.CurrentHealth <= 0) bolt.enabled = false;
        }
    }
}
