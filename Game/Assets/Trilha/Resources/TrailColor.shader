Shader "Trilha/Sunlit valley"
{
    Properties { [NoScaleOffset] _Coat("Pelagem", 2D) = "white" {} }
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
            #pragma multi_compile_local _ JAGUAR_COAT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Coat); SAMPLER(sampler_Coat);
            TEXTURE2D(_TrailSigns); SAMPLER(sampler_TrailSigns);
            TEXTURE2D(_DirtScan); SAMPLER(sampler_DirtScan);
            TEXTURE2D(_ForestScan); SAMPLER(sampler_ForestScan);
            TEXTURE2D(_DirtNormal); SAMPLER(sampler_DirtNormal);
            TEXTURE2D(_CliffScan); SAMPLER(sampler_CliffScan);
            float4 _TrailSun, _TrailAmbient, _TrailSunColor, _TrailHorizon, _TrailClimate, _TrailClock;
            float _TrailAlarm;
            float4 _LampPosition, _LampForward;
            struct Input {float4 pos:POSITION; float3 n:NORMAL; half4 col:COLOR; float2 uv:TEXCOORD0;};
            struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 col:TEXCOORD2; float2 uv:TEXCOORD3;};
            V Vert(Input v){
                V o;o.world=TransformObjectToWorld(v.pos.xyz);o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.n);o.col=v.col;o.uv=v.uv;return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 n=normalize(i.n), wp=i.world+float3(0,0,_TrailClock.x);
                float3 albedo=i.col.rgb;
                int type=(int)round(i.col.a*255);
                #if defined(JAGUAR_COAT)
                type=6;
                albedo=LinearToSRGB(SAMPLE_TEXTURE2D(_Coat,sampler_Coat,i.uv).rgb);
                #endif
                float wet=_TrailClimate.x,night=_TrailClimate.y;
                float3 eye=SafeNormalize(_WorldSpaceCameraPos-i.world);
                float grain=0;
                if(type==7){
                    albedo=LinearToSRGB(SAMPLE_TEXTURE2D(_TrailSigns,sampler_TrailSigns,i.uv).rgb);
                }else if(type==1){
                    float2 uv=i.uv*float2(.35,.32);
                    half3 soil=LinearToSRGB(SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,uv).rgb);
                    half3 worn=LinearToSRGB(SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,uv.yx*.37+.31).rgb);
                    grain=dot(soil,half3(.28,.57,.15));
                    float lanes=abs(frac((i.uv.x+.10*sin(i.uv.y*.29+i.uv.x)+.04*sin(i.uv.y*.65))/2.25+.5)-.5)*2.25;
                    float rut=1-smoothstep(.025,.16,abs(lanes-.19));
                    albedo=half3(1,.555,.337)*(.64+grain*.53+dot(worn,half3(.13,.18,.09))*.77)*(1-rut*(.045+.075*smoothstep(.25,.6,worn.g)));
                    // Keep the scanned gravel color and build three compacted tire paths into it.
                    float wornLine=1-smoothstep(.22,.92,lanes);
                    float3 gravel=lerp(float3(.30,.24,.17)+soil*.60,float3(.52,.34,.22)+soil*.48,wornLine);
                    albedo=lerp(albedo,gravel*(.83+.25*worn.r),.78);
                    float verge=smoothstep(2.83,3.52,abs(i.uv.x))*(.38+.45*worn.g);
                    albedo=lerp(albedo,float3(.35,.36,.22)*(.74+soil*.58),verge);
                    // Short weathered lime marks identify the lane boundaries on solid ground.
                    float laneEdge=abs(abs(i.uv.x)-1.125+.012*sin(i.uv.y*3.1));
                    float stripe=(1-smoothstep(.019,.046,laneEdge))*(1-smoothstep(.10,.16,frac(i.uv.y*.20)));
                    albedo=lerp(albedo,float3(.83,.76,.58),stripe*(.36+.46*grain));
                    float3 bump=LinearToSRGB(SAMPLE_TEXTURE2D(_DirtNormal,sampler_DirtNormal,uv).rgb)*2-1;
                    n=normalize(float3(n.x+bump.x*.46,abs(n.y),n.z+bump.y*.46));
                    albedo*=1-wet*.31;
                }else if(type==2 || type==3){
                    float2 uv=(wp.xz+float2(wp.y*.38,wp.y*.7))*(type==2?.26:.35);
                    float3 surface=LinearToSRGB(SAMPLE_TEXTURE2D(_ForestScan,sampler_ForestScan,uv).rgb);
                    albedo*=.72+dot(surface,float3(.26,.48,.21))*.73;
                    if(type==2){
                        n.y=abs(n.y);
                        albedo=lerp(albedo,float3(.26,.33,.19)+surface*float3(.37,.39,.27),.60);
                    }
                    if(type==3){
                        float cliff=smoothstep(.25,.75,1-abs(n.y));
                        float2 faceUV=float2(abs(n.x)>abs(n.z) ? wp.z : wp.x,wp.y)*.24;
                        float3 rock=LinearToSRGB(SAMPLE_TEXTURE2D(_CliffScan,sampler_CliffScan,faceUV).rgb);
                        albedo=lerp(albedo,rock*float3(.92,.85,.73)+albedo*.13,cliff);
                        float seams=sin(wp.z*1.56+wp.x*1.3+wp.y*.48+sin(wp.z*.76));
                        albedo*=.88+.12*smoothstep(-.82,-.68,seams);
                    }
                }else if(type==4 || type==5){
                    float phase=_TrailClock.y;
                    float flow=type==4?wp.z*2+wp.x*.7-phase:wp.y*9+phase*5+wp.z*1.6;
                    float ripple=sin(flow+sin(wp.x*2.1+phase))*cos(wp.z*1.8-phase*.8);
                    float2 uv=wp.xz*.19+float2(phase*.025,-phase*.038);
                    float ripples=LinearToSRGB(SAMPLE_TEXTURE2D(_DirtNormal,sampler_DirtNormal,uv).rgb).g;
                    if(type==4){
                        float fresnel=pow(1-saturate(eye.y),3);
                        albedo=lerp(float3(.10,.29,.27),_TrailHorizon.rgb*.76,fresnel);
                        albedo+=(ripples-.45)*.10+smoothstep(.87,.98,ripple)*.035;
                    } else albedo=lerp(float3(.38,.53,.49),float3(.84,.89,.80),saturate(.25+ripple*.3+ripples*.7));
                    n=normalize(float3(.11*ripple,type==4?1:.48,.13*cos(flow)));
                }
                float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world));
                shadow=lerp(shadow,1,GetMainLightShadowFade(i.world));
                float ndl=saturate(dot(n,_TrailSun.xyz));
                float sky=saturate(n.y*.48+.52);
                float3 lit=albedo*(_TrailAmbient.rgb*(.64+.26*sky)+_TrailSunColor.rgb*(.10+.71*ndl)*lerp(.15,1,shadow));
                // Warm ground bounce preserves the orange jersey and separates lit and shaded rock faces.
                if(type==6) lit+=albedo*float3(.29,.21,.14)*(1-night)*(.85-.38*wet);
                if(type==3) lit+=albedo*float3(.12,.07,.035)*(1-night);
                float3 h=SafeNormalize(_TrailSun.xyz+eye);
                if(type==4||type==5||type==1)
                    lit+=_TrailSunColor.rgb*pow(saturate(dot(n,h)),32)*shadow*(type==1?wet*.32:.42);
                float3 toPoint=i.world-_LampPosition.xyz;
                float range=length(toPoint);
                float alignment=dot(toPoint/max(.001,range),_LampForward.xyz);
                float beam=.54*smoothstep(.85,.98,alignment)+.46*smoothstep(.965,.999,alignment);
                float lamp=beam*(1-smoothstep(12,36,range))*_TrailClimate.w;
                lit+=albedo*float3(.97,.91,.79)*lamp*(.28+night*.73);
                // Reflective sign enamel stays readable in shadow and catches the headlamp.
                if(type==7) lit=max(lit,albedo*(.73-.44*night+.58*lamp));
                if(type==8) lit=albedo*(1.07+.08*sin(_TrailClock.y*11));
                #if defined(JAGUAR_COAT)
                float rim=pow(1-saturate(dot(eye,n)),2.8);
                lit+=albedo*(.065+rim*.20)*(1-night*.65);
                #else
                lit=lerp(lit,dot(lit,float3(.27,.59,.14))*float3(1.06,.97,.91),_TrailAlarm*.17);
                #endif
                float fog=1-exp(-max(0,length(i.world-_WorldSpaceCameraPos)-8)*_TrailClimate.z);
                float3 rgb=lerp(lit,_TrailHorizon.rgb,fog*.9);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=SRGBToLinear(saturate(rgb));
                #endif
                return half4(rgb,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float4 p:POSITION,float3 normal:NORMAL):SV_POSITION{
                float3 w=TransformObjectToWorld(p.xyz), n=TransformObjectToWorldNormal(normal);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w,n,_LightDirection)));
            }
            half4 frag():SV_Target{return 0;}
            ENDHLSL
        }
    }
}
