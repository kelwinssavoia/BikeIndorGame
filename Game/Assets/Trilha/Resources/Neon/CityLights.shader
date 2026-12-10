Shader "Trilha/Boulevard"
{
    Properties { _Marquees("Letreiros", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input { float3 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; float3 n:TEXCOORD2; half4 color:COLOR; float2 uv:TEXCOORD3; };
            TEXTURE2D(_Marquees); SAMPLER(sampler_Marquees);
            float _NeonBeat;
            Vary vert(Input a)
            {
                Vary o;
                o.local=a.pos; o.world=TransformObjectToWorld(a.pos);
                o.uv=a.uv; o.pos=TransformWorldToHClip(o.world); o.color=a.color;
                o.n=TransformObjectToWorldNormal(a.normal);
                return o;
            }
            float hash(float2 v) { return frac(sin(dot(v,float2(13.23,73.14)))*4152.12); }
            half4 frag(Vary i):SV_Target
            {
                float3 p=i.local, n=normalize(i.n), base=i.color.rgb;
                int kind=(int)round(i.color.a*255);
                float3 tint=float3(.32,.38,.59) + .44*saturate(dot(n,normalize(float3(-.45,.7,-.55))));
                float3 c=base*tint;
                if(kind==1) // Pool the marquee lights across the pavement.
                {
                    float2 st=p.xz;
                    float shimmer=sin(st.y*7+sin(st.x*5+st.y)*1.6)*.5+.5;
                    float left=exp(-abs(st.x+6)*.32)*(.65+.35*cos(st.y*.47+st.x*.65));
                    float right=exp(-abs(st.x-6)*.37)*(.64+.36*cos(st.y*.44-st.x*.61));
                    c=base*float3(.17,.19,.28)+(left*float3(.58,.08,.34)+right*float3(.03,.44,.58))*(.64+shimmer*.15);
                }
                if(kind==2 && abs(n.y)<.7) // Windows on the distant hotel towers.
                {
                    float2 st=float2(abs(n.x)>.65?p.z:p.x,p.y)*float2(.66,.60);
                    float2 f=frac(st);
                    float lit=step(.12,f.x)*step(f.x,.76)*step(.24,f.y)*step(f.y,.70);
                    float group=hash(floor(st));
                    c=lerp(base,lerp(float3(.29,.70,.86),float3(1,.69,.37),group),lit*smoothstep(.22,.78,group)*.95);
                }
                if(kind==3) c=base*(.92+.08*_NeonBeat);
                if(kind==5)
                {
                    float band=frac(p.z*.36+p.y*.63);
                    float glow=smoothstep(.16,.22,band)*(1-smoothstep(.33,.45,band));
                    c=lerp(float3(.085,.15,.27),float3(.26,.70,.76),glow*.7+p.y*.045);
                    c+=float3(.54,.26,.15)*exp(-abs(p.y-2.9)*3);
                }
                if(kind==4)
                {
                    half4 sign=SAMPLE_TEXTURE2D(_Marquees,sampler_Marquees,i.uv);
                    clip(sign.a-.14);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    c=LinearToSRGB(sign.rgb);
                    #else
                    c=sign.rgb;
                    #endif
                    c*=smoothstep(.14,.78,sign.a);
                }
                float haze=1-exp(-max(0,length(i.world-_WorldSpaceCameraPos)-32)*.006);
                c=lerp(c,float3(.20,.095,.27),haze*.88);
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
