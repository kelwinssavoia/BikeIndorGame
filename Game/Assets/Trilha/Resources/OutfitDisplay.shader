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
            float4 _Contacts;
            float _FullBike;

            float Contact(float2 p, float2 center)
            {
                float2 d = (p - center) * float2(12, 92);
                return .62 * exp(-dot(d, d));
            }

            half4 frag(v2f_img input) : SV_Target
            {
                float2 p = input.uv;
                half4 subject = tex2D(_MainTex, p);
                // Some render pipelines discard the clear alpha on the last blit.
                float3 key = tex2D(_MainTex, float2(.01,.99)).rgb;
                float3 delta = subject.rgb - key;
                float cover = smoothstep(.00002, .00045, dot(delta, delta));
                float2 q = p - float2(.48, .55);
                float glow = saturate(1 - dot(q, q) * 2.05);
                float3 backdrop = lerp(float3(.026,.066,.080),float3(.196,.345,.342),glow);
                float2 a = _Contacts.xy, b = _Contacts.zw;
                float2 axis = normalize(b - a);
                float2 mid = p - .5 * (a+b);
                float2 d = float2(dot(mid, axis) * 2.75, dot(mid, float2(-axis.y,axis.x)) * 23);
                float floorLight = 1 - smoothstep(.08,.27,p.y);
                float3 floorColor = lerp(float3(.085,.152,.167),float3(.24,.38,.365),1-abs(p.x-.5)*1.5);
                backdrop = lerp(backdrop, floorColor, floorLight * _FullBike);
                backdrop *= 1 - _FullBike * (.37 * exp(-dot(d,d)) + Contact(p,a) + Contact(p,b));
                return half4(lerp(backdrop,subject.rgb,cover),1);
            }
            ENDCG
        }
    }
}
