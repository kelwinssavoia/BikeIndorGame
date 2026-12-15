using System;
using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        void MusicLoopScreen()
        {
            double now=LoopTime;
            bool resting=now<musicLoop.LapStart && musicLoop.Lap>1;
            Color panel=new Color32(12,23,30,238), paper=new Color32(246,242,225,255);
            Color muted=new Color32(190,201,201,255), coral=new Color32(255,151,113,255);
            Color gold=new Color32(255,207,75,255);
            Box(28,24,344,81,panel);
            Txt(44,28,311,39,blue.title,33,paper,false,true);
            string mode=notes==null ? "Ritmo médio" : "Por notas";
            Txt(45,69,312,25,$"{mode}   /   Volta {musicLoop.Lap}   /   {60/musicLoop.BeatSeconds:0} BPM",16,muted);
            float progress=Mathf.Clamp01((float)((now-musicLoop.FirstBeat)/(musicLoop.End-musicLoop.FirstBeat)));
            Box(28,103,344,2,new Color32(73,84,87,255));
            Box(28,103,344*progress,2,Ice);

            Box(W-278,24,250,81,panel);
            Txt(W-260,30,155,23,"PONTOS",14,muted,true);
            Txt(W-260,51,155,46,$"{musicLoop.Score:N0}",39,paper,false,true);
            Box(W-106,40,1,49,new Color32(73,84,87,255));
            Txt(W-106,34,78,60,$"{musicLoop.Multiplier}×",38,gold,false,true,TextAnchor.MiddleCenter);

            string cue=resting ? $"Descanso   ·   {Math.Ceiling(musicLoop.LapStart-now):0} s" :
                now<musicLoop.FirstBeat ? $"Prepare-se   {Math.Clamp(Math.Ceiling(-musicLoop.BeatAt(now)),1,4):0}" : null;
            if(musicLoop is AverageRhythm average)
            {
                AverageScreen(average,cue,panel,paper,muted,coral);
                return;
            }

            int free=notes.FreeAt(now);
            float width=Math.Min(750,W*.60f), x=W-width-28, y=H-122, strike=x+96;
            float pixels=(width-132)/2.6f;
            Box(x,y,width,95,panel);
            cue??=free>=0 ? $"Pedalada livre   ·   {notes.FreeEnd(free)-now:0.0} s" : notes.SectionAt(now);
            Txt(x+18,y+4,width-160,30,cue,19,free>=0 ? gold : paper,true);
            double sinceGain=now-notes.GainAt;
            if(sinceGain<.45)
                Txt(x+width-138,y+2,120,34,$"+{notes.LastGain}",25,free>=0 ? gold : Ice,false,true,TextAnchor.MiddleRight);

            Box(x+18,y+62,width-36,2,new Color32(116,136,139,255));
            // Keep the beat visible between targets, including the four count-in clicks.
            double beat=notes.BeatAt(now);
            for(int i=Math.Max(-4,(int)Math.Floor(beat)); i*notes.BeatSeconds<notes.End-notes.FirstBeat; i++)
            {
                float center=strike+(float)((i-beat)*notes.BeatSeconds)*pixels;
                if(center>x+width-18) break;
                if(center<x+18) continue;
                float h=i%4==0 ? 16 : 8;
                Box(center-1,y+63-h/2,2,h,new Color32(116,136,139,255));
            }
            for(int i=0;i<notes.FreeSectionCount;i++)
            {
                float left=Math.Max(x+18,strike+(float)(notes.FreeStart(i)-now)*pixels);
                float right=Math.Min(x+width-18,strike+(float)(notes.FreeEnd(i)-now)*pixels);
                if(right<=left) continue;
                Box(left,y+54,right-left,22,new Color32(107,78,39,255));
                Box(left,y+62,right-left,5,gold);
            }
            float flash=Mathf.Clamp01(1-(float)sinceGain/.24f);
            Box(strike-12,y+42,24,42,Color.Lerp(new Color32(31,65,68,255),new Color32(63,110,106,255),flash));
            Box(strike-2,y+38,4,50,Ice);
            for(int i=notes.Next;i<notes.Times.Length;i++)
            {
                float center=strike+(float)(notes.Times[i]-now)*pixels;
                if(center>x+width-18) break;
                if(center<x+16) continue;
                bool pair=notes.IsLinked(i);
                bool linked=pair || notes.IsLinked(i-1);
                if(pair) Box(center,y+61,Mathf.Min(x+width-18-center,(float)(notes.Times[i+1]-notes.Times[i])*pixels),4,Ice);
                GUI.DrawTexture(new Rect(center-10,y+53,20,20),Texture2D.whiteTexture,ScaleMode.StretchToFill,
                    true,0,linked ? Ice : coral,0,10);
                if(linked) Box(center-3,y+60,6,6,panel);
            }
            if(now<notes.FirstBeat)
                Txt(x,y+96,width,24,P.usb ? "Uma volta por nota" : "Espaço ou clique esquerdo   ·   Uma volta por nota",
                    16,paper,true,false,TextAnchor.MiddleCenter);
        }

        void AverageScreen(AverageRhythm ride,string cue,Color panel,Color paper,Color muted,Color coral)
        {
            float width=690,x=W-width-28,y=H-161;
            Box(x,y,width,134,panel);
            Box(x+183,y+16,1,102,new Color32(73,84,87,255));
            Txt(x+19,y+10,157,25,$"MÉDIA {AverageRhythm.WindowSeconds} s  /  RPM",15,muted,true);
            Txt(x+18,y+33,160,54,ride.HasSamples ? $"{ride.Average:0.0}" : "—",48,paper,false,true);
            Txt(x+19,y+92,159,25,$"Agora   {neonRpm:0} RPM",17,muted);

            float left=x+209,span=width-234;
            float Position(double rpm) => left+span*Mathf.Clamp01((float)(rpm-20)/90);
            Color state=ride.InRange || !ride.HasSamples ? Ice : coral;
            Txt(left,y+10,260,32,$"Meta   {ride.Minimum} – {ride.Maximum} RPM",22,paper,true);
            string instruction=cue ?? (ride.InRange ? "Na faixa" : ride.Average<ride.Minimum ? "Acelere" : "Desacelere");
            Txt(left+247,y+10,span-247,32,instruction,20,state,true,false,TextAnchor.MiddleRight);
            Box(left,y+62,span,6,new Color32(76,97,104,255));
            for(int rpm=20;rpm<=110;rpm+=10) Box(Position(rpm)-1,y+60,2,10,muted);
            float low=Position(ride.Minimum),high=Position(ride.Maximum);
            Box(low,y+55,high-low,20,new Color32(33,117,113,255));
            Box(low,y+62,high-low,6,Ice);
            float needle=Position(ride.HasSamples ? ride.Average : neonRpm);
            Box(needle-4,y+47,8,36,panel);
            Box(needle-2,y+49,4,32,paper);
            if(cue!=null)
            {
                Txt(left,y+91,span,27,P.usb ? "Ajuste a pedalada à faixa turquesa." : "Ajuste o ritmo com o scroll ou Page Up / Down.",17,muted);
                return;
            }
            int next=ride.TargetAt(Math.Min(ride.End,neon.Time+AverageRhythm.WindowSeconds));
            if(neon.Time+AverageRhythm.WindowSeconds<ride.End)
                Txt(left,y+91,280,27,$"Em {AverageRhythm.WindowSeconds} s   {next-AverageRhythm.Margin} – {next+AverageRhythm.Margin} RPM",17,muted);
            Txt(left+280,y+91,span-280,27,$"{ride.PointsPerSecond:+0;-0;0} pts/s",19,state,true,false,TextAnchor.MiddleRight);
        }
    }
}
