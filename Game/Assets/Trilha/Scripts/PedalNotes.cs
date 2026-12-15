using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trilha
{
    [Serializable]
    public sealed class PedalChart
    {
        // Keep the identifier already used by Blue in local rankings.
        public const string MusicKey="723A06D0C9032DF5292FFE20";
        public const string Recording="Neon/Faixas/01-blue-da-ba-dee";
        public string title;
        public float bpm, offset;
        public int beats;
        [Serializable]
        public sealed class Section
        {
            public string label;
            public int bar, rpm;
            public int[] recordingMs;
        }
        [Serializable]
        public sealed class Accents
        {
            public int stars;
            public int[] recordingMs;
        }
        [Serializable]
        public sealed class FreeSection
        {
            public int startMs, endMs;
        }
        public int importLeadMs;
        public Section[] sections;
        public Accents[] accents;
        public FreeSection[] freeSections;

        public static PedalChart Load() => JsonUtility.FromJson<PedalChart>(Resources.Load<TextAsset>("Neon/BlueNotes").text);
    }

    public sealed class PedalNotes : MusicLoop
    {
        public const int Rules=6, FreePoints=25;
        const double Window=.16;
        readonly double markerDelay;
        public double[] Times { get; private set; }
        public int Next { get; private set; }
        public int Hits { get; private set; }
        public int FreeTurns { get; private set; }
        public int LastGain { get; private set; }
        public double GainAt { get; private set; } = double.NegativeInfinity;
        double lastPulse=double.NegativeInfinity;
        float rpm;

        public PedalNotes(PedalChart chart,int markerDelayMs=0) : base(chart)
        {
            markerDelay=Math.Clamp(markerDelayMs,-300,300)/1000.0;
            StartLap();
        }

        public double MarkerTime(double playbackTime) => playbackTime-markerDelay;
        public double TimeAtRecordingMs(int ms) => RecordingStart+ms/(1000.0*Rate);
        // Keep consecutive beats linked even when the attacks stray a few ms from the grid.
        public bool IsLinked(int i) => i>=0 && i+1<Times.Length && Times[i+1]-Times[i]<=BeatSeconds+.02/Rate;
        public int FreeSectionCount => chart.freeSections.Length;
        public double FreeStart(int i) => TimeAtRecordingMs(chart.freeSections[i].startMs);
        public double FreeEnd(int i) => TimeAtRecordingMs(chart.freeSections[i].endMs);
        public int FreeAt(double now)
        {
            for(int i=0;i<FreeSectionCount;i++)
                if(now>=FreeStart(i) && now<FreeEnd(i)) return i;
            return -1;
        }

        protected override void StartLap()
        {
            var ms=new List<int>();
            foreach(var section in chart.sections) ms.AddRange(section.recordingMs);
            foreach(var accents in chart.accents)
                if(accents.stars<=Stars) ms.AddRange(accents.recordingMs);
            ms.Sort();
            Times=ms.ConvertAll(TimeAtRecordingMs).ToArray();
            Next=0;
            Resume();
            GainAt=double.NegativeInfinity;
        }

        public override bool CompleteLap(double now)
        {
            if(now<End) return false;
            Expire(MarkerTime(now));
            return Next==Times.Length && base.CompleteLap(now);
        }

        public string SectionAt(double time) => chart.sections[SectionIndex(BeatAt(time)/4)].label;

        public float Cadence(double now) => now-lastPulse>Math.Max(1.2,90/Math.Max(25,rpm)) ? 0 : rpm;
        public void Resume() { lastPulse=double.NegativeInfinity; rpm=0; }

        public void Expire(double now)
        {
            while(Next<Times.Length && now>Times[Next]+Window) Next++;
        }

        void Award(int points,double time)
        {
            LastGain=points*Multiplier;
            Score+=LastGain;
            GainAt=time;
        }

        public void Pulse(double time)
        {
            if(time<LapStart || time>=End || time<=lastPulse+.025) return;
            rpm=time-lastPulse<=3 ? (float)Math.Min(Ride.MaxRhythm,60/(time-lastPulse)) : 0;
            lastPulse=time;
            Expire(time);
            if(FreeAt(time)>=0)
            {
                FreeTurns++;
                Award(FreePoints,time);
                return;
            }
            if(Next>=Times.Length) return;
            double distance=Math.Abs(time-Times[Next]);
            if(distance>Window) return;
            Next++;
            Hits++;
            Award(distance<=.075 ? 100 : 60,time);
        }
    }
}
