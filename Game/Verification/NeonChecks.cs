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
        var run=new NeonRun();
        for(int i=0;i<240;i++)
        {
            double t=NeonRun.TimeAtBeat(i*2);
            Require(Math.Abs(run.Tempo.BeatAt(t)-i*2)<1e-8,"Chart drift");
            int bpm=run.Tempo.BpmAt(i*2);
            run.Turn(t,bpm/2);
            run.Turn(t+.001,bpm/2);
            run.Advance(t+.60,bpm/2,false);
        }
        Require(run.Hits==240 && run.Goals==30 && run.BestCombo==240 && run.Level==5 && run.Score>24000,"Perfect run or cap");
        var still=new NeonRun();
        still.Advance(30,0,true);
        Require(still.Finished && still.Score==0 && still.Distance==0 && still.Judged==8,"Idle rider");
        var offBeat=new NeonRun();
        for(int i=0;i<10;i++)
        {
            double t=NeonRun.TimeAtBeat(i*2);
            offBeat.Turn(t+.49,55);
            offBeat.Advance(t+.7,55,false);
        }
        Require(offBeat.Finished && offBeat.Score==0,"Phase must count");
        var fast=new NeonRun();
        for(int i=0;i<9;i++) fast.Turn(NeonRun.TimeAtBeat(i*2),150);
        Require(fast.Finished && fast.Score==0,"Overspeed");
        var sim=new NeonRun();
        for(int i=1;i<=600;i++) sim.Advance(i/60.0,55,true);
        Require(sim.Hits>=7 && sim.Distance>50,"Simulated turns");
        // The stock firmware reports cumulative counts at 10 Hz. Feed two magnets
        // per rotation through the same parser and calibration used in the player.
        var sensor=new PulseStream();
        var physical=new NeonRun();
        physical.SyncSensor(sensor);
        for(int sample=0;sample<180;sample++)
        {
            double sec=sample*.1;
            int count=(int)(sec*110/60);
            byte[] packet=System.Text.Encoding.ASCII.GetBytes($"BIKE1,{sample*100},{count},{(count>1?545455:0)},{(count>1?1:0)}\n");
            sensor.Feed(packet,packet.Length,(float)sec);
            physical.ReadTurns(sensor,2,sec);
            physical.Advance(sec,sensor.PerMinute/2,false);
        }
        Require(physical.Hits==15 && physical.Score>0 && physical.Misses==0,"Calibrated serial turns");
        var intro=Resources.Load<AudioClip>("Neon/Boulevard");
        var loop=Resources.Load<AudioClip>("Neon/BoulevardLoop");
        Require(Math.Abs((double)intro.samples/intro.frequency-NeonRun.TimeAtBeat(160))<.003,"Intro sync");
        Require(Math.Abs((double)loop.samples/loop.frequency-12)<.003,"Loop sync");

        var wave=new NeonRun(NeonTempo.Sequence);
        int[] bpms={110,130,150,130,110,140,160,130};
        for(int i=0;i<400;i++)
        {
            int beat=i*2;
            double t=wave.Tempo.TimeAt(beat);
            int bpm=bpms[(beat/32)%bpms.Length];
            Require(Math.Abs(wave.Tempo.BeatAt(t)-beat)<1e-7 && wave.Tempo.BpmAt(beat)==bpm,"Sequence clock");
            wave.Turn(t,bpm/2);
            wave.Advance(t+.4,bpm/2,false);
            Require(wave.CurrentBpm==bpm && wave.Hits==i+1,"Sequence cadence and score");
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
        return $"240 alvos, 30 objetivos, {run.Score} pontos. Áudio, teto, simulação, falhas e ranking passaram.";
    }
}
