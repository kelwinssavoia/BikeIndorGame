using System;
using System.IO;
using System.Linq;
using Trilha;
using UnityEngine;

public static class BreuChecks
{
    static void Require(bool ok, string name)
    {
        if(!ok) throw new InvalidOperationException("BREU: "+name);
    }

    static void Simulate(BreuTrip run)
    {
        while(!run.Over){
            int steer=0;
            bool duck=false;
            if(run.next<run.Marks.Length){
                var e=run.Marks[run.next];
                float eta=(e.At-run.distance)/Mathf.Max(.1f,run.speed);
                if(eta<1.6f)steer=e.Side;
                duck=e.Kind==BreuEvent.Cable && eta<.9f;
                if(e.Kind==BreuEvent.Gap && eta<.5f)run.Leap();
            }
            run.Tick(1f/120,run.comfort,steer,0,duck);
        }
        Require(run.Arrived && !run.failed && run.hits==0,"percurso "+run.link);
        Require(run.next==run.Marks.Length && run.caches>0 && run.Charged,"balizas");
        Require(run.link>=BreuMap.Count||run.tape,"coleta");
    }

    public static string Main()
    {
        var book=Resources.Load<TextAsset>("Breu/Frequencia").text.Trim().Replace("\r","").Split(new[]{"\n%\n"},StringSplitOptions.None);
        Require(book.Length==13, "arquivo");
        int tests=0;float shortest=0,longest=0;
        for(int i=0;i<BreuMap.From.Length;i++){
            if(i<BreuMap.Count){
                var rows=book[i].Split('\n');
                Require(rows.Length==12&&rows.All(r=>!String.IsNullOrWhiteSpace(r)), "registro "+i);
                int answer=int.Parse(rows[10]);
                Require(i==9?answer==2:answer==0||answer==1,"resposta "+i);
                Require(BreuMap.To[i]==BreuMap.From[(i+1)%10],"ordem");
            }
            Require(BreuMap.Exits(BreuMap.From[i]).Contains(i)&&BreuMap.Exits(BreuMap.To[i]).Contains(i),"mapa");
            var a=new BreuRoad(i,false,false);var b=new BreuRoad(i,true,false);
            Require(a.Length<b.Length,"variante mais longa "+i);
            if(i<10){shortest+=a.Length;longest+=b.Length;}
            foreach(bool scenic in new[]{false,true})
            foreach(bool reverse in new[]{false,true})
            foreach(int rpm in new[]{30,60,100}){
                var trip=new BreuTrip(i,scenic,reverse,i<10&&!reverse,rpm,false);
                var target=BreuMap.Sites[trip.Destination];
                Require(Vector3.Distance(trip.Road.Center(trip.Road.Length),target)<.01f,"destino");
                float last=0;
                foreach(var m in trip.Marks){
                    Require(m.At-last>55,"intervalo mínimo");last=m.At;
                }
                Simulate(trip);
                tests++;
            }
        }
        var t=new BreuTrip(0,false,false,true,60,false);
        for(int i=0;i<2000;i++)t.Tick(1f/120,0,0,0,false);
        Require(t.distance==0 && t.time>16,"relógio");
        for(int i=0;i<1500;i++)t.Tick(1f/120,60,0,0,false);
        Require(t.Charged,"reserva");
        while(t.hits<1&&!t.Over)t.Tick(1f/120,60,0,0,false);
        Require(t.cooldown>0 && !t.Charged,"consumo");
        float start=t.distance;
        while(!t.Over)t.Tick(1f/120,0,0,0,false);
        Require(t.failed && !t.Arrived && t.distance-start<4,"expiração");
        var easy=new BreuTrip(0,false,false,true,60,true);
        Require(Mathf.Abs(easy.limit-t.limit*1.3f)<.01f,"tempo ampliado");
        var folder=Path.Combine(Path.GetTempPath(),"breu-rules-"+Guid.NewGuid().ToString("N"));
        var r=new Records(folder);
        var save=r.Current.breu=new BreuSave();
        r.Current.breuPractice=new BreuSave();
        r.Data.profiles.Add(new Profile());
        for(int j=0;j<10;j++){
            save.current=new BreuTrip(j,j%2==0,false,true,60,false);
            for(int n=0;n<240;n++)save.current.Tick(1f/120,60,0,0,false);
            float pos=save.current.distance;
            r.Save();r=new Records(folder);save=r.Current.breu;
            Require(save.InTransit && save.current.distance==pos,"retomada");
            var trip=save.current;
            Simulate(trip);save.Dock(trip);save.Dock(trip);
            Require(save.chapter==j+1 && save.pending,"progresso");
            save.pending=j==9;
        }
        r.Save();r=new Records(folder);
        Require(r.Current.breu.AtWheel && r.Current.breu.TapeCount==10&& r.Current.breuPractice.chapter==0&&
            (r.Data.profiles[1].breu==null || r.Data.profiles[1].breu.chapter==0) && r.Data.results.Count==0,"separação");
        return $"PASS {tests} trajetos, {shortest:0}–{longest:0} m de campanha, controles, sensor simulado, isolamento, desfecho";
    }
}
