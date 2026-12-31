Shader "CyP/Filtro"
{
    Properties { _MainTex ("t", 2D) = "black" {} _Modo ("m", Float) = 0 _Zoom ("z", Float) = 1 _Mover ("x", Float) = 0 }
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float _Modo, _Zoom, _Mover;
            fixed4 f(v2f_img i) : SV_Target
            {
                float2 uv = (i.uv - 0.5) / _Zoom + 0.5 + float2(_Mover, 0);
                fixed4 c = tex2D(_MainTex, uv);
                float g = dot(c.rgb, float3(0.3, 0.59, 0.11));
                if (_Modo > 0.5 && _Modo < 1.5) c.rgb = g;
                else if (_Modo < 2.5 && _Modo > 1.5) c.rgb = g * float3(1.15, 0.93, 0.68) * (1 - 0.6 * dot(i.uv - 0.5, i.uv - 0.5));
                else if (_Modo < 3.5 && _Modo > 2.5) c.rgb = saturate(lerp(float3(g, g, g), c.rgb, 2.2));
                else if (_Modo < 4.5 && _Modo > 3.5) c.rgb = 1 - c.rgb;
                else if (_Modo < 5.5 && _Modo > 4.5)
                {
                    float3 s = 0;
                    for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++)
                        s += tex2D(_MainTex, uv + float2(x, y) * _MainTex_TexelSize.xy * 2.5).rgb;
                    c.rgb = s / 25;
                }
                else if (_Modo > 5.5) c.rgb = c.gbr;
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
}
