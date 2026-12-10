Shader "Trilha/Poeira fina" {
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass { Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
 float4 _TrailAmbient,_TrailSunColor,_TrailClimate;
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR){V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv*2-1;o.color=col;return o;}
 half4 frag(V i):SV_Target{
     float2 p=i.uv;float r=length(p+float2(.06*sin(5*p.y+1),.07*sin(6*p.x)));
     float alpha=pow(saturate(1-r*r),2)*i.color.a*.44;
     float3 c=float3(.94,.65,.44)*(_TrailAmbient.rgb*.68+_TrailSunColor.rgb*.59);
     #ifndef UNITY_COLORSPACE_GAMMA
     c=SRGBToLinear(c);
     #endif
     return half4(c,alpha);
 }
 ENDHLSL
 }}}
