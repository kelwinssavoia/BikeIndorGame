using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        NeonCity city;
        NeonMusic neonMusic;
        NeonRun neon;
        bool neonPaused;
        string neonReason;
        int neonPauses;
        float neonRpm;
        static readonly Color NightInk=new Color32(21,17,40,238), Ice=new Color32(105,244,229,255),
            Pink=new Color32(255,125,172,255), Lilac=new Color32(199,189,220,255);

        enum NeonPlay { Notes, Average }
        NeonPlay neonPlay;
        MusicLoop musicLoop;
        PedalNotes notes => musicLoop as PedalNotes;
        InputAction notePress;
        double inputSince;
        int NeonRules => neonPlay==NeonPlay.Notes ? PedalNotes.Rules : AverageRhythm.Rules;
        int NeonScore => musicLoop.Score;
        double LoopTime => notes?.MarkerTime(neon.Time) ?? neon.Time;
        double SceneBeat => musicLoop.BeatAt(LoopTime);

        void BeginNeon(NeonPlay mode)
        {
            neonPlay=mode;
            city ??= new NeonCity(transform,true);
            neonMusic ??= new NeonMusic(gameObject);
            Go(Page.Neon);
            trailScenery.SetActive(false);
            city.Show(true,cam);
            cyclist.Restore();
            cyclist.ShowNightKit(true);
            cyclist.DrawBoulevard(0,0,0);
            visorSurface.enabled=false;
            if(rearCamera) rearCamera.enabled=false;
            sounds.Air(false,0,0,0);
            city.LightNight();
            sim=new SimPedal();
            neon=new NeonRun();
            musicLoop=mode==NeonPlay.Notes ? new PedalNotes(blue,P.noteDelayMs) : new AverageRhythm(blue);
            neonRpm=0;
            neonPauses=0;
            saved=neonPaused=false;
            latest=null;
            previousBest=records.Best(Result.NeonGroup(NeonRules,P.usb,PedalChart.MusicKey),P.id);
            if(P.usb && !usb.Connected)
                HoldNeon("Aguardando conexão com o sensor USB.");
            else
                ResumeNeon();
            city.Draw(neon,cam,SceneBeat);
        }

        void HoldNeon(string reason)
        {
            if(saved || neonPaused) return;
            neonPaused=true;
            neonReason=reason;
            neonPauses++;
            StopNoteInput();
            neonMusic.Stop();
            selected=0;
        }

        void ResumeNeon()
        {
            if(P.usb && !usb.Connected) return;
            neonPaused=false;
            sensorGeneration=usb.Stream.Generation;
            selected=0;
            neonMusic.StartLoop(neon.Time,musicLoop,P.muted);
            if(notes==null) return;
            notes.Resume();
            inputSince=neon.Time;
            if(P.usb) usb.Stream.PedalPulse+=ReceiveNotePulse;
            else
            {
                notePress=new InputAction(type:InputActionType.Button);
                notePress.AddBinding("<Keyboard>/space");
                notePress.AddBinding("<Mouse>/leftButton");
                notePress.performed+=PressNote;
                notePress.Enable();
            }
        }

        void PressNote(InputAction.CallbackContext press) => ReceiveNotePulse(press.time);

        void ReceiveNotePulse(double realTime)
        {
            double at=neonMusic.TimeOfInput(realTime);
            if(!saved && !neonPaused && at>=inputSince) notes.Pulse(notes.MarkerTime(at));
        }

        void StopNoteInput()
        {
            usb.Stream.PedalPulse-=ReceiveNotePulse;
            notePress?.Dispose();
            notePress=null;
        }

        void EndNeon(string reason)
        {
            if(saved) return;
            saved=true;
            StopNoteInput();
            neonMusic.Stop();
            latest=new Result
            {
                neon=true, rules=NeonRules, profile=P.id, ended=DateTime.UtcNow.ToString("o"),
                musicKey=PedalChart.MusicKey, musicTitle=blue.title+(notes!=null ? " · Notas" : " · Ritmo médio"),
                reason=reason, usb=P.usb, points=NeonScore, cleared=notes?.Hits ?? 0,
                meters=(float)neon.Distance, seconds=(float)neon.Time, pauses=neonPauses, pulses=notes==null ? P.pulses : 1,
                stars=musicLoop.Stars, completedLaps=musicLoop.Lap-1, freeTurns=notes?.FreeTurns ?? 0,
                scrollStep=P.sensitivity
            };
            records.Data.results.Add(latest);
            records.Save();
            selected=0;
        }

        void UpdateNeon()
        {
            if(saved || neonPaused)
            {
                MenuInput();
                if(page!=Page.Neon) return;
            }
            else if(P.usb && (!usb.Connected || sensorGeneration!=usb.Stream.Generation))
                HoldNeon("Sensor USB desconectado ou reiniciado.");
            else if(Controls.Press(P,Command.Pause))
                HoldNeon("Pausa manual");
            else
            {
                double now=neonMusic.Position;
                if(now-neon.Time>1)
                {
                    // Loading the waterfront can stall the first frames. Keep the count-in
                    // on the last displayed beat so the rider never starts mid-song.
                    if(musicLoop.Lap==1 && neon.Time<musicLoop.FirstBeat)
                        neonMusic.StartLoop(neon.Time,musicLoop,P.muted);
                    else
                        HoldNeon("A reprodução foi interrompida.");
                }
                else
                {
                    float dt=(float)Math.Max(0,now-neon.Time);
                    if(musicLoop is AverageRhythm average)
                    {
                        ReadSimPedal();
                        neonRpm=Rhythm;
                        average.Advance(now,neonRpm);
                    }
                    else
                    {
                        double marker=notes.MarkerTime(now);
                        neonRpm=notes.Cadence(marker);
                        notes.Expire(marker-(P.usb ? .13 : 0));
                    }
                    neon.Move(now,neonRpm);
                    if(musicLoop.CompleteLap(now)) neonMusic.ScheduleLap(now,musicLoop);
                    cyclist.DrawBoulevard(neonRpm,(float)neon.Speed,dt);
                }
            }
            city.Draw(neon,cam,SceneBeat);
        }

        void NeonScreen()
        {
            if(saved || neonPaused)
            {
                float x=(W-560)/2,y=(H-374)/2;
                Box(x,y,560,374,NightInk);
                Box(x,y,560,3,Ice);
                Txt(x+28,y+18,505,28,"CIRCUITO NEON",18,Ice,true);
                Txt(x+28,y+48,505,60,saved ? $"{NeonScore:N0} PONTOS" : "EM PAUSA",50,Color.white,false,true);
                Txt(x+28,y+114,505,32,saved ? latest.reason : neonReason,21,Lilac);
                if(saved)
                {
                    Txt(x+28,y+152,505,30,$"Multiplicador {musicLoop.Multiplier}×   ·   {Duration((float)neon.Time)}",19,Ice);
                    Txt(x+28,y+188,505,30,NeonScore>previousBest ? "Novo recorde pessoal" : $"Recorde pessoal   {previousBest:N0} pts",20,Pink,true);
                    if(Btn(x+28,y+244,504,46,"Pedalar de novo",true)) BeginNeon(neonPlay);
                    if(Btn(x+28,y+300,504,46,"Voltar ao menu")) Go(Page.Home);
                }
                else
                {
                    Txt(x+28,y+158,505,29,$"{NeonScore:N0} pts   ·   {musicLoop.Multiplier}×   ·   {Duration((float)neon.Time)}",20,Ice);
                    if((!P.usb || usb.Connected) && Btn(x+28,y+238,504,46,"Continuar",true)) ResumeNeon();
                    if(Btn(x+28,y+298,504,46,"Encerrar e salvar")) EndNeon("Encerrado pelo ciclista.");
                }
                return;
            }

            MusicLoopScreen();
        }
    }
}
