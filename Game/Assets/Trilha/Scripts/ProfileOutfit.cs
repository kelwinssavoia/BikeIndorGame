using System.Linq;
using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        GameObject outfitStage;
        RenderTexture outfitImage;
        Material outfitDisplay;
        Camera outfitCamera;
        readonly Cyclist[] fittingRiders = new Cyclist[RiderCatalog.All.Length];
        Cyclist fitting;
        bool outfitDirty;
        int outfitView, lastStepper;
        static readonly string[] Views = { "Conjunto", "Lateral", "Costas", "Rosto" };
        static readonly Vector3[] Angles = {
            new(3.2f, .58f, 2.35f), new(3.8f, .16f, 0), new(1.75f, .62f, -3.4f), new(.85f, .08f, 2.2f)
        };

        void LateUpdate()
        {
            if (page != Page.ProfileEditor || !outfitDirty) return;
            if (!outfitStage)
            {
                outfitStage = new GameObject("Provador");
                outfitStage.transform.SetParent(transform, false);
                outfitStage.transform.position = new Vector3(350, 0, 500);
                outfitStage.transform.rotation = Quaternion.Euler(0, 160, 0);
                outfitCamera = new GameObject("Câmera do provador").AddComponent<Camera>();
                outfitCamera.transform.SetParent(outfitStage.transform, false);
                outfitCamera.enabled = false;
                outfitCamera.orthographic = true;
                outfitCamera.nearClipPlane = .05f;
                outfitCamera.farClipPlane = 7;
                outfitCamera.clearFlags = CameraClearFlags.SolidColor;
                outfitCamera.backgroundColor = new Color32(58, 83, 80, 0);
                outfitCamera.allowHDR = false;
                outfitImage = new RenderTexture(1040, 976, 24, RenderTextureFormat.ARGB32);
                outfitCamera.targetTexture = outfitImage;
                outfitDisplay = new Material(Resources.Load<Shader>("OutfitDisplay"));
            }

            var stage = outfitStage.transform;
            outfitStage.SetActive(true);
            int index = RiderCatalog.Index(draftCharacter);
            fitting?.Hide();
            fitting = fittingRiders[index] ??= new Cyclist(stage, draftCharacter, draftBike, draftPaint);
            fitting.Restore();
            fitting.SetBike(draftBike, draftPaint);
            fitting.ShowNightKit(true);
            fitting.SetOutfit(draftKit);
            fitting.DrawBoulevard(0, 0, 0);
            var skin = stage.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial.SetFloat("_Studio", 1);
            fitting.Frame.GetComponentInChildren<MeshRenderer>().sharedMaterial.SetFloat("_Studio", 1);
            bool face = outfitView == 3;
            var point = face ? skin.bones.First(t => t.name == "Head").position + Vector3.up * .04f :
                stage.TransformPoint(new Vector3(0, .94f, 0));
            outfitCamera.transform.position = point + stage.TransformDirection(Angles[outfitView]);
            outfitCamera.transform.LookAt(point);
            outfitCamera.orthographicSize = face ? .315f : outfitView == 1 ? 1.11f : 1.095f;
            Vector3 front = outfitCamera.WorldToViewportPoint(stage.TransformPoint(0, 0, .7f));
            Vector3 rear = outfitCamera.WorldToViewportPoint(stage.TransformPoint(0, 0, -.7f));
            outfitDisplay.SetVector("_Contacts", new Vector4(front.x, front.y, rear.x, rear.y));
            outfitDisplay.SetFloat("_FullBike", face ? 0 : 1);
            outfitCamera.Render();
            outfitDirty = false;
        }

        // One stop per selector for up/down navigation. Both arrows and the controller work.
        int Stepper(float x, float y, float w, float h, string value)
        {
            var rect = new Rect(x, y, w, h);
            int index = MenuButton(rect, value);
            lastStepper = index;
            bool focus = index == selected;
            Box(x, y, w, h, focus ? Mint : rect.Contains(Event.current.mousePosition) ? new Color32(55, 90, 76, 255) : Pine);
            Txt(x + 3, y, 22, h, "‹", 24, focus ? Ink : Mint, true, false, TextAnchor.MiddleCenter);
            Txt(x + 20, y, w - 40, h, value, w < 140 ? 16 : 18, focus ? Ink : Cream, true, false, TextAnchor.MiddleCenter);
            Txt(x + w - 25, y, 22, h, "›", 24, focus ? Ink : Mint, true, false, TextAnchor.MiddleCenter);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (!clicked && !(focus && (pressed || menuStep != 0) && Event.current.type == EventType.Repaint)) return 0;
            int change = clicked ? (Event.current.mousePosition.x < x + 35 ? -1 : 1) : menuStep == 0 ? 1 : menuStep;
            selected = index;
            pressed = false;
            menuStep = 0;
            outfitDirty = true;
            return change;
        }

        string StyleName(int style) => RiderCatalog.Resolve(draftCharacter, style).Character.ToString();

        int NextStyle(int style, int step)
        {
            // Original follows the rider. Skip the identical named kit while cycling.
            int own = RiderCatalog.Index(draftCharacter) + 1;
            int count = RiderCatalog.All.Length + 1;
            int next = Cycle(RiderCatalog.Choice(style), step, count);
            return next == own ? Cycle(next, step, count) : next;
        }

        void OutfitEditor()
        {
            Box(0, 0, W, H, new Color(.045f, .10f, .085f, .82f));
            float x = (W - 1176) / 2, y = (H - 668) / 2;
            Box(x, y, 1176, 668, Ink);
            Box(x, y, 1176, 4, Mint);
            x += 26;
            float controls = x + 548;
            Txt(x, y + 14, 510, 64, creatingProfile ? "CRIAR PERFIL" : "EDITAR PERFIL", 48, Cream, true, true);
            Txt(controls, y + 22, 78, 44, "Nome", 19, Sub);
            GUI.SetNextControlName("nome");
            draft = GUI.TextField(new Rect(controls + 80, y + 22, 286, 44), draft, 22, fieldStyle);
            if (Btn(controls + 376, y + 22, 200, 44, "Emblema  ·  " + avatars[draftEmblem]))
                draftEmblem = (draftEmblem + 1) % avatars.Length;
            else if (selected == 0 && menuStep != 0 && Event.current.type == EventType.Repaint)
                draftEmblem = Cycle(draftEmblem, menuStep, avatars.Length);

            const float previewWidth = 520;
            if (outfitImage && Event.current.type == EventType.Repaint)
                Graphics.DrawTexture(new Rect(x, y + 86, previewWidth, 488), outfitImage, outfitDisplay);
            int count = RiderCatalog.All.Length;
            int index = RiderCatalog.Index(draftCharacter);
            var entry = RiderCatalog.All[index];
            var bicycle = RiderCatalog.Resolve(draftCharacter, draftBike);
            Txt(controls, y + 86, 134, 48, "Ciclista", 21, Cream, true);
            int step = Stepper(controls + 138, y + 86, 438, 48, $"{entry.Number}   ·   {entry.Character}       {index + 1} / {count}");
            if (step != 0) draftCharacter = RiderCatalog.All[Cycle(index, step, count)].Character;
            Txt(controls, y + 144, 134, 48, "Bicicleta", 21, Cream, true);
            string bikeName = bicycle.Bike + "   ·   " + bicycle.Category;
            step = Stepper(controls + 138, y + 144, 438, 48, draftBike == 0 ? bikeName + "   (original)" : bikeName);
            if (step != 0) draftBike = Cycle(draftBike == 0 ? index : draftBike - 1, step, count) + 1;
            Txt(controls, y + 202, 134, 40, "Quadro", 19, Sub);
            PaintRow(controls + 138, y + 202, 438, ref draftPaint);

            Box(controls, y + 262, 576, 1, Pine);
            Txt(controls, y + 280, 134, 48, "Uniforme", 21, Cream, true);
            int style = RiderCatalog.Choice(draftKit.jerseyStyle);
            bool mixed = draftKit.shortsStyle != style || draftKit.shoesStyle != style || draftKit.helmetStyle != style ||
                draftKit.jersey + draftKit.shorts + draftKit.shoes + draftKit.helmet != 0;
            var team = RiderCatalog.Resolve(draftCharacter, style);
            string preset = mixed ? "Personalizado" : style == 0 ? "Original de " + entry.Character : team.Number + "   ·   " + team.Character;
            step = Stepper(controls + 138, y + 280, 438, 48, preset);
            if (step != 0) draftKit.Uniform(NextStyle(style, step));

            Txt(controls, y + 338, 112, 30, "PEÇA", 15, Mint, true);
            Txt(controls + 110, y + 338, 140, 30, "MODELO", 15, Mint, true);
            Txt(controls + 258, y + 338, 200, 30, "COR", 15, Mint, true);
            OutfitRow(controls, y + 372, "Camisa", ref draftKit.jerseyStyle, ref draftKit.jersey);
            OutfitRow(controls, y + 425, "Bermuda", ref draftKit.shortsStyle, ref draftKit.shorts);
            OutfitRow(controls, y + 478, "Sapatilhas", ref draftKit.shoesStyle, ref draftKit.shoes);
            OutfitRow(controls, y + 531, "Capacete", ref draftKit.helmetStyle, ref draftKit.helmet);
            if (Btn(controls, y + 596, 170, 48, "Usar originais"))
            {
                draftKit = default;
                draftBike = draftPaint = 0;
                outfitDirty = true;
            }
            if (Btn(controls + 180, y + 596, 134, 48, "Cancelar")) Go(Page.Profiles);
            if (Btn(controls + 324, y + 596, 252, 48, creatingProfile ? "Criar e usar perfil" : "Salvar alterações", true))
                SaveProfile();
            for (int i = 0; i < Views.Length; i++)
                if (Btn(x + i * 132, y + 596, 124, 48, Views[i], outfitView == i))
                {
                    outfitView = i;
                    outfitDirty = true;
                }
        }

        void OutfitRow(float x, float y, string piece, ref int style, ref int dye)
        {
            Txt(x, y, 136, 40, piece, 19, Cream);
            int step = Stepper(x + 110, y, 138, 40, StyleName(style));
            if (step != 0) style = NextStyle(style, step);
            PaintRow(x + 258, y, 318, ref dye);
        }

        void PaintRow(float x, float y, float width, ref int choice)
        {
            choice = RiderKit.Index(choice);
            int step = Stepper(x, y, width - 202, 40, RiderKit.Names[choice]);
            int count = RiderKit.Names.Length;
            choice = Cycle(choice, step, count);
            for (int i = 0; i < count; i++)
            {
                float left = x + width - 193 + 28 * i;
                if (choice == i) Box(left - 2, y + 4, 26, 32, Cream);
                Box(left, y + 6, 22, 28, RiderKit.Swatch(i));
                if (i == 0) Txt(left, y + 6, 22, 28, "O", 15, Cream, true, false, TextAnchor.MiddleCenter);
                if (GUI.Button(new Rect(left - 2, y, 26, 40), new GUIContent("", RiderKit.Names[i]), GUIStyle.none))
                {
                    choice = i;
                    selected = buttonIndex - 1;
                    outfitDirty = true;
                }
            }
        }
    }
}
