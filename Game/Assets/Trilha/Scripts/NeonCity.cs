using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Trilha
{
    // Recycle complete city blocks and cars. The rider stays close to the origin.
    public sealed partial class NeonCity
    {
        const int Count = 12;
        const float Length = 24;
        static readonly string[] Facades = {"A","C","D","E","F","H"};
        static readonly int[] Tubes = {0xFF669E,0x53EEEF,0xFFBB63,0xA996FF,0xF478FF,0x79EEC2};
        readonly Transform[] blocks = new Transform[Count], cars = new Transform[10];
        readonly Transform root;
        readonly Material material;
        readonly Geometry g = new Geometry();
        Transform wheel;

        readonly bool byNotes;
        Material sky, previousSky;
        bool previousHdr, previousPost;
        AntialiasingMode previousAA;

        public NeonCity(Transform parent, bool byNotes=false)
        {
            this.byNotes = byNotes;
            root = new GameObject("Avenida dos cassinos").transform;
            root.SetParent(parent,false);
            material = new Material(Resources.Load<Shader>(byNotes ? "Neon/Promenade" : "Neon/CityLights"));
            material.SetTexture("_Marquees",Resources.Load<Texture2D>("Neon/Marquees"));
            if (byNotes)
            {
                sky=new Material(Resources.Load<Shader>("Neon/WaterfrontSky"));
                var panorama=Resources.Load<Texture2D>("Neon/Waterfront");
                sky.SetTexture("_Panorama",panorama);
                Shader.SetGlobalTexture("_WaterfrontReflection",panorama);
                material.SetTexture("_Surfaces",Resources.Load<Texture2D>("Neon/StreetSurfaces"));
                material.SetTexture("_Interiors",Resources.Load<Texture2D>("Neon/Interiors"));
                material.SetTexture("_Pavement",Resources.Load<Texture2D>("Neon/Asphalt"));
                material.SetTexture("_Mask",Resources.Load<Texture2D>("Neon/AsphaltMask"));
                for (int i=0; i<Count; i++) PromenadeBlock(i);
                CreateNightTraffic();
                return;
            }
            Geometry.LoadCityKit();
            for (int i = 0; i < Count; i++) Block(i);
            string[] vehicles = {"car_taxi","car_sedan","car_hatchback"};
            for (int i=0; i<cars.Length; i++)
            {
                var mesh = Geometry.Attach(root,"Trânsito",material,out cars[i]);
                g.Surface=0;
                g.Stamp(vehicles[i%vehicles.Length],Vector3.zero,new Vector3(1.82f,1.44f,4.2f),Quaternion.identity);
                for (int side=-1; side<=1; side+=2)
                {
                    Box(side*.61f,.5f,2.06f,.37f,.14f,.07f,0xFFF3AC,3);
                    Box(side*.61f,.51f,-2.06f,.38f,.12f,.08f,0xFF3866,3);
                }
                g.Apply(mesh);
                cars[i].localRotation = Quaternion.Euler(0,i%2==0?0:180,0);
            }
        }

        public void Show(bool visible,Camera camera)
        {
            root.gameObject.SetActive(visible);
            if(!byNotes) return;
            var lens=camera.GetUniversalAdditionalCameraData();
            if(visible && RenderSettings.skybox!=sky)
            {
                previousSky=RenderSettings.skybox;
                RenderSettings.skybox=sky;
                previousHdr=camera.allowHDR;
                previousAA=lens.antialiasing;
                previousPost=lens.renderPostProcessing;
                camera.allowHDR=true;
                lens.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
                lens.renderPostProcessing=true;
            }
            else if(!visible && RenderSettings.skybox==sky)
            {
                RenderSettings.skybox=previousSky;
                camera.allowHDR=previousHdr;
                lens.antialiasing=previousAA;
                lens.renderPostProcessing=previousPost;
            }
        }

        void Box(float x,float y,float z,float w,float h,float d,int color,byte surface)
        {
            g.Surface=surface;
            Vector3 a=new Vector3(x-w/2,y,z-d/2), b=a+Vector3.right*w, c=b+Vector3.forward*d, e=a+Vector3.forward*d, up=Vector3.up*h;
            g.Quad(a,a+up,b+up,b,color); g.Quad(b,b+up,c+up,c,color);
            g.Quad(c,c+up,e+up,e,color); g.Quad(e,e+up,a+up,a,color);
            g.Quad(a+up,e+up,c+up,b+up,color);
        }

        void Block(int index)
        {
            var mesh=Geometry.Attach(root,"Quadra "+index,material,out blocks[index]);
            g.Surface=1;
            g.Stamp("road_straight",new Vector3(0,-.19f,12),new Vector3(19,.19f,Length),Quaternion.identity);
            // A dedicated strip runs between the two streams of traffic.
            for (int side=-1; side<=1; side+=2)
            {
                Box(side*1.7f,.015f,12,.075f,.016f,Length,0x94DAD9,3);
                Box(side*8.9f,.05f,12,1.2f,.24f,Length,0x7C6C92,0);
                int k=(index+(side+1)*2)%Facades.Length;
                int neon=Tubes[k];
                g.Surface=0;
                g.Stamp("building_"+Facades[k]+"_withoutBase",new Vector3(side*15.8f,0,13),new Vector3(17,9+2*(k%3),12),Quaternion.Euler(0,side*90,0));
                float top=19+((index*7+k*3)%21);
                Box(side*25,0,11,12,top,17,0x262244,2);
                Box(side*25,top,11,12.1f,.18f,17.1f,neon,3);
                Box(side*25,top+.18f,11,9.7f,2.3f,13,0x24213B,2);
                Box(side*25,top+2.48f,11,9.8f,.12f,13.1f,neon,3);
                Box(side*35,0,20,10,top*1.24f,11,0x282544,2);
                // Casino canopy, illuminated fascia and street-facing sign.
                Box(side*12,3.5f,10,6.5f,.7f,15,0x332B58,0);
                Box(side*12,4.1f,10,6.62f,.17f,15.1f,neon,3);
                for(int bay=0;bay<4;bay++)
                {
                    float z=5.9f+bay*3.45f;
                    Box(side*9.76f,.20f,z,.22f,3.14f,3.18f,0x346385,5);
                    Box(side*9.61f,.23f,z,.06f,.07f,3.18f,neon,3);
                    Box(side*9.60f,.26f,z,.07f,3.06f,.045f,0xC4A2AE,0);
                }
                float sx=side*11.7f;
                Box(sx,4.28f,4,.26f,3.4f,.28f,0x77728A,0);
                g.Surface=4;
                g.Billboard(new Vector3(sx,7.7f,3.74f),Vector3.right*3.8f,Vector3.up*1.9f,
                    new Rect(k%2*.5f,(2-k/2)/3f,.5f,1/3f));
                for(int lamp=0;lamp<22;lamp++)
                    Box(side*8.68f,3.73f,2.9f+lamp*.64f,.14f,.12f,.19f,0xFFE4A8,3);
                g.Surface=0;
                g.Stamp("tree_palmDetailedTall",new Vector3(side*7.6f,.08f,8),Vector3.one*(3.4f+k*.10f),Quaternion.Euler(0,k*43,0));
                g.Surface=0;
                g.Stamp("streetlight",new Vector3(side*8.1f,0,20),new Vector3(1.65f,5.9f,.42f),Quaternion.Euler(0,side<0?180:0,0));
                Box(side*7.55f,5.62f,20,.74f,.09f,.34f,0xFFF0CB,3);
            }
            if(index==2 || index==8)
            {
                // An overhead Art Deco gateway, well above the dedicated cycle strip.
                int ink=index==2 ? 0xFFBB76 : 0x88F2ED;
                for(int side=-1;side<=1;side+=2)
                {
                    Box(side*8.35f,.15f,15,.46f,7.1f,.9f,0x493354,0);
                    for(int rib=0;rib<3;rib++)
                    {
                        Vector3 foot=new Vector3(side*(8.36f+rib*.10f),.25f,14.47f);
                        Vector3 corner=new Vector3(foot.x,6.6f+rib*.49f,foot.z);
                        Vector3 peak=new Vector3(0,8.9f+rib*.49f,foot.z);
                        g.Surface=3;
                        g.Beam(foot,corner,.047f,.047f,ink,5);
                        g.Beam(corner,peak,.065f,.065f,ink,5);
                    }
                }
                g.Surface=3;
                g.Oval(new Vector3(0,9.43f,14.42f),new Vector3(.48f,.86f,.17f),0xFFF1B2,4,4);
            }
            g.Apply(mesh);
            if(index==3) Wheel(blocks[index]);
        }

        void Wheel(Transform block)
        {
            var mesh=Geometry.Attach(block,"Roda panorâmica",material,out wheel);
            wheel.localPosition=new Vector3(-24,19,18);
            for(int i=0;i<32;i++)
            {
                Vector3 Rim(int j) => Quaternion.Euler(0,0,j*360f/32)*Vector3.up*16;
                var a=Rim(i); var b=Rim(i+1);
                g.Surface=3;
                g.Beam(a,b,.18f,.18f,Tubes[i%6],6);
                if(i%2==0)
                {
                    g.Beam(Vector3.zero,a,.07f,.09f,0xC998FF,4);
                    g.Oval(a,new Vector3(.6f,.46f,.42f),0xFFBA74,6,4);
                }
            }
            g.Apply(mesh);
        }

        public void Draw(NeonRun run, Camera camera, double beat)
        {
            double distance=run.Distance;
            float period=Count*Length;
            if(byNotes) Shader.SetGlobalFloat("_PromenadeDistance",(float)(distance%period));
            for(int i=0;i<blocks.Length;i++)
                blocks[i].localPosition=Vector3.forward*(Mathf.Repeat((float)(i*Length-distance%period)+2*Length,period)-2*Length);
            for(int i=0;i<cars.Length;i++)
            {
                bool outgoing=i%2==0;
                // Cars on each lane share displacement, so their cyclic headways stay constant.
                double travel=run.Time*(outgoing ? 10.6 : -9.4)-distance;
                float start = byNotes ? TrafficStart[i] : 14+i*26;
                float z=Mathf.Repeat(start+(float)(travel%250)+16,250)-16;
                cars[i].localPosition=new Vector3(outgoing ? (byNotes ? 3.65f : 4.85f) : (byNotes ? -4.1f : -4.85f),.015f,z);
            }
            if (wheel) wheel.localRotation=Quaternion.Euler(0,0,(float)(run.Time*2%360));
            Shader.SetGlobalFloat("_NeonBeat",1-(float)(beat-System.Math.Floor(beat)));
            camera.fieldOfView=57+Mathf.Clamp((float)run.Speed*.65f,0,9);
            var eye=byNotes ? new Vector3(.97f,1.60f,-3.95f) : new Vector3(.66f,2.12f,-5.35f);
            if (byNotes)
            {
                camera.fieldOfView=55+Mathf.Clamp((float)run.Speed*.28f,0,4);
                camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(.12f,1.58f,10)-eye));
                return;
            }
            camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(0,1.95f,10)-eye));
        }

        public void LightNight()
        {
            Shader.SetGlobalVector("_TrailSun",new Vector4(-.4f,.5f,-.76f,0));
            Shader.SetGlobalVector("_TrailSunColor",new Vector4(.9f,.64f,.77f,1));
            Shader.SetGlobalVector("_TrailAmbient",new Vector4(.66f,.70f,.91f,1));
            Shader.SetGlobalVector("_TrailHorizon",byNotes ? new Vector4(.24f,.31f,.39f,1) : new Vector4(.23f,.106f,.31f,1));
            Shader.SetGlobalVector("_TrailZenith",byNotes ? new Vector4(.028f,.068f,.13f,1) : new Vector4(.036f,.037f,.13f,1));
            Shader.SetGlobalVector("_TrailClimate",new Vector4(0,1,.008f,0));
            Shader.SetGlobalFloat("_TrailAlarm",0);
        }
    }
}
