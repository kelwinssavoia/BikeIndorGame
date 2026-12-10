using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        Texture2D alarmEdges;

        static Texture2D AlarmVignette()
        {
            const int w = 192, h = 112;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = (2 * x + 1) / (float)w - 1, b = (2 * y + 1) / (float)h - 1;
                    float edge = Mathf.Clamp01((Mathf.Sqrt(a * a + b * b * .81f) - .56f) * 1.85f);
                    pixels[y * w + x] = Color.Lerp(new Color(.65f, .14f, .045f, 0), new Color(.34f, .035f, .02f, .83f), edge * edge);
                }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        void DangerFilter()
        {
            if (jaguar.Alarm <= .002f)
                return;
            if (alarmEdges == null)
                alarmEdges = AlarmVignette();
            var old = GUI.color;
            float pulse = .86f + .14f * Mathf.Sin(ride.ActiveTime * 5.4f);
            GUI.color = new Color(1, 1, 1, jaguar.Alarm * pulse);
            GUI.DrawTexture(new Rect(0, 0, W, H), alarmEdges);
            GUI.color = old;
        }

        void CadenceMinimum()
        {
            float minimum = ride.MinimumCadence;
            float x = (W - 184) * .5f;
            float y = H - 60;
            float left = (W - 348) * .5f;
            Box(left,y,348,44,new Color(.055f,.10f,.09f,.88f));
            void Reading(int column, string label, string value)
            {
                float xx = left + column*116;
                Txt(xx,y+2,116,16,label,11,Sub,true,false,TextAnchor.MiddleCenter);
                Txt(xx,y+16,116,26,value,19,Cream,true,false,TextAnchor.MiddleCenter);
            }
            Reading(0,"PEDALADA",$"{Rhythm:0} RPM");
            Reading(1,"VELOCIDADE",$"{(ride.Speed*3.6f).ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} km/h");
            Reading(2,"MÍNIMO",minimum>0 ? $"{Mathf.CeilToInt(minimum)} RPM" : "Livre");

            int seconds = ride.SecondsToIncreaseCadence;
            if (seconds == 0)
                return;
            Box(x, y - 68, 184, 62, new Color(.33f, .035f, .045f, .95f));
            Txt(x, y - 69, 184, 40, $"{seconds} s", 33, new Color(1f, .48f, .43f), true, true, TextAnchor.MiddleCenter);
            Txt(x, y - 32, 184, 22, "Acelere", 15, Cream, true, false, TextAnchor.MiddleCenter);
        }
    }
}
