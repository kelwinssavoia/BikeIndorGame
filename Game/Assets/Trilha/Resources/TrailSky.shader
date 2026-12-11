Shader "Trilha/Serra e nuvens"
{
    SubShader {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_ValleyPhoto); SAMPLER(sampler_ValleyPhoto);
            float4 _TrailSun,_TrailSunColor,_TrailZenith,_TrailHorizon,_TrailClimate,_TrailClock;
            struct V {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
            V vert(float4 p:POSITION){V o;o.pos=TransformObjectToHClip(p.xyz);o.dir=p.xyz;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.55);}
            float noise(float2 p){
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            float hills(float x,float scale,float off){
                float s=x*scale+off, f=frac(s);
                return lerp(hash(float2(floor(s),off)),hash(float2(floor(s)+1,off)),f);
            }
            half4 frag(V i):SV_Target{
                float3 d=normalize(i.dir);float t=saturate(d.y),night=_TrailClimate.y, rain=_TrailClimate.x;
                float3 c=lerp(_TrailHorizon.rgb,_TrailZenith.rgb,smoothstep(-.04,.52,t));
                float sun=max(0,dot(d,_TrailSun.xyz));
                c+=_TrailSunColor.rgb*(pow(sun,16)*.18+pow(sun,90)*.28)*(1-rain);
                c=lerp(c,lerp(float3(1,.97,.78),float3(.86,.91,.99),night),smoothstep(.9985,.9991,sun)*(1-rain));
                float2 p=d.xz/(max(.04,d.y)+.065)*1.25+float2(_TrailClock.y*.004,0);
                float cloud=noise(p)*.55+noise(p*2.1)*.29+noise(p*4.1)*.12+noise(p*8.2)*.04;
                float density=smoothstep(.48-rain*.20,.58-rain*.15,cloud)*smoothstep(.028,.12,t);
                float3 crest=lerp(lerp(float3(1,.94,.85),_TrailHorizon.rgb,.24),float3(.25,.32,.46),night);
                float3 base=lerp(_TrailZenith.rgb,_TrailHorizon.rgb,.55);
                c=lerp(c,lerp(base,crest,smoothstep(.47,.64,cloud)),density*(.86-rain*.2));
                float2 starUV=d.xz/(t+.4)*160;float star=hash(floor(starUV));
                c+=night*step(.988,star)*(1-smoothstep(.02,.11,length(frac(starUV)-.5)))*smoothstep(.04,.25,t)*.9;
                float az=atan2(d.x,d.z);
                for(int layer=0;layer<3;layer++){
                    float height=.03+.02*(2-layer)+hills(az,3.5+layer,17+layer)*(.14-layer*.023)+hills(az,12+layer,10+layer)*.038;
                    float3 tone=lerp(_TrailHorizon.rgb,lerp(float3(.29,.53,.58),float3(.075,.13,.20),night),.34+layer*.21);
                    tone*=.91+.10*hills(az,13+layer,layer+29);
                    tone=lerp(tone,_TrailHorizon.rgb,_TrailClock.z*.55*(1-smoothstep(0,.12,t)));
                    c=lerp(c,tone,1-smoothstep(height-.0015,height+.0015,d.y));
                }
                float2 panorama=float2(.53+az/6.283185,.5+asin(clamp(d.y,-1,1))/3.14159);
                float3 photo=SAMPLE_TEXTURE2D(_ValleyPhoto,sampler_ValleyPhoto,panorama).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                photo=LinearToSRGB(photo);
                #endif
                float3 dusk=lerp(float3(.98,1.0,1.01),float3(.25,.36,.57),night);
                float3 atmosphere=lerp(photo*dusk,_TrailHorizon.rgb,rain*.4);
                c=lerp(c,atmosphere,(1-_TrailClock.z)*(.78-.40*night)*smoothstep(-.10,.10,d.y));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
