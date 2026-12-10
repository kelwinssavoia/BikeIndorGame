using System;
using UnityEngine;

namespace Trilha
{
    public sealed class Cyclist
    {
        const int Tire = 0x273237, Rim = 0xA6BBB8, Teal = 0x12B4AC, Dark = 0x283D42, Skin = 0xC88B61;
        readonly Transform root, frame, torso, head;
        readonly Transform[] wheels = new Transform[2], shoes = new Transform[2], pedals = new Transform[2];
        readonly Transform[, ] limbs = new Transform[2, 5];
        readonly Geometry g = new Geometry();
        readonly Material material;
        readonly RiderMotion motion = JsonUtility.FromJson<RiderMotion>(Resources.Load<TextAsset>("RiderMotion").text);
        float wheelAngle, pedalAngle, pose, lean, breath;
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
        public Cyclist(Transform parent, Material mat)
        {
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
                m.Beam(crank, seat, .053f, .045f, Teal);
                m.Beam(seat, stem, .057f, .052f, Teal);
                m.Beam(crank, stem, .071f, .052f, Teal);
                m.Beam(stem, V(0, 1.14f, .53f), .045f, .036f, Dark);
                m.Beam(V(0,1.15f,.49f),V(0,1.15f,.61f),.049f,.064f,Dark);
                m.Oval(V(0,1.15f,.618f),V(.051f,.041f,.014f),0xECE0A9);
                m.Beam(V(-.36f, 1.14f, .53f), V(.36f, 1.14f, .53f), .029f, .029f, Dark);
                m.Beam(seat, V(0, 1.03f, -.29f), .032f, .032f, Rim);
                m.Oval(V(0, 1.025f, -.29f), V(.13f, .055f, .18f), Dark);
                for (int i = -1; i <= 1; i += 2)
                {
                    var offset = V(i * .08f, 0, 0);
                    m.Beam(hub + offset, seat, .031f, .033f, Teal);
                    m.Beam(hub + offset, crank + offset, .029f, .03f, Teal);
                    m.Beam(front + offset, stem + offset, .041f, .05f, Dark);
                    m.Beam(V(i * .24f, 1.14f, .53f), V(i * .39f, 1.14f, .53f), .038f, .038f, Tire);
                }
            });
            for (int i = 0; i < 2; i++)
            {
                wheels[i] = Part(frame, "Roda", m =>
                {
                    for (int j = 0; j < 28; j++)
                    {
                        float a = j * Mathf.PI / 14, b = (j + 1) * Mathf.PI / 14;
                        Vector3 p = V(0, Mathf.Cos(a), Mathf.Sin(a)), q = V(0, Mathf.Cos(b), Mathf.Sin(b));
                        for (int k = 0; k < 8; k++)
                        {
                            Vector3 Ring(Vector3 dir, int n)
                            {
                                float t = n * Mathf.PI / 4;
                                return dir * (.341f + .054f * Mathf.Cos(t)) + Vector3.right * (.062f * Mathf.Sin(t));
                            }

                            m.Quad(Ring(p, k), Ring(q, k), Ring(q, k + 1), Ring(p, k + 1), k == 3 || k == 4 ? 0x637C7B : Tire);
                        }

                        if (j % 2 == 0)
                            m.Beam(Vector3.zero, p * .31f, .009f, .009f, Rim, 4);
                    }

                    m.Beam(V(-.08f, 0, 0), V(.08f, 0, 0), .05f, .05f, Dark);
                });
                wheels[i].localPosition = V(0, .395f, i == 0 ? -.7f : .7f);
            }

            torso = Part(frame, "Camisa", m =>
            {
                m.Stamp("jersey", V(0, .24f, 0), V(.60f, .60f, .40f), Quaternion.identity);
                m.Oval(V(0, -.015f, 0), V(.223f, .16f, .17f), Dark);
                m.Oval(V(0, .28f, -.144f), V(.156f, .113f, .064f), 0xEC692D);
                m.Beam(V(-.089f, .28f, -.201f), V(.089f, .28f, -.201f), .012f, .012f, 0xFFD8A3, 4);
            });
            head = Part(frame, "Cabeça e capacete", m =>
            {
                m.Beam(V(0, -.31f, -.01f), V(0, -.10f, 0), .085f, .09f, Skin);
                m.Stamp("head", Vector3.zero, V(.34f, .39f, .32f), Quaternion.identity);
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
                    0xFF8540,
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

        public RiderFall Fall(Ride ride)
        {
            var fall=new RiderFall(ride,frame,torso,head,limbs,wheels,shoes,pedals);
            root.gameObject.SetActive(false);
            return fall;
        }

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
            Animate(dt, dt > 0, rpm, speed, false, false, 0, 0, .30f * Mathf.InverseLerp(6,12,speed));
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
        }
    }
}
