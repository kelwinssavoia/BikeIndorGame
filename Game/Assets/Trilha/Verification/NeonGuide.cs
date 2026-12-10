#if TRILHA_CHECK || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        IEnumerator GuideNeon(Mouse mouse, string output)
        {
            Directory.CreateDirectory(output);
            var captions = gameObject.AddComponent<NeonGuideCaption>();
            captions.Message = "A demonstração vai começar. A bicicleta pedala sozinha.";
            yield return new WaitForSecondsRealtime(2);
            BeginNeon();
            InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 55f / P.sensitivity));
            double nextFrame = 0;
            int frame = 0;
            bool faster = false;
            var endOfFrame = new WaitForEndOfFrame();
            using var times = new StreamWriter(Path.Combine(output,"tempos.tsv"));
            while (page == Page.Neon && !saved && neon.Time < 31)
            {
                if (neonPaused) { yield return null; continue; }
                if (neon.Level >= 1 && !faster)
                {
                    InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 5f / P.sensitivity));
                    faster = true;
                }
                captions.Message = neon.Level >= 1
                    ? "Nível 2. A música subiu para 120 BPM e a bicicleta acompanha a 60 RPM."
                    : neon.Beat >= 26 ? "A próxima mudança vem em 60 RPM. Observe a meta de cadência."
                    : neon.Goals > 0 ? "Primeiro objetivo completo. O bônus soma 300 pontos ao placar."
                    : neon.Hits >= 3 ? "A sequência cresce a cada acerto. O primeiro objetivo pede quatro de oito."
                    : "Uma volta a cada duas batidas. Veja o bloco rosa chegar à marca turquesa.";
                yield return endOfFrame;
                if (neon.Time >= nextFrame)
                {
                    string name = $"quadro-{frame++:D4}.jpg";
                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(output,name),image.EncodeToJPG(82));
                    Destroy(image);
                    times.WriteLine(neon.Time.ToString("F6",CultureInfo.InvariantCulture) + "\t" + name);
                    nextFrame = neon.Time + 1.0/20;
                }
                yield return null;
            }
            captions.Message = "";
            if (page != Page.Neon || saved) yield break;
            EndNeon("Demonstração guiada concluída.");
            yield return endOfFrame;
            var result = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(output,"resultado.jpg"),result.EncodeToJPG(88));
            Destroy(result);
            times.Flush();
            File.WriteAllText(Path.Combine(output,"resultado.txt"),
                $"Nível {neon.Level+1} | {neon.Score} pontos | {neon.Hits} acertos | {neon.Goals} objetivos | sequência {neon.BestCombo}");
        }
    }

    internal sealed class NeonGuideCaption : MonoBehaviour
    {
        public string Message;
        GUIStyle style;
        void OnGUI()
        {
            if(string.IsNullOrEmpty(Message)) return;
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.depth = -10;
            float x=(Screen.width/scale-680)/2;
            style ??= new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,fontSize=19,wordWrap=true};
            style.normal.textColor=Color.white;
            var box=new Rect(x,16,680,58);
            GUI.color=new Color(.08f,.05f,.13f,.94f);
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(x+12,19,656,52),Message,style);
        }
    }
}
#endif
