using System;
using UnityEngine;

namespace Trilha
{
    [Serializable]
    public sealed class RiderMotion
    {
        [Serializable]
        public struct Key
        {
            public float t;
            public Quaternion v;
        }

        [Serializable]
        public sealed class Clip
        {
            public Key[] Spine, Head, HipsCtrl;
            public float Duration => Spine[Spine.Length - 1].t;

            static int Segment(Key[] keys, float t)
            {
                int end = 1;
                while (end < keys.Length - 1 && keys[end].t < t)
                    end++;
                return end;
            }

            public Quaternion Rotation(Key[] keys, float t)
            {
                int i = Segment(keys, t);
                float u = Mathf.InverseLerp(keys[i - 1].t, keys[i].t, t);
                Quaternion q = Quaternion.Inverse(keys[0].v) * Quaternion.Slerp(keys[i - 1].v, keys[i].v, u);
                return new Quaternion(-q.x, -q.y, q.z, q.w);
            }

            public float Rise(float t)
            {
                int i = Segment(HipsCtrl, t);
                var a = HipsCtrl[i - 1];
                var b = HipsCtrl[i];
                return Mathf.Lerp(a.v.y, b.v.y, Mathf.InverseLerp(a.t, b.t, t)) - HipsCtrl[0].v.y;
            }
        }

        public Clip idle, crouch;
    }
}
