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
        private Vector2 end;
        private float progress;

        public void FitLane(Rect field, int lane, int row, float gap)
        {
            float spread = Mathf.Min(3.6f, field.width * 0.5f - 0.6f);
            float contact = 1f + stoppingDistance;
            start = new Vector2(field.center.x + lane * spread,
                field.yMax - 0.65f - (1 - row) * gap);
            end = (Vector2)target.position + new Vector2(lane * contact, contact);
            transform.position = Vector2.Lerp(start, end, progress);
        }

        public void ResetLane()
        {
            progress = 0f;
            transform.position = start;
        }

        public void Advance(float minimumY)
        {
            float travel = start.y - end.y;
            float limit = Mathf.Clamp01((start.y - minimumY) / travel);
            progress = Mathf.Min(limit, progress + speed * Time.deltaTime / travel);
            transform.position = Vector2.Lerp(start, end, progress);
            if (progress >= 1f)
                ContactStay?.Invoke(target);
        }
    }
}
