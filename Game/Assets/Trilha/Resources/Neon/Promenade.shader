Shader "Trilha/Orla"
{
    Properties {
        _Marquees("Letreiros", 2D) = "white" {}
        _Pavement("Asfalto", 2D) = "gray" {}
        _Surfaces("Reboco, calçada e casca", 2D) = "gray" {}
        _Interiors("Interiores", 2D) = "gray" {}
        _Mask("Oclusão e rugosidade", 2D) = "white" {}
    }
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
            struct Input { float3 p:POSITION; float3 n:NORMAL; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 world:TEXCOORD1; float3 n:TEXCOORD2; half4 color:COLOR; float2 uv:TEXCOORD3; };
            TEXTURE2D(_Marquees); SAMPLER(sampler_Marquees);
            TEXTURE2D(_Pavement); SAMPLER(sampler_Pavement);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            TEXTURE2D(_Surfaces); SAMPLER(sampler_Surfaces);
            TEXTURE2D(_Interiors); SAMPLER(sampler_Interiors);
            float _NeonBeat;
            Vary vert(Input a)
            {
                Vary o; o.p=a.p; o.world=TransformObjectToWorld(a.p); o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(a.n); o.color=a.color; o.uv=a.uv; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(31.41,84.67)))*17543.21); }
            float stripe(float d,float w) { return 1-smoothstep(w,w+max(fwidth(d),.001),abs(d)); }

            half4 frag(Vary i):SV_Target
            {
                float3 p=i.p, n=normalize(i.n), v=normalize(_WorldSpaceCameraPos-i.world);
                float3 ivory=float3(1,.74,.46), sky=float3(.22,.34,.47);
                int kind=(int)round(i.color.a*255);
                float along=abs(n.x)>.65 ? p.z : p.x;
                float3 c=i.color.rgb*(float3(.24,.32,.43)+float3(.34,.27,.19)*saturate(dot(n,normalize(float3(-.6,.75,-.35)))));
                // Lamp pools are fixed to the block, including across its wrapping seam.
                float lampZ=frac((p.z-19.4)/24+.5)*24-12;
                float2 toLamp=float2(abs(p.x)-6.59,lampZ);
                float pool=exp(-dot(toLamp*float2(.29,.31),toLamp*float2(.29,.31)));
                if(kind==1)
                {
                    float2 st=p.xz*.5;
                    float3 albedo=SAMPLE_TEXTURE2D(_Pavement,sampler_Pavement,st).rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    albedo=LinearToSRGB(albedo);
                    #endif
                    float2 mask=SAMPLE_TEXTURE2D(_Mask,sampler_Mask,st).rg;
                    float roughness=mask.g;
                    float grit=dot(albedo,float3(.30,.59,.11));
                    float sheen=saturate(1.15-roughness)*(.3+.7*pow(1-saturate(v.y),3));
                    float streak=exp(-abs(toLamp.x+sin(p.z*.72)*.22)*1.35)*exp(-abs(lampZ)*.23);
                    c=albedo*(float3(.26,.33,.41)+ivory*pool*.76);
                    c+=ivory*(pool*.032+sheen*streak*(.22+grit));
                    float edge=stripe(abs(p.x)-1.52,.036);
                    float dash=stripe(abs(p.x)-5.62,.044)*step(4.5,frac(p.z/8)*8);
                    c=lerp(c,float3(.73,.72,.63)*(.64+pool*.26),saturate(edge*.82+dash)*(.48+grit));
                    // The cyclist remains at the origin as the road moves.
                    float2 contact=(i.world.xz-float2(.05,-.08))*float2(2.9,.95);
                    c*=1-.66*exp(-dot(contact,contact));
                }
                else if(kind==2 && abs(n.y)<.65)
                {

                    float2 tile=float2(along/2.10,(p.y-.16)/3.2);
                    float2 f=frac(tile), id=floor(tile);
                    float seed=hash(id+floor(p.xz*.025));
                    float2 inset=float2(.17,.20);
                    float2 border=min(f,1-f)-inset;
                    float window=smoothstep(0,max(.003,fwidth(tile.x)),min(border.x,border.y));
                    float shift=clamp(dot(v,abs(n.x)>.65 ? float3(0,0,1) : float3(1,0,0))*.16,-.16,.16);
                    float room=frac(f.x+shift+seed);
                    float curtain=.68+.32*smoothstep(.14,.25,room)*(.65+.35*cos(room*37));
                    float light=smoothstep(.35,.84,seed);
                    float3 glass=lerp(sky*.43,lerp(float3(.89,.56,.33),float3(.91,.76,.55),seed)*curtain,light);
                    glass*=.73+.27*f.y;
                    glass*=1-.58*stripe(f.x-.5,.017);
                    glass*=1-.43*stripe(f.y-.69,.014);
                    c*=.79+.21*smoothstep(0,.10,min(f.x,1-f.x));
                    float2 roomUV=(floor(float2(seed*2,frac(seed*41)*2))+float2(frac(f.x+shift*.42),f.y))*.5;
                    float3 roomColor=SAMPLE_TEXTURE2D(_Interiors,sampler_Interiors,roomUV).rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    roomColor=LinearToSRGB(roomColor);
                    #endif
                    glass*=lerp(1,.64+roomColor*.45,light);
                    float uplight=exp(-abs(frac(along/6.4+.5)-.5)*5.4)*exp(-abs(p.y-4.1)*.21);
                    c+=i.color.rgb*ivory*uplight*.39;
                    float plaster=SAMPLE_TEXTURE2D(_Surfaces,sampler_Surfaces,float2(along,p.y)*.46).r;
                    c*=(.72+.28*smoothstep(.04,.32,f.y))*(.67+.65*plaster);
                    c=lerp(c,glass,window);
                }
                else if(kind==5)
                {
                    float2 uv=i.uv;
                    float2 cell=floor(clamp(uv,.001,.999)*2)*.5;
                    uv=clamp(uv+float2(v.z*.025,.008*v.y),cell+.002,cell+.498);
                    float3 room=SAMPLE_TEXTURE2D(_Interiors,sampler_Interiors,uv).rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    room=LinearToSRGB(room);
                    #endif
                    float reflection=.22+.34*pow(1-abs(dot(n,v)),3);
                    c=lerp(room*float3(.93,.84,.75),sky*.63,reflection);
                }
                else if(kind==3) c=i.color.rgb*(.94+.035*_NeonBeat);
                else if(kind==4)
                {
                    half4 sign=SAMPLE_TEXTURE2D(_Marquees,sampler_Marquees,i.uv);
                    clip(sign.a-.2);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    sign.rgb=LinearToSRGB(sign.rgb);
                    #endif
                    c=sign.rgb*.92;
                }
                else if(kind==6)
                {
                    float2 tile=abs(frac(p.xz*float2(.85,.65)+.5)-.5);
                    c*=.76+.24*smoothstep(.008,.028,min(tile.x,tile.y));
                    float slab=SAMPLE_TEXTURE2D(_Surfaces,sampler_Surfaces,p.xz*.62).g;
                    c=(c+pool*ivory*.21)*(.56+.77*slab);
                }
                else if(kind==9)
                {
                    float bark=SAMPLE_TEXTURE2D(_Surfaces,sampler_Surfaces,float2(along*2,p.y*.65)).b;
                    c=(c+ivory*.12*exp(-p.y*.32))*(.48+1.1*bark);
                }
                else if(kind==10)
                {
                    c+=float3(.12,.15,.075)*saturate(.4+.6*abs(n.y));
                }
                else if(kind==8)
                {
                    float wave=.5+.5*sin(p.z*2.8+p.x*.7+sin(p.x*2.5));
                    c=sky*(.55+.12*wave)+ivory*pow(wave,16)*.08;
                }
                float haze=1-exp(-max(0,length(i.world-_WorldSpaceCameraPos)-14)*.009);
                c=lerp(c,float3(.24,.31,.39),haze*.91);
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(saturate(c));
                #endif
                return half4(c*(kind==3 ? 1.45 : 1),1);
            }
            ENDHLSL
        }
    }
}
