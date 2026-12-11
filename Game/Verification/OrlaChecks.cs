using System;
using System.Linq;
using Trilha;
using UnityEngine;

public static class OrlaChecks
{
    static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static float Traffic(Transform root)
    {
        var city = new NeonCity(root, true);
        var cars = root.GetComponentsInChildren<Transform>()
            .Where(t => t.name == "Luzes no asfalto").Select(t => t.parent).ToArray();
        Require(cars.Length == 10, "Número de veículos na orla");
        var shapes = cars.Select(c => c.GetComponentInChildren<MeshFilter>().sharedMesh).ToArray();
        Require(shapes.Distinct().Count() == 5, "Variedade de carrocerias");
        int repainted = 0;
        var paint = new MaterialPropertyBlock();
        foreach (var car in cars)
        {
            var body = car.GetComponentInChildren<MeshFilter>();
            body.GetComponent<MeshRenderer>().GetPropertyBlock(paint);
            if (paint.GetVector("_AlternatePaint").w > .5f) repainted++;
            // Each tire must have geometry near the road at its own side and axle.
            var points = body.sharedMesh.vertices.Select(v => car.InverseTransformPoint(body.transform.TransformPoint(v))).ToArray();
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
                Require(points.Count(v => v.y < .13f && side * v.x > .48f && axle * v.z > .67f) >= 4,
                    "Roda sem contato com o asfalto: " + car.name);
        }
        Require(repainted == 4, "Variações de pintura ausentes");
        var run = new NeonRun();
        var camera = new GameObject("Câmera de verificação").AddComponent<Camera>();
        camera.transform.SetParent(root, false);
        float closest = float.MaxValue;
        for (int second = 0; second < 3600; second++)
        {
            run.Move(second, second % 160);
            city.Draw(run, camera, 0);
            for (int i = 0; i < cars.Length; i++)
            for (int j = i + 1; j < cars.Length; j++)
            {
                Vector3 delta = cars[i].localPosition - cars[j].localPosition;
                if (Mathf.Abs(delta.x) > 1) continue;
                float dz = Mathf.Abs(delta.z);
                closest = Mathf.Min(closest, dz, 250 - dz);
            }
        }
        Require(closest > 6, "Carros sobrepostos na mesma faixa");
        return closest;
    }

    static void Seated(Transform root, RiderCharacter character)
    {
        var rider = new Cyclist(root, new Material(Resources.Load<Shader>("TrailColor")), character);
        rider.ShowNightKit(true);
        var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
        var kit = new RiderKit { jersey = 2, shorts = 5, shoes = 4, helmet = 3 };
        rider.SetOutfit(kit);
        foreach (bool trail in new[] {false, true})
        {
            if (trail) rider.Draw(new Ride(Course.RecordSeed, 0, 60, 0), true, 0);
            var material = skin.sharedMaterial;
            Require(material.shader.isSupported && material.GetTexture("_KitRegions"), "Máscara de uniforme ausente");
            Require(material.IsKeywordEnabled("RIDER_KIT") && material.GetVector("_ShoeColor").w == 1, "Uniforme inativo");
        }
        rider.ShowCadenceKit();
        Require(skin.sharedMaterial.IsKeywordEnabled("RIDER_KIT") && skin.sharedMaterial.shader.name=="Trilha/Acabamento noturno", "Uniforme de cadência");
        rider.SetOutfit(default);
        rider.ShowNightKit(true);
        Require(!skin.sharedMaterial.IsKeywordEnabled("RIDER_KIT"), "Falha ao restaurar a cor original");
        var hips = skin.bones.Single(t => t.name == "Hips");
        var ankle = skin.bones.Single(t => t.name == "LeftFoot");
        var frame = root.GetComponentsInChildren<Transform>().Single(t => t.name == "Quadro e guidão");
        rider.DrawBoulevard(100, 12, 1f / 120);
        var start = frame.InverseTransformPoint(hips.position);
        var orientation = Quaternion.Inverse(frame.rotation) * hips.rotation;
        var foot = new Bounds(frame.InverseTransformPoint(ankle.position), Vector3.zero);
        for (int i = 0; i < 300; i++)
        {
            rider.DrawBoulevard(100, 12, 1f / 120);
            foot.Encapsulate(frame.InverseTransformPoint(ankle.position));
            Require(Vector3.Distance(start, frame.InverseTransformPoint(hips.position)) < .005f, "Quadril saiu do selim");
            Require(Quaternion.Angle(orientation, Quaternion.Inverse(frame.rotation) * hips.rotation) < .5f, "Oscilação do quadril");
        }
        Require(foot.size.y > .20f, "Pé perdeu o curso da pedalada");
    }

    public static string Main()
    {
        var root = new GameObject("Verificação da orla");
        try
        {
            float gap = Traffic(root.transform);
            foreach (var character in new[] { RiderCharacter.Man, RiderCharacter.Woman })
            {
                var subject = new GameObject(character.ToString());
                subject.transform.SetParent(root.transform);
                Seated(subject.transform, character);
            }
            return $"Cinco carrocerias. Menor distância entre centros na mesma faixa em uma hora: {gap:F1} m. Quadril e pedalada dos dois ciclistas passaram.";
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
