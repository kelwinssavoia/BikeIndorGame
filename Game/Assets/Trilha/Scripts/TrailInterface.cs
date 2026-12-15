using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        static readonly Color Ink = new Color32(22, 46, 43, 255), Pine = new Color32(32, 66, 59, 255), Cream = new Color32(248, 245, 222, 255), Mint = new Color32(179, 226, 172, 255), Sub = new Color32(188, 207, 190, 255), Orange = new Color32(255, 189, 113, 255);
        float W, H;
        int editBinding = -1, historyPage, profilePage;
        bool pressed, padBindings, showRank;
        string draft = "", historyCategory;
        Page profilesReturn;
        bool creatingProfile;
        int draftEmblem, draftBike, draftPaint;
        RiderCharacter draftCharacter;
        RiderKit draftKit;
        Font body, display;
        Texture2D mountainMark;
        GUIStyle textStyle, fieldStyle;
        bool uiReady;
        readonly string[] levels =
        {
            "Passeio",
            "Esporte",
            "Intenso"
        };
        readonly string[] avatars =
        {
            "Folha",
            "Sol",
            "Rio",
            "Serra"
        };
        readonly int[] avatarColors =
        {
            0x9AD99E,
            0xFFC679,
            0x70D4D2,
            0xC0B9E8
        };
        static string Meters(float d) => Mathf.FloorToInt(d).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + " m";
        static string Duration(float t) => $"{(int)t / 60:00}:{(int)t % 60:00}";
        void MenuInput()
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if (editBinding >= 0)
            {
                if (padBindings ? kb?.escapeKey.wasPressedThisFrame == true : gp?.buttonEast.wasPressedThisFrame == true)
                {
                    editBinding = -1;
                    return;
                }

                string binding = Controls.Capture(padBindings);
                if (binding != null)
                {
                    var bindings = padBindings ? P.pad : P.keys;
                    int other = Array.IndexOf(bindings, binding);
                    if (other >= 0)
                        bindings[other] = bindings[editBinding];
                    bindings[editBinding] = binding;
                    editBinding = -1;
                    records.Save();
                }

                return;
            }

            ReadMenuDirection(kb, gp);
            if (kb?.enterKey.wasPressedThisFrame == true || gp?.buttonSouth.wasPressedThisFrame == true)
                pressed = true;
            if (kb?.escapeKey.wasPressedThisFrame == true || gp?.buttonEast.wasPressedThisFrame == true || ((playing || page == Page.Neon || page == Page.Coast || page == Page.Breu) && Controls.Press(P, Command.Pause)))
            {
                pressed = false;
                if (page == Page.Breu) BackBreu();
                else if (page == Page.Coast && race != null)
                {
                    if (race.State == Stage.Paused) ResumeCoast();
                    else CoastMenu(race.Level);
                }
                else if (page == Page.Neon && !saved)
                    ResumeNeon();
                else if (playing && (ride.State == Stage.Paused || ride.State == Stage.Rest))
                    Resume();
                else if (page == Page.ProfileEditor) Go(Page.Profiles);
                else if (page == Page.Profiles) CloseProfiles();
                else if (page == Page.Controls)
                    Go(Page.Setup);
                else if (playing && ride.Story != null && ride.State == Stage.Finished)
                    OpenAdventureMap();
                else if (!playing || ride.State == Stage.Finished)
                    Go(Page.Home);
            }
        }

        void OnGUI()
        {
            if (records == null)
                return;
            if (!uiReady)
            {
                body = Font.CreateDynamicFontFromOSFont(new[] { "Avenir Next", "Helvetica Neue", "Arial" }, 22);
                display = Font.CreateDynamicFontFromOSFont(new[] { "DIN Condensed", "Arial Narrow", "Arial" }, 48);
                textStyle = new GUIStyle(GUI.skin.label)
                {
                    padding = new RectOffset(),
                    wordWrap = false,
                    clipping = TextClipping.Clip
                };
                fieldStyle = new GUIStyle(GUI.skin.textField)
                {
                    font = body,
                    fontSize = 21,
                    padding = new RectOffset(10, 6, 4, 4)
                };
                mountainMark = MakeMark();
                uiReady = true;
            }

            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            W = Screen.width / scale;
            H = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.depth = -5;
            BeginMenuLayout();
            if (page == Page.Breu)
                ScreenBreu();
            else if (page == Page.Neon)
                NeonScreen();
            else if (page == Page.Ride)
                RideScreen();
            else if (page == Page.Adventure)
                AdventureMap();
            else if (page == Page.Coast)
                CoastScreen();
            else if (page == Page.ProfileEditor)
                OutfitEditor();
            else if (page == Page.Home)
                Home();
            else
            {
                Box(0, 0, W, H, new Color(.045f, .10f, .085f, .60f));
                float x = (W - 760) / 2, y = (H - 650) / 2;
                Box(x, y, 760, 650, Ink);
                Box(x, y, 760, 4, Mint);
                if (page == Page.Music)
                    MusicMenu(x + 34, y + 26);
                else if (page == Page.Setup)
                    Setup(x + 34, y + 26);
                else if (page == Page.Profiles)
                    Profiles(x + 34, y + 26);
                else if (page == Page.Controls)
                    Bindings(x + 34, y + 26);
                else if (page == Page.History)
                    History(x + 34, y + 26);
            }

            EndMenuLayout();
            if ((!playing || ride.Story != null) && !string.IsNullOrEmpty(records.Notice))
                Txt(16, H - 32, W - 32, 27, records.Notice, 18, Orange);
            if (Event.current.type == EventType.Repaint)
            {
                editingText = page == Page.ProfileEditor && GUI.GetNameOfFocusedControl() == "nome";
                menuStep = 0;
                pressed = false;
            }
        }

        static void Box(float x, float y, float w, float h, Color c)
        {
            Color old = GUI.color;
            GUI.color = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Txt(float x, float y, float w, float h, string value, int size, Color c, bool bold = false, bool title = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            textStyle.font = title ? display : body;
            textStyle.fontSize = size;
            textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            textStyle.alignment = align;
            textStyle.normal.textColor = c;
            GUI.Label(new Rect(x, y, w, h), value, textStyle);
        }

        static Texture2D MakeMark()
        {
            var icon = new Texture2D(86, 52, TextureFormat.RGBA32, false);
            Vector2[] points =
            {
                new Vector2(4, 6),
                new Vector2(29, 44),
                new Vector2(47, 17),
                new Vector2(38, 13),
                new Vector2(59, 41),
                new Vector2(82, 6)
            };
            var pixels = new Color32[86 * 52];
            for (int y = 0; y < 52; y++)
                for (int x = 0; x < 86; x++)
                {
                    var pos = new Vector2(x, y);
                    float dist = 100;
                    for (int i = 0; i < 5; i++)
                    {
                        if (i == 2)
                            continue;
                        Vector2 a = points[i], v = points[i + 1] - a;
                        dist = Mathf.Min(dist, (pos - a - v * Mathf.Clamp01(Vector2.Dot(pos - a, v) / v.sqrMagnitude)).magnitude);
                    }

                    pixels[y * 86 + x] = new Color(1, 1, 1, Mathf.Clamp01(3.7f - dist));
                }

            icon.SetPixels32(pixels);
            icon.Apply();
            return icon;
        }

        void Mark(float x, float y, float s, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, 42 * s, 25 * s), mountainMark);
            GUI.color = old;
        }

        bool Btn(float x, float y, float w, float h, string label, bool primary = false)
        {
            var r = new Rect(x, y, w, h);
            int index = MenuButton(r, label);
            bool focus = index == selected;
            bool hover = r.Contains(Event.current.mousePosition);
            Color fill = focus ? Mint : hover ? new Color32(54, 91, 76, 255) : Pine;
            Box(x, y, w, h, fill);
            Txt(x + 14, y, w - 23, h, label, 21, focus ? Ink : primary ? Mint : Cream, primary);
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            bool activated = pressed && focus && Event.current.type == EventType.Repaint;
            if (clicked || activated)
            {
                if (clicked) menuColumn = null;
                pressed = false;
                selected = index;
                return true;
            }

            return false;
        }

        void Avatar(float x, float y, Profile p)
        {
            var color = Geometry.Paint(avatarColors[Mathf.Abs(p.avatar) % 4]);
            Box(x, y, 45, 45, color);
            Mark(x + 7, y + 14, .78f, Ink);
        }

        void Home()
        {
            float x = 44, mid = H * .5f;
            Box(0, 0, 455, H, new Color(.065f, .15f, .135f, .97f));
            Box(455, 0, 3, H, new Color(.72f, .90f, .69f, .76f));
            Mark(x, 37, 1, Mint);
            Txt(x + 54, 29, 320, 37, "CICLISMO INDOOR", 17, Mint, true);
            Txt(x, mid - 281, 399, 86, "PEDALAR", 79, Cream, false, true);
            Avatar(x, mid - 185, P);
            Txt(x + 61, mid - 192, 312, 30, P.name, 23, Cream, true);
            Txt(x + 61, mid - 163, 320, 26, P.usb ? "Sensor USB" : "Pedalada pelo scroll", 17, Sub);
            if (Btn(x, mid - 126, 367, 46, "Iniciar trilha   →", true))
                Begin();
            if (Btn(x, mid - 73, 367, 46, "Circuito Neon   ♫"))
                OpenMusicMenu();
            if (Btn(x, mid - 20, 367, 46, "Aventura   /   Rota Bruta"))
            {
                storySim = false;
                OpenAdventureMap();
            }
            Box(x + 359, mid - 20, 8, 46, Nitro);
            if (Btn(x, mid + 33, 367, 46, "Corrida   /   Costa do Farol"))
                OpenCoast();
            Box(x + 359, mid + 33, 8, 46, Ice);
            if (Btn(x, mid + 86, 367, 46, "Configurar trilha"))
                Go(Page.Setup);
            if (Btn(x, mid + 139, 367, 46, "Perfis e personalização"))
                OpenProfiles();

            if (Btn(x, mid + 192, 367, 46, "Histórico e ranking"))
            {
                showRank = false;
                Go(Page.History);
            }

            if (Btn(x, mid + 245, 367, 46, "História   /   BREU"))
                OpenBreu();
            Box(x + 359, mid + 245, 8, 46, Ember);
            Txt(x, H - 43, 375, 24, (P.free ? "Trilha livre" : "Desafio de recorde") + "   /   " + levels[P.difficulty], 17, Sub);
        }

        void Heading(float x, float y, string title, string sub)
        {
            Txt(x, y, 690, 56, title, 48, Cream, false, true);
            Txt(x, y + 52, 690, 32, sub, 19, Sub);
            Box(x, y + 92, 690, 1, Pine);
        }

        bool Row(float x, float y, string name, string value)
        {
            Txt(x, y, 315, 43, name, 21, Sub);
            return Btn(x + 310, y, 380, 43, value + "   ›");
        }

        // Click and confirm advance one value. Only a focused selector consumes
        // horizontal input, never an ordinary action such as "Editar comandos".
        int ChoiceRow(float x, float y, string name, string value)
        {
            if (Row(x, y, name, value)) return 1;
            if (Event.current.type != EventType.Repaint || buttonIndex - 1 != selected) return 0;
            int step = menuStep;
            menuStep = 0;
            return step;
        }

        void Setup(float x, float y)
        {
            Heading(x, y, "CONFIGURAR TRILHA", "Os ajustes ficam salvos neste perfil.");
            bool change = false;
            int step;
            if (ChoiceRow(x, y + 106, "Percurso", P.free ? "Trilha livre" : "Desafio de recorde") != 0)
            {
                P.free = !P.free;
                change = true;
            }

            if ((step = ChoiceRow(x, y + 157, "Dificuldade", levels[P.difficulty])) != 0)
            {
                P.difficulty = Cycle(P.difficulty, step, levels.Length);
                change = true;
            }

            if (ChoiceRow(x, y + 208, "Pedalada", P.usb ? "Sensor USB" : "Scroll do mouse") != 0)
            {
                P.usb = !P.usb;
                if (!P.usb)
                    usb.Dispose();
                change = true;
            }

            if ((step = ChoiceRow(x, y + 259, "Ritmo confortável", P.comfort + " ciclos/min")) != 0)
            {
                P.comfort = 30 + 5 * Cycle((P.comfort - 30) / 5, step, 15);
                change = true;
            }

            if ((step = ChoiceRow(x, y + 310, P.usb ? "Pulsos por ciclo" : "Passo do scroll", P.usb ? P.pulses.ToString() : P.sensitivity + " ciclos/min")) != 0)
            {
                if (P.usb)
                    P.pulses = Cycle(P.pulses - 1, step, 8) + 1;
                else
                    P.sensitivity = Cycle(P.sensitivity - 1, step, 10) + 1;
                change = true;
            }

            if (ChoiceRow(x, y + 361, "Som", P.muted ? "Desligado" : "Ligado") != 0)
            {
                P.muted = !P.muted;
                change = true;
            }

            if (Row(x, y + 412, "Teclado e controle", "Editar comandos"))
                Go(Page.Controls);
            if (P.free && (step = ChoiceRow(x, y + 461, "Ambiente inicial", TrailWeather.Names[Mathf.Clamp(P.firstRegion,0,4)])) != 0)
            {
                P.firstRegion = Cycle(P.firstRegion, step, TrailWeather.Names.Length);
                change = true;
            }
            if (change) records.Save();
            Txt(x, y + (P.free ? 506 : 464), 690, 32, P.usb ? (usb.Connected ? $"Sensor conectado   ·   {Rhythm:0} ciclos/min" : "Aguardando ESP32 por USB…") : "Scroll para cima acelera. Para baixo reduz o ritmo.", 20, Mint);
            if (Btn(x, y + 542, 208, 48, "Voltar"))
                Go(Page.Home);
            if ((!P.usb || usb.Connected) && Btn(x + 228, y + 542, 462, 48, "Iniciar tentativa   →", true))
                Begin();
        }

        void OpenProfiles()
        {
            profilesReturn = page;
            profilePage = records.Data.profiles.IndexOf(P) / 4;
            Go(Page.Profiles);
        }

        void CloseProfiles()
        {
            if (profilesReturn == Page.Music) OpenMusicMenu();
            else Go(Page.Home);
        }

        void SelectProfile(Profile profile)
        {
            if (P != profile && P.usb) usb.Dispose();
            records.Data.selected = profile.id;
            Controls.Prepare(profile);
            ApplyCharacter();
            records.Save();
        }

        void EditProfile(bool create)
        {
            creatingProfile = create;
            draftKit = create ? default : P.kit;
            draftBike = create ? 0 : RiderCatalog.Choice(P.bicycle);
            draftPaint = create ? 0 : RiderKit.Index(P.bikePaint);
            outfitView = 0;
            outfitDirty = true;
            draft = create ? "" : P.name;
            draftCharacter = create ? RiderCharacter.Davi : RiderCatalog.Resolve(P.character).Character;
            draftEmblem = create ? records.Data.profiles.Count % avatars.Length : Mathf.Clamp(P.avatar, 0, avatars.Length - 1);
            Go(Page.ProfileEditor);
        }

        void SaveProfile()
        {
            var profile = creatingProfile ? new Profile() : P;
            string name = draft.Trim();
            profile.name = name.Length > 0 ? name : creatingProfile ? $"Ciclista {records.Data.profiles.Count + 1}" : P.name;
            profile.avatar = draftEmblem;
            profile.character = draftCharacter;
            profile.kit = draftKit;
            profile.bicycle = draftBike;
            profile.bikePaint = draftPaint;
            if (creatingProfile) records.Data.profiles.Add(profile);
            SelectProfile(profile);
            profilePage = records.Data.profiles.IndexOf(profile) / 4;
            Go(Page.Profiles);
        }

        void Profiles(float x, float y)
        {
            Heading(x, y, "PERFIS LOCAIS", "Em uso   ·   " + P.name);
            int pages = Mathf.Max(1, (records.Data.profiles.Count + 3) / 4);
            profilePage = Mathf.Clamp(profilePage, 0, pages - 1);
            for (int i = 0; i < 4 && profilePage * 4 + i < records.Data.profiles.Count; i++)
            {
                var profile = records.Data.profiles[profilePage * 4 + i];
                float yy = y + 116 + i * 58;
                Avatar(x, yy, profile);
                var rider = RiderCatalog.Resolve(profile.character);
                string model = rider.Character + "   ·   " + RiderCatalog.Resolve(profile.character, profile.bicycle).Bike;
                if (Btn(x + 55, yy, 635, 45, $"{profile.name}   ·   {model}" + (P == profile ? "    •    Em uso" : ""), P == profile))
                    SelectProfile(profile);
            }

            if (pages > 1 && Btn(x, y + 352, 240, 42, $"Página {profilePage + 1} / {pages}   ›"))
                profilePage = (profilePage + 1) % pages;
            if (Btn(x, y + 432, 327, 52, "Personalizar ciclista")) EditProfile(false);
            if (Btn(x + 343, y + 432, 347, 52, "Criar perfil", true)) EditProfile(true);
            if (Btn(x, y + 542, 208, 48, "Voltar")) CloseProfiles();
        }

        void Bindings(float x, float y)
        {
            Heading(x, y, "COMANDOS", editBinding < 0 ? "Selecione uma ação para alterar o botão." : "Pressione o novo comando" + (padBindings ? " no controle. Esc cancela." : " no teclado."));
            if (Btn(x, y + 104, 330, 42, "Teclado", !padBindings))
            {
                padBindings = false;
                editBinding = -1;
            }

            if (Btn(x + 342, y + 104, 348, 42, "Controle", padBindings))
            {
                padBindings = true;
                editBinding = -1;
            }

            for (int i = 0; i < Controls.Keys.Length; i++)
                if (Row(x, y + 150 + i * 44, Controls.Labels[i], editBinding == i ? "Aguardando…" : Controls.Friendly((padBindings ? P.pad : P.keys)[i])))
                    editBinding = i;
            if (Btn(x, y + 552, 208, 48, "Voltar"))
                Go(Page.Setup);
            if (Btn(x + 228, y + 552, 462, 48, "Restaurar comandos padrão"))
            {
                P.keys = null;
                P.pad = null;
                Controls.Prepare(P);
                records.Save();
                editBinding = -1;
            }
        }

        void History(float x, float y)
        {
            Heading(x, y, "HISTÓRICO E RANKING", showRank ? "Melhor resultado de cada perfil na categoria selecionada." : "Tentativas deste perfil, da mais recente para a mais antiga.");
            if (Btn(x, y + 106, 338, 44, "Meu histórico", !showRank))
            {
                showRank = false;
                historyPage = 0;
            }

            if (Btn(x + 352, y + 106, 338, 44, "Ranking local", showRank))
            {
                showRank = true;
                historyPage = 0;
            }

            var all = records.Data.results.AsEnumerable().Reverse().ToList();
            var categories = all.GroupBy(r => r.Category).Select(g => g.First()).ToList();
            var cat = categories.FirstOrDefault(r => r.Category == historyCategory) ?? categories.FirstOrDefault();
            var rows = showRank && cat != null ? records.Ranking(cat.Category).ToList() : all.Where(r => r.profile == P.id).ToList();
            if (showRank && cat != null && Btn(x, y + 164, 690, 43, Mode(cat) + "   ›"))
            {
                historyCategory = categories[(categories.IndexOf(cat) + 1) % categories.Count].Category;
                historyPage = 0;
            }

            int pages = Mathf.Max(1, (rows.Count + 3) / 4);
            historyPage = Mathf.Clamp(historyPage, 0, pages - 1);
            if (rows.Count == 0)
                Txt(x, y + 240, 690, 54, "Conclua uma tentativa para registrar o resultado.", 22, Sub);
            for (int i = 0; i < 4 && historyPage * 4 + i < rows.Count; i++)
            {
                int n = historyPage * 4 + i;
                var r = rows[n];
                float yy = y + 215 + i * 66;
                var owner = records.Data.profiles.FirstOrDefault(p => p.id == r.profile);
                string title = showRank ? $"{n + 1}.   {owner?.name}" : Mode(r);
                Txt(x, yy, 510, 32, title, 22, Cream, true);
                Txt(x + 505, yy, 185, 32, r.IsRace ? RaceTime(r.seconds) : r.neon ? r.points.ToString("N0") + " pts" : Meters(r.meters), 25, Mint, true, false, TextAnchor.MiddleRight);
                DateTime.TryParse(r.ended, out var ended);
                string detail=r.IsRace ? $"{r.racePlace}º lugar   ·   Melhor volta {RaceTime(r.bestLap)}" : r.neon && (r.rules==PedalNotes.Rules || r.rules==AverageRhythm.Rules)
                    ? $"Multiplicador {1+r.stars}×   ·   {r.completedLaps} voltas completas"
                    : r.neon && r.rules==5
                    ? $"{r.stars}/6 estrelas   ·   {r.completedLaps} voltas completas   ·   {r.freeTurns} pedaladas livres"
                    : $"{r.cleared} desafios";
                Txt(x, yy + 31, 690, 24, $"{ended.ToLocalTime():dd/MM HH:mm}   ·   {Duration(r.seconds)}   ·   {detail}", 17, Sub);
                Box(x, yy + 60, 690, 1, Pine);
            }

            if (Btn(x, y + 542, 208, 48, "Voltar"))
                Go(Page.Home);
            if (pages > 1 && Btn(x + 230, y + 542, 460, 48, $"Página {historyPage + 1} de {pages}   ›"))
                historyPage = (historyPage + 1) % pages;
        }

        string Mode(Result r) => (r.IsRace ? "Farol · " + CoastRace.Title(r.difficulty, r.rules) : r.neon ? "Neon · "+(string.IsNullOrEmpty(r.musicTitle) ? "Boulevard" : r.musicTitle) : (r.free ? "Livre " + r.seed : "Desafio") + "   /   " + levels[r.difficulty]) + "   /   " + (r.usb ? "Sensor" : r.IsRace ? "Simulação" : r.neon && r.rules>=3 && r.rules!=AverageRhythm.Rules ? "Toque" : "Scroll") + "   /   v" + r.rules;
        void RideScreen()
        {
            if (ride.State == Stage.Finished)
            {
                if (!CrashShowing)
                {
                    if (ride.Story != null) AdventureResult();
                    else ResultScreen();
                }
                return;
            }
            if (ride.State == Stage.Paused || ride.State == Stage.Rest)
            {
                BreakScreen();
                return;
            }

            DangerFilter();
            DrawMirror();
            if (ride.Story != null) AdventureHud();
            CadenceMinimum();
        }

        void BreakScreen()
        {
            Box(0, 0, W, H, new Color(.05f, .1f, .09f, .56f));
            float x = (W - 540) / 2, y = (H - 342) / 2;
            Box(x, y, 540, 342, Ink);
            Box(x, y, 540, 4, Mint);
            Txt(x + 26, y + 20, 490, 62, ride.State == Stage.Rest ? "RECUPERAÇÃO" : "EM PAUSA", 49, Cream, false, true);
            Txt(x + 26, y + 83, 490, 43, ride.Reason, 19, Sub);
            if (!UsingUsb || usb.Connected)
            {
                if (Btn(x + 26, y + 137, 488, 51, "Preparar retomada   →", true))
                    Resume();
            }
            else
                Txt(x + 26, y + 137, 488, 51, "Reconecte o sensor USB para retomar.", 20, Orange);
            if (ride.State != Stage.Rest && Btn(x + 26, y + 198, 488, 48, "Entrar em recuperação"))
            {
                ride.Hold(true, "Recuperação solicitada");
            }

            if (Btn(x + 26, y + 260, 488, 48, ride.Story != null ? "Sair da fase" : "Encerrar e salvar tentativa"))
                Finish("Tentativa encerrada pelo ciclista.");
        }

        void ResultScreen()
        {
            if (latest == null)
                return;
            Box(0, 0, W, H, new Color(.06f, .12f, .10f, .62f));
            float x = (W - 600) / 2, y = (H - 478) / 2;
            Box(x, y, 600, 478, Ink);
            Box(x, y, 600, 4, Mint);
            Txt(x + 30, y + 21, 540, 30, latest.meters > previousBest ? "RECORDE PESSOAL" : "RESULTADO DA TENTATIVA", 18, Mint, true);
            Txt(x + 30, y + 54, 540, 92, Meters(latest.meters), 80, Cream, false, true);
            Txt(x + 30, y + 147, 540, 40, latest.reason, 23, Cream);
            int rank = records.Ranking(latest.Category).Count(r => r.profile != P.id && r.meters > latest.meters) + 1;
            Txt(x + 30, y + 207, 540, 31, $"Tempo ativo   {Duration(latest.seconds)}      /      Desafios   {latest.cleared}", 21, Sub);
            Txt(x + 30, y + 243, 540, 32, $"Posição da tentativa   {rank}º      /      Melhor anterior   {Meters(previousBest)}", 20, Sub);
            if (Btn(x + 30, y + 313, 540, 54, "Jogar novamente   →", true))
                Begin();
            if (Btn(x + 30, y + 382, 540, 49, "Voltar ao menu"))
                Go(Page.Home);
        }
    }
}
