using UnityEngine;

namespace Trilha
{
    public enum Stage
    {
        Ready,
        Riding,
        Paused,
        Rest,
        Finished
    }

    public enum FallCause
    {
        None, Pit, Log, Rocks, Bridge, Ramp, Corner, Jaguar, Ambush, Snake, Deer, Bird, Bees, Tree
    }

    public sealed class Ride
    {
        public readonly Course Course;
        public AdventureRun Story => Course.Story;
        public readonly int Difficulty, Comfort;
        public Stage State { get; private set; } = Stage.Ready;
        public string Reason { get; private set; } = "";

        public FallCause Fall { get; private set; }
        public int FallBank { get; private set; }
        public float Distance, ActiveTime, Speed, Side, Height, Rhythm, LowTime, Countdown = 3, Grace;
        public int Lane, Cleared, Pauses;
        public bool Airborne => flightRemaining > 0;

        public bool Duck, Braking;
        public const float BendLimit = 24f / 3.6f;
        // Virtual wheel circumference and fixed drivetrain. Sensor calibration determines cycles/min.
        public const float WheelCircumference = 2.15f, GearRatio = 3f, MaxRhythm = 200f;
        public static float SpeedFor(float cycles) => Mathf.Clamp(cycles, 0, MaxRhythm) * WheelCircumference * GearRatio / 60f;
        public float MaxSpeed => SpeedFor(MaxRhythm);
        public const float PounceDuration = 1.85f, TreeFallSeconds = 2.65f;
        public float BrakePressure { get; private set; }
        float BrakingDistance => Speed * 1.25f + Mathf.Max(0, Speed * Speed - BendLimit * BendLimit) / 12;
        public float BendWarningDistance => Mathf.Max(32, BrakingDistance);
        public float NextRest { get; private set; } = 5120;
        public float Target => Mathf.Lerp(1f, .65f, reentry / 2f) * Comfort * Mathf.Min(1.12f, .62f + .08f * Difficulty + .04f * Mathf.Floor(Distance / 240));

        int announcedBend = -1;
        int crossingIndex = -1;
        public int SkippedCrossing {get;private set;} = -1;
        float crossingStart, crossingStation, crossingRate;

        // A passing animal commits to its trajectory even if the rider brakes or stops.
        public float AnimalPhaseDistance(Section section)
        {
            return section.Index==crossingIndex ? crossingStation+(ActiveTime-crossingStart)*crossingRate : Distance;
        }

        void StartCrossing(Section section)
        {
            if(section.Kind!=Challenge.Deer && section.Kind!=Challenge.Bird) return;
            float gap=section.AnimalStation-Distance;
            if(section.Index==crossingIndex || gap < -1 || gap>Mathf.Clamp(Speed*1.35f,9,22)) return;
            crossingIndex=section.Index;
            crossingStart=ActiveTime;
            crossingStation=Distance;
            crossingRate=Mathf.Max(5.5f,Speed);
        }

        public bool ApproachingBend(out Section bend)
        {
            var pending = Course.Ahead(Distance);
            bend = pending;
            float warning = BendWarningDistance;
            if (pending.Kind != Challenge.Bend)
            {
                bend = Course.At(pending.Index + (pending.Kind == Challenge.Jaguar ? 2 : 1));
                if (bend.Kind != Challenge.Bend) return false;
                // Plan the deceleration before takeoff: the brake has no grip in flight.
                if (pending.Kind == Challenge.Ramp)
                    warning = Mathf.Max(warning, BrakingDistance + Speed * pending.RampFlight);
            }
            return bend.Index == announcedBend || bend.Gate - Distance <= warning;
        }

        public bool BendZone => ApproachingBend(out _);

        public bool Enforce => Story == null && State == Stage.Riding && !Chased && !Swarmed && !BendZone && !Airborne && Grace <= 0;

        bool CrawlingOnBrake => Enforce && Braking && Speed < SpeedFor(Target*.5f);
        const float LowCadenceLimit = 10f;
        bool SprintCadenceActive => State == Stage.Riding && Chased && ChaseTime >= PounceDuration && !SprintInterrupted;
        public float MinimumCadence => Story?.Fighting == true ? Story.Cruise(Comfort) + 1 :
            SprintCadenceActive ? ChaseGoal : SwarmCadenceActive ? SwarmGoal : Enforce ? Target : 0;

        public int SecondsToIncreaseCadence
        {
            get
            {
                bool closingUnderBrake=Braking && (SprintCadenceActive || SwarmCadenceActive);
                if (MinimumCadence<=0 || (Rhythm>=MinimumCadence && !CrawlingOnBrake && !closingUnderBrake))
                    return 0;
                if (SwarmCadenceActive) return Mathf.Max(1,Mathf.CeilToInt((SwarmLead - 1) / SwarmClosingSpeed));
                if (SprintCadenceActive)
                    return Mathf.Max(1, Mathf.CeilToInt((ChaseLead - CatchDistance) / ClosingSpeed));
                return LowTime > 0 ? Mathf.Max(1, Mathf.CeilToInt(LowCadenceLimit - LowTime)) : 0;
            }
        }

        public float DeckHeight
        {
            get
            {
                var s = Course.Here(Distance);
                if (s.Kind == Challenge.Hill) return s.HillHeight(Distance, Side);
                return s.Kind == Challenge.Ramp && Distance >= s.Gate - s.RampRunup && Distance < s.Gate ? (Distance - s.Gate + s.RampRunup) * s.RampHeight / s.RampRunup : 0;
            }
        }

        public float DeckPitch
        {
            get
            {
                var section = Course.Here(Distance);
                if (section.Kind != Challenge.Hill) return -DeckHeight * 7;
                return -Mathf.Atan(section.HillHeight(Distance + .5f, Side) - section.HillHeight(Distance - .5f, Side)) * Mathf.Rad2Deg;
            }
        }
        public bool Chased { get; private set; }
        public float ChaseGoal { get; private set; }
        public const float CatchDistance = 1.3f, MaxLead = 8.4f;
        public float ChaseLead { get; private set; }
        public float ChaseTime { get; private set; }
        public int Escapes { get; private set; }
        public Section ChaseSection { get; private set; }
        float treeStart;
        public bool TreeTriggered {get;private set;}
        public float TreeAge => TreeTriggered ? ActiveTime-treeStart : 0;
        public bool TreeFalling => TreeTriggered && TreeAge<TreeFallSeconds;
        public static float TreeTilt(float age)
        {
            float t=Mathf.Clamp01(age/TreeFallSeconds);
            float settling=Mathf.Max(0,age-TreeFallSeconds);
            return 5+83*(.30f*t+.70f*t*t)-3.4f*Mathf.Sin(settling*15)*Mathf.Exp(-7*settling);
        }

        float TreeClearAngle => Mathf.Atan2(Section.TreeRootOffset-ChaseSection.AmbushBank*Side,1.83f)*Mathf.Rad2Deg;
        void AdvanceTree()
        {
            float gap=ChaseSection.TreeStation-Distance;
            const float halfBike=.88f;
            float angle=TreeClearAngle;
            if(!TreeTriggered)
            {
                // Invert the visible fall curve for this lane. An already fast rider can hold pace.
                float time=TreeFallSeconds*(Mathf.Sqrt(.09f+2.8f*(angle-5)/83)-.30f)/1.4f;
                if(gap>SpeedFor(ChaseGoal)*time*.96f-halfBike) return;
                treeStart=ActiveTime;
                TreeTriggered=true;
            }
            if(gap>=-halfBike && gap<=halfBike && TreeTilt(TreeAge)>=angle)
                Crash(FallCause.Tree,"A árvore caiu antes que a bicicleta passasse.");
            else if(gap < -halfBike && TreeAge>=TreeFallSeconds)
            {
                Chased=false;
                Escapes++;
                Cleared++;
            }
        }
        public bool Swarmed { get; private set; }
        public float SwarmLead { get; private set; }
        public float SwarmGoal { get; private set; }
        public int SwarmEscapes { get; private set; }
        public float HiveTime { get; private set; }
        public float HiveStation { get; private set; }
        public float HiveSide { get; private set; }
        public int HitHive { get; private set; } = -1;
        float SwarmClosingSpeed => .34f + Mathf.Min(1.45f, Mathf.Max(0,SwarmGoal-Rhythm)*.052f + BrakePressure);
        bool SwarmCadenceActive => State == Stage.Riding && Swarmed && !Chased && !SprintInterrupted;

        void DisturbHive(Section section)
        {
            if (HitHive == section.Index) return;
            HitHive = section.Index;
            HiveTime = ActiveTime;
            HiveStation = section.AnimalStation;
            HiveSide = section.AnimalLane * Course.Lane;
            Swarmed = true;
            SwarmLead = 4.5f;
            SwarmGoal = Mathf.Ceil(Mathf.Min(Comfort * 1.12f, Mathf.Max(Comfort*.88f,Rhythm+5)));
            LowTime = stable = 0;
        }

        void AdvanceSwarm(float dt)
        {
            if (!SwarmCadenceActive) return;
            bool escaping = Rhythm >= SwarmGoal && !Braking;
            SwarmLead += dt * (escaping ? .74f + Mathf.Min(1.7f,(Rhythm-SwarmGoal)*.07f) : -SwarmClosingSpeed);
            if (SwarmLead >= 10)
            {
                Swarmed = false;
                SwarmEscapes++;
            }
            else if (SwarmLead <= 1)
                Crash(FallCause.Bees,"O enxame alcançou o ciclista.");
        }

        public bool SprintInterrupted => BendZone || Airborne;
        int lastChase = -1;

        void StartPursuit(Section section)
        {
            if (section.Index == lastChase) return;
            lastChase = section.Index;
            ChaseSection = section;
            Chased = true;
            TreeTriggered = false;
            ChaseLead = 4.2f;
            ChaseTime = LowTime = stable = 0;
            float request = Mathf.Max(Comfort * (.88f + Difficulty * .05f), Rhythm + 7 + Difficulty * 2);
            ChaseGoal = Mathf.Min(Mathf.Floor(Comfort * 1.12f), Mathf.Ceil(request));
        }

        float ClosingSpeed => .26f + Mathf.Min((Mathf.Max(0, ChaseGoal - Rhythm) + BrakePressure * 18) * .055f, 1.45f);

        void AdvancePursuit(float dt)
        {
            if (!Chased) return;
            AdvanceTree();
            if (!Chased || State==Stage.Finished) return;
            if (ChaseTime >= PounceDuration && SprintInterrupted) return;
            ChaseTime += dt;
            if (ChaseTime < PounceDuration) return;
            float delta = Rhythm - ChaseGoal;
            bool ahead = delta >= 0 && !Braking;
            float relativeSpeed = ahead ? .43f + Mathf.Min(delta * .095f, 1.8f)
                : -ClosingSpeed;
            ChaseLead = Mathf.Clamp(ChaseLead + dt * relativeSpeed, CatchDistance, MaxLead);
            if (ChaseLead <= CatchDistance && !(TreeTriggered && Distance>ChaseSection.TreeStation+.88f))
                Crash(FallCause.Jaguar,"A onça alcançou a bicicleta.");
        }

        float flightRemaining, flightDuration, launchSpeed, rampHeight, stable, reentry;
        int lastCleared = -1;
        public Ride(int seed, int difficulty, int comfort, int firstRegion = 0, AdventureChapter chapter = null, int checkpoint = 0, bool broadcast = false)
        {
            Course = new Course(seed, firstRegion, difficulty, chapter, checkpoint, broadcast);
            Difficulty = difficulty;
            Comfort = Mathf.Max(1, comfort);
        }

        public void Hold(bool rest, string reason)
        {
            if (rest && State == Stage.Paused)
            {
                State = Stage.Rest;
                Reason = reason;
                return;
            }
            if (State != Stage.Riding && State != Stage.Ready)
                return;
            State = rest ? Stage.Rest : Stage.Paused;
            Reason = reason;
            Pauses++;
        }

        public void Resume()
        {
            if (State != Stage.Paused && State != Stage.Rest)
                return;
            if (State == Stage.Rest)
                LowTime = stable = 0;
            State = Stage.Ready;
            Countdown = 3;
            Reason = "";
        }

        void Crash(FallCause cause, string reason, int? bank=null)
        {
            FallBank=bank ?? (cause==FallCause.Jaguar || cause==FallCause.Tree ? ChaseSection.AmbushBank : Course.Here(Distance).AmbushBank);
            Fall = cause;
            End(reason);
        }

        public void End(string reason)
        {
            State = Stage.Finished;
            Reason = reason;
        }

        public void Shift(int step)
        {
            if (State == Stage.Riding)
                Lane = Mathf.Clamp(Lane + step, -1, 1);
        }

        public void Jump()
        {
            if (State == Stage.Riding && !Airborne && !Duck && Speed > .4f && DeckHeight <= 0)
                Launch(.98f, 0);
        }

        void Launch(float duration, float height)
        {
            flightDuration = flightRemaining = duration;
            rampHeight = height;
            launchSpeed = Speed;
        }

        void AnimalContact(Section s)
        {
            if (Mathf.Abs(Distance-s.AnimalStation) < .95f &&
                Mathf.Abs(Side-s.AnimalSide(AnimalPhaseDistance(s))) < (s.Kind == Challenge.Deer ? 1.24f : s.Kind == Challenge.Bird ? 1.02f : .82f))
            {
                switch (s.Kind)
                {
                    case Challenge.Snake:
                        if (Height < .32f) Crash(FallCause.Snake,"O ciclista perdeu o equilíbrio ao encontrar a cobra.",s.AmbushBank);
                        break;
                    case Challenge.Deer:
                        Crash(FallCause.Deer,"O veado cruzou a frente da bicicleta.",s.AmbushBank);
                        break;
                    case Challenge.Bird:
                        float birdBase=s.AnimalHeight(AnimalPhaseDistance(s));
                        if (birdBase<Height+(Duck ? 1.4f : 1.92f) && birdBase+.48f>Height+.10f)
                            Crash(FallCause.Bird,"Uma arara atingiu o ciclista em voo rasante.",s.AmbushBank);
                        break;
                    case Challenge.Hive:
                        if (Height < 1.9f) DisturbHive(s);
                        break;
                }
            }
        }

        public void Tick(float dt, float rhythm, bool duck, float brake, bool fire = false)
        {
            if (State == Stage.Ready)
            {
                Countdown -= dt;
                if (Countdown <= .0001f)
                {
                    State = Stage.Riding;
                    Grace = Mathf.Max(Grace, 1.25f);
                    reentry = 2;
                }

                return;
            }

            if (State != Stage.Riding)
                return;
            ActiveTime += dt;
            Rhythm = Mathf.Clamp(rhythm, 0, MaxRhythm);
            Duck = duck && !Airborne;
            bool approachingTurn = ApproachingBend(out var bend);
            if (approachingTurn) announcedBend = bend.Index;
            float pressure = Airborne ? 0 : Mathf.Clamp01(brake);
            BrakePressure = Mathf.MoveTowards(BrakePressure, pressure, dt * (pressure > BrakePressure ? 3.8f : 5));
            Braking = BrakePressure > .08f;
            float cruise = SpeedFor(Rhythm);
            float brakingTarget = approachingTurn ? Mathf.Min(cruise, BendLimit - .22f) : 0;
            var upcoming = Course.Ahead(Distance);
            var trailAnimal=Course.TrailAnimalNear(Distance);
            if(trailAnimal.HasValue)
            {
                var animal=trailAnimal.Value;
                if((Swarmed || Chased) && Mathf.Abs(animal.AnimalStation-Distance)<62)
                    SkippedCrossing=animal.Index;
                if(animal.Index==SkippedCrossing) trailAnimal=null;
                else StartCrossing(animal);
            }
            if (approachingTurn && upcoming.Kind == Challenge.Ramp && Distance < upcoming.Gate)
                brakingTarget = Mathf.Min(cruise, Mathf.Max(brakingTarget, upcoming.RampSpeed + .12f));
            float goalSpeed = Mathf.Lerp(cruise, brakingTarget, Mathf.SmoothStep(0, 1, BrakePressure / (approachingTurn ? .60f : 1f)));
            if (DeckPitch < 0 && Course.Here(Distance).Kind == Challenge.Hill)
                goalSpeed *= Mathf.Lerp(1, .75f, Mathf.Clamp01(-DeckPitch / 20));
            Speed = Airborne && rampHeight > 0 ? launchSpeed : Mathf.MoveTowards(Speed, goalSpeed, dt * (goalSpeed > Speed ? 7.8f : 2.6f + BrakePressure * 8f));
            float before = Distance;
            Distance += Speed * dt;
            Side = Mathf.MoveTowards(Side, Lane * Course.Lane, dt * (Airborne ? 4 : 8.5f));
            Grace = Mathf.Max(0, Grace - dt);
            if (Enforce) reentry = Mathf.Max(0, reentry - dt);
            if (Airborne)
            {
                flightRemaining = Mathf.Max(0, flightRemaining - dt);
                float t = 1 - flightRemaining / flightDuration;
                Height = (rampHeight > 0 ? 2.2f : 1.18f) * 4 * t * (1 - t) + rampHeight * (1 - t);
                if (!Airborne)
                {
                    Height = 0;
                    Grace = .85f;
                }
            }

            var s = Course.Here(Distance);
            if (Distance >= s.Gate && before <= s.Exit && s.Index > lastCleared)
            {
                switch (s.Kind)
                {
                    case Challenge.Holes:
                        for (int i = 0; i < 3; i++)
                            if ((s.HoleMask(Distance) & (1 << i)) != 0 && s.Hole(i, s.SecondGate(Distance)).Contains(Distance, Side) && Height < .15f)
                                Crash(FallCause.Pit,"A roda caiu em um buraco.");
                        break;
                    case Challenge.Log:
                        if (Height < .48f)
                            Crash(FallCause.Log,"A bicicleta atingiu o tronco.");
                        break;
                    case Challenge.Hill:
                        if (Distance < s.Gate + 8 && Mathf.Abs(Side - s.SafeLane * Course.Lane) > .99f)
                            Crash(FallCause.Rocks,"A bicicleta atingiu o deslizamento.");
                        break;
                    case Challenge.Hive:
                        AnimalContact(s);
                        break;
                    case Challenge.Jaguar:
                        StartPursuit(s);
                        break;
                    case Challenge.Footbridge:
                        if (!Duck || Airborne)
                            Crash(FallCause.Bridge,"O ciclista atingiu a passarela baixa.");
                        break;
                    case Challenge.Ramp:
                        if (before < s.Gate)
                        {
                            if (Speed + .0001f < s.RampSpeed || Airborne)
                            {
                                if(!Airborne) Height=s.RampHeight;
                                Crash(FallCause.Ramp,"Faltou impulso na saída da rampa.");
                            }
                            else
                            {
                                Launch(s.RampFlight, s.RampHeight);
                                Height = s.RampHeight;
                            }
                        }

                        break;
                    case Challenge.Bend:
                        if (Speed > BendLimit + .08f)
                            Crash(FallCause.Corner,"A bicicleta saiu da trilha na curva.");
                        break;
                }

                if (State == Stage.Finished)
                    return;
                if (Distance > s.Exit)
                {
                    lastCleared = s.Index;
                    if (s.Kind != Challenge.Jaguar && s.Kind != Challenge.OpenTrail) Cleared++;
                    if (s.Kind == Challenge.Bend)
                    {
                        Grace = 2;
                        reentry = 2;
                    }
                }
            }

            if(trailAnimal.HasValue)
            {
                AnimalContact(trailAnimal.Value);
                if(State==Stage.Finished) return;
            }
            AdvancePursuit(dt);
            AdvanceSwarm(dt);
            if (State == Stage.Finished) return;
            if (Story != null)
            {
                Story.Advance(this, before, dt, fire);
                return;
            }
            if (Enforce)
            {
                if (Rhythm < Target || CrawlingOnBrake)
                {
                    LowTime += dt;
                    stable = 0;
                }
                else if ((stable += dt) >= .4f)
                    LowTime = 0;
                if (LowTime >= LowCadenceLimit - .0001f)
                {
                    if (Speed < SpeedFor(Target * .50f))
                        Crash(FallCause.Ambush,"Uma onça surpreendeu o ciclista em baixa velocidade.");
                    else
                        Hold(true, "O ritmo ficou abaixo da meta por 10 segundos.");
                }
            }
            else if (BendZone || Airborne)
            {
                LowTime = stable = 0;
            }

            float crossingGap=trailAnimal.HasValue ? trailAnimal.Value.AnimalStation-Distance : float.PositiveInfinity;
            bool crossingNearby=crossingGap >= -2 && crossingGap <= Mathf.Clamp(Speed*1.35f,10,22);
            if (Distance >= NextRest && !crossingNearby && !Airborne && Grace == 0 && Distance > s.Exit && !Chased && !Swarmed && Course.Ahead(Distance).Gate - Distance > 10 && !BendZone)
            {
                NextRest += 5120;
                Hold(true, "Intervalo programado. Retome quando quiser.");
            }
        }
    }
}
