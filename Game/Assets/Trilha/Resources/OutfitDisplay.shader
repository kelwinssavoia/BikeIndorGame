Shader "Trilha/Retrato de perfil"
{
    Properties { _MainTex("Retrato", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 frag(v2f_img input) : SV_Target
            {
                half3 portrait = tex2D(_MainTex, input.uv).rgb;
                return half4(portrait, 1);
            }
            ENDCG
        }
    }
}
