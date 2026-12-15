using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        static readonly Color Asphalt = new Color32(21, 23, 31, 255), Steel = new Color32(50, 54, 65, 255),
            Nitro = new Color32(255, 194, 52, 255), Siren = new Color32(255, 83, 94, 255),
            Chalk = new Color32(238, 238, 228, 255), Fog = new Color32(188, 193, 205, 255);
        AdventureView combatView;
        bool storySim, broadcast;
        int chapterIndex;
        AdventureChapter Chapter => AdventureChapter.All[chapterIndex];
        AdventureProgress Progress => storySim ? (P.adventurePractice ??= new AdventureProgress()) : (P.adventure ??= new AdventureProgress());
        int Checkpoint => Progress.completed == chapterIndex ? Mathf.Clamp(Progress.checkpoint, 0, Chapter.Waves.Length - 1) : 0;
        string Binding(Command command) => Controls.Friendly(P.pad[(int)command]) + " / " + Controls.Friendly(P.keys[(int)command]);

        void OpenAdventureMap(int chapter = -1)
        {
            chapterIndex = chapter < 0 ? Progress.Latest : Mathf.Clamp(chapter, 0, Progress.Latest);
            broadcast = Progress.endings == 1;
            PreviewChapter();
            Go(Page.Adventure);
        }

        void PreviewChapter()
        {
            ride = new Ride(Chapter.Seed, P.difficulty, P.comfort, Chapter.Region, Chapter, Checkpoint, broadcast);
        }

        void StartChapter(int checkpoint)
        {
            if (chapterIndex > Progress.Latest || (!storySim && !usb.Connected))
            {
                OpenAdventureMap(chapterIndex);
                return;
            }
            StartRide(new Ride(Chapter.Seed, P.difficulty, P.comfort, Chapter.Region, Chapter, checkpoint, broadcast));
        }

        void SaveAdventure()
        {
            if (Progress.Record(ride.Story)) records.Save();
        }

        void Prose(float x, float y, float width, float height, string content, int size, Color color)
        {
            textStyle.wordWrap = true;
            Txt(x, y, width, height, content, size, color, false, false, TextAnchor.UpperLeft);
            textStyle.wordWrap = false;
        }

        void Stripes(float x, float y, int count)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(18, new Vector2(x, y));
            for (int i = 0; i < count; i++)
                Box(x + i * 13, y - i * 4.2f, 8, 22, Nitro);
            GUI.matrix = matrix;
        }

        bool RoadButton(float x, float y, float width, string label)
        {
            var rect = new Rect(x, y, width, 46);
            int index = MenuButton(rect, label);
            bool focus = selected == index;
            bool hover = rect.Contains(Event.current.mousePosition);
            Box(x, y, width, 46, focus ? Nitro : hover ? Pine : Steel);
            Txt(x + 16, y, width - 32, 46, label, 20, focus ? Asphalt : Chalk, true);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none) &&
                !(pressed && focus && Event.current.type == EventType.Repaint)) return false;
            pressed = false;
            selected = index;
            return true;
        }

        void AdventureMap()
        {
            float mid = (H - 720) * .5f, x = 45, y = mid + 37;
            Box(0, 0, 612, H, Asphalt);
            Box(612, 0, 4, H, Nitro);
            Stripes(x + 5, y + 3, 3);
            Txt(x + 51, y, 464, 28, $"MODO AVENTURA     /     {P.name.ToUpperInvariant()}", 16, Fog, true);
            Txt(x - 3, y + 27, 510, 98, "ROTA BRUTA", 92, Nitro, false, true);
            float rail = y + 141;
            for (int i = 0; i < AdventureChapter.All.Length; i++)
            {
                float xx = x + i * 107;
                bool current = i == chapterIndex, available = i <= Progress.Latest;
                var color = current ? Nitro : i < Progress.completed ? Ice : available ? Chalk : Steel;
                Box(xx, rail, 94, 4, color);
                Txt(xx, rail + 7, 94, 28, available ? $"Fase 0{i + 1}" : "—", 16, available ? color : Fog, true);
                if (available && GUI.Button(new Rect(xx, rail - 5, 95, 42), GUIContent.none, GUIStyle.none))
                {
                    chapterIndex = i;
                    PreviewChapter();
                    selected = 0;
                    return;
                }
            }

            Txt(x, y + 189, 528, 58, Chapter.Title.ToUpperInvariant(), 48, Chalk, false, true);
            Prose(x, y + 248, 520, 128, Chapter.Brief, 20, Chalk);
            float bottom = mid + 413;
            string source = storySim ? "TREINO   /   Scroll ou Page Up e Page Down" :
                usb.Connected ? $"SENSOR USB   /   {Rhythm:0} RPM" : "SENSOR USB   /   Aguardando conexão";
            Txt(x, bottom, 520, 30, source, 18, storySim || usb.Connected ? Ice : Nitro, true);
            string start = Checkpoint > 0 ? $"Continuar no confronto {Checkpoint + 1}" :
                chapterIndex < Progress.completed ? "Rejogar fase" : "Iniciar fase";
            bool ready = storySim || usb.Connected;
            if (ready && RoadButton(x, bottom + 40, 520, start + "    →"))
            {
                StartChapter(Checkpoint);
                return;
            }
            if (!ready)
                Txt(x, bottom + 38, 520, 49, "Conecte a bike ou escolha o treino abaixo.", 20, Chalk);
            if (RoadButton(x, bottom + 94, 520, storySim ? "Usar o sensor USB" : "Treinar sem sensor   /   scroll"))
            {
                storySim = !storySim;
                if (storySim) usb.Dispose();
                OpenAdventureMap();
                return;
            }
            if (Progress.Latest > 0 && RoadButton(x, bottom + 148, 250, "Mudar fase   ›"))
            {
                chapterIndex = (chapterIndex + 1) % (Progress.Latest + 1);
                PreviewChapter();
                return;
            }
            if (Chapter.IsFinal && RoadButton(x + 260, bottom + 148, 260, broadcast ? "Plano   /   Antena   ›" : "Plano   /   Prêmio   ›"))
                broadcast = !broadcast;
            if (RoadButton(x, bottom + 202, 520, "Menu principal")) Go(Page.Home);

            float right = W - 590;
            Box(right, mid + 480, 548, 181, new Color(.056f, .065f, .092f, .93f));
            Box(right, mid + 480, 548, 4, Nitro);
            Txt(right + 22, mid + 495, 510, 29, Chapter.IsFinal ?
                (broadcast ? "ANTENA   /   FUJA COM A GRAVAÇÃO" : "PRÊMIO   /   ENFRENTE CROMO") :
                $"{Chapter.Waves.Length} CONFRONTOS    /    {TrailWeather.Names[Chapter.Region].ToUpperInvariant()}", 18, Nitro, true);
            string key = Binding(Command.Pulse);
            Prose(right + 22, mid + 536, 510, 92,
                $"Persiga o rival, alinhe a bike e segure {key} para atirar. Na fuga, segure {key} para se proteger. Pedale para recarregar.", 20, Chalk);
            string foot = Chapter.IsFinal ? $"{(Progress.endings & 1) + ((Progress.endings >> 1) & 1)} / 2 finais" : levels[P.difficulty];
            Txt(right + 22, mid + 620, 502, 30, foot + "     /     " + P.comfort + " RPM de conforto     /     " +
                (storySim ? "Progresso de treino" : "Campanha USB"), 16, Fog);
        }

        void AdventureResult()
        {
            var battle = ride.Story;
            bool won = battle.Complete;
            bool final = won && Chapter.IsFinal;
            Box(0, 0, W, H, new Color(.035f, .04f, .08f, .57f));
            float x = (W - 728) / 2, y = (H - 504) / 2;
            Box(x, y, 728, 504, Asphalt);
            Box(x, y, 728, 5, won ? Nitro : Siren);
            x += 35;
            string label = final ? (broadcast ? "FINAL   /   SINAL ABERTO" : "FINAL   /   TRINTA DIAS") :
                won ? "FASE CONCLUÍDA" : "CORRIDA INTERROMPIDA";
            Txt(x, y + 25, 660, 30, $"ROTA BRUTA    /    {label}", 18, won ? Nitro : Siren, true);
            Txt(x, y + 62, 660, 66, Chapter.Title.ToUpperInvariant(), 57, Chalk, false, true);
            string story = broadcast && final ? AdventureChapter.BroadcastEnding : Chapter.Reveal;
            string hint = battle.Enemy.Escape ? $"Abra {AdventureRun.Freedom} m de vantagem e use {Binding(Command.Pulse)} para bloquear os disparos." :
                $"Aproxime-se a {AdventureRun.Range} m, alinhe a bike e segure {Binding(Command.Pulse)} para disparar.";
            Prose(x, y + 141, 656, 152, won ? story : ride.Reason + "\n\n" + hint, 22, Chalk);
            Txt(x, y + 295, 660, 33, $"{Meters(ride.Distance)}    /    {Duration(ride.ActiveTime)}    /    Acertos   {battle.Hits}    /    Bloqueios   {battle.Blocks}", 18, Fog);
            string next = final ? "Explorar o outro final" : won ? "Próxima fase" : $"Tentar de novo   /   Confronto {battle.Passed + 1}";
            if (RoadButton(x, y + 346, 658, next + "    →"))
            {
                if (final)
                {
                    bool alternate = !broadcast;
                    OpenAdventureMap(chapterIndex);
                    broadcast = alternate;
                }
                else if (won) OpenAdventureMap(chapterIndex + 1);
                else StartChapter(battle.Passed);
                return;
            }
            if (RoadButton(x, y + 402, 658, "Voltar às fases")) OpenAdventureMap();
        }

        void AdventureHud()
        {
            var duel = ride.Story;
            var rival = duel.Enemy;
            bool escape = rival.Escape;
            float right = W - 378;
            var panel = new Color(.052f, .054f, .09f, .92f);
            Box(22, 19, 349, 92, panel);
            Box(22, 19, 5, 92, Nitro);
            Txt(41, 25, 322, 27, $"FASE 0{Chapter.Number}    /    {duel.Passed + 1} DE {Chapter.Waves.Length}    /    " + (storySim ? "TREINO" : "USB"), 15, Fog, true);
            Txt(41, 48, 325, 42, (escape ? "FUJA DE " : "PERSIGA ") + rival.Pilot.ToString().ToUpperInvariant(), 36, Chalk, false, true);
            for (int i = 0; i < AdventureRun.Hull; i++)
                Box(42 + 103 * i, 92, 96, 7, i < duel.Health ? Siren : Steel);
            Box(right, 19, 355, 92, panel);
            Txt(right + 16, 23, 327, 31, (escape ? "ESCUDO" : "DISPARO") + "    /    " + Binding(Command.Pulse), 18, duel.Shield ? Ice : Chalk, true);
            for (int i = 0; i < AdventureRun.Capacity; i++)
            {
                Box(right + 17 + i * 54, 60, 49, 10, Steel);
                Box(right + 17 + i * 54, 60, 49 * Mathf.Clamp01(duel.Energy - i), 10, Ice);
            }
            string gap = escape ? $"Vantagem   {duel.Gap:0.0} / {AdventureRun.Freedom} m" :
                $"Distância   {duel.Gap:0} m    /    Escudo   {duel.Armor}";
            Txt(right + 16, 74, 331, 31, duel.Fighting ? gap : $"Confronto em {Mathf.CeilToInt(duel.StartAt - ride.Distance)} m", 18, Fog, true);

            if (ride.State == Stage.Ready)
            {
                Box(W / 2 - 110, H * .26f, 220, 84, panel);
                Txt(W / 2 - 110, H * .26f, 220, 84, $"PEDALE   {Mathf.CeilToInt(ride.Countdown)}", 46, Nitro, false, true, TextAnchor.MiddleCenter);
            }
            if (duel.Fighting && !escape && combatView != null)
            {
                var point = cam.WorldToViewportPoint(combatView.Target);
                float x = Mathf.Clamp(point.x * W, 90, W - 90);
                float y = Mathf.Clamp((1 - point.y) * H - 32, 117, H - 180);
                Color tint = duel.Aligned(ride.Side) ? Ice : Siren;
                Box(x - 69, y, 138, 30, panel);
                Box(x - 69, y + 30, 138 * duel.Armor / rival.Armor, 5, tint);
                Txt(x - 69, y, 138, 30, rival.Pilot.ToString().ToUpperInvariant(), 16, tint, true, false, TextAnchor.MiddleCenter);
            }
            string action = rival.Radio;
            var color = Chalk;
            if (duel.Fighting)
            {
                bool danger = duel.InDanger(ride.Side);
                bool closing = Rhythm <= duel.Cruise(ride.Comfort);
                if (danger)
                {
                    color = duel.Shield ? Ice : Siren;
                    action = duel.Shield ? "Escudo ativo" : escape ? "Mude de faixa ou segure " + Binding(Command.Pulse) :
                        duel.Crossfire ? (duel.SafeLane < 0 ? "Ataque duplo! Vá para a esquerda" : "Ataque duplo! Vá para a direita") :
                        "Ataque! Saia da faixa vermelha";
                }
                else if (escape)
                    action = closing ? $"Acelere! Passe de {duel.Cruise(ride.Comfort)} RPM" : "Abra 17 m de vantagem";
                else if (duel.Gap > AdventureRun.Range)
                    action = $"Passe de {duel.Cruise(ride.Comfort)} RPM para chegar a 16 m";
                else if (!duel.Aligned(ride.Side))
                    action = duel.Side < ride.Side ? "←   Alinhe pela esquerda" : "Alinhe pela direita   →";
                else
                {
                    color = Ice;
                    action = duel.Energy < 1 ? "Pedale para recarregar" : "Na mira! Segure " + Binding(Command.Pulse);
                }
            }
            else if (ride.ActiveTime - duel.WinTime < 2)
            {
                action = "Confronto vencido   /   Blindagem restaurada";
                color = Nitro;
            }
            else if (ride.State == Stage.Riding)
            {
                var s = ride.Course.Ahead(ride.Distance);
                if (s.Kind == Challenge.OpenTrail) s = ride.Course.At(s.Index + 1);
                if (s.Gate - ride.Distance < 31)
                {
                    switch (s.Kind)
                    {
                        case Challenge.Holes:
                        case Challenge.Hill: action = s.SafeLane < 0 ? "←   Passe pela esquerda" : "Passe pela direita   →"; break;
                        case Challenge.Bend: action = "Freie até 24 km/h   /   " + Binding(Command.Brake); break;
                        case Challenge.Log: action = "Pule o tronco   /   " + Binding(Command.Jump); break;
                        case Challenge.Footbridge: action = "Abaixe-se   /   " + Binding(Command.Duck); break;
                    }
                }
            }
            float width = duel.Fighting ? 476 : 780;
            Box((W - width) / 2, H - 118, width, 43, panel);
            Txt((W - width) / 2 + 5, H - 118, width - 10, 43, action, 19, color, true, false, TextAnchor.MiddleCenter);
            if (ride.ActiveTime - duel.DamageTime < .24f)
            {
                Box(0, 0, W, 8, Siren);
                Box(0, H - 8, W, 8, Siren);
            }
        }
    }
}
