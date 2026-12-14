using UnityEngine;

namespace OniWake
{
    // Sample final positions after movement, chase, wave resets and match results.
    [DefaultExecutionOrder(150)]
    public sealed class CharacterFrames : MonoBehaviour
    {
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
            motion = enemy ? (Behaviour)GetComponent<EnemyChase>() : GetComponent<PlayerAttack>();
        }

        private void OnEnable()
        {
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
            float distance = enemy ? Vector2.Distance(previous, position) : 0f;
            previous = position;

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
