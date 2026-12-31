Shader "CyP/Recorte"
{
    Properties { _MainTex ("t", 2D) = "black" {} _Mascara ("m", 2D) = "white" {} _Alfa ("a", Float) = 1 }
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Mascara;
            float _Alfa;
            fixed4 f(v2f_img i) : SV_Target
            {
                fixed4 m = tex2D(_Mascara, i.uv);
                clip(m.a - 0.5);
                fixed4 c = m.r > 0.5 ? tex2D(_MainTex, i.uv) : fixed4(1, 1, 1, 1);
                c.a = _Alfa;
                return c;
            }
            ENDCG
        }
    }
}
