using System;
using UnityEngine;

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

        void BeginNeon()
        {
            city ??= new NeonCity(transform);
            neonMusic ??= new NeonMusic(gameObject);
            neonMusic.Select(activeSet);
            Go(Page.Neon);
            trailScenery.SetActive(false);
            city.Show(true);
            cyclist.Restore();
            visorSurface.enabled=false;
            if(rearCamera) rearCamera.enabled=false;
            sounds.Air(false,0,0,0);
            NeonCity.LightNight();
            sim=new SimPedal();
            neon=new NeonRun(activeSet?.Tempo);
            neonRpm=0;
            neonPauses=0;
            saved=neonPaused=false;
            latest=null;
            previousBest=records.Best(Result.NeonGroup(NeonRun.Version,P.usb,activeSet?.Key),P.id);
            if(P.usb && !usb.Connected)
                HoldNeon("Aguardando conexão com o sensor USB.");
            else
                ResumeNeon();
            city.Draw(neon,cam);
        }

        void HoldNeon(string reason)
        {
            if(saved || neonPaused) return;
            neonPaused=true;
            neonReason=reason;
            neonPauses++;
            neonMusic.Stop();
            selected=0;
        }

        void ResumeNeon()
        {
            if(P.usb && !usb.Connected) return;
            neonPaused=false;
            neon.SyncSensor(usb.Stream);
            sensorGeneration=usb.Stream.Generation;
            selected=0;
            neonMusic.StartAt(neon.Time,P.muted);
        }

        void EndNeon(string reason)
        {
            if(saved) return;
            saved=true;
            neonMusic.Stop();
            latest=new Result
            {
                neon=true, rules=NeonRun.Version, profile=P.id, ended=DateTime.UtcNow.ToString("o"),
                musicKey=activeSet?.Key, musicTitle=activeSet?.Title ?? "Boulevard",
                reason=reason, usb=P.usb, points=neon.Score, bestCombo=neon.BestCombo, cleared=neon.Goals,
                meters=(float)neon.Distance, seconds=(float)neon.Time, pauses=neonPauses, pulses=P.pulses,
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
                ReadSimPedal();
                neonRpm=Rhythm;
                double now=neonMusic.Position;
                if(now-neon.Time>1)
                    HoldNeon("A reprodução foi interrompida.");
                else
                {
                    neonMusic.Update();
                    if(P.usb) neon.ReadTurns(usb.Stream,P.pulses,now);
                    float dt=(float)Math.Max(0,now-neon.Time);
                    neon.Advance(now,neonRpm,!P.usb);
                    cyclist.DrawBoulevard(neonRpm,(float)neon.Speed,dt);
                    if(neon.Finished) EndNeon("Oito alvos seguidos fora do tempo.");
                }
            }
            city.Draw(neon,cam);
        }

        void NeonScreen()
        {
            if(saved || neonPaused)
            {
                float x=(W-560)/2,y=(H-374)/2;
                Box(x,y,560,374,NightInk);
                Box(x,y,560,3,Ice);
                Txt(x+28,y+18,505,28,"CIRCUITO NEON",18,Ice,true);
                Txt(x+28,y+48,505,60,saved ? $"{neon.Score:N0} PONTOS" : "EM PAUSA",50,Color.white,false,true);
                Txt(x+28,y+114,505,32,saved ? latest.reason : neonReason,21,Lilac);
                if(saved)
                {
                    Txt(x+28,y+152,505,30,$"{neon.Goals} objetivos   ·   Melhor sequência {neon.BestCombo}",19,Ice);
                    Txt(x+28,y+188,505,30,neon.Score>previousBest ? "Novo recorde pessoal" : $"Recorde pessoal   {previousBest:N0} pts",20,Pink,true);
                    if(Btn(x+28,y+244,504,46,"Pedalar de novo",true)) BeginNeon();
                    if(Btn(x+28,y+300,504,46,"Voltar ao menu")) Go(Page.Home);
                }
                else
                {
                    Txt(x+28,y+158,505,29,$"{neon.Score:N0} pts   ·   {Duration((float)neon.Time)}",20,Ice);
                    if((!P.usb || usb.Connected) && Btn(x+28,y+238,504,46,"Continuar",true)) ResumeNeon();
                    if(Btn(x+28,y+298,504,46,"Encerrar e salvar")) EndNeon("Encerrado pelo ciclista.");
                }
                return;
            }

            int bpm=neon.CurrentBpm;
            int wholeBeat=Math.Max(0,(int)Math.Floor(neon.Beat+1e-8));
            string songName=activeSet==null ? "Boulevard" : activeSet.At(wholeBeat,out _).Song.Title;
            float x0=32;
            Box(x0,26,320,77,NightInk);
            Box(x0,26,4,77,Pink);
            Txt(x0+17,30,220,37,"CIRCUITO NEON",32,Color.white,false,true);
            Txt(x0+17,66,289,26,$"{bpm} BPM   /   {songName}",16,Ice,true);

            Box(W-265,26,233,77,NightInk);
            Txt(W-246,31,193,26,"PONTOS",15,Lilac,true);
            Txt(W-246,52,194,46,$"{neon.Score:N0}",40,Color.white,true,true,TextAnchor.MiddleRight);
            float railW=574, railX=(W-railW)*.5f, railY=H-108;
            Box(railX,railY,railW,84,NightInk);
            float strike=railX+102;
            Txt(railX+16,railY+6,railW-32,23,neon.Beat<0 ? "PREPARE-SE   /   Uma volta a cada duas batidas" :
                $"OBJETIVO   /   Acerte {neon.RequiredHits} de 8 voltas",16,Lilac,true);
            Txt(railX+railW-116,railY+5,99,26,$"{neon.GoalHits} / 8",19,neon.GoalHits>=neon.RequiredHits ? Ice : Lilac,true,false,TextAnchor.MiddleRight);
            Box(railX+14,railY+53,railW-28,2,new Color32(87,79,112,255));
            Box(strike-12,railY+36,24,37,new Color32(61,103,109,255));
            Box(strike-1,railY+33,3,44,Ice);
            double beat=neon.Beat;
            int first=Math.Max(0,(int)Math.Floor((beat-2)/2));
            for(int n=first;n<first+9;n++)
            {
                float center=strike+(float)(n*2-beat)*60;
                if(center<railX+20 || center>railX+railW-20) continue;
                Box(center-7,railY+45,14,18,n<neon.Judged ? Lilac : Pink);
            }

            Box(32,H-123,213,99,NightInk);
            Txt(47,H-117,186,23,$"META   {bpm/2} RPM",15,Lilac,true);
            Txt(47,H-97,183,46,$"{neonRpm:0} RPM",36,Ice,false,true);
            Txt(47,H-53,185,23,$"{neon.Speed*3.6:0.0} km/h",17,Color.white);
            Box(W-245,H-123,213,99,NightInk);
            Txt(W-230,H-117,183,23,neon.Level==NeonRun.LastLevel ? "NÍVEL 6   /   TETO" : $"NÍVEL {neon.Level+1}   /   6",16,Lilac,true);
            Txt(W-230,H-93,183,37,$"{neon.Combo} em série",28,Color.white,true,true);
            Txt(W-230,H-54,184,24,neon.Misses>0 ? $"Falhas   {neon.Misses} / 8" : $"{neon.Goals} objetivos",17,neon.Misses>0 ? Pink : Ice);

            string feedback=beat<0 ? $"Prepare-se   {Math.Ceiling(-beat):0}" : neon.Time-neon.VerdictAt<.68 ? neon.Verdict : "";
            if(neon.Misses>0 && feedback==neon.Verdict)
                feedback=neonRpm < bpm/2-4 ? $"Acelere até {bpm/2} RPM" : neonRpm > bpm/2+4 ? $"Reduza para {bpm/2} RPM" :
                    neon.LastTurnOffset>0 ? "Antecipe a volta" : "Atrase a volta";
            if(feedback.Length>0)
                Txt(railX,railY-43,railW,39,feedback,29,Color.white,true,true,TextAnchor.MiddleCenter);
            int nextBeat=(wholeBeat/NeonRun.BeatsPerLevel+1)*NeonRun.BeatsPerLevel;
            int nextBpm=neon.Tempo.BpmAt(nextBeat);
            if(nextBpm!=bpm && nextBeat-beat<=4)
                Txt(railX,108,railW,32,$"Prepare {nextBpm/2} RPM em {Math.Ceiling(nextBeat-beat)} batidas",21,Ice,true,false,TextAnchor.MiddleCenter);
            else if(beat<8)
                Txt(railX,108,railW,32,P.usb ? "Complete uma volta quando o bloco chegar à marca." : "Ajuste o RPM com o scroll ou Page Up / Down.",20,Color.white,true,false,TextAnchor.MiddleCenter);
        }
    }
}
