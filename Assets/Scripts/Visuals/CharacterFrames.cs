using UnityEngine;

namespace OniWake
{
    // Sample final positions after movement, chase, wave resets and match results.
    [DefaultExecutionOrder(150)]
    public sealed class CharacterFrames : MonoBehaviour
    {
        [System.Serializable]
        private class SamuraiSkin
        {
            public string name;
            public Sprite rest, step, otherStep, blink, windup, release;
        }

        [SerializeField, Min(0)] private int equippedSkin;
        [SerializeField] private SamuraiSkin[] skins;
        private SamuraiSkin current;
        private PlayerAttack attack;
        private float releasedUntil;
        private bool throwLeft;
        [SerializeField] private Sprite step = null;
        [SerializeField] private Sprite otherStep = null;
        [SerializeField] private Sprite blink = null;
        [SerializeField] private Sprite hurt = null;

        [SerializeField, Min(0.05f)] private float portraitScale = 1f;
        [SerializeField] private SpriteRenderer visual = null;
        // Older scenes kept their renderer on the gameplay root.
        public SpriteRenderer Visual => visual ? visual : GetComponent<SpriteRenderer>();
        private float appliedScale;
        private Sprite rest;
        private Behaviour motion;
        private EnemyHealth enemy;
        private int lastHealth;
        private Vector2 previous;
        private float stride;
        private float blinkAt;
        private float hurtUntil;

        private void Awake()
        {
            visual = Visual;
            rest = visual.sprite;
            enemy = GetComponent<EnemyHealth>();
            attack = GetComponent<PlayerAttack>();
            motion = enemy ? (Behaviour)GetComponent<EnemyChase>() : attack;
            ApplySkin();
        }

        private void ApplySkin()
        {
            if (!attack || skins == null || skins.Length == 0) return;
            var skin = skins[Mathf.Clamp(equippedSkin, 0, skins.Length - 1)];
            if (skin == current || !skin.rest) return;
            current = skin;
            rest = skin.rest;
            step = skin.step;
            otherStep = skin.otherStep;
            blink = skin.blink;
        }

        private void Release(Vector2 direction)
        {
            throwLeft = direction.x < 0f;
            releasedUntil = Time.time + .08f;
        }

        private void OnDisable()
        {
            if (attack) attack.Attacked -= Release;
        }

        private void OnEnable()
        {
            if (attack) attack.Attacked += Release;
            ApplyScale();
            previous = transform.position;
            if (enemy) lastHealth = enemy.CurrentHealth;
            stride = hurtUntil = 0f;
            blinkAt = Time.time + 0.85f;
            Pose(rest);
        }

        public void SetPortraitScale(float scale)
        {
            portraitScale = scale;
            ApplyScale();
        }

        private void ApplyScale()
        {
            appliedScale = portraitScale;
            if (visual.transform != transform)
                visual.transform.localScale = Vector3.one * portraitScale;
        }

        private void LateUpdate()
        {
            if (appliedScale != portraitScale) ApplyScale();
            Vector2 position = transform.position;
            float distance = Vector2.Distance(previous, position);
            previous = position;
            if (attack && Time.timeScale == 0f) return;
            ApplySkin();

            if (!motion.enabled)
            {
                Pose(rest);
                return;
            }

            if (enemy)
            {
                if (enemy.CurrentHealth < lastHealth)
                    hurtUntil = Time.time + 0.2f;
                lastHealth = enemy.CurrentHealth;
                if (Time.time < hurtUntil)
                {
                    Pose(hurt);
                    return;
                }
            }

            if (current != null)
            {
                if (Time.time < releasedUntil && current.release)
                {
                    Pose(current.release, throwLeft);
                    return;
                }
                if (attack.UntilShot <= .055 && current.windup)
                {
                    Pose(current.windup, attack.AimLeft);
                    return;
                }
            }

            if (distance < 0.00001f)
            {
                stride = 0f;
                if (Time.time > blinkAt + 0.14f)
                    blinkAt = Time.time + 2.25f;
                Pose(blink && Time.time >= blinkAt ? blink : rest);
                return;
            }

            blinkAt = Time.time + 0.85f;
            // Two planted poses per cycle, with the neutral sprite between steps.
            float cycleLength = enemy ? 1.1f : 2f;
            stride = Mathf.Repeat(stride + distance / cycleLength, 1f);
            if (stride < 0.32f)
                Pose(step);
            else if (stride >= 0.5f && stride < 0.82f)
                Pose(otherStep ? otherStep : step, !otherStep);
            else
                Pose(rest);
        }

        private void Pose(Sprite frame, bool mirror = false)
        {
            visual.sprite = frame;
            visual.flipX = mirror;
        }
    }
}
