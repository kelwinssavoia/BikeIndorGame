Shader "Breu/Front"
{
 Properties {_Sky("Sky",2D)="gray"{}}
 SubShader
 {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   TEXTURE2D(_Sky); SAMPLER(sampler_Sky);
   float4 _TrailSun,_TrailClock,_TrailHorizon,_BreuStorm,_TrailClimate,_BreuSun;
   struct V { float4 p:SV_POSITION;float3 d:TEXCOORD0; };
   V vert(float4 p:POSITION) {V o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
   float rnd(float a){return frac(sin(a*127.1+27.56)*41213.43);}
   float wave(float a){
     float m=floor(a);return lerp(rnd(m),rnd(m+1),frac(a))-.5;
   }
   float path(float y,float seed){
     return .078*wave(y*13+seed)+.035*wave(y*46+seed)+.013*wave(y*142+seed)+.006*wave(y*330+seed);
   }
   half4 frag(V i):SV_Target{
     float3 d=normalize(i.d),l=_TrailSun.xyz;
     float a=atan2(d.x,d.z),az=atan2(l.x,l.z);
     float2 uv=float2(.612+(a-az)/6.283185+_TrailClock.y*.00034,.536+asin(clamp(d.y,-1,1))*.38);
     float3 photo=SAMPLE_TEXTURE2D(_Sky,sampler_Sky,uv).rgb;
     float open=1-_BreuStorm.x;
     float rain=_TrailClimate.x;
     float bright=saturate(dot(d,l));
     float3 cloud=lerp(float3(.083,.112,.17),float3(.78,.85,.89),smoothstep(.12,.72,dot(photo,float3(.4,.43,.17))));
     cloud*=1-rain*.48;
     cloud=lerp(cloud,photo*float3(1.05,.8,.68),saturate(pow(bright,5)*.77*(1-rain)));
     float3 c=lerp(_TrailHorizon.rgb,cloud*open,smoothstep(.003,.26,d.y));
     c+=_BreuSun.rgb*(.33*pow(bright,26)+.55*pow(bright,800)+.65*smoothstep(.9998,.99998,bright));
     float x=sin(a-_BreuStorm.z),y=d.y;
     if(_BreuStorm.y>.002 && cos(a-_BreuStorm.z)>.1 && y>0){
       float bolt=x-path(y,_BreuStorm.w);
       float branch=abs(x-path(.19,_BreuStorm.w)+(.19-y)*.65-path(y,81)*.51);
       float width=max(.00085,fwidth(x));
       float lineGlow=1-smoothstep(0,width*1.6,abs(bolt));
       lineGlow+=step(y,.19)*(1-smoothstep(0,width,branch))*.57;
       c+=_BreuStorm.y*(float3(.48,.64,1)*(.44*exp(-abs(bolt)*19)+.55*exp(-abs(bolt)*130)+.29*exp(-abs(x)*3))+lineGlow*2.3);
     }
     #ifndef UNITY_COLORSPACE_GAMMA
       c=SRGBToLinear(saturate(c));
     #endif
     return half4(c,1);
   }
   ENDHLSL
  }
 }
}
