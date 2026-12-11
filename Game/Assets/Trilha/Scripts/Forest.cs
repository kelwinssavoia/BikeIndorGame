using UnityEngine;

namespace Trilha
{
    public sealed partial class Forest
    {
        const int Count = 5;
        readonly Mesh[] chunks = new Mesh[Count];
        readonly Transform[] chunksAt = new Transform[Count];
        readonly int[] indices = new int[Count];
        readonly Geometry g = new Geometry();
        readonly Mesh[] canopies=new Mesh[Count];
        readonly Geometry leaves=new Geometry();
        readonly string[] trees =
        {
            "tree_pineRoundF",
            "Tree_4_A",
            "Tree_3_C",
            "Tree_1_C",
            "tree_pineRoundF",
            "Tree_4_C"
        };
        Course course;
        int wave;
        int localStart;
        Vector3 P(float d, float side, float height = 0)
        {
            Vector3 point = course.Point(d, side, height);
            // Distant valley walls follow the valley floor without folding around sharp bends.
            if (Mathf.Abs(side) > 8)
            {
                Vector3 broad = course.Center(d) + new Vector3(side, height, 0);
                point = Vector3.Lerp(point, broad, Mathf.InverseLerp(8, 24, Mathf.Abs(side)));
            }

            if (Mathf.Abs(side) < 5.65f)
                point.y += course.Here(d).HillHeight(d, side);
            point.z -= localStart;
            return point;
        }

        public Forest(Transform parent, Material mat)
        {
            var foliage=new Material(Resources.Load<Shader>("SerraCanopy"));
            foliage.SetTexture("_Atlas",Resources.Load<Texture2D>("Serra/Canopy"));
            for (int i = 0; i < Count; i++)
            {
                chunks[i] = Geometry.Attach(parent, "Bosque " + i, mat, out chunksAt[i]);
                canopies[i]=Geometry.Attach(chunksAt[i],"Copas",foliage,out _);
            }
        }

        public void Show(Course route, float distance)
        {
            if (course != route)
            {
                course = route;
                wave = route.Story?.Passed ?? 0;
                for (int i = 0; i < Count; i++)
                    indices[i] = int.MinValue;
            }
            else if (course.Story != null && wave != course.Story.Passed)
            {
                wave = course.Story.Passed;
                // A win schedules the next approach beyond the rider. Refresh only
                // prebuilt chunks containing new obstacles or their signs.
                if (!course.Story.Complete)
                    for (int i = 0; i < Count; i++)
                        if (indices[i] >= course.Story.FirstChange / Course.Length)
                            indices[i] = int.MinValue;
            }

            int first = Mathf.FloorToInt(distance / Course.Length) - 1;
            for (int i = first; i < first + Count; i++)
            {
                int slot = (i % Count + Count) % Count;
                if (indices[slot] != i)
                {
                    Build(i, chunks[slot]);
                    indices[slot] = i;
                }

                chunksAt[slot].localPosition = new Vector3(0, 0, i * Course.Length - distance);
            }
        }

        static float Verge(float d, int side) => 3.69f + .19f * Mathf.Sin(d * .54f + side) + .12f * Mathf.Sin(d * .97f - side);
        static float Shelf(float d, int side)
        {
            float natural=(side < 0 ? 8.85f : 10.8f) + 2.45f * Mathf.Sin(d * .075f + side) + .82f * Mathf.Cos(d * .19f);
            return side<0 ? Mathf.Lerp(natural,17.6f,YardShelf(d)) : natural;
        }
        static float Bluff(float d) => 3.55f + 2.5f * Mathf.Sin(d * .061f) + .61f * Mathf.Sin(d * .19f);
        static float FarBank(float d) => 23.6f + 3.8f * Mathf.Sin(d * .061f + .4f) + 1.5f * Mathf.Cos(d * .14f);
        static float FarMeadow(float d) => 1.15f + 1.32f * Mathf.Sin(d * .063f) + .73f * Mathf.Sin(d * .13f);
        static float WaterLevel(float d) => -1.6f + .41f * Mathf.Cos(d * .04f);
        float Floor(float d, float x)
        {
            int side = x < 0 ? -1 : 1;
            float ax = Mathf.Abs(x), bank = Shelf(d, side);
            float rise = side < 0 ? Bluff(d) : WaterLevel(d);
            if (ax < bank)
                return Mathf.Lerp(-.04f, .23f, Mathf.InverseLerp(Verge(d, side), bank, ax));
            if (ax < bank + 2)
                return Mathf.Lerp(.23f, rise, Mathf.InverseLerp(bank, bank + 2, ax));
            if (side > 0 && ax > FarBank(d))
                return Mathf.Lerp(WaterLevel(d), FarMeadow(d), Mathf.InverseLerp(FarBank(d), FarBank(d) + 4.5f, ax));
            return rise;
        }

        void Road(float d, float end, float a, float b, float c, float e)
        {
            g.Road(P(d, a), P(end, b), P(end, c), P(d, e), a, b, c, e, d, end);
        }

        void Ground(float d, float end, float a, float b, float c, float e, int ink, byte surface)
        {
            g.Surface = surface;
            Vector3 v0 = P(d, a, Floor(d, a)), v1 = P(end, b, Floor(end, b)), v2 = P(end, c, Floor(end, c)), v3 = P(d, e, Floor(d, e));
            if (c > b)
                g.Quad(v0, v1, v2, v3, ink);
            else
                g.Quad(v3, v2, v1, v0, ink);
            g.Surface = 0;
        }

        void Margins(float d, float end)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = side * Verge(d, side), nextEdge = side * Verge(end, side);
                float bank = side * Shelf(d, side), nextBank = side * Shelf(end, side);
                Ground(d, end, side * 3.5f, side * 3.5f, nextEdge, edge, 0xBF8659, 3);
                Ground(d, end, edge, nextEdge, nextBank, bank, 0x91B958, 2);
                if (side < 0)
                {
                    // Broken topsoil cap, exposed ochre rock and a talus foot.
                    Vector3 Face(float z, float t)
                    {
                        float shelf = Shelf(z, -1);
                        float relief = .91f * Mathf.Sin(z * .67f) + .64f * Mathf.Cos(z * .94f);
                        float xx = -shelf - t * 2.14f + relief * Mathf.Sin(t * Mathf.PI) + .23f * Mathf.Sin(z * .72f) * t;
                        return P(z, xx, Mathf.Lerp(.23f, Bluff(z), t));
                    }

                    void Band(float low, float high, int color, byte surface)
                    {
                        g.Surface = surface;
                        g.Quad(Face(d, high), Face(end, high), Face(end, low), Face(d, low), color);
                    }

                    Band(0, .21f, 0xAD7858, 3);
                    Band(.21f, .82f, 0xCC8B68, 3);
                    Band(.82f, .94f, 0xD99D70, 3);
                    Band(.94f, 1, 0x86B966, 2);
                    Ground(d, end, bank - 2.14f, nextBank - 2.14f, -48, -48, 0x80AA66, 2);
                }
                else
                {
                    float far = FarBank(d), farNext = FarBank(end);
                    Ground(d, end, bank, nextBank, nextBank + 2, bank + 2, 0xC28B62, 3);
                    Ground(d, end, bank + 2, nextBank + 2, farNext, far, 0x70C5BC, 4);
                    Ground(d, end, far, farNext, farNext + 4.5f, far + 4.5f, 0xADB178, 2);
                    Ground(d, end, far + 4.5f, farNext + 4.5f, 48, 48, 0x79A962, 2);
                }
            }
        }

        void RoadLane(Section section, int lane, float d, float end)
        {
            float x = (lane - 1) * Course.Lane;
            float l = lane == 0 ? -3.55f : x - Course.Lane * .5f, r = lane == 2 ? 3.55f : x + Course.Lane * .5f;
            if (section.Kind == Challenge.Hill && d + 2 > section.Gate - 9 && d < section.Exit)
            {
                for (float z = d; z < end; z++)
                    for (int strip = 0; strip < 6; strip++)
                    {
                        float a = Mathf.Lerp(l, r, strip / 6f), b = Mathf.Lerp(l, r, (strip + 1) / 6f);
                        g.Road(P(z, a), P(z + 1, a), P(z + 1, b), P(z, b), a, a, b, b, z, z + 1);
                    }
                return;
            }
            if (section.Kind == Challenge.Ramp && d >= section.Gate && d < section.Gate + section.RampGap)
            {
                g.Surface = 3;
                g.Quad(P(d, l, -1.6f), P(end, l, -1.6f), P(end, r, -1.6f), P(d, r, -1.6f), 0x66432F);
                if(lane!=1)
                {
                    float edge=lane==0 ? l : r;
                    g.Quad(P(d,edge),P(end,edge),P(end,edge,-1.6f),P(d,edge,-1.6f),0x995F43);
                }
                if(Mathf.Abs(d-section.Gate)<.01f)
                    g.Quad(P(d,l,section.RampHeight),P(d,r,section.RampHeight),P(d,r,-1.6f),P(d,l,-1.6f),0x84523B);
                g.Surface = 0;
                return;
            }

            var hole = section.Hole(lane, section.SecondGate(d + 1));
            if (section.Index < 0 || section.Kind != Challenge.Holes || (section.HoleMask(d + 1) & (1 << lane)) == 0 || end <= hole.Start || d >= hole.Start + hole.Length)
            {
                Road(d, end, l, l, r, r);
                return;
            }

            for (float z = d; z < end; z += .5f)
            {
                hole.Edges(z, out float a, out float b);
                hole.Edges(z + .5f, out float c, out float e);
                Road(z, z + .5f, l, l, c, a);
                Road(z, z + .5f, b, e, r, r);
                float mid = (a + b) * .5f, midNext = (c + e) * .5f;
                float h = -(b - a) * .56f * hole.Depth, hn = -(e - c) * .56f * hole.Depth;
                void Wall(float lip, float nextLip, bool right)
                {
                    float inner = Mathf.Lerp(lip, mid, .28f), nextInner = Mathf.Lerp(nextLip, midNext, .28f);
                    void Strip(Vector3 a, Vector3 b, Vector3 c, Vector3 e, int color)
                    {
                        if (right) g.Quad(e, c, b, a, color);
                        else g.Quad(a, b, c, e, color);
                    }

                    Strip(P(z, lip), P(z + .5f, nextLip), P(z + .5f, nextInner, hn * .52f), P(z, inner, h * .52f), 0xA26543);
                    Strip(P(z, inner, h * .52f), P(z + .5f, nextInner, hn * .52f), P(z + .5f, midNext, hn), P(z, mid, h), 0x65402F);
                }

                g.Surface = 3;
                Wall(a, c, false);
                Wall(b, e, true);
                g.Surface = 0;
            }
        }

        void Build(int index, Mesh mesh)
        {
            localStart = index * Course.Length;
            var r = new System.Random((int)course.Hash(index, 12));
            float Next(float a, float b) => a + (float)r.NextDouble() * (b - a);
            void Plant(string name, float d, float x, float size, float breadth = 1)
            {
                if(Yard(index) && d-localStart>4 && d-localStart<60 && x < -4.65f && x > -16.5f) return;
                if (size > 1 && Mathf.Abs(x) < 6)
                {
                    var next = course.Ahead(d);
                    if (Mathf.Abs(d - SignStation(next)) < 4 && x > 0)
                        return;
                }
                var section=course.Here(d);
                if(section.Kind==Challenge.Jaguar && Mathf.Abs(d-section.TreeStation)<3.6f && Mathf.Abs(x-section.AmbushBank*Section.TreeRootOffset)<2.4f) return;
                var den=course.NextJaguar(d-3);
                if (den.Gate-d < 14 && Mathf.Abs(x-den.AmbushBank*5.05f)<2.1f && size>1.8f) return;
                var foot=P(d,x,Floor(d,x)-.035f);
                float angle=Next(0,360);
                bool fern=name=="Bush_1_E" || name=="Grass_2_D" || name=="grass_large";
                if(fern || name.StartsWith("Tree_",System.StringComparison.Ordinal) || name.StartsWith("tree_",System.StringComparison.Ordinal))
                {
                    int variant=(fern ? 4 : name=="tree_pineRoundF" ? 0 : 2)+(angle>=180 ? 1 : 0);
                    float height=size*(fern ? .45f : variant<2 ? 1.9f : 1.50f);
                    var center=foot+Vector3.up*(height*.49f);
                    var bearing=Quaternion.Euler(0,angle%40-20,0);
                    float width=height*(fern ? .81f : variant<2 ? .37f : .52f)*breadth;
                    var tile=new Rect((variant%2)*.5f+.001f,(.75f-.25f*(variant/2))+.0005f,.498f,.249f);
                    leaves.Billboard(center,bearing*Vector3.right*width,Vector3.up*(height*.5f),tile);
                    leaves.Billboard(center,bearing*Vector3.forward*width,Vector3.up*(height*.5f),tile);
                    return;
                }
                g.Stamp(name,foot,new Vector3(size*breadth,size,size*breadth),Quaternion.Euler(0,angle,0));
            }

            for (int k = 0; k < Course.Length; k += 2)
            {
                float d = localStart + k;
                var section = course.Here(d);
                Margins(d, d + 2);
                for (int lane = 0; lane < 3; lane++)
                    RoadLane(section, lane, d, d + 2);
            }

            bool dense = TrailWeather.Woodland(course.Story != null ? 0 : localStart + 32, course.FirstRegion);
            int treesInCell = dense ? 102 : 58;
            for (int i = 0; i < treesInCell; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float d = localStart + Next(.1f, 63.9f);
                float bank = Shelf(d, side), x;
                if (i % 3 == 0)
                    x = Next(dense ? 4.95f : 5.75f, bank - .15f);
                else if (side < 0)
                    x = Next(bank + 2.4f, 34);
                else
                    x = Next(FarBank(d) + 4.7f, 46);
                float size = Next(2.95f, dense ? 6.8f : 5.65f);
                Plant(trees[r.Next(trees.Length)], d, side * x, size, Next(.88f, 1.32f));
            }

            for (int i = 0; i < 32; i++)
            {
                float d = localStart + Next(.2f, 63.8f);
                int side = i % 3 == 0 ? 1 : -1;
                float x = side * Next(4.28f, 8.5f);
                if (i % 5 == 0)
                    Plant("Rock_3_E", d, x, Next(.75f, 1.45f));
                else if (i % 4 == 0)
                    Plant("Bush_1_E", d, x, Next(1.05f, 2.6f));
                else
                    Plant("Rock_1_J", d, x, Next(.25f, .75f));
            }

            for (int i = 0; i < 85; i++)
            {
                float d = localStart + Next(.4f, 63.4f), x = (i % 2 == 0 ? -1 : 1) * Next(3.86f, 8.2f);
                Plant(i % 4 == 0 ? "grass_large" : "Grass_2_D", d, x, Next(1.2f, 2.6f));
                if (i % 5 == 0)
                {
                    string flowers = i % 3 == 0 ? "flower_redA" : i % 3 == 1 ? "flower_yellowA" : "flower_purpleA";
                    for (int n = 0; n < 4; n++)
                        Plant(flowers, d + Next(-.45f, .45f), x + Next(-.32f, .32f), Next(1.25f, 2.2f));
                }
            }

            for (int i = 0; i < 5; i++)
            {
                float d = localStart + Next(2, 61), bank = Shelf(d, -1);
                g.Surface = 3;
                g.Stamp("Rock_3_Q", P(d, -bank - .8f, .35f + Bluff(d) * .39f), new Vector3(2.1f, Mathf.Max(1.3f, Bluff(d) * .91f), 3.7f), Quaternion.Euler(3, Next(-28, 28), -8), 0xCA8C69);
                g.Surface = 0;
                for (int n = 0; n < 3; n++)
                {
                    float z = d + n * .8f, x = -bank + .7f * n;
                    Plant(n == 0 ? "Rock_3_Q" : "Rock_3_E", z, x, Next(1.1f, 2.65f));
                }
            }

            for (int i = 0; i < 17; i++)
            {
                float d = localStart + Next(0, 63), x = Next(Shelf(d, 1) + 2.1f, FarBank(d));
                Plant(i % 4 == 0 ? "Rock_2_G" : "rock_largeA", d, x, Next(.65f, 1.85f));
            }

            // Pine stands and fern beds follow the verge in clusters.
            for (int stand = 0; stand < 6; stand++)
            {
                int side = stand % 2 == 0 ? -1 : 1;
                float d = localStart + stand * 10 + Next(1, 6);
                float x = side * (Verge(d, side) + Next(1.05f, 2.4f));
                Plant("tree_pineRoundF", d, x, Next(3.6f, 6.3f), .96f);
                Plant("Tree_4_A", d + 1.4f, x + side * 1.15f, Next(2.1f, 3.7f));
                for (int tuft = 0; tuft < 8; tuft++)
                {
                    float z = d + Next(-2.8f, 2.8f);
                    float offset = side * (Verge(z, side) + Next(.04f, 1.35f));
                    Plant(tuft % 3 == 0 ? "Bush_1_E" : "grass_large", z, offset, Next(.8f, 1.8f));
                }
            }

            // Exposed stones and grass fingers break the clay-to-meadow boundary.
            for (int i = 0; i < 46; i++)
            {
                float d = localStart + Next(.4f, 63.4f);
                int side = i % 2 == 0 ? -1 : 1;
                float edge = Verge(d, side);
                float x = side * (edge + Next(-.58f, .18f));
                float zScale = Next(.13f, .42f), w = Next(.045f, .19f);
                g.Surface = 2;
                g.Tri(P(d - zScale, side * (edge + .15f), .024f), P(d + zScale, side * (edge + .15f), .024f), P(d, x, .023f), Geometry.Paint(0x94AB61));
                g.Surface = 0;
                if (i % 2 == 0)
                    g.Stamp("Rock_1_J", P(d, x - side * .23f, .012f), new Vector3(w, w * .54f, w * 1.4f), Quaternion.Euler(0, Next(0, 360), 0));
            }

            // Close, irregular grass stems give the eye a stationary reference for speed.
            for (int tuft=0; tuft<34; tuft++)
            {
                float z=localStart+(tuft+.35f)*Course.Length/34;
                int side=(tuft%2==0 ? -1 : 1);
                var den=course.NextJaguar(z-3);
                if (den.Gate-z<7 && side==den.AmbushBank) continue;
                float x=side*(3.56f+.16f*Mathf.Sin(z*.72f));
                for (int stem=0; stem<5; stem++)
                {
                    float zz=z+stem*.08f, xx=x+side*.045f*stem;
                    var basePoint=P(zz,xx,.028f);
                    float height=.20f+.31f*Mathf.Abs(Mathf.Sin(zz*1.17f+stem*1.92f));
                    var tip=P(zz+.10f,xx-side*(.10f+.04f*stem),height);
                    var rib=Vector3.Lerp(basePoint,tip,.59f)+Vector3.up*.055f;
                    var width=course.Heading(zz)*Vector3.forward*.035f;
                    g.Quad(basePoint,rib-width,tip,rib+width,stem%3==0 ? 0xA0AC66 : 0x748E4D);
                }
            }
            // Small patches of exposed gravel pass close to the lens at riding speed.
            for (int patch=0; patch<22; patch++)
            {
                float d=localStart+(patch+.33f)*Course.Length/22;
                var section=course.Here(d);
                if (d>section.Gate-6 && d<section.Exit+1) continue;
                int verge=patch%2==0 ? -1 : 1;
                float x=verge*(3.04f+.20f*Mathf.Sin(patch*2.42f+index));
                for (int stone=0; stone<4; stone++)
                {
                    float z=d+stone*.14f, w=.10f+.09f*Mathf.Abs(Mathf.Sin(z*.83f));
                    g.Stamp("Rock_1_J",P(z,x+.16f*Mathf.Sin(stone*2f),.016f),new Vector3(w,w*.38f,w*1.6f),course.Heading(z)*Quaternion.Euler(0,stone*31,0),0xB9916B);
                }
            }
            if ((index & 1) == 0)
            {
                float d = localStart + 18;
                Plant("log_stack", d, 5.8f, 2.15f);
                Plant("stump_old", d + 4, -5.1f, 1.9f);
                Waterfall(localStart + 40);
            }

            Fence(localStart + ((index & 1) == 0 ? 22 : 1), (index & 1) == 0 ? -1 : 1);
            if (index >= 0)
                for (int slot = localStart / course.Spacing; slot * course.Spacing < localStart + Course.Length; slot++)
                {
                    var feature = course.At(slot);
                    if (feature.Kind != Challenge.OpenTrail && feature.Index == slot && feature.Gate >= localStart && feature.Gate < localStart + Course.Length)
                        Obstacle(feature);
                }
            leaves.Apply(canopies[(index%Count+Count)%Count]);
            DrawYard(index);
            g.Apply(mesh);
        }

        void Waterfall(float d)
        {
            // The rock face meanders along z. Trace its actual profile on both sides
            // of the stream so the sheet stays in front of protruding ledges.
            Vector3 Stream(float across, float height)
            {
                float z = d + across * Mathf.Lerp(1.4f, .84f, height);
                float shelf = Shelf(z, -1);
                float lip = -shelf - 2.14f * height;
                float relief = .91f * Mathf.Sin(z * .67f) + .64f * Mathf.Cos(z * .94f);
                float rock = lip + relief * Mathf.Sin(height * Mathf.PI) + .23f * Mathf.Sin(z * .72f) * height;
                float x = Mathf.Max(rock + .52f, lip + .66f) + .17f * (1 - height);
                return P(z, x, Mathf.Lerp(.35f, Bluff(z) + .22f, height));
            }

            g.Surface = 5;
            float[] edges = { -1, -.89f, -.54f, -.36f, .21f, .37f, .88f, 1 };
            int[] water = { 0xE0F7F1, 0x82D7D9, 0xBFEFEB, 0x75CDCF, 0xB4E8E2, 0x8ADBD8, 0xD5F3ED };
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f, b = (i + 1) / 6f;
                for (int k = 0; k < water.Length; k++)
                    g.Quad(Stream(edges[k], a), Stream(edges[k + 1], a), Stream(edges[k + 1], b), Stream(edges[k], b), water[k]);
            }

            float x = Shelf(d, -1);
            g.Surface = 4;
            g.Oval(P(d, -x + 1.24f, .28f), new Vector3(1.42f, .08f, 2.04f), 0x73C9C4, 14, 3);
            g.Surface = 0;
            for (int n = 0; n < 10; n++)
                g.Oval(Stream(-.96f + n * .21f, 0), new Vector3(.29f, .12f, .27f), 0xCBEBE6, 7, 3);
        }

        void Fence(float start, int side)
        {
            for (int i = 0; i < 6; i++)
            {
                float d = start + i * 3.3f, x = side * (Verge(d, side) + .64f), next = side * (Verge(d + 3.3f, side) + .64f);
                g.Beam(P(d, x), P(d, x, 1.06f), .096f, .082f, 0x895530, 6);
                if (i == 5)
                    break;
                for (int rail = 0; rail < 2; rail++)
                    g.Beam(P(d, x, .45f + rail * .43f), P(d + 3.3f, next, .47f + rail * .43f), .072f, .084f, 0xB98248, 6);
            }
        }

        // A raised walking trail crosses the bike trail. The approach ramps
        // return to the forest floor outside the three rideable lanes.
        void Footbridge(float d)
        {
            float Deck(float x) => Mathf.Lerp(2.07f, .22f, Mathf.InverseLerp(4.5f, 9, Mathf.Abs(x)));
            Vector3 At(float x, float z, float offset = 0) => P(d + z, x, Deck(x) + offset);
            for (int plank = 0; plank < 48; plank++)
            {
                float x = -9 + plank * .375f, next = x + .362f;
                float lip = .04f * Mathf.Sin(plank * 3.41f);
                float back = 3.2f + .04f * Mathf.Cos(plank * 1.75f);
                int wood = plank % 5 == 0 ? 0xAE8053 : plank % 3 == 0 ? 0xD2A06E : 0xC79360;
                g.Quad(At(x, lip), At(x, back), At(next, back), At(next, lip), wood);
                g.Quad(At(next, lip), At(next, lip, -.12f), At(x, lip, -.12f), At(x, lip), 0x9A6E48);
                g.Quad(At(x, back, -.12f), At(next, back, -.12f), At(next, back), At(x, back), 0xA27750);
                g.Quad(At(x, lip, -.12f), At(next, lip, -.12f), At(next, back, -.12f), At(x, back, -.12f), 0x77543B);
            }
            for (int edge = 0; edge < 2; edge++)
            {
                float z = edge == 0 ? .17f : 3;
                for (int post = -4; post <= 4; post++)
                {
                    float x = post * 2.25f;
                    g.Beam(At(x, z), At(x, z, .93f), .065f, .062f, 0x855C3C, 6);
                    if (post == 4) break;
                    float next = x + 2.25f;
                    g.Beam(At(x, z, .90f), At(next, z, .90f), .065f, .065f, 0xCCA374, 6);
                    g.Beam(At(x, z, .46f), At(next, z, .46f), .036f, .036f, 0x99734C, 5);
                    g.Beam(At(x, z, -.21f), At(next, z, -.21f), .135f, .135f, 0x725039, 6);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                for (int n = 0; n < 3; n++)
                    g.Stamp("Rock_3_Q", P(d + n * 1.65f, side * 4.7f, .38f), new Vector3(2.1f, 3.2f, 2.6f), course.Heading(d) * Quaternion.Euler(0, n * side * 16, 0), 0xA79178);
                for (int n = 0; n < 2; n++)
                {
                    float x = side * 4.14f, z = .19f + 2.8f * n;
                    g.Beam(P(d + z, x), At(x, z, -.15f), .17f, .16f, 0x785338, 6);
                    g.Beam(At(x, z, -.95f), At(x - side * .7f, z, -.23f), .093f, .085f, 0x8C6745, 5);
                }
            }
        }

        float SignStation(Section section)
        {
            if(section.Kind==Challenge.Hive) return Mathf.Max(3, course.Spacing*section.Index+1);
            float lead = section.Kind == Challenge.Bend ? 21 : section.Kind == Challenge.Ramp ? 16 : 12;
            return Mathf.Max(3, section.Gate - lead);
        }

        static int SignTile(Section section)
        {
            switch (section.Kind)
            {
                case Challenge.Ramp: return 0;
                case Challenge.Bend: return section.TurnSign < 0 ? 1 : 2;
                case Challenge.Holes:
                    if (!section.Slalom) return 4 + section.SafeLane;
                    if (section.SafeLane != 0) return section.SafeLane < 0 ? 9 : 10;
                    return section.ExitLane < 0 ? 11 : 12;
                case Challenge.Hill: return 7 + section.SafeLane;
                case Challenge.Log: return 13;
                case Challenge.Footbridge: return 14;
                default: return section.WildlifeZone ? 15 : -1;
            }
        }

        void TrailSign(Section section)
        {
            int tile=SignTile(section);
            if(tile<0) return;
            float station = SignStation(section);
            bool speedSign = section.Kind == Challenge.Ramp || section.Kind == Challenge.Bend;
            var post = P(station, 4.03f);
            var face = Vector3.ProjectOnPlane(P(station-10,0)-post,Vector3.up).normalized;
            var right = Vector3.Cross(face,Vector3.up);
            float size = speedSign ? 1.04f : .74f;
            var origin = post + Vector3.up * (1.13f + size);
            var up = Vector3.up * size;
            g.Beam(post, origin + up*.86f, .082f, .067f, 0x816241, 7);
            var center = origin + face*.09f;
            g.SignFace(center,right*size,up,tile);
            if (!speedSign) return;

            // The posted limit is read from the same section as the takeoff or corner.
            int speed = section.Kind == Challenge.Ramp ? section.RampKmh : Mathf.RoundToInt(Ride.BendLimit*3.6f);
            var number = center - up*.25f + face*.012f;
            var digitRight = right * size * .21f;
            g.SignFace(number-digitRight,digitRight,up*.316f,16+speed/10,true);
            g.SignFace(number+digitRight,digitRight,up*.316f,16+speed%10,true);
        }

        void Obstacle(Section s)
        {
            float d = s.Gate;
            TrailSign(s);
            switch (s.Kind)
            {
                case Challenge.Hive:
                    float bank=s.AnimalLane==0 ? s.AmbushBank : s.AnimalLane;
                    float xHive=s.AnimalLane*Course.Lane;
                    var fork=P(s.AnimalStation+.4f,bank*4.3f,2.9f);
                    var elbow=P(s.AnimalStation+.18f,(xHive+bank*4.3f)*.5f,2.52f);
                    g.Beam(P(s.AnimalStation+.7f,bank*4.66f),fork,.23f,.15f,0x7D563A);
                    g.Beam(fork,elbow,.16f,.098f,0x785437);
                    g.Beam(elbow,P(s.AnimalStation,xHive,2.03f),.10f,.044f,0x835E41);
                    break;
                case Challenge.Jaguar:
                    for (int clump=0; clump<10; clump++)
                    {
                        float z=d-2.35f+clump*.50f, x=s.AmbushBank*(4.25f+(clump%3)*.95f);
                        Vector3 basePoint=P(z,x,.04f);
                        for (int leaf=0;leaf<8;leaf++)
                        {
                            float a=leaf*.7854f+clump*2.1f;
                            Vector3 outwards=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                            Vector3 cross=new Vector3(outwards.z,0,-outwards.x)*.09f;
                            Vector3 rib=basePoint+outwards*.33f+Vector3.up*(.31f+.13f*Mathf.Sin(a));
                            Vector3 tip=basePoint+outwards*(.61f+.14f*Mathf.Cos(clump))+Vector3.up*.27f;
                            g.Quad(basePoint,rib-cross,tip,rib,0x427F54);
                            g.Quad(basePoint,rib,tip,rib+cross,0x62A16D);
                        }
                    }
                    g.Stamp("Bush_1_E",P(d+.8f,s.AmbushBank*6.3f,.08f),new Vector3(2.7f,2.3f,2.8f),course.Heading(d));
                    break;
                case Challenge.Log:
                    g.Stamp("meshy_log", P(d + .5f, 0, .31f), new Vector3(7.1f, 1.85f, 2.3f), course.Heading(d));
                    break;
                case Challenge.Hill:
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        if (lane == s.SafeLane) continue;
                        for (int layer = 0; layer < 4; layer++)
                        {
                            float x = lane * Course.Lane + .10f * Mathf.Sin(layer + lane);
                            float z = d + .85f + layer * 1.85f;
                            g.Surface = 3;
                            g.Stamp("Rock_3_Q", P(z, x, .67f), new Vector3(1.72f, 2.7f + .6f * Mathf.Sin(layer + lane), 2.35f), course.Heading(z) * Quaternion.Euler(0, layer * 17, 0), layer % 2 == 0 ? 0xB38A74 : 0x978375);
                            g.Surface = 0;
                        }
                    }
                    break;
                case Challenge.Footbridge:
                    Footbridge(d);
                    break;
                case Challenge.Ramp:
                    float runup = s.RampRunup, lip = s.RampHeight;
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f, b = (i + .96f) / 16f;
                        g.Quad(P(d - runup + a * runup, -3.5f, a * lip + .02f), P(d - runup + b * runup, -3.5f, b * lip + .02f),
                            P(d - runup + b * runup, 3.5f, b * lip + .02f), P(d - runup + a * runup, 3.5f, a * lip + .02f), i % 3 == 0 ? 0xB5804F : 0xCA9360);
                    }
                    for (int side = -1; side <= 1; side += 2)
                        g.Beam(P(d - runup, 3.5f * side), P(d, 3.5f * side, lip), .13f, .13f, 0x98603C);
                    g.Quad(P(d + s.RampGap, -3.55f), P(d + s.RampGap, 3.55f), P(d + s.RampGap, 3.55f, -1.65f), P(d + s.RampGap, -3.55f, -1.65f), 0x995F43);
                    break;
                case Challenge.Bend:
                    for (int i = 0; i < 4; i++)
                    {
                        float z = d + i * 4;
                        float x = 4.3f;
                        g.Beam(P(z, x), P(z, x, 1.5f), .1f, .1f, 0x73523D);
                        g.Quad(P(z, x - .58f, 1), P(z, x - .58f, 1.86f), P(z, x + .58f, 1.86f), P(z, x + .58f, 1), 0xFFC356);
                        int sign = s.TurnSign;
                        for (int j = -1; j <= 1; j += 2)
                            g.Quad(P(z - .04f, x - .23f * sign, 1.4f + j * .34f), P(z - .04f, x + .06f * sign, 1.4f + j * .34f), P(z - .04f, x + .37f * sign, 1.42f), P(z - .04f, x + .07f * sign, 1.42f), 0x403D33);
                    }

                    break;
            }
        }
    }
}
