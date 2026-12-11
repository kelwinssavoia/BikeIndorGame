using UnityEngine;

namespace Trilha
{
    public enum Challenge
    {
        Holes,
        Log,
        Footbridge,
        Ramp,
        Bend,
        Hill,
        Jaguar, Snake, Deer, Bird, Hive, OpenTrail
    }

    // A jaguar encounter reserves two slots for an uninterrupted sprint.
    public readonly struct Section
    {
        public readonly Challenge Kind;
        public readonly int Index, Mask;
        public readonly float Gate, Exit;
        readonly uint variation;
        public readonly int RampTier;
        public readonly bool Slalom;
        public int RampKmh => RampTier == 3 ? 40 : 20 + RampTier * 7;
        public float RampSpeed => RampKmh / 3.6f;
        public float RampGap => 6 + 2 * RampTier;
        public float RampHeight => 1.05f + RampTier * .19f;
        public float RampRunup => 5 + RampTier;
        public float RampFlight => (RampGap + .85f) / RampSpeed;
        public int ExitLane => SafeLane == 0 ? AmbushBank : 0;
        public int ExitMask => 7 ^ (1 << (ExitLane + 1));
        public bool SecondGate(float d) => Slalom && d >= Gate + 9;
        public int HoleMask(float d) => SecondGate(d) ? ExitMask : Mask;
        public Section(int index, Challenge kind, int mask, float gate, float exit, uint variation, int tier = 0, bool slalom = false)
        {
            Index = index;
            Kind = kind;
            Mask = mask;
            Gate = gate;
            Exit = exit;
            this.variation = variation;
            RampTier = tier;
            Slalom = slalom;
        }

        public bool WildlifeZone => Kind == Challenge.Jaguar || Kind == Challenge.Hive;
        public float TreeStation => Exit - 7;
        public const float TreeRootOffset = 4.15f;
        public int AnimalLane => (int)((variation >> 4) % 3) - 1;
        public float AnimalStation => Gate + 1;
        public float AnimalSide(float distance)
        {
            float approach = distance - AnimalStation;
            float lane = AnimalLane * Course.Lane;
            switch (Kind)
            {
                case Challenge.Deer: return Mathf.Clamp(lane + AmbushBank * approach * .50f, -6.3f, 6.3f);
                case Challenge.Bird: return Mathf.Clamp(lane + AmbushBank * approach * .36f, -6, 6);
                case Challenge.Snake:
                    return Mathf.Lerp(AmbushBank*5.3f,lane,Mathf.SmoothStep(0,1,(approach+15)/12)) + .34f*Mathf.Sin(approach*.23f);
                default: return lane;
            }
        }
        public float AnimalHeight(float distance)
        {
            float delta = distance - AnimalStation;
            if (Kind == Challenge.Deer) return .10f + .83f * Mathf.Max(0,1 - delta*delta/39);
            if (Kind == Challenge.Bird) return 1.57f + Mathf.Min(2.9f,delta*delta*.018f);
            return Kind == Challenge.Hive ? 1.03f : .035f;
        }

        public int AmbushBank => (variation & 1) == 0 ? -1 : 1;
        public int TurnSign => (Mask & 1) == 0 ? 1 : -1;
        public TrailHole Hole(int lane, bool second = false) => new TrailHole(
            variation ^ ((uint)(lane + 1) * 2654435761u) ^ (second ? 0x9845ff13u : 0u),
            lane, second ? Gate + 14 : Gate, Slalom);
        public int SafeLane => (Mask & 1) == 0 ? -1 : (Mask & 2) == 0 ? 0 : 1;

        public float HillHeight(float d, float side)
        {
            if (Kind != Challenge.Hill) return 0;
            float ascent = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Gate - 9, Gate + 1, d));
            float descent = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Gate + 4, Gate + 12, d));
            float relative = side * SafeLane - Course.Lane;
            float slope = relative < 0
                ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.56f, 1.26f, -relative))
                : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.60f, 3.4f, relative));
            return 2.35f * ascent * descent * slope;
        }
    }

    public sealed class Course
    {
        public const int Length = 64, RecordSeed = 27183, Version = 8;
        public const float Lane = 2.25f;
        public readonly int Seed, FirstRegion, Spacing;
        readonly int difficulty;
        public readonly AdventureRun Story;
        public Course(int seed, int firstRegion = 0, int difficulty = 0, AdventureChapter chapter = null, int checkpoint = 0, bool broadcast = false)
        {
            Seed = seed;
            FirstRegion = Mathf.Clamp(firstRegion, 0, 4);
            this.difficulty = Mathf.Clamp(difficulty, 0, 2);
            Spacing = 40 - 4 * this.difficulty;
            if (chapter != null) Story = new AdventureRun(chapter, checkpoint, broadcast, Spacing);
        }

        public uint Hash(int index, int salt)
        {
            unchecked
            {
                uint x = (uint)(Seed + index * 747796405 + salt * 289133645);
                x ^= x >> 16;
                x *= 0x7feb352d;
                x ^= x >> 15;
                x *= 0x846ca68b;
                return x ^ (x >> 16);
            }
        }

        public Section At(int index)
        {
            if (Story != null) return Story.SectionAt(this, index);
            int block = Mathf.FloorToInt(index / 12f);
            int slot = index - block * 12;
            int chase = 5 + (int)(Hash(block, 11) % 3);
            if (slot == chase + 1) { index--; slot--; }
            uint variation = Hash(index, 73);
            int safe = (int)(Hash(index, 3) % 3);
            if (slot == chase)
                return new Section(index, Challenge.Jaguar, 0, index * Spacing + 4, (index + 2) * Spacing - 3, variation);

            int order = slot > chase ? slot - 2 : slot;
            // One hive per pair of blocks. Two ordinary manoeuvres separate it from the den.
            int pair=Mathf.FloorToInt(block/2f);
            bool hasHive=block==pair*2+(pair==0 ? 0 : (int)(Hash(pair,83)%2));
            int hiveSlot=block==0 ? 11 : 1+(int)(Hash(block,87)%2);
            var kind=Challenge.Hive;
            if(!hasHive || slot!=hiveSlot)
            {
                int count=hasHive ? 9 : 10;
                if(hasHive && slot>hiveSlot) order--;
                bool tutorial=block==0 && Seed==RecordSeed;
                int offset=tutorial ? 0 : (int)(Hash(block,8)%count);
                int step=tutorial || (Hash(block,9)&1)==0 ? 1 : 7;
                kind=Manoeuvres[(offset+step*order)%count];
            }
            if (kind == Challenge.Hill) safe = (variation & 1) == 0 ? 0 : 2;
            bool twoBlocked = kind == Challenge.Hill || index == 0 || Hash(index, 1) % 5 < Mathf.Min(5, 2 + index / 5);
            int mask = twoBlocked ? 7 ^ (1 << safe) : 1 << ((safe + 1) % 3);
            float gate = index * Spacing + 12 + 2 * (Hash(index, 7) % 4);
            float end = kind == Challenge.Bend ? 9 : kind == Challenge.Footbridge ? 3 : kind == Challenge.Ramp ? 5 : kind == Challenge.Hill || kind == Challenge.Holes ? 12 : 1;
            if (kind == Challenge.Hive)
            {
                gate=index*Spacing+11+Hash(index,87)%((uint)Spacing-18);
                end=3;
            }
            int tier = 0;
            if (kind == Challenge.Ramp)
            {
                // Introduce the takeoff before alternating the length of the ditch.
                tier = index < 6 ? 0 : 1 + (int)((variation + (uint)block) % (difficulty == 2 ? 3u : 2u));
                end = 6 + 2 * tier;
            }
            bool slalom = kind == Challenge.Holes && index >= (difficulty == 0 ? 10 : 5) && ((variation & 3) != 0 || difficulty == 2);
            if (slalom)
            {
                gate = index * Spacing + 8;
                end = 22;
                mask = 7 ^ (1 << safe);
            }
            return new Section(index, kind, mask, gate, gate + end, variation, tier, slalom);
        }

        static readonly Challenge[] Manoeuvres = { Challenge.Holes, Challenge.Hill, Challenge.Log, Challenge.Footbridge,
            Challenge.Ramp, Challenge.Bend, Challenge.Holes, Challenge.Footbridge, Challenge.Holes, Challenge.Log };

        struct CrossingCache
        {
            public bool Valid;
            public int Block;
            public Section? Encounter;
        }
        readonly CrossingCache[] crossings=new CrossingCache[4];

        public Section? TrailAnimal(int block)
        {
            if(block<0 || Story != null) return null;
            ref var cached=ref crossings[block%crossings.Length];
            if(!cached.Valid || cached.Block!=block)
                cached=new CrossingCache { Valid=true, Block=block, Encounter=ChooseCrossing(block) };
            return cached.Encounter;
        }

        Section? ChooseCrossing(int block)
        {
            int start=(int)(Hash(block,117)%9);
            for(int i=0;i<9;i++)
            {
                int index=block*12+2+(start+i*5)%9;
                var previous=At(index-1);
                var next=At(index);
                if(previous.WildlifeZone || next.WildlifeZone || At(index-2).WildlifeZone || At(index+1).WildlifeZone)
                    continue;
                // Keep takeoffs, landings and braking approaches free of crossings.
                if(previous.Kind==Challenge.Ramp || next.Kind==Challenge.Ramp || next.Kind==Challenge.Bend) continue;
                float first=previous.Exit+12;
                float last=next.Gate-(next.Kind==Challenge.Hill ? 9 : 0)-15;
                var earlier=At(index-3);
                var later=At(index+2);
                if(earlier.WildlifeZone) first=Mathf.Max(first,earlier.Exit+2*Spacing);
                if(later.WildlifeZone) last=Mathf.Min(last,later.Gate-2*Spacing);
                if(last<first) continue;
                float station=Mathf.Lerp(first,last,(Hash(index,119)%1001)/1000f);
                int group=block/3;
                int direction=(Hash(group,113)&1)==0 ? 1 : 2;
                int speciesDraw=((int)(Hash(group,121)%3)+direction*(block%3))%3;
                var species=(Challenge)((int)Challenge.Snake+speciesDraw);
                return new Section(index,species,0,station-1,station+1,Hash(index,123));
            }
            return null;
        }

        public Section? TrailAnimalNear(float distance) => TrailAnimal(Mathf.FloorToInt(distance/(12*Spacing)));

        public Section Here(float distance) => At(Mathf.FloorToInt(distance / Spacing));
        public Section Ahead(float distance)
        {
            var s = Here(distance);
            return distance > s.Exit ? At(s.Index + (s.Kind == Challenge.Jaguar ? 2 : 1)) : s;
        }

        public Section NextJaguar(float distance)
        {
            if (Story != null) return new Section(-1, Challenge.OpenTrail, 0, float.PositiveInfinity, float.PositiveInfinity, 0);
            int block = Mathf.FloorToInt(distance / (12 * Spacing));
            int Slot(int group) => group * 12 + 5 + (int)(Hash(group, 11) % 3);
            var s = At(Slot(block));
            return distance <= s.Gate ? s : At(Slot(block + 1));
        }

        public Section NearbyEscapeTree(float distance) => NextJaguar(Mathf.Max(0,distance-2*Spacing-64));

        public Vector3 Center(float d)
        {
            float phase = (Seed % 131) * .05f;
            float x = 7.4f * Mathf.Sin(d * .053f + phase) + 12.5f * Mathf.Sin(d * .024f - phase);
            var s = Here(d);
            if (s.Kind == Challenge.Bend && s.Index >= 0)
            {
                float t = Mathf.Clamp01((d - s.Gate + 10) / 23);
                float wave = Mathf.Sin(Mathf.PI * t);
                x += ((s.Mask & 1) == 0 ? -9 : 9) * wave * wave;
            }

            return new Vector3(x, 2.7f * Mathf.Sin(d * .042f + phase) + 2.9f * Mathf.Sin(d * .018f), d);
        }

        public Quaternion Heading(float d) => Quaternion.LookRotation(Center(d + .2f) - Center(d - .2f), Vector3.up);
        public Vector3 Point(float d, float side, float up = 0) => Center(d) + Heading(d) * Vector3.right * side + Vector3.up * up;
    }
}
