using System;
using UnityEngine;

namespace Trilha
{
    public sealed class Cyclist
    {
        const int Tire = 0x273237, Rim = 0xA6BBB8, Teal = 0x336B66, Dark = 0x283D42, Skin = 0xC88B61;
        readonly Transform root, frame, torso, head;
        readonly Transform[] wheels = new Transform[2], shoes = new Transform[2], pedals = new Transform[2];
        readonly Transform[, ] limbs = new Transform[2, 5];
        readonly Geometry g = new Geometry();
        readonly Material material;
        readonly RiderMotion motion = JsonUtility.FromJson<RiderMotion>(Resources.Load<TextAsset>("RiderMotion").text);
        float wheelAngle, pedalAngle, pose, lean, breath;
        readonly RiderCharacter character;
        NightCyclist nightRider;
        Transform roadKit;
        bool nightKit, trailKit;
        RiderKit outfit;
        public void SetOutfit(RiderKit kit)
        {
            outfit=kit;
            nightRider?.SetOutfit(kit);
        }
        public void ShowCadenceKit()
        {
            SetKit(false,true);
            nightRider.TrailLight(false);
        }
        public float Standing { get; private set; }
        public Vector3 LampPosition => frame.TransformPoint(V(0, 1.15f, .62f));
        public Vector3 LampDirection => (root.forward - Vector3.up * .075f).normalized;
        Transform Part(Transform parent, string name, Action<Geometry> draw)
        {
            var mesh = Geometry.Attach(parent, name, material, out var part);
            draw(g);
            g.Apply(mesh);
            return part;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public Cyclist(Transform parent, Material mat, RiderCharacter character = RiderCharacter.Man)
        {
            this.character = character;
            bool woman = character == RiderCharacter.Woman;
            material = mat;
            root = new GameObject("Ciclista").transform;
            root.SetParent(parent, false);
            g.Surface = 6;
            frame = Part(root, "Quadro e guidão", m =>
            {
                var hub = V(0, .39f, -.7f);
                var front = V(0, .39f, .7f);
                var crank = V(0, .43f, -.07f);
                var seat = V(0, .94f, -.26f);
                var stem = V(0, .95f, .47f);
                m.Beam(crank, seat, .031f, .024f, Teal, 12);
                m.Beam(seat, stem, .030f, .035f, Teal, 12);
                m.Beam(crank, stem, .044f, .037f, Teal, 12);
                m.Beam(Vector3.Lerp(crank,stem,.65f),Vector3.Lerp(crank,stem,.69f),.042f,.041f,0xDBA367,12);
                m.Beam(crank+V(.105f,0,0),crank+V(.117f,0,0),.091f,.091f,0x5C6362,28);
                for(int cog=0;cog<5;cog++)
                {
                    float x=.052f+cog*.009f, radius=.083f-cog*.009f;
                    m.Beam(hub+V(x,0,0),hub+V(x+.006f,0,0),radius,radius,0x868883,24);
                }
                var jockey=hub+V(.085f,-.119f,.045f);
                m.Beam(hub+V(.079f,0,0),jockey,.018f,.014f,Dark);
                m.Beam(hub+V(.082f,.053f,0),crank+V(.112f,.091f,0),.006f,.006f,0x828682,5);
                m.Beam(crank+V(.112f,-.091f,0),jockey,.005f,.005f,0x7E817A,5);
                m.Beam(jockey,jockey+V(.016f,0,0),.024f,.024f,Dark,12);
                m.Beam(stem, V(0, 1.14f, .53f), .045f, .036f, Dark);
                m.Beam(V(0,1.15f,.49f),V(0,1.15f,.61f),.049f,.064f,Dark);
                m.Oval(V(0,1.15f,.618f),V(.051f,.041f,.014f),0xECE0A9);
                m.Beam(V(-.36f, 1.14f, .53f), V(.36f, 1.14f, .53f), .029f, .029f, Dark);
                m.Beam(seat, V(0, 1.03f, -.29f), .032f, .032f, Rim);
                m.Oval(V(0, 1.025f, -.29f), V(.13f, .055f, .18f), Dark);
                for (int i = -1; i <= 1; i += 2)
                {
                    var offset = V(i * .08f, 0, 0);
                    m.Beam(hub + offset, seat, .017f, .018f, Teal, 10);
                    m.Beam(hub + offset, crank + offset, .020f, .024f, Teal, 10);
                    var dropout=front+offset;
                    var crown=stem+offset+V(0,-.052f,.018f);
                    var seal=Vector3.Lerp(dropout,crown,.65f);
                    m.Beam(dropout,seal,.023f,.033f,0x343C3B,12);
                    m.Beam(seal,crown,.020f,.020f,0xC1A072,12);
                    m.Beam(crown,stem,.030f,.031f,Dark);
                    var lever=V(i*.25f,1.136f,.55f);
                    m.Beam(lever,lever+V(i*.067f,-.034f,.052f),.012f,.009f,Rim);
                    var cable=V(i*.114f,1.017f,.62f);
                    m.Beam(lever,cable,.005f,.005f,Dark,5);
                    m.Beam(cable,seal+V(0,0,.023f),.005f,.005f,Dark,5);
                    m.Beam(V(i * .24f, 1.14f, .53f), V(i * .39f, 1.14f, .53f), .038f, .038f, Tire);
                }
            });
            for (int i = 0; i < 2; i++)
            {
                wheels[i] = Part(frame, "Roda", m =>
                {
                    for (int j = 0; j < 36; j++)
                    {
                        float a = j * Mathf.PI / 18, b = (j + 1) * Mathf.PI / 18;
                        Vector3 p = V(0, Mathf.Cos(a), Mathf.Sin(a)), q = V(0, Mathf.Cos(b), Mathf.Sin(b));
                        for (int k = 0; k < 8; k++)
                        {
                            Vector3 Ring(Vector3 dir, int n)
                            {
                                float t = n * Mathf.PI / 4;
                                return dir * (.362f + .033f * Mathf.Cos(t)) + Vector3.right * (.034f * Mathf.Sin(t));
                            }

                            m.Quad(Ring(p, k), Ring(q, k), Ring(q, k + 1), Ring(p, k + 1), k == 3 || k == 4 ? 0x424C4B : k == 2 || k == 5 ? 0x62594C : Tire);
                        }

                        if (j % 2 == 0)
                        {
                            float flange=j%4==0 ? -.044f : .044f;
                            var spoke=V(flange,.025f*Mathf.Cos(a+.6f),.025f*Mathf.Sin(a+.6f));
                            m.Beam(spoke,p*.331f,.0036f,.0036f,0x9CA7A5,4);
                            m.Beam(V(-flange,spoke.y,spoke.z),q*.331f,.0036f,.0036f,0x8F9A98,4);
                        }
                        // Open brake disc with a filleted outer braking track and six spider arms.
                        var axle=Vector3.left*.055f;
                        m.Beam(axle+p*.088f,axle+q*.088f,.006f,.006f,0x969B98,6);
                        if(j%6==0)m.Beam(axle+p*.023f,axle+q*.084f,.007f,.009f,0x848A88,5);
                    }

                    m.Beam(V(-.08f, 0, 0), V(.08f, 0, 0), .028f, .028f, Dark);
                });
                wheels[i].localPosition = V(0, .395f, i == 0 ? -.7f : .7f);
            }

            torso = Part(frame, "Camisa", m =>
            {
                m.Stamp("jersey", V(0, .24f, 0), V(woman ? .54f : .60f, .60f, .40f), Quaternion.identity, woman ? 0x297F80 : 0);
                m.Oval(V(0, -.015f, 0), V(.223f, .16f, .17f), Dark);
                m.Oval(V(0, .28f, -.144f), V(.156f, .113f, .064f), woman ? 0x286F70 : 0xEC692D);
                m.Beam(V(-.089f, .28f, -.201f), V(.089f, .28f, -.201f), .012f, .012f, 0xFFD8A3, 4);
            });
            head = Part(frame, "Cabeça e capacete", m =>
            {
                m.Beam(V(0, -.31f, -.01f), V(0, -.10f, 0), .085f, .09f, Skin);
                m.Stamp("head", Vector3.zero, V(.34f, .39f, .32f), Quaternion.identity);
                if (woman)
                {
                    var tie = V(0, -.04f, -.138f);
                    m.Beam(tie, tie + V(0,-.12f,-.055f), .056f, .045f, 0x41322E);
                    m.Oval(tie + V(0,-.15f,-.055f), V(.042f,.064f,.041f), 0x46352C);
                }
                m.Stamp("meshy_helmet", V(0, .135f, .008f), V(.58f,.54f,.60f), Quaternion.identity);
                m.Oval(V(0, -.006f, .15f), V(.16f, .045f, .039f), 0x203C40);
                for (int sign = -1; sign <= 1; sign += 2)
                    m.Beam(V(sign * .175f, .072f, -.061f), V(sign * .11f, -.14f, .05f), .013f, .013f, Dark, 5);
            });
            for (int i = 0; i < 2; i++)
            {
                shoes[i] = Part(frame, "Sapatilha", m => m.Oval(V(0, .027f, .046f), V(.082f, .067f, .153f), 0x344C50));
                pedals[i] = Part(frame, "Pedal", m => m.Oval(Vector3.zero, V(.104f, .023f, .082f), 0x202D30));
                int[] colors =
                {
                    Dark,
                    Skin,
                    woman ? 0xCF9A53 : 0xFF8540,
                    Skin,
                    Dark
                };
                float[] widths =
                {
                    .101f,
                    .071f,
                    .085f,
                    .062f,
                    .021f
                };
                for (int j = 0; j < 5; j++)
                    limbs[i, j] = Part(frame, "Articulação", m => m.Beam(Vector3.zero, Vector3.up, widths[j], widths[j] * .78f, colors[j]));
            }
        }

        public void ShowNightKit(bool enabled)
        {
            SetKit(enabled,false);
        }

        void SetKit(bool road,bool trail)
        {
            if(nightKit==road && trailKit==trail) return;
            bool enabled=road || trail;
            trailKit=trail;
            nightKit=road;
            if(enabled && nightRider==null)
            {
                nightRider=new NightCyclist(frame,character);
                nightRider.SetOutfit(outfit);
            }
            if(road && !roadKit)
            {
                roadKit=Part(frame,"Bicicleta de estrada",m =>
                {
                    const int enamel=0x898B74, carbon=0x272E31, tape=0x674638;
                    var crank=V(0,.43f,-.07f); var seat=V(0,.90f,-.25f); var stem=V(0,.95f,.46f);
                    m.Beam(crank,seat,.042f,.033f,enamel,12);
                    m.Beam(seat,stem,.033f,.039f,enamel,12);
                    m.Beam(stem,crank,.054f,.061f,enamel,12);
                    m.Beam(seat,V(0,1.035f,-.29f),.024f,.025f,carbon,12);
                    m.Oval(V(0,1.022f,-.25f),V(.092f,.033f,.145f),carbon,18,8);
                    m.Beam(stem,V(0,1.10f,.48f),.040f,.031f,carbon,12);
                    m.Beam(V(0,1.10f,.48f),V(0,1.145f,.54f),.028f,.029f,carbon,12);
                    m.Beam(V(-.30f,1.145f,.54f),V(.30f,1.145f,.54f),.021f,.021f,tape,12);
                    var chainring=V(.128f,.43f,-.07f);
                    m.Beam(chainring,chainring+Vector3.right*.014f,.107f,.107f,0x556066,30);
                    m.Beam(V(.078f,.39f,-.70f),V(.12f,.39f,-.70f),.068f,.055f,0x556066,20);
                    m.Beam(V(.12f,.455f,-.70f),chainring+Vector3.up*.105f,.008f,.008f,Rim,5);
                    m.Beam(V(.12f,.32f,-.70f),chainring-Vector3.up*.105f,.008f,.008f,Rim,5);
                    m.Oval(V(0,.974f,-.34f),V(.034f,.026f,.021f),0xFF553D);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var dropout=V(side*.061f,.395f,-.70f);
                        m.Beam(dropout,seat,.013f,.020f,enamel,10);
                        m.Beam(dropout,crank+V(side*.045f,0,0),.018f,.026f,enamel,10);
                        m.Beam(V(side*.06f,.395f,.70f),stem,.024f,.033f,carbon,10);
                        var hood=V(side*.30f,1.145f,.54f);
                        m.Beam(hood,hood+V(0,.018f,.09f),.032f,.038f,Dark);
                        m.Beam(hood+V(0,.018f,.09f),hood+V(0,-.10f,.10f),.023f,.018f,Dark);
                        m.Beam(hood+V(0,-.10f,.10f),hood+V(0,-.16f,-.04f),.025f,.025f,Dark);
                    }
                });
            }
            nightRider.Model.SetActive(enabled);
            nightRider.TrailLight(trail);
            if(roadKit) roadKit.gameObject.SetActive(road);
            frame.GetComponent<Renderer>().enabled=!road;
            torso.GetComponent<Renderer>().enabled=!enabled;
            head.GetComponent<Renderer>().enabled=!enabled;
            for(int i=0;i<2;i++)
            {
                shoes[i].GetComponent<Renderer>().enabled=!enabled;
                wheels[i].localScale=V(road ? .50f : 1,1,1);
                for(int j=0;j<4;j++) limbs[i,j].GetComponent<Renderer>().enabled=!enabled;
            }
        }

        public RiderFall Fall(Ride ride)
        {
            var fall=new RiderFall(ride,frame,torso,head,limbs,wheels,shoes,pedals,trailKit ? nightRider.Model : null);
            root.gameObject.SetActive(false);
            return fall;
        }

        public void Hide() => root.gameObject.SetActive(false);
        public void Restore() => root.gameObject.SetActive(true);

        static void Link(Transform t, Vector3 a, Vector3 b)
        {
            t.localPosition = a;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            t.localScale = V(1, Vector3.Distance(a, b), 1);
        }

        static Vector3 Joint(Vector3 a, Vector3 b, float length, Vector3 toward)
        {
            Vector3 axis = (b - a).normalized, bend = Vector3.ProjectOnPlane(toward, axis).normalized;
            return (a + b) * .5f + bend * Mathf.Sqrt(Mathf.Max(.001f, length * length - (a - b).sqrMagnitude * .25f));
        }

        public void Draw(Ride ride, bool preview, float dt)
        {
            SetKit(false,true);
            float d = ride.Distance, side = ride.Side;
            var basePos = ride.Course.Point(d, side);
            basePos.z -= d;
            var rotation = ride.Course.Heading(d);
            float bend = Mathf.DeltaAngle(rotation.eulerAngles.y, ride.Course.Heading(d + 2).eulerAngles.y);
            float tilt = (side - ride.Lane * Course.Lane) * 7 - bend * ride.Speed * .12f;
            root.localPosition = basePos + Vector3.up * (ride.Height + ride.DeckHeight);
            root.localRotation = rotation;
            Animate(dt, preview || ride.State == Stage.Riding, preview ? 17 : ride.Rhythm, ride.Speed,
                ride.Duck, ride.Braking, ride.DeckPitch, tilt, preview || ride.Duck || ride.Airborne ? 0 :
                ride.Chased || ride.Swarmed ? 1 : .58f * Mathf.InverseLerp(8.5f,14,ride.Speed));
        }

        public void DrawBoulevard(float rpm, float speed, float dt)
        {
            root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animate(dt, dt > 0, rpm, speed, false, false, 0, 0, nightKit ? 0 : .30f * Mathf.InverseLerp(6,12,speed));
        }

        void Animate(float dt, bool moving, float rpm, float speed, bool duck, bool braking, float deckPitch, float tilt, float stand)
        {
            if (moving)
            {
                pedalAngle = Mathf.Repeat(pedalAngle + rpm * dt * 6, 360);
                wheelAngle = Mathf.Repeat(wheelAngle + speed * dt * Mathf.Rad2Deg / .395f, 360);
                breath = Mathf.Repeat(breath + dt * .64f, motion.idle.Duration);
                pose = Mathf.MoveTowards(pose, duck ? 1 : 0, dt * 9);
                Standing = Mathf.MoveTowards(Standing, stand, dt * 2.9f);
                lean = Mathf.Lerp(lean, tilt, 1 - Mathf.Exp(-dt * 10));
            }

            float stroke = Mathf.Sin(pedalAngle * Mathf.Deg2Rad);
            float drive = Standing * Mathf.Clamp01(rpm / 48);
            frame.localRotation = Quaternion.Euler(deckPitch + (braking ? 3 : 0), 0, lean - stroke * drive * 8.2f);
            foreach (var w in wheels)
                w.localRotation = Quaternion.Euler(wheelAngle, 0, 0);
            Vector3 hip = V(0, 1.08f - pose * .14f, -.27f - (braking ? .055f : 0));
            hip += V(stroke * drive * .075f, Standing * .245f + drive * Mathf.Cos(2*pedalAngle*Mathf.Deg2Rad) * .038f, Standing * .20f);
            float pitch = 31 + pose * 35 + Standing * 24 + (1-Standing)*(1-pose)*Mathf.InverseLerp(4,12,speed)*8;
            float crouchTime = pose * motion.crouch.Duration;
            hip.y += motion.idle.Rise(breath) * .24f + motion.crouch.Rise(crouchTime) * .045f;
            float pedalRoll = Mathf.Sin(pedalAngle * Mathf.Deg2Rad) * Mathf.Clamp(rpm / 30f, 0, 3.2f);
            torso.localPosition = hip;
            torso.localRotation = Quaternion.Euler(pitch, stroke*drive*6, pedalRoll + stroke*drive*6)
                * motion.idle.Rotation(motion.idle.Spine, breath)
                * Quaternion.Slerp(Quaternion.identity, motion.crouch.Rotation(motion.crouch.Spine, crouchTime), .18f);
            Vector3 neck = hip + torso.localRotation * V(0, .57f, 0);
            head.localPosition = neck + V(0, .14f, .035f);
            head.localRotation = Quaternion.Euler(pose * 12, 0, pedalRoll * .4f)
                * motion.idle.Rotation(motion.idle.Head, breath)
                * Quaternion.Slerp(Quaternion.identity, motion.crouch.Rotation(motion.crouch.Head, crouchTime), .18f);
            for (int i = 0; i < 2; i++)
            {
                int sign = 2 * i - 1;
                float a = (pedalAngle + i * 180) * Mathf.Deg2Rad;
                Vector3 pedal = V(.18f * sign, .43f + .147f * Mathf.Cos(a), -.07f + .147f * Mathf.Sin(a));
                var foot = pedal + V(0, .033f, 0);
                var leg = hip + V(.145f * sign, 0, 0);
                var knee = Joint(leg, foot, Mathf.Lerp(.405f,.476f,Standing), Vector3.forward);
                var shoulder = hip + torso.localRotation * V(.22f * sign, .44f, 0);
                var hand = V(.33f * sign, 1.145f, .53f);
                var elbow = Joint(shoulder, hand, .325f, V(sign * .38f, -1, -.3f));
                Link(limbs[i, 0], leg, knee);
                Link(limbs[i, 1], knee, foot);
                Link(limbs[i, 2], shoulder, elbow);
                Link(limbs[i, 3], elbow, hand);
                Link(limbs[i, 4], V(.12f * sign, .43f, -.07f), pedal);
                pedals[i].localPosition = pedal;
                shoes[i].localPosition = foot;
                shoes[i].localRotation = Quaternion.Euler(-Mathf.Sin(a)*drive*17,0,0);
            }
            if(trailKit)
            {
                var pelvis=V(stroke*drive*.023f,1.115f+Standing*.21f-pose*.13f,-.262f+Standing*.16f);
                nightRider.Pose(torso.localRotation,pedals,pedalAngle,pelvis,pose);
            }
            else if(nightKit) nightRider.Pose(torso.localRotation,pedals,pedalAngle);
        }
    }
}
