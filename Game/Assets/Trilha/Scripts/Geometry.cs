using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Trilha
{
    // Shared vertex-colour mesh writer for the scenery and articulated rider.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Geometry
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        public byte Surface;
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> faces = new List<int>();
        struct Part
        {
            public Vector3[] vertices;
            public int[] indices;
            public Vector3[] transformed;
            public Color32[] paint;
        }

        static Dictionary<string, Part> parts;
        public static Color32 Paint(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            color.a = Surface;
            uv.Add(Vector2.zero);
            uv.Add(Vector2.zero);
            uv.Add(Vector2.zero);
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            int k = points.Count;
            points.Add(a);
            points.Add(b);
            points.Add(c);
            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);
            colors.Add(color);
            colors.Add(color);
            colors.Add(color);
            faces.Add(k);
            faces.Add(k + 1);
            faces.Add(k + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
        {
            Tri(a, b, c, Paint(color));
            Tri(a, c, d, Paint(color));
        }

        public void Billboard(Vector3 center, Vector3 right, Vector3 up, Rect texture)
        {
            int start = points.Count;
            Quad(center-right-up,center-right+up,center+right+up,center+right-up,0xFFFFFF);
            uv[start] = texture.min;
            uv[start+1] = new Vector2(texture.xMin, texture.yMax);
            uv[start+2] = texture.max;
            uv[start+3] = texture.min;
            uv[start+4] = texture.max;
            uv[start+5] = new Vector2(texture.xMax, texture.yMin);
        }

        public void SignFace(Vector3 center, Vector3 right, Vector3 up, int tile, bool digit = false)
        {
            int start = points.Count;
            Surface = 7;
            Quad(center-right-up, center-right+up, center+right+up, center+right-up, 0xFFFFFF);
            Surface = 0;
            // One texel of inset avoids sampling the edge of the adjoining tile.
            var mid = new Vector2((tile % 8 + .5f) / 8, 1 - (tile / 8 + .5f) / 4);
            var half = digit ? new Vector2(.30f/8, .38f/4) : new Vector2(.496f/8,.496f/4);
            uv[start] = mid-half;
            uv[start+1] = mid+new Vector2(-half.x,half.y);
            uv[start+2] = mid+half;
            uv[start+3] = uv[start];
            uv[start+4] = uv[start+2];
            uv[start+5] = mid+new Vector2(half.x,-half.y);
        }

        public void Road(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float aX, float bX, float cX, float dX, float near, float far)
        {
            int start = uv.Count;
            Surface = 1;
            Quad(a, b, c, d, 0xE79B64);
            uv[start] = new Vector2(aX, near);
            uv[start + 1] = new Vector2(bX, far);
            uv[start + 2] = new Vector2(cX, far);
            uv[start + 3] = uv[start];
            uv[start + 4] = uv[start + 2];
            uv[start + 5] = new Vector2(dX, near);
            Surface = 0;
        }

        public void Beam(Vector3 a, Vector3 b, float radiusA, float radiusB, int color, int sides = 8)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .8f ? Vector3.up : Vector3.forward).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            for (int i = 0; i < sides; i++)
            {
                float t = i * 2 * Mathf.PI / sides, next = (i + 1) * 2 * Mathf.PI / sides;
                Vector3 p = u * Mathf.Cos(t) + v * Mathf.Sin(t), q = u * Mathf.Cos(next) + v * Mathf.Sin(next);
                Quad(a + p * radiusA, a + q * radiusA, b + q * radiusB, b + p * radiusB, color);
                Tri(b, b + p * radiusB, b + q * radiusB, Paint(color));
                Tri(a, a + q * radiusA, a + p * radiusA, Paint(color));
            }
        }

        public void Oval(Vector3 center, Vector3 size, int color, int slices = 12, int rings = 6)
        {
            Vector3 V(int x, int y)
            {
                float t = x * 2 * Mathf.PI / slices, p = (y / (float)rings - .5f) * Mathf.PI;
                return center + Vector3.Scale(size, new Vector3(Mathf.Cos(t) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Sin(t) * Mathf.Cos(p)));
            }

            for (int y = 0; y < rings; y++)
                for (int x = 0; x < slices; x++)
                    Quad(V(x, y), V(x, y + 1), V(x + 1, y + 1), V(x + 1, y), color);
        }

        static void LoadKit(string resource)
        {
            parts ??= new Dictionary<string, Part>();
            using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(resource).bytes));
            int count = r.ReadInt32();
            while (count-- > 0)
            {
                string name = r.ReadString();
                int nv = r.ReadInt32(), nf = r.ReadInt32();
                var p = new Part
                {
                    vertices = new Vector3[nv],
                    indices = new int[nf * 3],
                    transformed = new Vector3[nv],
                    paint = new Color32[nf]
                };
                for (int i = 0; i < nv; i++)
                    p.vertices[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int i = 0; i < nf; i++)
                {
                    for (int k = 0; k < 3; k++)
                        p.indices[i * 3 + k] = r.ReadUInt16();
                    p.paint[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
                }

                parts.Add(name, p);
            }
        }

        public static void LoadCityKit()
        {
            if (parts == null) LoadKit("ForestKit");
            if (!parts.ContainsKey("road_straight")) LoadKit("Neon/CityKit");
        }

        public void Stamp(string name, Vector3 position, Vector3 scale, Quaternion rot, int tint = 0)
        {
            if (parts == null) LoadKit("ForestKit");
            var p = parts[name];
            var m = Matrix4x4.TRS(position, rot, scale);
            for (int i = 0; i < p.vertices.Length; i++)
                p.transformed[i] = m.MultiplyPoint3x4(p.vertices[i]);
            Color32 pigment = Paint(tint);
            for (int i = 0; i < p.paint.Length; i++)
            {
                Color32 ink = p.paint[i];
                if (tint != 0)
                {
                    float tone = .85f + (ink.r + ink.g + ink.b) / 2150f;
                    ink = new Color32((byte)Mathf.Min(255, pigment.r * tone), (byte)Mathf.Min(255, pigment.g * tone), (byte)Mathf.Min(255, pigment.b * tone), 255);
                }

                Tri(p.transformed[p.indices[i * 3]], p.transformed[p.indices[i * 3 + 1]], p.transformed[p.indices[i * 3 + 2]], ink);
            }
        }

        public void Apply(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0, true);
            uv.Clear();
            points.Clear();
            normals.Clear();
            colors.Clear();
            faces.Clear();
        }

        public static Mesh Attach(Transform parent, string name, Material mat, out Transform child)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var mesh = new Mesh
            {
                name = name
            };
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            return mesh;
        }
    }
}
