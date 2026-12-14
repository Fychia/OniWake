using UnityEngine;

namespace OniWake
{
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(0.01f)] private float invulnerabilitySeconds = 1f;
        [SerializeField] private int currentHealth;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        private float vulnerableAt;
        private float hitTime;
        private SpriteRenderer visual;
        private Color originalColor;
        private bool showingHit;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        private void Start()
        {
            // PlayerMovement creates the renderer in Awake.
            visual = GetComponent<SpriteRenderer>();
            originalColor = visual.color;
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0 || currentHealth <= 0 || Time.time < vulnerableAt)
                return;

            currentHealth = Mathf.Max(0, currentHealth - damage);
            hitTime = Time.time;
            vulnerableAt = hitTime + invulnerabilitySeconds;
            visual.color = Color.white;
            showingHit = true;

            if (currentHealth == 0)
                Debug.Log("Vida do jogador zerada.", this);
        }

        private void Update()
        {
            if (!showingHit)
                return;

            if (Time.time >= vulnerableAt)
            {
                visual.color = originalColor;
                showingHit = false;
                return;
            }

            float elapsed = Time.time - hitTime;
            if (elapsed < 0.1f)
                return;

            Color tint = originalColor;
            tint.a *= 0.7f + 0.3f * Mathf.Cos((elapsed - 0.1f) * 8f * Mathf.PI);
            visual.color = tint;
        }
    }
}
