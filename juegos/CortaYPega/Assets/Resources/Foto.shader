Shader "CyP/Foto"
{
    Properties { _MainTex ("t", 2D) = "white" {} }
    SubShader { Tags { "Queue"="Transparent" } Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 f(v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                c.a *= smoothstep(0.5, 0.485, distance(i.uv, float2(0.5, 0.5)));
                return c;
            }
            ENDCG
        }
    }
}
