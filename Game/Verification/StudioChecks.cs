using System;
using System.Linq;
using Trilha;
using UnityEngine;

public static class StudioChecks
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new InvalidOperationException(reason);
    }

    static void Reject(Action edit)
    {
        try {edit();}
        catch(ArgumentException){return;}
        throw new InvalidOperationException("Edição inválida aceita");
    }

    public static string Main()
    {
        var source=PedalChart.Load();
        var original=JsonUtility.ToJson(source);
        var map=new StudioMap(source,new SongTiming{bpm=125,offset=.0685f},272);
        map.Clear();
        Check(map.Chart.importLeadMs==47 && !map.Playable,"Limpeza alterou a referência de áudio");
        map.Note(1500,0);map.Note(2800,0);map.Note(3500,2);map.Note(6500,1);
        map.Note(2970,0,2800);
        Check(map.Marks.Select(m=>m.ms).SequenceEqual(new[]{1500,2970,3500,6500}),"Reposicionar batida");
        Reject(()=>map.Note(2980,3));
        Reject(()=>map.Note(map.End,0));
        map.Free(2950,3500);
        Check(map.Marks.Any(m=>m.ms==3500 && m.level==2),"Fim exclusivo");
        map.Free(2900,3800,0);
        Check(!map.Marks.Any(m=>m.level==2),"Acento permaneceu no trecho livre");
        map.History(false);
        Check(map.Marks.Any(m=>m.ms==3500 && m.level==2),"Desfazer o ajuste perdeu o acento");
        map.Free(4200,5100);
        Reject(()=>map.Free(3000,4500));
        Reject(()=>map.Free(4900,4600));
        Reject(()=>map.Note(4200,0));
        map.DeleteFree(0);
        Check(map.Chart.freeSections.Single().startMs==4200,"Excluir intervalo incorreto");
        map.History(false);map.History(true);
        Check(map.Chart.freeSections.Length==1 && JsonUtility.ToJson(source)==original,"Histórico alterou o mapa original");
        return "Reposicionamento, limites livres, acentos por estrela, colisões e desfazer/refazer passaram.";
    }
}
