// Filtro de imagen: gris frio, gamma y saturacion ajustables, vineta y grano
Shader "Cerrojo/Filtro"
{
    Properties { _MainTex ("", 2D) = "white" {} }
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
            float _Gamma, _Sat, _Gris, _Rojo, _T, _Verde;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                c = pow(saturate(c), 1.0 / _Gamma);
                float l = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(l.xxx, c, _Sat);
                // velo gris frio
                c = lerp(c, l * float3(0.93, 0.98, 1.04) + 0.035, _Gris);
                // tono de pelicula: sombras verdosas y enfermizas
                c = lerp(c, c * float3(0.9, 1.08, 0.82) + float3(0.0, 0.012, 0.0), _Verde);
                float2 d = i.uv - 0.5;
                float v = saturate(1.0 - dot(d, d) * 1.15);
                c *= v;
                float g = frac(sin(dot(i.uv * (1.0 + frac(_T)), float2(12.9898, 78.233))) * 43758.5453);
                c += (g - 0.5) * 0.035;
                c = lerp(c, float3(0.35, 0.0, 0.0), _Rojo * saturate(dot(d, d) * 3.0));
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
