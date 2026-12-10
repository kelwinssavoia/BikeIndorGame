#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        public void StartPlayerCheck() => StartCoroutine(CheckFrames());
        IEnumerator CheckNeonPlayer(string folder, Mouse mouse, Gamepad pad)
        {
            yield return new WaitForSecondsRealtime(.6f);
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadDown));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
            if(page!=Page.Music) throw new InvalidOperationException("Biblioteca ausente no menu");
            // The last button starts the selected music. Navigate and submit through
            // the same repaint/input cycle as a player using the controller.
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadUp));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
            if(page!=Page.Neon) throw new InvalidOperationException("Circuito Neon ausente no menu");
            for(int i=0;i<20 && Rhythm<55;i++)
            {
                mouse.MakeCurrent();
                InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,(55-Rhythm)/P.sensitivity));
                yield return null;
            }
            yield return new WaitForSecondsRealtime(6.7f);
            if(neon.Score==0 || neonRpm!=55 || neon.Distance<20 || trailScenery.activeSelf)
                throw new InvalidOperationException($"Pedalada ou cenário: {neon.Score}, {neonRpm}, {neon.Distance}, tempo {neon.Time}, pausa {neonPaused} {neonReason}");
            var tracks=GetComponents<AudioSource>();
            var intro=tracks.Single(a=>a.clip && a.clip.name=="Boulevard");
            if(!intro.isPlaying || Math.Abs(intro.time-neon.Time)>.22) throw new InvalidOperationException("Intro fora do tempo");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"circuito-neon.png"));
            yield return new WaitForSecondsRealtime(.3f);
            HoldNeon("Teste");
            double paused=neon.Time;
            yield return new WaitForSecondsRealtime(.4f);
            if(neon.Time!=paused) throw new InvalidOperationException("Pausa avançou");
            ResumeNeon();
            yield return new WaitForSecondsRealtime(1.4f);
            if(neon.Time<paused+1) throw new InvalidOperationException("Retomada");
            EndNeon("Teste");
            if(records.Ranking(Result.NeonGroup(NeonRun.Version,false)).Single().points!=neon.Score)
                throw new InvalidOperationException("Ranking");
            var loop=tracks.Single(a=>a.clip && a.clip.name=="BoulevardLoop");
            neonMusic.StartAt(NeonRun.TimeAtBeat(160)-.6,false);
            yield return new WaitForSecondsRealtime(1.6f);
            if(!loop.isPlaying || Math.Abs(loop.time-(neonMusic.Position-NeonRun.TimeAtBeat(160)))>.22)
                throw new InvalidOperationException("Loop fora do tempo");
            Go(Page.Home);
            Begin();
            if(!playing || !trailScenery.activeSelf) throw new InvalidOperationException("Retorno à trilha");
            File.WriteAllText(Path.Combine(folder,"neon-check.txt"),$"Menu, scroll, áudio, pausa, ranking e retorno à trilha passaram. {neon.Score} pontos.");
            Application.Quit();
        }

        IEnumerator CheckFrames()
        {
            // Isolate the exercise from every real profile, including the save on quit.
            string folder = Path.Combine(Path.GetTempPath(), "trilha-check-" + Guid.NewGuid().ToString("N"));
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            records = new Records(folder);
            Controls.Prepare(P);
            string report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "player-check.txt"));
            if (Application.isEditor)
                report = Path.Combine(folder, "player-check.txt");
            Debug.Log("Verificação do player: " + report);
            var mouse = InputSystem.AddDevice<Mouse>();
            var pad = InputSystem.AddDevice<Gamepad>();
            var frames = new List<float>(10000);
            string failure = visor.shader.isSupported && forest != null ? "" : "Visor indisponível no player";
            float[] checkpoints = { 165, 282, 418, 548, 550 };
            string[] views = { "mata", "chuva", "poente", "noite", "farol" };
            var wildlifeSeen=new HashSet<Challenge>();
            bool treeShot=false,beeShot=false,standingTree=false,quietArea=false;
            Vector3 standingRoot=Vector3.zero;
            int standingIndex=-1;
            var tree=trailScenery.transform.Find("Árvore da fuga");
            int captured = 0;
            int phase = 0, cycle = 0;
            float start = Time.realtimeSinceStartup, high = 0, heldDistance = 0;
            bool lowShot = false, recoveredCadence = false;
            bool watchShot=false, leapShot=false, curveShot=false, rampShot=false, standingSeen=false, closed=false, opened=false;
            string[] args=Environment.GetCommandLineArgs();
            int library=Array.IndexOf(args,"-neonBiblioteca");
            if(library>=0 && library+1<args.Length)
            {
                yield return CheckMusicLibrary(args[library+1]);
                yield break;
            }
            int guide=Array.IndexOf(args,"-guiaNeon");
            if(guide>=0 && guide+1<args.Length)
            {
                yield return GuideNeon(mouse,args[guide+1]);
                yield break;
            }
            if(Array.IndexOf(args,"-circuitoNeon")>=0)
            {
                yield return CheckNeonPlayer(Path.GetDirectoryName(report),mouse,pad);
                yield break;
            }
            if(Array.IndexOf(args,"-trilhaQuedas")>=0)
            {
                yield return CheckFalls(Path.GetDirectoryName(report));
                yield break;
            }
            int capture=Array.IndexOf(args,"-trilhaFrames");
            if(capture>=0 && capture+1<args.Length) StartCoroutine(FilmEncounter(args[capture+1],Array.IndexOf(args,"-trilhaPlacas")>=0));
            bool hillShot = false, rockShot = false, catShot = false, sprintInput = false;
            bool froze = false, resumed = false, snap = false, previousPause = false;
            yield return new WaitForSecondsRealtime(1);
            // Submit through the same menu and input path as a controller.
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            while (Time.realtimeSinceStartup - start < 225 && failure == "" && (!playing || ride.Distance < 1280 || (beeShot && ride.SwarmEscapes==0)))
            {
                if (!playing)
                {
                    if (Time.realtimeSinceStartup - start > 6)
                        failure = "Menu did not start via gamepad";
                    yield return null;
                    continue;
                }

                var state = new GamepadState();
                if (phase == 0 && Rhythm < 75)
                    InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 1));
                else if (phase == 0)
                {
                    high = Rhythm;
                    phase = 1;
                    InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, -1));
                }
                else if (phase == 1)
                {
                    if (Rhythm >= high)
                        failure = "Negative scroll did not reduce rhythm";
                    phase = 2;
                }

                if (ride.State == Stage.Riding)
                {
                    if (ride.Distance > 12)
                        frames.Add(Time.unscaledDeltaTime);
                    var s = ride.Course.Ahead(ride.Distance);
                    float gap = s.Gate - ride.Distance;
                    if (!lowShot && ride.Distance >= 21 && Rhythm > 20 && cycle % 3 == 0)
                        InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,-1));
                    if (!lowShot && ride.SecondsToIncreaseCadence is > 0 and <= 8)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-acelere.png"));
                        lowShot = true;
                    }
                    if (lowShot && !recoveredCadence)
                    {
                        if (Rhythm < 70 && cycle % 3 == 0)
                            InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,1));
                        recoveredCadence = Rhythm >= 70 && ride.SecondsToIncreaseCadence == 0;
                    }

                    if ((s.Kind == Challenge.Holes || s.Kind == Challenge.Hill) && gap < 30)
                    {
                        int safe = Enumerable.Range(0, 3).First(l => (s.HoleMask(ride.Distance) & (1 << l)) == 0) - 1;
                        if (ride.Lane != safe && cycle % 3 == 0)
                            state = state.WithButton(safe < ride.Lane ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
                    }

                    if(s.HasWildlife && gap<29)
                    {
                        int lane=s.Kind==Challenge.Hive && !beeShot ? s.AnimalLane : s.AnimalLane<=0 ? 1 : -1;
                        if(ride.Lane!=lane && cycle%3==0)
                            state=state.WithButton(lane<ride.Lane ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
                        if(gap>2 && gap<6 && wildlifeSeen.Add(s.Kind))
                            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-"+s.Kind+".png"));
                    }
                    if(!beeShot && ride.Swarmed && ride.ActiveTime-ride.HiveTime>1.2f)
                    {
                        beeShot=true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-enxame.png"));
                    }
                    if(s.Kind==Challenge.WildlifeArea && gap<4) quietArea=true;
                    if(!standingTree && s.Kind==Challenge.Jaguar && s.TreeStation-ride.Distance<35 && !ride.TreeTriggered)
                    {
                        standingTree=tree && tree.gameObject.activeInHierarchy;
                        if(standingTree)
                        {
                            standingRoot=tree.position+Vector3.forward*ride.Distance;
                            standingIndex=s.Index;
                            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-arvore-em-pe.png"));
                        }
                    }
                    if(ride.TreeFalling && ride.ChaseSection.Index==standingIndex && tree &&
                        (Vector3.Distance(standingRoot,tree.position+Vector3.forward*ride.Distance)>.35f || Time.timeScale!=1))
                        failure="A árvore mudou de posição ou a queda alterou o tempo.";
                    if(!treeShot && ride.TreeTriggered && ride.Distance>ride.ChaseSection.TreeStation+.9f && ride.TreeFalling && rearCamera && rearCamera.enabled)
                    {
                        treeShot=true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-arvore.png"));
                    }
                    if (s.Kind == Challenge.Log && gap > 0 && gap < ride.Speed * .39f && !ride.Airborne)
                        state = state.WithButton(GamepadButton.South);
                    if ((s.Kind == Challenge.Footbridge || s.Kind == Challenge.Bird) && gap < 7)
                        state = state.WithButton(GamepadButton.East);
                    if (s.Kind == Challenge.Bend && gap < 23)
                        state.leftTrigger = .78f;
                    if (!froze && ride.Airborne && ride.Distance > 60)
                        state = state.WithButton(GamepadButton.Start);
                    if (s.Kind == Challenge.Jaguar && !catShot && !ride.Chased && gap > 0 && Rhythm > 55 && cycle % 6 == 0)
                        InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, -1));
                    if (s.Kind == Challenge.Ramp && gap > 0 && Rhythm * .387f < (s.Index == 4 ? 39 : s.RampKmh+1) && cycle % 4 == 0)
                        InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,1));
                    if(ride.Swarmed && !ride.Chased && Rhythm<ride.SwarmGoal+15 && cycle%4==0)
                        InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,1));
                    if (s.Kind != Challenge.Ramp && !ride.Chased && !ride.Swarmed && Rhythm > 70 && cycle % 8 == 0)
                        InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,-1));
                    if (ride.Chased && ride.ChaseTime > Ride.PounceDuration + 1.25f && Rhythm < 75 && cycle % 8 == 0)
                    {
                        InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 1));
                        sprintInput = true;
                    }
                    if (ride.Chased && ride.ChaseTime >= Ride.PounceDuration)
                    {
                        standingSeen |= cyclist.Standing>.98f;
                        closed |= ride.ChaseLead<3.8f;
                        opened |= closed && ride.ChaseLead>6;
                    }
                    if (!rampShot && s.Kind == Challenge.Ramp && s.RampTier>0 && gap>15 && gap<23)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-rampa-longa.png"));
                        rampShot=true;
                    }
                    if (!hillShot && s.Kind == Challenge.Hill && gap < 6 && gap > 0)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-morro.png"));
                        hillShot = true;
                    }
                    if (!rockShot && s.Kind == Challenge.Footbridge && gap < 7 && gap > 0)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-passagem.png"));
                        rockShot = true;
                    }
                    if (!watchShot && !ride.Chased && s.Kind == Challenge.Jaguar && gap > 0 && gap < 10 && jaguar.Visible)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-espreita.png"));
                        watchShot=true;
                    }
                    if (!leapShot && ride.Chased && ride.ChaseTime > Ride.PounceDuration*.60f)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-bote.png"));
                        leapShot=true;
                    }
                    if (!curveShot && s.Kind == Challenge.Bend && !ride.Airborne && ride.BendZone && gap < 28 && gap > 24)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-curva.png"));
                        curveShot=true;
                    }
                    if (!catShot && ride.Chased && ride.ChaseTime > 4.0f)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-onca.png"));
                        catShot = true;
                    }
                    if (captured < checkpoints.Length && ride.Distance >= checkpoints[captured])
                    {
                        if (captured==1 && weather.Rain < .9f) failure="Rain transition missing";
                        if (captured==3 && (weather.Darkness<.9f || weather.Lamp)) failure="Expected unlit night";
                        if (captured==4 && !weather.Lamp) failure="Headlamp button did not switch on";
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-"+views[captured]+".png"));
                        if(captured==3) state=state.WithButton(GamepadButton.North);
                        captured++;
                    }
                    if (!snap && ride.Distance >= 27)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "trilha-jogando.png"));
                        snap = true;
                    }
                }

                if (ride.State == Stage.Paused)
                {
                    if (!froze)
                    {
                        heldDistance = ride.Distance;
                        froze = true;
                        if (!ride.Airborne)
                            failure = "Unexpected pause outside flight";
                    }

                    if (ride.Distance != heldDistance)
                        failure = "Paused distance advanced";
                    if (previousPause && !resumed)
                    {
                        state = state.WithButton(GamepadButton.South);
                        resumed = true;
                    }

                    previousPause = true;
                }

                if (ride.State == Stage.Finished)
                    failure = ride.Reason + " @ " + ride.Distance;
                InputSystem.QueueStateEvent(pad, state);
                cycle++;
                yield return null;
            }

            if (captured != checkpoints.Length || !froze || !resumed || !snap || phase != 2 || ride.Distance < 1280 || ride.Cleared < 22 || ride.Escapes < 1 || !hillShot || !rockShot || !catShot || !watchShot || !leapShot || !curveShot || !sprintInput || !lowShot || !recoveredCadence || !rampShot || !standingSeen || !closed || !opened || wildlifeSeen.Count!=4 || !standingTree || !quietArea || !treeShot || !beeShot || ride.SwarmEscapes<1)
                failure += $" Incomplete run. Ramp={rampShot}, sprint={standingSeen}, near={closed}, far={opened}, fauna={wildlifeSeen.Count}, árvore={treeShot}, enxame={beeShot}/{ride.SwarmEscapes}.";
            if (playing && !saved)
                Finish("Verificação encerrada.");
            frames.Sort();
            var summary = $"{(failure == "" ? "PASS" : "FAIL")} {failure}\n{Screen.width}x{Screen.height} · {SystemInfo.graphicsDeviceName} · {ride.Distance:F1} m · {ride.Cleared} desafios · {ride.Escapes} fugas" + $"\n{frames.Count} frames · média {(frames.Count > 0 ? frames.Count / frames.Sum() : 0):F1} FPS · p95 {(frames.Count > 0 ? frames[(int)(frames.Count * .95f)] * 1000 : 0):F1} ms" + $"\nScroll {high:F0} → {Rhythm:F0}. Pausa e retomada em voo: {resumed}.\n";
            File.WriteAllText(report, summary);
            Debug.Log(summary);
            InputSystem.RemoveDevice(pad);
            InputSystem.RemoveDevice(mouse);
            if (!Application.isEditor)
                Application.Quit(failure == "" ? 0 : 1);
        }

        IEnumerator CheckFalls(string directory)
        {
            string failure="";
            var results=new List<string>();
            foreach(FallCause cause in Enum.GetValues(typeof(FallCause)))
            {
                if(cause==FallCause.None) continue;
                Begin();
                const float step=1f/120;
                while(ride.State==Stage.Ready) ride.Tick(step,65,false,0);
                var kinds=new[]{Challenge.Holes,Challenge.Log,Challenge.Hill,Challenge.Footbridge,Challenge.Ramp,Challenge.Bend,Challenge.Jaguar,Challenge.Holes,Challenge.Snake,Challenge.Deer,Challenge.Bird,Challenge.Hive,Challenge.Jaguar};
                var section=Enumerable.Range(0,128).Select(ride.Course.At).First(q=>q.Kind==kinds[(int)cause-1]);
                int blocked=Enumerable.Range(0,3).FirstOrDefault(n=>(section.Mask&(1<<n))!=0);
                ride.Distance=section.Gate-.012f;
                ride.Side=(ride.Lane=blocked-1)*Course.Lane;
                ride.Speed=cause==FallCause.Ramp ? 3 : 9;
                if(cause==FallCause.Pit)
                {
                    var hole=section.Hole(blocked);
                    ride.Distance=hole.Start+hole.Length*.5f;
                }
                if(section.HasWildlife)
                {
                    ride.Distance=section.AnimalStation;
                    ride.Side=(ride.Lane=section.AnimalLane)*Course.Lane;
                }
                if(cause==FallCause.Tree)
                {
                    ride.Distance=section.Gate;
                    ride.Tick(step,66,false,0);
                    ride.Lane=0; ride.Side=0;
                    ride.Distance=section.TreeStation-16; ride.Speed=Ride.SpeedFor(47);
                }
                if(cause==FallCause.Ambush) { ride.Distance=0; ride.Speed=0; }
                for(int i=0;i<2300 && ride.State==Stage.Riding;i++)
                    ride.Tick(step,cause==FallCause.Ambush || cause==FallCause.Jaguar || cause==FallCause.Bees ? 0 : cause==FallCause.Tree ? 47 : 63,false,0);
                if(ride.Fall!=cause) { failure="Causa esperada "+cause+", encontrada "+ride.Fall; break; }
                yield return null;
                while(fallAge<.63f && playing) yield return null;
                if(!CrashShowing || ragdoll==null || ragdoll.BodyCount!=11)
                { failure="Corpos ou sequência ausentes em "+cause; break; }
                var contact=ragdoll.Focus;
                ScreenCapture.CaptureScreenshot(Path.Combine(directory,"queda-"+cause+".png"));
                while(CrashShowing) yield return null;
                if(!saved || latest.reason!=ride.Reason || Vector3.Distance(contact,ragdoll.Focus)<.02f || float.IsNaN(ragdoll.Focus.y) || float.IsInfinity(ragdoll.Focus.y))
                { failure="Resultado ou movimento físico inválido em "+cause; break; }
                results.Add(cause+" · 11 corpos · "+ride.Reason);
                Go(Page.Home); yield return null;
                if(ragdoll!=null) {failure="Queda persistiu ao sair"; break;}
            }
            var summary=(failure=="" ? "PASS" : "FAIL "+failure)+"\n"+string.Join("\n",results);
            File.WriteAllText(Path.Combine(directory,"quedas-check.txt"),summary);
            Debug.Log(summary);
            if(!Application.isEditor) Application.Quit(failure=="" ? 0 : 1);
        }

        IEnumerator FilmEncounter(string directory, bool signs)
        {
            Directory.CreateDirectory(directory);
            var screen=new RenderTexture(Screen.width,Screen.height,0);
            var small=new RenderTexture(768,432,0);
            var jpeg=new Texture2D(768,432,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            float next=0;
            int index=0;
            try
            {
                while(true)
                {
                    yield return end;
                    if(!playing || ride.State!=Stage.Riding) continue;
                    if (signs)
                    {
                        if (ride.Distance > 220) break;
                        if (ride.Distance < 20 || (ride.Distance > 40 && ride.Distance < 140))
                        {
                            next = ride.ActiveTime;
                            continue;
                        }
                    }
                    else
                    {
                        if(index==0 && (ride.Chased || ride.Course.NextJaguar(ride.Distance).Gate-ride.Distance>27)) continue;
                        if(index>0 && ride.Escapes>0 && !jaguar.Visible) break;
                    }
                    if(ride.ActiveTime<next) continue;
                    if(index==0) next=ride.ActiveTime;
                    next+=1f/15;
                    ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
                    Graphics.Blit(screen,small);
                    var old=RenderTexture.active;
                    RenderTexture.active=small;
                    jpeg.ReadPixels(new Rect(0,0,768,432),0,0,false);
                    RenderTexture.active=old;
                    File.WriteAllBytes(Path.Combine(directory,$"frame-{index++:D4}.jpg"),jpeg.EncodeToJPG(85));
                }
            }
            finally
            {
                screen.Release(); small.Release();
                Destroy(screen); Destroy(small); Destroy(jpeg);
            }
        }
    }
}
#endif

