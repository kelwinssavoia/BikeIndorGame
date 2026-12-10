using System;

namespace Trilha
{
    // Beat zero follows the four-beat count-in. Each target represents one full turn.
    public sealed class NeonRun
    {
        public const int Version = 1, BeatsPerLevel = 32, LastLevel = 5, MissLimit = 8;
        public const double CountIn = 4 * 60.0 / 110;
        public readonly NeonTempo Tempo;
        public NeonRun(NeonTempo tempo = null) => Tempo = tempo ?? NeonTempo.Single;
        public int CurrentBpm => Tempo.BpmAt((int)Math.Floor(Beat+1e-8));
        public static double TimeAtBeat(int beat) => NeonTempo.Single.TimeAt(beat);

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int Hits { get; private set; }
        public int Goals { get; private set; }
        public int Misses { get; private set; }
        public int Judged { get; private set; }
        public int GoalHits { get; private set; }
        public int RequiredHits => Math.Min(7, 4 + Judged / 24);
        public double LastTurnOffset { get; private set; }
        public string Verdict { get; private set; } = "Prepare a pedalada";
        public double VerdictAt { get; private set; } = -10;
        public bool Finished => Misses >= MissLimit;
        public double Distance { get; private set; }
        public double Speed { get; private set; }
        public double Time { get; private set; }
        public double Beat => Tempo.BeatAt(Time);
        public int Level => (CurrentBpm - 110) / 10;
        double simulatedPhase;
        uint pulseCount;
        int partialTurn;

        public void SyncSensor(PulseStream stream)
        {
            pulseCount=stream.Count;
            partialTurn=0;
        }

        public void ReadTurns(PulseStream stream, int pulsesPerTurn, double now)
        {
            // BIKE1 reports the latest counter every 100 ms. Estimate the contact in
            // the middle of that interval and reconstruct grouped pulses from the period.
            uint count=stream.Count;
            uint delta=unchecked(count-pulseCount);
            pulseCount=count;
            int perTurn=Math.Max(1,pulsesPerTurn);
            if(delta>64) { partialTurn=0; return; }
            for(int i=0;i<(int)delta;i++)
            {
                if(++partialTurn<perTurn) continue;
                partialTurn=0;
                if(stream.PerMinute<=0 || stream.PulseInterval<=0) continue;
                double at=now-.05-(delta-i-1)*stream.PulseInterval;
                if(at>=0) Turn(at,stream.PerMinute / perTurn);
            }
        }

        double Window(int target)
        {
            int bpm = Tempo.BpmAt(target * 2);
            int level = (bpm - 110) / 10;
            return (0.36 - level * .018) * 120 / bpm;
        }

        public void Turn(double at, double rpm)
        {
            if (Finished) return;
            AdvanceJudgments(at);
            if (Finished) return;
            int targetBpm = Tempo.BpmAt(Judged * 2);
            double offset = at - Tempo.TimeAt(Judged * 2);
            double cycle = 120.0 / targetBpm;
            LastTurnOffset = offset - Math.Round(offset / cycle) * cycle;
            double error = Math.Abs(offset);
            if (Math.Abs(rpm - targetBpm / 2.0) <= targetBpm * .10 && error <= Window(Judged))
                Judge(true, error <= Window(Judged) * .45, at);
        }

        void AdvanceJudgments(double until)
        {
            while (!Finished && until > Tempo.TimeAt(Judged * 2) + Window(Judged))
                Judge(false, false, Tempo.TimeAt(Judged * 2) + Window(Judged));
        }

        void Judge(bool hit, bool perfect, double at)
        {
            if (hit)
            {
                Combo++;
                Hits++;
                GoalHits++;
                BestCombo = Math.Max(Combo, BestCombo);
                Misses = 0;
                Score += (perfect ? 100 : 60) * (1 + Math.Min(3, Combo / 8));
                Verdict = perfect ? "Perfeito" : "No ritmo";
            }
            else
            {
                Combo = 0;
                Misses++;
                Verdict = "Fora do tempo";
            }
            int required = RequiredHits;
            Judged++;
            if (Judged % 8 == 0)
            {
                if (GoalHits >= required)
                {
                    Goals++;
                    Score += 300;
                    Verdict = "Objetivo  +300";
                }
                GoalHits = 0;
            }
            VerdictAt = at;
        }

        public void Advance(double until, float rpm, bool simulate)
        {
            if (until <= Time || Finished) return;
            double dt = until - Time;
            if (simulate && rpm > 0)
            {
                double turns = dt * rpm / 60;
                double sum = simulatedPhase + turns;
                for (int i = 1; i <= sum; i++)
                    Turn(Time + (i - simulatedPhase) * 60 / rpm, rpm);
                simulatedPhase = sum - Math.Floor(sum);
            }
            // Give the serial status packet time to arrive before closing a physical target.
            AdvanceJudgments(simulate ? until : until - .16);
            double end = Finished ? Math.Max(Time, Math.Min(until, VerdictAt)) : until;
            dt = Math.Max(0, end - Time);
            // Integrate the speed response analytically so frame rate does not set distance.
            double target = Ride.SpeedFor(rpm);
            double decay = Math.Exp(-2.5 * dt);
            Distance += target * dt + (Speed - target) * (1 - decay) / 2.5;
            Speed = target + (Speed - target) * decay;
            Time = end;
        }
    }
}
