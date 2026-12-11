using System;
using System.Collections.Generic;
using UnityEngine;
using static Trilha.Challenge;

namespace Trilha
{
    // The current chapter owns the bookmark. A replay never erases later unlocks.
    [Serializable]
    public sealed class AdventureProgress
    {
        public int completed, checkpoint, endings;
        public int Latest => Mathf.Clamp(completed, 0, AdventureChapter.All.Length - 1);

        public bool Record(AdventureRun run)
        {
            int previous = endings;
            if (run.Complete && run.Chapter.IsFinal)
                endings |= run.Broadcast ? 2 : 1;
            if (run.Chapter.Number != completed + 1 || run.Passed <= checkpoint)
                return endings != previous;
            if (run.Complete)
            {
                completed++;
                checkpoint = 0;
            }
            else checkpoint = run.Passed;
            return true;
        }
    }

    public enum Rival { Rebite, Vespa, Faísca, Ferrugem, Cromo }

    public sealed class Encounter
    {
        public readonly Rival Pilot;
        public readonly string Radio;
        public readonly int Armor, Lane;
        public readonly Challenge[] Approach;
        public bool Escape => Armor == 0;

        public Encounter(Rival rival, int lane, int armor, string radio, params Challenge[] approach)
        {
            Pilot = rival;
            Armor = armor;
            Lane = lane;
            Radio = radio;
            Approach = approach;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AdventureChapter
    {
        public readonly int Number, Region;
        public readonly string Title, Brief, Reveal;
        public readonly Encounter[] Waves;
        public bool IsFinal => Number == All.Length;
        public int Seed => 7100 + Number * 37;

        AdventureChapter(int number, int region, string title, string brief, string reveal, params Encounter[] waves)
        {
            Number = number;
            Region = region;
            Title = title;
            Brief = brief;
            Reveal = reveal;
            Waves = waves;
        }

        public const string BroadcastEnding = "No telão, Isa mostra as baterias cheias. A torcida toma a cabine e religa a rede. Do alto da serra, você vê a cidade inteira acender. Isa bate duas vezes no capacete. “Até em casa. Quem perder paga o café.”";
        public static readonly Encounter BroadcastFinal = new Encounter(Rival.Cromo, 0, 0,
            "ISA   /   Leva a gravação até a antena. Eu seguro a porta!", Hill, Footbridge, Bend);

        public static readonly AdventureChapter[] All =
        {
            new AdventureChapter(1, 3, "Fora da lista",
                "Trinta noites sem luz na Baixada. A Torre promete um mês de energia ao bairro de quem vencer a Rota Bruta. Sua irmã Isa ganhou e sumiu. Hoje você corre com o número dela.",
                "No retrovisor, Vespa bate duas vezes no capacete. Era assim que Isa te chamava pra apostar corrida. Uma voz entra no rádio da sua bike. “Se quer me encontrar, rouba a câmera do Rebite.”",
                new Encounter(Rival.Rebite, -1, 5, "CROMO   /   Uma bike sem convite? Rebite, cuida disso."),
                new Encounter(Rival.Vespa, 1, 0, "CROMO   /   Solta a campeã na pista!", Holes, Footbridge)),
            new AdventureChapter(2, 1, "Câmera roubada",
                "Rebite filma as corridas para o apresentador Cromo. A câmera dele gravou o que aconteceu depois do último pódio. Chegue perto e derrube o escudo da bike pra baixar o vídeo.",
                "No vídeo, a vencedora tira o capacete de Vespa. É Isa. Cromo corta o cabo de luz da Baixada na frente dela. “Cada noite de corrida que você fizer pra mim, eu devolvo uma hora de luz pra eles.”",
                new Encounter(Rival.Rebite, 1, 7, "RÁDIO   /   Procura a bike vermelha.", Hill),
                new Encounter(Rival.Faísca, -1, 0, "REBITE   /   Faísca! Recupera o vídeo!", Log, Holes),
                new Encounter(Rival.Faísca, 0, 8, "FAÍSCA   /   Acabou a moleza. Tenta me pegar!", Bend, Footbridge)),
            new AdventureChapter(3, 2, "Sob a viseira",
                "A Torre ordena que Vespa te tire da prova ao vivo. Isa manda um recado em código. “Quebra meu escudo pra cortar a escuta. Preciso falar da barragem.”",
                "O rádio fica em silêncio. Então Isa ri. “Ainda sabe ganhar de mim.” Atrás da barragem, as baterias estão cheias. Cromo desliga os bairros pra vender a corrida. Isa quer mostrar a sala de carga ao vivo.",
                new Encounter(Rival.Vespa, 0, 0, "VESPA   /   Foge! As câmeras estão ligadas.", Footbridge),
                new Encounter(Rival.Rebite, -1, 8, "ISA   /   Despista o Rebite.", Hill, Bend),
                new Encounter(Rival.Vespa, 1, 11, "ISA   /   Agora! Acerta o meu escudo.", Holes, Log)),
            new AdventureChapter(4, 4, "Sinal pirata",
                "Isa entra na sala de carga com a câmera roubada. Você precisa atrair os fiscais para a mata e interceptar a chave da transmissão. O último fiscal carrega a chave na bike.",
                "“Pegamos a chave!” No telão, Cromo faz uma oferta. “A Baixada pode ter luz hoje. Basta vencer a final e me devolver a gravação.” Isa deixa a escolha com você. O estádio inteiro grita seu número.",
                new Encounter(Rival.Faísca, 1, 0, "ISA   /   Liga o farol. Tem uma passagem baixa.", Footbridge, Hill),
                new Encounter(Rival.Rebite, 0, 0, "CROMO   /   Ninguém entra na central!", Bend, Holes),
                new Encounter(Rival.Ferrugem, -1, 12, "ISA   /   O fiscal da chave está na sua frente!", Log, Footbridge, Hill)),
            new AdventureChapter(5, 3, "A última volta",
                "Cromo desce da cabine e pega a própria bike. Escolha o plano para o último trecho. Dispute o prêmio no duelo com ele ou fuja até a antena com as imagens de Isa.",
                "Você cruza a linha com o escudo de Cromo em pedaços. Na Baixada, a luz volta e o bairro dança na rua. Isa guarda a câmera vazia. “Temos trinta dias pra achar outro jeito.” Lá em cima, a Torre já anuncia a próxima corrida.",
                new Encounter(Rival.Ferrugem, 1, 10, "ISA   /   Abre caminho. Vou atrás de você.", Hill, Bend),
                new Encounter(Rival.Cromo, -1, 0, "CROMO   /   Duas faixas de uma vez, número sete!", Footbridge, Holes, Log),
                new Encounter(Rival.Cromo, 0, 16, "CROMO   /   Quer o prêmio? Vem buscar!", Hill, Footbridge, Bend))
        };
    }

    // Runs on the same fixed clock as Ride. Only the rider's measured travel
    // closes the gap and replenishes the pulse cells.
    public sealed class AdventureRun
    {
        public const int Hull = 3;
        public const float Capacity = 6, Range = 16, Lost = 32, Freedom = 17, Caught = 1.8f;
        const float Warning = 1.65f, BoltTime = .38f;
        public readonly AdventureChapter Chapter;
        public readonly bool Broadcast;
        public int Passed { get; private set; }
        public bool Complete => Passed == Chapter.Waves.Length;
        public Encounter Enemy => Broadcast && Passed == Chapter.Waves.Length - 1 ?
            AdventureChapter.BroadcastFinal : Chapter.Waves[Mathf.Min(Passed, Chapter.Waves.Length - 1)];
        public bool Fighting { get; private set; }
        public float StartAt { get; private set; }
        public int Armor { get; private set; }
        public int Health { get; private set; }
        public float Energy { get; private set; }
        public bool Shield { get; private set; }
        public float Gap { get; private set; }
        public float Side { get; private set; }
        public float RivalSpeed { get; private set; }
        public int Lane { get; private set; }
        public int ThreatLane { get; private set; }
        public bool Crossfire => Enemy.Pilot == Rival.Cromo;
        public int SafeLane => ThreatLane == -1 ? 1 : -1;
        public bool Threatens(int lane) => Crossfire ? lane != SafeLane : lane == ThreatLane;
        public bool InDanger(float side) => Targeted && (Crossfire
            ? Mathf.Abs(side - SafeLane * Course.Lane) > 1.06f
            : Mathf.Abs(side - ThreatLane * Course.Lane) < 1.06f);
        public float AttackIn { get; private set; }
        public bool Targeted => Fighting && AttackIn <= Warning;
        public float Incoming => Targeted ? Mathf.Clamp01(1 - AttackIn / BoltTime) : 0;
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public int Blocks { get; private set; }
        public float HitTime { get; private set; } = -100;
        public float DamageTime { get; private set; } = -100;
        public float WinTime { get; private set; } = -100;
        public Vector3 WinPoint { get; private set; }
        public int Cruise(int comfort) => Mathf.CeilToInt(comfort * (.74f + Chapter.Number * .034f));
        public bool Aligned(float side) => Gap <= Range && Mathf.Abs(side - Side) < 1.05f;
        public int Spacing { get; }
        public int FirstChange { get; private set; }
        readonly Dictionary<int, Challenge> track = new Dictionary<int, Challenge>();
        float cooldown, laneTime;
        int direction;
        bool depleted;
        public struct Pulse { public float Side, Travel; }
        public readonly List<Pulse> Pulses = new List<Pulse>(3);

        public AdventureRun(AdventureChapter chapter, int checkpoint, bool broadcast, int spacing)
        {
            Chapter = chapter;
            Passed = Mathf.Clamp(checkpoint, 0, chapter.Waves.Length - 1);
            Broadcast = chapter.IsFinal && broadcast;
            Spacing = spacing;
            Schedule(0);
        }

        void Schedule(float distance)
        {
            Fighting = Shield = depleted = false;
            Energy = Capacity;
            Health = Hull;
            Armor = Enemy.Armor;
            Lane = Enemy.Lane;
            Side = Lane * Course.Lane;
            direction = Lane == 1 ? -1 : 1;
            Gap = Enemy.Escape ? 8 : 19;
            AttackIn = Enemy.Escape ? 3.5f : 5;
            laneTime = 2.8f;
            cooldown = 0;
            int slot = Mathf.CeilToInt(distance / Spacing) + 1;
            FirstChange = slot * Spacing;
            foreach (var kind in Enemy.Approach) track.Add(slot++, kind);
            StartAt = Enemy.Approach.Length == 0 ? 18 : slot * Spacing + 12;
        }

        public Section SectionAt(Course course, int index)
        {
            if (!track.TryGetValue(index, out var kind)) kind = OpenTrail;
            uint variation = course.Hash(index, 73);
            int lane = (variation & 1) == 0 ? -1 : 1;
            int mask = 7 ^ (1 << (lane + 1));
            float gate = (index + .5f) * Spacing;
            float extent = kind == Hill || kind == Holes ? 12 : kind == Bend ? 9 : kind == Footbridge ? 3 : 1;
            return new Section(index, kind, mask, gate, gate + extent, variation);
        }

        void Win(Ride ride)
        {
            WinTime = ride.ActiveTime;
            WinPoint = ride.Course.Point(ride.Distance + (Enemy.Escape ? -Gap : Gap), Side, 1.2f);
            Passed++;
            Fighting = Shield = false;
            Pulses.Clear();
            if (Complete) ride.End("Fase concluída.");
            else Schedule(ride.Distance);
        }

        void Fire(Ride ride, float dt, bool fire)
        {
            cooldown -= dt;
            if (fire && cooldown <= 0 && Energy >= 1)
            {
                Energy -= 1;
                Shots++;
                cooldown = .32f;
                Pulses.Add(new Pulse { Side = ride.Side, Travel = .65f });
            }
            for (int i = Pulses.Count - 1; i >= 0; i--)
            {
                var pulse = Pulses[i];
                pulse.Travel += dt * 47;
                if (pulse.Travel < Gap && pulse.Travel < Range)
                {
                    Pulses[i] = pulse;
                    continue;
                }
                Pulses.RemoveAt(i);
                if (!Aligned(pulse.Side)) continue;
                Hits++;
                HitTime = ride.ActiveTime;
                if (--Armor == 0) return;
            }
        }

        public void Advance(Ride ride, float before, float dt, bool fire)
        {
            if (ride.Distance < StartAt) return;
            Fighting = true;
            float travel = ride.Distance - before;
            bool escaping = Enemy.Escape;
            float speed = Ride.SpeedFor(Cruise(ride.Comfort));
            // Cromo matches part of a sprint, giving his double attack time to arrive.
            if (escaping && Crossfire) speed = Mathf.Max(speed, ride.Speed - 1.35f);
            Gap += (travel - speed * dt) * (escaping ? 1 : -1);
            Gap = Mathf.Max(escaping ? 0 : 5, Gap);
            RivalSpeed = !escaping && Gap <= 5 ? Mathf.Max(ride.Speed, speed) : speed;
            if (escaping && Gap >= Freedom) { Win(ride); return; }
            if (escaping && Gap <= Caught) { ride.End("O rival alcançou sua bike. Acelere na fuga."); return; }
            if (!escaping && Gap >= Lost) { ride.End("O rival escapou. Pedale para encurtar a distância."); return; }

            laneTime -= dt;
            if (laneTime <= 0)
            {
                if (Mathf.Abs(Lane) == 1) direction = -Lane;
                Lane += direction;
                laneTime = 3.3f - Chapter.Number * .22f - ride.Difficulty * .14f;
                if (Enemy.Pilot == Rival.Faísca) laneTime *= .61f;
            }
            Side = Mathf.MoveTowards(Side, Lane * Course.Lane, dt * 4.8f);
            Energy = Mathf.Min(Capacity, Energy + travel * .19f);
            if (escaping)
            {
                if (Energy >= 2) depleted = false;
                Shield = fire && !depleted;
                if (Shield)
                {
                    Energy = Mathf.Max(0, Energy - dt * 3.6f);
                    if (Energy <= 0) depleted = true;
                }
            }
            else
            {
                Fire(ride, dt, fire);
                if (Armor == 0) { Win(ride); return; }
            }

            if (AttackIn > Warning && AttackIn - dt <= Warning) ThreatLane = ride.Lane;
            AttackIn -= dt;
            if (AttackIn > 0) return;
            if (InDanger(ride.Side))
            {
                if (Shield) Blocks++;
                else
                {
                    DamageTime = ride.ActiveTime;
                    if (--Health == 0) ride.End("Sua bike perdeu a blindagem. Saia da faixa vermelha.");
                }
            }
            AttackIn = 4.5f - Chapter.Number * .28f - ride.Difficulty * .18f;
            if (Enemy.Pilot == Rival.Ferrugem) AttackIn -= .57f;
        }
    }
}
