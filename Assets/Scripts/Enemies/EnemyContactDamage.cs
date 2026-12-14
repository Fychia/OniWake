using UnityEngine;

namespace OniWake
{
    [RequireComponent(typeof(EnemyChase))]
    public sealed class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 10;
        private EnemyChase chase;

        private void Awake()
        {
            chase = GetComponent<EnemyChase>();
        }

        private void OnEnable()
        {
            chase.ContactStay += ApplyDamage;
        }

        private void OnDisable()
        {
            chase.ContactStay -= ApplyDamage;
        }

        private void ApplyDamage(Transform target)
        {
            if (target.TryGetComponent(out PlayerHealth health))
                health.TakeDamage(damage);
        }
    }
}
