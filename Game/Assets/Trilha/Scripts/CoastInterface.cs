using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        static readonly Color Marine = new Color32(9, 32, 48, 255), Tide = new Color32(25, 65, 82, 255),
            Foam = new Color32(230, 248, 245, 255), Spray = new Color32(168, 202, 212, 255),
            Glass = new Color32(7, 29, 44, 226), Sun = new Color32(255, 206, 81, 255);
        readonly Rect[] nameTags = new Rect[5];
        const TextAnchor Center = TextAnchor.MiddleCenter, Right = TextAnchor.MiddleRight;

        static string RaceTime(float seconds)
        {
            int t = Mathf.RoundToInt(seconds * 100);
            return $"{t / 6000:00}:{t / 100 % 60:00},{t % 100:00}";
        }

        Vector2 ChartPoint(Vector3 p)
        {
            var extent = coast.Max - coast.Min;
            return Vector2.one * .5f + (new Vector2(p.x, p.z) - (coast.Min + coast.Max) * .5f) *
                (.84f / Mathf.Max(extent.x, extent.y));
        }

        void CreateCoastChart()
        {
            const int size = 420;
            coastChart = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];
            for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < coast.Length * 2; i++)
            {
                Vector2 p = ChartPoint(coast.Point(i * .5f)) * size;
                int radius = layer == 0 ? 10 : 5;
                for (int x = (int)p.x - radius; x <= p.x + radius; x++)
                for (int y = (int)p.y - radius; y <= p.y + radius; y++)
                    if ((new Vector2(x, y) - p).sqrMagnitude < radius * radius)
                        pixels[y * size + x] = layer == 0 ? Marine : Foam;
            }
            coastChart.SetPixels32(pixels);
            coastChart.Apply(true, true);
            coastDot = new Texture2D(40, 40, TextureFormat.RGBA32, true);
            for (int x = 0; x < 40; x++)
            for (int y = 0; y < 40; y++)
                coastDot.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(19.5f - new Vector2(x-19.5f,y-19.5f).magnitude)));
            coastDot.Apply(true, true);
        }

        void Dot(float x, float y, float radius, Color tint)
        {
            var old = GUI.color;
            GUI.color = QualitySettings.activeColorSpace == ColorSpace.Linear ? tint.linear : tint;
            GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2), coastDot);
            GUI.color = old;
        }

        void DrawChart(float x, float y, float size)
        {
            GUI.DrawTexture(new Rect(x,y,size,size), coastChart);
            Vector2 Map(float s, float offset)
            {
                var p = ChartPoint(coast.Point(s, offset));
                return new Vector2(x+p.x*size, y+(1-p.y)*size);
            }
            var start = Map(0,0);
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 2; j++)
                Box(start.x - 8 + i*4, start.y - 4 + j*4, 4, 4, (i+j)%2==0 ? Marine : Foam);
            if (race == null) return;
            for (int i = race.Field.Length - 1; i >= 0; i--)
            {
                var b = race.Field[i];
                if (b.Finish > 0 && i != 0) continue;
                var pos = Map(b.Distance, b.Side);
                Dot(pos.x, pos.y, i == 0 ? 10 : 7, Marine);
                Dot(pos.x, pos.y, i == 0 ? 7.8f : 5.2f, i == 0 ? Ice : Sun);
            }
        }

        bool CoastButton(float x, float y, float w, string label)
        {
            var rect = new Rect(x,y,w,47);
            int index = MenuButton(rect, label);
            bool focus = selected == index;
            Box(x,y,w,47,focus ? Ice : rect.Contains(Event.current.mousePosition) ? new Color32(40,94,110,255) : Tide);
            Txt(x+16,y,w-28,47,label,20,focus ? Marine : Foam,true);
            if (!GUI.Button(rect,GUIContent.none,GUIStyle.none) &&
                !(pressed && focus && Event.current.type == EventType.Repaint)) return false;
            pressed = false;
            selected = index;
            return true;
        }

        void CoastScreen()
        {
            if (race == null) CoastSelection();
            else if (race.State == Stage.Paused) CoastBreak();
            else if (race.State == Stage.Finished) CoastFinish();
            else if (Event.current.type == EventType.Repaint) CoastHud();
        }

        static string Objective(int level) => CoastRace.Goal(level) switch
        {
            3 => "Termine entre os três primeiros",
            2 => "Termine em 1º ou 2º lugar",
            _ => "Vença a corrida"
        };

        void CoastSelection()
        {
            float x = 43, y = (H - 720)*.5f;
            Box(0,0,533,H,Marine);
            Box(533,0,4,H,Ice);
            Mark(x,y+37,1,Ice);
            Txt(x+54,y+31,432,36,"CORRIDA    /    " + P.name.ToUpperInvariant(),17,Spray,true);
            Txt(x-3,y+75,478,90,"COSTA DO FAROL",62,Foam,false,true);
            Txt(x,y+167,299,28,"RITMO MÉDIO DOS RIVAIS",16,Spray,true);
            Txt(x+298,y+167,149,28,"←   Nível   →",17,Ice,true,false,Right);
            if (menuStep != 0 && Event.current.type == EventType.Repaint)
                SelectCoastLevel(Cycle(coastLevel, menuStep, CoastRace.LevelCount));
            float width = (447 + 6f) / CoastRace.LevelCount - 6;
            for (int i=0; i<CoastRace.LevelCount; i++)
            {
                float xx = x + i*(width+6);
                var rect = new Rect(xx,y+205,width,66);
                bool current = i == coastLevel;
                Box(xx,rect.y,width,66,current ? Ice : rect.Contains(Event.current.mousePosition) ? new Color32(40,94,110,255) : Tide);
                Txt(xx,y+210,width,28,CoastRace.Title(i),17,current ? Marine : Foam,true,false,Center);
                Txt(xx,y+237,width,27,$"{CoastRace.Pace(i)} RPM",14,current ? Marine : Spray,true,false,Center);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none)) SelectCoastLevel(i);
            }
            int laps = coastLevel+1;
            Txt(x,y+289,460,43,$"{laps} VOLTA{(laps==1 ? "" : "S")}    /    {Meters(laps*coast.Length)}    /    5 RIVAIS",30,Foam,false,true);
            Txt(x,y+333,459,32,Objective(coastLevel),22,Sun,true);
            Txt(x,y+370,450,27,"Seu melhor tempo    " + (coastBest>0 ? RaceTime(coastBest) : "—"),18,Spray);
            string source = coastUsb ? usb.Connected ? $"Sensor USB   /   {Rhythm:0} RPM" : "Sensor USB   /   Aguardando conexão" :
                SimTrigger ? "Simulação   /   RT, scroll ou Page Up e Page Down" : "Simulação   /   Scroll ou Page Up e Page Down";
            Txt(x,y+438,464,28,source,17,Ice,true);
            if (!coastUsb || usb.Connected)
            {
                if (CoastButton(x,y+484,447,"Largar   →")) { StartCoast(); return; }
            }
            else Txt(x,y+484,450,47,"Conecte a bike ou escolha a simulação.",20,Sun);
            if (CoastButton(x,y+547,447,coastUsb ? "Usar pedalada simulada" : "Usar sensor USB"))
            {
                coastUsb = !coastUsb;
                if (!coastUsb) usb.Dispose();
                CoastMenu(coastLevel);
                return;
            }
            if (CoastButton(x,y+610,447,"Menu principal")) Go(Page.Home);

            float mx = W - 264;
            Box(mx,y+33,230,230,Glass);
            DrawChart(mx,y+33,230);
            Txt(mx+22,y+109,138,30,Meters(coast.Length),21,Ice,true,false,Center);
            float bx = W - 633;
            Box(bx,y+515,599,142,Glass);
            Box(bx,y+515,5,142,Sun);
            Txt(bx+23,y+529,550,34,"DIREÇÃO LIVRE",24,Sun,true);
            Txt(bx+23,y+569,565,29,$"Vire com o analógico esquerdo ou {Controls.Friendly(P.keys[0])} e {Controls.Friendly(P.keys[1])}. Freie com {Binding(Command.Brake)}.",18,Foam);
            Txt(bx+23,y+605,557,29,"Pegue o vácuo atrás de um rival e saia de lado para passar.",18,Foam);
        }

        void CoastBreak()
        {
            Box(0,0,W,H,new Color(.02f,.06f,.1f,.52f));
            float x = (W-536)/2, y = (H-312)/2;
            Box(x,y,536,312,Marine);
            Box(x,y,536,4,Ice);
            Txt(x+30,y+30,475,65,"CORRIDA EM PAUSA",48,Foam,false,true);
            Txt(x+30,y+98,478,32,race.Reason,19,Spray);
            // Keep the same focus while the sensor reconnects. Otherwise the
            // only remaining button, Abandonar, keeps focus after reconnection.
            bool ready = !coastUsb || usb.Connected;
            string resume = ready ? "Retomar a corrida   →" : "Reconecte o sensor USB para retomar.";
            if (CoastButton(x+30,y+154,476,resume) && ready) { ResumeCoast(); return; }
            if (CoastButton(x+30,y+215,476,"Abandonar e voltar aos níveis")) CoastMenu(race.Level);
        }

        void CoastFinish()
        {
            Box(0,0,W,H,new Color(.02f,.06f,.1f,.52f));
            float x=(W-652)/2, y=(H-600)/2;
            Box(x,y,652,600,Marine);
            Box(x,y,652,5,race.Qualified ? Ice : Sun);
            x+=32;
            bool next = race.Qualified && race.Level < CoastRace.LevelCount-1;
            bool record = coastBest == 0 || race.Clock < coastBest;
            Txt(x,y+24,590,29,$"COSTA DO FAROL    /    {CoastRace.Title(race.Level).ToUpperInvariant()}    /    " + (record ? "RECORDE PESSOAL" : "CHEGADA"),17,Ice,true);
            Txt(x,y+60,276,71,$"{race.Player.Place}º LUGAR",60,Foam,false,true);
            Txt(x+273,y+60,315,71,RaceTime(race.Clock),60,Foam,false,true,Right);
            Txt(x,y+131,590,34,next ? $"Meta cumprida! Próximo nível   ·   {CoastRace.Title(race.Level+1)}" :
                race.Qualified ? "Campeão da Costa do Farol" : Objective(race.Level),21,Sun,true);
            Txt(x,y+168,590,31,$"Melhor volta   {RaceTime(race.BestLap)}     /     {Meters(race.Total)}     /     Pausas   {race.Pauses}",18,Spray);
            for (int i=1; i<=race.Field.Length; i++)
            foreach (var b in race.Field)
            {
                if (b.Place != i) continue;
                float yy=y+174+i*38;
                bool self = b == race.Player;
                if (self) Box(x,yy,588,36,Tide);
                Txt(x+10,yy,308,36,$"{i}º      " + (self ? P.name : b.Name),19,self ? Ice : Foam,true);
                Txt(x+324,yy,252,36,b.Finish>0 ? RaceTime(b.Finish) : "Faltam " + Meters(Mathf.Ceil(race.Total-b.Distance)),18,self ? Ice : Spray,false,false,Right);
            }
            if (CoastButton(x,y+463,588,next ? "Próximo nível   →" : "Correr novamente   →"))
            {
                int level = race.Level;
                CoastMenu(next ? level+1 : level);
                if (!next) StartCoast();
                return;
            }
            if (CoastButton(x,y+520,588,"Voltar aos níveis")) CoastMenu(race.Level);
        }

        void CoastHud()
        {
            var b = race.Player;
            float mid = W*.5f, d = Mathf.Repeat(b.Distance,coast.Length);
            Box(23,22,241,91,Glass);
            Box(23,22,6,91,Ice);
            Txt(44,28,88,73,$"{b.Place}º",64,Foam,false,true);
            Txt(115,37,147,27,$"DE {race.Field.Length}   /   {CoastRace.Title(race.Level).ToUpperInvariant()}",15,Spray,true);
            Txt(115,62,147,37,$"VOLTA  {race.Lap}/{race.Laps}",28,Ice,false,true);
            Box(23,108,241*Mathf.Clamp01(d/coast.Length),5,Ice);
            Box(mid-117,22,234,70,Glass);
            Txt(mid-117,23,234,42,RaceTime(race.Clock),34,Foam,false,true,Center);
            Txt(mid-117,59,234,25,$"{Meters(Mathf.Ceil(race.Total-b.Distance))} ATÉ A CHEGADA",14,Spray,true,false,Center);
            Box(W-244,22,221,246,Glass);
            DrawChart(W-241,23,215);
            Dot(W-212,242,5,Ice);
            Txt(W-201,228,69,28,"VOCÊ",14,Foam,true);
            Dot(W-125,242,5,Sun);
            Txt(W-113,228,83,28,"RIVAIS",14,Foam,true);

            Box(23,H-117,233,94,Glass);
            Txt(41,H-113,116,68,(b.Speed*3.6f).ToString("0"),62,Foam,false,true);
            Txt(42,H-60,102,32,"KM/H",17,Spray,true);
            Box(139,H-98,1,56,Tide);
            Txt(157,H-106,88,53,b.Rpm.ToString("0"),45,Ice,false,true);
            Txt(158,H-60,87,32,"RPM",17,Spray,true);
            if (race.State == Stage.Ready)
            {
                Box(mid-93,123,186,97,Glass);
                Txt(mid-93,130,186,28,coastUsb ? "PEDALE" : SimTrigger ? "RT  /  SCROLL" : "SCROLL",16,Ice,true,false,Center);
                Txt(mid-93,155,186,61,Mathf.CeilToInt(race.Countdown).ToString(),54,Sun,false,true,Center);
                return;
            }

            Proximity();
            bool leading = b.Place == 1;
            foreach (var other in race.Field)
            {
                if (other.Place != (leading ? 2 : b.Place-1)) continue;
                float gap = Mathf.Abs(b.Distance-other.Distance);
                string label = other.Finish > 0 ? $"{other.Name} já chegou" : gap > 14 ?
                    $"{other.Name}    {gap:0} m " + (leading ? "atrás" : "à frente") :
                    CoastRace.Goal(race.Level) switch
                    {
                        3 => "META    /    PÓDIO",
                        2 => "META    /    1º OU 2º",
                        _ => "META    /    VITÓRIA"
                    };
                Box(23,117,241,34,Glass);
                Txt(33,117,221,34,label,16,Foam,true,false,Center);
            }
            string hint = b.OnShoulder ? "ACOSTAMENTO   /   Volte ao asfalto" : b.Braking ? "FREANDO" :
                b.Rpm < 1 ? coastUsb ? "PEDALE" : SimTrigger ? "PEDALE   /   RT, scroll ou Page Up" : "PEDALE   /   Scroll ou Page Up" :
                b.Drafting ? "VÁCUO   +8%" : race.Lap > 1 && race.Clock-race.LapStart < 3 ?
                (race.Lap == race.Laps ? "ÚLTIMA VOLTA" : $"VOLTA {race.Lap}") : "";
            if (hint.Length > 0)
            {
                float width = hint.Length > 16 ? 390 : 200;
                Box(mid-width*.5f,H-77,width,42,Glass);
                Txt(mid-width*.5f,H-77,width,42,hint,19,b.OnShoulder ? Sun : Ice,true,false,Center);
            }
            float turn = coast.Bend(b.Distance+Mathf.Max(10,b.Speed*1.5f));
            if (Mathf.Abs(turn) > .024f)
            {
                Box(W-272,H-77,249,42,Glass);
                Txt(W-272,H-77,249,42,turn > 0 ? "CURVA À DIREITA   →" : "←   CURVA À ESQUERDA",17,Sun,true,false,Center);
            }
        }

        void Proximity()
        {
            var player = race.Player;
            int tags = 0;
            RaceBike left = null, right = null;
            float dl = 14, dr = 14;
            foreach (var b in race.Field)
            {
                if (b == player || b.Finish > 0) continue;
                float gap = coast.Gap(player.Distance,b.Distance), dx = b.Side-player.Side;
                float distance = Mathf.Sqrt(gap*gap+dx*dx);
                if (distance > 32) continue;
                var pos = cam.WorldToViewportPoint(coast.Point(b.Distance,b.Side,2.24f));
                if (gap < .8f || pos.x < .07f || pos.x > .93f)
                {
                    if (dx < 0 && distance < dl) { left = b; dl = distance; }
                    if (dx >= 0 && distance < dr) { right = b; dr = distance; }
                    continue;
                }
                var tag = new Rect(pos.x*W-57, (1-pos.y)*H-45, 114, 27);
                if (tag.xMax > W-248 && tag.yMin < 272) tag.x = W-380;
                for (int j=0; j<tags; j++)
                    if (tag.Overlaps(nameTags[j]))
                    {
                        tag.y = nameTags[j].y-32;
                        j = -1;
                    }
                if (tag.y < 114 || tag.x < 268 && tag.y < 154) continue;
                nameTags[tags++] = tag;
                Box(tag.x,tag.y,tag.width,tag.height,Glass);
                Box(tag.x,tag.y,5,tag.height,RiderKit.Swatch(b.Dye));
                Txt(tag.x,tag.y,tag.width,tag.height,$"{b.Name}   {distance:0} m",16,Foam,true,false,Center);
                Dot(tag.center.x,tag.yMax+4,3,RiderKit.Swatch(b.Dye));
            }
            void Flank(RaceBike other, float distance, bool isLeft)
            {
                if (other == null) return;
                float x = isLeft ? 23 : W-213, y = H*.62f;
                Color color = distance < 3.3f ? Siren : Sun;
                bool behind = coast.Gap(player.Distance,other.Distance) < -1;
                Box(x,y,190,64,Glass);
                Box(isLeft ? x : x+185,y,5,64,color);
                Txt(x+14,y+6,162,24,behind ? "ATRÁS" : isLeft ? "À ESQUERDA" : "À DIREITA",15,color,true,false,Center);
                Txt(x+14,y+28,162,30,$"{other.Name}   {distance:0.0} m",18,Foam,true,false,Center);
            }
            Flank(left,dl,true);
            Flank(right,dr,false);
        }
    }
}
