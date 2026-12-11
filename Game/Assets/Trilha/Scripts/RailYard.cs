using UnityEngine;

namespace Trilha
{
    public sealed partial class Forest
    {
        readonly Transform[,] yardProps=new Transform[Count,2];
        readonly Material[] yardMaterials=new Material[2];
        static bool Yard(int index)=>index>=0 && index%5==0;
        static float YardShelf(float d)
        {
            int i=Mathf.FloorToInt(d/Course.Length);
            if(!Yard(i))return 0;
            float z=d-i*Course.Length;
            return Mathf.SmoothStep(0,1,Mathf.Min(z,Course.Length-z)/9);
        }
        void DrawYard(int index)
        {
            int slot=(index%Count+Count)%Count;
            for(int type=0;type<2;type++)
            {
                var prop=yardProps[slot,type];
                if(!Yard(index)){if(prop) prop.gameObject.SetActive(false);continue;}
                if(!prop)
                {
                    string name=type==0 ? "Engine" : "Station";
                    prop=yardProps[slot,type]=new GameObject(type==0 ? "Locomotiva da serra" : "Estação da serra").transform;
                    prop.SetParent(chunksAt[slot],false);
                    var obj=Object.Instantiate(Resources.Load<GameObject>("Serra/"+name),prop,false);
                    if(!yardMaterials[type])
                    {
                        var m=yardMaterials[type]=new Material(Resources.Load<Shader>("SerraFinish"));
                        m.SetTexture("_BaseMap",Resources.Load<Texture2D>("Serra/"+name+"Color"));
                        m.SetTexture("_NormalMap",Resources.Load<Texture2D>("Serra/"+name+"Normal"));
                        m.SetTexture("_MetalRough",Resources.Load<Texture2D>("Serra/"+name+"Mask"));
                    }
                    obj.GetComponentInChildren<MeshRenderer>().sharedMaterial=yardMaterials[type];
                }
                prop.gameObject.SetActive(true);
                float d=localStart+(type==0 ? 22 : 39);
                float x=type==0 ? -6.94f : -11.9f;
                prop.localPosition=P(d,x,Floor(d,x)+(type==0 ? .23f : .12f));
                Vector3 tangent=P(d+2,x,Floor(d+2,x))-P(d-2,x,Floor(d-2,x));
                prop.localRotation=Quaternion.LookRotation(-tangent.normalized,Vector3.up);
            }
            if(!Yard(index)) return;
            // The siding is entirely outside the three rideable lanes.
            Vector3 At(float z,float side,float lift)=>P(z,side,Floor(z,side)+lift);
            g.Surface=0;
            for(float d=localStart+7;d<localStart+57;d+=1)
            {
                g.Beam(At(d,-7.89f,.065f),At(d,-5.99f,.065f),.13f,.13f,0x65554A,4);
                foreach(float x in RailEdges)
                {
                    g.Beam(At(d,x,.17f),At(d+1,x,.17f),.072f,.072f,0x675F57,4);
                    g.Beam(At(d,x,.223f),At(d+1,x,.223f),.046f,.046f,0xA39D8D,4);
                }
            }
            foreach(int off in SignalOffsets)
            {
                float z=localStart+off;
                Vector3 foot=At(z,-5.40f,0);
                g.Beam(foot,foot+Vector3.up*2.8f,.09f,.066f,0x574C3E);
                var head=foot+Vector3.up*2.44f;
                g.Beam(head,head+Vector3.left*.83f+Vector3.up*.27f,.095f,.075f,0xA84B36,4);
                g.Oval(head,new Vector3(.12f,.14f,.125f),0xBE9763,10,6);
            }
        }
        static readonly float[] RailEdges={-7.55f,-6.33f};
        static readonly int[] SignalOffsets={9,54};
    }
}
