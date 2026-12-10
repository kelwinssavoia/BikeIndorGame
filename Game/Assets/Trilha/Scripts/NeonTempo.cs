using System;

namespace Trilha
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class NeonTempo
    {
        public static readonly NeonTempo Single = new NeonTempo(false);
        public static readonly NeonTempo Sequence = new NeonTempo(true);
        readonly bool sequence;
        NeonTempo(bool sequence) => this.sequence = sequence;

        public double TargetRpm(double time)
        {
            double elapsed = Math.Max(0, time - NeonRun.CountIn);
            double ramp = sequence ? 100 - Math.Abs(elapsed % 200 - 100) : Math.Min(elapsed, 100);
            return 55 + ramp / 4;
        }
    }
}
