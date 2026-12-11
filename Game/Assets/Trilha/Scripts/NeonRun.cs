using System;

namespace Trilha
{
    public sealed class NeonRun
    {
        public const int Version = 2, GoalSeconds = 10, MissSeconds = 8;
        public const double CountIn = 4 * 60.0 / 110;
        const int TicksPerSecond = 20;
        public readonly NeonTempo Tempo;
        public NeonRun(NeonTempo tempo = null) => Tempo = tempo ?? NeonTempo.Single;

        public double TargetRpm => Tempo.TargetRpm(Time);
        public double MusicBpm { get; private set; }
        public int Score => (int)Math.Floor(points + 1e-7);
        public double Streak => streakTicks / (double)TicksPerSecond;
        public double OffTarget => missedTicks / (double)TicksPerSecond;
        public double InZone => zoneTicks / (double)TicksPerSecond;
        public int BestStreak { get; private set; }
        public int Goals { get; private set; }
        public bool Finished => missedTicks >= MissSeconds * TicksPerSecond;
        public double Distance { get; private set; }
        public double Speed { get; private set; }
        public double Time { get; private set; }
        double points;
        long judgedTicks, zoneTicks;
        int streakTicks, missedTicks;

        public void Advance(double until, float rpm)
        {
            if (until <= Time || Finished) return;
            rpm = Math.Clamp(rpm, 0, Ride.MaxRhythm);
            long due = (long)Math.Floor((until - CountIn) * TicksPerSecond + 1e-8);
            while (judgedTicks < due && !Finished)
            {
                double sampleTime = CountIn + (++judgedTicks - .5) / TicksPerSecond;
                double error = Math.Abs(rpm - Tempo.TargetRpm(sampleTime));
                double accuracy = Math.Max(0, 1 - error / 10);
                points += accuracy * 100 / TicksPerSecond;
                missedTicks = accuracy > 0 ? 0 : missedTicks + 1;
                if (error <= 2)
                {
                    zoneTicks++;
                    streakTicks++;
                    BestStreak = Math.Max(BestStreak, streakTicks / TicksPerSecond);
                    if (streakTicks % (GoalSeconds * TicksPerSecond) == 0)
                    {
                        Goals++;
                        points += 100;
                    }
                }
                else streakTicks = 0;
            }
            if (Finished) until = CountIn + judgedTicks / (double)TicksPerSecond;
            double elapsed=until-Time;
            Move(until,rpm);
            // Filter short sensor fluctuations. A confirmed stop holds the recording immediately.
            MusicBpm = rpm == 0 ? 0 : 2 * rpm + (MusicBpm - 2 * rpm) * Math.Exp(-elapsed / .32);
        }

        public void Move(double until,float rpm)
        {
            double dt = Math.Max(0,until-Time);
            double cruise = Ride.SpeedFor(rpm);
            double decay = Math.Exp(-2.5 * dt);
            Distance += cruise * dt + (Speed - cruise) * (1 - decay) / 2.5;
            Speed = cruise + (Speed - cruise) * decay;
            Time = until;
        }
    }
}
