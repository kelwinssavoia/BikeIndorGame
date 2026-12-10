using System;

namespace Trilha
{
    // Each row lasts 32 musical beats. The single-track chart holds the final row;
    // the playlist repeats its entire wave, including the slower sections.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class NeonTempo
    {
        public static readonly NeonTempo Single = new NeonTempo(false,110,120,130,140,150,160);
        public static readonly NeonTempo Sequence = new NeonTempo(true,110,130,150,130,110,140,160,130);
        readonly int[] bpms;
        readonly double[] starts;
        readonly bool repeat;
        const int Size = NeonRun.BeatsPerLevel;

        NeonTempo(bool repeat, params int[] bpms)
        {
            this.repeat=repeat;
            this.bpms=bpms;
            starts=new double[bpms.Length+1];
            for(int i=0;i<bpms.Length;i++) starts[i+1]=starts[i]+Size*60.0/bpms[i];
        }

        int Row(int block) => repeat ? block%bpms.Length : Math.Min(block,bpms.Length-1);
        public int BpmAt(int beat) => bpms[Row(Math.Max(0,beat)/Size)];

        public double TimeAt(int beat)
        {
            if(beat<0) return NeonRun.CountIn+beat*60.0/bpms[0];
            int block=beat/Size, row=Row(block);
            double before=repeat ? (block/bpms.Length)*starts[bpms.Length] : (block-row)*Size*60.0/bpms[row];
            return NeonRun.CountIn+before+starts[row]+beat%Size*60.0/bpms[row];
        }

        public double BeatAt(double time)
        {
            double elapsed=time-NeonRun.CountIn;
            double baseBeat=0;
            if(repeat && elapsed>=starts[bpms.Length])
            {
                double cycles=Math.Floor(elapsed/starts[bpms.Length]);
                elapsed-=cycles*starts[bpms.Length];
                baseBeat=cycles*bpms.Length*Size;
            }
            int row=0;
            while(row<bpms.Length-1 && elapsed>=starts[row+1]) row++;
            return baseBeat+row*Size+(elapsed-starts[row])*bpms[row]/60.0;
        }
    }
}
