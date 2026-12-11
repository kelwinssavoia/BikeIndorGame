Shader "Trilha/Copas da serra"
{
 Properties { _Atlas("Espécies",2D)="white"{} }
 SubShader {
  Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline"}
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
  float4 _TrailSunColor,_TrailAmbient,_TrailHorizon,_TrailClimate,_TrailClock;
  struct A {float3 p:POSITION;float2 uv:TEXCOORD0;};
  struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;};
  V Vert(A a){
   V o;o.w=TransformObjectToWorld(a.p);o.uv=a.uv;
   float tip=frac(a.uv.y*4);
   float breeze=sin((o.w.z+_TrailClock.x)*.32+_TrailClock.y*1.27)+.36*cos(o.w.x*.47+_TrailClock.y*2.1);
   o.w.x+=breeze*tip*tip*(.033+.035*_TrailClimate.x);
   o.p=TransformWorldToHClip(o.w);return o;
  }
  ENDHLSL
  Pass{
   Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 Frag(V i):SV_Target{
    float4 col=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.uv);clip(col.a-.42);
    float shade=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
    float height=frac(i.uv.y*4);
    float3 light=_TrailAmbient.rgb*_TrailAmbient.rgb*(.80+.30*height)+_TrailSunColor.rgb*_TrailSunColor.rgb*(.26+.72*shade);
    float3 c=col.rgb*light;
    float fog=1-exp(-max(0,distance(_WorldSpaceCameraPos,i.w)-12)*_TrailClimate.z);
    return half4(lerp(c,_TrailHorizon.rgb*_TrailHorizon.rgb,fog),1);
   }
   ENDHLSL
  }
  Pass{
   Tags{"LightMode"="ShadowCaster"}
   ColorMask 0 ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Depth
   half4 Depth(V i):SV_Target{clip(SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.uv).a-.5);return 0;}
   ENDHLSL
  }
 }
}
