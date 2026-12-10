Shader "Trilha/Lentes na trilha"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+90" "RenderType"="Transparent" }
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            float4 _RideGlass;
            float _Travel;
            struct Varyings { float4 pos:SV_POSITION; };
            Varyings Vert(float3 pos:POSITION)
            {
                Varyings o;
                o.pos=float4(pos.xy*2,0.5,1);
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p,float2(47.13,113.71)))*4375.19); }
            // A bead stays for a moment, then runs down the lens with its own phase.
            float3 Bead(float2 uv,float density,float clock)
            {
                float2 grid=uv*float2(_RideGlass.w,1)*density;
                float2 cell=floor(grid), p=frac(grid)-.5;
                float seed=Hash(cell);
                float phase=frac(clock*(.13+.13*seed)+seed*17);
                float fall=smoothstep(.38,1,phase);
                p.x-=(Hash(cell+7)-.5)*.67+.04*sin(fall*5+seed*9);
                #if UNITY_UV_STARTS_AT_TOP
                p.y-=lerp(-.28,.33,fall);
                #else
                p.y+=lerp(-.28,.33,fall);
                #endif
                p/=float2(.083+.081*seed,.115+.105*seed+fall*.09);
                float d=length(p);
                float life=smoothstep(0,.14,phase)*(1-smoothstep(.82,1,phase));
                float bead=(1-smoothstep(.66,1,d))*life*smoothstep(.23,.60,seed);
                return float3(p*bead,bead);
            }
            float SpeedStreak(float2 uv, float flow)
            {
                // A spoke travels a fixed distance down the trail per pass. Coasting,
                // braking and pausing all use the same odometer as the wheels.
                float2 ray = (uv - float2(.5,.47)) * float2(1.16,1);
                float radius = length(ray);
                float sector = (atan2(ray.y,ray.x) / 6.2831853 + .5) * 104;
                float lane = floor(sector);
                float seed = Hash(float2(lane,19));
                float clock = _Travel * lerp(.089,.17,seed) + seed * 13;
                float cycleIndex = floor(clock), t = frac(clock);
                float pick = Hash(float2(lane,cycleIndex));
                float head = lerp(.32,.82,t);
                float span = lerp(.016,.110,flow) * lerp(.68,1.34,pick);
                float along = (head - radius) / span;
                float center = .25 + .50 * Hash(float2(lane+9,cycleIndex));
                float width = lerp(.045,.095,flow) * (1 - .70 * saturate(along));
                float across = abs(frac(sector) - center);
                float stroke = 1 - smoothstep(width*.35,width+.015,across);
                float ends = smoothstep(0,.17,along) * (1-smoothstep(.40,1,along));
                float density = smoothstep(pick-.06,pick+.06,.18+.65*flow);
                return stroke * ends * density * smoothstep(.32,.50,radius) * smoothstep(.035,.46,flow);
            }

            half4 Frag(Varyings i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                float rain=_RideGlass.x, flow=_RideGlass.y;
                float2 ray=uv-float2(.5,.47);
                float rim=smoothstep(.27,.66,length(ray*float2(1.12,1)));
                float3 drops=(Bead(uv,7,_RideGlass.z) + Bead(uv+.231,12,_RideGlass.z*.86)*.52)*(.43+.57*rim);
                float bead=saturate(drops.z)*rain;
                float mist=rain*(.10+.72*rim)*(.85+.15*sin(uv.x*13+uv.y*7+_RideGlass.z*.17));
                float2 offset=drops.xy * rain * .009;
                float2 travel=ray * (flow*rim*.051);
                float2 fogRadius=mist*float2(.005/_RideGlass.w,.005);
                float2 p=uv+offset;
                half3 color=SampleSceneColor(p)*.28;
                color+=SampleSceneColor(p-travel*.45+fogRadius)*.24;
                color+=SampleSceneColor(p-travel*.78-fogRadius)*.24;
                color+=SampleSceneColor(p-travel+float2(fogRadius.x,-fogRadius.y))*.24;
                color=lerp(color,half3(.72,.80,.81),mist*.22);
                color+=bead*(.016+.085*saturate(-drops.x-drops.y));
                float opacity=saturate(flow*rim*.68 + mist*.65 + bead*.69);
                float streak = SpeedStreak(uv,flow) * (.32 + .38*flow);
                float combined = opacity + streak * (1-opacity);
                half3 glint = lerp(half3(.52,.61,.62),half3(.97,.96,.83),saturate(dot(color,half3(.28,.56,.16))*2));
                return half4(lerp(color,glint,streak/max(.001,combined)),combined);
            }
            ENDHLSL
        }
    }
}
