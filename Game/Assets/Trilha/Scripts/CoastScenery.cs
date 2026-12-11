using UnityEngine;

namespace Trilha
{
    // One static mesh per stretch so that the back of the island can be culled.
    sealed class CoastScenery
    {
        const int White = 0xFFF6D9, Red = 0xF14D38, Teal = 0x08C2B4, Navy = 0x153348, Gold = 0xFFB930;
        readonly Geometry g = new Geometry();
        readonly CoastCircuit track;
        readonly Transform root;
        readonly Material material = new Material(Resources.Load<Shader>("Coast"));

        Vector3 P(float s, float x, float y = 0) => track.Point(s, x, y);
        Vector3 Up(float h) => Vector3.up * h;
        Vector3 Ground(float s, float x) => Vector3.Scale(P(s, x), new Vector3(1, 0, 1));

        public CoastScenery(Transform root, CoastCircuit track)
        {
            this.root = root;
            this.track = track;
            Geometry.LoadCityKit();
            g.Surface = 3;
            g.Quad(new(-480,0,-480), new(-480,0,480), new(480,0,480), new(480,0,-480), 0x21BCCE);
            g.Surface = 0;
            Bake("Mar aberto");
            for (int s = 0; s < track.Length; s++)
            {
                Road(s);
                if (s % 42 == 41 || s == track.Length - 1) Bake("Estrada costeira");
            }
            FinishGate();
            Lighthouse();
            Bridge();
            Bake("Farol e ponte");
            Village();
            Bake("Vila da enseada");
            Islands();
            Bake("Ilhas e veleiros");
        }

        void Bake(string name)
        {
            var mesh = Geometry.Attach(root, name, material, out _);
            g.Apply(mesh);
            mesh.UploadMeshData(true);
        }

        void Block(Vector3 center, Vector3 size, Quaternion q, int c)
        {
            Vector3 r = q * Vector3.right * size.x * .5f, u = Up(size.y * .5f), f = q * Vector3.forward * size.z * .5f;
            var a = center - r - f;
            var b = center - r + f;
            var d = center + r - f;
            var e = center + r + f;
            g.Quad(a + u, b + u, e + u, d + u, c);
            g.Quad(d - u, e - u, b - u, a - u, c);
            g.Quad(a - u, a + u, d + u, d - u, c);
            g.Quad(b - u, b + u, a + u, a - u, c);
            g.Quad(e - u, e + u, b + u, b - u, c);
            g.Quad(d - u, d + u, e + u, e - u, c);
        }

        void Road(int s)
        {
            void Strip(float a, float b, float h, int color)
            {
                g.Quad(P(s,a,h), P(s+1,a,h), P(s+1,b,h), P(s,b,h), color);
            }
            bool bridge = s >= 278 && s < 364;
            g.Surface = 1;
            Strip(-5, 5, 0, 0x535A64);
            for (int bank = -1; bank <= 1; bank += 2)
            {
                g.Surface = 2;
                Strip(bank * 5, bank * 6.8f, 0, 0xCB9565);
                g.Surface = 0;
                Strip(bank * 4.86f, bank * 5, .014f, White);
                Strip(bank * 5, bank * 5.48f, .015f, s % 4 < 2 ? Red : White);
                if (bridge)
                {
                    var edge = P(s, bank * 6.8f);
                    var next = P(s + 1, bank * 6.8f);
                    g.Quad(edge, next, next - Up(.8f), edge - Up(.8f), Navy);
                }
                else
                {
                    float Width(int i) => 10.6f + 1.05f * Mathf.Sin(Mathf.Repeat(i, track.Length) * .37f);
                    Vector3 Base(int i) => Ground(i, bank * (Width(i) + 3)) - Up(.5f);
                    Vector3 Bank(int i) => P(i, bank * Width(i), -.21f);
                    g.Quad(P(s,bank*6.8f), P(s+1,bank*6.8f), Bank(s+1), Bank(s), bank < 0 ? 0xE3BC79 : 0x94B253);
                    g.Quad(Bank(s), Bank(s+1), Base(s+1), Base(s), s % 5 < 2 ? 0xAC7250 : 0xBC8254);
                    if (s % 13 == 3)
                        g.Stamp("rock_largeA", Base(s), new(11, 8 + s%11, 9), Quaternion.Euler(0,s*21,0), 0xBA8C6B);
                    if ((s % 18 == 6 && bank > 0 || s % 43 == 12 && bank < 0) && (s < 365 || s > 533))
                        g.Stamp("tree_palmDetailedTall", P(s, bank * 8.7f, -.28f), Vector3.one * (4.5f + s%5*.36f),
                            Quaternion.Euler(0, s*57, 0));
                    if (s % 5 == 1 && bank > 0)
                        g.Stamp("Bush_1_E", P(s, 8, -.28f), new(2.6f, 1.4f + s%3, 3), Quaternion.Euler(0,s,0), 0x51994B);
                }
                float x = bank * 6.53f;
                g.Quad(P(s,x), P(s,x,.39f), P(s+1,x,.39f), P(s+1,x), s%12 < 6 ? White : Teal);
                g.Beam(P(s,x,.75f), P(s+1,x,.75f), .066f, .066f, bridge ? Red : 0xE6E4CF, 4);
                if (s%4 == 0) g.Beam(P(s,x), P(s,x,.82f), .065f,.065f, Navy, 5);
                if (s%9 == 0 && track.Bend(s) * bank < -.024f)
                    Chevron(s, bank);
                if (s < 38 && s % 9 == 5 || s > track.Length - 44 && s % 8 == 0)
                    Flag(s, bank, s % 3 == 0 ? Gold : Teal);
            }
        }

        void Chevron(int s, int bank)
        {
            var c = P(s, bank * 6.89f, 1.42f);
            var q = track.Heading(s);
            Block(c, new(1.42f, 1.14f, .12f), q, Navy);
            var r = q * Vector3.right * -bank;
            c -= q * Vector3.forward * .08f;
            for (int i = -1; i <= 1; i += 2)
            {
                var a = c + Up(i * .46f) - r * .46f;
                g.Quad(a, a + r * .49f, c + r * .49f, c, Gold);
            }
            g.Beam(c - Up(1.45f), c - Up(.55f), .06f,.06f, Navy);
        }

        void Flag(int s, int bank, int c)
        {
            var a = P(s, bank * 7, 0);
            var r = (P(s,bank*7) - P(s,bank*6)) * .74f;
            g.Beam(a, a + Up(4.65f), .047f, .028f, Navy);
            g.Quad(a+Up(1), a+Up(3.3f), a+r+Up(2.94f), a+r+Up(1.33f), c);
            g.Quad(a+Up(3.62f), a+Up(4.65f), a+r+Up(4.29f), a+r+Up(3.26f), c);
            g.Quad(a+Up(3.3f), a+Up(3.62f), a+r+Up(3.26f), a+r+Up(2.94f), White);
        }

        void FinishGate()
        {
            var q = track.Heading(0);
            foreach (int bank in new[] { -1, 1 })
            {
                Block(P(0,bank*6.22f,2.7f), new(.48f,5.4f,.6f), q, Navy);
                for (int k=0; k<3; k++)
                    Block(P(0,bank*6.22f,1.3f+k*.4f), new(.5f,.23f,.61f), q, Teal);
            }
            Block(P(0,0,5.31f), new(13,1.35f,.65f), q, Navy);
            Block(P(0,0,6), new(13,.14f,.68f), q, Teal);
            for (int i = 0; i < 24; i++)
            for (int j = 0; j < 3; j++)
            {
                float x = (i-11.5f)*.4f;
                int c = (i+j)%2==0 ? 0x192932 : White;
                Block(P((j-1)*.4f, x, .012f), new(.402f,.018f,.402f), q, c);
                Block(P(-.34f, x, 4.9f+j*.4f), new(.402f,.4f,.06f), q, c);
            }
            foreach (int s in new[] { 14, 31, 382, 418, 466, 501 })
            {
                float Height(float x) => 5 + .023f*x*x;
                for (int i = 0; i < 24; i++)
                {
                    float x = i*.6f - 7.2f;
                    var a = P(s,x,Height(x));
                    var b = P(s,x+.6f,Height(x+.6f));
                    g.Beam(a,b,.016f,.016f,Navy,3);
                    g.Tri(a,b,(a+b)*.5f-Up(.72f),Geometry.Paint(i%3==0 ? Red : i%3==1 ? Gold : Teal));
                }
                for (int bank=-1; bank<=1; bank+=2)
                    g.Beam(P(s,bank*7.2f), P(s,bank*7.2f,6.3f), .09f,.06f,White);
            }
        }

        void Lighthouse()
        {
            var p = new Vector3(-9,0,71);
            g.Beam(p-Up(1),p+Up(6),13,7,0xAD7150,11);
            g.Beam(p+Up(6),p+Up(6.4f),7.1f,7,0x9DB549,11);
            for (int i=0; i<5; i++)
                g.Beam(p+Up(6.4f+i*3),p+Up(9.4f+i*3),3.4f-i*.27f,3.13f-i*.27f,i%2==0 ? White : Red,20);
            g.Beam(p+Up(21.4f),p+Up(22),3,3,Navy,20);
            g.Surface = 4;
            g.Beam(p+Up(22),p+Up(24.7f),1.68f,1.68f,0xFFF195,16);
            g.Surface = 0;
            for (int i=0; i<12; i++)
            {
                var r = Quaternion.Euler(0,i*30,0) * Vector3.forward;
                g.Beam(p+r*1.7f+Up(22),p+r*1.7f+Up(24.7f),.08f,.08f,Navy);
                g.Beam(p+r*2.8f+Up(22),p+r*2.8f+Up(23),.055f,.055f,Navy);
                g.Beam(p+r*2.8f+Up(23),p+Quaternion.Euler(0,30,0)*r*2.8f+Up(23),.045f,.045f,Navy);
            }
            g.Beam(p+Up(24.7f),p+Up(26.6f),2.6f,.24f,Red,16);
            g.Beam(p+Up(26.5f),p+Up(28),.09f,.09f,Navy);
        }

        void Bridge()
        {
            foreach (int s in new[] { 297, 343 })
            {
                var q = track.Heading(s);
                Block(P(s,0,12),new(16,.84f,1.15f),q,Red);
                foreach (int side in new[] { -1,1 })
                {
                    var tower = P(s,side*7.65f,14);
                    Block(P(s,side*7.65f,4),new(1.2f,20,1.6f),q,Red);
                    Block(tower,new(1.3f,.22f,1.7f),q,White);
                    for (int j=-4; j<=4; j++)
                    {
                        if (j == 0) continue;
                        var anchor = P(s+j*4,side*6.74f,.2f);
                        g.Beam(anchor,tower-Up(4-Mathf.Abs(j)),.047f,.047f,White,6);
                    }
                }
            }
        }

        void Village()
        {
            int[] plaster = { 0xF7C777, 0xFFF6E9, 0xF08E68, 0x9FDACF, 0xFAF0D4 };
            for (int row=0; row<2; row++)
            for (int i=0; i<17; i++)
            {
                int bank = row==0 ? 1 : -1;
                int s = 371 + 10*i + row*4;
                if (track.Bend(s)*bank > .028f || i%6==row) continue;
                var c = P(s,bank*12.8f);
                var q = Quaternion.Euler(0,track.Heading(s).eulerAngles.y+90*bank,0);
                float h = 4.6f + (i+row*2)%3*2.8f;
                Block(c+Up((h-14)*.5f),new(7.4f,h+14,6.6f),q,plaster[(i+row)%5]);
                Block(c+Up(h),new(8,.38f,7.2f),q,0xAF4425);
                var r = q*Vector3.right;
                var f = q*Vector3.forward;
                var ridge = c+Up(h+1.65f);
                for (int sign=-1; sign<=1; sign+=2)
                {
                    var e = c+Up(h)+sign*f*3.63f;
                    g.Quad(e-4*r,e+4*r,ridge+4*r,ridge-4*r,0xDD6033);
                    g.Tri(c+Up(h)+4*sign*r-f*3.63f,c+Up(h)+4*sign*r+f*3.63f,ridge+4*sign*r,Geometry.Paint(0xDE6033));
                }
                for (int j=-1; j<=1; j++)
                {
                    var face = c + r*(j*2.28f) - f*3.32f;
                    for (float y=h-1.65f; y>3; y-=2.8f)
                    {
                        Block(face+Up(y),new(1.24f,1.8f,.14f),q,White);
                        Block(face+Up(y)-f*.1f,new(.98f,1.6f,.13f),q,0x185270);
                        Block(face+Up(y)-f*.18f,new(.06f,1.6f,.03f),q,White);
                        Block(face+Up(y+.25f)-f*.18f,new(.98f,.05f,.03f),q,White);
                        Block(face+Up(y-.88f)-f*.17f,new(1.43f,.19f,.4f),q,White);
                        Block(face+Up(y-.69f)-f*.25f,new(1.24f,.19f,.25f),q,0xDA2872);
                    }
                    Block(face+Up(1.06f),new(1.96f,2.73f,.16f),q,White);
                    Block(face+Up(1)-f*.1f,new(1.68f,2.58f,.13f),q,0x185270);
                    Block(face+Up(1)-f*.18f,new(.08f,2.58f,.04f),q,Teal);
                    Block(face+Up(1.78f)-f*.18f,new(1.66f,.08f,.04f),q,Teal);
                }
                Block(c-f*4.59f-Up(.29f),new(7.45f,.38f,2.6f),q,0xE6B681);
                for (int k=0; k<12; k++)
                {
                    int color = k%2==0 ? White : (i%3==0 ? Red : i%3==1 ? Teal : Gold);
                    var awning = c+r*(k*.58f-3.2f)-f*4.07f+Up(2.86f);
                    Block(awning,new(.58f,.22f,1.67f),q,color);
                    Block(awning-f*.8f-Up(.14f),new(.58f,.43f,.12f),q,color);
                }
                var post = P(s+3, bank*7.35f);
                g.Beam(post,post+Up(3.9f),.085f,.056f,Navy);
                g.Beam(post+Up(3.8f),post+Up(4),.15f,.3f,Navy);
                g.Beam(post+Up(4),post+Up(4.48f),.23f,.33f,White);
                g.Beam(post+Up(4.48f),post+Up(4.75f),.41f,.065f,Navy);
            }
        }

        void Islands()
        {
            var random = new System.Random(147);
            for (int i=0; i<28; i++)
            {
                float x = random.Next(35,99), z = random.Next(-40,49);
                float h = random.Next(10,37);
                var p = new Vector3(x,-2,z);
                g.Surface = 5;
                g.Beam(p,p+Up(h),random.Next(15,30),7,0xBC7953,8);
                g.Surface = 0;
                g.Beam(p+Up(h*.78f),p+Up(h+1),10,6,0x90A844,8);
                for (int k=0; k<4; k++)
                    g.Stamp("tree_pineRoundF",p+Up(h)+Quaternion.Euler(0,k*83,0)*Vector3.forward*4,
                        new(1.8f,3+k,1.8f),Quaternion.identity,0x407443);
            }
            for (int i=0; i<23; i++)
            {
                var q = Quaternion.Euler(0,i*360f/23,0);
                var p = new Vector3(85,0,0)+q*Vector3.forward*random.Next(131,184);
                var r = Quaternion.Euler(0,random.Next(-46,47),0)*q*Vector3.right;
                if (i%3==0)
                {
                    float height = random.Next(7,24);
                    g.Surface = 5;
                    g.Beam(p-Up(1),p+Up(height),random.Next(16,30),6,0xAA8567,9);
                    g.Surface = 0;
                    g.Beam(p+Up(height*.8f),p+Up(height+1),10,5,0x89B34A,9);
                    g.Stamp("tree_palmDetailedTall",p+Up(height+.5f),Vector3.one*6,q);
                    g.Stamp("tree_palmDetailedTall",p+Up(height+.5f)+r*4,Vector3.one*4,q);
                    g.Stamp("rock_largeA",p+r*14,new(27,30,23),q,0xBD8A6C);
                    continue;
                }
                g.Oval(p,new(4,.9f,2),White);
                g.Beam(p,p+Up(10),.07f,.05f,Navy);
                g.Tri(p+Up(10),p+Up(1.6f),p+Up(1.8f)+r*4.3f,Geometry.Paint(White));
                g.Tri(p+Up(9),p+Up(1.4f),p+Up(1.4f)-r*3.4f,Geometry.Paint(i%2==0 ? Red : Gold));
            }
        }
    }
}
