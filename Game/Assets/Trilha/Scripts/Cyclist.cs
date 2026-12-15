using UnityEngine;

namespace Trilha
{
    public sealed class Cyclist
    {
        readonly Transform root, frame;
        readonly RiderMotion motion = JsonUtility.FromJson<RiderMotion>(Resources.Load<TextAsset>("RiderMotion").text);
        readonly RiderCharacter character;
        readonly NightCyclist rider;
        readonly MountedBike bicycle;
        float wheelAngle, pedalAngle, pose, lean, breath;
        bool nightKit, nightLight;

        public float Standing { get; private set; }
        internal Transform Frame => frame;
        public Vector3 LampPosition => frame.TransformPoint(0, 1.15f, .62f);
        public Vector3 LampDirection => (root.forward - Vector3.up * .075f).normalized;

        public Cyclist(Transform parent, RiderCharacter character, int bike = 0, int paint = 0)
        {
            this.character = character;
            root = new GameObject(character.ToString()).transform;
            root.SetParent(parent, false);
            frame = new GameObject("Quadro e guidão").transform;
            frame.SetParent(root, false);
            rider = new NightCyclist(frame, character);
            rider.TrailLight(true);
            bicycle = new MountedBike(frame);
            SetBike(bike, paint);
        }

        public void SetBike(int bike, int paint) => bicycle.Equip(RiderCatalog.Resolve(character, bike), paint);
        public void SetOutfit(RiderKit kit) => rider.SetOutfit(kit);
        public void ShowCadenceKit() => SetLighting(true, false);
        public void ShowNightKit(bool enabled) => SetLighting(enabled, enabled);

        void SetLighting(bool night, bool seated)
        {
            nightKit = seated;
            if (nightLight == night) return;
            nightLight = night;
            rider.TrailLight(!night);
            bicycle.SetNight(night);
        }

        public RiderFall Fall(Ride ride)
        {
            var fall = new RiderFall(ride, frame, rider.Model, bicycle.Model);
            Hide();
            return fall;
        }

        public void Hide() => root.gameObject.SetActive(false);
        public void Restore() => root.gameObject.SetActive(true);

        public void Draw(Ride ride, bool preview, float dt)
        {
            ShowNightKit(false);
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

        public void DrawRace(CoastCircuit track, RaceBike bike, float dt)
        {
            ShowNightKit(false);
            root.SetLocalPositionAndRotation(track.Point(bike.Distance, bike.Side),
                track.Heading(bike.Distance) * Quaternion.Euler(0, bike.Yaw * Mathf.Rad2Deg, 0));
            Animate(dt, dt > 0, bike.Rpm, bike.Speed, false, bike.Braking, 0,
                bike.Lean, .48f * Mathf.InverseLerp(8, 13, bike.Speed));
        }

        internal void DrawBreu(BreuTrip trip, float rpm, float dt, bool brake)
        {
            ShowNightKit(false);
            var q=trip.Road.Face(trip.distance);
            root.SetLocalPositionAndRotation(trip.Road.Point(trip.distance,trip.side,trip.Height),
                q*Quaternion.Euler(0,-trip.lean*.51f,0));
            Animate(dt,dt>0,rpm,trip.speed,trip.crouch>.45f,brake,0,
                Mathf.Clamp(trip.lean,-16,16),.68f*Mathf.InverseLerp(7,12,trip.speed));
        }

        public void DrawRival(Ride ride, float dt)
        {
            var duel = ride.Story;
            float along = ride.Distance + (duel.Enemy.Escape ? -duel.Gap : duel.Gap);
            float leanIntoLane = (duel.Side - duel.Lane * Course.Lane) * 6;
            ShowNightKit(false);
            root.SetLocalPositionAndRotation(ride.Course.Point(along, duel.Side) - Vector3.forward * ride.Distance,
                ride.Course.Heading(along) * Quaternion.Euler(0, -leanIntoLane, 0));
            float speed = duel.RivalSpeed;
            Animate(dt, ride.State == Stage.Riding, speed / Ride.SpeedFor(1), speed, false, false, 0, leanIntoLane, .84f);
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
            bicycle.Spin(wheelAngle, pedalAngle);
            float pitch = 37 + pose * 29 + Standing * 18;
            float crouchTime = pose * motion.crouch.Duration;
            float pedalRoll = stroke * Mathf.Clamp(rpm / 30f, 0, 3.2f);
            var torso = Quaternion.Euler(pitch, stroke * drive * 6, pedalRoll + stroke * drive * 6)
                * motion.idle.Rotation(motion.idle.Spine, breath)
                * Quaternion.Slerp(Quaternion.identity, motion.crouch.Rotation(motion.crouch.Spine, crouchTime), .18f);
            var pelvis = new Vector3(stroke * drive * .023f, 1.115f + Standing * .21f - pose * .13f,
                -.262f + Standing * .16f);
            rider.Pose(torso, bicycle.Pedals, pedalAngle, pelvis, pose);
        }
    }
}
