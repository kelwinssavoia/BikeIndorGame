using System;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Trilha
{
    // A narrow streaming strip follows the selected alignment. Each block owns its
    // terrain, structures and props. Seed by chainage so revisits keep their silhouette.
    sealed partial class BreuLandscape
    {
        const int Blocks=12, Size=48;
        const int Rust=0xA56643, Rail=0x536062, Pale=0xCABDA6, Iron=0x3B4142, Yellow=0xE69B35;
        readonly Geometry g=new Geometry();
        readonly Transform root;
        readonly Material paint;
        readonly Mesh[] sections=new Mesh[Blocks];
        readonly Transform[] cars=new Transform[Blocks];
        readonly Material[] carPaint=new Material[3];
        readonly string[] models={"Pickup","Hatch","Sedan"};
        readonly int[] slots=new int[Blocks];
        readonly Mesh markers;
        int shown=-1;
        BreuTrip trip;
        BreuRoad road;
        System.Random rng;
        Vector3 origin;
        Quaternion rot;
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        Vector3 At(float x,float y,float z=0)=>origin+rot*new Vector3(x,y,z);
        void Station(float s) { origin=road.Center(s); rot=road.Face(s); }
        public BreuLandscape(Transform root)
        {
            this.root=root;
            paint=new Material(Resources.Load<Shader>("Breu/Ruin"));
            paint.SetTexture("_Crack",Resources.Load<Texture2D>("Breu/cracked_concrete_diff_2k"));
            paint.SetTexture("_Pits",Resources.Load<Texture2D>("Breu/cracked_concrete_nor_gl_2k"));
            paint.SetTexture("_Wall",Resources.Load<Texture2D>("Breu/cracked_concrete_wall_diff_2k"));
            paint.SetTexture("_Tar",Resources.Load<Texture2D>("Neon/Asphalt"));
            for(int i=0;i<Blocks;i++)
            {
                sections[i]=Geometry.Attach(root,"Estrada "+i,paint,out _);
                sections[i].MarkDynamic();
                if(i%2==1) continue;
                int model=(i/2)%models.Length;
                if(!carPaint[model]){
                    carPaint[model]=new Material(Resources.Load<Shader>("SerraFinish"));
                    NightMaterials.Bind(carPaint[model],"Neon/Orla/"+models[model]);
                }
                cars[i]=new GameObject("Carro abandonado").transform;
                cars[i].SetParent(root,false);
                var car=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Neon/Orla/"+models[model]),cars[i],false);
                car.GetComponentInChildren<MeshRenderer>().sharedMaterial=carPaint[model];
            }
            markers=Geometry.Attach(root,"Balizas",paint,out _);
            markers.MarkDynamic();
        }

        public void Show(BreuTrip scene)
        {
            if(trip!=scene)
            {
                trip=scene; road=scene.Road; shown=-1;
                for(int i=0;i<Blocks;i++) slots[i]=int.MinValue;
            }
            int first=Mathf.FloorToInt(scene.distance/Size)-2;
            for(int k=first;k<first+Blocks;k++)
            {
                int slot=(k+Blocks)%Blocks;
                if(slots[slot]==k) continue;
                slots[slot]=k;
                Build(k,slot);
            }
            int firstMark=scene.next;
            if(firstMark>0 && scene.distance-scene.Marks[firstMark-1].At<6 && !scene.Marks[firstMark-1].Pickup)
                firstMark--;
            if(shown!=firstMark) { shown=firstMark; Signals(); }
        }

        void Box(float x,float y,float z,float w,float h,float d,int tint,byte surface=0)
        {
            g.Surface=surface;
            Vector3 a=At(x-w*.5f,y-h*.5f,z-d*.5f),r=rot*right*w,u=rot*up*h,f=rot*forward*d;
            g.Quad(a,a+u,a+r+u,a+r,tint);
            g.Quad(a+r,a+r+u,a+r+u+f,a+r+f,tint);
            g.Quad(a+r+f,a+r+u+f,a+u+f,a+f,tint);
            g.Quad(a+f,a+u+f,a+u,a,tint);
            g.Quad(a+u,a+u+f,a+u+f+r,a+u+r,tint);
            g.Quad(a,a+r,a+r+f,a+f,tint);
            g.Surface=0;
        }
        void Rod(Vector3 a,Vector3 b,float radius,int color=Rail,float end=-1,int sides=5) =>
            g.Beam(a,b,radius,end<0?radius:end,color,sides);

        void Build(int index,int slot)
        {
            rng=new System.Random(unchecked(8593*index+539*trip.link+13));
            float start=index*Size, mid=start+Size*.5f;
            bool tunnel=road.Underground(mid);
            var zone=road.Zone;
            bool bridge=!tunnel && (zone==BreuBiome.Viaduct || zone==BreuBiome.Dam);
            bool water=bridge || zone==BreuBiome.Harbour || zone==BreuBiome.Salt;
            bool urban=zone==BreuBiome.City || zone==BreuBiome.Return;
            for(int i=0;i<Size;i+=2)
            {
                float a=start+i,b=a+2;
                var p=road.Center(a);var q=road.Center(b);
                var qa=road.Face(a);var qb=road.Face(b);
                Vector3 A(float x,float h)=>p+qa*new Vector3(x,h,0);
                Vector3 B(float x,float h)=>q+qb*new Vector3(x,h,0);
                g.Road(A(-4,0),B(-4,0),B(4,0),A(4,0),-4,-4,4,4,a,b);
                for(int side=-1;side<=1;side+=2)
                {
                    float margin=4*side;
                    g.Surface=2;
                    g.Quad(A(margin,0),B(margin,0),B(margin+side*1.1f,-.1f),A(margin+side*1.1f,-.1f),0x887966);
                    if(tunnel)
                    {
                        g.Surface=0;
                        Vector3 a0=A(5*side,-.3f),b0=B(5*side,-.3f);
                        for(int j=0;j<=6;j++)
                        {
                            float angle=j*.2617994f;
                            float x=5*side*Mathf.Cos(angle),y=2.65f+4.2f*Mathf.Sin(angle);
                            g.Quad(a0,b0,B(x,y),A(x,y),0x656765);
                            a0=A(x,y);b0=B(x,y);
                        }
                        continue;
                    }
                    if(bridge || water && side>0)
                    {
                        g.Surface=3;
                        g.Quad(A(3.7f*side,-4),B(3.7f*side,-4),B(46*side,-4),A(46*side,-4),0x527078);
                        g.Quad(A(46*side,-4),B(46*side,-4),B(130*side,-4),A(130*side,-4),0x527078);
                        g.Surface=0;
                        g.Quad(A(margin,-.05f),B(margin,-.05f),B(margin,-4.4f),A(margin,-4.4f),Iron);
                        continue;
                    }
                    if(i%4!=0) continue;
                    float h0=-.13f,h1=h0,x0=5;
                    Vector3 C(float x,float h)=>road.Point(a+4,x,h);
                    for(int j=0;j<6;j++)
                    {
                        float x= j switch { 0=>8,1=>13,2=>20,3=>31,4=>46,_=>72 };
                        float Height(float s) => -.13f+Mathf.InverseLerp(6,35,x)*
                            ((Mathf.PerlinNoise(s*.018f+421,x*.054f+side*17)-.38f)*(urban?10:28)
                            + (zone==BreuBiome.Ridge || zone==BreuBiome.Mine ? side<0?15:-14:0));
                        float u=Height(a),v=Height(a+4);
                        g.Quad(A(x0*side,h0),C(x0*side,h1),C(x*side,v),A(x*side,u),zone==BreuBiome.Forest?0x576342:0x897762);
                        x0=x; h0=u;h1=v;
                    }
                }
            }
            g.Surface=0;
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<6;j++)
                {
                    float s=start+8*j;
                    Station(s);
                    if(bridge||tunnel||zone==BreuBiome.Ridge||index%3==1)
                    {
                        for(int h=0;h<2;h++){
                            float y=.49f+.34f*h;
                            g.Quad(At(side*4.18f,y),At(side*4.18f,y+.14f),road.Point(s+8,side*4.18f,y+.14f),road.Point(s+8,side*4.18f,y),h==0?Rail:0x9A9381);
                        }
                        Box(side*4.22f,.39f,0,.13f,1.26f,.17f,Iron);
                    }
                    else Box(side*4.13f,.32f,0,.13f,.88f,.13f,0x7D7D6F);
                    Box(side*4.13f,.71f,-.118f,.14f,.13f,.03f,side>0?0xFFBF65:0xE7F0D6,4);
                    if(tunnel)
                    {
                        Box(4.83f*side,1.7f,0,.33f,3.6f,.37f,Iron);
                        Rod(At(side*4.83f,3.5f),At(side*2.8f,6.02f),.22f,Iron);
                        Rod(At(side*2.8f,6.02f),At(0,6.7f),.22f,Iron);
                        Rod(At(side*4.41f,3),road.Point(s+8,side*4.41f,3),.12f,Rust);
                        if(j%3==1) Box(side*4.45f,1.35f,.2f,.13f,.2f,1.9f,Yellow);
                    }
                    else if(bridge)
                    {
                        Rod(At(4.9f*side,0),road.Point(s+8,4.9f*side,9),.16f,Rust);
                        Rod(At(4.9f*side,9),road.Point(s+8,4.9f*side,9),.23f,Iron);
                        Box(4.9f*side,3.2f,0,.48f,12,.55f,Rail);
                        if(side<0&&j%2==0) Box(0,9,0,10.4f,.63f,.66f,Iron);
                    }
                    else
                    {
                        Scatter(side,zone);
                        if((side<0 || !water) && (zone==BreuBiome.Forest || zone==BreuBiome.Ridge || R(0,1)<.27f)) Tree(side*R(6.8f,12),R(4,13));
                    }
                }
                if(!tunnel)
                {
                    Station(mid);
                    Skyline(side,zone,index);
                    if(!bridge && (side<0 || !water))
                    {
                        if(urban || zone==BreuBiome.Basin && side>0 && index%3!=1) Block(side*R(19,25),R(14,urban?69:29),17,20);
                        else if(zone==BreuBiome.Harbour || zone==BreuBiome.Salt || zone==BreuBiome.Basin) Tanks(side);
                        else if(zone==BreuBiome.Forest || zone==BreuBiome.Ridge)
                        {
                            for(int i=0;i<18;i++){
                                Station(start+R(0,48));
                                Tree(side*R(11,28),R(10,23));
                            }
                        }
                    }
                }
            }
            Station(mid);
            if(!tunnel && !bridge)
            {
                if(index%3==0 || urban) Streetlight(-1);
                if(index%4==1 || index==0 || zone==BreuBiome.Salt && index%2==0) Pylon(water?-1:1,index);
                if(zone==BreuBiome.Harbour && index%3==2) Crane();
                if(index%6==2 || zone==BreuBiome.Mine && index%3==0) Gantry();
            }
            if(!tunnel) Landmark(zone,index);
            if(cars[slot]){
                bool abandoned=!tunnel&&!bridge&&zone!=BreuBiome.Forest&&zone!=BreuBiome.Ridge;
                cars[slot].gameObject.SetActive(abandoned);
                if(abandoned)
                {
                    float s=start+R(11,31);
                    cars[slot].SetPositionAndRotation(road.Point(s,index%4==2&&!water?5.45f:-5.6f,-.21f),
                        road.Face(s)*Quaternion.Euler(R(-6,6),(index%3==0?180:0)+R(-24,24),R(-11,10)));
                }
            }
            if(start<=road.Length && start+Size>road.Length) Haven(road.Length);
            if(start==0) Haven(-18);
            g.Apply(sections[slot]);
        }

        void Scatter(int side,BreuBiome zone)
        {
            for(int n=0;n<9;n++)
            {
                float x=side*R(3.6f,5.2f),z=R(-4,4),w=R(.025f,.21f);
                g.Oval(At(x,-.02f,z),new Vector3(w,w*.57f,w*1.46f),n%2==0?0x534F47:0x806F5E,4,2);
            }
            for(int i=0;i<13;i++)
            {
                var p=At(side*R(4.35f,7),-.16f,R(-4,4));
                float h=R(.18f,zone==BreuBiome.Forest?1.15f:.76f);
                for(int j=0;j<7;j++)
                {
                    var d=new Vector3(R(-.31f,.31f),h*R(.5f,1.2f),R(-.31f,.31f));
                    g.Tri(p,p+rot*right*.065f,p+d,Geometry.Paint(j%2==0?0xAC935A:0x717351));
                }
            }
        }

        void Tree(float x,float size)
        {
            var b=At(x,-1.3f); var t=b+new Vector3(R(-1,1),size,R(-1,1));
            Rod(b+Vector3.down*20,b,size*.052f,0x453A30,size*.029f);
            Rod(b,t,size*.029f,0x453A30,.036f);
            for(int j=0;j<7;j++){
                var stem=Lerp(b,t,R(.32f,.91f));
                var fork=stem+new Vector3(R(-.23f,.23f),R(.09f,.29f),R(-.19f,.19f))*size;
                Rod(stem,fork,size*.009f,0x413E35,.02f,4);
                Rod(fork,fork+new Vector3(R(-.13f,.13f),.14f,R(-.13f,.13f))*size,.038f,0x504634,.009f,3);
                if(road.Zone==BreuBiome.Forest && j%2==0) g.Oval(fork,new Vector3(.18f,.115f,.16f)*size,0x344838,6,3);
            }
        }

        void Block(float x,float h,float w,float d)
        {
            float z=R(-5,5);
            Box(x,h*.5f-8,z,w,h+16,d,0x9E9A88,5);
            for(int j=0;j<4;j++)
            {
                float xo=x+(j-1.5f)*w*.24f;
                Box(xo,h-.45f,z,w*.24f,R(.5f,6),d*R(.53f,.93f),0x918878,5);
                Box(xo,h+R(1,3),z,.13f,R(4,11),.13f,Rust);
            }
            for(int i=0;i<5;i++)
            {
                Box(x,h*.5f,z-d*.503f+i*d*.25f,w+.36f,h,.24f,Rail);
                if(i%2==0) Box(x+(i-2)*w*.247f,h*.5f,z,.26f,h,d+.4f,0x847462);
            }
            for(int i=0;i<h/3.6f;i++) if(rng.Next(3)>0)
                Box(x,i*3.6f,z,w+.6f,.23f,d+.7f,0x85837A);
        }
        void Skyline(int side,BreuBiome zone,int index)
        {
            for(int j=0;j<5;j++){
                float x=side*R(60,139),z=R(-22,22);
                float h=R(15,zone==BreuBiome.City?126:62);
                if(zone==BreuBiome.City||zone==BreuBiome.Basin||zone==BreuBiome.Return||zone==BreuBiome.Harbour)
                {
                    var q=rot;
                    rot*=Quaternion.Euler(0,R(-22,22),R(-8,8));
                    Box(x,h*.5f-15,z,R(12,26),h+30,R(9,29),0x887D76,5);
                    rot=q;
                }
                else if(zone!=BreuBiome.Salt && zone!=BreuBiome.Viaduct){
                    g.Surface=2;
                    g.Oval(At(x,-20,z),new Vector3(48,h+23,49),0x736653,8,5);
                    g.Surface=0;
                }
            }
        }
        void Tanks(int side)
        {
            for(int i=0;i<2;i++){
                float x=side*(15+9*i),h=R(9,19);
                Rod(At(x,-4),At(x,h),4,0x989483,4,15);
                Rod(At(x,h),At(x,h+1.8f),4,Rust,.7f,15);
                for(int j=0;j<3;j++) Rod(At(x,h-j*2.25f),At(x,h-j*2.25f-.24f),4.09f,Iron,4.09f,15);
                Rod(At(x,h+2),At(x,h+4.5f),.35f,Rail);
                Rod(At(x,h+4.5f),At(x-10*side,h+4.5f),.35f,Rail);
            }
        }
        void Streetlight(int side)
        {
            var a=At(side*5.4f,-.2f); var b=At(side*5.1f,7.2f);
            Rod(a,b,.13f,Iron,.074f);
            Rod(b,At(side*2.9f,7.75f),.075f,Iron);
            Box(2.66f*side,7.7f,0,1,.17f,.4f,Iron);
            Box(2.66f*side,7.58f,0,.92f,.07f,.38f,Pale,4);
        }
        void Pylon(int side,int index)
        {
            float x=side*12;
            for(int k=-1;k<=1;k+=2)
            {
                for(int l=-1;l<=1;l+=2){
                    float W(float y)=>Mathf.Max(.75f,3.6f-y*.14f);
                    Rod(At(x+3.6f*k,-11,l*3.6f),At(x+3.6f*k,-2,l*3.6f),.32f,Iron,.22f);
                    Rod(At(x+3.6f*k,-2,l*3.6f),At(x+.7f*k,28,l*.7f),.22f,Iron,.11f);
                    for(int j=0;j<7;j++)
                    {
                        float h=4*j;
                        var b=At(x+k*W(h),h,l*W(h));
                        Rod(b,At(x-k*W(h+4),h+4,l*W(h+4)),.076f,Iron);
                        Rod(b,At(x+k*W(h+4),h+4,-l*W(h+4)),.067f,Iron);
                        Rod(b,At(x-k*W(h),h,l*W(h)),.084f,Iron);
                    }
                }
                for(int j=0;j<3;j++)
                {
                    float h=17+j*5,w=7-j;
                    Rod(At(x,h),At(x+w*k,h),.24f,Rail);
                    Rod(At(x,h+2.5f),At(x+w*k,h),.095f,Iron);
                    var tip=At(x+w*k,h-1);
                    Rod(At(x+w*k,h),tip,.18f,Iron);
                    var p=tip;
                    for(int u=1;u<=12;u++){
                        float t=u/12f;
                        var q=tip+rot*forward*t*26+rot*right*(side*6*t)+down*((h+12)*t-3*Mathf.Sin(t*Mathf.PI));
                        Rod(p,q,.032f,Iron,-1,3);p=q;
                    }
                }
            }
        }
        void Crane()
        {
            Box(19,8,0,2,31,2,Yellow);
            Box(18,24,0,6,3,4,Rust);
            Box(19,27,10,1.35f,1,37,Yellow);
            Rod(At(19,27,-6),At(19,34,1),.23f,Rust);
            Rod(At(19,34,1),At(19,27,27),.13f,Iron);
            Rod(At(19,27,23),At(19,4,23),.08f,Iron);
            Box(19,2,23,3,3,6,Rust);
        }
        void Gantry()
        {
            for(int k=-1;k<=1;k+=2) Box(5*k,3.2f,0,.31f,7.5f,.36f,Iron);
            Box(0,6.1f,0,10.4f,.33f,.35f,Rust);
            Box(1,6.45f,-.34f,5,1.66f,.18f,0x234243);
            for(int i=0;i<3;i++){
                float x=-.5f+1.4f*i;
                Rod(At(x-.34f,6.1f,-.46f),At(x,6.85f,-.46f),.09f,Pale);
                Rod(At(x+.34f,6.1f,-.46f),At(x,6.85f,-.46f),.09f,Pale);
            }
        }
        void Haven(float s)
        {
            Station(s);
            for(int k=-1;k<=1;k+=2){
                Box(9*k,3,0,10,8,11,0x8E8976);
                Box(3.95f*k,2.1f,-5.64f,.17f,4.2f,.23f,0x83FFDE,6);
                for(int j=0;j<6;j++) Box(k*8,5.5f-j*.68f,-5.6f,6,.24f,.2f,Iron);
                Rod(At(6*k,7),At(6*k,17),.14f,Rail);
                Box(6*k,17,0,.3f,.3f,.3f,Yellow,6);
            }
            Box(0,6,0,10,3.45f,11,Iron);
            Box(0,4.43f,-5.6f,8,.16f,.14f,0x8CFFCA,6);
            Box(0,2.1f,5.5f,8,4.6f,.4f,Rail);
            for(int k=-3;k<=3;k++) Box(k,2.2f,5.2f,.13f,4.4f,.25f,Iron);
        }
    }
}
