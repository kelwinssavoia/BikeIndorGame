using System;
using UnityEngine;

namespace Trilha
{
    [Serializable]
    public struct RiderKit
    {
        public int jersey, shorts, shoes, helmet;
        public int jerseyStyle, shortsStyle, shoesStyle, helmetStyle;
        public void Uniform(int choice)
        {
            jerseyStyle = shortsStyle = shoesStyle = helmetStyle = RiderCatalog.Choice(choice);
            jersey = shorts = shoes = helmet = 0;
        }

        public static readonly string[] Names={"Original","Petróleo","Coral","Mostarda","Marfim","Grafite","Ametista"};
        static readonly Color32[] Dyes={
            new Color32(110,119,117,255),new Color32(32,119,124,255),new Color32(226,94,64,255),
            new Color32(227,171,63,255),new Color32(238,231,205,255),new Color32(65,72,80,255),
            new Color32(139,101,177,255)
        };
        public static int Index(int choice)=>choice>=0 && choice<Dyes.Length ? choice : 0;
        public static Color Swatch(int choice)=>Dyes[Index(choice)];
        static Vector4 Dye(int choice)
        {
            int i=Index(choice);
            Color c=((Color)Dyes[i]).linear;
            return new Vector4(c.r,c.g,c.b,i==0 ? 0 : 1);
        }
        internal void Apply(Material material)
        {
            Vector4 styles = new Vector4(RiderCatalog.Choice(jerseyStyle), RiderCatalog.Choice(shortsStyle),
                RiderCatalog.Choice(shoesStyle), RiderCatalog.Choice(helmetStyle));
            material.SetVector("_KitStyles", styles);
            if(styles == Vector4.zero && Index(jersey)+Index(shorts)+Index(shoes)+Index(helmet)==0)
            {
                material.DisableKeyword("RIDER_KIT");
                return;
            }
            material.EnableKeyword("RIDER_KIT");
            material.SetVector("_JerseyColor",Dye(jersey));
            material.SetVector("_ShortsColor",Dye(shorts));
            material.SetVector("_ShoeColor",Dye(shoes));
            material.SetVector("_HelmetColor",Dye(helmet));
        }
    }
}
