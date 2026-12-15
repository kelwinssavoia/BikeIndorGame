using UnityEngine;
using static UnityEngine.Mathf;

namespace Trilha
{
    sealed partial class BreuLandscape
    {
        void Landmark(BreuBiome zone,int index)
        {
            if(index<0 || index*Size>road.Length) return;
            if(index%7==2 || index==1) Aerostat(index%2==0 ? -1 : 1);
            if(zone==BreuBiome.Basin && index%5==1) Cooler();
            if(zone==BreuBiome.Salt && index%3==1) Windmill();
            if(zone==BreuBiome.Harbour && index%6==3) Hull();
            if((zone==BreuBiome.City || zone==BreuBiome.Return) && index%5==1) Flyover();
            if((zone==BreuBiome.Viaduct || zone==BreuBiome.Dam) && index%4==1) Tower();
            if(zone==BreuBiome.Ridge && index%5==3) Dish();
            if(zone==BreuBiome.Forest && index%4==2) Greenhouse();
            if(zone==BreuBiome.Mine && index%3==0) Headframe();
        }
        void Aerostat(int side)
        {
            var p=At(side*54,52);
            g.Oval(p,new Vector3(13,8,25),0xA58C6F,18,10);
            for(int i=-2;i<=2;i++){
                float z=9*i;
                float r=Sqrt(1-z*z/625);
                Vector3 Pin(float a)=>p+new Vector3(13.15f*r*Cos(a),8.25f*r*Sin(a),z);
                for(int j=0;j<16;j++) Rod(Pin(j*PI/8),Pin((j+1)*PI/8),.14f,Iron);
                Rod(Pin(-PI*.5f),p+new Vector3(0,-16,z*.44f),.065f,Iron);
            }
            g.Oval(p-Vector3.up*16,new Vector3(2.2f,1.4f,10),Iron);
            Rod(p-Vector3.up*16,p-Vector3.up*75,.11f,Iron);
            for(int i=0;i<9;i++){
                Vector3 Pin(int u,int v)=>p+new Vector3(side*(u*5),-17-7*Sin(u*.349f)-1.7f*v,12*v);
                for(int j=-1;j<1;j++)
                    g.Quad(Pin(i,j),Pin(i+1,j),Pin(i+1,j+1),Pin(i,j+1),i%2==0?0x9C937D:0x948E83);
                Rod(Pin(i,-1),Pin(i,1),.086f,Iron);
            }
        }
        void Cooler()
        {
            for(int k=0;k<2;k++){
                float x=-49-k*39;
                for(int i=0;i<20;i++){
                    Vector3 Pin(int j,int n){
                        float r=10+.15f*(n-6)*(n-6);
                        return At(x+r*Sin(j*PI*.1f),n*6.4f-5,r*Cos(j*PI*.1f));
                    }
                    for(int h=0;h<10;h++)
                        g.Quad(Pin(i,h),Pin(i,h+1),Pin(i+1,h+1),Pin(i+1,h),h==8?Rust:0xAEA798);
                    Rod(Pin(i,10),Pin(i+1,10),.56f,Rail);
                }
            }
        }
        void Windmill()
        {
            var hub=At(31,39);
            Rod(At(31,-9),hub,1.9f,Pale,.84f,12);
            var axle=hub-rot*Vector3.forward*2;
            Rod(hub,axle,1.48f,Rust,.94f);
            float a=R(-.4f,.4f);
            for(int i=0;i<3;i++){
                float t=a+i*PI*2/3;
                var tip=rot*new Vector3(Cos(t),Sin(t),0);
                var side=Vector3.Cross(tip,rot*Vector3.forward);
                Rod(axle,axle+tip*4,.54f,Pale);
                g.Quad(axle+tip*3-side,axle+tip*3+side,axle+tip*22+side*.3f,axle+tip*22,Pale);
                Rod(axle+tip*22,axle+tip*24,.2f,Rust,.12f);
            }
        }
        void Hull()
        {
            var save=rot;rot*=Quaternion.Euler(0,-6,-9);
            Box(27,1,0,12,7,37,0x96482D);
            Box(27,4,0,12.2f,2,37.2f,Iron);
            Box(27,8,10,9,7,13,0xB2A788,5);
            Box(27,14,12,3,6,3,Rust);
            for(int j=0;j<9;j++){
                Box(21,6,j*4-16,.11f,2,.1f,Rail);
                Box(22.7f+(j%2)*5,6,-j*1.8f,3,2.4f,3,j%3==0?Rail:Rust);
            }
            Box(21,7,0,.1f,.11f,34,Iron);
            rot=save;
        }
        void Flyover()
        {
            for(int k=-1;k<=1;k+=2){
                Box(7*k,3.4f,0,1.3f,16,6.6f,0x918F80);
                Box(7*k,10,0,4.5f,3,7.5f,0x878779);
                Box(13*k,12,0,20,2.2f,8,Rail);
                for(int j=0;j<13;j++)
                {
                    Rod(At(3*k,12,j*.6f-3.6f),At(R(.45f,2.8f)*k,R(9,12),j*.6f-3.6f),.057f,Rust);
                    Box(k*(4+j*1.34f),13.63f,-3.9f,.19f,1.22f,.19f,Iron);
                }
                Box(12*k,14.1f,-3.9f,18,.17f,.17f,Iron);
            }
        }
        void Tower()
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box(side*6,15,0,2.45f,46,4.3f,0x857968);
                Box(side*6,38.3f,0,.48f,.52f,.51f,Yellow,6);
                for(int n=-1;n<=1;n+=2)
                for(int j=0;j<8;j++)
                    Rod(At(side*6,36-j*1.36f,0),At(side*(10+j*2),-4,n*(13+j*4)),.12f,Iron);
            }
            Box(0,31,0,12,4,4,Rail);
            Box(0,13,0,12,2.3f,4,Rust);
        }
        void Greenhouse()
        {
            for(int n=0;n<9;n++){
                float z=n*3-12;
                for(int j=0;j<10;j++){
                    Vector3 Arch(int p)=>At(-15+7*Cos(PI*p*.1f),10*Sin(PI*p*.1f)-1,z);
                    Rod(Arch(j),Arch(j+1),.12f,Rust);
                    if(n<8)Rod(Arch(j),Arch(j)+rot*Vector3.forward*3,.066f,Rail);
                }
            }
        }
        void Headframe()
        {
            for(int side=-1;side<=1;side+=2){
                Rod(At(-17+8*side,-5),At(-17+side,25),.57f,Rust);
                Rod(At(-17,-3,side*9),At(-17,25,side),.44f,Rail);
            }
            Box(-17,24,0,7,4,6,0x898478,5);
            Rod(At(-17,28,0),At(-17,28,2),2.4f,Rust,2.4f,16);
        }
        void Dish()
        {
            Rod(At(-24,-9),At(-24,13),2,Rail,1);
            var center=At(-24,13);
            var q=rot*Quaternion.Euler(0,30,-32);
            Vector3 P(float a,float y=0)=>center+q*new Vector3(Cos(a)*11,4+y,Sin(a)*11);
            for(int j=0;j<24;j++){
                g.Tri(center,P(j*PI/12),P((j+1)*PI/12),Geometry.Paint(Pale));
                Rod(center,P(j*PI/12),.1f,Iron);
                if(j%6==0)Rod(P(j*PI/12),center+q*Vector3.up*12,.12f,Rail);
            }
        }
    }
}
