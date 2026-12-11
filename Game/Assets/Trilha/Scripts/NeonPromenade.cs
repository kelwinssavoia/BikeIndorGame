using UnityEngine;

namespace Trilha
{
    public sealed partial class NeonCity
    {
        static readonly float[] TrafficStart = { 8,28,72,109,135,146,185,207,232,61 };
        static readonly string[] CarModels = { "Coupe", "Hatch", "Sedan", "Pickup", "Crossover" };
        static readonly float[] CarLengths = { 4.55f, 3.82f, 4.72f, 5.15f, 4.48f };
        // Linear paint tints for the second car of each type. The crossover keeps its pearl finish.
        static readonly Vector4[] AlternatePaint = {
            new Vector4(.09f,.54f,.39f,1), new Vector4(.61f,.025f,.02f,1),
            new Vector4(.67f,.70f,.77f,1), new Vector4(.055f,.35f,.42f,1), Vector4.zero
        };
        static readonly int[] Plaster = { 0xD6BA9F, 0x98AFA9, 0xB29F92, 0xCFC3A7 };
        const int Brass = 0xAC8456, Iron = 0x414D50, Ivory = 0xFFE1A6;

        readonly GameObject[] landmarkModels=new GameObject[2];
        readonly Material[] landmarkFinishes=new Material[2];

        void Landmark(Transform block,int side,int type)
        {
            if(!landmarkModels[type])
            {
                string name=type==0 ? "Cinema" : "Hotel";
                landmarkModels[type]=Resources.Load<GameObject>("Neon/Orla/"+name);
                landmarkFinishes[type]=NightMaterials.ForModel(name);
                landmarkFinishes[type].SetFloat("_Architecture",1);
            }
            var plot=new GameObject(type==0 ? "Cinema da orla" : "Hotel das varandas").transform;
            plot.SetParent(block,false);
            plot.localPosition=new Vector3(side*(type==0 ? 17.1f : 16.8f),.15f,12);
            plot.localRotation=Quaternion.Euler(0,-90*side,0);
            var building=Object.Instantiate(landmarkModels[type],plot,false);
            building.GetComponentInChildren<MeshRenderer>().sharedMaterial=landmarkFinishes[type];
        }

        void CreateNightTraffic()
        {
            var asphaltLight=new Material(Resources.Load<Shader>("Neon/VehicleLights"));
            var prototypes=new Transform[CarModels.Length];
            for(int i=0;i<cars.Length;i++)
            {
                int type=(i/2+2*(i%2))%CarModels.Length;
                if(!prototypes[type])
                {
                    string model=CarModels[type];
                    cars[i]=new GameObject(model).transform;
                    cars[i].SetParent(root,false);
                    var car=Object.Instantiate(Resources.Load<GameObject>("Neon/Orla/"+model),cars[i],false);
                    var finish=NightMaterials.ForModel(model);
                    finish.SetFloat("_CarHalfLength",CarLengths[type]*.5f);
                    car.GetComponentInChildren<MeshRenderer>().sharedMaterial=finish;
                    var pool=Geometry.Attach(cars[i],"Luzes no asfalto",asphaltLight,out _);
                    g.Billboard(new Vector3(0,.009f,1.4f),Vector3.right*2.35f,Vector3.forward*5.55f,
                        new Rect(0,0,1,1));
                    g.Apply(pool);
                    prototypes[type]=cars[i];
                }
                else
                {
                    cars[i]=Object.Instantiate(prototypes[type],root,false);
                    var paint=new MaterialPropertyBlock();
                    paint.SetVector("_AlternatePaint",AlternatePaint[type]);
                    cars[i].GetComponentInChildren<MeshRenderer>().SetPropertyBlock(paint);
                }
                cars[i].localRotation=Quaternion.Euler(0,i%2==0 ? 0 : 180,0);
            }
        }

        void PromenadeBlock(int index)
        {
            var mesh=Geometry.Attach(root,"Avenida · "+index,material,out blocks[index]);
            g.Surface=1;
            g.Quad(new Vector3(-12,0,0),new Vector3(-12,0,Length),
                   new Vector3(12,0,Length),new Vector3(12,0,0),0xFFFFFF);
            for(int side=-1;side<=1;side+=2)
            {
                Box(side*9.55f,.01f,12,5.5f,.16f,Length,0xA19183,6);
                Box(side*6.84f,.012f,12,.18f,.18f,Length,0xC5BAA8,6);
                int lot=(index+(side>0 ? 5 : 0))%Count;
                // Between the hotels the seawall opens a long view of the wheel and sky.
                if(side<0 && lot%6<3)
                {
                    Box(-11.4f,.17f,12,.46f,.68f,Length,0xA79989,0);
                    Box(-11.4f,.85f,12,.56f,.09f,Length,0xD0C5AE,0);
                    Box(-47,-.38f,12,70,.12f,Length,0x364D62,8);
                    for(int j=0;j<4;j++)
                        Box(-37-j*7,2+(j%2)*1.8f,2+j*5,.17f,.10f,.18f,Ivory,3);
                }
                else
                {
                    Box(side*26,-.03f,12,29,.17f,Length,0x777A78,6);
                    if(lot==2 || lot==5 || lot==9) Landmark(blocks[index],side,0);
                    else if(lot==1 || lot==4 || lot==8 || lot==11) Landmark(blocks[index],side,1);
                    else Hotel(side,lot);
                }
                Palm(side*8.45f,5+(lot*7)%11,lot+index*23);
                StreetLamp(side,19.4f);
                // Low-profile, reflector-tipped lane separators.
                for(int j=0;j<3;j++)
                {
                    float z=2+j*8;
                    Box(side*1.66f,.005f,z,.16f,.065f,1.3f,0x727779,0);
                    Box(side*1.66f,.065f,z-.47f,.115f,.018f,.13f,0xD3BD8F,3);
                }
            }
            g.Apply(mesh);
            if(index==1) PierWheel(blocks[index]);
        }

        void Hotel(int side,int lot)
        {
            int stone=Plaster[lot%Plaster.Length];
            int tube=lot%3==0 ? 0x92CFBF : lot%3==1 ? 0xF8C78E : 0xF39781;
            float height=9.6f+(lot%4)*3.2f, center=11+(lot%3);
            float w=16+lot%3*2;
            Box(side*16.5f,.15f,center,11,height,w,stone,2);
            Box(side*17.7f,height+.15f,center,9,2.65f,w-2,stone,2);
            Box(side*17.7f,height+2.8f,center,9.3f,.23f,w-1.6f,stone,0);
            // Horizontal cornices and deep window reveals follow the floors.
            for(float y=3.25f;y<height+.4f;y+=3.2f)
                Box(side*16.4f,y,center,11.25f,.13f,w+.26f,stone,0);
            for(int j=0;j<3;j++)
                Box(side*10.78f,3.3f,center+(j-1)*.38f,.48f,height-2+j%2,.17f,stone,0);
            Box(side*11.9f,3.23f,center,5.8f,.34f,w-1.3f,Brass,0);
            Box(side*11.9f,3.57f,center,5.85f,.055f,w-1.25f,tube,3);
            for(int bay=0;bay<4;bay++)
            {
                float z=center+(bay-1.5f)*(w-2)/4;
                int tile=(lot+bay/2)%4;
                float u=(tile%2)*.5f+(bay%2)*.25f;
                g.Surface=5;
                g.Billboard(new Vector3(side*10.72f,1.64f,z),Vector3.forward*(w-2.4f)/8,
                    Vector3.up*1.37f,new Rect(u,(1-tile/2)*.5f,.25f,.5f));
                Box(side*10.68f,.23f,z,.11f,.10f,(w-2)/4,Brass,0);
                Box(side*10.68f,.25f,z,.08f,2.77f,.045f,Iron,0);
                Box(side*9.52f,.17f,z+1.7f,.22f,3.06f,.25f,stone,0);
                Box(side*9.52f,.17f,z+1.7f,.28f,.40f,.31f,Brass,0);
            }
            if(lot%3!=1)
            {
                int sign=lot%6;
                float sx=side*10.1f, sz=center-w*.36f;
                Box(side*10.7f,5.6f,sz,1.9f,.12f,.15f,Iron,0);
                g.Surface=4;
                g.Billboard(new Vector3(sx,4.8f,sz-.11f),Vector3.right*1.85f,Vector3.up*.93f,
                    new Rect(sign%2*.5f,(2-sign/2)/3f,.5f,1/3f));
            }
            float tower=18+(lot*7)%25;
            Box(side*32,0,center,11,tower,12,0x8B857F,2);
            Box(side*32,tower,center,8,2.1f,9,0x837E78,2);
        }

        void PierWheel(Transform block)
        {
            const float radius=13;
            Vector3 hub=new Vector3(-30,15.3f,17);
            var fixedMesh=Geometry.Attach(block,"Píer e cavaletes",material,out _);
            Box(-30,-.27f,17,15,.65f,12,0x877B6A,0);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 pivot=hub+Vector3.forward*(side*1.05f);
                for(int leg=-1;leg<=1;leg+=2)
                    g.Beam(new Vector3(-30+leg*5,.36f,17+side*4),pivot,.36f,.19f,0xAEB1AB,10);
            }
            g.Apply(fixedMesh);
            var rimMesh=Geometry.Attach(block,"Roda do píer",material,out wheel);
            wheel.localPosition=hub;
            for(int j=0;j<48;j++)
            {
                Vector3 Rim(int k) => Quaternion.Euler(0,0,k*7.5f)*Vector3.up*radius;
                var a=Rim(j); var b=Rim(j+1); var depth=Vector3.forward*.71f;
                g.Surface=0;
                g.Beam(a-depth,b+depth,.044f,.044f,0xBAC7BF,5);
                g.Beam(a+depth,b+depth,.091f,.091f,0xBEC5B8,6);
                g.Surface=3;
                g.Beam(a-depth,b-depth,.065f,.065f,j%12<3 ? 0xECB077 : 0xBDC9BF,6);
                if(j%3!=0) continue;
                g.Surface=0;
                g.Beam(-depth,a-depth,.042f,.036f,0xAAB4AA,5);
                g.Beam(depth,a+depth,.042f,.036f,0xAAB4AA,5);
                g.Oval(a,new Vector3(.59f,.60f,.92f),0x796257,12,8);
            }
            g.Apply(rimMesh);
        }

        void StreetLamp(int side,float z)
        {
            Vector3 foot=new Vector3(side*7.35f,.17f,z);
            g.Surface=0;
            g.Beam(foot,foot+Vector3.up*.51f,.14f,.11f,Iron);
            g.Beam(foot+Vector3.up*.5f,foot+Vector3.up*4.6f,.081f,.052f,Iron);
            Vector3 arm=foot+new Vector3(-side*.76f,4.93f,0);
            g.Beam(foot+Vector3.up*4.56f,arm,.068f,.051f,Brass);
            Box(arm.x,arm.y-.09f,z,.68f,.14f,.32f,Iron,0);
            Box(arm.x,arm.y-.11f,z,.60f,.026f,.26f,Ivory,3);
        }

        void Palm(float x,float z,int seed)
        {
            var rng=new System.Random(seed+71);
            float Next() => (float)rng.NextDouble();
            var basePos=new Vector3(x,.17f,z);
            float h=5.8f+Next()*1.8f;
            Vector3 crown=basePos+new Vector3(Next()-.5f,h,Next()-.5f);
            g.Surface=9;
            g.Beam(basePos,Vector3.Lerp(basePos,crown,.52f)+Vector3.right*.12f,.22f,.145f,0x89786B,10);
            g.Beam(Vector3.Lerp(basePos,crown,.52f)+Vector3.right*.12f,crown,.145f,.12f,0x7C7862,10);
            g.Surface=10;
            for(int leaf=0;leaf<12;leaf++)
            {
                float az=leaf*137.5f+Next()*22;
                Vector3 dir=Quaternion.Euler(0,az,0)*Vector3.forward;
                Vector3 across=Vector3.Cross(Vector3.up,dir);
                float reach=2.45f+Next()*1.12f, lift=.65f+Next()*.9f;
                Vector3 Mid(float t) => crown+dir*(t*reach)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*lift-t*t*.75f);
                int ink=leaf%3==0 ? 0x52756A : leaf%3==1 ? 0x637D63 : 0x476955;
                for(int j=0;j<14;j++)
                {
                    float t=(j+.3f)/15, span=.53f*Mathf.Sin(Mathf.PI*(t*.82f+.08f));
                    Vector3 a=Mid(t), b=Mid(t+.073f);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Vector3 tip=b+across*(span*sign)+dir*.23f-Vector3.up*(.13f+span*.65f);
                        g.Tri(a,b,tip,Geometry.Paint(ink));
                    }
                }
            }
        }
    }
}
