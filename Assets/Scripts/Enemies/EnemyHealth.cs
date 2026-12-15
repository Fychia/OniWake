using UnityEngine;

namespace OniWake
{
    public sealed class EnemyHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 30;
        [SerializeField, Min(0)] private int currentHealth = 30;
        [SerializeField, Min(0)] private int xpReward = 10;
        public event System.Action<int> Defeated;
        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;

        private float baseRadius = .5f;
        public float HitRadius => baseRadius * transform.localScale.x;

        public void InitializeBoss(int health, float hitRadius)
        {
            baseRadius = hitRadius;
            maxHealth = currentHealth = health;
            xpReward = 0;
        }

        private SpriteRenderer visual;
        private Color originalColor;

        private void OnValidate()
        {
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        }

        private void Start()
        {
            visual = GetComponent<CharacterFrames>().Visual;
            originalColor = visual.color;
            if (currentHealth == 0)
                gameObject.SetActive(false);
        }

        public void Respawn(Vector3 position)
        {
            CancelInvoke(nameof(RestoreColor));
            RestoreColor();
            transform.position = position;
            currentHealth = maxHealth;
            gameObject.SetActive(true);
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0 || currentHealth == 0)
                return;

            currentHealth = Mathf.Max(0, currentHealth - damage);
            if (currentHealth == 0)
            {
                gameObject.SetActive(false);
                Defeated?.Invoke(xpReward);
                return;
            }

            visual.color = new Color(1f, 1f, 1f, 0.4f);
            CancelInvoke(nameof(RestoreColor));
            Invoke(nameof(RestoreColor), 0.1f);
        }

        private void RestoreColor()
        {
            visual.color = originalColor;
        }
    }
}
