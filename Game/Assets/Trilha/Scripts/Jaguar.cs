using System;
using UnityEngine;

namespace Trilha
{
    public sealed class Jaguar
    {
        [Serializable]
        sealed class Measurements
        {
            public float scale, idleFloor, runFloor;
            public string hips;
            public float[] riseFloor, pushFloor, flightFloor, landFloor;
        }

        readonly Transform root, mount, hips, contact;
        readonly Material contactMaterial;
        readonly GameObject body;
        readonly AnimationClip rise, push, flight, land, gallop;
        readonly Transform[] bones, tail;
        readonly Vector3[] previousPose;
        readonly Quaternion[] previousAngles;
        readonly Measurements fit;
        Course route;
        Section encounter;
        bool engaged;
        float stride, retreat, catStation;
        public float InView { get; private set; }
        public float Watching { get; private set; }
        public float Alarm { get; private set; }
        public float LeapArc { get; private set; }
        public Vector3 FocusPoint => root.position + root.up * .70f + root.forward * .42f;
        public int Bank => encounter.AmbushBank;
        public bool Visible => root.gameObject.activeSelf;

        public Jaguar(Transform parent, Material scenery)
        {
            root = new GameObject("Onça-pintada").transform;
            root.SetParent(parent, false);
            mount = new GameObject("Apoio das patas").transform;
            mount.SetParent(root, false);
            var runner = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Jaguar/Run"), mount);
            fit = JsonUtility.FromJson<Measurements>(Resources.Load<TextAsset>("Jaguar/Fit").text);
            mount.localScale = Vector3.one * fit.scale;
            hips = runner.transform.Find(fit.hips);
            body = runner;
            var legacy = runner.GetComponent<Animation>();
            gallop = legacy.clip;
            legacy.Stop();
            legacy.enabled = false;
            rise = Resources.Load<AnimationClip>("Jaguar/Rise");
            push = Resources.Load<AnimationClip>("Jaguar/Push");
            flight = Resources.Load<AnimationClip>("Jaguar/Flight");
            land = Resources.Load<AnimationClip>("Jaguar/Land");
            bones = runner.GetComponentsInChildren<Transform>();
            previousPose = new Vector3[bones.Length];
            previousAngles = new Quaternion[bones.Length];
            tail = Array.FindAll(bones, bone => bone.name.StartsWith("tail", StringComparison.OrdinalIgnoreCase));
            var coat = new Material(scenery);
            coat.EnableKeyword("JAGUAR_COAT");
            coat.SetTexture("_Coat", Resources.Load<Texture2D>("Jaguar/Coat"));
            foreach (var mesh in runner.GetComponentsInChildren<SkinnedMeshRenderer>())
                mesh.sharedMaterial = coat;
            contact = new GameObject("Sombra de contato").transform;
            contact.SetParent(root, false);
            var plane = new Mesh
            {
                name = "Contato no solo"
            };
            plane.vertices = new[]
            {
                new Vector3(-.82f, 0, -.85f),
                new Vector3(-.82f, 0, 2.12f),
                new Vector3(.82f, 0, 2.12f),
                new Vector3(.82f, 0, -.85f)
            };
            plane.uv = new[]
            {
                Vector2.zero,
                Vector2.up,
                Vector2.one,
                Vector2.right
            };
            plane.triangles = new[]
            {
                0,
                1,
                2,
                0,
                2,
                3
            };
            contact.gameObject.AddComponent<MeshFilter>().sharedMesh = plane;
            var shadow = contact.gameObject.AddComponent<MeshRenderer>();
            shadow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            contactMaterial = new Material(Resources.Load<Shader>("JaguarContact"));
            shadow.sharedMaterial = contactMaterial;
            root.gameObject.SetActive(false);
        }

        static float FloorAt(float[] samples, float t)
        {
            float f = Mathf.Clamp01(t) * (samples.Length - 1);
            int i = Mathf.FloorToInt(f);
            return Mathf.Lerp(samples[i], samples[Mathf.Min(i + 1, samples.Length - 1)], f - i);
        }

        void Pose(float clock, float t)
        {
            // The quadruped FBXs carry absolute joint transforms. Sample the skeleton
            // explicitly so the legacy player's automatic default clip cannot replace a pose.
            AnimationClip from = rise, to = null;
            // The source includes lying down before getting up. Hold the recumbent
            // section while the rider approaches, then play the actual rise.
            float phase = Mathf.Lerp(.22f,.55f,Mathf.InverseLerp(.015f,.28f,t)), next = 0, blend = 0;
            float floor = FloorAt(fit.riseFloor, phase), nextFloor = floor;
            if (t >= .31f && t < .50f)
            {
                from = push;
                phase = Mathf.InverseLerp(.31f,.50f,t);
                floor = FloorAt(fit.pushFloor,phase);
            }
            else if (t >= .50f && t < .76f)
            {
                from = flight;
                phase = Mathf.InverseLerp(.50f,.76f,t);
                floor = FloorAt(fit.flightFloor,phase);
            }
            else if (t >= .76f && t < .98f)
            {
                from = land;
                phase = Mathf.InverseLerp(.76f,.98f,t);
                floor = FloorAt(fit.landFloor,phase);
            }
            else if (t >= .98f)
            {
                from = gallop; phase = stride; floor = fit.runFloor;
            }

            if (from == rise && t > .25f) { to = push; blend = Mathf.InverseLerp(.25f,.31f,t); nextFloor = fit.pushFloor[0]; }
            if (from == push && t > .46f) { to = flight; blend = Mathf.InverseLerp(.46f,.50f,t); nextFloor = fit.flightFloor[0]; }
            if (from == flight && t > .71f) { to = land; blend = Mathf.InverseLerp(.71f,.76f,t); nextFloor = fit.landFloor[0]; }
            if (from == land && t > .87f) { to = gallop; next = stride; blend = Mathf.InverseLerp(.87f,.98f,t); nextFloor = fit.runFloor; }
            from.SampleAnimation(body, Mathf.Min(.9999f,phase)*from.length);
            if (to != null)
            {
                for (int i=0; i<bones.Length; i++) { previousPose[i]=bones[i].localPosition; previousAngles[i]=bones[i].localRotation; }
                to.SampleAnimation(body, next*to.length);
                blend = Mathf.SmoothStep(0,1,blend);
                for (int i=0; i<bones.Length; i++)
                {
                    bones[i].localPosition = Vector3.Lerp(previousPose[i],bones[i].localPosition,blend);
                    bones[i].localRotation = Quaternion.Slerp(previousAngles[i],bones[i].localRotation,blend);
                }
                floor = Mathf.Lerp(floor,nextFloor,blend);
            }
            mount.localPosition = Vector3.zero;
            Vector3 pelvis = root.InverseTransformPoint(hips.position);
            mount.localPosition = new Vector3(-pelvis.x, -floor * fit.scale, -pelvis.z);
            float resting = 1 - Mathf.SmoothStep(0,1,t/.26f);
            if (resting > 0)
                for (int i=0; i<tail.Length; i++)
                {
                    float swing = Mathf.Sin(clock*2.4f - i*.38f) * (4+i*.9f) * resting;
                    tail[i].rotation = Quaternion.AngleAxis(swing,root.up)*tail[i].rotation;
                }
        }

        Vector3 attackOrigin;
        public void Catch(Ride ride,float age,bool first)
        {
            float d=ride.Distance;
            bool surprise=ride.Fall==FallCause.Ambush;
            var section=surprise ? ride.Course.Here(d) : ride.ChaseSection;
            var heading=ride.Course.Heading(d);
            var target=ride.Course.Point(d,ride.Side,ride.DeckHeight)-Vector3.forward*d;
            if(first)
                attackOrigin=(!surprise && Visible) ? root.position : target+heading*new Vector3(section.AmbushBank*4.05f,0,-1.4f);
            root.gameObject.SetActive(true);
            float duration=surprise ? .73f : .50f;
            float t=Mathf.Clamp01(age/duration);
            Vector3 path=target-attackOrigin;
            Vector3 end=target+Vector3.ClampMagnitude(path,1.12f);
            float arc=4*t*(1-t);
            root.SetPositionAndRotation(Vector3.Lerp(attackOrigin,end,Mathf.SmoothStep(0,1,t))+Vector3.up*(.055f+arc*.91f),
                Quaternion.LookRotation(Vector3.ProjectOnPlane(path,Vector3.up).normalized));
            contact.localPosition=root.InverseTransformVector(Vector3.down*(arc*.91f+.028f));
            contactMaterial.SetFloat("_Strength",1-.7f*arc);
            Pose(ride.ActiveTime+age,Mathf.Lerp(.35f,.86f,t));
            Alarm=Mathf.Clamp01(1-age/2.5f);
        }

        public void Draw(Ride ride, bool playing, float dt)
        {
            if (route != ride.Course || !playing)
            {
                route = ride.Course;
                InView = Watching = Alarm = LeapArc = retreat = stride = 0;
                engaged = false;
                root.gameObject.SetActive(false);
                return;
            }

            if (ride.State != Stage.Riding)
                return;
            float d = ride.Distance;
            if (ride.Chased)
            {
                if (!engaged)
                    catStation = ride.ChaseSection.Gate - .55f;
                encounter = ride.ChaseSection;
                engaged = true;
                retreat = 0;
            }
            else if (engaged)
            {
                retreat += dt;
                if (retreat > 1.65f)
                    engaged = false;
            }

            if (!engaged)
                encounter = route.NextJaguar(d);
            float gap = encounter.Gate - d;
            bool waitingInBrush = !engaged && gap > 0 && gap <= 44;
            float focus = waitingInBrush ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 35, gap)) : 0;
            Watching = Mathf.MoveTowards(Watching, focus, dt * 3);
            InView = Mathf.MoveTowards(InView, engaged && retreat < .8f ? 1 : 0, dt * (engaged ? 1.8f : 2));
            Alarm = Mathf.MoveTowards(Alarm, ride.Chased ? Mathf.Lerp(1,.52f,Mathf.InverseLerp(Ride.CatchDistance,Ride.MaxLead,ride.ChaseLead)) : 0, dt * 1.45f);
            LeapArc = 0;
            root.gameObject.SetActive(waitingInBrush || engaged);
            if (!root.gameObject.activeSelf)
                return;
            float jump = engaged ? Mathf.Clamp01(ride.ChaseTime / Ride.PounceDuration) : 0;
            float takeoff = Mathf.InverseLerp(.38f,.80f,jump);
            float cross = Mathf.SmoothStep(0,1,takeoff);
            float leave = Mathf.SmoothStep(0, 1, Mathf.Clamp01(retreat / 1.65f));
            float pursuitZ = d - ride.ChaseLead - leave * 3.5f;
            if(engaged && ride.TreeTriggered) pursuitZ=Mathf.Min(pursuitZ,encounter.TreeStation-2.05f);
            float z = Mathf.Lerp(encounter.Gate - .55f, pursuitZ, cross);
            float runningEdge = Mathf.Lerp(2.0f,2.78f,Mathf.SmoothStep(0,1,(ride.ChaseTime-Ride.PounceDuration)/.7f));
            float side = Bank * Mathf.Lerp(5.55f, Mathf.Lerp(runningEdge,5.8f,leave), cross);
            // Feet plant for the rise and the push, leave the bank, then compress on landing.
            LeapArc = 4 * takeoff * (1 - takeoff);
            float arc = LeapArc * 1.28f;
            float yaw = Bank * Mathf.Lerp(-132f, -78f, Mathf.SmoothStep(0,1,jump/.42f));
            yaw = Mathf.Lerp(yaw, Bank * (leave*38f-4f), Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.95f,jump)));
            var surface = route.Here(z);
            if (surface.Kind == Challenge.Hill && z > surface.Gate - 9 && z < surface.Exit)
                side = Mathf.Lerp(side, Bank*3.85f, Mathf.SmoothStep(0,1,(z-surface.Gate+9)/3f)*Mathf.SmoothStep(0,1,(surface.Exit-z)/3f));
            float floorHeight = surface.HillHeight(z,side);
            root.SetPositionAndRotation(route.Point(z, side, floorHeight + arc + .055f) - Vector3.forward * d, route.Heading(z) * Quaternion.Euler(0, yaw, 0));
            contact.localPosition = root.InverseTransformVector(Vector3.down * (arc + .028f));
            contactMaterial.SetFloat("_Strength", 1 - .78f * LeapArc);
            if (jump > .78f)
                stride = Mathf.Repeat(stride + Mathf.Abs(z-catStation)/3.25f,1);
            catStation = z;
            Pose(ride.ActiveTime, jump);

        }
    }
}
