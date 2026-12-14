using System.Collections.Generic;
using UnityEngine;

namespace OniWake
{
    [RequireComponent(typeof(PlayerAttack))]
    public sealed class KunaiLauncher : MonoBehaviour
    {
        [SerializeField] private ArenaWaves waves = null;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField, Min(1f)] private float speed = 15f;

        private sealed class Shot
        {
            public SpriteRenderer Visual;
            public Vector2 Direction;
        }

        private readonly List<Shot> pool = new List<Shot>();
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
            foreach (var shot in pool)
                if (shot.Visual) shot.Visual.enabled = false;
        }

        private void Launch(Vector2 direction)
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
            shot.Visual.transform.SetPositionAndRotation(transform.position,
                Quaternion.FromToRotation(Vector3.up, direction));
            shot.Visual.enabled = true;
        }

        private void LateUpdate()
        {
            foreach (var shot in pool)
            {
                if (!shot.Visual.enabled) continue;
                if (!waves.Fighting)
                {
                    shot.Visual.enabled = false;
                    continue;
                }

                Vector2 origin = shot.Visual.transform.position;
                float distance = speed * Time.deltaTime;
                var hit = FirstHit(origin, shot.Direction, distance);
                if (hit != null)
                {
                    shot.Visual.enabled = false;
                    hit.TakeDamage(damage);
                    continue;
                }

                Vector2 next = origin + shot.Direction * distance;
                shot.Visual.transform.position = next;
                if (!waves.Field.Contains(next)) shot.Visual.enabled = false;
            }
        }

        // Sweep each frame's segment against the oni silhouettes. Only the nearest
        // intersection counts, even if the segment crosses two onis in one frame.
        private EnemyHealth FirstHit(Vector2 origin, Vector2 direction, float distance)
        {
            const float radius = 0.5f;
            EnemyHealth nearest = null;
            var enemies = waves.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!enemy.isActiveAndEnabled || enemy.CurrentHealth <= 0) continue;
                Vector2 toEnemy = (Vector2)enemy.transform.position - origin;
                float along = Vector2.Dot(toEnemy, direction);
                float chordSquared = radius * radius - (toEnemy.sqrMagnitude - along * along);
                if (chordSquared < 0f) continue;
                float halfChord = Mathf.Sqrt(chordSquared);
                if (along + halfChord < 0f || along - halfChord > distance) continue;
                nearest = enemy;
                distance = along - halfChord;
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
