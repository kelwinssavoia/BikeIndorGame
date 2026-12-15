using System;
using UnityEngine;

namespace Trilha
{
    public sealed class NeonMusic
    {
        readonly AudioSource[] voices=new AudioSource[2];
        const double ClickDuration=4*60.0/110;
        readonly AudioClip countIn, recording;
        double origin, resumePosition;
        bool running;
        public double Position => running ? Math.Max(resumePosition, AudioSettings.dspTime-origin) : resumePosition;
        public double TimeOfInput(double hostTime) =>
            AudioSettings.dspTime-origin+hostTime-Time.realtimeSinceStartupAsDouble;

        public NeonMusic(GameObject owner)
        {
            recording=Resources.Load<AudioClip>(PedalChart.Recording);
            countIn=CountInClick();
            for(int i=0;i<voices.Length;i++)
            {
                voices[i]=owner.AddComponent<AudioSource>();
                voices[i].playOnAwake=false;
                voices[i].volume=.78f;
            }
        }

        static AudioClip CountInClick()
        {
            const int rate=24000;
            var pcm=new float[(int)Math.Ceiling(ClickDuration*rate)];
            for(int beat=0;beat<4;beat++)
            {
                int start=(int)Math.Round(beat*ClickDuration*rate/4);
                double frequency=beat==3 ? 1200 : 800;
                for(int i=0;i<rate/16;i++)
                {
                    double t=i/(double)rate;
                    pcm[start+i]=(float)(.30*Math.Sin(2*Math.PI*frequency*t)*Math.Min(1,t*700)*Math.Exp(-t*75));
                }
            }
            var clip=AudioClip.Create("Contagem inicial",pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            return clip;
        }

        // Both the original recording and the game start from the same DSP deadline.
        public void StartLoop(double position, MusicLoop loop, bool muted)
        {
            Stop();
            resumePosition=position;
            double start=AudioSettings.dspTime+.08;
            origin=start-position;
            running=true;
            foreach(var voice in voices) voice.mute=muted;
            ScheduleLap(position,loop);
        }

        public void ScheduleLap(double position,MusicLoop loop)
        {
            if(position<loop.FirstBeat)
            {
                var click=voices[0];
                click.clip=countIn;
                click.pitch=(float)(ClickDuration/loop.CountIn);
                click.timeSamples=Math.Clamp((int)(Math.Max(0,position-loop.LapStart)*click.pitch*countIn.frequency),0,countIn.samples-1);
                click.PlayScheduled(origin+Math.Max(position,loop.LapStart));
                click.SetScheduledEndTime(origin+loop.FirstBeat);
            }
            var music=voices[1];
            music.clip=recording;
            music.pitch=(float)loop.Rate;
            // Play the importer padding during preroll. A source reused after a scheduled
            // end can reset an initial nonzero seek before its next scheduled start.
            double clipStart=loop.RecordingStart-loop.ClipLead/loop.Rate;
            double offset=Math.Max(0,position-clipStart)*loop.Rate;
            music.timeSamples=Math.Clamp((int)Math.Round(offset*music.clip.frequency),0,music.clip.samples-1);
            music.PlayScheduled(origin+Math.Max(position,clipStart));
            music.SetScheduledEndTime(origin+loop.End);
        }

        public void Stop()
        {
            resumePosition=Position;
            running=false;
            foreach(var voice in voices) voice.Stop();
        }
    }
}
