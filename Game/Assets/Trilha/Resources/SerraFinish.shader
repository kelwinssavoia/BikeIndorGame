Shader "Trilha/Serra"
{
 Properties {
  _Uniforms("Uniformes",2D)="black"{}
  [HideInInspector] _KitStyles("Modelos por peça",Vector)=(0,0,0,0)
  _KitRegions("Camisa, bermuda, sapatilhas e capacete",2D)="black"{}
  _BaseMap("Cor",2D)="white"{}
  _NormalMap("Normal",2D)="bump"{}
  _MetalRough("Superfície",2D)="white"{}
  [HideInInspector] _JerseyColor("Camisa",Vector)=(0,0,0,0)
  [HideInInspector] _ShortsColor("Bermuda",Vector)=(0,0,0,0)
  [HideInInspector] _ShoeColor("Sapatilhas",Vector)=(0,0,0,0)
  [HideInInspector] _HelmetColor("Capacete",Vector)=(0,0,0,0)
 }
 SubShader {
  Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_local _ RIDER_KIT
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #define TRAIL_RIDER_MATERIAL
   #include "Assets/Trilha/Shaders/RiderKit.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
   TEXTURE2D(_MetalRough); SAMPLER(sampler_MetalRough);
   float4 _TrailSun,_TrailSunColor,_TrailAmbient,_TrailHorizon,_TrailClimate,_LampPosition,_LampForward;
   float _BreuDust;
   TEXTURE2D(_DirtScan); SAMPLER(sampler_DirtScan);
   struct Input {float2 panel:TEXCOORD1;float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;};
   struct V {float2 panel:TEXCOORD4;float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;};
   V Vert(Input i) {
    V o;o.panel=i.panel;o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(i.n);
    o.t=float4(TransformObjectToWorldDir(i.t.xyz),i.t.w*GetOddNegativeScale());o.uv=i.uv;return o;
   }
   half4 Frag(V i):SV_Target {
    float3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    #ifdef RIDER_KIT
    base=ApplyRiderKit(base,i.uv,i.panel);
    #endif
    if(_BreuDust>.5){
        float2 cloth=i.uv*6.3;
        float grit=SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,cloth).r;
        float stains=SAMPLE_TEXTURE2D(_DirtScan,sampler_DirtScan,cloth*.39).g;
        float mud=smoothstep(.15,.34,grit*.56+stains*.94);
        float grey=dot(base,float3(.32,.56,.12));
        base=lerp(lerp(base,grey*float3(.89,.85,.72),.52)*.68,float3(.16,.087,.037)*(.21+grit*2.8),mud*.87);
    }
    float2 mr=SAMPLE_TEXTURE2D(_MetalRough,sampler_MetalRough,i.uv).gb;
    float3 normal=SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,i.uv).rgb*2-1;
    float3 n=normalize(i.n),t=normalize(i.t.xyz);
    n=normalize(t*normal.x+cross(n,t)*i.t.w*normal.y+n*max(.1,normal.z));
    float3 v=SafeNormalize(_WorldSpaceCameraPos-i.w),l=_TrailSun.xyz;
    float shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
    shadow=lerp(shadow,1,GetMainLightShadowFade(i.w));
    float3 sun=_TrailSunColor.rgb*_TrailSunColor.rgb;
    float3 ambient=_TrailAmbient.rgb*_TrailAmbient.rgb;
    float sky=saturate(n.y*.5+.5), wet=_TrailClimate.x;
    float3 light=ambient*(.65+.9*sky)+sun*(.13+1.26*saturate(dot(n,l))*shadow);
    float rough=clamp(mr.x-wet*.13,.18,.95);
    float spec=pow(saturate(dot(n,SafeNormalize(l+v))),exp2(9-7*rough));
    float3 f0=lerp(.045,base,mr.y);
    float3 c=base*light*(1-.49*mr.y)+f0*(sun*spec*shadow*2+ambient*(.2+.65*sky));
    float3 ray=i.w-_LampPosition.xyz;
    c+=base*float3(1,.85,.64)*smoothstep(.84,.98,dot(SafeNormalize(ray),_LampForward.xyz))*(1-smoothstep(8,38,length(ray)))*_TrailClimate.w;
    c=lerp(c,_TrailHorizon.rgb*_TrailHorizon.rgb,1-exp(-max(0,distance(i.w,_WorldSpaceCameraPos)-9)*_TrailClimate.z));
    return half4(c,1);
   }
   ENDHLSL
  }
  UsePass "Trilha/Sunlit valley/ShadowCaster"
 }
}
