using UnityEngine;

namespace OniWake
{
    public sealed class EnemyChase : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField, Min(0f)] private float speed = 2f;
        [SerializeField, Min(0f)] private float stoppingDistance = 0.1f;
        public event System.Action<Transform> ContactStay;

        public float DefenseOffset => 0.5f + stoppingDistance;
        public float Distance { get; private set; }

        public void Place(OniRoute route, float distance)
        {
            Distance = distance;
            transform.position = route.Position(distance);
        }

        public void Advance(OniRoute route, float limit)
        {
            Place(route, Mathf.Min(limit, Distance + speed * Time.deltaTime));
            if (Distance >= route.Length)
                ContactStay?.Invoke(target);
        }
    }
}
