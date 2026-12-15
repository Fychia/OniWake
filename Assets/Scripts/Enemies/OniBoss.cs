using UnityEngine;

namespace OniWake
{
    // The arena ticks the encounter after the last kunai impact of each frame.
    public sealed class OniBoss
    {
        private const float BodyRadius = .40f;
        private const float HeadRadius = .56f;
        private const float PlayerRadius = .32f;
        private float size;
        public float Spacing => 2f * BodyRadius * size;
        private float nextHit;
        private readonly Transform root;
        private readonly float[] collapsed;
        private readonly SpriteRenderer[] remnants;
        private readonly Transform leader;
        private float headDistance;
        private float pursuitSide;
        private readonly LineRenderer seal;
        private OniRoute route;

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
            seal.startColor = seal.endColor = new Color32(201, 128, 255, 255);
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

        public static OniRoute BuildRoute(Vector2[] points, Rect bounds)
        {
            if (points == null || points.Length == 0) points = new[] { Vector2.up };
            var path = new Vector2[points.Length + 1];
            points.CopyTo(path, 0);
            path[0] = new Vector2(points[0].x > .5f ? 1f : 0f, 1f);
            path[path.Length - 1] = new Vector2(.5f, .07f);
            bounds.xMin += .12f;
            bounds.xMax -= .12f;
            bounds.yMax -= .10f;
            return new OniRoute(path, bounds, bounds.yMin + 1.15f, .42f);
        }

        public void Fit(OniRoute next, float spacing)
        {
            headDistance = route == null ? 0f : next.Remap(route, headDistance);
            route = next;
            // Reserve the last approach to the samurai. Test actual chord spacing
            // through every turn, so the tail can enter before contact stops motion.
            size = spacing / (2f * BodyRadius);
            float end = route.DistanceAt(route.Points.Length - 2);
            while (size > .01f)
            {
                float tail = Behind(end, size * (HeadRadius + BodyRadius));
                for (int i = 1; i < Parts.Length && tail >= 0f; i++) tail = Behind(tail, Spacing);
                if (tail >= 0f) break;
                size *= .97f;
            }
            leader.localScale = Vector3.one * (1.2f * size);
            PlaceBody();
        }

        private void Move(float dt, float speed, float recoilDistance, float recoilDuration, float playerX)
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
            if (shrinking)
                headDistance = Mathf.Max(0f, headDistance - recoilDistance * size * recoil);
            else if (headDistance < route.Length)
                headDistance = Mathf.Min(route.Length, headDistance + speed * dt);
            else
            {
                // Extend only the end of the path. Reversing and recoil unwind
                // this same horizontal stretch before returning to the zigzag.
                float target = playerX - route.Points[route.Points.Length - 1].x;
                if (headDistance == route.Length) pursuitSide = Mathf.Sign(target);
                float goal = route.Length + Mathf.Max(0f, pursuitSide * target);
                headDistance = Mathf.MoveTowards(headDistance, goal, speed * dt);
            }
            PlaceBody();
        }

        // Find the preceding point at the desired straight-line separation.
        // Equal arc lengths alone squeeze sprites together around corners.
        private float Behind(float front, float gap)
        {
            if (front <= 0f) return front - gap;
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
            leader.position = Position(headDistance);
            seal.transform.position = leader.position;
            seal.transform.localScale = Vector3.one * (.8f * size);
            float front = headDistance;
            float radius = HeadRadius * size;
            for (int i = 0; i < Parts.Length; i++)
            {
                var part = Parts[i];
                bool alive = part.CurrentHealth > 0;
                float scale = Mathf.SmoothStep(1f, 0f, collapsed[i]);
                var remnant = remnants[i];
                remnant.enabled = false;
                if (scale <= 0f) continue;

                float nextRadius = BodyRadius * scale * size;
                front = Behind(front, radius + nextRadius);
                radius = nextRadius;
                // Bring each link in through the side margin at point zero.
                float entrance = Mathf.Min(.48f, Spacing);
                float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-entrance, -entrance * .55f, front));
                if (reveal <= 0f)
                {
                    if (part.gameObject.activeSelf) part.gameObject.SetActive(false);
                    continue;
                }

                Transform link = alive ? part.transform : remnant.transform;
                link.position = Position(front);
                link.localScale = Vector3.one * (size * reveal * (alive ? 1f : .89f * scale));
                if (alive && !part.gameObject.activeSelf) part.gameObject.SetActive(true);
                if (!alive) remnant.enabled = true;
                Vector3 tangent = Position(front + .12f) - Position(front - .12f);
                if (tangent.sqrMagnitude > .0001f)
                    link.rotation = Quaternion.FromToRotation(Vector3.down, tangent);
            }
        }

        private Vector3 Position(float distance)
        {
            if (distance < 0f)
                return route.Points[0] + (route.Points[1] - route.Points[0]).normalized * distance;
            if (distance > route.Length)
                return route.Points[route.Points.Length - 1] + Vector3.right * (pursuitSide * (distance - route.Length));
            return route.Position(distance);
        }

        public void Finish()
        {
            seal.enabled = false;
            foreach (var remnant in remnants) remnant.enabled = false;
        }

        public void Tick(PlayerHealth player, int damage, float interval, float speed,
            float recoilDistance, float recoilDuration)
        {
            seal.transform.Rotate(0, 0, Time.deltaTime * 32f);
            float reach = HeadRadius * size + PlayerRadius;
            bool atPlayer = Vector2.Distance(player.transform.position, leader.position) <= reach;
            Move(Time.deltaTime, atPlayer ? 0f : speed, recoilDistance, recoilDuration, player.transform.position.x);
            if (Time.time < nextHit) return;

            Vector2 target = player.transform.position;
            bool touching = Vector2.Distance(target, leader.position) <= HeadRadius * size + PlayerRadius;
            foreach (var part in Parts)
            {
                if (touching) break;
                touching = part.isActiveAndEnabled &&
                    Vector2.Distance(target, part.transform.position) <= BodyRadius * size + PlayerRadius;
            }
            if (!touching) return;
            player.TakeDamage(damage);
            nextHit = Time.time + interval;
        }
    }
}
