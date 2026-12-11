using System;
using System.Linq;
using Trilha;
using UnityEngine;

public static class FaceShape
{
    public static string Main()
    {
        var root = new GameObject("Teste de pedalada");
        try
        {
            var rider = new Cyclist(root.transform, new Material(Resources.Load<Shader>("TrailColor")), RiderCharacter.Man);
            rider.ShowNightKit(true);
            rider.DrawBoulevard(0, 0, 0);
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var head = skin.bones.Single(b => b.name == "Head");
            var uv = skin.sharedMesh.uv;
            var vertices = skin.sharedMesh.vertices;
            var weights = skin.sharedMesh.boneWeights;
            var bind = skin.sharedMesh.bindposes;
            Vector3[] Sample()
            {
                var matrices = skin.bones.Select((bone,i) => bone.localToWorldMatrix * bind[i]).ToArray();
                var inverse = Quaternion.Inverse(head.rotation);
                var result = new Vector3[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var w = weights[i];
                    var v = vertices[i];
                    var p = matrices[w.boneIndex0].MultiplyPoint3x4(v)*w.weight0 +
                        matrices[w.boneIndex1].MultiplyPoint3x4(v)*w.weight1 +
                        matrices[w.boneIndex2].MultiplyPoint3x4(v)*w.weight2 +
                        matrices[w.boneIndex3].MultiplyPoint3x4(v)*w.weight3;
                    result[i] = inverse * (p - head.position);
                }
                return result;
            }
            var baseline = Sample();
            var indices = Enumerable.Range(0, uv.Length).Where(i => uv[i].x > .5f &&
                (head.rotation * baseline[i]).y > .08f).ToArray();
            if (indices.Length < 500) throw new Exception("Cobertura facial insuficiente");
            float worst = 0;
            for (int i = 0; i < 16; i++)
            {
                if (i == 8) rider.ShowCadenceKit();
                rider.DrawBoulevard(105, 12, .07f);
                var current = Sample();
                foreach (var j in indices) worst = Mathf.Max(worst, Vector3.Distance(current[j], baseline[j]));
            }
            if (worst > .001f) throw new Exception("Deslocamento facial: " + worst);
            return $"{indices.Length} vértices, 16 poses, desvio facial máximo {worst*1000:F4} mm";
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
