using UnityEngine;

namespace Trilha
{
    // A closed spline, sampled by distance. The road, bicycle physics and map
    // all use the same metres, including when a rider straddles the finish.
    public sealed class CoastCircuit
    {
        public const float Edge = 5, Limit = 5.88f;
        static readonly Vector3[] knots =
        {
            new(0, 4, 0), new(0, 4, 35), new(14, 5, 66), new(46, 8, 81),
            new(83, 10, 76), new(115, 9, 90), new(151, 6, 78), new(174, 5, 47),
            new(159, 5, 12), new(131, 5, 0), new(119, 5, -30), new(136, 6, -61),
            new(118, 9, -91), new(78, 11, -99), new(54, 8, -74), new(17, 5, -62),
            new(0, 4, -35)
        };

        readonly Vector3[] path, right;
        readonly float[] bend;
        public readonly int Length;
        public readonly Vector2 Min, Max;

        public CoastCircuit()
        {
            const int samples = 80;
            var raw = new Vector3[knots.Length * samples + 1];
            var distance = new float[raw.Length];
            Vector3 Knot(int i) => knots[(i + knots.Length) % knots.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                int k = i / samples;
                float t = i % samples / (float)samples;
                var a = Knot(k - 1);
                var b = Knot(k);
                var c = Knot(k + 1);
                var d = Knot(k + 2);
                raw[i] = b + .5f * t * (c - a + t * (2*a - 5*b + 4*c - d + t * (3*b - a - 3*c + d)));
                if (i > 0) distance[i] = distance[i - 1] + Vector3.Distance(raw[i], raw[i - 1]);
            }

            float total = distance[distance.Length - 1];
            Length = Mathf.RoundToInt(total);
            int n = Length * 2;
            path = new Vector3[n];
            right = new Vector3[n];
            bend = new float[n];
            var points = new Vector3[n];
            int next = 1;
            for (int i = 0; i < n; i++)
            {
                float s = total * i / n;
                while (distance[next] < s) next++;
                points[i] = Vector3.Lerp(raw[next - 1], raw[next],
                    Mathf.InverseLerp(distance[next - 1], distance[next], s));
            }
            // Soften the curvature discontinuities between cubic segments.
            for (int i = 0; i < n; i++)
            {
                for (int j = -12; j <= 12; j++) path[i] += points[(i + j + n) % n] / 25;
                var xz = new Vector2(path[i].x, path[i].z);
                Min = Vector2.Min(Min, xz);
                Max = Vector2.Max(Max, xz);
            }
            for (int i = 0; i < n; i++)
                right[i] = Vector3.Cross(Vector3.up, path[(i + 2) % n] - path[(i - 2 + n) % n]).normalized;
            for (int i = 0; i < n; i++)
                bend[i] = Vector3.SignedAngle(right[(i - 3 + n) % n], right[(i + 3) % n], Vector3.up) * Mathf.Deg2Rad / 3;
        }

        int Index(float s, out int next, out float t)
        {
            float f = Mathf.Repeat(s, Length) * 2;
            int i = (int)f;
            t = f - i;
            if (i == path.Length) i = 0;
            next = (i + 1) % path.Length;
            return i;
        }

        public Vector3 Point(float s, float side = 0, float height = 0)
        {
            int i = Index(s, out int j, out float t);
            return Vector3.Lerp(path[i] + right[i] * side, path[j] + right[j] * side, t) + Vector3.up * height;
        }

        public Quaternion Heading(float s) => Quaternion.LookRotation(Point(s + .8f) - Point(s - .8f));

        public float Bend(float s)
        {
            int i = Index(s, out int j, out float t);
            return Mathf.Lerp(bend[i], bend[j], t);
        }

        public float Gap(float from, float to) => Mathf.Repeat(to - from + Length * .5f, Length) - Length * .5f;
    }
}
