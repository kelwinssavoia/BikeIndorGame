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
            neon=new NeonRun(activeSet.Tempo);
            neonRpm=0;
            neonPauses=0;
            saved=neonPaused=false;
            latest=null;
            previousBest=records.Best(Result.NeonGroup(NeonRun.Version,P.usb,activeSet.Key),P.id);
            if(P.usb && !usb.Connected)
                HoldNeon("Aguardando conexão com o sensor USB.");
            else
                ResumeNeon();
            city.Draw(neon,cam,neonMusic.Beat);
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
            sensorGeneration=usb.Stream.Generation;
            selected=0;
            neonMusic.StartAt(neon.Time,neon.Time<NeonRun.CountIn ? -4+neon.Time*110/60 : neonMusic.Beat,P.muted);
        }

        void EndNeon(string reason)
        {
            if(saved) return;
            saved=true;
            neonMusic.Stop();
            latest=new Result
            {
                neon=true, rules=NeonRun.Version, profile=P.id, ended=DateTime.UtcNow.ToString("o"),
                musicKey=activeSet.Key, musicTitle=activeSet.Title,
                reason=reason, usb=P.usb, points=neon.Score, bestCombo=neon.BestStreak, cleared=neon.Goals,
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
                    float dt=(float)Math.Max(0,now-neon.Time);
                    neon.Advance(now,neonRpm);
                    neonMusic.Update(neon.MusicBpm);
                    cyclist.DrawBoulevard(neonRpm,(float)neon.Speed,dt);
                    if(neon.Finished) EndNeon("Oito segundos fora da faixa de pontuação.");
                }
            }
            city.Draw(neon,cam,neonMusic.Beat);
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
                    Txt(x+28,y+152,505,30,$"{neon.InZone:0.0} s na meta   ·   Melhor sequência {neon.BestStreak} s",19,Ice);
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

            double beat=neonMusic.Beat;
            int wholeBeat=Math.Max(0,(int)Math.Floor(beat));
            string songName=activeSet.At(wholeBeat,out _).Song.Title;
            float x0=32;
            Box(x0,26,370,77,NightInk);
            Box(x0,26,4,77,Pink);
            Txt(x0+17,30,220,37,"CIRCUITO NEON",32,Color.white,false,true);
            Txt(x0+17,66,344,26,$"{neonMusic.AudibleBpm:0} BPM   /   {songName}",16,Ice,true);

            Box(W-265,26,233,77,NightInk);
            Txt(W-246,31,193,26,"PONTOS",15,Lilac,true);
            Txt(W-246,52,194,46,$"{neon.Score:N0}",40,Color.white,true,true,TextAnchor.MiddleRight);
            float railW=574, railX=(W-railW)*.5f, railY=H-108;
            Box(railX,railY,railW,84,NightInk);
            float strike=railX+102;
            Txt(railX+16,railY+6,railW-126,23,beat<0 ? "PREPARE-SE   /   Comece a pedalar" :
                "OBJETIVO   /   Fique a até 2 RPM da meta",16,Lilac,true);
            Txt(railX+railW-119,railY+5,102,26,$"{neon.Streak%NeonRun.GoalSeconds:0.0} / 10 s",17,Ice,true,false,TextAnchor.MiddleRight);
            Box(railX+14,railY+53,railW-28,2,new Color32(87,79,112,255));
            Box(strike-12,railY+36,24,37,new Color32(61,103,109,255));
            Box(strike-1,railY+33,3,44,Ice);
            int first=Math.Max(0,(int)Math.Floor((beat-2)/2));
            for(int n=first;n<first+9;n++)
            {
                float center=strike+(float)(n*2-beat)*60;
                if(center<railX+20 || center>railX+railW-20) continue;
                Box(center-7,railY+45,14,18,n*2<beat ? Lilac : Pink);
            }

            Box(32,H-123,213,99,NightInk);
            Txt(47,H-117,186,23,$"META   {neon.TargetRpm:0.0} RPM",15,Lilac,true);
            Txt(47,H-97,183,46,$"{neonRpm:0} RPM",36,Ice,false,true);
            Txt(47,H-53,185,23,$"{neon.Speed*3.6:0.0} km/h",17,Color.white);
            Box(W-245,H-123,213,99,NightInk);
            Txt(W-230,H-117,183,23,"TEMPO NA META",16,Lilac,true);
            Txt(W-230,H-93,183,37,$"{neon.InZone:0.0} s",28,Color.white,true,true);
            Txt(W-230,H-54,184,24,$"{neon.Goals} objetivos",17,Ice);
            string feedback=beat<0 ? $"Prepare-se   {Math.Ceiling(-beat):0}" :
                neonRpm<neon.TargetRpm-2 ? "Acelere" : neonRpm>neon.TargetRpm+2 ? "Desacelere" : "No ritmo";
            if(neon.OffTarget>0) feedback+=$"   ·   {Math.Ceiling(NeonRun.MissSeconds-neon.OffTarget):0} s para recuperar";
            Txt(railX,railY-43,railW,39,feedback,29,Color.white,true,true,TextAnchor.MiddleCenter);
            if(neon.Time<NeonRun.CountIn+5)
                Txt(railX,108,railW,32,P.usb ? "A música acompanha sua pedalada." : "Ajuste a pedalada com o scroll ou Page Up / Down.",20,Color.white,true,false,TextAnchor.MiddleCenter);
        }
    }
}
