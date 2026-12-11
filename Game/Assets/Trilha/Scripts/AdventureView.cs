using UnityEngine;

namespace Trilha
{
    // Both bikes, the sights and the moving shots use the course's curved frame.
    public sealed class AdventureView
    {
        const int Amber = 0xFFBC39, Red = 0xFF354E, Ice = 0x60FFE5;
        readonly Transform root;
        readonly Cyclist[] rivals = new Cyclist[RiderCatalog.All.Length];
        readonly Geometry fx = new Geometry { Surface = 8 };
        readonly Mesh mesh;
        Cyclist active;
        Encounter equipped;
        public Vector3 Target { get; private set; }

        public AdventureView(Transform parent, Material mat)
        {
            root = new GameObject("Rota Bruta").transform;
            root.SetParent(parent, false);
            mesh = Geometry.Attach(root, "Pulsos e escudos", mat, out var emitter);
            mesh.MarkDynamic();
            emitter.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Hide()
        {
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        void Rider(Ride ride, float dt)
        {
            var enemy = ride.Story.Enemy;
            if (equipped != enemy)
            {
                active?.Hide();
                var character = enemy.Pilot switch
                {
                    Rival.Vespa => RiderCharacter.Joana, Rival.Faísca => RiderCharacter.Bia,
                    Rival.Cromo => RiderCharacter.Raul, Rival.Rebite => RiderCharacter.Caio,
                    _ => RiderCharacter.Bento
                };
                active = rivals[RiderCatalog.Index(character)] ??= new Cyclist(root, character);
                int color = enemy.Pilot switch
                {
                    Rival.Vespa => 3, Rival.Faísca => 6, Rival.Cromo => 4, Rival.Rebite => 2, _ => 5
                };
                active.SetOutfit(new RiderKit { jersey = color, helmet = color, shorts = 5, shoes = 2 });
                equipped = enemy;
            }
            active.Restore();
            active.DrawRival(ride, dt);
        }

        void Ring(Vector3 center, Vector3 x, Vector3 y, float radius, int color, float phase, float width)
        {
            Vector3 Point(float a) => center + radius * (x * Mathf.Sin(a) + y * Mathf.Cos(a));
            for (int i = 0; i < 12; i++)
            {
                float a = phase + i * Mathf.PI / 6;
                fx.Beam(Point(a), Point(a + .436f), width, width, color, 4);
            }
        }

        void Sparks(Vector3 origin, float age, bool burst)
        {
            if (age < 0 || age > (burst ? .7f : .24f)) return;
            int count = burst ? 34 : 11;
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f;
                var v = new Vector3(Mathf.Cos(a), (i % 9) * .24f - .73f, Mathf.Sin(a)) * (3 + i % 6);
                var pos = origin + v * age + Vector3.down * (age * age * 7);
                fx.Beam(pos, pos - v * .069f, burst ? .06f : .032f, .004f, i % 3 == 0 ? 0xFFFADC : Amber, 4);
            }
        }

        public void Draw(Ride ride, Cyclist rider, float dt)
        {
            root.gameObject.SetActive(true);
            var battle = ride.Story;
            float d = ride.Distance, t = ride.ActiveTime;
            Vector3 P(float z, float side, float y) => ride.Course.Point(d + z, side, y) - Vector3.forward * d;
            var player = P(0, ride.Side, 1.01f + ride.Height + ride.DeckHeight);
            var right = ride.Course.Heading(d) * Vector3.right;
            var forward = ride.Course.Heading(d) * Vector3.forward;
            if (ride.Fall == FallCause.None)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 Rack(float x, float y, float z) => rider.Frame.TransformPoint(sign * x, y, z);
                    var hub = Rack(.255f, .89f, -.84f);
                    fx.Beam(Rack(.06f, .39f, -.70f), hub, .024f, .046f, 0x635D68);
                    fx.Beam(Rack(.07f, .92f, -.28f), hub, .046f, .056f, 0x373646);
                    fx.Beam(Rack(.25f, .91f, -.49f), hub, .09f, .112f, 0x292B39);
                    fx.Beam(Rack(.25f, .91f, -.6f), Rack(.25f, .91f, -.71f), .115f, .12f, Amber);
                    fx.Beam(hub, Rack(.255f, .89f, -.91f), .086f, .076f, Ice);
                    fx.Beam(hub, Rack(.255f, .88f, -.97f - .26f * Mathf.InverseLerp(0, 10, ride.Speed)), .05f, .004f, Ice, 5);
                }
            }
            Sparks(battle.WinPoint - Vector3.forward * d, t - battle.WinTime, true);
            Sparks(player, t - battle.DamageTime, false);
            if (!battle.Fighting)
            {
                active?.Hide();
                fx.Apply(mesh);
                return;
            }

            Rider(ride, dt);
            float gap = battle.Gap * (battle.Enemy.Escape ? -1 : 1);
            var rival = P(gap, battle.Side, 1.16f);
            Target = rival + Vector3.up * 1.04f;
            var heading = ride.Course.Heading(d + gap);
            var x = heading * Vector3.right;
            var z = heading * Vector3.forward;
            int tint = t - battle.HitTime < .14f ? 0xFFFDE2 : Red;
            Ring(rival - z * .56f, x, Vector3.up, .55f, tint, t * 2, .044f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var fin = rival + x * (sign * .52f);
                fx.Beam(fin - x * (sign * .24f), fin, .12f, .14f, 0x382C43, 5);
                fx.Beam(fin + z * .3f, fin - z * .7f, .067f, .035f, tint, 5);
                fx.Beam(fin - z * .7f, fin - z * 1.55f, .044f, .003f, Amber, 4);
            }
            if (battle.Shield)
            {
                for (int i = -1; i <= 1; i++)
                    Ring(player + Vector3.up * (.28f * i), right, forward, 1.12f - .15f * Mathf.Abs(i), Ice, i + t * 4, .035f);
            }
            foreach (var pulse in battle.Pulses)
            {
                var tip = P(pulse.Travel, pulse.Side, 1.14f);
                fx.Beam(P(Mathf.Max(.2f, pulse.Travel - 2.4f), pulse.Side, 1.14f), tip, .03f, .13f, Ice, 6);
                fx.Oval(tip, Vector3.one * .16f, 0xFFFFE1, 8, 4);
            }
            Sparks(rival - z * .7f, t - battle.HitTime, false);
            if (battle.Targeted)
                for (int i = -1; i <= 1; i++)
                    if (battle.Threatens(i)) Alert(i * Course.Lane);
            fx.Apply(mesh);

            void Alert(float lane)
            {
                for (int i = -2; i < 12; i++)
                {
                    float at = i + Mathf.Repeat(t * -4, 1);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float start = lane + side * .9f;
                        fx.Beam(P(at, start, .08f), P(at + .67f, start, .08f), .042f, .042f, Red, 4);
                    }
                    if (i % 3 == 0)
                    {
                        fx.Beam(P(at, lane - .68f, .08f), P(at + .4f, lane, .08f), .065f, .065f, Red, 4);
                        fx.Beam(P(at, lane + .68f, .08f), P(at + .4f, lane, .08f), .065f, .065f, Red, 4);
                    }
                }
                if (battle.Incoming > 0)
                {
                    Vector3 Bolt(float u) => P(gap * (1 - u), Mathf.Lerp(battle.Side, lane, u), 1.15f);
                    var ball = Bolt(battle.Incoming);
                    fx.Beam(Bolt(battle.Incoming - .26f), ball, .03f, .17f, Red);
                    fx.Oval(ball, Vector3.one * .24f, Amber, 8, 4);
                }
            }
        }
    }
}
