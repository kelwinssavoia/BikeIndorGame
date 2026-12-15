using UnityEngine;

namespace Trilha
{
    public sealed class RaceBike
    {
        public readonly int Number;
        public readonly RiderCharacter Character;
        public string Name => Number == 0 ? "Você" : Character.ToString();
        public readonly int Dye;
        public float Distance, Side, Speed, Yaw, Lean, Rpm, Finish;
        internal float Previous;
        public bool Drafting, Braking;
        public bool OnShoulder => Mathf.Abs(Side) > CoastCircuit.Edge;
        public int Place { get; internal set; }

        internal RaceBike(int id, RiderCharacter character, int dye, float distance, float side)
        {
            Number = id;
            Character = character;
            Dye = dye;
            Distance = distance;
            Side = side;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoastRace
    {
        public const int Version = 2;
        static readonly string[] originalTitles = { "Estreante", "Esporte", "Elite" };
        static readonly (string title, int rpm, int goal, float cornerGrip)[] levels =
        {
            ("Fácil",    60, 3, 5.1f),
            ("Médio",    78, 2, 6.1f),
            ("Difícil",  94, 1, 7.2f),
            ("Elite",   106, 1, 8.4f),
            ("Expert",  120, 1, 9.6f)
        };
        public static int LevelCount => levels.Length;
        public static string Title(int level, int version = Version) =>
            version == 1 ? originalTitles[level] : levels[level].title;
        public static int Goal(int level) => levels[level].goal;
        public static int Pace(int level) => levels[level].rpm;

        public readonly CoastCircuit Track;
        public readonly int Level, Laps, Total;
        public readonly RaceBike[] Field;
        public RaceBike Player => Field[0];
        public Stage State { get; private set; } = Stage.Ready;
        public float Countdown { get; private set; } = 3;
        public float Clock { get; private set; }
        public float LapStart { get; private set; }
        public float BestLap { get; private set; }
        public int Lap { get; private set; } = 1;
        public int Pauses { get; private set; }
        public string Reason { get; private set; }
        public bool Qualified => State == Stage.Finished && Player.Place <= Goal(Level);

        public CoastRace(CoastCircuit track, int level, RiderCharacter player = RiderCharacter.Davi)
        {
            int first = RiderCatalog.Index(player);
            RiderCharacter Pilot(int offset) => RiderCatalog.All[(first + offset) % RiderCatalog.All.Length].Character;
            Field = new RaceBike[]
            {
                new(0, player, 0, 0, 0), new(1, Pilot(1), 2, 1.2f, -2.6f),
                new(2, Pilot(2), 3, 2, 1.95f), new(3, Pilot(3), 6, 4.3f, -.65f),
                new(4, Pilot(4), 1, 5.4f, 3.12f), new(5, Pilot(5), 4, 7.5f, -2.35f)
            };
            Track = track;
            Level = Mathf.Clamp(level, 0, LevelCount - 1);
            Laps = Level + 1;
            Total = track.Length * Laps;
            Rank();
        }

        public void Pause(string reason)
        {
            if (State != Stage.Ready && State != Stage.Riding) return;
            Reason = reason;
            State = Stage.Paused;
            Pauses++;
        }

        public void Resume()
        {
            if (State != Stage.Paused) return;
            State = Stage.Ready;
            Countdown = 3;
        }

        public void Tick(float dt, float rpm, float steering, float brake)
        {
            if (State == Stage.Ready)
            {
                Player.Rpm = rpm;
                Countdown = Mathf.Max(0, Countdown - dt);
                if (Countdown == 0) State = Stage.Riding;
                return;
            }
            if (State != Stage.Riding) return;
            foreach (var bike in Field)
            {
                if (bike.Finish > 0) continue;
                float turn = Track.Bend(bike.Distance);
                if (bike == Player)
                {
                    bike.Rpm = rpm;
                    bike.Drafting = InSlipstream(bike);
                    Drive(bike, dt, turn, steering, brake);
                }
                else Pilot(bike, dt, turn);

                bike.Previous = bike.Distance;
                bike.Distance += dt * bike.Speed * Mathf.Cos(bike.Yaw) / (1 - bike.Side * turn);
            }
            SeparateBikes();
            // Resolve contact before timing the crossing, including close sprints.
            foreach (var bike in Field)
            {
                if (bike.Finish > 0) continue;
                float before = bike.Previous;
                float advance = bike.Distance - before;
                if (bike == Player && bike.Distance >= Lap * Track.Length)
                {
                    float split = Clock + dt * (Lap * Track.Length - before) / advance;
                    float lapTime = split - LapStart;
                    if (BestLap == 0 || lapTime < BestLap) BestLap = lapTime;
                    LapStart = split;
                    if (Lap < Laps) Lap++;
                }
                if (bike.Distance >= Total)
                {
                    bike.Finish = Clock + dt * (Total - before) / advance;
                    bike.Distance = Total;
                }
            }
            Rank();
            Clock += dt;
            if (Player.Finish > 0)
            {
                Clock = Player.Finish;
                State = Stage.Finished;
            }
        }

        bool InSlipstream(RaceBike bike)
        {
            foreach (var other in Field)
            {
                if (other == bike || other.Finish > 0 || other.Speed < 2) continue;
                float gap = Track.Gap(bike.Distance, other.Distance);
                if (gap > 1.9f && gap < 8 && Mathf.Abs(bike.Side - other.Side) < .96f) return true;
            }
            return false;
        }

        // Air resistance limits the gain from very high cadence for every rider.
        // Keep the measured RPM intact for the HUD and the pedalling animation.
        static float RaceSpeed(float rpm)
        {
            const float dragStart = 110, maxGain = 20;
            if (rpm <= dragStart) return Ride.SpeedFor(rpm);
            float excess = Mathf.Min(rpm, Ride.MaxRhythm) - dragStart;
            return Ride.SpeedFor(dragStart + maxGain * excess / (maxGain + excess));
        }

        void Drive(RaceBike bike, float dt, float turn, float steer, float brake)
        {
            brake = Mathf.Clamp01(brake);
            bike.Braking = brake > .1f;
            float target = RaceSpeed(bike.Rpm) * (1 - brake);
            if (bike.Drafting) target *= 1.08f;
            if (bike.OnShoulder) target = Mathf.Min(2.9f, target * .46f);
            float rate = target > bike.Speed ? 3.8f : 3 + 9 * brake + (bike.OnShoulder ? 5 : 0);
            bike.Speed = Mathf.MoveTowards(bike.Speed, target, rate * dt);

            // Steering controls a heading, never a lateral destination. Curvature
            // carries the bike wide unless the rider steers into the corner.
            float yaw = .54f * Mathf.Clamp(steer, -1, 1);
            bike.Yaw += ((yaw - bike.Yaw) * 4 - turn * bike.Speed * .88f) * dt;
            bike.Yaw = Mathf.Clamp(bike.Yaw, -.65f, .65f);
            bike.Side += bike.Speed * Mathf.Sin(bike.Yaw) * dt;
            if (Mathf.Abs(bike.Side) >= CoastCircuit.Limit)
            {
                bike.Side = Mathf.Sign(bike.Side) * CoastCircuit.Limit;
                bike.Yaw = 0;
            }
            bike.Lean = -Mathf.Clamp(steer * bike.Speed * 2.1f + turn * bike.Speed * bike.Speed * 2, -29, 29);
        }

        void Pilot(RaceBike bike, float dt, float turn)
        {
            int id = bike.Number;
            float s = bike.Distance;
            float corner = Track.Bend(s + 6);
            float skill = Level / (LevelCount - 1f);
            float line = 1.95f * Mathf.Sin(.035f * s + id * 2.3f) + .85f * Mathf.Cos(.084f * s + id);
            line = line * (1 - .5f * skill) + Mathf.Clamp(corner * (48 + 30 * skill), -2.7f, 2.7f);
            float pace = Pace(Level) + (id - 3) * 2.15f + 4 * Mathf.Sin(Clock * .33f + id * 1.7f);
            if (Total - s < 64) pace += 5 + id;
            float speedLimit = Mathf.Sqrt(levels[Level].cornerGrip / Mathf.Max(.01f, Mathf.Abs(corner)));
            foreach (var other in Field)
            {
                if (other == bike || other.Finish > 0) continue;
                float gap = Track.Gap(s, other.Distance);
                // Allow time to steer around a much slower or stationary bike.
                float approach = Mathf.Max(8, 5 + bike.Speed - other.Speed);
                if (gap < -1.9f || gap > approach) continue;
                float dx = bike.Side - other.Side;
                if (Mathf.Abs(dx) > 2) continue;
                // Commit to the open side of the wheel ahead and ease off if boxed in.
                float sign = Mathf.Abs(dx) > .08f ? Mathf.Sign(dx) : (id > other.Number ? 1 : -1);
                if (Mathf.Abs(other.Side + sign * 1.55f) > 4.6f) sign = -sign;
                float safe = other.Side + sign * 1.6f;
                if ((line - safe) * sign < 0)
                    line = Mathf.Lerp(line, safe, Mathf.InverseLerp(approach, 3.4f, gap));
                if (gap > 0 && gap < 3.1f && Mathf.Abs(dx) < 1.03f)
                {
                    speedLimit = Mathf.Min(speedLimit, other.Speed + Mathf.Max(0, gap - 2.3f));
                    // At a standstill steering alone cannot move the bike sideways.
                    if (bike.Speed < 1) bike.Side = Mathf.MoveTowards(bike.Side, safe, dt);
                }
            }
            float correction = Mathf.Clamp(line, -4.28f, 4.28f) - bike.Side;
            float steering = (correction * .22f - bike.Yaw * .62f + turn * bike.Speed * .22f) / .54f;
            bike.Rpm = Mathf.Min(pace, speedLimit / Ride.SpeedFor(1));
            Drive(bike, dt, turn, steering, 0);
        }

        void SeparateBikes()
        {
            for (int i = 0; i < Field.Length; i++)
            for (int j = i + 1; j < Field.Length; j++)
            {
                var a = Field[i];
                var b = Field[j];
                if (a.Finish > 0 || b.Finish > 0) continue;
                float gap = Track.Gap(a.Distance, b.Distance);
                float dx = a.Side - b.Side;
                if (Mathf.Abs(gap) >= 2.12f || Mathf.Abs(dx) >= 1.04f) continue;
                if (Mathf.Abs(gap) > 1.65f && Mathf.Abs(dx) < .8f)
                {
                    var rear = gap > 0 ? a : b;
                    var front = gap > 0 ? b : a;
                    rear.Distance = Mathf.Max(rear.Previous, rear.Distance - (2.12f - Mathf.Abs(gap)));
                    rear.Speed = Mathf.Min(rear.Speed, front.Speed);
                }
                else
                {
                    float push = (1.04f - Mathf.Abs(dx)) * .5f * Mathf.Sign(dx);
                    a.Side = Mathf.Clamp(a.Side + push, -CoastCircuit.Limit, CoastCircuit.Limit);
                    b.Side = Mathf.Clamp(b.Side - push, -CoastCircuit.Limit, CoastCircuit.Limit);
                }
            }
        }

        void Rank()
        {
            foreach (var bike in Field)
            {
                bike.Place = 1;
                foreach (var other in Field)
                    if (other.Distance > bike.Distance || other.Distance == bike.Distance &&
                        (other.Finish < bike.Finish || other.Finish == bike.Finish && other.Number < bike.Number))
                        bike.Place++;
            }
        }
    }
}
