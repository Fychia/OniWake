using UnityEngine;

namespace OniWake
{
    // One shared distance table per wave, rebuilt only when its layout changes.
    public sealed class OniRoute
    {
        public Vector3[] Points { get; }
        public Vector3[] Waypoints { get; }
        private readonly float[] distances;
        public float DistanceAt(int index) => distances[index];
        public float Length => distances[distances.Length - 1];

        public OniRoute(Vector2[] normalized, Rect field, float stopY, float rounding = 0f)
        {
            // Reserve room for the sprite and keep the last segment at the defense line.
            float inset = Mathf.Min(0.6f, field.width * 0.5f);
            float top = field.yMax - 0.65f;
            if (normalized == null || normalized.Length == 0)
                normalized = new[] { new Vector2(0.5f, 1f) };

            int count = normalized.Length;
            Waypoints = new Vector3[count + 1];
            for (int i = 0; i < count; i++)
            {
                Vector2 p = normalized[i];
                Waypoints[i] = new Vector3(Mathf.Lerp(field.xMin + inset, field.xMax - inset, p.x),
                    Mathf.Lerp(stopY, top, p.y), 0f);
            }
            Waypoints[count] = new Vector3(Waypoints[count - 1].x, stopY, 0f);
            Points = rounding > 0f ? RoundTurns(Waypoints, rounding) : Waypoints;

            distances = new float[Points.Length];
            for (int i = 1; i < Points.Length; i++)
                distances[i] = distances[i - 1] + Vector3.Distance(Points[i - 1], Points[i]);
        }

        // Cubic quarter turns keep the chain moving through bends without the
        // stop-and-snap of a rigid link pivoting around a right angle.
        private static Vector3[] RoundTurns(Vector3[] path, float radius)
        {
            var samples = new System.Collections.Generic.List<Vector3> { path[0] };
            for (int i = 1; i < path.Length - 1; i++)
            {
                Vector3 corner = path[i];
                Vector3 incoming = path[i - 1] - corner;
                Vector3 outgoing = path[i + 1] - corner;
                float trim = Mathf.Min(radius, .49f * Mathf.Min(incoming.magnitude, outgoing.magnitude));
                Vector3 a = incoming.normalized * trim;
                Vector3 b = outgoing.normalized * trim;
                for (int j = 0; j <= 8; j++)
                {
                    float t = j / 8f;
                    float u = 1f - t;
                    samples.Add(corner + a * (u * u * (u + 1.343f * t))
                        + b * (t * t * (t + 1.343f * u)));
                }
            }
            samples.Add(path[path.Length - 1]);
            return samples.ToArray();
        }

        private int SegmentEnd(float distance)
        {
            int low = 1, high = Points.Length - 1;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (distances[mid] < distance) low = mid + 1;
                else high = mid;
            }
            return low;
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
