using System;
using System.Collections.Generic;
using UnityEngine;

namespace Trilha
{
    [Serializable]
    public sealed class PedalChart
    {
        public const string SongKey = "pack/01-blue-da-ba-dee";
        [Serializable]
        public sealed class Section
        {
            public string label;
            public int bar;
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

    public sealed class PedalNotes
    {
        public const int Rules=5, MaxStars=6, ErrorLimit=5, RestSeconds=6, FreePoints=25;
        const double Window=.16;
        readonly PedalChart chart;
        readonly float bpm;
        readonly double firstBeat, markerDelay;
        readonly int beats;
        public int Lap { get; private set; } = 1;
        public int Stars => Math.Min(MaxStars,Lap-1);
        public int Multiplier => 1+Stars;
        public double Rate => 1+.04*Stars;
        public double BeatSeconds => 60/(bpm*Rate);
        public double CountIn => 4*BeatSeconds;
        public double LapStart { get; private set; }
        public double FirstNoteBeat => LapStart+CountIn;
        public double RecordingStart => FirstNoteBeat-firstBeat/Rate;
        public double End => FirstNoteBeat+beats*BeatSeconds;
        public double ClipLead => chart.importLeadMs/1000.0;
        public double[] Times { get; private set; }
        public int Next { get; private set; }
        public int Hits { get; private set; }
        public int FreeTurns { get; private set; }
        public int Errors { get; private set; }
        public bool Failed => Errors>=ErrorLimit;
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public string Feedback { get; private set; } = "";
        public double FeedbackAt { get; private set; } = -10;
        double lastPulse=double.NegativeInfinity;
        float rpm;

        public PedalNotes(PedalChart chart,SongTiming timing,int beats,int markerDelayMs=0)
        {
            this.chart=chart;
            bpm=timing.bpm;
            firstBeat=timing.offset;
            this.beats=beats;
            markerDelay=Math.Clamp(markerDelayMs,-300,300)/1000.0;
            BuildLap();
        }

        public double MarkerTime(double playbackTime) => playbackTime-markerDelay;
        public double TimeAtRecordingMs(int ms) => RecordingStart+ms/(1000.0*Rate);
        public double BeatAt(double time) => (time-FirstNoteBeat)/BeatSeconds;
        public bool IsDouble(int i) => i>=0 && i+1<Times.Length && (Times[i+1]-Times[i])*Rate<.44;
        public int FreeSectionCount => chart.freeSections.Length;
        public double FreeStart(int i) => TimeAtRecordingMs(chart.freeSections[i].startMs);
        public double FreeEnd(int i) => TimeAtRecordingMs(chart.freeSections[i].endMs);
        public int FreeAt(double now)
        {
            for(int i=0;i<FreeSectionCount;i++)
                if(now>=FreeStart(i) && now<FreeEnd(i)) return i;
            return -1;
        }

        void BuildLap()
        {
            var ms=new List<int>();
            foreach(var section in chart.sections) ms.AddRange(section.recordingMs);
            foreach(var accents in chart.accents)
                if(accents.stars<=Stars) ms.AddRange(accents.recordingMs);
            ms.Sort();
            Times=ms.ConvertAll(TimeAtRecordingMs).ToArray();
            Next=0;
        }

        public bool CompleteLap(double now)
        {
            if(now<End || Failed) return false;
            Expire(MarkerTime(now));
            if(Failed || Next<Times.Length) return false;
            LapStart=End+RestSeconds;
            Lap++;
            BuildLap();
            Resume();
            Feedback="";
            return true;
        }

        public string SectionAt(double time)
        {
            double bar=BeatAt(time)/4;
            int i=0;
            while(i+1<chart.sections.Length && chart.sections[i+1].bar<=bar) i++;
            return chart.sections[i].label;
        }

        public float Cadence(double now) => now-lastPulse>Math.Max(1.2,90/Math.Max(25,rpm)) ? 0 : rpm;
        public void Resume() { lastPulse=double.NegativeInfinity; rpm=0; }

        public void Expire(double now)
        {
            while(!Failed && Next<Times.Length && now>Times[Next]+Window)
            {
                Feedback="Nota perdida";
                FeedbackAt=Times[Next++]+Window;
                Errors++;
                Combo=0;
            }
        }

        public void Pulse(double time)
        {
            if(Failed || time<LapStart || time>=End || time<=lastPulse+.025) return;
            rpm=time-lastPulse<=3 ? (float)Math.Min(Ride.MaxRhythm,60/(time-lastPulse)) : 0;
            lastPulse=time;
            Expire(time);
            if(Failed) return;
            if(FreeAt(time)>=0)
            {
                FreeTurns++;
                int gain=FreePoints*Multiplier;
                Score+=gain;
                Feedback=$"+{gain}";
                FeedbackAt=time;
                return;
            }
            if(Next>=Times.Length || time<Times[0]-Window) return;
            double error=time-Times[Next];
            FeedbackAt=time;
            if(Math.Abs(error)>Window)
            {
                Feedback="Fora da nota";
                Combo=0;
                return;
            }
            Next++;
            Hits++;
            BestCombo=Math.Max(BestCombo,++Combo);
            bool perfect=Math.Abs(error)<=.075;
            Score+=(perfect ? 100 : 60)*Multiplier;
            Feedback=perfect ? "Perfeito" : error<0 ? "Cedo" : "Tarde";
        }
    }
}
