using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;

public class BakeJaguar
{
    [Serializable]
    public class Fit
    {
        public float scale, idleFloor, runFloor;
        public string hips;
        public float[] pounceFloor, riseFloor, pushFloor, flightFloor, landFloor;
    }

    static string folder = "Assets/Trilha/Resources/Jaguar/";
    static AnimationClip Import(string path, bool loop)
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        imp.animationType = ModelImporterAnimationType.Legacy;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.animationWrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
    }

    public static string Main()
    {
        string sources = Path.GetFullPath("../art/generated/jaguar-v4");
        string temp = AssetDatabase.GenerateUniqueAssetPath("Assets/JaguarBake");
        Directory.CreateDirectory(temp);
        try
        {
            File.Copy(Path.Combine(sources, "Gallop.fbx"), folder + "Run.fbx", true);
            foreach (string clip in new[]
            {
                "Idle",
                "Pounce"
            }

            )
                File.Copy(Path.Combine(sources, clip + ".fbx"), temp + "/" + clip + ".fbx");
            foreach (string name in new[] { "Rise", "Push", "Flight", "Land" })
                File.Copy(Path.GetFullPath("../art/generated/jaguar-v5/" + name + ".fbx"), temp + "/" + name + ".fbx");
            AssetDatabase.Refresh();
            return Bake(temp);
        }
        finally
        {
            AssetDatabase.DeleteAsset(temp);
        }
    }

    static string Bake(string temp)
    {
        var run = Import(folder + "Run.fbx", true);
        AnimationClip Copy(string source, string name, bool loop)
        {
            var clip = UnityEngine.Object.Instantiate(Import(temp + "/" + source + ".fbx", loop));
            clip.name = name;
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            string path = folder + name + ".anim";
            var prior = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (prior)
            {
                EditorUtility.CopySerialized(clip, prior);
                UnityEngine.Object.DestroyImmediate(clip);
                return prior;
            }

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        var idle = Copy("Idle", "Watch", true);
        var leap = Copy("Pounce", "Leap", false);
        var cat = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Run.fbx"));
        var sm = cat.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh();
        try
        {
            var hips = sm.bones.First(b => b.name.ToLower().EndsWith("hips"));
            var fit = new Fit();
            fit.hips = AnimationUtility.CalculateTransformPath(hips, cat.transform);
            var boundPaths = AnimationUtility.GetCurveBindings(leap);
            int missing = boundPaths.Count(p => p.path != "" && !cat.transform.Find(p.path));
            if (missing > 0)
                throw new Exception("Unbound curves: " + string.Join(", ", boundPaths.Where(p => p.path != "" && !cat.transform.Find(p.path)).Select(p => p.path).Distinct().Take(5)));
            var points = new List<Vector3>();
            float[] Foot(AnimationClip clip)
            {
                var floors = new float[33];
                for (int i = 0; i < floors.Length; i++)
                {
                    clip.SampleAnimation(cat, clip.length * i / 32f * .999f);
                    sm.BakeMesh(mesh);
                    mesh.GetVertices(points);
                    floors[i] = points.Min(v => sm.transform.TransformPoint(v).y);
                }

                return floors;
            }

            fit.idleFloor = Foot(idle).Average();
            idle.SampleAnimation(cat, 0);
            fit.scale = 1.08f / (hips.position.y - fit.idleFloor);
            fit.runFloor = Foot(run).OrderBy(v => v).Skip(3).First();
            fit.pounceFloor = Foot(leap);
            float[] BakeMotion(string name)
            {
                var clip = Copy(name, name, false);
                foreach (var curve in AnimationUtility.GetCurveBindings(clip))
                    if (curve.path != "" && !cat.transform.Find(curve.path))
                        throw new Exception("Unbound " + name + " bone: " + curve.path);
                return Foot(clip);
            }
            fit.riseFloor = BakeMotion("Rise");
            fit.pushFloor = BakeMotion("Push");
            fit.flightFloor = BakeMotion("Flight");
            fit.landFloor = BakeMotion("Land");
            File.WriteAllText(folder + "Fit.json", JsonUtility.ToJson(fit, true));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"Run={run.name} default={cat.GetComponent<Animation>().clip?.name}, Idle={idle.length}, Pounce={leap.length}, hips={fit.hips}, scale={fit.scale}, floors={fit.idleFloor}/{fit.runFloor}, vertices={sm.sharedMesh.vertexCount}, faces={sm.sharedMesh.triangles.Length / 3}";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            UnityEngine.Object.DestroyImmediate(cat);
        }
    }
}
