using System;

namespace Trilha
{
    public sealed class AverageRhythm : MusicLoop
    {
        public const int Rules=7, WindowSeconds=4, Margin=5;
        const int TicksPerSecond=20;
        readonly float[] samples=new float[WindowSeconds*TicksPerSecond];
        int ticks;
        double sum;

        public double Average { get; private set; }
        public int Target { get; private set; }
        public int Minimum => Target-Margin;
        public int Maximum => Target+Margin;
        public bool InRange => Average>=Minimum && Average<=Maximum;
        public int PointsPerSecond => InRange ? 100*Multiplier : -20;
        public bool HasSamples => ticks>0;

        public AverageRhythm(PedalChart chart) : base(chart)
        {
            StartLap();
        }

        protected override void StartLap()
        {
            ticks=0;
            sum=Average=0;
            Target=TargetAt(FirstBeat);
        }

        // Interpolate in musical bars so each change lands on the same phrase at every speed.
        public int TargetAt(double time)
        {
            double bar=Math.Max(0,BeatAt(time)/4);
            int index=SectionIndex(bar);
            var from=chart.sections[index];
            if(index+1==chart.sections.Length) return from.rpm;
            var to=chart.sections[index+1];
            return (int)Math.Round(from.rpm+(to.rpm-from.rpm)*(bar-from.bar)/(to.bar-from.bar));
        }

        public void Advance(double now,float rpm)
        {
            // Sample at fixed intervals of the audio clock. No samples during rest or count-in.
            int due=(int)Math.Floor((Math.Min(now,End)-FirstBeat)*TicksPerSecond+1e-8);
            rpm=Math.Clamp(rpm,0,Ride.MaxRhythm);
            while(ticks<due)
            {
                int slot=ticks%samples.Length;
                if(ticks>=samples.Length) sum-=samples[slot];
                samples[slot]=rpm;
                sum+=rpm;
                ticks++;
                Average=Math.Round(sum/Math.Min(ticks,samples.Length),1);
                Target=TargetAt(FirstBeat+ticks/(double)TicksPerSecond);
                Score=Math.Max(0,Score+PointsPerSecond/TicksPerSecond);
            }
        }
    }
}
