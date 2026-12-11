using System;
using System.IO;
using Trilha;
using UnityEngine;

public static class AdventureChecks
{
    const float Step = 1f / 120;
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static Ride Start(AdventureChapter chapter, int comfort = 60, int difficulty = 0, int checkpoint = 0, bool broadcast = false)
    {
        var r = new Ride(chapter.Seed, difficulty, comfort, chapter.Region, chapter, checkpoint, broadcast);
        while (r.State == Stage.Ready) r.Tick(Step, 0, false, 0);
        return r;
    }

    static Ride Play(AdventureChapter chapter, int difficulty, int comfort, bool broadcast, AdventureProgress progress)
    {
        var ride = Start(chapter, comfort, difficulty, 0, broadcast);
        var run = ride.Story;
        int wave = 0;
        bool pause = false;
        for (int k = 0; k < 120000 && ride.State == Stage.Riding; k++)
        {
            int lane = ride.Lane;
            bool fire = false, duck = false;
            float brake = 0;
            if (run.Fighting)
            {
                if (!pause && run.Targeted)
                {
                    pause = true;
                    float gap = run.Gap, clock = run.AttackIn, energy = run.Energy, dist = ride.Distance;
                    ride.Hold(false, "Pausa");
                    for (int i = 0; i < 180; i++) ride.Tick(Step, 200, false, 0, true);
                    ride.Resume();
                    while (ride.State == Stage.Ready) ride.Tick(Step, 100, false, 0, true);
                    Check(run.Gap == gap && run.AttackIn == clock && run.Energy == energy && ride.Distance == dist, "Pausa");
                }
                if (run.Enemy.Escape)
                    fire = run.Targeted && run.AttackIn < .55f;
                else
                {
                    lane = run.Lane;
                    if (run.Targeted && run.AttackIn < .87f && run.Threatens(lane))
                        lane = run.Crossfire ? run.SafeLane : lane == 0 ? -1 : 0;
                    fire = run.Aligned(ride.Side);
                }
            }
            else
            {
                var s = ride.Course.Ahead(ride.Distance);
                float gap = s.Gate - ride.Distance;
                if (s.Kind == Challenge.Holes || s.Kind == Challenge.Hill) lane = s.SafeLane;
                duck = s.Kind == Challenge.Footbridge && gap < 7;
                if (s.Kind == Challenge.Log && gap > 0 && gap <= ride.Speed * .38f) ride.Jump();
                if (s.Kind == Challenge.Bend && gap < 26) brake = .9f;
            }
            ride.Shift(Math.Sign(lane - ride.Lane));
            ride.Tick(Step, comfort * 1.06f, duck, brake, fire);
            if (run.Passed != wave)
            {
                Check(run.Passed == ++wave && run.Health > 0, "Sequência");
                progress.Record(run);
            }
        }
        Check(run.Complete && run.Passed == chapter.Waves.Length, $"Fase {chapter.Number} nível {difficulty} conforto {comfort} confronto {wave+1} em {ride.Distance} m: {ride.Reason}");
        return ride;
    }

    public static string Main()
    {
        int count = 0, blocks = 0, hits = 0;
        float meters = 0;
        var chapters = AdventureChapter.All;
        for (int level = 0; level <= 2; level++)
        foreach (int rpm in new[] {30, 60, 100})
        {
            var save = new AdventureProgress();
            for (int n = 0; n <= chapters.Length; n++)
            {
                var r = Play(chapters[Math.Min(n, chapters.Length - 1)], level, rpm, n == chapters.Length, save);
                Check(save.completed == Math.Min(n + 1, chapters.Length) && save.checkpoint == 0, "Progresso");
                count += r.Story.Passed;
                blocks += r.Story.Blocks;
                hits += r.Story.Hits;
                meters += r.Distance;
            }
            Check(save.endings == 3, "Finais");
        }
        Check(blocks > 0 && hits > 0, "Combate");

        var idle = Start(chapters[0]);
        for (int i = 0; i < 2000; i++) idle.Tick(Step, 0, true, 0, true);
        Check(idle.Distance == 0 && !idle.Story.Fighting, "Comando moveu a bicicleta");
        while (!idle.Story.Fighting) idle.Tick(Step, 65, false, 0);
        while (idle.State == Stage.Riding) idle.Tick(Step, 0, false, 0);
        Check(idle.Story.Passed == 0 && idle.Reason.Contains("escapou"), "Alvo não escapou");
        var hit = Start(chapters[0]);
        for (int i = 0; i < 4000 && hit.State == Stage.Riding; i++) hit.Tick(Step, 66, false, 0);
        Check(hit.Story.Health == 0 && hit.State == Stage.Finished, "Sem dano");
        var lost = Start(chapters[0], checkpoint: 1);
        Check(lost.Story.Enemy.Escape, "Retomada");
        lost.Distance = lost.Story.StartAt;
        for (int i = 0; i < 900 && lost.State == Stage.Riding; i++) lost.Tick(Step, 0, false, 0, true);
        Check(lost.Reason.Contains("alcançou"), "Escudo fez a bike andar");
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var a = new Records(folder);
            var p = a.Current;
            p.adventure = new AdventureProgress { completed = 2, checkpoint = 1 };
            p.adventurePractice = new AdventureProgress { completed = 5, endings = 3 };
            Play(chapters[0], 1, 60, false, p.adventure);
            a.Data.profiles.Add(new Profile());
            a.Save();
            var disk = new Records(folder);
            Check(disk.Current.adventure.completed == 2 && disk.Current.adventure.checkpoint == 1 &&
                disk.Current.adventurePractice.endings == 3 && disk.Data.results.Count == 0 &&
                (disk.Data.profiles[1].adventure?.completed ?? 0) == 0, "Perfis e ranking");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        return $"PASS: {count} confrontos, {meters:0} m, {hits} acertos, {blocks} bloqueios, dois finais, pausa, derrotas, retomada, perfis e treino separados.";
    }
}
