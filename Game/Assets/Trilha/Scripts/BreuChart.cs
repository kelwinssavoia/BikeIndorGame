using UnityEngine;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        const int ChartW=764,ChartH=548;
        static Vector2 BreuPin(Vector3 p)=>new Vector2(34+p.x*.104f,23+p.z*.108f);
        void BreuChart()
        {
            terrain=new Texture2D(ChartW,ChartH,TextureFormat.RGBA32,false);
            track=new Texture2D(ChartW,ChartH,TextureFormat.RGBA32,false);
            var dots=new Color32[ChartW*ChartH];
            for(int y=0;y<ChartH;y++)for(int x=0;x<ChartW;x++)
            {
                float u=x*.004f+8, v=y*.004f+4;
                float h=Mathf.PerlinNoise(u,v)+.31f*Mathf.PerlinNoise(3*u,3*v)+.12f*Mathf.PerlinNoise(8*u,8*v)+.04f*Mathf.PerlinNoise(17*u,17*v);
                bool grid=x%64==0||y%64==0;
                var shade=Color.Lerp(new Color32(13,28,34,255),new Color32(56,75,71,255),Mathf.Clamp01(h-.2f));
                if(h*16%1<.08f) shade+=new Color(.064f,.084f,.075f,0);
                if(grid)shade+=new Color(.045f,.056f,.057f,0);
                if(h<.35f)shade*=new Color(.53f,.79f,.93f,1);
                dots[x+ChartW*y]=shade;
            }
            for(int i=0;i<BreuMap.From.Length;i++){
                for(int k=0;k<500;k++){
                    Vector2 p=BreuPin(BreuMap.Shape(i,k/500f,false));
                    if(i<10||k%32<17) dots[(int)p.x+ChartW*(int)p.y]=new Color32(126,148,143,255);
                }
            }
            terrain.SetPixels32(dots);terrain.Apply(false,true);
        }
        void TraceBreu()
        {
            if(oldTrack==crossing.link&&oldScenic==crossing.scenic)return;
            oldTrack=crossing.link;oldScenic=crossing.scenic;
            var pixels=new Color32[ChartW*ChartH];
            for(int k=0;k<=860;k++){
                var uv=BreuPin(BreuMap.Shape(oldTrack,k/860f,oldScenic));
                for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++){
                    if(i*i+j*j<=4)pixels[(int)uv.x+i+((int)uv.y+j)*ChartW]=Ember;
                }
            }
            track.SetPixels32(pixels);track.Apply();
        }
        void ShowRoute(float x,float y)
        {
            var s=expedition;
            var trip=crossing;
            float left=x+38,top=y+115, margin=x+835;
            Box(0,0,W,H,Coal);
            BHeader(left,y+24,"BREU    /    ATLAS DE CAMPO",s.Complete?"Expedição livre":"Serra do Sal");
            TraceBreu();
            var area=new Rect(left,top,ChartW,ChartH);
            GUI.DrawTexture(area,terrain);
            GUI.DrawTexture(area,track);
            for(int node=0;node<BreuMap.Count;node++){
                var pin=BreuPin(BreuMap.Sites[node]);
                float px=left+pin.x,py=top+ChartH-pin.y;
                bool target=trip.Destination==node, here=node==s.Station;
                bool seen=node<=s.chapter||target;
                var color=here?Frost:target?Ember:seen?Ash:Color.gray;
                Box(px-8,py-8,16,16,color);
                Box(px-5,py-5,10,10,Coal);
                if(target||here)Box(px-3,py-3,6,6,color);
                float length=seen?132:42;
                Box(px-length*.5f,py+11,length,28,Pitch);
                Txt(px-length*.5f,py+10,length,30,seen?BreuMap.Names[node]:(node+1).ToString("00"),16,color,true,false,Center);
            }
            if(s.InTransit){
                var p=BreuPin(trip.Road.Center(trip.distance));Box(left+p.x-5,top+ChartH-p.y-5,10,10,Color.white);
            }
            Txt(left,y+668,742,36,"N ↑     /     "+BreuMap.Names[s.Station]+"     →     "+BreuMap.Names[trip.Destination],18,Ash,true);
            Txt(margin,y+72,417,30,s.Complete?"DESTINO":$"TRAVESSIA    {s.chapter+1:00}   /   10",17,Ember,true);
            Txt(margin,y+100,417,69,BreuMap.Names[trip.Destination],52,Bone,false,true);
            Paragraph(margin,y+185,403,86,trip.story?script[trip.link][1]:"Escolha uma estrada conectada ao abrigo. As rotas pontilhadas ligam setores distantes.",19,Ash);
            Txt(margin,y+270,405,30,BreuMap.Night(trip.link)?"NOITE    /    BAIXA VISIBILIDADE":"FRENTE ELÉTRICA",16,Frost,true);
            Txt(margin,y+305,415,59,Meters(trip.Road.Length-trip.distance)+"    /    "+Duration(trip.Remaining),37,Bone,false,true);
            Txt(margin,y+370,430,38,$"Ritmo médio necessário    ≈ {Mathf.CeilToInt(trip.Pace)} ciclos/min",17,Ash);
            if(BButton(margin,y+428,403,s.InTransit?"Retomar a saída":"Ver objetivo e partir",!s.InTransit||!breuUsb||usb.Connected)){
                if(s.InTransit) LaunchBreu();else PageB(BreuPage.Brief);return;
            }
            if(s.InTransit){
                Txt(margin,y+485,410,48,BreuInput,18,Ash);
                if(BButton(margin,y+536,403,"Recomeçar do abrigo")){s.current=null;records.Save();SelectBreu();MapBreu();return;}
            }
            else{
                if(BButton(margin,y+482,403,s.scenic?"Trajeto    /    longo, mais tempo":"Trajeto    /    direto")){
                    s.scenic=!s.scenic;PlanBreu();records.Save();
                }
                if(s.Complete&&BButton(margin,y+536,403,"Trocar destino    ›")){
                    var exits=BreuMap.Exits(s.Station);
                    departure=exits[(System.Array.IndexOf(exits,departure)+1)%exits.Length];
                    PlanBreu();
                }
            }
            if(BButton(margin,y+596,403,"Voltar ao título"))SelectBreu();
        }
    }
}
