Shader "Cantera/Texto" {
  Properties { _MainTex ("Fuente", 2D) = "white" {} }
  SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Lighting Off Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex;
      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 c : COLOR; };
      v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.c = v.color; return o; }
      fixed4 frag(v2f i) : SV_Target { return fixed4(i.c.rgb, i.c.a * tex2D(_MainTex, i.uv).a); }
      ENDCG
    }
  }
}
