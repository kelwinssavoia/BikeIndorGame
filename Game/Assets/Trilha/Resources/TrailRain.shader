Shader "Trilha/Chuva"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float depth : TEXCOORD1;
            };

            Varyings vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position.xyz);
                o.uv = uv;
                o.depth = o.position.w;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 edge = abs(i.uv * 2 - 1);
                float opacity = (1 - edge.x * edge.x) * (1 - edge.y * edge.y);
                // Nearby stretched billboards can cover the rider and the pursuing jaguar.
                return half4(.65, .80, .9, .36 * opacity * smoothstep(1.6, 4.2, i.depth));
            }
            ENDHLSL
        }
    }
}
