Shader "Trilha/Acabamento noturno"
{
    Properties {
        _Uniforms("Uniformes",2D)="black"{}
        [HideInInspector] _KitStyles("Modelos por peça",Vector)=(0,0,0,0)
        _KitRegions("Camisa, bermuda, sapatilhas e capacete",2D)="black"{}
        _BaseMap("Cor", 2D) = "white" {}
        _NormalMap("Normal tangente", 2D) = "bump" {}
        [HideInInspector] _JerseyColor("Camisa",Vector)=(0,0,0,0)
        [HideInInspector] _ShortsColor("Bermuda",Vector)=(0,0,0,0)
        [HideInInspector] _ShoeColor("Sapatilhas",Vector)=(0,0,0,0)
        [HideInInspector] _HelmetColor("Capacete",Vector)=(0,0,0,0)
        [HideInInspector] _Studio("Provador", Float) = 0
        _CarHalfLength("Meio comprimento", Float) = 0
        _AlternatePaint("Verniz da segunda carroceria", Vector) = (0,0,0,0)
        _Architecture("Iluminação de fachada", Float) = 0
        _MetalRough("Rugosidade e metal", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ RIDER_KIT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input {float2 panel:TEXCOORD1; float3 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; };
            struct Vary { float2 panel:TEXCOORD5; float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 n:TEXCOORD2; float4 t:TEXCOORD3; float3 car:TEXCOORD4; };
            #include "Assets/Trilha/Shaders/RiderKit.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MetalRough); SAMPLER(sampler_MetalRough);
            TEXTURE2D(_WaterfrontReflection); SAMPLER(sampler_WaterfrontReflection);
            float4 _AlternatePaint;
            float _Studio, _PromenadeDistance, _Architecture, _CarHalfLength;
            Vary vert(Input a)
            {
                Vary o; o.panel=a.panel; o.world=TransformObjectToWorld(a.p); o.pos=TransformWorldToHClip(o.world);
                o.car=float3(a.p.x,a.p.z,-a.p.y); o.uv=a.uv; o.n=TransformObjectToWorldNormal(a.n);
                o.t=float4(TransformObjectToWorldDir(a.t.xyz),a.t.w*GetOddNegativeScale()); return o;
            }
            half4 frag(Vary i):SV_Target
            {
                float3 n=normalize(i.n), t=normalize(i.t.xyz);
                float3 detail=SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,i.uv).xyz*2-1;
                n=normalize(t*detail.x+cross(n,t)*i.t.w*detail.y+n*max(.18,detail.z));
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                base=SRGBToLinear(base);
                #endif
                #ifdef RIDER_KIT
                base=ApplyRiderKit(base,i.uv,i.panel);
                #endif
                if (_Studio > .5)
                {
                    // Camera-relative softbox and edge light, independent of the current trail and song.
                    float3 viewNormal = mul((float3x3)UNITY_MATRIX_V, n);
                    float3 lamp = normalize(float3(.62,.75,.8));
                    float keyLight = saturate(dot(viewNormal,lamp)*.82+.18);
                    float3 fill = lerp(float3(.31,.26,.25),float3(.53,.65,.79),viewNormal.y*.5+.5);
                    float2 finish = SAMPLE_TEXTURE2D(_MetalRough,sampler_MetalRough,i.uv).gb;
                    float highlight = pow(saturate(dot(viewNormal,normalize(lamp+float3(0,0,1)))),exp2(8-6*finish.x));
                    float edge = pow(1-saturate(viewNormal.z),3);
                    float rim = saturate(dot(viewNormal,float3(-.85,.8,.04)));
                    float3 color = base * (fill + float3(1.18,1.02,.86) * keyLight);
                    color += lerp(.055,base,finish.y)*highlight*(1.55-finish.x);
                    color += edge * (.055 + .63*rim) * float3(.85,1,.96);
                    return half4(color,1);
                }
                if (_AlternatePaint.w>.5)
                {
                    float peak=max(base.r,max(base.g,base.b));
                    float chroma=peak-min(base.r,min(base.g,base.b));
                    float ends=smoothstep(.0,.35,_CarHalfLength-abs(i.car.z));
                    float mask=smoothstep(.20,.67,chroma/max(.001,peak))*smoothstep(.012,.055,peak);
                    // Keep the light lenses at bumper height in their original colors.
                    float lights=(1-ends)*smoothstep(.3,.55,abs(i.car.x))*(1-smoothstep(.74,.9,i.car.y));
                    base=lerp(base,peak*_AlternatePaint.rgb,mask*(1-lights));
                }
                float2 mr=SAMPLE_TEXTURE2D(_MetalRough,sampler_MetalRough,i.uv).gb;
                float rough=clamp(mr.x,.16,.94), metal=mr.y;
                float z=12-frac((i.world.z+_PromenadeDistance-19.4)/24+.5)*24;
                float3 toLamp=float3(i.world.x<0?-6.59:6.59,5.1,0)-float3(i.world.xy,-z);
                float3 lamp=normalize(toLamp), key=normalize(float3(-.49,.65,-.60));
                float attenuation=42/(19+dot(toLamp,toLamp));
                float3 warm=float3(1,.69,.42);
                float3 hemi=lerp(float3(.10,.105,.12),float3(.38,.48,.61),saturate(n.y*.5+.5));
                float3 light=hemi+float3(.84,.78,.68)*saturate(dot(n,key))*.69+warm*attenuation*saturate(dot(n,lamp));
                float3 r=reflect(-eye,n);
                float3 env=lerp(float3(.03,.038,.05),float3(.35,.48,.61),smoothstep(-.31,.55,r.y));
                env+=warm*exp(-abs(r.y-.045)*lerp(30,4,rough))*.76;
                float2 envUV=float2(.544+atan2(r.x,r.z)/6.283185,.503+1.45*asin(clamp(r.y,-1,1))/3.14159);
                float3 reflected=SAMPLE_TEXTURE2D_LOD(_WaterfrontReflection,sampler_WaterfrontReflection,float2(envUV.x,saturate(envUV.y)),rough*6).rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                reflected=SRGBToLinear(reflected);
                #endif
                env=lerp(env,reflected*1.45,.63);
                float3 f0=lerp(.04,base,metal);
                float3 fresnel=f0+(1-f0)*pow(1-saturate(dot(n,eye)),5);
                float3 c=base*(1-.76*metal)*light;
                c+=env*fresnel*(1-.54*rough);
                float phong=exp2(10*(1-rough)+1);
                c+=warm*f0*attenuation*pow(saturate(dot(n,normalize(lamp+eye))),phong)*3;
                if(_CarHalfLength>0)
                {
                    float side=abs(i.car.x);
                    float lens=smoothstep(.34,.52,side)*(1-smoothstep(.80,.93,side))*
                        smoothstep(.43,.51,i.car.y)*(1-smoothstep(.76,.87,i.car.y));
                    float rear=smoothstep(_CarHalfLength-.34,_CarHalfLength-.15,-i.car.z);
                    float front=smoothstep(_CarHalfLength-.29,_CarHalfLength-.10,i.car.z);
                    c+=float3(.50,.018,.009)*lens*rear*saturate((base.r-base.g)*13);
                    c+=float3(1,.85,.60)*lens*front*smoothstep(.11,.46,min(base.r,base.g));
                }
                if(_Architecture>.5)
                {
                    float facing=saturate(n.x*(-sign(i.world.x))+.18);
                    float column=.35+.65*pow(.5+.5*cos((i.world.z+_PromenadeDistance)*.76),4);
                    float wallLight=facing*column*exp(-abs(i.world.y-2.6)*.19);
                    c+=base*warm*wallLight*.88;
                }
                c=lerp(c,SRGBToLinear(float3(.24,.31,.39)),1-exp(-max(0,distance(i.world,_WorldSpaceCameraPos)-14)*.008));
                #ifdef UNITY_COLORSPACE_GAMMA
                c=LinearToSRGB(c);
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
