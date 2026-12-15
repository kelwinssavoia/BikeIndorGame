using System;

namespace Trilha
{
    // Both games follow the same recording clock, regardless of the rider's speed.
    public abstract class MusicLoop
    {
        public const int MaxStars=6, RestSeconds=6;
        protected readonly PedalChart chart;
        public int Lap { get; private set; } = 1;
        public int Stars => Math.Min(MaxStars,Lap-1);
        public int Multiplier => 1+Stars;
        public double Rate => 1+.04*Stars;
        public double BeatSeconds => 60/(chart.bpm*Rate);
        public double CountIn => 4*BeatSeconds;
        public double LapStart { get; private set; }
        public double FirstBeat => LapStart+CountIn;
        public double RecordingStart => FirstBeat-chart.offset/Rate;
        public double End => FirstBeat+chart.beats*BeatSeconds;
        public double ClipLead => chart.importLeadMs/1000.0;
        public int Score { get; protected set; }

        protected MusicLoop(PedalChart chart) => this.chart=chart;

        public double BeatAt(double time) => (time-FirstBeat)/BeatSeconds;

        protected int SectionIndex(double bar)
        {
            int i=0;
            while(i+1<chart.sections.Length && chart.sections[i+1].bar<=bar) i++;
            return i;
        }

        public virtual bool CompleteLap(double now)
        {
            if(now<End) return false;
            LapStart=End+RestSeconds;
            Lap++;
            StartLap();
            return true;
        }

        protected abstract void StartLap();
    }
}
