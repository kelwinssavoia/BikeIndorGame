using System.Linq;
using UnityEngine;

namespace Trilha
{
    static class NightMaterials
    {
        internal static Material ForModel(string model)
        {
            var mat=new Material(Resources.Load<Shader>("Neon/NightFinish"));
            Bind(mat, "Neon/Orla/" + model);
            return mat;
        }

        internal static void Bind(Material mat, string path)
        {
            mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(path+"Color"));
            mat.SetTexture("_NormalMap",Resources.Load<Texture2D>(path+"Normal"));
            mat.SetTexture("_MetalRough",Resources.Load<Texture2D>(path+"Mask"));
        }
    }

    // The mesh and its bind pose stay shared. Only the cycling pose is solved per frame.
    sealed class NightCyclist
    {
        readonly Material nightFinish, trailFinish;
        readonly SkinnedMeshRenderer renderer;
        internal void TrailLight(bool trail) => renderer.sharedMaterial=trail ? trailFinish : nightFinish;
        internal void SetOutfit(RiderKit kit)
        {
            kit.Apply(nightFinish);
            kit.Apply(trailFinish);
        }
        readonly Transform mount, hips, chest, neck;
        readonly Chain[] arms=new Chain[2], legs=new Chain[2];
        readonly Quaternion hipRest, chestRest, neckRest;
        public readonly GameObject Model;

        sealed class Chain
        {
            readonly Transform upper, lower, tip;
            readonly Quaternion upperRest, lowerRest;
            readonly float a,b;
            internal readonly Quaternion TipRest;

            internal Chain(Transform first,Transform second,Transform end,Transform mount)
            {
                upper=first; lower=second; tip=end;
                upperRest=upper.localRotation; lowerRest=lower.localRotation;
                TipRest=Quaternion.Inverse(mount.rotation)*tip.rotation;
                a=Vector3.Distance(upper.position,lower.position);
                b=Vector3.Distance(lower.position,tip.position);
            }

            internal void Place(Vector3 target,Vector3 pole,Quaternion endRotation)
            {
                upper.localRotation=upperRest;
                lower.localRotation=lowerRest;
                Vector3 origin=upper.position, axis=(target-origin).normalized;
                float distance=Mathf.Clamp(Vector3.Distance(origin,target),Mathf.Abs(a-b)+.0001f,a+b-.0001f);
                float along=(a*a-b*b+distance*distance)/(2*distance);
                Vector3 joint=origin+axis*along+Vector3.ProjectOnPlane(pole,axis).normalized*
                    Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                upper.rotation=Quaternion.FromToRotation(lower.position-origin,joint-origin)*upper.rotation;
                lower.rotation=Quaternion.FromToRotation(tip.position-lower.position,target-lower.position)*lower.rotation;
                tip.rotation=endRotation;
            }
        }

        internal NightCyclist(Transform mount,RiderCharacter character)
        {
            this.mount=mount;
            string path = RiderCatalog.Resolve(character).RiderPath;
            Model=Object.Instantiate(Resources.Load<GameObject>(path),mount,false);
            var rig=Model.transform;
            var joints=rig.GetComponentsInChildren<Transform>().ToDictionary(t=>t.name);
            var skin=rig.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer=skin;
            nightFinish = new Material(Resources.Load<Shader>("Neon/NightFinish"));
            trailFinish = new Material(Resources.Load<Shader>("SerraFinish"));
            foreach (var finish in new[] { nightFinish, trailFinish })
            {
                NightMaterials.Bind(finish, path);
                finish.SetTexture("_KitRegions", Resources.Load<Texture2D>(path + "Kit"));
                finish.SetTexture("_Uniforms", Resources.Load<Texture2D>(path + "Styles"));
            }
            renderer.sharedMaterial=nightFinish;
            // When folded over the frame the elbows and knees leave the standing bounds.
            skin.localBounds=new Bounds(skin.localBounds.center,skin.localBounds.size*2.4f);
            var forward=joints["LeftToeBase"].position-joints["LeftFoot"].position+
                joints["RightToeBase"].position-joints["RightFoot"].position;
            forward=Vector3.ProjectOnPlane(mount.InverseTransformDirection(forward),Vector3.up);
            rig.localRotation=Quaternion.FromToRotation(forward.normalized,Vector3.forward)*rig.localRotation;
            float height=Vector3.Distance(joints["Head"].position,joints["Hips"].position);
            rig.localScale*=.71f/height;
            hips=joints["Hips"]; chest=joints["Spine"]; neck=joints["Neck"];
            hipRest=Quaternion.Inverse(mount.rotation)*hips.rotation;
            chestRest=Quaternion.Inverse(mount.rotation)*chest.rotation;
            neckRest=Quaternion.Inverse(mount.rotation)*neck.rotation;
            foreach(string side in new[]{"Left","Right"})
            {
                int i=mount.InverseTransformPoint(joints[side+"Arm"].position).x<0 ? 0 : 1;
                arms[i]=new Chain(joints[side+"Arm"],joints[side+"ForeArm"],joints[side+"Hand"],mount);
                legs[i]=new Chain(joints[side+"UpLeg"],joints[side+"Leg"],joints[side+"Foot"],mount);
            }
        }

        internal void Pose(Quaternion torso,Transform[] pedals,float crank,Vector3 pelvis,float crouch)
        {
            Quaternion frame=mount.rotation;
            // The sit bones stay on the saddle while the spine and legs follow the stroke.
            hips.position=mount.TransformPoint(pelvis);
            hips.rotation=frame*Quaternion.Euler(15,0,0)*hipRest;
            chest.rotation=frame*torso*chestRest;
            neck.rotation=frame*Quaternion.Euler(9+crouch*26,0,0)*neckRest;
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float ankleAngle=5+side*9*Mathf.Sin(crank*Mathf.Deg2Rad);
                Quaternion ankle=Quaternion.Euler(ankleAngle,0,0);
                Vector3 shoe=pedals[i].localPosition+ankle*new Vector3(0,.087f,-.10f);
                legs[i].Place(mount.TransformPoint(shoe),mount.forward+mount.right*(side*.09f),
                    frame*ankle*legs[i].TipRest);
                Vector3 wrist=new Vector3(side*.35f,1.15f,.53f);
                arms[i].Place(mount.TransformPoint(wrist),mount.TransformDirection(new Vector3(side*.47f,-1,-.38f)),
                    frame*Quaternion.Euler(27,side*-75,0)*arms[i].TipRest);
            }
        }
    }
}
