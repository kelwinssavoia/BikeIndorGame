using UnityEngine;
using System;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        static readonly Color Ember=new Color32(255,176,83,255), Frost=new Color32(155,220,208,255),
            Ash=new Color32(187,200,199,255), Bone=new Color32(245,241,222,255),
            Coal=new Color32(12,20,23,248), Pitch=new Color32(7,15,19,225), Slate=new Color32(35,49,52,243),
            Danger=new Color32(255,120,89,255);
        Texture2D terrain,track;
        int oldTrack=-1;
        bool oldScenic;
        string BreuInput => breuUsb ? usb.Connected?"USB   •   "+Mathf.RoundToInt(Rhythm)+" ciclos/min":"USB   •   aguardando sensor":"Simulação";
        string BKey(Command cmd) => Controls.Friendly(P.keys[(int)cmd])+" / "+Controls.Friendly(P.pad[(int)cmd]);
        string BTitle(int id)=>script[id][0];
        void Paragraph(float x,float y,float w,float height,string value,int size,Color color)
        {
            textStyle.wordWrap=true;
            textStyle.font=body;
            textStyle.fontStyle=FontStyle.Normal;
            textStyle.fontSize=size;
            var content=new GUIContent(value);
            while(size>16 && textStyle.CalcHeight(content,w)>height)
                textStyle.fontSize=--size;
            Txt(x,y,w,height,value,size,color,false,false,TextAnchor.UpperLeft);
#if TRILHA_CHECK
            if(Event.current.type==EventType.Repaint && textStyle.CalcHeight(new GUIContent(value),w)>height+1)
                Debug.LogError($"BREU / texto cortado em {bPage}, registro {diary}, posição {y}.");
#endif
            textStyle.wordWrap=false;
        }
        bool BButton(float x,float y,float width,string value,bool enabled=true)
        {
            var r=new Rect(x,y,width,46);
            int i=enabled ? MenuButton(r,value) : -1;
            bool on=i==selected;
            var tint=enabled?on?Coal:Bone:Ash;
            Box(x,y,width,46,on&&enabled?Ember:r.Contains(Event.current.mousePosition)?new Color32(60,76,77,254):Slate);
            if(on) Box(x,y,4,46,Bone);
            Txt(x+16,y,width-24,46,value,19,tint,true);
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none) || on&&pressed&&Event.current.type==EventType.Repaint;
            if(!hit || !enabled)return false;
            selected=i;pressed=false;return true;
        }
        void BHeader(float x,float y,string small,string large)
        {
            Box(x,y+5,21,4,Ember);
            Txt(x+32,y-8,732,32,small,16,Ember,true);
            Txt(x,y+17,809,75,large,56,Bone,false,true);
        }
        void ScreenBreu()
        {
            var s=expedition;
            float y=(H-720)/2;
            float x=(W-1280)/2;
            switch(bPage)
            {
                case BreuPage.Title:
                    Box(0,0,x+524,H,Coal);
                    Box(x+524,0,2,H,Ember);
                    x+=52;
                    Txt(x,y+36,444,28,"H I S T Ó R I A     /     S E R R A   D O   S A L",16,Ember,true);
                    Txt(x-5,y+56,454,157,"BREU",143,Bone,false,true);
                    for(int j=0;j<3;j++)Box(x+j*27,y+214,20,4,Ember);
                    Txt(x,y+232,456,33,s.Complete&&!s.pending?"EXPEDIÇÃO LIVRE":s.pending?"ABRIGO    /    REGISTRO NOVO":$"TRAVESSIA   {s.chapter+1:00}    /    10",18,Frost,true);
                    Txt(x,y+267,448,41,s.pending||s.Complete?BreuMap.Names[s.Station]:BTitle(s.chapter),27,Bone,true);
                    if(BButton(x,y+331,420,s.pending?"Abrir registro":s.InTransit?"Continuar na estrada":s.Complete?"Explorar o mapa":s.chapter==0?"Iniciar campanha":"Continuar campanha")){MapBreu();return;}
                    if(BButton(x,y+384,420,"Pedalada    /    "+BreuInput+"    ›")){
                        breuUsb=!breuUsb;
                        if(!breuUsb&&!P.usb)usb.Dispose();
                        SelectBreu();return;
                    }
                    if(BButton(x,y+437,420,"Diário de viagem    /    "+s.chapter+" registros",s.chapter>0&&!s.AtWheel)){
                        diary=s.chapter-1;PageB(BreuPage.Diary);return;
                    }
                    if(BButton(x,y+490,420,"Ajustes e comandos")){ PageB(BreuPage.Options);return; }
                    if(BButton(x,y+543,420,"Menu principal")){Go(Page.Home);return;}
                    Txt(x,y+609,439,31,P.name+"    /    "+Meters(s.meters)+"    /    "+Duration(s.seconds),17,Ash);
                    Txt(x,y+645,455,31,"USB e simulação têm jornadas separadas.",17,Ash);
                    break;
                case BreuPage.Options:
                    Box(0,0,x+718,H,Coal);
                    x+=53;
                    BHeader(x,y+45,"PREFERÊNCIAS    /    "+BreuInput,"Preparação");
                    if(BButton(x,y+147,605,s.extraTime?"Tempo ampliado    /    +30%":"Tempo da tempestade    /    padrão")){
                        s.extraTime=!s.extraTime; PlanBreu();records.Save();
                    }
                    if(BButton(x,y+201,605,s.calm?"Clarões e trepidação    /    reduzidos":"Clarões e trepidação    /    normais")){
                        s.calm=!s.calm;records.Save();
                    }
                    if(BButton(x,y+255,605,P.muted?"Som    /    desligado":"Som    /    ligado")){P.muted=!P.muted;records.Save();}
                    Paragraph(x,y+327,604,91,$"Base do perfil    {P.comfort} ciclos/min    •    {P.pulses} pulso(s) por ciclo. Ajuste em Configurar trilha. O novo tempo vale a partir da próxima partida.",18,Ash);
                    Paragraph(x,y+415,612,197,$"Segure {BKey(Command.Left)} ou {BKey(Command.Right)} para desviar. Solte para centralizar. Pule com {BKey(Command.Jump)} e abaixe com {BKey(Command.Duck)}.\nFreio   {BKey(Command.Brake)}       Farol   {BKey(Command.Lamp)}       Pausa   {BKey(Command.Pause)}\nDourado indica fita. Verde dá tempo extra. Pedale 12 s na faixa da reserva para se recuperar mais rápido após um impacto.",18,Bone);
                    if(BButton(x,y+619,605,"Voltar")) SelectBreu();
                    break;
                case BreuPage.Route: ShowRoute(x,y);break;
                case BreuPage.Brief:
                    Box(0,0,x+812,H,Coal);x+=52;
                    BHeader(x,y+48,"PARTIDA    /    "+BreuMap.Names[s.Station].ToUpperInvariant(),crossing.story?BTitle(departure):"Expedição livre");
                    Paragraph(x,y+153,707,210,crossing.story?script[departure][2]:"Visite os abrigos e complete as gravações do diário. Cada travessia tem uma nova janela de tempo. Volte ao mapa para escolher a próxima estrada.",22,Bone);
                    Txt(x,y+370,622,33,"OBJETIVO    /    "+BreuMap.Names[crossing.Destination].ToUpperInvariant(),17,Ember,true);
                    Paragraph(x,y+406,620,66,crossing.story?script[departure][1]:"Chegar antes da tempestade",23,Bone);
                    Paragraph(x,y+472,635,76,$"Segure a direção indicada. Pule com {BKey(Command.Jump)} e abaixe com {BKey(Command.Duck)}. O farol começa ligado. Pause com {BKey(Command.Pause)}.",18,Ash);
                    if(BButton(x,y+555,620,breuUsb&&!usb.Connected?"Conecte o sensor USB para começar":"Sair do abrigo    /    "+Duration(crossing.limit),!breuUsb||usb.Connected)){ LaunchBreu();return; }
                    if(BButton(x,y+608,620,"Voltar ao mapa"))MapBreu();
                    break;
                case BreuPage.Wheel:
                    Box(0,H-193,W,193,Pitch);
                    Txt(x+70,H-180,1140,52,"Encaixe a corrente. Pedale para mover a agulha azul.",25,Bone,true);
                    Txt(x+70,H-124,1110,42,breuUsb?BreuInput:"Use o scroll ou Page Up para pedalar.",18,Frost,true);
                    Txt(x+72,H-124,1135,42,$"{Mathf.FloorToInt(s.turns)}  /  {BreuSave.TurnGoal} ciclos",20,Bone,true,false,Right);
                    Box(x+70,H-67,1140,9,Slate);
                    Box(x+70,H-67,1140*Mathf.Clamp01(s.turns/BreuSave.TurnGoal),9,Frost);
                    break;
                case BreuPage.Ride:
                case BreuPage.Ready:
                    if(Event.current.type==EventType.Repaint) BreuHud();
                    break;
                case BreuPage.Front:
                    Box(0,0,W,H,new Color(.02f,.04f,.05f,Mathf.SmoothStep(0,.88f,bClose/1.65f)));
                    Txt(0,H*.68f,W,80,"00:00",54,Bone,false,true,Center);
                    break;
                case BreuPage.Caught:
                case BreuPage.Pause:
                    Box(0,0,W,H,new Color(0,0,0,.54f));
                    Box(x+260,y+105,760,510,Coal);x+=303;
                    bool caught=bPage==BreuPage.Caught;
                    BHeader(x,y+151,caught?"TRAVESSIA INTERROMPIDA":"PAUSA    /    "+BreuInput,caught?"A frente chegou":"Descanso");
                    Paragraph(x,y+260,666,92,caught?"A passagem fechou. Você voltou ao último abrigo. O diário ficou a salvo. Tente uma janela mais longa nos ajustes ou siga pela rota alternativa.":bReason,19,Bone);
                    Txt(x,y+352,675,37,Meters(crossing.distance)+"    /    "+Duration(crossing.time)+"    /    "+crossing.hits+" impactos",21,Frost,true);
                    if(BButton(x,y+414,670,caught?"Tentar de novo":"Retomar",!breuUsb||usb.Connected)){
                        if(caught)PlanBreu();
                        LaunchBreu();return;
                    }
                    if(BButton(x,y+468,670,caught?"Planejar outra saída":"Salvar e voltar ao título")){ records.Save();if(caught)MapBreu();else SelectBreu();return;}
                    if(BButton(x,y+522,670,caught?"Voltar ao título":"Recomeçar do abrigo")){
                        s.current=null;records.Save();SelectBreu();if(!caught)MapBreu();
                    }
                    break;
                case BreuPage.Arrival:
                case BreuPage.Diary: ReadBreu(x,y);break;
                case BreuPage.Finish:
                    Box(0,0,W,H,new Color(.015f,.035f,.045f,.80f));
                    BHeader(x+145,y+68,"BREU    /    EPÍLOGO",script[10+outro][0]);
                    Paragraph(x+145,y+205,970,147,script[10+outro][1],23,Bone);
                    Paragraph(x+145,y+358,970,164,script[12][0],23,Bone);
                    Txt(x+145,y+539,975,38,Meters(s.meters)+"    /    "+Duration(s.seconds)+"    /    "+s.TapeCount+" de 10 gravações",20,Frost,true);
                    if(BButton(x+145,y+609,470,"Continuar em expedição livre")){SelectBreu();MapBreu();return;}
                    if(BButton(x+636,y+609,470,"Voltar ao título"))SelectBreu();
                    break;
            }
        }

        void ReadBreu(float x,float y)
        {
            bool arrival=bPage==BreuPage.Arrival;
            var s=expedition;
            Box(0,0,W,H,new Color(0,0,0,.52f));
            Box(x+94,y+39,1092,642,Coal);x+=142;
            if(arrival&&!s.pending){
                BHeader(x,y+85,"EXPEDIÇÃO LIVRE","Abrigo alcançado");
                Txt(x,y+204,970,43,Meters(crossing.distance)+"    /    "+Duration(crossing.time)+"    /    "+Duration(crossing.Remaining)+" de margem",27,Bone,true);
                Paragraph(x,y+271,981,210,crossing.tape?script[diary][11]:"A passagem ficou registrada. Você pode escolher outra estrada ou descansar no abrigo.",22,Ash);
                if(BButton(x,y+519,995,"Abrir o mapa")){SelectBreu();MapBreu();return;}
                if(BButton(x,y+575,995,"Voltar ao título"))SelectBreu();
                return;
            }
            var text=script[diary];
            BHeader(x,y+77,$"REGISTRO   {diary+1:00}    /    "+BreuMap.Names[BreuMap.To[diary]].ToUpperInvariant(),text[0]);
            Paragraph(x,y+179,995,190,text[5],21,Bone);
            bool found=(s.tapes&(1<<diary))!=0;
            Paragraph(x,y+367,995,96,breuHint?text[9]:found?"FITA    /    "+text[11]:"Fita não recolhida. Você poderá voltar depois da campanha.",18,breuHint?Ember:Ash);
            if(arrival || diary==9 && s.Complete && !s.pending){
                Txt(x,y+463,995,48,text[6],22,Frost,true);
                if(BButton(x,y+520,995,text[7])){ResolveBreu(0);return;}
                if(BButton(x,y+573,995,text[8])){ResolveBreu(1);return;}
                if(arrival)return;
            }
            else if(!s.pending || diary<s.chapter-1)
                Paragraph(x,y+468,995,82,text[6]+"   /   "+text[7+int.Parse(text[10])],19,Frost);
            if(BButton(x,y+623,304,"Anterior",diary>0))diary--;
            if(BButton(x+321,y+623,314,"Próximo",diary+1<s.chapter))diary++;
            if(BButton(x+652,y+623,343,"Fechar diário"))SelectBreu();
        }

        void BreuHud()
        {
            var t=crossing;
            float gap=t.Remaining, v=t.speed;
            bool danger=t.Pace>t.comfort*.98f||gap<20;
            Color highlight=danger?Danger:Ember;
            Box(33,30,330,89,Pitch);
            Box(33,30,4,89,highlight);
            Txt(55,39,305,23,"TEMPESTADE    /    "+(t.lamp?"FAROL LIGADO":"FAROL APAGADO"),15,highlight,true);
            Txt(54,57,142,63,Duration(Mathf.Ceil(gap)),50,Bone,false,true);
            Txt(185,64,168,40,"≈ "+Mathf.CeilToInt(Mathf.Min(999,t.Pace))+" ciclos/min",18,Ash,true);
            Box(33,116,330*(1-t.Front),3,highlight);
            Box(W-344,30,311,89,Pitch);
            Txt(W-333,38,280,26,BreuMap.Names[t.Destination].ToUpperInvariant(),16,Frost,true,false,Right);
            Txt(W-334,61,281,51,Meters(t.Road.Length-t.distance),37,Bone,false,true,Right);
            Box(W-344,116,311*t.Progress,3,Frost);
            Box(33,H-95,345,62,Pitch);
            Txt(52,H-91,308,55,$"{bRpm:0} ciclos/min     {v*3.6f:0.0} km/h",20,Bone,true);
            Box(W-344,H-95,311,62,Pitch);
            string reserve=t.Charged?"Reserva pronta":t.cooldown>0?$"Recarga em {Mathf.CeilToInt(t.cooldown)} s":$"Reserva   {Mathf.CeilToInt(.8f*t.comfort)}–{Mathf.FloorToInt(1.1f*t.comfort)} ciclos/min";
            Txt(W-329,H-95,286,60,reserve,17,Frost,true,false,Center);
            Box(W-344,H-36,311*t.reserve,3,Frost);
            if(bPage==BreuPage.Ready){
                Box(W*.5f-310,H*.5f-62,620,125,Pitch);
                Txt(W*.5f-300,H*.5f-56,600,68,bReady>0?Mathf.CeilToInt(bReady).ToString():"Comece a pedalar",48,Bone,false,true,Center);
                Txt(W*.5f-304,H*.5f+7,608,43,breuUsb?"Sensor USB    /    "+BreuInput:"Scroll ou Page Up / Page Down"+(SimTrigger?"    •    RT no controle":""),19,Frost,true,false,Center);
                return;
            }
            if(t.next<t.Marks.Length)
            {
                var e=t.Marks[t.next];float dist=e.At-t.distance;
                if(dist<Mathf.Clamp(v*3.45f+8,28,59)){
                    string side=e.Side==1?"DIREITA   →":"←   ESQUERDA";
                    string action=e.Kind switch {
                        BreuEvent.Gap=>"PULAR    "+BKey(Command.Jump),BreuEvent.Cable=>"ABAIXAR    "+BKey(Command.Duck),
                        BreuEvent.Tape=>"FITA    "+side,BreuEvent.Cache=>"TEMPO    "+side,_=>side };
                    bool now=e.Kind==BreuEvent.Gap && v>0 && dist/v<.72f && dist/v>.15f;
                    Box(W*.5f-207,73,414,75,now?Pine:Pitch);
                    Txt(W*.5f-207,76,414,65,action+"    /    "+(now?"AGORA":Meters(dist)),23,e.Pickup?e.Kind==BreuEvent.Tape?Ember:Frost:Bone,true,false,Center);
                    Box(W*.5f-207,144,414*Mathf.Clamp01(dist/56),4,e.Pickup?Frost:Ember);
                }
            }
            string line=null;
            if(t.story){
                float fraction=t.Progress;
                float from=fraction<.52f?.13f:.69f;
                if(fraction>from && fraction<from+.071f)line=script[t.link][from<.5f?3:4];
            }
            if(t.messageTime>0)line=t.message;
            else if(!t.lamp && BreuMap.Night(t.link))line="Ligue o farol    /    "+BKey(Command.Lamp);
            if(line!=null){
                Box(W*.5f-464,H-196,928,77,Pitch);
                textStyle.wordWrap=true;
                Txt(W*.5f-450,H-194,900,73,line,21,Bone,true,false,Center);
                textStyle.wordWrap=false;
            }
        }
    }
}
