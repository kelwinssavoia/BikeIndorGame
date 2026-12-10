using System;
using UnityEngine;

namespace Trilha
{
    public sealed class NeonMusic
    {
        readonly AudioSource[] voices=new AudioSource[2];
        readonly AudioClip boulevard, boulevardLoop;
        NeonSet set;
        double origin, pendingStart, pendingEnd, resumePosition;
        int pendingVoice;
        bool running;
        public double Position => Math.Max(resumePosition, AudioSettings.dspTime-origin);

        public NeonMusic(GameObject owner)
        {
            boulevard=Resources.Load<AudioClip>("Neon/Boulevard");
            boulevardLoop=Resources.Load<AudioClip>("Neon/BoulevardLoop");
            for(int i=0;i<voices.Length;i++)
            {
                voices[i]=owner.AddComponent<AudioSource>();
                voices[i].playOnAwake=false;
                voices[i].volume=.78f;
            }
        }

        public void Select(NeonSet selection)
        {
            Stop();
            foreach(var voice in voices) voice.clip=null;
            set=selection;
        }

        public void StartAt(double position,bool muted)
        {
            Stop();
            double start=AudioSettings.dspTime+.15;
            origin=start-position;
            resumePosition=position;
            running=true;
            foreach(var voice in voices) voice.mute=muted;
            if(set==null)
            {
                var intro=voices[0]; var loop=voices[1];
                intro.clip=boulevard; loop.clip=boulevardLoop;
                intro.pitch=loop.pitch=1;
                intro.loop=false; loop.loop=true;
                double boundary=(double)boulevard.samples/boulevard.frequency;
                if(position<boundary)
                {
                    intro.timeSamples=(int)(position*boulevard.frequency);
                    intro.PlayScheduled(start);
                    loop.timeSamples=0;
                    loop.PlayScheduled(origin+boundary);
                }
                else
                {
                    loop.timeSamples=(int)((position-boundary)*boulevardLoop.frequency%boulevardLoop.samples);
                    loop.PlayScheduled(start);
                }
                return;
            }
            pendingVoice=1;
            pendingStart=Schedule(voices[0],position);
            pendingEnd=Schedule(voices[1],pendingStart);
        }

        // Split playback only at a tempo boundary or the end of a song. The same
        // beat-to-DSP conversion drives scoring and both scheduled audio sources.
        double Schedule(AudioSource voice,double position)
        {
            double end, offset;
            voice.loop=false;
            if(position<NeonRun.CountIn)
            {
                voice.clip=boulevard; voice.pitch=1;
                offset=position;
                end=NeonRun.CountIn;
            }
            else
            {
                double beat=set.Tempo.BeatAt(position);
                int whole=Math.Max(0,(int)Math.Floor(beat+1e-8));
                var track=set.At(whole,out int local);
                int bpm=set.Tempo.BpmAt(whole);
                voice.clip=track.Clip;
                voice.pitch=bpm/track.Song.Timing.bpm;
                offset=track.Song.Timing.offset+(local+Math.Max(0,beat-whole))*60/track.Song.Timing.bpm;
                int remaining=Math.Min(NeonRun.BeatsPerLevel-whole%NeonRun.BeatsPerLevel,track.Beats-local);
                end=set.Tempo.TimeAt(whole+remaining);
            }
            voice.timeSamples=Math.Clamp((int)Math.Round(offset*voice.clip.frequency),0,voice.clip.samples-1);
            voice.PlayScheduled(origin+position);
            voice.SetScheduledEndTime(origin+end);
            return end;
        }

        public void Update()
        {
            if(!running || set==null || AudioSettings.dspTime<origin+pendingStart) return;
            pendingVoice=1-pendingVoice;
            pendingStart=pendingEnd;
            pendingEnd=Schedule(voices[pendingVoice],pendingStart);
        }

        public void Stop()
        {
            running=false;
            foreach(var voice in voices) voice.Stop();
        }
    }
}
