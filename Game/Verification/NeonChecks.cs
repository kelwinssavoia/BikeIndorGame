using System;
using System.IO;
using System.Linq;
using Trilha;
using UnityEngine;

public static class NeonChecks
{
    static void Require(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }

    public static string Main()
    {
        var chart=NeonTempo.Sequence;
        foreach(double t in new[]{0,50,100,150,200,300})
        {
            double expected=t==50 || t==150 ? 67.5 : t==100 || t==300 ? 80 : 55;
            Require(Math.Abs(chart.TargetRpm(NeonRun.CountIn+t)-expected)<1e-8,"Curva da sequência");
        }
        Require(NeonTempo.Single.TargetRpm(500)==80,"Teto da música única");
        for(double t=0;t<600;t+=.1)
            Require(Math.Abs(chart.TargetRpm(t+.1)-chart.TargetRpm(t))<=.0250001,"Salto na meta");

        NeonRun RideFor(double duration,double offset,int fps)
        {
            var result=new NeonRun(chart);
            result.Advance(NeonRun.CountIn,55);
            for(int i=1;i<=duration*fps;i++)
            {
                double time=NeonRun.CountIn+i/(double)fps;
                result.Advance(time,(float)(chart.TargetRpm(time-.5/fps)+offset));
            }
            return result;
        }
        var run=RideFor(201,0,60);
        var near=RideFor(201,5,60);
        var fast=RideFor(201,-5,30);
        Require(run.Goals==20 && run.BestStreak==201 && run.InZone==201 && run.Score>22050,"Tempo no alvo e bônus");
        Require(near.Goals==0 && Math.Abs(near.Score-10050)<5 && Math.Abs(near.Score-fast.Score)<6,"Pontuação proporcional e simétrica");
        var fixedSlow=new NeonRun(chart);
        var fixedFast=new NeonRun(chart);
        for(int i=1;i<=400;i++) fixedSlow.Advance(i/20.0,56);
        for(int i=1;i<=2880;i++) fixedFast.Advance(i/144.0,56);
        Require(fixedSlow.Score==fixedFast.Score && fixedSlow.InZone==fixedFast.InZone,"Independência de quadros");
        var idle=new NeonRun();
        idle.Advance(30,0);
        Require(idle.Finished && idle.Score==0 && idle.Distance==0 && idle.MusicBpm==0,"Parada");
        var sensor=new PulseStream();
        var sensed=new NeonRun();
        for(int i=0;i<=110;i++)
        {
            int count=(int)(i*.1*120/60);
            byte[] packet=System.Text.Encoding.ASCII.GetBytes($"BIKE1,{i*100},{count},500000,1\n");
            sensor.Feed(packet,packet.Length,i*.1f);
            sensed.Advance(i*.1,sensor.PerMinute/2);
        }
        Require(Math.Abs(sensed.MusicBpm-120)<.01 && sensed.Score>0,"Cadência USB com dois pulsos por volta");
        sensed.Advance(13,42);
        Require(Math.Abs(sensed.MusicBpm-84)<.1 && sensed.TargetRpm>55,"Música desacelera enquanto a meta sobe");
        sensed.Advance(13.1,0);
        Require(sensed.MusicBpm==0,"Música para ao parar de pedalar");
        var catalog=JsonUtility.FromJson<NeonSongbook>(Resources.Load<TextAsset>("Neon/Songbook").text);
        Require(catalog.tracks.Length==24 && catalog.tracks.Select(e=>e.id).Distinct().Count()==24,"Catálogo do ZIP");
        foreach(var entry in catalog.tracks)
        {
            var clip=Resources.Load<AudioClip>("Neon/Faixas/"+entry.id);
            Require(clip && entry.beats>=4 && entry.beats%4==0 && entry.bpm>=120 && entry.bpm<=132 &&
                entry.offset>=0 && entry.offset+entry.beats*60.0/entry.bpm<=(double)clip.samples/clip.frequency+.002,
                "Grade fora do áudio: "+entry.title);
        }

        string path=Path.Combine(Path.GetTempPath(),"neon-check-"+Guid.NewGuid().ToString("N"));
        var db=new Records(path);
        var previous=new Result{profile=db.Current.id,rules=1,meters=200};
        db.Data.results.Add(previous);
        db.Data.results.Add(new Result{profile="a",neon=true,rules=1,points=900,meters=10});
        db.Data.results.Add(new Result{profile="b",neon=true,rules=1,points=100,meters=180});
        db.Data.results.Add(new Result{profile="a",neon=true,rules=1,points=20});
        db.Data.results.Add(new Result{profile="b",neon=true,rules=1,usb=true,points=1200});
        db.Save();
        db=new Records(path);
        var ranking=db.Ranking(Result.NeonGroup(1,false)).ToArray();
        Require(ranking.Length==2 && ranking[0].profile=="a" && ranking[0].points==900,"Persisted ranking");
        Require(db.Ranking(previous.Category).Count()==1 && db.Best(Result.NeonGroup(1,true),"b")==1200,"Category isolation");
        return $"24 faixas, {run.InZone} s na meta, {run.Score} pontos. Curvas, cadência, precisão, parada e ranking passaram.";
    }
}
