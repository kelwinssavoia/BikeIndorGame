using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        static readonly Color StudioInk=new Color32(15,28,31,255), StudioPanel=new Color32(27,45,49,255),
            StudioRule=new Color32(61,86,87,255), StudioAccent=new Color32(255,170,112,255);
        int dragStart,dragEnd,dragMark=-1,dragRange=-1,dragEdge;
        float dragX;
        bool studioDrag;

        void StudioScreen()
        {
            Box(0,0,W,H,StudioInk);
            float x=(W-1184)/2,y=(H-680)/2;
            Txt(x,y,740,53,"ESTÚDIO DE MARCAÇÃO",43,Cream,false,true);
            if(Btn(x+1000,y+3,184,41,"Voltar ao jogo")){LeaveStudio();return;}
            Box(x,y+59,1184,1,StudioRule);
            Txt(x,y+75,718,47,studioSong.Title,33,Cream,true);
            if(loadingMusic){Txt(x,y+145,1100,60,musicMessage,22,Mint);return;}
            if(Btn(x+820,y+78,171,40,"‹  Faixa anterior")){SwitchStudio(-1);return;}
            if(Btn(x+1000,y+78,184,40,"Próxima faixa  ›")){SwitchStudio(1);return;}
            if(studioMap==null){Txt(x,y+175,1120,60,studioMessage,21,Orange);return;}
            Txt(x,y+125,680,26,$"{studioSong.Timing.bpm:0.#} BPM     /     {studioMap.Marks.Length} batidas     /     {studioMap.Chart.freeSections.Length} trechos livres",17,Sub);
            Txt(x+724,y+122,460,30,Stamp(cursor)+"   /   "+Stamp(studioMap.End),22,Mint,true,false,TextAnchor.MiddleRight);
            StudioRail(new Rect(x,y+159,1184,43),true);
            StudioRail(new Rect(x,y+221,1184,123),false);

            if(Btn(x,y+360,185,44,listening ? "Pausar   ␣" : "Reproduzir   ␣",true)) ToggleStudio();
            if(Btn(x+194,y+360,106,44,"−10 ms")) SeekStudio(cursor-10);
            if(Btn(x+309,y+360,109,44,"+10 ms")) SeekStudio(cursor+10);
            if(Btn(x+427,y+360,137,44,$"Ritmo {studioRate:0.##}×")){bool resume=listening;PauseStudio();studioRate=studioRate==1 ? .5f : studioRate==.5f ? .75f : 1;if(resume)ToggleStudio();}
            if(Btn(x+573,y+360,172,44,hearMarks ? "Cliques ligados" : "Cliques mudos")){hearMarks=!hearMarks;ResetTicks();}
            if(Btn(x+754,y+360,168,44,"Zoom   "+zoomMs/1000+" s")) zoomMs=zoomMs==8000 ? 4000 : zoomMs==4000 ? 16000 : 8000;
            if(Btn(x+931,y+360,253,44,layer==0 ? "Camada   Base" : $"Camada   ★ {layer}")){layer=(layer+1)%7;ResetTicks();}

            // The input callback timestamps a press on this button before the GUI receives its release.
            tapButton=new Rect(x,y+419,228,46);
            Btn(x,y+419,228,46,"Marcar batida   F",true);
            if(Btn(x+238,y+419,230,46,"Início livre   I")) StartFree();
            if(Btn(x+478,y+419,224,46,"Fim livre   O")) EndFree();
            if(Btn(x+712,y+419,185,46,"Excluir seleção")) DeletePicked();
            if(Btn(x+907,y+419,135,46,"Desfazer")) StudioHistory(false);
            if(Btn(x+1052,y+419,132,46,"Refazer")) StudioHistory(true);
            string detail=pendingFree>=0 ? "Início livre em "+Stamp(pendingFree) :
                pickedNote>=0 ? "Batida selecionada em "+Stamp(pickedNote) :
                pickedFree>=0 ? "Livre de "+Stamp(studioMap.Chart.freeSections[pickedFree].startMs)+" a "+Stamp(studioMap.Chart.freeSections[pickedFree].endMs) :
                "Espaço reproduz ou pausa.  ← / → ajustam 10 ms.  Shift + seta ajusta 100 ms.";
            Txt(x,y+477,1184,34,detail,19,Sub);
            Txt(x,y+511,1184,41,studioMessage,19,Cream);
            Box(x,y+566,1184,1,StudioRule);
            if(Btn(x,y+583,202,47,confirmClear ? "Confirmar limpar" : "Limpar mapa")){
                if(confirmClear){pendingFree=-1;ChangeStudio(studioMap.Clear,"Mapa limpo. Use Desfazer para recuperar a edição.");}
                else {confirmClear=true;studioMessage="Limpar remove batidas e trechos do rascunho. Confirme para continuar.";}
            }
            if(Btn(x+212,y+583,218,47,"Salvar rascunho")){
                dirty=true;if(SaveStudioDraft())studioMessage="Rascunho salvo neste Mac.";
            }
            if(Btn(x+440,y+583,203,47,"Abrir pasta")){
                try {var dir=Path.Combine(records.Folder,"Estudio");Directory.CreateDirectory(dir);Application.OpenURL(new Uri(dir).AbsoluteUri);}
                catch(Exception e){studioMessage=e.Message;}
            }
            if(Btn(x+653,y+583,243,47,"Testar rascunho")){
                if(!studioMap.Playable)studioMessage="Marque pelo menos uma batida na camada Base.";
                else if(SaveStudioDraft()){PauseStudio();StartCoroutine(PrepareMusic(true,studioSong,studioMap.Chart));}
            }
            if(Btn(x+906,y+583,278,47,confirmPublish ? "Confirmar oficialização" : "Oficializar no jogo",true)) PublishStudio();
            Txt(x,y+645,1180,25,dirty ? "Rascunho com alterações" : "Rascunho local",16,Sub);
        }

        void StudioRail(Rect r,bool overview)
        {
            int end=studioMap.End,span=overview ? end : Math.Min(zoomMs,end);
            int from=overview ? 0 : Math.Clamp(cursor-span/2,0,end-span);
            if(studioDrag && !overview){from=dragStart;span=dragEnd-dragStart;}
            int to=from+span;
            float X(int ms)=>r.x+(ms-from)*r.width/span;
            Box(r.x,r.y,r.width,r.height,StudioPanel);
            if(wave) GUI.DrawTextureWithTexCoords(new Rect(r.x,r.y+(overview?3:26),r.width,r.height-(overview?6:44)),wave,new Rect((float)from/end,0,(float)span/end,1));
            if(!overview)
            {
                int step=span>10000 ? 2000 : 1000;
                for(int ms=(from+step-1)/step*step;ms<to;ms+=step){
                    float xx=X(ms);Box(xx,r.y+23,1,r.height-23,StudioRule);
                    if(xx<r.xMax-57) Txt(xx+4,r.y,64,23,Stamp(ms).Substring(0,5),15,Sub);
                }
            }
            for(int i=0;i<studioMap.Chart.freeSections.Length;i++)
            {
                var f=studioMap.Chart.freeSections[i];
                if(f.endMs<from || f.startMs>to)continue;
                float l=Math.Max(r.x,X(f.startMs)),rr=Math.Min(r.xMax,X(f.endMs));
                Box(l,r.yMax-(overview?6:21),rr-l,overview?6:21,pickedFree==i ? Mint : new Color32(86,153,125,255));
                if(!overview && rr-l>58)Txt(l+5,r.yMax-23,rr-l-6,22,"LIVRE",15,StudioInk,true);
            }
            foreach(var m in studioMap.Marks){
                if(m.ms<from)continue;if(m.ms>=to)break;
                float h=overview ? 11 : m.level==0 ? 40 : 22;
                Color c=m.ms==pickedNote ? Color.white : m.level>layer ? StudioRule : m.level==0 ? StudioAccent : Ice;
                Box(X(m.ms)-1,r.yMax-(overview?5:23)-h,overview?1.5f:3,h,c);
            }
            if(pendingFree>=from && pendingFree<to) Box(X(pendingFree),r.y,2,r.height,Mint);
            float needle=Math.Clamp(X(cursor),r.x,r.xMax-2);
            Box(needle,r.y,2,r.height,Color.white);
            if(!overview)Box(needle-3,r.y,8,5,Color.white);

            var ev=Event.current;
            int id=GUIUtility.GetControlID(overview ? 44511 : 44512,FocusType.Passive,r);
            int TimeAt(float xx)=>Math.Clamp(from+Mathf.RoundToInt((xx-r.x)/r.width*span),studioMap.Start,end);
            if(ev.type==EventType.MouseDown && ev.button==0 && r.Contains(ev.mousePosition))
            {
                int at=TimeAt(ev.mousePosition.x);
                dragMark=dragRange=-1;dragEdge=0;dragX=ev.mousePosition.x;
                if(!overview){
                    dragStart=from;dragEnd=to;studioDrag=true;
                    pickedNote=pickedFree=-1;
                    if(ev.mousePosition.y>=r.yMax-23){
                        var fs=studioMap.Chart.freeSections;
                        for(int i=0;i<fs.Length;i++){
                            bool left=Mathf.Abs(X(fs[i].startMs)-dragX)<9,right=Mathf.Abs(X(fs[i].endMs)-dragX)<9;
                            if(!left&&!right&&(at<fs[i].startMs||at>=fs[i].endMs)) continue;
                            pickedFree=dragRange=i;dragEdge=left ? -1 : right ? 1 : 0;
                            at=left ? fs[i].startMs : right ? fs[i].endMs : at;break;
                        }
                    }else{
                        float closest=9;
                        foreach(var m in studioMap.Marks){
                            float dist=Mathf.Abs(X(m.ms)-dragX);
                            if(dist<closest){dragMark=pickedNote=m.ms;closest=dist;}
                        }
                        if(dragMark>=0)at=dragMark;
                    }
                }
                SeekStudio(at);GUIUtility.hotControl=id;ev.Use();
            }
            else if(GUIUtility.hotControl==id && (ev.type==EventType.MouseDrag || ev.type==EventType.MouseUp)){
                bool moved=Math.Abs(ev.mousePosition.x-dragX)>2;
                if(moved)SeekStudio(TimeAt(ev.mousePosition.x));
                if(ev.type==EventType.MouseUp){
                    if(moved && dragMark>=0){
                        int level=studioMap.Marks.First(m=>m.ms==dragMark).level;
                        ChangeStudio(()=>studioMap.Note(cursor,level,dragMark),"Batida movida para "+Stamp(cursor));
                    }else if(moved && dragRange>=0 && dragEdge!=0){
                        var f=studioMap.Chart.freeSections[dragRange];
                        ChangeStudio(()=>studioMap.Free(dragEdge<0 ? cursor : f.startMs,dragEdge>0 ? cursor : f.endMs,dragRange),"Limite do trecho livre alterado.");
                    }
                    studioDrag=false;GUIUtility.hotControl=0;
                }
                ev.Use();
            }
        }
    }
}
