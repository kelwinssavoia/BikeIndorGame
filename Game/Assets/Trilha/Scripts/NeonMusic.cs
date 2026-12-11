using System;
using UnityEngine;

namespace Trilha
{
    public sealed class NeonMusic
    {
        readonly AudioSource[] voices=new AudioSource[2];
        readonly AudioClip countIn;
        NeonSet set;
        double origin, resumePosition, switchAt;
        int current, firstBeat;
        NeonSet.Track track;
        bool running, playing, counting;
        public double Position => running ? Math.Max(resumePosition, AudioSettings.dspTime-origin) : resumePosition;
        public double TimeOfInput(double hostTime) =>
            AudioSettings.dspTime-origin+hostTime-Time.realtimeSinceStartupAsDouble;
        public double Beat { get; private set; }
        public double AudibleBpm => counting ? 110 : playing ? voices[current].pitch*track.Song.Timing.bpm : 0;

        public NeonMusic(GameObject owner)
        {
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
            var pcm=new float[(int)Math.Ceiling(NeonRun.CountIn*rate)];
            for(int beat=0;beat<4;beat++)
            {
                int start=(int)Math.Round(beat*NeonRun.CountIn*rate/4);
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

        public void Select(NeonSet selection)
        {
            Stop();
            foreach(var voice in voices) voice.clip=null;
            set=selection;
        }

        public void StartAt(double position, double beat, bool muted)
        {
            Stop();
            resumePosition=position;
            Beat=beat;
            origin=AudioSettings.dspTime+.08-position;
            running=true;
            foreach(var voice in voices) voice.mute=muted;
            counting=position<NeonRun.CountIn;
            if(counting)
            {
                var voice=voices[current];
                voice.clip=countIn;
                voice.pitch=1;
                voice.timeSamples=(int)(position*countIn.frequency);
                voice.PlayScheduled(origin+position);
            }
        }

        // Both the original recording and the hit windows start from the same DSP deadline.
        public void StartNotes(double position, PedalNotes notes, bool muted)
        {
            Stop();
            resumePosition=position;
            double start=AudioSettings.dspTime+.08;
            origin=start-position;
            running=true;
            foreach(var voice in voices) voice.mute=muted;
            ScheduleNoteLap(position,notes);
        }

        public void ScheduleNoteLap(double position,PedalNotes notes)
        {
            var song=set.At(0,out _);
            if(position<notes.FirstNoteBeat)
            {
                var click=voices[0];
                click.clip=countIn;
                click.pitch=(float)(NeonRun.CountIn/notes.CountIn);
                click.timeSamples=Math.Clamp((int)(Math.Max(0,position-notes.LapStart)*click.pitch*countIn.frequency),0,countIn.samples-1);
                click.PlayScheduled(origin+Math.Max(position,notes.LapStart));
                click.SetScheduledEndTime(origin+notes.FirstNoteBeat);
            }
            var music=voices[1];
            music.clip=song.Clip;
            music.pitch=(float)notes.Rate;
            // Play the importer padding during preroll. A source reused after a scheduled
            // end can reset an initial nonzero seek before its next scheduled start.
            double clipStart=notes.RecordingStart-notes.ClipLead/notes.Rate;
            double offset=Math.Max(0,position-clipStart)*notes.Rate;
            music.timeSamples=Math.Clamp((int)Math.Round(offset*music.clip.frequency),0,music.clip.samples-1);
            music.PlayScheduled(origin+Math.Max(position,clipStart));
            music.SetScheduledEndTime(origin+notes.End);
        }

        void SetTrack(AudioSource voice, double beat, double bpm)
        {
            int whole=(int)Math.Floor(beat);
            var selected=set.At(whole,out int local);
            voice.clip=selected.Clip;
            voice.pitch=Pitch(bpm,selected);
            double seconds=selected.Song.Timing.offset+(local+beat-whole)*60/selected.Song.Timing.bpm;
            voice.timeSamples=Math.Clamp((int)Math.Round(seconds*voice.clip.frequency),0,voice.clip.samples-1);
        }

        static float Pitch(double bpm, NeonSet.Track song) => (float)Math.Min(3,bpm/song.Song.Timing.bpm);

        void BeginTrack(double beat,double bpm)
        {
            int whole=(int)Math.Floor(beat);
            track=set.At(whole,out int local);
            firstBeat=whole-local;
            SetTrack(voices[current],beat,bpm);
            voices[current].Play();
            playing=true;
        }

        public void Update(double bpm)
        {
            if(!running) return;
            double now=AudioSettings.dspTime;
            if(now<origin+resumePosition) return;
            if(counting)
            {
                Beat=(Position-NeonRun.CountIn)*110/60;
                if(Beat<0) return;
                Beat=0;
                voices[current].Stop();
                counting=false;
            }
            if(switchAt>0 && now>=switchAt)
            {
                current=1-current;
                firstBeat+=track.Beats;
                track=set.At(firstBeat,out _);
                switchAt=0;
                Beat=firstBeat;
            }
            var voice=voices[current];
            if(playing)
            {
                double seconds=(double)voice.timeSamples/track.Clip.frequency;
                double local=(seconds-track.Song.Timing.offset)*track.Song.Timing.bpm/60;
                Beat=Math.Max(Beat,firstBeat+Math.Clamp(local,0,track.Beats));
            }
            if(bpm<=0)
            {
                if(playing)
                {
                    foreach(var source in voices) source.Stop();
                    playing=false;
                    switchAt=0;
                }
                return;
            }
            if(!playing) BeginTrack(Beat,bpm);
            voice.pitch=Pitch(bpm,track);
            int end=firstBeat+track.Beats;
            double remaining=(end-Beat)*60/(voice.pitch*track.Song.Timing.bpm);
            if(switchAt==0 && remaining>.24 && voice.isPlaying) return;
            var next=voices[1-current];
            double deadline=now+Math.Max(.005,remaining);
            if(switchAt==0)
            {
                // Schedule the cut in DSP time so recordings with different native BPMs join on a beat.
                if(!voice.isPlaying) deadline=now+.005;
                SetTrack(next,end,bpm);
                next.PlayScheduled(deadline);
                voice.SetScheduledEndTime(deadline);
                switchAt=deadline;
            }
            else
            {
                next.pitch=Pitch(bpm,set.At(end,out _));
                if(Math.Abs(switchAt-deadline)>.015 && switchAt-now>.04)
                {
                    next.SetScheduledStartTime(deadline);
                    voice.SetScheduledEndTime(deadline);
                    switchAt=deadline;
                }
            }
        }

        public void Stop()
        {
            resumePosition=Position;
            running=playing=counting=false;
            switchAt=0;
            foreach(var voice in voices) voice.Stop();
        }
    }
}
