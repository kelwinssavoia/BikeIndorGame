Shader "Breu/Concrete"
{
 Properties {
    _Crack("Fractures",2D)="white"{}
    _Wall("Concrete",2D)="white"{}
    _Pits("Relief",2D)="gray"{}
    _Tar("Asphalt",2D)="white"{}
 }
 SubShader {
    Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
    Pass {
        Tags { "LightMode"="UniversalForward" }
        Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
        #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_Crack); SAMPLER(sampler_Crack);
        TEXTURE2D(_Pits); SAMPLER(sampler_Pits);
        TEXTURE2D(_Wall); SAMPLER(sampler_Wall);
        TEXTURE2D(_Tar); SAMPLER(sampler_Tar);
        TEXTURE2D(_DirtNormal); SAMPLER(sampler_DirtNormal);
        float4 _TrailSun,_TrailClock,_TrailClimate,_TrailHorizon,_LampPosition,_LampForward,_BreuStorm,_BreuSun;
        struct In {float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;float2 uv:TEXCOORD0;};
        struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:TEXCOORD2; float2 uv:TEXCOORD3;};
        V vert(In i){
            V o; o.w=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);
            o.p=TransformWorldToHClip(o.w);o.c=i.c;o.uv=i.uv;return o;
        }
        float noise(float2 p){float3 v=frac(p.xyx*float3(.1031,.103,.0973));v+=dot(v,v.yzx+33.33);return frac((v.x+v.y)*v.z);}
        half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC):SV_Target{
            float3 n=normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
            float3 v=_WorldSpaceCameraPos-i.w;
            float dist=max(.001,length(v));v/=dist;
            float3 ray=i.w-_LampPosition.xyz;
            float along=dot(ray,_LampForward.xyz);
            float3 off=ray-_LampForward.xyz*along;
            float r=length(off*float3(.63,1,.63))/max(.12,.12+.255*along);
            float beam=(1-smoothstep(.5,1.08,r))*smoothstep(.05,1.4,along)*(1-smoothstep(16,42,along))*_TrailClimate.w;
            beam*=.75+.45*exp(-r*r*8);
            float night=_BreuStorm.x, flash=_BreuStorm.y, wet=_TrailClimate.x;
            beam*=lerp(.25,1,night*night);
            float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
            shadow=lerp(shadow,1,GetMainLightShadowFade(i.w));
            float2 tex=abs(n.y)>.63?i.w.xz:float2(abs(n.x)>abs(n.z)?i.w.z:i.w.x,i.w.y);
            float2 seed=tex*.061;
            float3 detail=SAMPLE_TEXTURE2D(_Wall,sampler_Wall,tex*.19).rgb;
            float3 dirt=SAMPLE_TEXTURE2D(_Crack,sampler_Crack,tex*.28).rgb;
            float grain=SAMPLE_TEXTURE2D(_Wall,sampler_Wall,seed).r;
            int kind=(int)round(i.c.a*255);
            float3 c=i.c.rgb*(.32+detail*1.35+grain*.29);
            float3 emissive=0;
            float gloss=0;
            if(kind==1){
                float2 a=i.uv;
                float asphalt=SAMPLE_TEXTURE2D(_Tar,sampler_Tar,tex*.29).r;
                float2 bump=SAMPLE_TEXTURE2D(_Pits,sampler_Pits,tex*.28).rg-.5;
                float wetArea=smoothstep(.32,.62,grain+.12*wet);
                float fissure=smoothstep(.025,.23,dirt.r);
                float stripe=max(1-smoothstep(.035,.056,abs(abs(a.x)-.115)),1-smoothstep(.05,.08,abs(abs(a.x)-3.58)));
                float paint=stripe*smoothstep(.09,.27,detail.r)*fissure;
                c=float3(.27,.284,.294)*(.54+asphalt*2.5+grain*.52)*(.48+.66*fissure);
                c=lerp(c,float3(.79,.72,.56),paint*.8);
                c*=1-wetArea*.28;
                n=normalize(n+float3(bump.x,0,bump.y)*(.42-.32*wetArea));
                gloss=(.15+wetArea*.76)*(.4+wet*.6);
                float lateral=abs(dot(ray,normalize(cross(float3(0,1,0),_LampForward.xyz))));
                float contact=length(float2(lateral*1.95,(along+.65)*.86));
                c*=.49+.51*smoothstep(.11,1.18,contact);
            }else if(kind==2){
                c*=.54+1.37*dirt;
            }else if(kind==3){
                float2 p=tex*.076;
                float ripples=SAMPLE_TEXTURE2D(_DirtNormal,sampler_DirtNormal,p+float2(.019,.035)*_TrailClock.y).g;
                c=float3(.24,.32,.33)*(.54+ripples);
                gloss=.52+ripples*.44;
                n=normalize(n+float3(.05,ripples-.5,ripples*.24));
            }else if(kind==5){
                float2 tile=tex/float2(2.44,3.6);
                float2 u=frac(tile);
                float window=step(.13,u.x)*step(u.x,.84)*step(.21,u.y)*step(u.y,.82);
                float broken=noise(floor(tile));
                c*=.74+.26*step(.08,u.y);
                c=lerp(c,lerp(float3(.025,.029,.03),float3(.23,.29,.34),broken)*(.4+detail.r),window);
                if(broken>.969) emissive=window*float3(.97,.51,.19)*max(.31,1-night);
            }
            float3 l=normalize(_TrailSun.xyz);
            float facing=saturate(dot(n,l));
            float3 sky=lerp(float3(.25,.245,.23),float3(.59,.69,.77),saturate(n.y*.6+.45));
            float3 ambient=sky*(1-.99*night)*(1-wet*.22);
            float3 direct=_BreuSun.rgb*(.095+facing*.86*shadow);
            float3 light=ambient+direct+flash*float3(.44,.62,.86);
            float3 reflectSky=lerp(_TrailHorizon.rgb,float3(.23,.31,.43)*(1-night),.42);
            float shine=pow(saturate(dot(reflect(-l,n),v)),56);
            float3 col=c*light+gloss*(pow(1-saturate(dot(n,v)),4)*reflectSky*.8+_BreuSun.rgb*shine*.52*shadow);
            col+=beam*float3(1,.91,.69)*(.15+c*1.4+gloss*.14);
            if(kind==4) col+=i.c.rgb*(.14*(1-night)+beam*.96);
            if(kind==6) emissive=i.c.rgb*(.91-.89*night+beam);
            col+=emissive;
            float fog=1-exp(-max(0,dist-7)*_TrailClimate.z*(1+.26*(grain-.45)));
            col=lerp(col,_TrailHorizon.rgb,saturate(fog+smoothstep(280,410,dist)));
            col+=float3(1,.89,.62)*pow(saturate(dot(-v,l)),11)*.33*(1-night)*fog;
            #ifndef UNITY_COLORSPACE_GAMMA
            col=SRGBToLinear(saturate(col));
            #endif
            return half4(col,1);
        }
        ENDHLSL
    }
    UsePass "Trilha/Sunlit valley/ShadowCaster"
 }
}
