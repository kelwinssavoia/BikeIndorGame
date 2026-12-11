using UnityEngine;

namespace Trilha
{
    public enum Cue
    {
        Start,
        Shift,
        Takeoff,
        Land,
        Warning,
        Bend,
        Clear,
        Record,
        Stop,
        Tree,
        Impact,
        Pulse,
        Spark,
        Burst
    }

    public sealed class TrailAudio
    {
        readonly AudioSource source, wind, pulse;
        readonly AudioClip[] clips = new AudioClip[(int)Cue.Burst+1];
        public TrailAudio(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            const int rate=22050;
            var air=new float[rate*4];
            var heartbeat=new float[(int)(rate*.86f)];
            var random=new System.Random(391);
            float low=0,high=0;
            for(int i=0;i<air.Length;i++)
            {
                float noise=(float)random.NextDouble()*2-1;
                low += .025f*(noise-low);
                high += .15f*(noise-high);
                float fade=Mathf.Min(1,i/240f,(air.Length-i)/240f);
                air[i]=(.88f*low+.4f*(high-low))*fade;
            }
            for(int i=0;i<heartbeat.Length;i++)
            {
                float t=i/(float)rate;
                float Thump(float phase)
                {
                    if(phase<0 || phase>.25f) return 0;
                    return Mathf.Sin(2*Mathf.PI*(53*phase+1.5f*(1-Mathf.Exp(-phase*20))))*Mathf.Min(1,phase*95)*Mathf.Exp(-phase*20);
                }
                heartbeat[i]=.55f*Thump(t)+.32f*Thump(t-.17f);
            }
            AudioSource Loop(string name,float[] pcm)
            {
                var channel=owner.AddComponent<AudioSource>();
                channel.loop=true; channel.playOnAwake=false; channel.volume=0;
                channel.clip=AudioClip.Create(name,pcm.Length,1,rate,false);
                channel.clip.SetData(pcm,0); channel.Play();
                return channel;
            }
            wind=Loop("Vento no guidão",air);
            pulse=Loop("Pulso da perseguição",heartbeat);
            float[] notes =
            {
                523,
                270,
                510,
                116,
                390,
                330,
                660,
                784,
                185
            };
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == (int)Cue.Record ? .64f : i == (int)Cue.Shift ? .075f : .23f;
                const int hz = 22050;
                int n = (int)(length * hz);
                var samples = new float[n];
                for (int j = 0; j < n; j++)
                {
                    float t = j / (float)hz, note = notes[i];
                    if (i == (int)Cue.Record)
                        note *= t > .36f ? 1.5f : t > .18f ? 1.25f : 1;
                    float envelope = Mathf.Min(1, t * 75) * Mathf.Pow(1 - t / length, 2);
                    samples[j] = Mathf.Sin(t * note * 2 * Mathf.PI) * envelope * .22f;
                }

                clips[i] = AudioClip.Create(((Cue)i).ToString(), n, 1, hz, false);
                clips[i].SetData(samples, 0);
            }
            AudioClip Impact(string name,bool wood)
            {
                int n=(int)(rate*(wood ? .70f : .37f));
                var pcm=new float[n];
                float bass=0;
                for(int i=0;i<n;i++)
                {
                    float t=i/(float)rate;
                    float noise=(float)random.NextDouble()*2-1;
                    bass+=.09f*(noise-bass);
                    float hit=t;
                    float thud=wood ? 0 : Mathf.Exp(-hit*14)*(.48f*Mathf.Sin(hit*(322-120*hit))+.62f*bass);
                    float crack=wood ? Mathf.Exp(-t*7)*Mathf.Pow(Mathf.Abs(Mathf.Cos(t*41)),6)*noise*.55f : 0;
                    pcm[i]=thud+crack;
                }
                var clip=AudioClip.Create(name,n,1,rate,false);
                clip.SetData(pcm,0);
                return clip;
            }
            clips[(int)Cue.Tree]=Impact("Queda de árvore",true);
            clips[(int)Cue.Impact]=Impact("Impacto no solo",false);
            void Arcade(Cue cue, float duration, float start, float sweep, float grit)
            {
                var data = new float[(int)(rate * duration)];
                float rumble = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)rate, a = t / duration;
                    rumble += .24f * ((float)random.NextDouble() * 2 - 1 - rumble);
                    float tone = Mathf.Sin(2 * Mathf.PI * (start + sweep * a * .5f) * t);
                    data[i] = (.16f * tone + grit * rumble) * (1 - a) * (1 - a) * Mathf.Min(t * 160, 1);
                }
                var clip = AudioClip.Create(cue.ToString(), data.Length, 1, rate, false);
                clip.SetData(data, 0);
                clips[(int)cue] = clip;
            }
            Arcade(Cue.Pulse, .19f, 940, -840, .14f);
            Arcade(Cue.Spark, .13f, 390, 890, .54f);
            Arcade(Cue.Burst, .91f, 116, -90, .92f);
        }

        public void Air(bool moving, float speed, float alarm, float dt)
        {
            float flow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,17,speed));
            wind.volume=moving ? Mathf.MoveTowards(wind.volume,.80f*flow,dt*1.6f) : 0;
            wind.pitch=.74f+.65f*flow;
            pulse.volume=moving ? alarm*.44f : 0;
            pulse.pitch=1+alarm*.24f;
        }

        public void Play(Cue cue, bool muted)
        {
            if (!muted)
                source.PlayOneShot(clips[(int)cue]);
        }
    }
}
