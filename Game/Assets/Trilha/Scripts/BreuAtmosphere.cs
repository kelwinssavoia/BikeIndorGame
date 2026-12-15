using UnityEngine;
using static UnityEngine.Mathf;

namespace Trilha
{
    sealed class BreuAtmosphere
    {
        readonly Material sky;
        Material previous;
        readonly AudioSource low, rain, thunder;
        readonly ParticleSystem drops;
        readonly AudioClip bolt;
        readonly Geometry discharge=new Geometry();
        readonly Mesh filament;
        readonly Transform lightning;
        readonly System.Random rng=new System.Random(73);
        float now, strike, next, azimuth, seed, delay;
        public float Rain {get; private set;}
        public float Clock=>now;
        public float Flash {get; private set;}
        const int Rate=22050;
        public BreuAtmosphere(GameObject parent)
        {
            sky=new Material(Resources.Load<Shader>("Breu/Storm"));
            sky.SetTexture("_Sky",Resources.Load<Texture2D>("Breu/Front"));
            filament=Geometry.Attach(parent.transform,"Descarga",new Material(Resources.Load<Shader>("Breu/Arc")),out lightning);
            lightning.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            filament.MarkDynamic();
            var obj=new GameObject("Aguaceiro");
            obj.transform.SetParent(parent.transform,false);
            drops=obj.AddComponent<ParticleSystem>();
            drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var p=drops.main;
            p.startLifetime=.7f; p.startSize=.024f; p.startSpeed=0; p.maxParticles=2600;
            p.simulationSpace=ParticleSystemSimulationSpace.World;
            var velocity=drops.velocityOverLifetime;
            velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.y=-20;velocity.x=-4;velocity.z=1.5f;
            var shape=drops.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(29,6,29);
            var r=obj.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;
            r.sharedMaterial=new Material(Resources.Load<Shader>("TrailRain"));r.velocityScale=.028f;r.lengthScale=1.4f;
            AudioSource Loop(AudioClip clip){
                var a=parent.AddComponent<AudioSource>();a.playOnAwake=false;a.loop=true;a.volume=0;a.clip=clip;return a;
            }
            low=Loop(Score(16,0));rain=Loop(Score(5,1));bolt=Score(4,2);
            thunder=parent.AddComponent<AudioSource>();thunder.playOnAwake=false;
        }
        AudioClip Score(int seconds,int style)
        {
            int count=seconds*Rate;
            var clip=AudioClip.Create("Breu "+style,count,1,Rate,false);
            var data=new float[count];
            float bass=0,air=0;
            float[] notes={146.83f,220,293.66f,329.63f,261.63f,196,164.81f,110};
            for(int i=0;i<count;i++)
            {
                float t=i/(float)Rate, u=t%2;
                float white=2*(float)rng.NextDouble()-1;
                bass+=.019f*(white-bass);air+=.21f*(white-air);
                float Tone(float f)=>Sin(PI*2*f*t);
                if(style==0){
                    float chord=.18f*Tone(55)+.13f*Tone(55.19f)+.082f*Tone(82.41f)+.08f*Tone(110.09f);
                    float note=notes[(int)t/2];
                    data[i]=chord*(.46f+.12f*Tone(.25f))+.085f*Tone(note)*Exp(-u*1.6f)*Min(1,u*8)
                        +.057f*Tone(note*2.001f)*Exp(-u*3)*Min(1,u*24)+.07f*bass;
                }else if(style==1) data[i]=.19f*white+.62f*air+.7f*bass;
                else data[i]=.32f*white*Exp(-t*23)+.3f*air*Exp(-t*6)+
                    (2.5f*bass+.1f*Tone(34.1f))*(.74f+.25f*Tone(1.5f))*Exp(-t*.87f);
                data[i]*=Min(1,Min(i/(style==2?16f:600f),(count-i)/800f));
            }
            clip.SetData(data,0);return clip;
        }
        public void Begin()
        {
            previous=RenderSettings.skybox;RenderSettings.skybox=sky;
            Shader.SetGlobalFloat("_BreuDust",1);
            low.Play();rain.Play();drops.Play();Reset();
        }
        public void Reset()
        {
            now=0;next=4.8f;strike=-20;delay=-1;
            drops.Clear();thunder.Stop();
            lightning.gameObject.SetActive(false);
        }
        public void CloseFront() => next=now;

        void Strike(BreuTrip trip, Camera cam, float storm)
        {
            float at=trip.distance+(trip.failed?11:Lerp(96,25,storm));
            int side=rng.Next(2)==0 ? 1 : -1;
            Vector3 p=trip.Road.Point(at,side*(trip.failed?2.8f:5.4f));
            Vector3 across=cam.transform.right;
            float width=trip.failed?.64f:Lerp(3,1,storm);
            void Thread(Vector3 a, int count, float w, float spread)
            {
                for(int i=0;i<count;i++){
                    float dx=(float)rng.NextDouble()*2-1;
                    var b=a+Vector3.up*(spread==0?1.46f:.85f)+across*(dx*1.03f+spread);
                    discharge.Billboard((a+b)*.5f,across*w,(b-a)*.517f,new Rect(0,0,1,1));
                    if(spread==0 && i%9==4)Thread(b,8,w*.39f,dx>0?1:-1);
                    a=b;
                }
            }
            Thread(p,75,width,0);
            discharge.Apply(filament);
        }
        public void Leave()
        {
            RenderSettings.skybox=previous;Shader.SetGlobalFloat("_BreuDust",0);
            low.Stop();rain.Stop();thunder.Stop();drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        public void Draw(BreuTrip trip,Cyclist rider,Camera camera,float dt,float dawn,bool muted,bool calm)
        {
            now+=dt;
            var road=trip.Road;
            // Use the same section boundaries as the tunnel shell.
            bool tunnel=road.Underground(Floor(trip.distance/48)*48+24);
            float f=trip.Front;
            float darkness= (tunnel || BreuMap.Night(trip.link)) ? .994f : .06f+.36f*f;
            if(!tunnel && road.Zone==BreuBiome.City) darkness=.79f;
            if(!tunnel && road.Zone==BreuBiome.Forest) darkness=.91f;
            bool shelter=dawn>=0;
            if(shelter) darkness=Lerp(.87f,0,dawn);
            float storm=SmoothStep(0,1,InverseLerp(.42f,1,f));
            if(now>=next)
            {
                strike=now; delay=now+Lerp(1.8f,.22f,storm);
                next=now+Lerp(11,3,storm)+(float)rng.NextDouble()*3;
                azimuth=camera.transform.eulerAngles.y*Deg2Rad+((float)rng.NextDouble()-.5f)*1.1f;
                seed=(float)rng.NextDouble()*84;
                if(!tunnel && !calm && !shelter) Strike(trip,camera,storm);
            }
            float elapsed=now-strike;
            Flash=tunnel || calm || shelter ? 0 : (.35f+.38f*storm)*Exp(-elapsed*4.8f);
            lightning.gameObject.SetActive(Flash>.018f);
            if(delay>=0 && now>=delay){
                if(!muted&&!shelter)thunder.PlayOneShot(bolt,(.32f+.55f*storm)*(tunnel?.32f:1));
                delay=-1;
            }
            thunder.mute=muted || dt==0;
            Rain=tunnel ? 0 : Clamp01((road.Zone==BreuBiome.Salt?.02f:.17f)+.45f*f+.41f*storm);
            if(shelter) Rain=(1-dawn)*.84f;
            var lamp=rider.LampPosition;
            var direction=(road.Point(trip.distance+12,trip.side*.71f,-.12f)-lamp).normalized;
            Shader.SetGlobalVector("_LampPosition",lamp);
            Shader.SetGlobalVector("_LampForward",direction);
            var light=(road.Face(road.Length*.22f)*new Vector3(.49f,.32f,1)).normalized;
            light.y=Max(light.y,.18f);light.Normalize();
            RenderSettings.sun.transform.rotation=Quaternion.LookRotation(-light);
            RenderSettings.sun.shadowStrength=.92f;
            bool blueHour=road.Zone==BreuBiome.City||road.Zone==BreuBiome.Forest||road.Zone==BreuBiome.Harbour;
            var amber=Vector3.Lerp(new Vector3(1,.74f,.46f),new Vector3(.61f,.76f,.92f),blueHour?.92f:Rain);
            var strength=amber*((1-darkness)*(1-.5f*Rain));
            var horizon=Vector3.Lerp(new Vector3(.95f,.71f,.47f),new Vector3(.40f,.54f,.64f),blueHour?.85f:Rain);
            horizon=horizon*(1-darkness)+new Vector3(.35f,.51f,.76f)*Flash;
            Shader.SetGlobalVector("_TrailSun",light);
            Shader.SetGlobalVector("_BreuSun",strength);
            Shader.SetGlobalVector("_TrailHorizon",horizon);
            Shader.SetGlobalVector("_TrailSunColor",strength*.9f+Vector3.one*(Flash+.065f));
            Shader.SetGlobalVector("_TrailAmbient",new Vector3(.52f,.61f,.71f)*(1-darkness*.88f+Flash));
            Shader.SetGlobalVector("_BreuStorm",new Vector4(darkness,Flash,azimuth,seed));
            Shader.SetGlobalVector("_TrailClimate",new Vector4(Rain,darkness,.0077f+.007f*Rain,trip.lamp?1:0));
            Shader.SetGlobalVector("_TrailClock",new Vector4(trip.distance,now,0,0));
            drops.transform.position=camera.transform.position+Vector3.up*9+camera.transform.forward*11;
            var emission=drops.emission;emission.rateOverTime=Rain*3350;
            if(dt>0&&!drops.isPlaying)drops.Play();
            if(dt==0&&!drops.isPaused)drops.Pause();
            rain.volume=muted||dt==0 ? 0 : Rain*.32f;
            low.volume=muted||dt==0 ? 0 : .55f+.26f*storm;
            low.pitch=shelter?.84f+dawn*.31f:.97f+storm*.12f;
        }
    }
}
