using System;
using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        PedalChart blue;

        void OpenMusicMenu()
        {
            blue ??= PedalChart.Load();
            Go(Page.Music);
        }

        void MusicMenu(float x,float y)
        {
            Heading(x,y,"CIRCUITO NEON","Escolha como acompanhar a música.");
            Txt(x,y+109,690,48,blue.title,36,Cream,true);
            Txt(x,y+160,690,32,$"{blue.bpm:0} a {blue.bpm*1.24:0} BPM   ·   Multiplicador de 1× a 7×",19,Mint);

            Txt(x,y+210,690,30,"Por notas   ·   Cada acerto soma pontos, sem penalidade.",20,Cream,true);
            Txt(x,y+242,690,30,P.usb ? "Complete uma pedalada quando a nota chegar à marca turquesa." :
                "Use Espaço ou clique quando a nota chegar à marca turquesa.",18,Sub);
            Txt(x,y+293,690,30,"Ritmo médio   ·   Ganhe pontos na faixa de RPM e perca fora dela.",20,Cream,true);
            Txt(x,y+325,690,30,P.usb ? "Acompanhe a meta móvel com a média dos últimos 4 segundos." :
                "Ajuste o ritmo com o scroll ou Page Up / Down. Vale a média de 4 s.",18,Sub);

            Box(x,y+377,690,1,Pine);
            Txt(x,y+402,268,40,$"Sincronia das notas   {P.noteDelayMs:+0;-0;0} ms",18,Cream,true);
            if(Btn(x+279,y+402,200,40,"Adiantar 10 ms")) SetNoteDelay(P.noteDelayMs-10);
            if(Btn(x+490,y+402,200,40,"Atrasar 10 ms")) SetNoteDelay(P.noteDelayMs+10);
            if(Btn(x,y+460,690,44,"Perfil · "+P.name)) OpenProfiles();
            Txt(x,y+506,690,36,"↑ ↓  Linhas      ← →  Opções      A / Enter  Confirmar      B / Esc  Voltar",17,Sub);

            if(Btn(x,y+546,148,48,"Voltar")) Go(Page.Home);
            if(Btn(x+161,y+546,258,48,"Ritmo médio")) BeginNeon(NeonPlay.Average);
            if(Btn(x+432,y+546,258,48,"Jogar por notas",true)) BeginNeon(NeonPlay.Notes);
        }

        void SetNoteDelay(int milliseconds)
        {
            P.noteDelayMs=Math.Clamp(milliseconds,-300,300);
            records.Save();
        }
    }
}
