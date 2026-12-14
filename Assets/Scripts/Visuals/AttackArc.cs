using UnityEngine;

namespace OniWake
{
    [RequireComponent(typeof(PlayerAttack), typeof(CharacterFrames))]
    public sealed class AttackArc : MonoBehaviour
    {
        private const float Duration = 0.18f;
        private const int Points = 28;
        private PlayerAttack attack;
        private LineRenderer arc;
        private float started;
        private float direction;

        private void Awake()
        {
            attack = GetComponent<PlayerAttack>();
            var body = GetComponent<CharacterFrames>().Visual;
            var effect = new GameObject("Attack arc");
            effect.transform.SetParent(transform, false);
            arc = effect.AddComponent<LineRenderer>();
            arc.enabled = false;
            arc.useWorldSpace = false;
            arc.sharedMaterial = body.sharedMaterial;
            arc.sortingLayerID = body.sortingLayerID;
            arc.sortingOrder = body.sortingOrder + 1;
            arc.positionCount = Points;
            arc.widthCurve = new AnimationCurve(new Keyframe(0f, 0f),
                new Keyframe(0.68f, 1f), new Keyframe(1f, 0f));
        }

        private void OnEnable() => attack.Attacked += Play;

        private void OnDisable()
        {
            attack.Attacked -= Play;
            arc.enabled = false;
        }

        private void Play(Vector2 offset)
        {
            started = Time.time;
            direction = Mathf.Atan2(offset.y, offset.x);
            arc.enabled = true;
            Draw(0f);
        }

        private void Update()
        {
            if (!arc.enabled) return;
            float t = (Time.time - started) / Duration;
            if (t >= 1f)
                arc.enabled = false;
            else
                Draw(t);
        }

        private void Draw(float t)
        {
            float fade = 1f - t * t;
            arc.startColor = new Color(1f, 0.51f, 0.05f, 0.65f * fade);
            arc.endColor = new Color(1f, 0.98f, 0.76f, fade);
            arc.widthMultiplier = 0.13f * fade;
            float sweep = Mathf.SmoothStep(-0.9f, 1.15f, t);
            for (int i = 0; i < Points; i++)
            {
                float u = i / (Points - 1f);
                float angle = direction + sweep + (u - 0.5f) * 2.45f;
                float radius = 0.62f + 0.25f * t + 0.09f * u;
                arc.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }
        }
    }
}
