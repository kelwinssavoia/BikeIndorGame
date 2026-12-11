Shader "Trilha/Faróis no asfalto"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float3 p:POSITION,float2 uv:TEXCOORD0){V o;o.p=TransformObjectToHClip(p);o.uv=uv;return o;}
            half4 frag(V i):SV_Target
            {
                float x=(i.uv.x-.5)*4.7, z=(i.uv.y-.5)*11.1+1.4;
                float shadow=exp(-pow(abs(x)/.95,4)-pow(abs(z)/2.10,6))*.66;
                float d=max(0,z-1.6), tail=max(0,-z-1.6);
                float beam=exp(-pow((abs(x)-.65)/(.22+.20*d),2)-d*.59)*smoothstep(1.45,2.22,z);
                float brake=exp(-pow((abs(x)-.65)/(.22+tail*.18),2)-tail*1.75)*smoothstep(1.6,2.18,-z);
                float3 c=lerp(float3(.017,.022,.029),float3(1,.82,.59),step(shadow,beam));
                c=lerp(c,float3(.95,.16,.07),step(max(beam,shadow),brake));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(c);
                #endif
                return half4(c,max(shadow,max(.24*beam,.30*brake)));
            }
            ENDHLSL
        }
    }
}
