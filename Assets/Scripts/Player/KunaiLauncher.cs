using System.Collections.Generic;
using UnityEngine;

namespace OniWake
{
    [RequireComponent(typeof(PlayerAttack))]
    public sealed class KunaiLauncher : MonoBehaviour
    {
        [SerializeField] private ArenaWaves waves = null;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField, Min(1f)] private float speed = 12f;
        public float BaseSpeed => speed;
        public int BaseDamage => damage;
        public const int LightningDamage = 5;
        private const float LightningRange = 2.8f;

        // All projectiles launched together share one discharge.
        private sealed class Discharge
        {
            public int Remaining;
            public int Damage;
            public readonly HashSet<EnemyHealth> Targets = new HashSet<EnemyHealth>();
        }

        private sealed class Shot
        {
            public SpriteRenderer Visual;
            public Vector2 Direction;
            public int Damage;
            public int HitsLeft;
            public int Bounces;
            public float Speed;
            public Discharge Lightning;
            public readonly HashSet<EnemyHealth> Hits = new HashSet<EnemyHealth>();
        }

        private readonly List<Shot> pool = new List<Shot>();
        private readonly List<LineRenderer> bolts = new List<LineRenderer>();
        private PlayerAttack attack;
        private Sprite sprite;

        private void Awake()
        {
            attack = GetComponent<PlayerAttack>();
            sprite = CreateSprite();
        }

        private void OnEnable() => attack.Attacked += Launch;

        private void OnDisable()
        {
            attack.Attacked -= Launch;
            foreach (var bolt in bolts)
                if (bolt) bolt.enabled = false;
            foreach (var shot in pool)
                if (shot.Visual) shot.Visual.enabled = false;
        }

        private void Launch(Vector2 direction)
        {
            var upgrades = waves.Upgrades;
            var discharge = upgrades.Lightning > 0 ? new Discharge
            {
                Remaining = upgrades.Lightning,
                Damage = LightningDamage
            } : null;
            FireRow(direction, discharge);
            if (upgrades.Triple == 0) return;
            FireRow(Quaternion.Euler(0, 0, -12f) * direction, discharge);
            FireRow(Quaternion.Euler(0, 0, 12f) * direction, discharge);
        }

        private void FireRow(Vector2 direction, Discharge discharge)
        {
            var upgrades = waves.Upgrades;
            Vector2 lateral = new Vector2(-direction.y, direction.x);
            float spacing = .24f * KunaiUpgrades.Size(upgrades.Giant);
            for (int i = 0; i <= upgrades.Volley; i++)
            {
                float offset = (i - upgrades.Volley * .5f) * spacing;
                Fire(direction, discharge, (Vector2)transform.position + lateral * offset);
            }
        }

        private void Fire(Vector2 direction, Discharge discharge, Vector2 origin)
        {
            Shot shot = pool.Find(item => !item.Visual.enabled);
            if (shot == null)
            {
                var visual = new GameObject("Kunai").AddComponent<SpriteRenderer>();
                visual.sprite = sprite;
                visual.sortingOrder = 2;
                shot = new Shot { Visual = visual };
                pool.Add(shot);
            }

            shot.Direction = direction;
            var upgrades = waves.Upgrades;
            shot.Damage = KunaiUpgrades.ProjectileDamage(damage, upgrades.Triple, upgrades.Giant, upgrades.Volley);
            shot.Speed = KunaiUpgrades.Velocity(speed, upgrades.Speed);
            shot.Visual.transform.localScale = Vector3.one * KunaiUpgrades.Size(upgrades.Giant);
            shot.HitsLeft = 1 + upgrades.Pierce;
            shot.Bounces = upgrades.Scatter;
            shot.Lightning = discharge;
            shot.Hits.Clear();
            shot.Visual.transform.SetPositionAndRotation(origin,
                Quaternion.FromToRotation(Vector3.up, direction));
            shot.Visual.enabled = true;
        }

        private void LateUpdate()
        {
            if (waves.Choosing) return;
            foreach (var shot in pool)
            {
                if (!shot.Visual.enabled) continue;
                if (!waves.Fighting)
                {
                    shot.Visual.enabled = false;
                    continue;
                }

                Vector2 origin = shot.Visual.transform.position;
                float distance = shot.Speed * Time.deltaTime;
                while (shot.HitsLeft > 0 && distance > 0f)
                {
                    var hit = FirstHit(origin, shot, distance, out float travel);
                    if (!hit) break;
                    origin += shot.Direction * travel;
                    distance -= travel;
                    shot.Hits.Add(hit);
                    hit.TakeDamage(shot.Damage);
                    if (shot.Lightning != null) Strike(hit, shot);

                    // Redirect from the actual impact, carrying only unused frame travel.
                    // A bounce spends one redirect instead of a penetration.
                    var target = shot.Bounces > 0 ? Nearest(origin, shot.Hits, float.PositiveInfinity) : null;
                    if (target)
                    {
                        shot.Bounces--;
                        shot.Direction = ((Vector2)target.transform.position - origin).normalized;
                        shot.Visual.transform.rotation = Quaternion.FromToRotation(Vector3.up, shot.Direction);
                    }
                    else if (--shot.HitsLeft == 0)
                    {
                        shot.Visual.enabled = false;
                    }
                }
                if (!shot.Visual.enabled) continue;

                Vector2 next = origin + shot.Direction * distance;
                shot.Visual.transform.position = next;
                if (!waves.Field.Contains(next)) shot.Visual.enabled = false;
            }
        }

        private EnemyHealth Nearest(Vector2 origin, HashSet<EnemyHealth> excluded, float range)
        {
            EnemyHealth nearest = null;
            float best = range * range;
            foreach (var enemy in waves.Targets)
            {
                if (!enemy.isActiveAndEnabled || excluded.Contains(enemy)) continue;
                float sqr = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (sqr > best) continue;
                best = sqr;
                nearest = enemy;
            }
            return nearest;
        }

        private void Strike(EnemyHealth source, Shot shot)
        {
            var discharge = shot.Lightning;
            discharge.Targets.Add(source);
            Vector3 origin = source.transform.position;
            while (discharge.Remaining > 0)
            {
                var nearest = Nearest(origin, discharge.Targets, LightningRange);
                if (!nearest) break;
                discharge.Targets.Add(nearest);
                // The triggering kunai must not bounce back through its own chain.
                shot.Hits.Add(nearest);
                discharge.Remaining--;
                DrawBolt(origin, nearest.transform.position);
                origin = nearest.transform.position;
                nearest.TakeDamage(discharge.Damage);
            }
        }

        private void DrawBolt(Vector3 from, Vector3 to)
        {
            var bolt = bolts.Find(item => !item.enabled);
            if (!bolt)
            {
                bolt = new GameObject("Relâmpago").AddComponent<LineRenderer>();
                bolt.transform.SetParent(transform, false);
                bolt.sharedMaterial = GetComponent<CharacterFrames>().Visual.sharedMaterial;
                bolt.sortingOrder = 4;
                bolt.widthMultiplier = .055f;
                bolt.startColor = Color.white;
                bolt.endColor = Color.cyan;
                bolt.positionCount = 5;
                bolts.Add(bolt);
            }
            Vector3 offset = Vector3.Cross(to - from, Vector3.forward).normalized * .13f;
            for (int i = 0; i < 5; i++)
                bolt.SetPosition(i, Vector3.Lerp(from, to, i * .25f) + (i == 1 ? offset : i == 3 ? -offset : Vector3.zero));
            bolt.enabled = true;
            StartCoroutine(HideBolt(bolt));
        }

        private System.Collections.IEnumerator HideBolt(LineRenderer bolt)
        {
            yield return new WaitForSeconds(.12f);
            bolt.enabled = false;
        }

        // Sweep in impact order, skipping every oni previously hit by this projectile.
        private EnemyHealth FirstHit(Vector2 origin, Shot shot, float distance, out float travel)
        {
            travel = distance;
            EnemyHealth nearest = null;
            var enemies = waves.Targets;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!enemy.isActiveAndEnabled || enemy.CurrentHealth <= 0 || shot.Hits.Contains(enemy)) continue;
                float radius = enemy.HitRadius;
                Vector2 toEnemy = (Vector2)enemy.transform.position - origin;
                float along = Vector2.Dot(toEnemy, shot.Direction);
                float chordSquared = radius * radius - (toEnemy.sqrMagnitude - along * along);
                if (chordSquared < 0f) continue;
                float halfChord = Mathf.Sqrt(chordSquared);
                if (along + halfChord < 0f || along - halfChord > travel) continue;
                nearest = enemy;
                travel = Mathf.Max(0f, along - halfChord);
            }
            return nearest;
        }

        private static Sprite CreateSprite()
        {
            string[] rows = {
                "....W....", "....W....", "...#WS...", "...#WS...", "..#WWS#..",
                "..#WWSS..", ".#WWWSS#.", ".#WWWSS#.", "#WWWWSSS#", ".#WSSSS#.",
                "..#GGG#..", "...#G#...", "...#G#...", "...#G#...", "..#GGG#..",
                "..#G.G#..", "...#G#...", "....G....", "....A....", "....A...."
            };
            var texture = new Texture2D(9, rows.Length, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                texture.SetPixel(x, rows.Length - y - 1, rows[y][x] switch
                {
                    'W' => Color.white,
                    'S' => new Color32(112, 204, 248, 255),
                    'G' => new Color32(255, 193, 65, 255),
                    'A' => new Color32(255, 148, 45, 135),
                    '#' => new Color32(12, 23, 46, 255),
                    _ => Color.clear
                });
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 9, rows.Length),
                new Vector2(0.5f, 0.7f), 32f, 0, SpriteMeshType.FullRect);
        }

        private void OnDestroy()
        {
            foreach (var shot in pool)
                if (shot.Visual) Destroy(shot.Visual.gameObject);
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}
