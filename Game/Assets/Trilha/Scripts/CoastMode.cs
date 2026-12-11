using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        CoastCircuit coast;
        GameObject island;
        Cyclist[] peloton;
        readonly Cyclist[] coastRiders = new Cyclist[RiderCatalog.All.Length];
        CoastRace race;
        int coastLevel, coastUnlocked;
        bool coastUsb;
        bool SimTrigger => Array.IndexOf(P.pad, "rightTrigger") < 0;
        float coastTime, coastBest;
        Texture2D coastChart, coastDot;

        void OpenCoast()
        {
            if (!island)
            {
                coast = new CoastCircuit();
                island = new GameObject("Costa do Farol");
                island.transform.SetParent(transform, false);
                new CoastScenery(island.transform, coast);
                CreateCoastChart();
            }
            coastUsb = P.usb;
            island.SetActive(true);
            trailScenery.SetActive(false);
            visorSurface.enabled = false;
            if (rearCamera) rearCamera.enabled = false;
            CoastMenu(records.RaceLevel(coastUsb));
        }

        void CoastMenu(int level)
        {
            race = null;
            coastUnlocked = records.RaceLevel(coastUsb);
            SelectCoastLevel(level);
            Go(Page.Coast);
            cyclist.Hide();
            if (peloton != null)
                foreach (var other in peloton) other.Hide();
            sounds.Air(false, 0, 0, 0);
        }

        void SelectCoastLevel(int level)
        {
            coastLevel = Mathf.Clamp(level, 0, coastUnlocked);
            coastBest = -records.Best(Result.RaceGroup(CoastRace.Version, coastLevel, coastUsb), P.id);
        }

        void LeaveCoast()
        {
            island.SetActive(false);
            trailScenery.SetActive(true);
            cyclist.Restore();
            sounds.Air(false, 0, 0, 0);
            race = null;
        }

        void StartCoast()
        {
            if (coastUsb && !usb.Connected) return;
            race = new CoastRace(coast, coastLevel, P.character);
            peloton ??= new Cyclist[race.Field.Length - 1];
            for (int i = 0; i < peloton.Length; i++)
            {
                var b = race.Field[i + 1];
                var rider = coastRiders[RiderCatalog.Index(b.Character)] ??= new Cyclist(island.transform, b.Character);
                rider.SetOutfit(new RiderKit { jersey = b.Dye, shorts = 5, shoes = 4, helmet = b.Dye });
                peloton[i] = rider;
            }
            cyclist.Restore();
            sim = new SimPedal();
            accumulator = 0;
            sensorGeneration = usb.Stream.Generation;
            selected = 0;
            Sound(Cue.Start);
        }

        void PauseCoast(string why)
        {
            if (race == null || race.State == Stage.Finished) return;
            race.Pause(why);
            selected = 0;
        }

        void ResumeCoast()
        {
            if (coastUsb && !usb.Connected) return;
            sensorGeneration = usb.Stream.Generation;
            race.Resume();
            selected = 0;
            Sound(Cue.Start);
        }

        void SaveCoast()
        {
            var result = new Result
            {
                profile = P.id, rules = CoastRace.Version, ended = DateTime.UtcNow.ToString("o"),
                reason = "Costa do Farol", usb = coastUsb, difficulty = race.Level,
                meters = race.Total, seconds = race.Clock, completedLaps = race.Laps,
                bestLap = race.BestLap, racePlace = race.Player.Place, pauses = race.Pauses,
                pulses = P.pulses, scrollStep = P.sensitivity
            };
            records.Data.results.Add(result);
            records.Save();
            selected = 0;
            Sound(race.Qualified ? Cue.Record : Cue.Stop);
        }

        void UpdateCoast(float dt)
        {
            float elapsed = 0;
            if (race == null || race.State == Stage.Paused || race.State == Stage.Finished)
            {
                MenuInput();
                if (page != Page.Coast) return;
            }
            else if (coastUsb && (!usb.Connected || sensorGeneration != usb.Stream.Generation))
                PauseCoast("Sensor USB desconectado ou reiniciado.");
            else if (Controls.Press(P, Command.Pause) || Controls.Press(P, Command.Rest))
                PauseCoast("A corrida e o cronômetro estão parados.");
            else
            {
                ReadSimPedal();
                var pad = Gamepad.current;
                float steering = pad?.leftStick.ReadValue().x ?? 0;
                bool left = Controls.Held(P, Command.Left), right = Controls.Held(P, Command.Right);
                if (left || right) steering = (right ? 1 : 0) - (left ? 1 : 0);
                float rpm = Rhythm, brake = Controls.Brake(P);
                if (!coastUsb && SimTrigger)
                    rpm = Mathf.Max(rpm, (pad?.rightTrigger.ReadValue() ?? 0) * 120);
                int lap = race.Lap, countdown = Mathf.CeilToInt(race.Countdown);
                float before = race.Clock;
                const float step = 1f / 120;
                accumulator += Mathf.Min(dt, .25f);
                while (accumulator >= step)
                {
                    race.Tick(step, rpm, steering, brake);
                    accumulator -= step;
                }
                elapsed = race.Clock - before;
                if (race.State == Stage.Finished) SaveCoast();
                else if (race.Lap != lap || countdown > 0 && race.Countdown == 0) Sound(Cue.Clear);
                else if (Mathf.CeilToInt(race.Countdown) < countdown) Sound(Cue.Start);
            }
            coastTime += race == null ? dt : elapsed;
            CoastLight();
            if (race == null)
            {
                var eye = coast.Point(-16, 6, 6.6f);
                cam.fieldOfView = 51;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(coast.Point(19, -17, 1.7f) - eye));
                return;
            }

            var player = race.Player;
            float s = player.Distance, side = player.Side;
            cyclist.DrawRace(coast, player, elapsed);
            foreach (var b in race.Field)
            {
                if (b == player) continue;
                var rider = peloton[b.Number - 1];
                float gap = coast.Gap(s, b.Distance);
                if (b.Finish > 0 || gap < -5 || gap > 125 || gap < -1.5f && Mathf.Abs(b.Side - side) < 1.13f)
                    rider.Hide();
                else
                {
                    rider.Restore();
                    rider.DrawRace(coast, b, elapsed);
                }
            }
            float flow = Mathf.InverseLerp(0, 14, player.Speed);
            cam.fieldOfView = 56 + 12 * flow;
            var loc = coast.Point(s - 4.65f, side * .87f, 2.59f - .32f * flow);
            var aim = coast.Point(s + 7, side * .64f, .96f);
            cam.transform.SetPositionAndRotation(loc, Quaternion.LookRotation(aim - loc));
            sounds.Air(!P.muted && race.State == Stage.Riding, player.Speed, 0, dt);
        }

        void CoastLight()
        {
            var sun = new Vector3(-.71f, .85f, -.46f).normalized;
            RenderSettings.sun.transform.rotation = Quaternion.LookRotation(-sun);
            RenderSettings.sun.shadowStrength = .88f;
            Shader.SetGlobalVector("_TrailSun", sun);
            Shader.SetGlobalVector("_TrailSunColor", new Vector4(1,.94f,.83f,1));
            Shader.SetGlobalVector("_TrailAmbient", new Vector4(.51f,.62f,.71f,1));
            Shader.SetGlobalVector("_TrailHorizon", new Vector4(.82f,.93f,.98f,1));
            Shader.SetGlobalVector("_TrailZenith", new Vector4(.15f,.56f,.89f,1));
            Shader.SetGlobalVector("_TrailClimate", new Vector4(0,0,.0056f,0));
            Shader.SetGlobalVector("_TrailClock", new Vector4(0,coastTime,1,0));
            Shader.SetGlobalFloat("_TrailAlarm", 0);
        }
    }
}
