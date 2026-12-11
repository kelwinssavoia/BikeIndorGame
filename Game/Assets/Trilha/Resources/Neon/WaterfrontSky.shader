Shader "Trilha/Horizonte da orla"
{
    Properties { _Panorama("Orla", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 p:SV_POSITION; float3 dir:TEXCOORD0; };
            TEXTURE2D(_Panorama); SAMPLER(sampler_Panorama);
            V vert(float3 p:POSITION){V o;o.p=TransformObjectToHClip(p);o.dir=p;return o;}
            half4 frag(V i):SV_Target
            {
                float3 d=normalize(i.dir);
                float2 uv=float2(.544+atan2(d.x,d.z)/6.283185,.503+1.45*asin(clamp(d.y,-1,1))/3.14159);
                return half4(SAMPLE_TEXTURE2D(_Panorama,sampler_Panorama,float2(uv.x,saturate(uv.y))).rgb*half3(.40,.53,.72),1);
            }
            ENDHLSL
        }
    }
}
