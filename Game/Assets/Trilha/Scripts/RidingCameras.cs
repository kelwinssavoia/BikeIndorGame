using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Trilha
{
    public sealed partial class TrailGame
    {
        Camera rearCamera;
        RenderTexture mirror;
        void UpdateMirror()
        {
            bool pursuit = ride.Story?.Fighting == true && ride.Story.Enemy.Escape;
            bool visible=playing && ride.State==Stage.Riding && (pursuit || ride.Chased && ride.ChaseTime>Ride.PounceDuration ||
                ride.TreeTriggered && ride.TreeAge<Ride.TreeFallSeconds+1.4f);
            if(!visible)
            {
                if(rearCamera) rearCamera.enabled=false;
                return;
            }
            if(!rearCamera)
            {
                mirror=new RenderTexture(448,144,16) {name="Retrovisor"};
                var mount=new GameObject("Retrovisor da bicicleta");
                mount.transform.SetParent(transform,false);
                rearCamera=mount.AddComponent<Camera>();
                rearCamera.targetTexture=mirror;
                rearCamera.fieldOfView=58;
                rearCamera.aspect=448f/144;
                rearCamera.clearFlags=CameraClearFlags.Skybox;
                rearCamera.farClipPlane=64;
                rearCamera.nearClipPlane=.12f;
                rearCamera.allowHDR=false;
                rearCamera.cullingMask=cam.cullingMask & ~(1<<2);
                var data=rearCamera.GetUniversalAdditionalCameraData();
                data.renderShadows=false;
                data.requiresColorTexture=false;
                data.requiresDepthTexture=false;
            }
            rearCamera.enabled=true;
            float d=ride.Distance;
            var course=ride.Course;
            var eye=course.Point(d-1.24f,ride.Side,1.57f+ride.Height+ride.DeckHeight)-Vector3.forward*d;
            var aim=course.Point(d-9,ride.Side*.28f+.52f*ride.ChaseSection.AmbushBank,1.04f)-Vector3.forward*d;
            if (pursuit)
            {
                eye = course.Point(d - .6f, ride.Side * .45f, 1.46f) - Vector3.forward * d;
                aim = course.Point(d - ride.Story.Gap, ride.Story.Side, 1.24f) - Vector3.forward * d;
                rearCamera.fieldOfView = Mathf.Clamp(260 / ride.Story.Gap, 20, 72);
            }
            else rearCamera.fieldOfView = 58;
            rearCamera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye,Vector3.up));
        }

        void DrawMirror()
        {
            if(!rearCamera || !rearCamera.enabled) return;
            float width=Mathf.Min(ride.Story != null ? 340 : 246,W*.30f), height=width*144/448, x=(W-width)*.5f;
            Box(x-2,14,width+4,height+4,Ink);
            GUI.DrawTextureWithTexCoords(new Rect(x,16,width,height),mirror,new Rect(1,0,-1,1));
        }

        void CreateVisor()
        {
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name = "Lentes do ciclista";
            Destroy(glass.GetComponent<Collider>());
            glass.layer = 2;
            glass.transform.SetParent(cam.transform,false);
            glass.transform.localPosition = Vector3.forward * .42f;
            visorSurface = glass.GetComponent<MeshRenderer>();
            visorSurface.shadowCastingMode = ShadowCastingMode.Off;
            visorSurface.receiveShadows = false;
            visor = new Material(Resources.Load<Shader>("RideVisor"));
            visorSurface.sharedMaterial = visor;
            visorSurface.enabled = false;
            cam.GetUniversalAdditionalCameraData().requiresColorTexture = true;
        }

        void UpdateVisor()
        {
            float flow = ride.State==Stage.Finished ? 0 : Mathf.InverseLerp(1.5f, 15f, ride.Speed);
            visorSurface.enabled = playing && (weather.Rain > .001f || flow > .005f);
            if (visorSurface.enabled)
            {
                visor.SetFloat("_Travel", ride.Distance);
                visor.SetVector("_RideGlass",new Vector4(weather.Rain,flow,ride.ActiveTime,Screen.width/(float)Screen.height));
            }
        }

        void OnDestroy()
        {
            if(mirror) {rearCamera.targetTexture=null; mirror.Release(); Destroy(mirror);}
            if(outfitImage) {outfitCamera.targetTexture=null; outfitImage.Release(); Destroy(outfitImage);}
            if(outfitDisplay) Destroy(outfitDisplay);
            ragdoll?.Dispose();
            if (visor) Destroy(visor);
        }
    }
}
