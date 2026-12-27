Shader "Cantera/Solido" {
  Properties { _Color ("Color", Color) = (1,1,1,1) }
  SubShader { Tags { "RenderType"="Opaque" }
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Color;
      struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); return o; }
      fixed4 frag(v2f i) : SV_Target {
        float luz = 0.55 + 0.45 * saturate(dot(normalize(i.n), normalize(float3(0.4, 0.9, -0.3))));
        return fixed4(_Color.rgb * luz, 1);
      }
      ENDCG
    }
  }
}
