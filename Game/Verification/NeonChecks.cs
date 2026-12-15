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

    static void CheckAverage(PedalChart map)
    {
        AverageRhythm NewRide() => new AverageRhythm(map);
        var ride=NewRide();
        double start=ride.FirstBeat;
        ride.Advance(start,110);
        Require(!ride.HasSamples && ride.Score==0 && ride.Minimum==50 && ride.Maximum==60,"Contagem de ritmo médio");
        ride.Advance(start+2,55);
        Require(ride.Score==200 && ride.InRange,"Pontuação por segundo na faixa");
        ride.Advance(start+4,85);
        Require(ride.Average==70 && !ride.InRange,"Média de quatro segundos");
        int score=ride.Score;
        ride.Advance(start+6,85);
        Require(ride.Average==85 && ride.Score==score-40,"Descarte da amostra antiga e perda acima da faixa");
        ride.Advance(start+25,0);
        Require(ride.Score==0 && ride.Average==0 && ride.PointsPerSecond<0,"Piso de zero abaixo da faixa");
        ride.Advance(start+32,60);
        Require(ride.Score>0 && ride.InRange,"Recuperação após parada");
        foreach(int rpm in new[]{50,60,49,61})
        {
            var edge=NewRide();
            edge.Advance(start+.05,rpm);
            Require(edge.InRange==(rpm==50 || rpm==60),"Limites inclusivos de RPM");
        }
        int AtBar(int bar) => ride.TargetAt(ride.FirstBeat+4*bar*ride.BeatSeconds);
        for(int lap=1;lap<=8;lap++)
        {
            Require(AtBar(0)==55 && AtBar(23)==80 && AtBar(43)==55 && AtBar(56)==80 && AtBar(64)==80,
                "Subida e recuperação nos compassos de Blue");
            double end=ride.End;
            ride.Advance(end,80);
            score=ride.Score;
            Require(ride.CompleteLap(end) && !ride.HasSamples && ride.Average==0,"Média reiniciada a cada repetição");
            ride.Advance(ride.FirstBeat,0);
            Require(ride.Score==score && ride.Multiplier==Math.Min(7,lap+1),"Descanso e multiplicador de ritmo médio");
            ride.Advance(ride.FirstBeat+1,55);
            Require(ride.Score==score+100*ride.Multiplier,"Ganho multiplicado");
        }
        int Replay(int fps)
        {
            var run=NewRide();
            for(int f=1;f<=fps*80;f++)
                run.Advance(start+f/(double)fps,55+((f-1)/(fps*5)%4)*10);
            return run.Score;
        }
        Require(Replay(30)==Replay(144),"Média e saldo independentes da taxa de quadros");
        var stream=new PulseStream();
        var usb=NewRide();
        for(int ms=0;ms<=7000;ms+=100)
        {
            byte[] packet=System.Text.Encoding.ASCII.GetBytes($"BIKE1,{ms},{ms/500},500000,1\n");
            stream.Feed(packet,packet.Length,ms*.001f);
            usb.Advance(ms*.001,stream.PerMinute/2);
        }
        Require(usb.Average==60 && usb.InRange && usb.Score>0,"Ritmo médio com dois pulsos USB por ciclo");
    }

    public static string Main()
    {
        var blue=PedalChart.Load();
        var clip=Resources.Load<AudioClip>(PedalChart.Recording);
        Require(Resources.LoadAll<AudioClip>("Neon/Faixas").SequenceEqual(new[]{clip}),
            "O pacote deve conter apenas a gravação de Blue");
        Require(clip && blue.beats==272 && blue.bpm==125 && blue.offset==.0685f &&
            blue.offset+blue.beats*60.0/blue.bpm+blue.importLeadMs*.001<=(double)clip.samples/clip.frequency,
            "Grade de Blue fora do áudio");
        Require(blue.sections[0].bar==0 && blue.sections.All(s=>s.rpm>0) &&
            blue.sections.Zip(blue.sections.Skip(1),(a,b)=>a.bar<b.bar).All(inOrder=>inOrder),"Curva de RPM inválida");
        CheckAverage(blue);
        PedalNotes NewRide() => new PedalNotes(blue);
        var notes=NewRide();
        int previousScore=0;
        double[] cappedMap=null;
        for(int lap=1;lap<=8;lap++)
        {
            int stars=Math.Min(6,lap-1);
            Require(notes.Stars==stars && notes.Multiplier==1+stars && Math.Abs(notes.Rate-1-stars*.04)<1e-8,"Progressão");
            Require(notes.Times[0]>=notes.FirstBeat && notes.Times.Last()<notes.End-.16,"Cobertura da música");
            Require(notes.Times.Length==147+4*stars,"Quatro acentos por estrela até o teto");
            var relative=notes.Times.Select(t=>(t-notes.RecordingStart)*notes.Rate).ToArray();
            // Independent transients measured in the decoded MP3, including both drops.
            foreach(double attack in new[]{.076,3.916,12.076,18.792,34.152,36.552,44.232,67.272,97.512,99.912,107.592,129.192,130.152})
                Require(relative.Any(t=>Math.Abs(t-attack)<.006),"Ataque medido na gravação: "+attack);
            Require(relative.All(t=>Math.Abs(Math.IEEERemainder(t-blue.offset,60.0/blue.bpm))<.010),
                "Nota fora do pulso da gravação");
            Require(notes.Times.Zip(notes.Times.Skip(1),(a,b)=>b-a).Min()>.38,"Sobreposição de notas");
            Require(!notes.IsLinked(0) && notes.IsLinked(Array.FindIndex(relative,t=>Math.Abs(t-36.552)<.006)),
                "Contraste entre a entrada e o refrão");
            Require(relative.All(t=>!(t>34.629 && t<36.548 || t>97.989 && t<99.908)),"Nota no corte do grave");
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
            Require(notes.Score-previousScore==(notes.Times.Length*100+4*PedalNotes.FreePoints)*notes.Multiplier,"Pontos das notas e livres");
            previousScore=notes.Score;
            var endTime=notes.End;
            Require(notes.CompleteLap(endTime) && notes.Lap==lap+1 && notes.LapStart==endTime+PedalNotes.RestSeconds &&
                !notes.CompleteLap(endTime),"Uma estrela por repetição");
            notes.Pulse(endTime+1);
            notes.Expire(endTime+4);
            Require(notes.Score==previousScore && notes.Next==0,"Descanso protegido");
        }
        var mixed=NewRide();
        mixed.Pulse(mixed.Times[0]-.12);
        mixed.Pulse(mixed.Times[0]+.05);
        mixed.Pulse(mixed.Times[1]+.12);
        double lastGain=mixed.GainAt;
        mixed.Pulse(mixed.Times[1]+.4);
        mixed.Expire(mixed.Times[8]+.2);
        Require(mixed.Hits==2 && mixed.Score==120 && mixed.Next==9 && mixed.GainAt==lastGain,
            "Notas que passam e pulsos fora da janela não alteram o placar");
        mixed.Pulse(mixed.Times[9]);
        Require(mixed.Hits==3 && mixed.Score==220 && mixed.CompleteLap(mixed.End) && mixed.Multiplier==2,
            "Retomada e volta completa sem penalidade");
        mixed.Pulse(mixed.Times[20]);
        Require(mixed.Score==420 && mixed.LastGain==200 && mixed.Multiplier==2,"Multiplicador preservado");
        var idleNotes=NewRide();
        Require(idleNotes.CompleteLap(idleNotes.End) && idleNotes.Score==0 && idleNotes.Hits==0 &&
            idleNotes.Lap==2 && idleNotes.Multiplier==2,"Uma volta em silêncio não encerra a partida");
        var delayed=new PedalNotes(blue,90);
        foreach(double cue in delayed.Times) delayed.Pulse(delayed.MarkerTime(cue+.09));
        Require(delayed.Hits==delayed.Times.Length,"Compensação preserva o julgamento");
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
        // Contacts at 0, 500 and 900 ms. Only the outer two land on the opening 960 ms pair.
        Require(usbRide.Hits==2 && usbRide.Score==200,"Contatos USB usam o mesmo julgamento de notas");
        string path=Path.Combine(Path.GetTempPath(),"neon-check-"+Guid.NewGuid().ToString("N"));
        var db=new Records(path);
        var previous=new Result{profile=db.Current.id,rules=1,meters=200};
        db.Data.results.Add(previous);
        db.Data.results.Add(new Result{profile="a",neon=true,rules=1,points=900,meters=10});
        db.Data.results.Add(new Result{profile="b",neon=true,rules=1,points=100,meters=180});
        db.Data.results.Add(new Result{profile="a",neon=true,rules=1,points=20});
        db.Data.results.Add(new Result{profile="b",neon=true,rules=1,usb=true,points=1200});
        // Simulate an existing profile with another song selected and both Blue records.
        db.Current.noteSong="file/local.mp3";
        db.Current.noteDelayMs=-40;
        db.Data.songTimings.Add(new SongTiming{key=db.Current.noteSong,bpm=120,offset=.25f});
        const string previousBlueKey="723A06D0C9032DF5292FFE20";
        db.Data.results.Add(new Result{profile=db.Current.id,neon=true,rules=6,musicKey=previousBlueKey,points=15050});
        db.Data.results.Add(new Result{profile=db.Current.id,neon=true,rules=7,musicKey=previousBlueKey,points=519});
        db.Save();
        db=new Records(path);
        var ranking=db.Ranking(Result.NeonGroup(1,false)).ToArray();
        Require(ranking.Length==2 && ranking[0].profile=="a" && ranking[0].points==900,"Persisted ranking");
        Require(db.Ranking(previous.Category).Count()==1 && db.Best(Result.NeonGroup(1,true),"b")==1200,"Category isolation");
        Require(db.Current.noteDelayMs==-40 && db.Data.songTimings.Single().key=="file/local.mp3",
            "Preservação da sincronia e das configurações antigas");
        Require(db.Best(Result.NeonGroup(PedalNotes.Rules,false,PedalChart.MusicKey),db.Current.id)==15050 &&
            db.Best(Result.NeonGroup(AverageRhythm.Rules,false,PedalChart.MusicKey),db.Current.id)==519,
            "Recordes de Blue preservados e separados por modo");
        return "Blue passou em oito repetições por notas e por ritmo médio, multiplicador, descanso, retomada sem penalidade, média móvel, limites, pulsos USB e ranking.";
    }
}
