using UnityEngine;

namespace OniWake
{
    public sealed class EnemyChase : MonoBehaviour
    {
        [SerializeField] private Transform target = null;
        [SerializeField, Min(0f)] private float speed = 2f;
        [SerializeField, Min(0f)] private float stoppingDistance = 1f;

        private Sprite marker;

        private void Awake()
        {
            marker = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                Vector2.one * 0.5f, 1f, 0, SpriteMeshType.FullRect);
            var visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sprite = marker;
            visual.color = new Color32(235, 55, 65, 255);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 offset = target.position - transform.position;
            float distance = offset.magnitude;
            if (distance <= stoppingDistance)
                return;

            float step = Mathf.Min(speed * Time.deltaTime, distance - stoppingDistance);
            transform.position += offset * (step / distance);
        }

        private void OnDestroy()
        {
            Destroy(marker);
        }
    }
}
