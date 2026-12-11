using System;
using System.Linq;
using Trilha;
using UnityEngine;
using Object = UnityEngine.Object;

public static class ElencoChecks
{
    static void Require(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    public static string Main()
    {
        var root = new GameObject("Teste de encaixes do elenco");
        int combinations = 0;
        float gap = 0;
        try
        {
            var track = new CoastCircuit();
            foreach (var entry in RiderCatalog.All)
            {
                var race = new CoastRace(track, 0, entry.Character);
                Require(race.Player.Character == entry.Character &&
                    race.Field.Select(b => b.Character).Distinct().Count() == race.Field.Length, "Pelotão");
                var rider = new Cyclist(root.transform, entry.Character);
                var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
                var joints = skin.bones.ToDictionary(b => b.name);
                var frame = skin.transform.parent.parent;
                var uv = skin.sharedMesh.uv2;
                Require(skin.name == entry.Code && joints.Count == 18, "Armadura " + entry.Code);
                Require(uv.Length == skin.sharedMesh.vertexCount, "UV de uniformes");
                for (int part = 1; part <= 4; part++)
                    Require(uv.Count(p => Mathf.Abs(p.y * 4 - part) < .01f && p.x > 0) > 100, "Peça " + part);
                var original = skin.sharedMaterial;
                Require(original.GetTexture("_Uniforms").height == 8 && original.GetTexture("_KitRegions"), "Atlas");
                for (int i = 0; i < RiderCatalog.All.Length; i++)
                {
                    string bike = "B" + RiderCatalog.All[i].Number;
                    rider.SetBike(i + 1, 2);
                    RiderKit kit = default;
                    kit.Uniform(i + 1);
                    rider.SetOutfit(kit);
                    rider.ShowNightKit(true);
                    var model = frame.Find(bike);
                    var parts = model.GetComponentsInChildren<MeshRenderer>();
                    Require(parts.Length == 7 && parts.All(p => p.sharedMaterial.IsKeywordEnabled("RIDER_KIT") &&
                        p.sharedMaterial.GetTexture("_KitRegions")), "Pintura " + bike);
                    var wheel = model.Find("FrontWheel");
                    var wheelRest = wheel.localRotation;
                    Require(Vector3.Distance(wheel.localPosition, new Vector3(0,.395f,.7f)) < .001f &&
                        Vector3.Distance(model.Find("RearWheel").localPosition, new Vector3(0,.395f,-.7f)) < .001f, "Cubos " + bike);
                    for (int sample = 0; sample < 24; sample++)
                    {
                        rider.DrawBoulevard(60, 6, 1f / 24);
                        if (sample == 1) wheelRest = wheel.localRotation;
                        if (sample == 2) Require(Quaternion.Angle(wheel.localRotation, wheelRest) > 10, "Roda parada");
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            string side = sign == -1 ? "Left" : "Right";
                            var pedal = model.Find("Pedal" + side);
                            var crank = model.Find("Crank" + side);
                            var hand = frame.InverseTransformPoint(joints[side + "Hand"].position);
                            var foot = frame.InverseTransformPoint(joints[side + "Foot"].position);
                            var vector = pedal.localPosition - crank.localPosition;
                            var axle = new Vector3(0, vector.y, vector.z);
                            Require(Mathf.Abs(axle.magnitude - .147f) < .001f &&
                                Vector3.Dot(axle.normalized, crank.localRotation * Vector3.forward) > .999f, "Pedivela " + bike);
                            gap = Mathf.Max(gap, Vector3.Distance(hand, new Vector3(sign*.35f,1.15f,.53f)));
                            var rotation = Quaternion.Euler(5 + 9 * axle.z / .147f,0,0);
                            var ankle = pedal.localPosition + rotation * new Vector3(0,.087f,-.10f);
                            gap = Mathf.Max(gap, Vector3.Distance(ankle, foot));
                        }
                    }
                    Require(skin.sharedMaterial.GetVector("_KitStyles").x == i + 1, "Uniforme noturno");
                    rider.ShowNightKit(false);
                    Require(skin.sharedMaterial.GetVector("_KitStyles").x == i + 1 &&
                        parts.All(p => p.sharedMaterial.shader == original.shader), "Uniforme de trilha");
                    combinations++;
                }
                rider.Hide();
            }
            Require(gap < .001f, "Desvio de encaixe em metros: " + gap);
            return $"{combinations} combinações, 24 poses por combinação. Desvio máximo de mãos e pés {gap*1000:F4} mm.";
        }
        finally { Object.DestroyImmediate(root); }
    }
}
