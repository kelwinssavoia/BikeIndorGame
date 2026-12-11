using System;
using System.Text;
using System.IO;
using System.Linq;
using Trilha;
using UnityEngine;

public static class CoastChecks
{
    const float Dt = 1f / 120;
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static CoastRace Start(CoastCircuit track, int level = 0)
    {
        var r = new CoastRace(track, level);
        while (r.State == Stage.Ready) r.Tick(Dt, 90, 1, 0);
        Check(r.Player.Distance == 0 && r.Player.Side == 0 && r.Clock == 0, "Largada antecipada");
        return r;
    }

    static float Aim(CoastRace r)
    {
        var p = r.Player;
        float side = 1.25f * Mathf.Sin(p.Distance * .07f);
        foreach (var other in r.Field)
        {
            if (p == other || other.Finish > 0) continue;
            float gap = r.Track.Gap(p.Distance, other.Distance);
            if (gap >= -2 && gap < 9 && Mathf.Abs(other.Side - p.Side) < 1.8f)
                side = other.Side + (other.Side > p.Side ? -2 : 2);
        }
        return (.22f * r.Track.Bend(p.Distance + 1) * p.Speed + (side - p.Side) * .24f - p.Yaw * .6f) / .54f;
    }

    public static string Main()
    {
        var track = new CoastCircuit();
        var log = new StringBuilder();
        Check(track.Length > 600 && (track.Point(0) - track.Point(track.Length)).magnitude < .001f, "Emenda");
        Check(Mathf.Abs(track.Gap(1, track.Length - 2) + 3) < .01f, "Distância entre voltas");
        float peak = 0;
        for (int i = 0; i < track.Length; i++)
        {
            peak = Mathf.Max(peak, Mathf.Abs(track.Bend(i)));
            Check(Vector3.Distance(track.Point(i), track.Point(i+1)) < 1.04f, "Quebra de traçado");
        }
        Check(peak < .09f, "Curva fechada demais");
        log.AppendLine($"Volta {track.Length} m, curvatura máxima {peak:0.000}");
        var idle = Start(track);
        for (int i = 0; i < 900; i++) idle.Tick(Dt, 0, 1, 0);
        Check(idle.Player.Distance == 0 && idle.Player.Side == 0 && idle.Field[1].Distance > 10, "Pedalada");
        var mild = Start(track);
        var hard = Start(track);
        for (int i = 0; i < 216; i++)
        {
            mild.Tick(Dt, 60, .23f, 0);
            hard.Tick(Dt, 60, .56f, 0);
        }
        Check(mild.Player.Side > .25f && hard.Player.Side > mild.Player.Side * 1.7f, "Direção proporcional");
        for (int i = 0; i < 540; i++) hard.Tick(Dt, 65, 1, 0);
        Check(hard.Player.OnShoulder && hard.Player.Speed < 4, "Acostamento");
        for (int i = 0; i < 240; i++) hard.Tick(Dt, 65, -1, 0);
        Check(!hard.Player.OnShoulder, "Retorno ao asfalto");
        for (int i = 0; i < 240; i++) mild.Tick(Dt, 80, 0, 1);
        Check(mild.Player.Speed == 0, "Freio");
        float clock = hard.Clock, first = hard.Field[1].Distance;
        hard.Pause("Pausa");
        for (int i = 0; i < 1200; i++) hard.Tick(Dt, 80, -1, 0);
        hard.Resume();
        while (hard.State == Stage.Ready) hard.Tick(Dt, 80, 1, 0);
        Check(hard.Clock == clock && hard.Field[1].Distance == first, "Pausa");

        var straight = Start(track);
        for (int i=0; i<36000 && straight.State != Stage.Finished; i++) straight.Tick(Dt,120,0,0);
        log.AppendLine($"Sem virar a 120 RPM: {straight.Player.Place}º, {straight.Clock:0.00} s");
        Check(straight.State == Stage.Finished && !straight.Qualified, "Precisa dirigir nas curvas");
        var sprint = Start(track);
        var a = sprint.Player;
        var b2 = sprint.Field[2];
        a.Distance = sprint.Total - .06f;
        b2.Distance = sprint.Total - .04f;
        a.Speed = b2.Speed = 9;
        sprint.Tick(Dt, 90, 0, 0);
        Check(a.Place == 2 && b2.Place == 1 && b2.Finish < a.Finish, "Chegada simultânea");
        var close = Start(track);
        close.Player.Distance = 40;
        close.Player.Speed = 9;
        close.Field[1].Distance = 42.13f;
        close.Field[1].Speed = 5;
        close.Field[1].Side = 0;
        close.Tick(Dt, 100, 0, 0);
        Check(close.Player.Drafting && close.Player.Speed <= close.Field[1].Speed &&
            close.Field[1].Distance - close.Player.Distance > 2.1f, "Vácuo e contato");
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var records = new Records(folder);
            string id = records.Current.id;
            var other = new Profile();
            records.Data.profiles.Add(other);
            void Save(string owner, bool usb, int level, int place, float time)
            {
                records.Data.results.Add(new Result { rules = CoastRace.Version, profile = owner, usb = usb,
                    difficulty = level, racePlace = place, seconds = time });
            }
            Save(id, false, 0, 4, 116);
            Check(records.RaceLevel(false) == 0, "Fora do pódio");
            Save(id, false, 0, 3, 108);
            Save(id, false, 1, 2, 151);
            Save(id, true, 0, 2, 103);
            Save(other.id, false, 0, 1, 90);
            Save(id, false, 0, 1, 98);
            records.Save();
            var disk = new Records(folder);
            Check(disk.RaceLevel(false)==2 && disk.RaceLevel(true)==1, "Progresso independente");
            var top = disk.Ranking(Result.RaceGroup(CoastRace.Version,0,false)).ToList();
            Check(top.Count==2 && top[0].profile==other.id && top[1].seconds==98,"Melhores tempos");
            disk.Data.selected = other.id;
            Check(disk.RaceLevel(false)==1 && disk.RaceLevel(true)==0, "Perfil independente");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }

        for (int level = 0; level < CoastRace.LevelCount; level++)
        foreach (int delta in new[] { -14, 0, 13 })
        {
            var race = Start(track, level);
            int rpm = CoastRace.Pace(level) + delta;
            float near = 0, shoulder = 0;
            for (int i = 0; i < 72000 && race.State != Stage.Finished; i++)
            {
                race.Tick(Dt, rpm, Aim(race), 0);
                if (race.Player.Drafting) near += Dt;
                if (race.Player.OnShoulder) shoulder += Dt;
                foreach (var b in race.Field)
                {
                    Check(Mathf.Abs(b.Side) <= CoastCircuit.Limit, "Fora da pista");
                    if (b != race.Player && b.Finish == 0 && race.Clock > 6)
                        Check(b.Speed > .1f, "Rival parado");
                }
            }
            Check(race.State == Stage.Finished && race.BestLap > 0 && race.Lap == level+1 && race.Player.Distance == race.Total, "Chegada");
            int place = race.Player.Place;
            log.AppendLine($"N{level+1}, {rpm} RPM, {place}º, {race.Clock:0.00} s, vácuo {near:0.0} s, acostamento {shoulder:0.0} s");
            if (delta != 0) Check(race.Qualified == (delta > 0), log.ToString());
            race.Tick(Dt, 80, 1, 0);
            Check(race.Clock == race.Player.Finish && race.Player.Place == place, "Placar congelado");
        }
        return "PASS " + log;
    }
}
