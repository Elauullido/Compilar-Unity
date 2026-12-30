// Televisor viejo: estatica cuando nadie habla, lineas y la imagen del titere
Shader "Cerrojo/Pantalla"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Voz, _T;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x += sin(uv.y * 40.0 + _T * 9.0) * 0.004;
                float n = frac(sin(dot(floor(uv * float2(160, 90)) + floor(_T * 24.0), float2(12.9898, 78.233))) * 43758.5453);
                float3 c = lerp(n.xxx * 0.22, tex2D(_MainTex, uv).rgb * 1.5 + n * 0.08, _Voz);
                c *= 0.82 + 0.18 * sin(i.uv.y * 420.0);
                return fixed4(c * float3(0.9, 1.05, 0.92), 1);
            }
            ENDCG
        }
    }
}
