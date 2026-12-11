using System;
using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        Texture2D starIcon;
        static readonly Color Gold=new Color32(255,207,75,255), BlueStar=new Color32(90,180,255,255);
        void NoteStars(float x,float y,float size=29)
        {
            if(!starIcon) starIcon=Resources.Load<Texture2D>("Neon/Star");
            Color old=GUI.color;
            for(int i=0;i<PedalNotes.MaxStars;i++)
            {
                Color color=i<3 ? Gold : BlueStar;
                GUI.color=i<notes.Stars ? color : Color.Lerp(NightInk,color,.25f);
                GUI.DrawTexture(new Rect(x+i*(size+3)+(i>=3 ? 5 : 0),y,size,size),starIcon);
            }
            GUI.color=old;
        }

        void NoteScreen()
        {
            double now=notes.MarkerTime(neon.Time);
            bool resting=now<notes.LapStart && notes.Lap>1;
            int free=notes.FreeAt(now);
            float width=Math.Min(750,W*.60f), x=W-width-28, y=H-122, strike=x+96;
            float pixels=(width-132)/2.6f;
            Color panel=new Color32(12,23,30,238), paper=new Color32(246,242,225,255);
            Color muted=new Color32(190,201,201,255), coral=new Color32(255,151,113,255);
            Box(28,24,344,81,panel);
            Txt(44,28,311,39,activeSet.Title,33,paper,false,true);
            Txt(45,69,312,25,$"Volta {notes.Lap}   /   {60/notes.BeatSeconds:0} BPM   /   "+(resting ? "Descanso" : notes.SectionAt(now)),16,muted);
            float progress=Mathf.Clamp01((float)((now-notes.FirstNoteBeat)/(notes.End-notes.FirstNoteBeat)));
            Box(28,103,344,2,new Color32(73,84,87,255));
            Box(28,103,344*progress,2,Ice);

            Box(W-238,24,210,88,panel);
            Txt(W-224,28,69,33,"PONTOS",14,muted,true);
            Txt(W-167,26,123,38,$"{notes.Score:N0}",33,paper,false,true,TextAnchor.MiddleRight);
            NoteStars(W-224,77,18);
            Txt(W-93,68,49,32,$"{notes.Multiplier}×",23,notes.Stars>0 ? Gold : paper,true,true,TextAnchor.MiddleRight);

            Box(x,y,width,95,panel);
            string label=free>=0 ? $"Pedalada livre   +{PedalNotes.FreePoints*notes.Multiplier}" :
                $"{notes.Combo} em série";
            Txt(x+18,y+5,200,26,label,17,free>=0 ? Gold : paper,true);
            Txt(x+width-177,y+5,159,26,$"Erros   {notes.Errors} / {PedalNotes.ErrorLimit}",16,
                notes.Errors>=PedalNotes.ErrorLimit-1 ? coral : muted,true,false,TextAnchor.MiddleRight);
            Box(x+18,y+62,width-36,2,new Color32(116,136,139,255));
            for(int i=0;i<notes.FreeSectionCount;i++)
            {
                float left=Math.Max(x+18,strike+(float)(notes.FreeStart(i)-now)*pixels);
                float right=Math.Min(x+width-18,strike+(float)(notes.FreeEnd(i)-now)*pixels);
                if(right<=left) continue;
                Box(left,y+54,right-left,22,new Color32(107,78,39,255));
                Box(left,y+62,right-left,5,Gold);
            }
            float flash=Mathf.Clamp01(1-(float)(now-notes.FeedbackAt)/.24f);
            Box(strike-12,y+42,24,42,Color.Lerp(new Color32(31,65,68,255),new Color32(63,110,106,255),flash));
            Box(strike-2,y+38,4,50,Ice);
            for(int i=notes.Next;i<notes.Times.Length;i++)
            {
                float center=strike+(float)(notes.Times[i]-now)*pixels;
                if(center>x+width-18) break;
                if(center<x+16) continue;
                bool pair=notes.IsDouble(i);
                bool linked=pair || notes.IsDouble(i-1);
                if(pair) Box(center,y+61,Mathf.Min(x+width-18-center,(float)(notes.Times[i+1]-notes.Times[i])*pixels),4,Ice);
                GUI.DrawTexture(new Rect(center-10,y+53,20,20),Texture2D.whiteTexture,ScaleMode.StretchToFill,
                    true,0,linked ? Ice : coral,0,10);
                if(linked) Box(center-3,y+60,6,6,panel);
            }
            string feedback=now-notes.FeedbackAt<.6 ? notes.Feedback : "";
            if(resting)
            {
                string earned=notes.Lap>PedalNotes.MaxStars+1 ? "Volta concluída" :
                    notes.Stars<=3 ? "Estrela dourada" : "Estrela azul";
                feedback=$"{earned}   ·   Respire {Math.Ceiling(notes.LapStart-now):0} s";
            }
            else if(now<notes.FirstNoteBeat) feedback=$"Prepare-se   {Math.Clamp(Math.Ceiling(-notes.BeatAt(now)),1,4):0}";
            else if(free>=0 && feedback.Length==0) feedback=$"Pedale livre   ·   {notes.FreeEnd(free)-now:0.0} s";
            Txt(x+190,y+2,width-360,31,feedback,22,paper,true,true,TextAnchor.MiddleCenter);
            Txt(x,y+96,width,24,P.usb ? "Uma volta por nota" : "Espaço ou clique esquerdo   ·   Uma volta por nota",
                16,paper,true,false,TextAnchor.MiddleCenter);
        }
    }
}
