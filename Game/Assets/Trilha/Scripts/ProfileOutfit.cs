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
        readonly Cyclist[] fittingRiders = new Cyclist[2];
        bool outfitDirty, closeup;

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
                outfitCamera.backgroundColor = new Color32(48, 69, 67, 255);
                outfitCamera.allowHDR = false;
                outfitImage = new RenderTexture(720, 780, 24, RenderTextureFormat.ARGB32);
                outfitCamera.targetTexture = outfitImage;
                outfitDisplay = new Material(Resources.Load<Shader>("OutfitDisplay"));
            }

            var stage = outfitStage.transform;
            outfitStage.SetActive(true);
            int index = draftCharacter == RiderCharacter.Woman ? 1 : 0;
            fittingRiders[1 - index]?.Hide();
            var rider = fittingRiders[index] ??= new Cyclist(stage, trailMaterial, draftCharacter);
            rider.Restore();
            rider.ShowNightKit(true);
            rider.SetOutfit(draftKit);
            rider.DrawBoulevard(0, 0, 0);
            var skin = stage.GetComponentInChildren<SkinnedMeshRenderer>();
            var point = closeup ? skin.bones.First(t => t.name == "Head").position + Vector3.up * .09f :
                stage.TransformPoint(new Vector3(0, .99f, 0));
            var offset = closeup ? new Vector3(.48f, .23f, 2.2f) : new Vector3(2.7f, .65f, 2.6f);
            outfitCamera.transform.position = point + stage.TransformDirection(offset);
            outfitCamera.transform.LookAt(point);
            outfitCamera.orthographicSize = closeup ? .31f : 1.15f;
            outfitCamera.Render();
            outfitDirty = false;
        }

        void OutfitEditor()
        {
            Box(0, 0, W, H, new Color(.045f, .10f, .085f, .82f));
            float x = (W - 1080) / 2, y = (H - 654) / 2;
            Box(x, y, 1080, 654, Ink);
            Box(x, y, 1080, 4, Mint);
            x += 30; y += 16;
            Txt(x, y, 800, 62, creatingProfile ? "CRIAR PERFIL" : "EDITAR PERFIL", 48, Cream, true, true);
            const float previewWidth = 450;
            if (outfitImage && Event.current.type == EventType.Repaint)
                Graphics.DrawTexture(new Rect(x, y + 76, previewWidth, 488), outfitImage, outfitDisplay);
            float controls = x + 484;
            Txt(controls, y + 71, 94, 44, "Nome", 20, Sub);
            GUI.SetNextControlName("nome");
            draft = GUI.TextField(new Rect(controls + 96, y + 72, 442, 44), draft, 22, fieldStyle);
            if (Btn(controls, y + 132, 262, 44, "Homem", draftCharacter == RiderCharacter.Man))
            { draftCharacter = RiderCharacter.Man; outfitDirty = true; }
            if (Btn(controls + 276, y + 132, 262, 44, "Mulher", draftCharacter == RiderCharacter.Woman))
            { draftCharacter = RiderCharacter.Woman; outfitDirty = true; }
            if (Btn(controls, y + 188, 538, 42, "Emblema   ·   " + avatars[draftEmblem]))
                draftEmblem = (draftEmblem + 1) % avatars.Length;

            OutfitRow(controls, y + 252, "Camisa", ref draftKit.jersey);
            OutfitRow(controls, y + 328, "Bermuda", ref draftKit.shorts);
            OutfitRow(controls, y + 404, "Sapatilhas", ref draftKit.shoes);
            OutfitRow(controls, y + 480, "Capacete", ref draftKit.helmet);
            if (Btn(controls, y + 578, 160, 48, "Cancelar")) Go(Page.Profiles);
            if (Btn(controls + 174, y + 578, 364, 48, creatingProfile ? "Criar e usar perfil" : "Salvar alterações", true))
                SaveProfile();
            if (Btn(x, y + 578, previewWidth, 48, closeup ? "Ver corpo inteiro" : "Ver rosto de perto"))
            { closeup = !closeup; outfitDirty = true; }
        }

        void OutfitRow(float x, float y, string piece, ref int choice)
        {
            choice = RiderKit.Index(choice);
            Txt(x, y, 160, 30, piece, 20, Cream, true);
            if (Btn(x, y + 30, 156, 36, RiderKit.Names[choice] + "  ›"))
            { choice = (choice + 1) % RiderKit.Names.Length; outfitDirty = true; }
            for (int i = 0; i < RiderKit.Names.Length; i++)
            {
                float left = x + 174 + 53 * i;
                if (choice == i) Box(left - 3, y + 28, 49, 40, Cream);
                Box(left, y + 31, 43, 34, RiderKit.Swatch(i));
                if (i == 0) Txt(left, y + 31, 43, 34, "O", 17, Cream, true, false, TextAnchor.MiddleCenter);
                if (GUI.Button(new Rect(left, y + 28, 45, 40), new GUIContent("", RiderKit.Names[i]), GUIStyle.none))
                { choice = i; outfitDirty = true; }
            }
        }
    }
}
