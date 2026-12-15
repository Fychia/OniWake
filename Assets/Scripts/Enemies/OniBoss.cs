using UnityEngine;

namespace OniWake
{
    // The arena ticks the encounter after the last kunai impact of each frame.
    public sealed class OniBoss
    {
        private const float BodyRadius = .40f;
        private const float HeadRadius = .56f;
        // Space between the first waypoint and the HUD that fits a body sprite.
        private const float Entrance = .54f;
        private const float WarningDuration = 1.25f;
        private static readonly Color Violet = new Color32(201, 128, 255, 255);
        private static readonly Color Danger = new Color32(255, 64, 52, 255);
        private readonly Transform root;
        private readonly float[] collapsed;
        private readonly SpriteRenderer[] remnants;
        private readonly Transform leader;
        private float headDistance;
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

        public OniBoss(EnemyHealth template, Sprite head, Sprite body,
            int segments, int initial, int increment)
        {
            root = new GameObject("Serpente do Trovão").transform;
            var material = template.GetComponent<CharacterFrames>().Visual.sharedMaterial;
            // The leader is purely visual. Only body parts enter the combat target list.
            var face = new GameObject("Cabeça").AddComponent<SpriteRenderer>();
            face.sprite = head;
            face.sharedMaterial = material;
            face.sortingOrder = 1;
            leader = face.transform;
            leader.SetParent(root, false);
            leader.localScale = Vector3.one * 1.2f;

            Parts = new EnemyHealth[segments];
            collapsed = new float[segments];
            remnants = new SpriteRenderer[segments];
            for (int i = 0; i < segments; i++)
            {
                var part = Parts[i] = Object.Instantiate(template, root);
                part.name = $"Segmento {i + 1}";
                int hp = initial + i * increment;
                MaxHealth += hp;
                part.InitializeBoss(hp, .36f);
                part.GetComponent<EnemyContactDamage>().enabled = false;
                var frames = part.GetComponent<CharacterFrames>();
                frames.enabled = false;
                frames.Visual.sprite = body;
                frames.SetPortraitScale(.89f);
                part.gameObject.SetActive(false);
                // A closing link has no health, label or collision.
                var remnant = remnants[i] = new GameObject($"Recuo {i + 1}").AddComponent<SpriteRenderer>();
                remnant.transform.SetParent(root, false);
                remnant.sprite = body;
                remnant.sharedMaterial = material;
                remnant.enabled = false;
            }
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

        public static OniRoute BuildRoute(Vector2[] points, Rect bounds, float defenseY)
        {
            // Leave room for the rotating seal around the leading fragment.
            bounds.xMin += .36f;
            bounds.xMax -= .36f;
            bounds.yMax -= .32f;
            var start = new Vector2(.5f, 1f);
            if (points != null && points.Length > 0 && points[0] != start)
            {
                var path = new Vector2[points.Length + 1];
                path[0] = start;
                points.CopyTo(path, 1);
                points = path;
            }
            return new OniRoute(points, bounds, defenseY + 1.05f);
        }

        public void Fit(OniRoute next, Vector3 defensePosition, float width)
        {
            defense = defensePosition;
            if (route != null)
            {
                headDistance = next.Remap(route, headDistance);
            }
            route = next;
            PlaceBody();
            float half = width * .5f - .36f;
            warning.SetPosition(0, defense - Vector3.right * half);
            warning.SetPosition(1, defense + Vector3.right * half);
        }

        private void Move(float dt, float speed, float recoilDistance, float recoilDuration)
        {
            float recoil = 0f;
            bool shrinking = false;
            for (int i = 0; i < Parts.Length; i++)
            {
                if (Parts[i].CurrentHealth > 0 || collapsed[i] >= 1f) continue;
                shrinking = true;
                float before = collapsed[i];
                collapsed[i] = Mathf.Min(1f, before + dt / recoilDuration);
                // Sum simultaneous kills. Each contributes exactly one eased retreat.
                recoil += Mathf.SmoothStep(0f, 1f, collapsed[i]) - Mathf.SmoothStep(0f, 1f, before);
            }
            headDistance = shrinking
                ? Mathf.Max(0f, headDistance - recoilDistance * recoil)
                : Mathf.Min(route.Length, headDistance + speed * dt);
            PlaceBody();
        }

        // Find the preceding point at the desired straight-line separation.
        // Equal arc lengths alone squeeze sprites together around corners.
        private float Behind(float front, float gap)
        {
            Vector3 center = Position(front);
            float near = front - gap;
            float square = gap * gap;
            if ((Position(near) - center).sqrMagnitude >= square - .00001f) return near;
            float far = near - gap;
            while ((Position(far) - center).sqrMagnitude < square) far -= gap;
            for (int step = 0; step < 12; step++)
            {
                float mid = (near + far) * .5f;
                if ((Position(mid) - center).sqrMagnitude < square) near = mid;
                else far = mid;
            }
            return far;
        }

        private void PlaceBody()
        {
            leader.position = route.Position(headDistance);
            seal.transform.position = leader.position;
            seal.transform.localScale = Vector3.one * .8f;
            float front = headDistance;
            float radius = HeadRadius;
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = Parts[i];
                bool alive = part.CurrentHealth > 0;
                float scale = Mathf.SmoothStep(1f, 0f, collapsed[i]);
                var remnant = remnants[i];
                remnant.enabled = false;
                if (scale <= 0f) continue;

                float nextRadius = BodyRadius * scale;
                front = Behind(front, radius + nextRadius);
                radius = nextRadius;
                bool visible = front >= -Entrance;
                if (alive && part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
                if (!visible) continue;

                Transform link = alive ? part.transform : remnant.transform;
                if (!alive)
                {
                    remnant.enabled = true;
                    link.localScale = Vector3.one * (.89f * scale);
                }
                link.position = Position(front);
                Vector3 tangent = Position(front + .12f) - Position(front - .12f);
                if (tangent.sqrMagnitude > .0001f)
                    link.rotation = Quaternion.FromToRotation(Vector3.down, tangent);
            }
        }

        private Vector3 Position(float distance) => distance < 0f
            ? route.Points[0] + Vector3.down * distance
            : route.Position(distance);

        public void Finish()
        {
            warning.enabled = bolt.enabled = seal.enabled = false;
            foreach (var remnant in remnants) remnant.enabled = false;
        }

        public void Tick(PlayerHealth player, int damage, float interval, float speed,
            float recoilDistance, float recoilDuration)
        {
            float dt = Time.deltaTime;
            elapsed += dt;
            flash -= dt;
            bolt.enabled = flash > 0f;
            float charge = Mathf.Clamp01(1f - (interval - elapsed) / WarningDuration);
            seal.transform.Rotate(0, 0, dt * (32f + 160f * charge));
            seal.startColor = seal.endColor = Color.Lerp(Violet, Color.yellow, charge);
            Move(dt, charge <= 0f ? speed : 0f, recoilDistance, recoilDuration);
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
