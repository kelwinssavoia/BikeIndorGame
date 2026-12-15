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

        IEnumerator MenuTap(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
        }

        IEnumerator CheckNeonPlayer(string folder, Mouse mouse, Gamepad pad, NeonPlay mode)
        {
            yield return new WaitForSecondsRealtime(.6f);
            yield return MenuTap(pad, GamepadButton.DpadDown);
            yield return MenuTap(pad, GamepadButton.South);
            if(page!=Page.Music) throw new InvalidOperationException("Circuito Neon ausente no menu");
            yield return MenuTap(pad, GamepadButton.DpadUp);
            if(mode==NeonPlay.Average)
            {
                yield return MenuTap(pad, GamepadButton.DpadLeft);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"neon-menu.png"));
                yield return null;
            }
            yield return MenuTap(pad, GamepadButton.South);
            if(page!=Page.Neon || neonPlay!=mode) throw new InvalidOperationException("Modo musical ausente no menu: "+mode);
            if(mode==NeonPlay.Average)
            {
                yield return CheckAveragePlayer(folder,mouse);
                yield break;
            }
            yield return CheckNotePlayer(folder,mouse);
        }

        IEnumerator CheckAveragePlayer(string folder,Mouse mouse)
        {
            var average=(AverageRhythm)musicLoop;
            // Simulate the audio clock advancing while the first frame loads.
            double start=neon.Time;
            neonMusic.StartLoop(start+1.2,average,P.muted);
            yield return null;
            if(neonPaused || neon.Time!=start || neonMusic.Position>=start+1 || average.HasSamples)
                throw new InvalidOperationException("Atraso na largada interrompeu a contagem");
            void SetRpm(int rpm)
            {
                mouse.MakeCurrent();
                InputSystem.QueueDeltaStateEvent(mouse.scroll,new Vector2(0,(rpm-Rhythm)/P.sensitivity));
            }
            SetRpm(55);
            yield return new WaitForSecondsRealtime(5);
            if(!average.InRange || average.Average!=55 || average.Score<=0 || notePress!=null)
                throw new InvalidOperationException("Média inicial e pontuação");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"ritmo-medio.png"));
            yield return null;
            HoldNeon("Teste de média");
            int score=average.Score;
            yield return new WaitForSecondsRealtime(.4f);
            if(average.Score!=score || average.Average!=55) throw new InvalidOperationException("Pausa alterou a média");
            ResumeNeon();
            SetRpm(100);
            yield return new WaitForSecondsRealtime(2);
            if(average.Average<73 || average.Average>81 || average.InRange)
                throw new InvalidOperationException("Janela móvel de 4 s: "+average.Average);
            score=average.Score;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"ritmo-acima.png"));
            yield return new WaitForSecondsRealtime(3);
            if(average.Score>=score || average.Average!=100) throw new InvalidOperationException("Redução fora da faixa");
            SetRpm(60);
            yield return new WaitForSecondsRealtime(4.5f);
            score=average.Score;
            yield return new WaitForSecondsRealtime(1);
            var recording=Resources.Load<AudioClip>(PedalChart.Recording);
            if(!average.InRange || average.Score<=score || average.Target<=55 || !GetComponents<AudioSource>().Any(v=>
                v.clip==recording && v.isPlaying && v.pitch==1 && Math.Abs(v.time-(average.ClipLead+neon.Time-average.RecordingStart))<.13))
                throw new InvalidOperationException("Volta à faixa e áudio");
            EndNeon("Encerrado pelo ciclista.");
            var disk=new Records(records.Folder);
            if(latest.rules!=AverageRhythm.Rules || disk.Best(latest.Category,P.id)!=average.Score ||
                disk.Ranking(Result.NeonGroup(PedalNotes.Rules,false,PedalChart.MusicKey)).Any())
                throw new InvalidOperationException("Ranking de ritmo médio");
            BeginNeon(neonPlay);
            if(!(musicLoop is AverageRhythm) || NeonScore!=0) throw new InvalidOperationException("Repetir ritmo médio");
            HoldNeon("Fim da verificação");
            Go(Page.Home);
            File.WriteAllText(Path.Combine(folder,"ritmo-medio.txt"),
                $"Menu, scroll, média de 4 s, meta móvel, ganho, perda, pausa, áudio, ranking separado e reinício passaram. {average.Score} pontos.");
            Application.Quit();
        }

        IEnumerator ResumeUnattendedNotes(List<float> frameTimes)
        {
            double nextReport=0;
            while(page==Page.Neon && !saved)
            {
                if(neonPaused && (neonReason=="A janela perdeu o foco." || neonReason=="A reprodução foi interrompida."))
                {
                    Debug.Log($"Retomada automática do teste em {neon.Time:F2} s. {neonReason}");
                    ResumeNeon();
                }
                else if(!neonPaused && neon.Time>notes.FirstBeat) frameTimes.Add(Time.unscaledDeltaTime*1000);
                if(Time.realtimeSinceStartupAsDouble>=nextReport)
                {
                    Debug.Log($"Blue {neon.Time:F2} s, {notes.Hits} acertos, pausa {(neonPaused ? neonReason : "não")}.");
                    nextReport=Time.realtimeSinceStartupAsDouble+20;
                }
                yield return null;
            }
        }

        IEnumerator CheckNotePlayer(string folder,Mouse mouse)
        {
            if(notes==null) throw new InvalidOperationException("Piloto de notas ausente");
            var frameTimes=new List<float>(12000);
            var skin=GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.sharedMaterial.shader.name=="Trilha/Acabamento noturno");
            if(skin.bones.Length!=18 || !skin.sharedMaterial.shader.isSupported || RenderSettings.skybox.shader.name!="Trilha/Horizonte da orla")
                throw new InvalidOperationException("Ciclista ou horizonte da orla ausente");
            StartCoroutine(ResumeUnattendedNotes(frameTimes));
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"orla-largada.png"));
            var kb=InputSystem.AddDevice<Keyboard>();
            var recording=Resources.Load<AudioClip>(PedalChart.Recording);
            int firstLapCount=notes.Times.Length, freeIndex=0;
            for(int i=0;i<firstLapCount;i++)
            {
                if(freeIndex<notes.FreeSectionCount && notes.Times[i]>notes.FreeEnd(freeIndex))
                {
                    while(neon.Time<notes.FreeStart(freeIndex)+.5) yield return null;
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                    yield return null;
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                    yield return null;
                    if(notes.FreeTurns!=++freeIndex) throw new InvalidOperationException("Pedalada livre sem ponto");
                }
                while(neon.Time<notes.Times[i] && !saved) yield return null;
                if(saved) throw new InvalidOperationException("Faixa encerrada antes da última nota");
                if(i==2)
                {
                    // Hold through a target. A held button must produce exactly one contact.
                    int hits=notes.Hits, score=notes.Score;
                    while(neon.Time<notes.Times[i]+.19) yield return null;
                    if(notes.Hits!=hits || notes.Score!=score) throw new InvalidOperationException("Nota sem pulso");
                    InputSystem.QueueStateEvent(kb,new KeyboardState());
                    yield return null;
                    continue;
                }
                if(i==3)
                {
                    HoldNeon("Teste de pausa");
                    double frozen=neon.Time;
                    yield return new WaitForSecondsRealtime(.45f);
                    if(neon.Time!=frozen) throw new InvalidOperationException("Pausa com notas em movimento");
                    ResumeNeon();
                    while(neonMusic.TimeOfInput(Time.realtimeSinceStartupAsDouble)<frozen+.01) yield return null;
                }
                int before=notes.Hits;
                double lateness=neon.Time-notes.Times[i];
                bool click=i%2==0;
                if(click) InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                else InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Space));
                yield return null;
                if(click) InputSystem.QueueStateEvent(mouse,new MouseState());
                else if(i!=1) InputSystem.QueueStateEvent(kb,new KeyboardState());
                yield return null;
                if(notes.Hits!=before+1)
                    Debug.LogWarning($"Nota {i+1} sem acerto. Atraso {lateness*1000:F1} ms, pausas {neonPauses}, foco {Application.isFocused}.");
                if(i==5 || i==70)
                {
                    double expected=notes.ClipLead+neon.Time-notes.RecordingStart;
                    if(!GetComponents<AudioSource>().Any(v=>v.isPlaying && v.clip==recording &&
                        Math.Abs(v.time-expected)<.13 && v.pitch==1))
                        throw new InvalidOperationException("Áudio e mapa de notas fora de sincronia");
                    if(i==70) ScreenCapture.CaptureScreenshot(Path.Combine(folder,"blue-notas.png"));
                }
            }
            double end=notes.End;
            while(neon.Time<end+.4 && !saved) yield return null;
            if(saved || notes.Multiplier!=2 || notes.FreeTurns!=2 || notes.Hits!=firstLapCount-1)
                throw new InvalidOperationException($"Virada de volta: {notes.Hits}/{firstLapCount}, {notes.Multiplier}×");
            HoldNeon("Pausa no descanso");
            double pause=neon.Time;
            yield return new WaitForSecondsRealtime(.3f);
            if(neon.Time!=pause) throw new InvalidOperationException("Descanso correu na pausa");
            ResumeNeon();
            while(neon.Time<notes.Times[0]) yield return null;
            InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Space));
            yield return null;
            InputSystem.QueueStateEvent(kb,new KeyboardState());
            yield return new WaitForSecondsRealtime(.15f);
            double secondPosition=notes.ClipLead+(neon.Time-notes.RecordingStart)*notes.Rate;
            bool synced=GetComponents<AudioSource>().Any(v=>v.clip==recording && v.isPlaying &&
                Math.Abs(v.pitch-1.04)<.001 && Math.Abs(v.time-secondPosition)<.13);
            if(!synced || notes.Hits!=firstLapCount) throw new InvalidOperationException("Segunda volta fora de sincronia");
            int beforeBreak=notes.Score;
            while(neon.Time<notes.Times[8] && !saved) yield return null;
            if(saved || notes.Score!=beforeBreak || notes.Multiplier!=2)
                throw new InvalidOperationException("Deixar notas passar alterou o placar ou encerrou o jogo");
            InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return null;
            if(notes.Hits!=firstLapCount+1 || notes.Score-beforeBreak!=notes.LastGain || notes.LastGain<120)
                throw new InvalidOperationException("Retomada sem multiplicador");
            HoldNeon("Pausa manual");
            EndNeon("Encerrado pelo ciclista.");
            if(!saved || latest.stars!=1 || latest.freeTurns!=2 || latest.completedLaps!=1 ||
                latest.rules!=PedalNotes.Rules || latest.points!=notes.Score ||
                new Records(records.Folder).Best(latest.Category,P.id)!=notes.Score)
                throw new InvalidOperationException("Resultado da tentativa por notas");
            Go(Page.Home);
            if(skin.sharedMaterial.shader.name!="Trilha/Serra" || RenderSettings.skybox.shader.name=="Trilha/Horizonte da orla" || !trailScenery.activeSelf)
                throw new InvalidOperationException("O visual da orla permaneceu na trilha");
            frameTimes.Sort();
            File.WriteAllText(Path.Combine(folder,"blue-notas.txt"),
                $"{notes.Hits} notas, {notes.Score} pontos. Multiplicador, trechos livres, descanso, pausa, áudio acelerado, retomada sem penalidade, ranking e retorno à trilha passaram. " +
                $"{Screen.width}×{Screen.height}, {frameTimes.Count} quadros ativos, mediana {frameTimes[frameTimes.Count/2]:F1} ms, P95 {frameTimes[(int)(frameTimes.Count*.95f)]:F1} ms.");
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
            ApplyCharacter();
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
            bool treeShot=false,beeShot=false,standingTree=false;
            Vector3 standingRoot=Vector3.zero;
            int standingIndex=-1;
            var tree=trailScenery.transform.Find("Árvore da fuga");
            int captured = 0;
            int phase = 0, cycle = 0;
            float start = Time.realtimeSinceStartup, high = 0, heldDistance = 0;
            bool lowShot = false, recoveredCadence = false;
            bool watchShot=false, leapShot=false, curveShot=false, rampShot=false, standingSeen=false, closed=false, opened=false;
            string[] args=Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-controleMenu") >= 0)
            {
                yield return CheckMenu(pad);
                yield break;
            }
            if (Array.IndexOf(args,"-breu") >= 0)
            {
                yield return CheckBreu(pad, mouse, Path.GetDirectoryName(report), Array.IndexOf(args,"-bike-port") >= 0);
                yield break;
            }
            if (Array.IndexOf(args, "-costaDoFarol") >= 0)
            {
                yield return CheckCoast(pad, mouse, Path.GetDirectoryName(report), Array.IndexOf(args, "-bike-port") >= 0);
                yield break;
            }
            if (Array.IndexOf(args, "-rotaBruta") >= 0)
            {
                yield return CheckAdventure(pad, mouse, Path.GetDirectoryName(report), Array.IndexOf(args, "-bike-port") >= 0);
                yield break;
            }
            if(Array.IndexOf(args,"-perfisLocais")>=0)
            {
                yield return CheckProfiles(pad,Path.GetDirectoryName(report));
                yield break;
            }
            int audioProbe=Array.IndexOf(args,"-sincroniaBlue");
            if(audioProbe>=0 && audioProbe+1<args.Length)
            {
                yield return CheckBlueAudio(args[audioProbe+1]);
                yield break;
            }
            bool average=Array.IndexOf(args,"-ritmoMedio")>=0;
            if(average || Array.IndexOf(args,"-notasNeon")>=0)
            {
                var musicMode=average ? NeonPlay.Average : NeonPlay.Notes;
                yield return CheckNeonPlayer(Path.GetDirectoryName(report),mouse,pad,musicMode);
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

                    Section? animal=s.Kind==Challenge.Hive ? s : ride.Course.TrailAnimalNear(ride.Distance);
                    float animalGap=animal.HasValue ? animal.Value.AnimalStation-ride.Distance : float.PositiveInfinity;
                    bool nearAnimal=animalGap<12 && animalGap>-.99f;
                    int lane=ride.Lane;
                    if ((s.Kind==Challenge.Holes || s.Kind==Challenge.Hill) && gap<30)
                        lane=Enumerable.Range(0,3).First(l=>(s.HoleMask(ride.Distance)&(1<<l))==0)-1;
                    if(nearAnimal)
                    {
                        var encounter=animal.Value;
                        lane=encounter.Kind==Challenge.Hive && !beeShot ? encounter.AnimalLane : encounter.AnimalLane<=0 ? 1 : -1;
                        if(animalGap>2 && animalGap<6 && wildlifeSeen.Add(encounter.Kind))
                            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-"+encounter.Kind+".png"));
                    }
                    if(ride.Lane!=lane && cycle%3==0)
                        state=state.WithButton(lane<ride.Lane ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
                    if(!beeShot && ride.Swarmed && ride.ActiveTime-ride.HiveTime>1.2f)
                    {
                        beeShot=true;
                        ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report),"trilha-enxame.png"));
                    }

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
                    if ((s.Kind==Challenge.Footbridge && gap<7) || (nearAnimal && animal.Value.Kind==Challenge.Bird))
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

            if (captured != checkpoints.Length || !froze || !resumed || !snap || phase != 2 || ride.Distance < 1280 || ride.Cleared < 22 || ride.Escapes < 1 || !hillShot || !rockShot || !catShot || !watchShot || !leapShot || !curveShot || !sprintInput || !lowShot || !recoveredCadence || !rampShot || !standingSeen || !closed || !opened || wildlifeSeen.Count<2 || !standingTree || !treeShot || !beeShot || ride.SwarmEscapes<1)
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
                var kind=kinds[(int)cause-1];
                bool unmarked=kind==Challenge.Deer || kind==Challenge.Snake || kind==Challenge.Bird;
                var section=unmarked ? Enumerable.Range(0,128).Select(ride.Course.TrailAnimal).First(q=>q.HasValue && q.Value.Kind==kind).Value
                    : Enumerable.Range(0,128).Select(ride.Course.At).First(q=>q.Kind==kind);
                int blocked=Enumerable.Range(0,3).FirstOrDefault(n=>(section.Mask&(1<<n))!=0);
                ride.Distance=section.Gate-.012f;
                ride.Side=(ride.Lane=blocked-1)*Course.Lane;
                ride.Speed=cause==FallCause.Ramp ? 3 : 9;
                if(cause==FallCause.Pit)
                {
                    var hole=section.Hole(blocked);
                    ride.Distance=hole.Start+hole.Length*.5f;
                }
                if(unmarked || kind==Challenge.Hive)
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

