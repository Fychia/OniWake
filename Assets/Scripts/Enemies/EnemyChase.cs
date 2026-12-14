using UnityEngine;

namespace OniWake
{
    public sealed class EnemyChase : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField, Min(0f)] private float speed = 2f;
        [Tooltip("Folga mínima entre as bordas dos quadrados, em unidades da cena.")]
        [SerializeField, Min(0f)] private float stoppingDistance = 0.1f;

        public event System.Action<Transform> ContactStay;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector2 offset = transform.position - target.position;
            Vector2 direction = offset == Vector2.zero ? Vector2.right : offset.normalized;

            // Gameplay bounds stay independent of the sprite silhouettes.
            Vector3 a = transform.lossyScale;
            Vector3 b = target.lossyScale;
            float halfWidth = (Mathf.Abs(a.x) + Mathf.Abs(b.x)) * 0.5f;
            float halfHeight = (Mathf.Abs(a.y) + Mathf.Abs(b.y)) * 0.5f;
            // Stop when either axis separates the squares by the requested gap.
            float radius = 1f / Mathf.Max(Mathf.Abs(direction.x) / (halfWidth + stoppingDistance),
                                          Mathf.Abs(direction.y) / (halfHeight + stoppingDistance));
            float remaining = Mathf.Max(radius, offset.magnitude - speed * Time.deltaTime);
            transform.position = target.position + (Vector3)(direction * remaining);

            if (remaining <= radius)
                ContactStay?.Invoke(target);
        }
    }
}
