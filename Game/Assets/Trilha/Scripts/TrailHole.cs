using UnityEngine;

namespace Trilha
{
    // The road cut and wheel contact sample the same lip at half-metre stations.
    public readonly struct TrailHole
    {
        public readonly float Start, Length, Radius, Depth;
        readonly float center, phase;
        public TrailHole(uint variation, int lane, float gate, bool slalom = false)
        {
            Start = gate + (variation & (slalom ? 3u : 7u)) * .5f;
            Length = 2.5f + ((variation >> 3) % (slalom ? 6u : 12u)) * .5f;
            Radius = .73f + ((variation >> 8) % 18) * .013f;
            Depth = .55f + Length * .13f;
            center = (lane - 1) * Course.Lane;
            phase = ((variation >> 14) % 61) * .1f;
        }

        void Station(float d, out float left, out float right)
        {
            float t = Mathf.Clamp01((d - Start) / Length);
            float taper = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * t)), .55f);
            float x = center + .14f * Mathf.Sin(t * 5 + phase);
            left = x - Radius * taper * (.87f + .13f * Mathf.Sin(t * 13 + phase));
            right = x + Radius * taper * (.9f + .1f * Mathf.Cos(t * 16 - phase));
        }

        public void Edges(float d, out float left, out float right)
        {
            float baseD = Mathf.Floor(d * 2) * .5f;
            Station(baseD, out float a, out float b);
            Station(baseD + .5f, out float c, out float e);
            float t = (d - baseD) * 2;
            left = Mathf.Lerp(a, c, t);
            right = Mathf.Lerp(b, e, t);
        }

        public bool Contains(float d, float side)
        {
            if (d <= Start || d >= Start + Length)
                return false;
            Edges(d, out float a, out float b);
            return side > a && side < b;
        }
    }
}
