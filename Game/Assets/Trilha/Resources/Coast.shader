Shader "Trilha/Costa do Farol"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_DirtScan); SAMPLER(sampler_DirtScan);
            TEXTURE2D(_DirtNormal); SAMPLER(sampler_DirtNormal);
            float4 _TrailSun, _TrailHorizon, _TrailClock;
            struct Input { float4 p:POSITION; float3 n:NORMAL; half4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 c:TEXCOORD2; };
            V Vert(Input i)
            {
                V o;
                o.w=TransformObjectToWorld(i.p.xyz);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(i.n);
                o.c=i.c;
                return o;
            }
            half4 Frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC):SV_Target
            {
                int surface=(int)round(i.c.a*255);
                float3 n=normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
                float3 eye=SafeNormalize(_WorldSpaceCameraPos-i.w);
                float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
                shadow=lerp(shadow,1,GetMainLightShadowFade(i.w));
                float3 c=i.c.rgb;
                float dist=distance(i.w,_WorldSpaceCameraPos);
                if(surface==5)
                {
                    float bands=i.w.y*.74+sin(i.w.x*.25)+cos(i.w.z*.17);
                    float grain=SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,float2(i.w.x+i.w.z,i.w.y)*.09).r;
                    c*=.86+grain*.33+.105*floor(frac(bands*.33)*2.7);
                }
                if(surface==1 || surface==2)
                {
                    // Micro-aggregate across the entire carriageway, without wheel paths.
                    float2 p=i.w.xz;
                    float stone=SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,p*.78).g;
                    float dust=SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,p*.072).r;
                    c*=.78+stone*.85+dust*.44;
                    c+=smoothstep(.23,.42,stone)*.07;
                    if(surface==1) c+=pow(saturate(1-eye.y),6)*float3(.035,.049,.065);
                }
                if(surface==3)
                {
                    float t=_TrailClock.y;
                    float2 p=i.w.xz;
                    float2 swell=SAMPLE_TEXTURE2D(_DirtNormal,sampler_DirtNormal,p*.035+float2(.012,-.017)*t).rg-.5;
                    float wave=sin(p.x*.85+p.y*1.7+t*2+4*swell.r)+sin(p.y*4-t+p.x*.7+swell.g*7);
                    float gleam=smoothstep(1.71,1.97,wave);
                    c=lerp(float3(.055,.74,.74),float3(.035,.41,.64),smoothstep(18,98,dist));
                    c=lerp(c,_TrailHorizon.rgb,.36*pow(saturate(1-eye.y),6));
                    c+=swell.g*.22+gleam*.35*(1-smoothstep(42,120,dist));
                    c*=.72+.28*shadow;
                }
                else
                {
                    float sun=saturate(dot(n,_TrailSun.xyz));
                    float3 sky=lerp(float3(.48,.40,.43),float3(.66,.76,.88),saturate(n.y*.5+.5));
                    c*=sky+float3(.59,.51,.39)*sun*shadow;
                    if(surface==4) c=max(c,i.c.rgb*.92);
                }
                c=lerp(c,_TrailHorizon.rgb,1-exp(-max(0,dist-14)*.0056));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
        UsePass "Trilha/Sunlit valley/ShadowCaster"
    }
}
