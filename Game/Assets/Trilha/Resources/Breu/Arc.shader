Shader "Breu/Lightning"
{
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent"}
  Pass{
   Blend One One
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _BreuStorm;
   struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
   V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
     V o;o.p=TransformObjectToHClip(p.xyz);o.uv=uv;return o;
   }
   half4 frag(V i):SV_Target{
     float r=abs(i.uv.x-.5)*2;
     float power=exp(-r*6)*.85+exp(-r*35)*4.8;
     return half4(half3(.54,.76,1)*power*_BreuStorm.y,0);
   }
   ENDHLSL
  }
 }
}
