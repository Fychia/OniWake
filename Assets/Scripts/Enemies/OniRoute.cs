using UnityEngine;

namespace OniWake
{
    // One shared distance table per wave, rebuilt only when its layout changes.
    public sealed class OniRoute
    {
        public Vector3[] Points { get; }
        private readonly float[] distances;
        public float Length => distances[distances.Length - 1];

        public OniRoute(Vector2[] normalized, Rect field, float stopY)
        {
            // Reserve room for the sprite and keep the last segment at the defense line.
            float inset = Mathf.Min(0.6f, field.width * 0.5f);
            float top = field.yMax - 0.65f;
            if (normalized == null || normalized.Length == 0)
                normalized = new[] { new Vector2(0.5f, 1f) };

            int count = normalized.Length;
            Points = new Vector3[count + 1];
            for (int i = 0; i < count; i++)
            {
                Vector2 p = normalized[i];
                Points[i] = new Vector3(Mathf.Lerp(field.xMin + inset, field.xMax - inset, p.x),
                    Mathf.Lerp(stopY, top, p.y), 0f);
            }
            Points[count] = new Vector3(Points[count - 1].x, stopY, 0f);

            distances = new float[Points.Length];
            for (int i = 1; i < Points.Length; i++)
                distances[i] = distances[i - 1] + Vector3.Distance(Points[i - 1], Points[i]);
        }

        private int SegmentEnd(float distance)
        {
            int i = 1;
            while (i < Points.Length - 1 && distances[i] < distance) i++;
            return i;
        }

        public Vector3 Position(float distance)
        {
            int i = SegmentEnd(distance);
            float t = Mathf.InverseLerp(distances[i - 1], distances[i], distance);
            return Vector3.Lerp(Points[i - 1], Points[i], t);
        }

        // Keep the same waypoint and fraction of the segment on rotation.
        public float Remap(OniRoute old, float distance)
        {
            if (distance >= old.Length) return Length;
            if (old.Points.Length != Points.Length)
                return Length * Mathf.InverseLerp(0f, old.Length, distance);

            int i = old.SegmentEnd(distance);
            float t = Mathf.InverseLerp(old.distances[i - 1], old.distances[i], distance);
            return Mathf.Lerp(distances[i - 1], distances[i], t);
        }
    }
}
