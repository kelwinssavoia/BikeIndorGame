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

        static void Visual(Transform source, Transform parent)
        {
            if(!source.GetComponent<MeshRenderer>().enabled) return;
            var part = new GameObject(source.name);
            part.transform.SetParent(parent,false);
            part.transform.SetPositionAndRotation(source.position,source.rotation);
            part.transform.localScale = source.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
        }

        Rigidbody Body(Transform source, float mass)
        {
            var part = new GameObject(source.name);
            part.transform.SetParent(root.transform,false);
            part.transform.SetPositionAndRotation(source.position,source.rotation);
            Visual(source,part.transform);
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

        public RiderFall(Ride ride,Transform frame,Transform shirt,Transform helmet,Transform[,] limbs,Transform[] wheels,Transform[] shoes,Transform[] pedals,GameObject riderModel=null)
        {
            ground=Ground(ride);
            SolidObstacle(ride);
            torso=Body(shirt,23);
            var chest=torso.gameObject.AddComponent<BoxCollider>();
            chest.center=Vector3.up*.19f; chest.size=new Vector3(.42f,.58f,.29f);
            var head=Body(helmet,4);
            var skull=head.gameObject.AddComponent<SphereCollider>();
            skull.radius=.19f; skull.center=Vector3.up*.025f;
            Connect(head,torso,Vector3.down*.17f,28);

            Dictionary<string,Transform> bones=null;
            if(riderModel)
            {
                var skin=Object.Instantiate(riderModel,riderModel.transform.parent,false);
                skin.transform.SetParent(root.transform,true);
                bones=new Dictionary<string,Transform>();
                foreach(var bone in skin.GetComponentInChildren<SkinnedMeshRenderer>().bones) bones[bone.name]=bone;
                bones["Hips"].SetParent(torso.transform,true);
                bones["Neck"].SetParent(head.transform,true);
                skin.GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen=true;
            }
            var bike=Body(frame,12);
            var tube=bike.gameObject.AddComponent<BoxCollider>();
            tube.center=new Vector3(0,.56f,0); tube.size=new Vector3(.32f,.83f,1.87f);
            for(int i=0;i<2;i++)
            {
                Visual(wheels[i],bike.transform); Visual(limbs[i,4],bike.transform); Visual(pedals[i],bike.transform);
                string limbSide=bones==null || (frame.InverseTransformPoint(bones["LeftArm"].position).x<0)==(i==0) ? "Left" : "Right";
                Rigidbody proximal=torso;
                for(int j=0;j<4;j++)
                {
                    var segment=limbs[i,j];
                    var rb=Body(segment,j<2 ? 4 : 2);
                    if(bones!=null) bones[limbSide+(j==0 ? "UpLeg" : j==1 ? "Leg" : j==2 ? "Arm" : "ForeArm")].SetParent(rb.transform,true);
                    var capsule=rb.gameObject.AddComponent<CapsuleCollider>();
                    float length=segment.lossyScale.y;
                    capsule.center=Vector3.up*(length*.5f);
                    capsule.radius=j<2 ? .072f : .052f;
                    capsule.height=length+capsule.radius;
                    Connect(rb,j%2==0 ? torso : proximal,Vector3.zero,j%2==0 ? 57 : 78);
                    if(j==1) Visual(shoes[i],rb.transform);
                    proximal=rb;
                }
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
