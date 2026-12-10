using System;
using System.Linq;
using Trilha;
using UnityEngine;

// Check the skinned joints used by the player, after sampling each motion.
public static class JaguarChecks
{
    public static string Main()
    {
        var scene = new GameObject("Teste de movimento da onça");
        var material = new Material(Resources.Load<Shader>("TrailColor"));
        try
        {
            var jaguar = new Jaguar(scene.transform, material);
            var ride = new Ride(Course.RecordSeed, 0, 60);
            const float step = 1f / 60;
            while (ride.State == Stage.Ready) ride.Tick(step, 0, false, 0);
            var ambush = ride.Course.NextJaguar(ride.Distance);
            ride.Distance = ambush.Gate - 6;
            jaguar.Draw(ride,true,step);
            jaguar.Draw(ride,true,step);
            var cat = scene.transform.GetChild(0);
            var bones = cat.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            Transform Bone(string name) => bones.First(b => b.name == name);
            Vector3 Local(Transform bone) => cat.InverseTransformPoint(bone.position);
            var hip = Bone("hips");
            var tip = Bone("tail_10");
            var paw = Bone("frontFoot.L");
            float restedHeight = Local(hip).y;
            Vector3 initialTail = Local(tip);
            float sweep = 0;
            void Advance(float rpm)
            {
                ride.Tick(step,rpm,false,0);
                jaguar.Draw(ride,true,step);
            }
            for (int i=0; i<115; i++)
            {
                Advance(0);
                sweep = Mathf.Max(sweep,Vector3.Distance(Local(tip),initialTail));
            }
            if (restedHeight > .76f || sweep < .18f || !jaguar.Visible)
                throw new Exception($"Expected a recumbent moving tail, hip {restedHeight}, sweep {sweep}");

            ride.Distance=ambush.Gate-.01f;
            ride.Speed=6;
            float arc=0, rise=0;
            for (int i=0; i<150 && ride.ChaseTime<Ride.PounceDuration && ride.State==Stage.Riding; i++)
            {
                Advance(70);
                arc=Mathf.Max(arc,jaguar.LeapArc);
                rise=Mathf.Max(rise,Local(hip).y-restedHeight);
            }
            if (!ride.Chased || arc<.98f || rise<.24f)
                throw new Exception($"Expected rise and takeoff, rise {rise}, arc {arc}");

            var strideStart = Local(paw);
            float stride = 0;
            for (int i=0;i<55;i++)
            {
                Advance(70);
                stride=Mathf.Max(stride,Vector3.Distance(strideStart,Local(paw)));
            }
            if (stride < .45f) throw new Exception($"Frozen gallop, paw travel {stride}");
            ride.Hold(false,"test");
            var stopped=Local(paw);
            for (int i=0;i<25;i++) Advance(0);
            if (Vector3.Distance(stopped,Local(paw))>.001f) throw new Exception("Paused joints moved");
            return $"PASS: resting hip {restedHeight:F2} m, tail sweep {sweep:F2} m, rise {rise:F2} m, galloping forepaw travel {stride:F2} m.";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(scene);
            UnityEngine.Object.DestroyImmediate(material);
        }
    }
}
