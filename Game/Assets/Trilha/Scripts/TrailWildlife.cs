using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Trilha
{
    // Models are pooled by species. The artist mesh and the wheel contact use
    // the same station and lateral trajectory, including on sloped ground.
    public sealed class TrailWildlife
    {
        sealed class Animal
        {
            public readonly Transform Root;
            readonly Mesh mesh;
            readonly Vector3[] bind, posed;
            readonly Vector3[][] gait;
            public Animal(Transform parent, Material terrain, string name, float scale)
            {
                var mat = new Material(terrain);
                mat.EnableKeyword("JAGUAR_COAT");
                mat.SetTexture("_Coat", Resources.Load<Texture2D>("Wildlife/"+name));
                mesh = Geometry.Attach(parent,name,mat,out Root);
                using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Wildlife/"+name).bytes));
                int count = reader.ReadInt32(), length = reader.ReadInt32();
                bind = new Vector3[count];
                posed = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                for (int i=0; i<count; i++)
                {
                    bind[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                }
                var triangles = new int[length];
                for (int i=0;i<length;i++) triangles[i]=reader.ReadUInt16();
                mesh.MarkDynamic();
                mesh.vertices=bind; mesh.normals=normals; mesh.uv=uv; mesh.triangles=triangles;
                mesh.bounds=new Bounds(Vector3.up*.4f,Vector3.one*2.5f);
                Root.localScale=Vector3.one*scale;
                Root.gameObject.SetActive(false);
                if (name=="Deer")
                {
                    var clip=Resources.Load<TextAsset>("Wildlife/DeerGait");
                    if (clip)
                    {
                        using var keys=new BinaryReader(new MemoryStream(clip.bytes));
                        gait=new Vector3[keys.ReadInt32()][];
                        if (keys.ReadInt32()!=count) throw new InvalidDataException("Malha e animação do veado incompatíveis");
                        for(int k=0;k<gait.Length;k++)
                        {
                            gait[k]=new Vector3[count];
                            for(int i=0;i<count;i++)
                                gait[k][i]=new Vector3(keys.ReadInt16(),keys.ReadInt16(),keys.ReadInt16())/16000f;
                        }
                    }
                }
            }

            public Animal(Animal template)
            {
                Root=Object.Instantiate(template.Root,template.Root.parent);
                mesh=Object.Instantiate(template.mesh);
                Root.GetComponent<MeshFilter>().sharedMesh=mesh;
                bind=template.bind;
                gait=template.gait;
                posed=new Vector3[bind.Length];
            }

            public void Pose(Challenge kind,float phase)
            {
                if(kind==Challenge.Hive) return;
                if(kind==Challenge.Deer && gait!=null)
                {
                    float f=Mathf.Repeat(phase,1)*gait.Length;
                    int a=(int)f,b=(a+1)%gait.Length;
                    for(int i=0;i<bind.Length;i++) posed[i]=Vector3.LerpUnclamped(gait[a][i],gait[b][i],f-a);
                }
                else
                {
                    float flap=Mathf.Sin(phase*2*Mathf.PI);
                    for(int i=0;i<bind.Length;i++)
                    {
                        Vector3 v=bind[i];
                        if(kind==Challenge.Bird)
                        {
                            float wing=Mathf.Max(0,Mathf.Abs(v.x)-.057f);
                            float angle=flap*(.42f+.55f*wing);
                            v.y+=wing*Mathf.Sin(angle);
                            v.x-=Mathf.Sign(v.x)*wing*(1-Mathf.Cos(angle));
                        }
                        else if(kind==Challenge.Snake)
                            v.z+=.058f*Mathf.Sin(phase*4+v.x*9);
                        posed[i]=v;
                    }
                }
                mesh.vertices=posed;
            }
        }

        readonly List<Animal>[] animals=new List<Animal>[4];
        readonly Transform tree, swarm;
        readonly Transform[] bees=new Transform[38];
        readonly AudioSource buzz;
        public float SwarmView {get;private set;}
        Course course;
        float dispersedAt=-100, releaseLead;
        bool wasSwarmed;

        public TrailWildlife(Transform parent, Material mat)
        {
            string[] names={"Snake","Deer","Macaw","Hive"};
            float[] scales={2.20f,1.91f,1.78f,1.03f};
            for(int k=0;k<animals.Length;k++) animals[k]=new List<Animal>{new Animal(parent,mat,names[k],scales[k])};
            var g=new Geometry();
            var mesh=Geometry.Attach(parent,"Árvore da fuga",mat,out tree);
            g.Beam(Vector3.zero,new Vector3(.13f,3.8f,.08f),.29f,.22f,0x805536);
            g.Beam(new Vector3(.13f,3.7f,.08f),new Vector3(-.12f,7.7f,.28f),.23f,.08f,0x966841);
            for(int i=0;i<7;i++)
            {
                float t=i*2.4f, h=3.1f+i*.54f;
                var end=new Vector3(Mathf.Cos(t)*(1.45f-i*.09f),h+1.15f,Mathf.Sin(t)*1.3f);
                g.Beam(new Vector3(0,h,0),end,.12f,.037f,0x77563B,7);
                g.Oval(end+Vector3.up*.25f,new Vector3(1.24f,.69f,1.10f), i%2==0 ? 0x4C8346 : 0x6F994A,9,4);
            }
            g.Apply(mesh);
            var trunk=tree.gameObject.AddComponent<CapsuleCollider>();
            trunk.center=new Vector3(0,3.85f,.10f); trunk.height=7.7f; trunk.radius=.21f;
            tree.gameObject.SetActive(false);
            swarm=new GameObject("Enxame").transform;
            swarm.SetParent(parent,false);
            var beeMesh=Geometry.Attach(swarm,"Abelha",mat,out bees[0]);
            g.Oval(Vector3.zero,new Vector3(.045f,.045f,.093f),0xE8AF34,7,4);
            g.Oval(new Vector3(0,0,.024f),new Vector3(.047f,.046f,.030f),0x493626,7,4);
            g.Oval(Vector3.forward*.082f,Vector3.one*.039f,0x392B23,7,4);
            for(int i=-1;i<=1;i+=2)
                g.Oval(new Vector3(i*.052f,.038f,-.008f),new Vector3(.055f,.012f,.04f),0xD7E8D8,6,3);
            g.Apply(beeMesh);
            for(int i=1;i<bees.Length;i++) bees[i]=Object.Instantiate(bees[0],swarm);
            swarm.gameObject.SetActive(false);
            buzz=parent.gameObject.AddComponent<AudioSource>();
            buzz.loop=true; buzz.playOnAwake=true; buzz.volume=0;
            const int rate=22050;
            var samples=new float[rate];
            for(int i=0;i<rate;i++)
            {
                float t=i*2*Mathf.PI/rate;
                samples[i]=(.14f*Mathf.Sin(171*t+.9f*Mathf.Sin(7*t))+.10f*Mathf.Sin(186*t)+.06f*Mathf.Sin(349*t))*(.75f+.25f*Mathf.Sin(11*t));
            }
            buzz.clip=AudioClip.Create("Zumbido de abelhas",rate,1,rate,false);
            buzz.clip.SetData(samples,0); buzz.Play();
        }

        public void Draw(Ride ride,bool playing,bool muted,float dt,float crashTime)
        {
            if(course!=ride.Course)
            {
                course=ride.Course; dispersedAt=-100; wasSwarmed=false; SwarmView=0;
            }
            float d=ride.Distance, clock=ride.ActiveTime;
            int slot=Mathf.FloorToInt(d/course.Spacing);
            bool active=playing;
            Transform hive=null;
            float hiveGap=float.PositiveInfinity;
            for(int k=0;k<animals.Length;k++)
            {
                var pool=animals[k];
                var kind=(Challenge)((int)Challenge.Snake+k);
                int visibleCount=0;
                if(active)
                    for(int j=Mathf.Max(0,slot-1);j<=slot+2;j++)
                    {
                        Section s;
                        if(kind==Challenge.Hive) s=course.At(j);
                        else
                        {
                            var crossing=course.TrailAnimal(j/12);
                            if(!crossing.HasValue || crossing.Value.Index!=j || j==ride.SkippedCrossing) continue;
                            s=crossing.Value;
                        }
                        if(s.Kind!=kind || s.AnimalStation-d < -17 || s.AnimalStation-d>62) continue;
                        if(visibleCount==pool.Count) pool.Add(new Animal(pool[0]));
                        var animal=pool[visibleCount++];
                        float movement=ride.AnimalPhaseDistance(s)+(ride.State==Stage.Finished ? Mathf.Min(crashTime,1.2f)*Mathf.Min(ride.Speed,8) : 0);
                        float side=s.AnimalSide(movement);
                        float height=s.AnimalHeight(movement);
                        float yaw=kind==Challenge.Snake ? s.AmbushBank*13 : kind==Challenge.Hive ? 17 : 90*s.AmbushBank;
                        if(kind==Challenge.Hive && s.Index!=ride.HitHive && Mathf.Abs(s.AnimalStation-d)<hiveGap)
                        {
                            hive=animal.Root;
                            hiveGap=Mathf.Abs(s.AnimalStation-d);
                        }
                        bool broken=kind==Challenge.Hive && s.Index==ride.HitHive;
                        if(broken) height=Mathf.Max(.03f,height-7*(clock-ride.HiveTime)*(clock-ride.HiveTime));
                        float angle=broken ? Mathf.Min(71,(clock-ride.HiveTime)*135) : 0;
                        var pos=course.Point(s.AnimalStation,side,height)-Vector3.forward*d;
                        animal.Root.SetPositionAndRotation(pos,course.Heading(s.AnimalStation)*Quaternion.Euler(0,yaw,angle));
                        animal.Root.gameObject.SetActive(true);
                        float phase=kind==Challenge.Deer ? Mathf.Clamp(movement-s.AnimalStation,-14,14)/5.1f : (clock+crashTime)*(kind==Challenge.Bird ? 3.15f : .8f);
                        animal.Pose(kind,phase);
                    }
                for(int i=visibleCount;i<pool.Count;i++) pool[i].Root.gameObject.SetActive(false);
            }
            var grove=course.NearbyEscapeTree(d);
            float station=grove.TreeStation;
            bool visibleTree=playing && station-d<235;
            tree.gameObject.SetActive(visibleTree);
            if(visibleTree)
            {
                float age=ride.TreeTriggered && ride.ChaseSection.Index==grove.Index ? ride.TreeAge+crashTime : 0;
                tree.SetPositionAndRotation(course.Point(station,grove.AmbushBank*Section.TreeRootOffset)-Vector3.forward*d,
                    course.Heading(station)*Quaternion.Euler(0,0,grove.AmbushBank*Ride.TreeTilt(age)));
            }
            if(wasSwarmed && !ride.Swarmed) { dispersedAt=clock; releaseLead=ride.SwarmLead; }
            wasSwarmed=ride.Swarmed;
            float since=clock-dispersedAt;
            bool chasing=ride.Swarmed;
            bool hiveNear=false;
            if(hive)
                hiveNear=(hive.position-course.Point(d,ride.Side)+Vector3.forward*d).sqrMagnitude<27*27;
            bool visible=active && (chasing || since<1.4f || hiveNear);
            swarm.gameObject.SetActive(visible);
            if(ride.State==Stage.Riding || !playing)
                SwarmView=Mathf.MoveTowards(SwarmView,chasing && playing ? 1 : 0,dt*2);
            buzz.volume=muted || !visible || ride.State!=Stage.Riding ? 0 : chasing ? Mathf.Lerp(.8f,.24f,ride.SwarmLead/10) : .14f;
            if(!visible) return;
            float lead=chasing ? ride.SwarmLead : releaseLead+since*2;
            bool home=!chasing && since>=1.4f;
            float spread=home ? .52f : 1.05f;
            float targetSide=ride.Side+(!home ? Mathf.Lerp(.55f,1.5f,Mathf.Clamp01(lead/10)) : 0);
            Vector3 center=home ? hive.position+Vector3.up*.5f : course.Point(d-lead,targetSide,1.3f)-Vector3.forward*d;
            if(chasing && clock-ride.HiveTime<.8f)
                center=Vector3.Lerp(course.Point(ride.HiveStation,ride.HiveSide,1.3f)-Vector3.forward*d,center,Mathf.SmoothStep(0,1,(clock-ride.HiveTime)/.8f));
            swarm.position=center;
            float flightClock=clock+crashTime;
            for(int i=0;i<bees.Length;i++)
            {
                bees[i].gameObject.SetActive(!home || i<9);
                float a=flightClock*(3.7f+i%7*.19f)+i*2.39996f;
                bees[i].localPosition=spread*new Vector3(Mathf.Sin(a)*(.43f+i%6*.15f),Mathf.Sin(a*1.69f)*.51f,Mathf.Cos(a*1.17f)*.83f);
                bees[i].localRotation=Quaternion.Euler(12*Mathf.Sin(a*2),a*Mathf.Rad2Deg,23*Mathf.Cos(a));
            }
        }
    }
}
