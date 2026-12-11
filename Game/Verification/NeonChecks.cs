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

        var pilot=PedalChart.Load();
        var blue=catalog.tracks.Single(e=>"pack/"+e.id==PedalChart.SongKey);
        PedalNotes NewRide() => new PedalNotes(pilot,new SongTiming{bpm=blue.bpm,offset=blue.offset},blue.beats);
        var notes=NewRide();
        int previousSize=0, previousScore=0;
        double[] cappedMap=null;
        for(int lap=1;lap<=8;lap++)
        {
            int stars=Math.Min(6,lap-1);
            Require(notes.Stars==stars && notes.Multiplier==1+stars && Math.Abs(notes.Rate-1-stars*.04)<1e-8,"Progressão");
            Require(notes.Times[0]>=notes.FirstNoteBeat && notes.Times.Last()<notes.End-.16,"Cobertura da música");
            Require(stars==6 && lap>7 ? notes.Times.Length==previousSize : notes.Times.Length>previousSize,"Acentos por estrela");
            previousSize=notes.Times.Length;
            var relative=notes.Times.Select(t=>(t-notes.RecordingStart)*notes.Rate).ToArray();
            foreach(double attack in new[]{1.756,10.876,129.118})
                Require(relative.Any(t=>Math.Abs(t-attack)<.015),"Ataque medido na gravação");
            if(lap==7) cappedMap=relative;
            if(lap==8) Require(relative.Zip(cappedMap,(x,y)=>Math.Abs(x-y)).All(d=>d<1e-8),"Mapa fixo no teto");
            var turns=notes.Times.ToList();
            for(int f=0;f<notes.FreeSectionCount;f++)
            {
                var start=notes.FreeStart(f); var end=notes.FreeEnd(f);
                Require(notes.FreeAt(start)==f && notes.FreeAt(end)==-1 && end-start>6 &&
                    notes.Times.All(t=>t<start-.16 || t>end+.16),"Faixa livre e limites");
                turns.Add(start+.5);
                turns.Add(start+.95);
            }
            turns.Sort();
            foreach(double t in turns) notes.Pulse(t);
            Require(notes.Score-previousScore==(previousSize*100+4*PedalNotes.FreePoints)*notes.Multiplier,"Pontos das notas e livres");
            Require(notes.Errors==0 && notes.Hits==notes.BestCombo,"Constância");
            previousScore=notes.Score;
            var endTime=notes.End;
            Require(notes.CompleteLap(endTime) && notes.Lap==lap+1 && notes.LapStart==endTime+PedalNotes.RestSeconds &&
                !notes.CompleteLap(endTime),"Uma estrela por repetição");
            notes.Pulse(endTime+1);
            notes.Expire(endTime+4);
            Require(notes.Score==previousScore && notes.Errors==0 && notes.Next==0,"Descanso protegido");
        }
        var mixed=NewRide();
        mixed.Pulse(mixed.Times[0]-.12);
        mixed.Pulse(mixed.Times[0]+.05);
        mixed.Pulse(mixed.Times[1]+.12);
        mixed.Expire(mixed.End);
        mixed.Pulse(mixed.Times[9]);
        Require(mixed.Hits==2 && mixed.Score==120 && mixed.Combo==0 && mixed.Errors==5 && mixed.Failed &&
            !mixed.CompleteLap(mixed.End),"Quinta nota perdida encerra a tentativa");
        var delayed=new PedalNotes(pilot,new SongTiming{bpm=blue.bpm,offset=blue.offset},blue.beats,90);
        foreach(double cue in delayed.Times) delayed.Pulse(delayed.MarkerTime(cue+.09));
        Require(delayed.Errors==0 && delayed.Hits==delayed.Times.Length,"Compensação preserva o julgamento");
        var contacts=new PulseStream();
        var edges=new System.Collections.Generic.List<double>();
        contacts.PedalPulse+=edges.Add;
        void Packet(int ms,int n,int period,int moving)
        {
            var bytes=System.Text.Encoding.ASCII.GetBytes($"BIKE1,{ms},{n},{period},{moving}\n");
            contacts.Feed(bytes,bytes.Length,ms*.001f);
        }
        Packet(100,12,0,0); Packet(200,13,0,0); Packet(200,13,0,0);
        Packet(300,13,0,0); Packet(1100,15,400000,1); Packet(100,0,0,0);
        Require(edges.Count==3 && edges[0]>.13 && edges[0]<.17 && Math.Abs(edges[2]-edges[1]-.4)<1e-5,
            "Um contato por volta, inclusive primeira volta, lotes e reinício do sensor");
        var usbRide=NewRide();
        foreach(double t in edges) usbRide.Pulse(usbRide.Times[0]+t-edges[0]);
        Require(usbRide.Hits==1,"Contatos USB usam o mesmo julgamento de notas");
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
        return $"Oito repetições, seis estrelas, teto, descanso, trechos livres, derrota e pulsos USB. 24 faixas, {run.InZone} s na meta, {run.Score} pontos. Curvas, cadência, precisão, parada e ranking passaram.";
    }
}
