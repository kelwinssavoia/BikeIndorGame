using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Trilha
{
    public enum Page
    {
        Home,
        Setup,
        Profiles,
        Controls,
        History,
        Ride,
        Neon,
        Music,
        ProfileEditor,
        Studio,
        Adventure,
        Coast
    }

    public sealed partial class TrailGame : MonoBehaviour
    {
        Records records;
        Profile P => records.Current;

        GameObject trailScenery;
        Forest forest;
        Cyclist cyclist;
        readonly Cyclist[] profileCyclists = new Cyclist[RiderCatalog.All.Length];
        Material trailMaterial;
        TrailDust dust;
        Jaguar jaguar;
        TrailWildlife wildlife;
        Ride fallRide;
        RiderFall ragdoll;
        float fallAge;
        bool wasFallingTree;
        const float FallDuration=3.15f;
        bool CrashShowing => playing && ride.Fall!=FallCause.None && (fallRide!=ride || fallAge<FallDuration);
        TrailWeather weather;
        TrailAudio sounds;
        Camera cam;
        Material visor;
        MeshRenderer visorSurface;
        Ride ride;
        readonly UsbPedal usb = new UsbPedal();
        SimPedal sim = new SimPedal();
        Page page;
        Result latest;
        float previousBest, accumulator;
        int sensorGeneration;
        bool saved, stickLatched, bendWas, wasAir, lowWas;
        int lastCleared;
        string Category => Result.Group(ride.Course.Seed, Course.Version, P.difficulty, P.free, P.usb, ride.Course.FirstRegion);

        bool UsingUsb => page == Page.Coast ? coastUsb :
            page == Page.Adventure || (playing && ride.Story != null) ? !storySim : P.usb;
        float Rhythm => UsingUsb ? usb.Stream.PerMinute / Mathf.Max(1, P.pulses) : sim.Rhythm;

        bool playing => page == Page.Ride;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            new GameObject("Trilha indoor").AddComponent<TrailGame>();
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            records = new Records(Application.persistentDataPath);
            Controls.Prepare(P);
            cam = Camera.main;
            cam.fieldOfView = 57;
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 240;
            CreateVisor();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            RenderSettings.skybox = new Material(Resources.Load<Shader>("TrailSky"));
            var mat = new Material(Resources.Load<Shader>("TrailColor"));
            Shader.SetGlobalTexture("_ValleyPhoto", Resources.Load<Texture2D>("Serra/Valley"));
            Shader.SetGlobalTexture("_TrailSigns", Resources.Load<Texture2D>("TrailSigns"));
            Shader.SetGlobalTexture("_CliffScan", Resources.Load<Texture2D>("Serra/Cliff"));
            Shader.SetGlobalTexture("_DirtScan", Resources.Load<Texture2D>("Surfaces/red_dirt_mud_01_diff"));
            Shader.SetGlobalTexture("_DirtNormal", Resources.Load<Texture2D>("Surfaces/red_dirt_mud_01_nor_gl"));
            Shader.SetGlobalTexture("_ForestScan", Resources.Load<Texture2D>("Surfaces/forest_ground_04_diff"));
            trailScenery = new GameObject("Cenário da trilha");
            trailScenery.transform.SetParent(transform, false);
            weather = new TrailWeather(trailScenery.transform);
            forest = new Forest(trailScenery.transform, mat);
            trailMaterial = mat;
            ApplyCharacter();
            dust = new TrailDust(trailScenery.transform);
            jaguar = new Jaguar(trailScenery.transform, mat);
            wildlife = new TrailWildlife(trailScenery.transform, mat);
            sounds = new TrailAudio(gameObject);
            ride = new Ride(Course.RecordSeed, P.difficulty, P.comfort, P.free ? P.firstRegion : 0);
            forest.Show(ride.Course, 0);
            cyclist.Draw(ride, true, 0);
            PositionCamera();
            weather.Draw(ride, cyclist, cam, !playing, P.muted, Time.unscaledDeltaTime);
#if TRILHA_CHECK
            StartPlayerCheck();
#endif
        }

        void ApplyCharacter()
        {
            int index = RiderCatalog.Index(P.character);
            var next = profileCyclists[index] ??= new Cyclist(transform, RiderCatalog.All[index].Character, P.bicycle, P.bikePaint);
            next.SetBike(P.bicycle, P.bikePaint);
            next.SetOutfit(P.kit);
            if (cyclist == next) return;
            cyclist?.Hide();
            cyclist = next;
            cyclist.Restore();
        }

        void Go(Page target)
        {
            if (page == Page.Coast && target != Page.Coast) LeaveCoast();
            if (page == Page.ProfileEditor && target != page && outfitStage) outfitStage.SetActive(false);
            if (page == Page.Studio && target != Page.Studio) ReleaseStudio();
            if (page == Page.Music && target != Page.Music)
            {
                StopPreview();
                musicRequest++;
                loadingMusic=false;
            }
            if (page == Page.Neon && target != Page.Neon)
            {
                neonMusic.Select(null);
                activeSet?.Dispose();
                activeSet=null;
                city.Show(false,cam);
                cyclist.ShowNightKit(false);
                trailScenery.SetActive(true);
            }
            page = target;
            selected = 0;
            pressed = false;
            editBinding = -1;
            historyPage = 0;
            historyCategory = null;
            if (target == Page.Home)
            {
                if (!P.usb && usb.Port != null && usb.Port.Length > 0) usb.Dispose();
                ride = new Ride(Course.RecordSeed, P.difficulty, P.comfort, P.free ? P.firstRegion : 0);
            }
        }

        void Begin()
        {
            if (P.usb && !usb.Connected)
            {
                Go(Page.Setup);
                return;
            }

            int seed = P.free ? Guid.NewGuid().GetHashCode() : Course.RecordSeed;
            StartRide(new Ride(seed, P.difficulty, P.comfort, P.free ? P.firstRegion : 0));
        }

        void StartRide(Ride next)
        {
            ride = next;
            weather.ResetLamp();
            sim = new SimPedal();
            latest = null;
            previousBest = ride.Story == null ? records.Best(Category, P.id) : 0;
            accumulator = 0;
            saved = false;
            sensorGeneration = usb.Stream.Generation;
            wasFallingTree=false;
            wasAir = bendWas = lowWas = false;
            lastCleared = 0;
            records.Save();
            Go(Page.Ride);
            Sound(Cue.Start);
        }

        void Sound(Cue cue) => sounds.Play(cue, P.muted);
        void Resume()
        {
            if (UsingUsb && !usb.Connected)
                return;
            sensorGeneration = usb.Stream.Generation;
            ride.Resume();
            selected = 0;
            Sound(Cue.Start);
        }

        void Finish(string why)
        {
            ride.End(why);
            SaveResult();
        }

        void SaveResult()
        {
            if (saved)
                return;
            saved = true;
            if (ride.Story != null)
            {
                SaveAdventure();
                selected = 0;
                if (ride.Fall == FallCause.None) Sound(ride.Story.Complete ? Cue.Record : Cue.Stop);
                return;
            }
            latest = new Result
            {
                profile = P.id,
                ended = DateTime.UtcNow.ToString("o"),
                reason = ride.Reason,
                seed = ride.Course.Seed,
                rules = Course.Version,
                usb = P.usb,
                free = P.free,
                difficulty = P.difficulty,
                comfort = P.comfort,
                pulses = P.pulses,
                scrollStep = P.sensitivity,
                firstRegion = ride.Course.FirstRegion,
                meters = ride.Distance,
                seconds = ride.ActiveTime,
                pauses = ride.Pauses,
                cleared = ride.Cleared
            };
            records.Data.results.Add(latest);
            records.Save();
            selected = 0;
            if(ride.Fall==FallCause.None) Sound(latest.meters > previousBest ? Cue.Record : Cue.Stop);
        }

        void Update()
        {
            if (records == null)
                return;
            float dt = Time.unscaledDeltaTime;
            if (UsingUsb)
                usb.Poll(Time.realtimeSinceStartup);
            if (page == Page.Coast) { UpdateCoast(dt); return; }
            if (page == Page.Studio) { UpdateStudio(); return; }
            if (page == Page.Neon)
            {
                UpdateNeon();
                return;
            }
            if (playing)
            {
                if (UsingUsb && (ride.State == Stage.Riding || ride.State == Stage.Ready) && (!usb.Connected || usb.Stream.Generation != sensorGeneration))
                    ride.Hold(false, "Sensor USB desconectado ou reiniciado.");
                if (ride.State == Stage.Riding || ride.State == Stage.Ready)
                    PlayInput(dt);
                else if (!CrashShowing)
                    MenuInput();
                if (ride.State == Stage.Finished)
                    SaveResult();
            }
            else
                MenuInput();
            forest.Show(ride.Course, ride.Distance);
            if(fallRide!=null && (fallRide!=ride || !playing))
            {
                ragdoll?.Dispose();
                ragdoll=null; fallRide=null; fallAge=0;
                cyclist.Restore();
            }
            cyclist.Draw(ride, !playing, dt);
            if (playing && ride.Story != null)
                (combatView ??= new AdventureView(trailScenery.transform, trailMaterial)).Draw(ride, cyclist, dt);
            else combatView?.Hide();
            dust.Draw(ride, playing, dt, weather.Rain);
            bool caught=ride.Fall==FallCause.Ambush || ride.Fall==FallCause.Jaguar;
            bool first=fallRide!=ride;
            if(playing && ride.Fall!=FallCause.None)
            {
                fallRide=ride;
                float before=fallAge;
                fallAge=Mathf.Min(FallDuration,fallAge+Mathf.Min(dt,.06f));
                if(caught) jaguar.Catch(ride,fallAge,first);
                if(ragdoll==null && (!caught || fallAge>=(ride.Fall==FallCause.Ambush ? .53f : .32f)))
                {
                    ragdoll=cyclist.Fall(ride);
                    Sound(Cue.Impact);
                }
                if(before<FallDuration && fallAge>=FallDuration)
                {
                    ragdoll?.Freeze();
                    Sound(latest != null && latest.meters > previousBest ? Cue.Record : Cue.Stop);
                }
            }
            else jaguar.Draw(ride, playing, dt);
            bool fallingTree=playing && ride.TreeTriggered && ride.TreeAge+fallAge<Ride.TreeFallSeconds;
            if(fallingTree && !wasFallingTree) Sound(Cue.Tree);
            if(!fallingTree && wasFallingTree && playing && ride.TreeTriggered) Sound(Cue.Impact);
            wasFallingTree=fallingTree;
            wildlife.Draw(ride,playing,P.muted,dt,fallAge);
            PositionCamera();
            UpdateMirror();
            UpdateVisor();
            Shader.SetGlobalFloat("_TrailAlarm", jaguar.Alarm);
            sounds.Air(playing && ride.State == Stage.Riding && !P.muted, ride.Speed, jaguar.Alarm, dt);
            weather.Draw(ride, cyclist, cam, !playing, P.muted, Time.unscaledDeltaTime);
        }

        void PlayInput(float dt)
        {
            if (Controls.Press(P, Command.Lamp)) weather.ToggleLamp();
            if (Controls.Press(P, Command.Pause))
            {
                ride.Hold(false, "Pausa manual");
                selected = 0;
                return;
            }

            if (Controls.Press(P, Command.Rest))
            {
                ride.Hold(true, "Recuperação solicitada");
                selected = 0;
                return;
            }

            var pad = Gamepad.current;
            ReadSimPedal();

            float stick = pad?.leftStick.x.ReadValue() ?? 0;
            int dir = Controls.Press(P, Command.Left) ? -1 : Controls.Press(P, Command.Right) ? 1 : 0;
            if (!stickLatched && Mathf.Abs(stick) > .62f)
            {
                dir = Math.Sign(stick);
                stickLatched = true;
            }

            if (Mathf.Abs(stick) < .3f)
                stickLatched = false;
            if (dir != 0)
            {
                int lane = ride.Lane;
                ride.Shift(dir);
                if (ride.Lane != lane)
                    Sound(Cue.Shift);
            }

            if (Controls.Press(P, Command.Jump))
                ride.Jump();
            bool duck = Controls.Held(P, Command.Duck) || (pad?.leftStick.y.ReadValue() ?? 0) < -.65f;
            float brake = Controls.Brake(P);
            var battle = ride.Story;
            bool fire = battle != null && Controls.Held(P, Command.Pulse);
            int wave = battle?.Passed ?? 0, shots = battle?.Shots ?? 0, hits = battle?.Hits ?? 0;
            int health = battle?.Health ?? 0, blocks = battle?.Blocks ?? 0;
            bool warning = battle?.Targeted == true;
            const float step = 1f / 120;
            accumulator += Mathf.Min(dt, .25f);
            while (accumulator >= step)
            {
                ride.Tick(step, Rhythm, duck, brake, fire);
                accumulator -= step;
            }
            if (battle != null)
            {
                if (battle.Shots > shots) Sound(Cue.Pulse);
                if (battle.Hits > hits) Sound(Cue.Spark);
                if (battle.Blocks > blocks) Sound(Cue.Clear);
                if (battle.Health < health) Sound(Cue.Impact);
                if (battle.Targeted && !warning) Sound(Cue.Warning);
                if (battle.Passed > wave)
                {
                    Sound(Cue.Burst);
                    SaveAdventure();
                }
            }

            if (ride.Airborne != wasAir)
                Sound(ride.Airborne ? Cue.Takeoff : Cue.Land);
            if (!bendWas && ride.BendZone)
                Sound(Cue.Bend);
            if (!lowWas && ride.LowTime > .15f && ride.Enforce)
                Sound(Cue.Warning);
            if (lastCleared != ride.Cleared)
                Sound(Cue.Clear);
            wasAir = ride.Airborne;
            bendWas = ride.BendZone;
            lowWas = ride.LowTime > .15f;
            lastCleared = ride.Cleared;
        }

        void ReadSimPedal()
        {
            var kb = Keyboard.current;
            if (!UsingUsb)
            {
                sim.Scroll(Mouse.current?.scroll.ReadValue().y ?? 0, P.sensitivity);
                if (kb?.pageUpKey.wasPressedThisFrame == true)
                    sim.Scroll(1, P.sensitivity);
                if (kb?.pageDownKey.wasPressedThisFrame == true)
                    sim.Scroll(-1, P.sensitivity);
            }
        }

        void PositionCamera()
        {
            float d = ride.Distance;
            Vector3 Relative(float z, float x, float h) => ride.Course.Point(z, x, h) - Vector3.forward * d;
            float motion = Mathf.InverseLerp(.4f, 11, ride.Speed);
            float desiredFov = playing ? Mathf.Lerp(54, 85, motion) - jaguar.InView*3 : 49;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, desiredFov, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 3));
            if (!playing)
            {
                Vector3 loc = Relative(d - 2.2f, -3.8f, 1.45f);
                cam.transform.SetPositionAndRotation(loc, Quaternion.LookRotation(Relative(d + .4f, .25f, 1.12f) - loc) * Quaternion.Euler(0, -17, 0));
            }
            else
            {
                float chase = jaguar.InView * (1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(Ride.PounceDuration+.25f,Ride.PounceDuration+1.65f,ride.ChaseTime)));
                float pullback=Mathf.Lerp(4.45f,3.65f,motion) + 3.2f*chase + .9f*jaguar.Watching + 1.6f*jaguar.LeapArc;
                var bridge = ride.Course.Here(d - pullback);
                float under = bridge.Kind == Challenge.Footbridge
                    ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(bridge.Gate - 6, bridge.Gate + 1, d))
                      * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(bridge.Gate + 9, bridge.Gate + 13, d)))
                    : 0;
                float lookout = jaguar.Watching * jaguar.Bank;
                float shoulder = Mathf.Lerp(ride.Side*.62f + .56f*motion,ride.Side*.91f,jaguar.Watching) + lookout*1.70f + jaguar.Bank*chase*2.12f;
                float height = 2.08f - .47f*motion + chase*.66f + ride.Height*.38f + ride.DeckHeight*.85f;
                var loc=Relative(d-pullback, shoulder, Mathf.Lerp(height,1.39f,under));
                var target=Relative(d+8f-chase*4,ride.Side*.33f+lookout*2.55f+jaguar.Bank*chase*.32f,.65f+ride.Height*.25f+ride.DeckHeight*.7f);
                if (ride.Story != null)
                {
                    float duel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ride.Story.StartAt - 12, ride.Story.StartAt, d));
                    loc += Vector3.up * (duel * .92f);
                    target += Vector3.up * (duel * .27f);
                }
                if (jaguar.Visible)
                {
                    var rider = Relative(d,ride.Side,1.05f+ride.Height+ride.DeckHeight);
                    var pair = Vector3.Lerp(rider,jaguar.FocusPoint,.52f) + ride.Course.Heading(d)*Vector3.forward*1.65f;
                    float track = Mathf.Clamp01(jaguar.Watching + chase);
                    target = Vector3.Lerp(target,pair,track*.90f);
                }
                float bees=wildlife.SwarmView*(1-jaguar.InView);
                loc=Vector3.Lerp(loc,Relative(d-ride.SwarmLead-3.9f,-2.55f,2.45f+ride.DeckHeight),bees);
                target=Vector3.Lerp(target,Relative(d-ride.SwarmLead*.35f,ride.Side*.7f,1.12f+ride.DeckHeight),bees);
                if(ride.Fall!=FallCause.None)
                {
                    var focus=ragdoll!=null ? ragdoll.Focus : Relative(d,ride.Side,1.15f+ride.DeckHeight+ride.Height);
                    var bank=ride.FallBank;
                    // Keep the lens on the cleared trail while the rider can slide into the verge.
                    float station=d+focus.z;
                    var right=ride.Course.Heading(station)*Vector3.right;
                    float lateral=Vector3.Dot(focus-Relative(station,0,0),right);
                    float side=Mathf.Clamp(-lateral*.48f-bank*.75f,-1.5f,1.5f);
                    float viewStation=station-4.15f, eyeHeight=2.48f;
                    var section=ride.Course.Here(d);
                    if(ride.Fall==FallCause.Rocks)
                    {
                        viewStation=Mathf.Min(section.Gate-2.8f,viewStation);
                        side=section.SafeLane*1.85f;
                    }
                    if(ride.Fall==FallCause.Bridge)
                    {
                        viewStation=Mathf.Min(section.Gate-2.2f,viewStation);
                        eyeHeight=1.55f;
                    }
                    if(ride.Fall==FallCause.Ramp)
                    {
                        viewStation=Mathf.Clamp(station+.8f,section.Gate+1.2f,section.Exit-.7f);
                        side=lateral>0 ? -3.35f : 3.35f;
                    }
                    var eye=Relative(viewStation,side,eyeHeight+ride.Course.Here(viewStation).HillHeight(viewStation,side));
                    float cut=Mathf.SmoothStep(0,1,fallAge/.29f);
                    loc=Vector3.Lerp(loc,eye,cut);
                    target=Vector3.Lerp(target,focus+Vector3.up*.14f,cut);
                }
                cam.transform.SetPositionAndRotation(loc, Quaternion.LookRotation(target - loc));
            }
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && page == Page.Coast) PauseCoast("A janela do jogo perdeu o foco.");
            if (!focus && page == Page.Studio) PauseStudio();
            if (!focus && page == Page.Neon) HoldNeon("A janela perdeu o foco.");
            if (!focus && playing && ride != null && (ride.State == Stage.Riding || ride.State == Stage.Ready))
            {
                ride.Hold(false, "A janela do jogo perdeu o foco.");
                selected = 0;
            }
        }

        void OnApplicationQuit()
        {
            if (records == null)
                return;
            if (page == Page.Studio) SaveStudioDraft();
            if (page == Page.Neon && !saved) EndNeon("Aplicativo encerrado.");
            if (playing && !saved)
                Finish("Aplicativo encerrado.");
            usb.Dispose();
        }
    }
}
