using System.Collections.Generic;
using UnityEngine;

namespace Trilha
{
    // The articulated rider starts in the exact pedalling or ducking pose at impact.
    public sealed class RiderFall
    {
        readonly GameObject root = new GameObject("Queda");
        readonly List<Rigidbody> bodies = new List<Rigidbody>();
        readonly Mesh ground;
        readonly Rigidbody torso;
        public Vector3 Focus => torso.worldCenterOfMass;
        public int BodyCount => bodies.Count;

        Rigidbody Body(string name, Vector3 position, Quaternion rotation, float mass)
        {
            var part = new GameObject(name);
            part.transform.SetParent(root.transform, false);
            part.transform.SetPositionAndRotation(position, rotation);
            var rb=part.AddComponent<Rigidbody>();
            rb.mass=mass;
            rb.solverIterations=12;
            rb.solverVelocityIterations=4;
            rb.interpolation=RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            bodies.Add(rb);
            return rb;
        }

        static void Connect(Rigidbody body,Rigidbody parent,Vector3 localAnchor,float swing)
        {
            var joint=body.gameObject.AddComponent<CharacterJoint>();
            joint.anchor=localAnchor;
            joint.connectedBody=parent;
            joint.enableProjection=true;
            joint.lowTwistLimit=new SoftJointLimit {limit=-30};
            joint.highTwistLimit=new SoftJointLimit {limit=35};
            joint.swing1Limit=new SoftJointLimit {limit=swing};
            joint.swing2Limit=new SoftJointLimit {limit=Mathf.Min(38,swing)};
        }

        public RiderFall(Ride ride, Transform frame, GameObject riderModel, GameObject bikeModel)
        {
            ground = Ground(ride);
            SolidObstacle(ride);
            var skin = Object.Instantiate(riderModel, frame, false);
            skin.transform.SetParent(root.transform, true);
            var renderer = skin.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.updateWhenOffscreen = true;
            var bones = new Dictionary<string, Transform>();
            foreach (var bone in renderer.bones) bones[bone.name] = bone;

            // Build the colliders from this rider's actual animated joints at impact.
            var hips = bones["Hips"];
            var neck = bones["Neck"];
            var skullBone = bones["Head"];
            torso = Body("Tronco", hips.position, Quaternion.FromToRotation(frame.up,
                neck.position - hips.position) * frame.rotation, 23);
            var chest = torso.gameObject.AddComponent<BoxCollider>();
            chest.center = Vector3.up * .24f;
            chest.size = new Vector3(.42f, .58f, .29f);
            var head = Body("Cabeça", skullBone.position, skullBone.rotation, 4);
            var skull = head.gameObject.AddComponent<SphereCollider>();
            skull.radius = .19f;
            skull.center = Vector3.up * .025f;
            Connect(head, torso, head.transform.InverseTransformPoint(neck.position), 28);
            hips.SetParent(torso.transform, true);
            neck.SetParent(head.transform, true);
            var bike = Body("Bicicleta", frame.position, frame.rotation, 12);
            Object.Instantiate(bikeModel, bike.transform, false);
            var tube = bike.gameObject.AddComponent<BoxCollider>();
            tube.center = new Vector3(0, .56f, 0);
            tube.size = new Vector3(.32f, .83f, 1.87f);
            foreach (string limbSide in new[] { "Left", "Right" })
            {
                void Limb(string first, string second, string tip, float mass, float radius)
                {
                    var parent = torso;
                    var joints = new[] { bones[limbSide + first], bones[limbSide + second], bones[limbSide + tip] };
                    for (int i = 0; i < 2; i++)
                    {
                        var bone = joints[i];
                        var delta = joints[i + 1].position - bone.position;
                        var rb = Body(bone.name, bone.position, Quaternion.FromToRotation(Vector3.up, delta), mass);
                        bone.SetParent(rb.transform, true);
                        var capsule = rb.gameObject.AddComponent<CapsuleCollider>();
                        capsule.center = Vector3.up * (delta.magnitude * .5f);
                        capsule.radius = radius;
                        capsule.height = delta.magnitude + radius;
                        Connect(rb, parent, Vector3.zero, i == 0 ? 57 : 78);
                        parent = rb;
                    }
                }
                Limb("UpLeg", "Leg", "Foot", 4, .072f);
                Limb("Arm", "ForeArm", "Hand", 2, .052f);
            }
            for(int i=0;i<bodies.Count;i++)
                for(int j=i+1;j<bodies.Count;j++)
                    Physics.IgnoreCollision(bodies[i].GetComponent<Collider>(),bodies[j].GetComponent<Collider>());

            var course=ride.Course;
            var s=course.Here(ride.Distance);
            float side=ride.FallBank;
            float speed=Mathf.Clamp(ride.Speed*.67f,.5f,7);
            var impact=new Vector3(side*.35f,1.05f,speed);
            var spin=new Vector3(4.2f,0,side*.8f);
            switch(ride.Fall)
            {
                case FallCause.Pit: impact.y=.4f; spin.x=5.2f; break;
                case FallCause.Ramp: impact.y=1.35f; spin.x=2.6f; break;
                case FallCause.Tree: impact=new Vector3(-ride.ChaseSection.AmbushBank*1.9f,.36f,-.7f); spin.x=-3.2f; break;
                case FallCause.Bridge: impact.z=-.9f; spin.x=-4; break;
                case FallCause.Rocks: impact.z=.5f; impact.x=s.SafeLane*2.2f; spin.z=-s.SafeLane*3; break;
                case FallCause.Corner: impact.x=-s.TurnSign*3.7f; impact.y=.2f; spin.z=s.TurnSign*3.8f; break;
                case FallCause.Deer: impact.x=side*3.4f; spin.z=-side*4; break;
                case FallCause.Bird: impact.x=side*1.3f; impact.z*=.55f; spin.x=-3; break;
                case FallCause.Snake: impact.x=-side*1.8f; impact.y=.4f; spin.z=side*4; break;
                case FallCause.Bees: impact.x=-1.7f; impact.z*=.55f; spin.z=3; break;
                case FallCause.Jaguar:
                case FallCause.Ambush:
                    impact=new Vector3(-side*2.9f,.8f,1.1f); spin=new Vector3(-1,0,side*3); break;
            }
            var heading=course.Heading(ride.Distance);
            foreach(var rb in bodies)
            {
                rb.linearVelocity=heading*(rb==bike ? new Vector3(-impact.x*.25f,.1f,speed*.61f) : impact);
                rb.angularVelocity=heading*(rb==bike ? new Vector3(.8f,side*.55f,-side*2.7f) : spin);
            }
        }

        void SolidObstacle(Ride ride)
        {
            var s=ride.Course.Here(ride.Distance);
            Transform At(float z,float x,float height)
            {
                var obj=new GameObject("Colisão do obstáculo").transform;
                obj.SetParent(root.transform,false);
                obj.SetPositionAndRotation(ride.Course.Point(z,x,height)-Vector3.forward*ride.Distance,ride.Course.Heading(z));
                return obj;
            }
            if(s.Kind==Challenge.Log)
            {
                var trunk=At(s.Gate+.5f,0,.32f).gameObject.AddComponent<CapsuleCollider>();
                trunk.direction=0; trunk.radius=.32f; trunk.height=6.9f;
            }
            if(s.Kind==Challenge.Footbridge)
                At(s.Gate+1.6f,0,1.96f).gameObject.AddComponent<BoxCollider>().size=new Vector3(8.9f,.25f,3.2f);
            if(s.Kind==Challenge.Hill)
                for(int lane=-1;lane<=1;lane++)
                {
                    if(lane==s.SafeLane) continue;
                    for(int row=0;row<4;row++)
                    {
                        var rock=At(s.Gate+.85f+row*1.85f,lane*Course.Lane,.66f);
                        rock.localScale=new Vector3(1.68f,2f,1.86f);
                        rock.gameObject.AddComponent<SphereCollider>().radius=.5f;
                    }
                }
        }

        Mesh Ground(Ride ride)
        {
            const int nx=35,nz=51;
            var vertices=new Vector3[nx*nz];
            var triangles=new int[(nx-1)*(nz-1)*6];
            int t=0;
            for(int j=0;j<nz;j++)
                for(int i=0;i<nx;i++)
                {
                    float z=ride.Distance-8+j*.75f, x=(i-nx/2)*.7f;
                    var s=ride.Course.Here(z);
                    float y=s.HillHeight(z,x);
                    if(s.Kind==Challenge.Holes)
                        for(int lane=0;lane<3;lane++)
                            if((s.HoleMask(z)&(1<<lane))!=0 && s.Hole(lane,s.SecondGate(z)).Contains(z,x))
                                y-=.78f;
                    if(s.Kind==Challenge.Ramp)
                    {
                        if(z>=s.Gate-s.RampRunup && z<s.Gate) y=s.RampHeight*(1+(z-s.Gate)/s.RampRunup);
                        else if(z>=s.Gate && z<s.Exit) y=-1.60f;
                    }
                    int a=j*nx+i;
                    vertices[a]=ride.Course.Point(z,x,y)-Vector3.forward*ride.Distance;
                    if(i==nx-1 || j==nz-1) continue;
                    triangles[t++]=a; triangles[t++]=a+nx; triangles[t++]=a+1;
                    triangles[t++]=a+1; triangles[t++]=a+nx; triangles[t++]=a+nx+1;
                }
            var mesh=new Mesh {name="Solo da queda",vertices=vertices,triangles=triangles};
            root.AddComponent<MeshCollider>().sharedMesh=mesh;
            return mesh;
        }

        public void Freeze() { foreach(var rb in bodies) rb.isKinematic=true; }
        public void Dispose() { root.SetActive(false); Object.Destroy(root); Object.Destroy(ground); }
    }
}
