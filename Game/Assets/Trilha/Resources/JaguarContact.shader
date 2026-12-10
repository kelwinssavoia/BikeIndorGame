Shader "Trilha/Contato das patas"
{
    Properties { _Strength("Contato", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off Offset -1,-1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Strength;
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(float4 position:POSITION,float2 uv:TEXCOORD0)
            {
                Output o; o.pos=TransformObjectToHClip(position.xyz); o.uv=uv*2-1; return o;
            }
            half4 frag(Output i):SV_Target
            {
                float radius=dot(i.uv,i.uv);
                float falloff=pow(saturate(1-radius),2.6);
                return half4(.055,.037,.023,.46*falloff*_Strength);
            }
            ENDHLSL
        }
    }
}
