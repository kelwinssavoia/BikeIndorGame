using System;
using System.IO;
using System.Linq;
using System.Text;
using Trilha;
using UnityEngine;

// Run inside the Unity editor via 'unity command script run'.
public static class RideChecks
{
    const float Dt = 1f / 120;
    static void Check(bool value, string msg)
    {
        if (!value)
            throw new InvalidOperationException(msg);
    }

    static Ride Running(int seed = Course.RecordSeed, int difficulty = 0)
    {
        var r = new Ride(seed, difficulty, 60);
        while (r.State == Stage.Ready)
            r.Tick(Dt, 60, false, 0);
        Check(r.State == Stage.Riding && r.Distance < .01, "Preparation");
        return r;
    }

    static void Freeze(Ride r)
    {
        float d = r.Distance, t = r.ActiveTime, y = r.Height, v = r.Speed, low = r.LowTime;
        int count = r.Cleared;
        r.Hold(false, "test");
        for (int i = 0; i < 600; i++)
            r.Tick(Dt, 0, true, 1);
        r.Shift(1);
        r.Jump();
        r.Resume();
        for (int i = 0; i < 350; i++)
            r.Tick(Dt, 0, false, 0);
        Check(r.State == Stage.Ready && r.Distance == d && r.ActiveTime == t && r.Height == y && r.Speed == v && r.Cleared == count && r.LowTime == low, "State changed during break");
        while (r.State == Stage.Ready)
            r.Tick(Dt, 60, false, 0);
    }

    static int LongRide(int seed, int difficulty)
    {
        var r = Running(seed, difficulty);
        bool frozeAir = false, frozeBend = false;
        int rests = 0;
        for (int i = 0; i < 220000 && r.Distance < 7200; i++)
        {
            var s = r.Course.Ahead(r.Distance);
            float gap = s.Gate - r.Distance;
            int lane=r.Lane;
            if ((s.Kind == Challenge.Holes || s.Kind == Challenge.Hill) && gap < 32)
            {
                int safe = Enumerable.Range(0, 3).First(l => (s.HoleMask(r.Distance) & (1 << l)) == 0) - 1;
                lane=safe;
            }

            Section? animal=s.Kind==Challenge.Hive ? s : r.Course.TrailAnimalNear(r.Distance);
            bool nearAnimal=animal.HasValue && animal.Value.AnimalStation-r.Distance<12 && animal.Value.AnimalStation-r.Distance>-.99f;
            if(nearAnimal) lane=animal.Value.AnimalLane<=0 ? 1 : -1;
            r.Shift(Math.Sign(lane-r.Lane));
            if (s.Kind == Challenge.Log && gap > 0 && gap < r.Speed * .40f && !r.Airborne)
                r.Jump();
            bool brake = s.Kind == Challenge.Bend && gap < 22;
            float rpm = s.Kind == Challenge.Ramp ? Mathf.Max(72,(s.RampKmh + 2)/.387f) : 72;
            r.Tick(Dt, rpm, (s.Kind == Challenge.Footbridge && gap < 8) || (nearAnimal && animal.Value.Kind==Challenge.Bird), brake ? .72f : 0);
            Check(r.State != Stage.Finished, $"Unsolved {seed} {r.Distance} {s.Kind}: {r.Reason}");
            if (!frozeAir && r.Airborne)
            {
                Freeze(r);
                frozeAir = true;
            }

            if (!frozeBend && r.BendZone)
            {
                Freeze(r);
                frozeBend = true;
            }

            if (r.BendZone || r.Airborne)
                Check(!r.Enforce && r.MinimumCadence == 0 && r.SecondsToIncreaseCadence == 0, "Contradictory requirement");
            if (r.State == Stage.Rest)
            {
                rests++;
                r.Resume();
            }

            Check(r.Speed <= r.MaxSpeed + .01 && r.Target <= 67.201, "Unbounded progress");
        }

        int passed = Enumerable.Range(0, Mathf.CeilToInt(r.Distance / r.Course.Spacing)).Count(i => r.Course.At(i).Kind != Challenge.Jaguar && r.Course.At(i).Index == i && r.Course.At(i).Exit < r.Distance);
        Check(r.Distance >= 7200 && r.Cleared == passed + r.Escapes && rests == 1 && frozeAir && frozeBend, "Long ride incomplete " + r.Cleared);
        return r.Cleared;
    }

    static Section FindAnimal(Course course,Challenge kind)
    {
        if(kind==Challenge.Hive) return Enumerable.Range(0,128).Select(course.At).First(s=>s.Kind==kind);
        return Enumerable.Range(0,128).Select(course.TrailAnimal).First(s=>s.HasValue && s.Value.Kind==kind).Value;
    }

    static void CheckDistribution(int seed,int level)
    {
        var course=new Course(seed,0,level);
        var replay=new Course(seed,0,level);
        var species=new System.Collections.Generic.HashSet<Challenge>();
        float lastAnimal=-10000;
        int hives=0, encounters=0;
        for(int block=0;block<48;block++)
        {
            var sections=Enumerable.Range(block*12,12).Select(course.At).Where((s,i)=>s.Index==block*12+i).ToArray();
            var terrain=sections.Where(s=>!s.WildlifeZone).ToArray();
            Check(terrain.Length>=9 && terrain.Count(s=>s.Kind==Challenge.Holes)>=3 &&
                terrain.Count(s=>s.Kind==Challenge.Footbridge)>=2,"Missing normal obstacles");
            Check(terrain.All(s=>s.Kind<=Challenge.Hill),"Animal replaced a regular obstacle");
            var crossings=course.TrailAnimal(block);
            var repeated=replay.TrailAnimal(block);
            Check(crossings.HasValue==repeated.HasValue,"Wildlife seed mismatch");
            var stations=sections.Where(s=>s.WildlifeZone).Select(s=>s.Kind==Challenge.Jaguar ? s.Gate : s.AnimalStation).ToList();
            hives+=sections.Count(s=>s.Kind==Challenge.Hive);
            if(crossings.HasValue)
            {
                var c=crossings.Value;
                var prev=course.At(c.Index-1); var next=course.At(c.Index);
                Check(c.Kind==repeated.Value.Kind && c.AnimalStation==repeated.Value.AnimalStation,"Nondeterministic animal");
                Check(c.AnimalStation>=prev.Exit+11.99f && c.AnimalStation<=next.Gate-(next.Kind==Challenge.Hill ? 9 : 0)-14.99f,
                    "Crossing interferes with obstacle");
                Check(!c.WildlifeZone && !prev.WildlifeZone && !next.WildlifeZone,"Signed crossing");
                stations.Add(c.AnimalStation); species.Add(c.Kind); encounters++;
            }
            foreach(float station in stations.OrderBy(z=>z))
            {
                Check(station-lastAnimal>=2*course.Spacing,$"Successive animals seed={seed} level={level} block={block} at {lastAnimal} and {station}");
                lastAnimal=station;
            }
        }
        if(seed==Course.RecordSeed && level==0)
            Check(course.TrailAnimal(0).HasValue,"Opening must introduce an unmarked crossing");
        Check(hives==24 && encounters>8 && species.Count==3,"Missing trail wildlife or hive frequency");
    }

    static void Collisions()
    {
        for (int k = 0; k < 12; k++)
        {
            var r = Running();
            var s = r.Course.At(k);
            if (s.Kind == Challenge.Jaguar || s.WildlifeZone) continue;
            r.Distance = s.Gate - .02f;
            r.Speed = s.Kind == Challenge.Ramp ? 3 : 10;
            int blocked = Enumerable.Range(0, 3).First(n => (s.Mask & (1 << n)) != 0);
            if (s.Kind == Challenge.Holes)
                r.Distance = s.Hole(blocked).Start + s.Hole(blocked).Length / 2;
            r.Side = (blocked - 1) * Course.Lane;
            r.Lane = blocked - 1;
            r.Tick(Dt, 60, false, 0);
            Check(r.State == Stage.Finished, "Missing " + s.Kind + " collision");
        }

        foreach(var kind in new[]{Challenge.Snake,Challenge.Deer,Challenge.Bird,Challenge.Hive})
        {
            for(int scenario=0;scenario<3;scenario++)
            {
                var test=Running();
                var s=FindAnimal(test.Course,kind);
                test.Distance=s.AnimalStation-.01f;
                test.Side=(test.Lane=scenario==0 ? (s.AnimalLane==1 ? -1 : 1) : s.AnimalLane)*Course.Lane;
                test.Tick(Dt,65,scenario==2 && kind==Challenge.Bird,0);
                if(scenario==0 || (scenario==2 && kind==Challenge.Bird))
                    Check(test.State==Stage.Riding && !test.Swarmed,"Avoid "+kind);
                else if(kind==Challenge.Hive)
                {
                    Check(test.Swarmed && test.State==Stage.Riding,"Hive impact");
                    for(int j=0;j<2000 && test.Swarmed && test.State==Stage.Riding;j++)
                    {
                        test.Distance=s.Exit+1;
                        test.Tick(Dt,scenario==1 ? 0 : 110,false,0);
                    }
                    Check(scenario==1 ? test.Fall==FallCause.Bees : test.SwarmEscapes==1,"Bee outcome");
                }
                else Check(test.State==Stage.Finished && test.Fall.ToString()==kind.ToString() && test.FallBank==s.AmbushBank,"Impact "+kind);
            }
        }

        foreach(var kind in new[]{Challenge.Deer,Challenge.Bird})
        {
            var rider=Running();
            var animal=FindAnimal(rider.Course,kind);
            rider.Distance=animal.AnimalStation-6;
            rider.Tick(Dt,0,false,0);
            float before=animal.AnimalSide(rider.AnimalPhaseDistance(animal));
            for(int j=0;j<150;j++) rider.Tick(Dt,0,false,0);
            Check(Mathf.Abs(animal.AnimalSide(rider.AnimalPhaseDistance(animal))-before)>1.1f,
                "Crossing animal froze when the bike stopped: "+kind);
            float phase=rider.AnimalPhaseDistance(animal);
            Freeze(rider);
            Check(phase==rider.AnimalPhaseDistance(animal),"Paused animal advanced");
        }

        var crossing = Running();
        crossing.Distance = 36.2f;
        int mask = crossing.Course.At(0).Mask;
        int unsafeLane = Enumerable.Range(0, 3).First(n => (mask & (1 << n)) != 0) - 1;
        crossing.Lane = unsafeLane;
        crossing.Side = unsafeLane * Course.Lane;
        var hole = crossing.Course.At(0).Hole(unsafeLane + 1);
        crossing.Distance = hole.Start + hole.Length * .5f;
        crossing.Shift(unsafeLane >= 0 ? -1 : 1);
        crossing.Tick(Dt, 60, false, 0);
        Check(crossing.State == Stage.Finished, "Lane teleport bypassed collision");
    }

    static void PursuitAndHill()
    {
        var r = Running();
        var hill = r.Course.At(1);
        r.Side = hill.SafeLane * Course.Lane;
        r.Distance = hill.Gate + 2;
        Check(r.DeckHeight > 2 && hill.HillHeight(r.Distance, 0) == 0, "Climb deck");
        for (int lane = -1; lane <= 1; lane++)
        {
            if (lane == hill.SafeLane) continue;
            var jumper = Running();
            jumper.Speed = 7;
            jumper.Jump();
            for (int tick = 0; tick < 55; tick++) jumper.Tick(Dt, 70, false, 0);
            Check(jumper.Height > 1, "Test must approach the rock pile in midair");
            jumper.Distance = hill.Gate - .01f;
            jumper.Lane = lane;
            jumper.Side = lane * Course.Lane;
            jumper.Tick(Dt, 70, false, 0);
            Check(jumper.State == Stage.Finished && jumper.Reason.Contains("deslizamento"), "Jump bypassed a blocked lane");
        }
        var chase = Enumerable.Range(0, 12).Select(r.Course.At).First(s => s.Kind == Challenge.Jaguar);
        r.Distance = chase.Gate;
        for (int i = 0; i < 120; i++) r.Tick(Dt, 44, false, 0);
        Check(r.Chased && r.ChaseGoal > 44 && !r.Enforce && !r.TreeTriggered, "Chase did not request acceleration");
        float clock = r.ChaseTime;
        Freeze(r);
        Check(r.ChaseTime == clock, "Pursuit advanced during break");
        for (int i = 0; i < 175; i++) r.Tick(Dt, r.ChaseGoal - 12, false, 0);
        float near = r.ChaseLead;
        Check(r.MinimumCadence == r.ChaseGoal && r.SecondsToIncreaseCadence > 0, "Sprint should warn below its own minimum");
        Check(near < 3.9f && near > Ride.CatchDistance, "Lower cadence must close the gap");
        for (int i = 0; i < 220; i++) r.Tick(Dt, r.ChaseGoal + 16, false, 0);
        Check(r.ChaseLead > near + 1.3f,"Sprint must open a visible gap");
        float far = r.ChaseLead;
        Check(r.SecondsToIncreaseCadence == 0, "Recovered sprint cadence must clear the warning");
        for (int i = 0; i < 160; i++) r.Tick(Dt, r.ChaseGoal - 16, false, 0);
        Check(r.ChaseLead < far - .8f, "Slowing again must bring the same jaguar back");
        float station=chase.TreeStation;
        Check(r.Course.NearbyEscapeTree(chase.Gate-70).TreeStation==station && !r.TreeTriggered,"Standing tree must be present on approach");
        bool tree=false;
        for(int i=0;i<1800 && r.Chased;i++)
        {
            float previous=r.Distance;
            r.Tick(Dt,r.ChaseGoal+9,false,0);
            if(!tree && r.TreeFalling)
            {
                tree=true;
                Check(station>r.Distance+5 && Ride.TreeTilt(r.TreeAge)<8,"Tree should start falling up ahead");
                float age=r.TreeAge;
                Freeze(r);
                Check(r.TreeAge==age,"Paused tree advanced");
            }
            Check(Mathf.Abs(r.Distance-previous-r.Speed*Dt)<.0001f,"Tree changed road speed");
        }
        Check(tree && !r.Chased && r.Escapes==1 && r.Distance>station && r.State==Stage.Riding,"Escape past falling tree");

        var slow=Running();
        slow.Distance=chase.Gate; slow.Tick(Dt,66,false,0);
        slow.Distance=station-16; slow.Speed=Ride.SpeedFor(47);
        for(int i=0;i<1000 && slow.State==Stage.Riding;i++)
            slow.Tick(Dt,47,false,0);
        Check(slow.Fall==FallCause.Tree && slow.Escapes==0,"Late arrival must hit the same trunk: "+slow.Fall);
        r = Running();
        r.Distance = chase.Gate;
        for (int i = 0; i < 2500; i++) r.Tick(Dt, 0, false, 0);
        Check(r.State == Stage.Finished && r.Reason.Contains("onça"), "Jaguar catch");
        var brakingChase=Running();
        brakingChase.Distance=chase.Gate;
        for(int tick=0;tick<260;tick++) brakingChase.Tick(Dt,95,false,1);
        Check(brakingChase.Chased && brakingChase.Rhythm>=brakingChase.MinimumCadence && brakingChase.SecondsToIncreaseCadence>0,
            "Braking with high cadence must show remaining chase time");
        r = Running(Course.RecordSeed, 2);
        chase = Enumerable.Range(0, 12).Select(r.Course.At).First(s => s.Kind == Challenge.Jaguar);
        r.Distance = chase.Gate - .01f;
        r.Speed = r.MaxSpeed;
        for (int i = 0; i < 320; i++) r.Tick(Dt, Ride.MaxRhythm, false, 0);
        Check(r.State == Stage.Riding && r.Chased && r.Escapes == 0 && r.ChaseGoal <= r.Comfort * 1.12f, "High speed skipped pursuit");
        var intense = Running(Course.RecordSeed,2);
        var ramps = Enumerable.Range(0,400).Select(intense.Course.At).Where(q => q.Kind==Challenge.Ramp).GroupBy(q=>q.RampTier).Select(group=>group.First()).ToArray();
        Check(ramps.Length==4,"All four jump lengths should occur on Intenso");
        foreach (var jump in ramps)
        {
            Ride AtLip(float offset)
            {
                var test=Running(Course.RecordSeed,2);
                test.Distance=jump.Gate-.001f; test.Speed=jump.RampSpeed+offset;
                test.Tick(Dt,test.Speed/Ride.SpeedFor(1),false,0);
                return test;
            }
            Check(AtLip(-.1f).State==Stage.Finished,"Below signed ramp threshold");
            var valid=AtLip(.01f);
            Check(valid.Airborne,"Signed speed must launch");
            while(valid.Airborne) valid.Tick(Dt,0,false,0);
            Check(valid.Distance>=jump.Gate+jump.RampGap,"Landing inside signed jump gap");
        }
        var slalom = Enumerable.Range(10,100).Select(intense.Course.At).First(q=>q.Slalom);
        var late = Running(Course.RecordSeed,2);
        var second = slalom.Hole(slalom.SafeLane+1,true);
        late.Distance = second.Start + second.Length*.5f;
        late.Side = slalom.SafeLane*Course.Lane; late.Lane=slalom.SafeLane;
        late.Tick(Dt,70,false,0);
        Check(late.State==Stage.Finished,"Riding straight through the second gate must fail");
        var braking = Running();
        var bend = Enumerable.Range(0, 12).Select(braking.Course.At).First(s => s.Kind == Challenge.Bend);
        braking.Distance = bend.Gate - 24;
        braking.Speed = Ride.SpeedFor(95);
        float first = braking.Speed;
        braking.Tick(Dt, 95, false, 1);
        Check(braking.BrakePressure < .1f && first - braking.Speed < .05f, "Brake snapped");
        for (int tick = 0; tick < 500 && braking.Distance < bend.Exit; tick++) braking.Tick(Dt, 95, false, 1);
        Check(braking.State == Stage.Riding && Mathf.Abs(braking.Speed - Ride.BendLimit) < .35f, "Held brake must settle near the turn limit");

        var fast = Running(Course.RecordSeed, 2);
        var ramp = fast.Course.At(4);
        bend = fast.Course.At(5);
        if (ramp.Kind == Challenge.Ramp && bend.Kind == Challenge.Bend)
        {
            fast.Distance = ramp.Gate - 14;
            fast.Speed = fast.MaxSpeed;
            Check(fast.ApproachingBend(out var turn) && turn.Index == bend.Index, "Missing braking warning before ramp");
            for (int tick = 0; tick < 2400 && fast.Distance < bend.Exit; tick++)
                fast.Tick(Dt, Ride.MaxRhythm, false, 1);
            Check(fast.State == Stage.Riding && fast.Distance >= bend.Exit, "Brake-assisted ramp into turn");
        }
    }

    static void Timing()
    {
        var r = Running();
        r.Grace = 0;
        for (int i = 0; i < 1188; i++)
            r.Tick(Dt, 0, false, 0);
        Check(r.State == Stage.Riding && Mathf.Abs(r.LowTime - 9.9f) < .01f, "Early timeout");
        Check(r.MinimumCadence == r.Target && r.SecondsToIncreaseCadence == 1, "Countdown must reflect the recovery clock");
        for (int i = 0; i < 13; i++)
            r.Tick(Dt, 0, false, 0);
        Check(r.State==Stage.Finished && r.Fall==FallCause.Ambush && r.Distance==0,"Surprise catch at standstill");
        var stopped=Running(); stopped.Grace=0;
        for(int i=0;i<1250 && stopped.State==Stage.Riding;i++)
        {
            stopped.Tick(Dt,75,false,1);
            if(i==900) Check(stopped.SecondsToIncreaseCadence>0,"Braking at high RPM should warn at very low speed");
        }
        Check(stopped.Fall==FallCause.Ambush,"Low road speed with high cadence must still trigger ambush");
        r=Running(); r.Grace=0;
        for(int i=0;i<1600;i++) {r.Distance=0; r.Tick(Dt,26,false,0);}
        Check(r.State==Stage.Rest,"Moderately low pace should allow recovery");
        r.Resume();
        while (r.State == Stage.Ready)
            r.Tick(Dt, 0, false, 0);
        r.Grace = 0;
        for (int i = 0; i < 300; i++)
            r.Tick(Dt, 0, false, 0);
        for (int i = 0; i < 50; i++)
            r.Tick(Dt, 60, false, 0);
        Check(r.LowTime == 0 && r.State == Stage.Riding && r.SecondsToIncreaseCadence == 0, "Stable recovery");
        var sim = new SimPedal();
        sim.Scroll(10, 5);
        sim.Scroll(-2, 5);
        Check(sim.Rhythm == 40, "Signed scroll");
        sim.Scroll(1000, 5);
        Check(sim.Rhythm == 200, "Scroll upper bound");
        sim.Scroll(-1000, 5);
        Check(sim.Rhythm == 0, "Scroll lower bound");
    }

    static void Serial()
    {
        var s = new PulseStream();
        void Feed(string str, float t)
        {
            var b = Encoding.ASCII.GetBytes(str);
            s.Feed(b, b.Length, t);
        }

        Feed("x\nBIKE1,200,7,1000000,1\n", 0);
        Check(s.PerMinute == 0, "Stale initial packet");
        Feed("BIKE1,300,", .1f);
        Feed("8,1000000,1\n", .11f);
        Check(s.PerMinute == 60, "Partial packet");
        Feed("BIKE1,400,8,50000,1\n", .2f);
        Check(s.PerMinute == 60, "Duplicate pulse");
        Feed(new string ('x', 90) + "\nBIKE2,1,9,1,1\n", .3f);
        Check(s.LastSeen == .2f, "Invalid heartbeat");
        Feed("BIKE1,500,8,1000000,0\n", .4f);
        Check(s.PerMinute == 0 && s.LastSeen == .4f, "Stopped but connected");
        Feed("BIKE1,50,0,25000,1\n", .5f);
        Check(s.PerMinute == 0 && s.Generation == 1, "Device restarted");
        s.Reset();
        Check(s.LastSeen < 0 && s.PerMinute == 0, "Disconnect");
    }

    static void SaveLoad()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "trilha-v1.json"), "{\"schema\":1,\"selected\":\"antigo\",\"profiles\":[{\"id\":\"antigo\",\"name\":\"João\"}],\"results\":[]}");
            var legacy = JsonUtility.FromJson<Profile>("{\"character\":1,\"kit\":{\"jersey\":2,\"helmet\":4}}");
            Check(legacy.character == RiderCharacter.Isa && legacy.bicycle == 0 && legacy.kit.jersey == 2 &&
                legacy.kit.helmet == 4 && legacy.kit.jerseyStyle == 0, "Legacy female rider and dyes");
            var store = new Records(path);
            Check(store.Current.kit.Equals(default(RiderKit)), "Legacy profile keeps original outfit");
            Check(store.Current.id == "antigo" && store.Current.character == RiderCharacter.Davi, "Legacy rider migration");
            string a = store.Current.id;
            var b = new Profile
            {
                name = "Segunda pessoa", character = RiderCharacter.Isa
            };
            store.Data.profiles.Add(b);
            string cat = Result.Group(1, 1, 0, false, false);
            store.Data.results.Add(new Result { profile = a, seed = 1, rules = 1, meters = 35 });
            store.Data.results.Add(new Result { profile = b.id, seed = 1, rules = 1, meters = 55 });
            store.Data.results.Add(new Result { profile = b.id, seed = 1, rules = 1, meters = 75, usb = true });
            store.Data.results.Add(new Result { profile = b.id, seed = 2, rules = 1, meters = 99, free = true });
            store.Save();
            store.Data.selected = b.id;
            store.Save();
            var disk = new Records(path);
            Check(disk.Current.id == b.id && disk.Current.character == RiderCharacter.Isa && disk.Best(cat, a) == 35 && disk.Ranking(cat).Count() == 2 && disk.Ranking(cat).First().meters == 55, "Persistent categories/profiles");
            File.WriteAllText(Path.Combine(path, "trilha-v1.json"), "{");
            var backup = new Records(path);
            Check(backup.Best(cat, a) == 35 && backup.Data.profiles.Count == 2, "Backup restore");
            backup.Save();
            Check(new Records(path).Best(cat, a) == 35, "Save after recovery");
        }
        finally
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
    }

    static void DrivetrainAndHoles()
    {
        foreach (int cycles in new[]
        {
            0,
            30,
            60,
            90,
            120,
            160,
            200
        }

        )
        {
            var r = Running();
            for (int i = 0; i < 480; i++)
            {
                r.Distance = 0;
                r.Tick(Dt, cycles, false, 0);
            }

            Check(Mathf.Abs(r.Speed * 3.6f - cycles * .387f) < .02f, "Cadence/gear ratio");
        }

        for (int region = 0; region < TrailWeather.Names.Length; region++)
        {
            var ride = new Ride(Course.RecordSeed, 0, 60, region);
            Check(ride.Course.FirstRegion == region, "Starting region");
            Check(TrailWeather.Woodland(0, region) == (region == 1 || region == 2), "Starting woodland");
        }

        string GroupFor(int version, bool free, int region) => Result.Group(1, version, 0, free, false, region);
        Check(GroupFor(2, true, 0) != GroupFor(2, true, 4), "Free starting regions share records");
        Check(GroupFor(2, false, 0) == GroupFor(2, false, 4) && GroupFor(1, true, 0) == GroupFor(1, true, 4), "Ranked or historical category changed");
        var course = new Course(Course.RecordSeed);
        var lengths = new System.Collections.Generic.HashSet<float>();
        for (int i = 0; i < 600; i++)
        {
            var s = course.At(i);
            if (s.Kind != Challenge.Holes)
                continue;
            for (int lane = 0; lane < 3; lane++)
            {
                if ((s.Mask & (1 << lane)) == 0)
                    continue;
                var h = s.Hole(lane);
                lengths.Add(h.Length);
                float mid = h.Start + h.Length * .5f;
                h.Edges(mid, out float a, out float b);
                Check(h.Start + h.Length <= s.Exit && h.Contains(mid, (a + b) * .5f) && !h.Contains(mid, a - .02f) && !h.Contains(mid, b + .02f) && !h.Contains(h.Start, b), "Visible hole/contact mismatch");
            }
        }

        Check(lengths.Count >= 8, "Repeated pit lengths");
        var profile = new Profile
        {
            keys = (string[])Controls.Keys.Clone(),
            pad = (string[])Controls.Pad.Clone()
        };
        Array.Resize(ref profile.keys, 7);
        Array.Resize(ref profile.pad, 7);
        profile.keys[0] = "a";
        Controls.Prepare(profile);
        Check(profile.keys[0] == "a" && profile.keys[7] == "f" && profile.pad[7] == "buttonNorth", "Binding migration");
    }

    public static string Main()
    {
        foreach (string path in new[] { "TrailColor", "SerraFinish", "SerraCanopy", "TrailSky" })
        {
            var shader = Resources.Load<Shader>(path);
            Check(shader && shader.isSupported, "Shader ausente: " + path);
            foreach (var message in UnityEditor.ShaderUtil.GetShaderMessages(shader))
                Check(message.severity != UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error, path + " " + message.message);
        }
        DrivetrainAndHoles();
        PursuitAndHill();
        Timing();
        Collisions();
        Serial();
        SaveLoad();
        int total = 0;
        foreach (int seed in new[]
        {
            Course.RecordSeed,
            127,
            -51403
        }

        )
        {
            var a = new Course(seed);
            var b = new Course(seed);
            for (int i = 0; i < 900; i++)
                Check(a.At(i).Kind == b.At(i).Kind && a.At(i).Mask == b.At(i).Mask && a.At(i).Mask < 7, "Seed mismatch");
            for (int level = 0; level < 3; level++) {CheckDistribution(seed,level); total += LongRide(seed,level);}
        }

        return $"OK: 64.8 km, {total} challenges, rests, collisions, timers, scroll, USB frames and save recovery.";
    }
}
