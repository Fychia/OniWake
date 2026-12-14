using UnityEngine;

namespace OniWake
{
    public sealed class EnemyChase : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField, Min(0f)] private float speed = 2f;
        [SerializeField, Min(0f)] private float stoppingDistance = 0.1f;
        public event System.Action<Transform> ContactStay;

        private Vector2 start;
        private float travel;
        private float progress;

        public void FitLane(float x, float entryY, float defenseY)
        {
            start = new Vector2(x, entryY);
            travel = Mathf.Max(0.01f, entryY - defenseY - 0.5f - stoppingDistance);
            transform.position = start + Vector2.down * (progress * travel);
        }

        public void ResetLane()
        {
            progress = 0f;
            transform.position = start;
        }

        public void Advance(float minimumY)
        {
            float limit = Mathf.Clamp01((start.y - minimumY) / travel);
            progress = Mathf.Min(limit, progress + speed * Time.deltaTime / travel);
            transform.position = start + Vector2.down * (progress * travel);
            if (progress >= 1f)
                ContactStay?.Invoke(target);
        }
    }
}
