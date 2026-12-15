using UnityEngine;

namespace Trilha
{
    sealed partial class BreuLandscape
    {
        void Signals()
        {
            for(int i=shown;i<trip.Marks.Length;i++)
            {
                var mark=trip.Marks[i];
                Station(mark.At);
                int dir=mark.Side;
                switch(mark.Kind)
                {
                    case BreuEvent.Gap:
                        Box(0,.034f,0,8,.04f,1.2f,0x0D1012);
                        for(int j=-1;j<=1;j+=2)
                            Box(0,.077f,j*.65f,7.95f,.08f,.09f,Yellow,4);
                        for(int x=-3;x<=3;x++){
                            Box(x,.098f,0,.44f,.14f,.4f,Iron);
                            Box(x,.032f,-1.7f,.72f,.04f,.18f,Yellow,4);
                        }
                        break;
                    case BreuEvent.Barrier:
                        Box(-dir*1.55f,.42f,0,5.06f,.84f,.68f,0xAA9B87);
                        Box(-dir*1.55f,1,0,5.06f,.36f,.29f,Iron);
                        for(int j=0;j<7;j++){
                            float x=dir*(.55f-j*.68f);
                            Rod(At(x,.85f,-.18f),At(x+dir*.18f,1,-.18f),.061f,Yellow);
                            Rod(At(x,1.15f,-.18f),At(x+dir*.18f,1,-.18f),.061f,Yellow);
                        }
                        for(int k=0;k<3;k++) Box(dir*(.71f-k*2.26f),1.24f,0,.18f,.16f,.22f,0xFF7C32,6);
                        break;
                    case BreuEvent.Cable:
                        for(int j=-1;j<=1;j+=2){
                            Box(j*4,1.3f,0,.25f,3,.3f,Rust);
                            Rod(At(j*4,2.7f),At(j*2.5f,1.91f),.07f,Iron);
                        }
                        Box(0,1.83f,0,8,.24f,.24f,Iron);
                        for(int j=-8;j<=8;j++) Box(j*.46f,1.83f,-.141f,.23f,.22f,.025f,Yellow,4);
                        break;
                    default:
                        int tint=mark.Kind==BreuEvent.Tape ? 0xFFD063 : 0x5FF3DB;
                        Box(dir*2.48f,.42f,0,.53f,.84f,.45f,Iron);
                        Box(dir*2.48f,.75f,-.24f,.46f,.17f,.08f,tint,6);
                        for(int j=-1;j<=1;j+=2)
                        {
                            Box(dir*2.48f+j*.85f,.94f,0,.06f,1.88f,.08f,tint,6);
                            Box(dir*2.48f+j*.85f,.042f,-2,.08f,.06f,4,tint,4);
                        }
                        break;
                }
            }
            g.Apply(markers);
        }
    }
}
