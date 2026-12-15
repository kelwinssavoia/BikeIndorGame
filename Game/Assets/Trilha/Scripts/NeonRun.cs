using System;

namespace Trilha
{
    public sealed class NeonRun
    {
        public double Distance { get; private set; }
        public double Speed { get; private set; }
        public double Time { get; private set; }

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
