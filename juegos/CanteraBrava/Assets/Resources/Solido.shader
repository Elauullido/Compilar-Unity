Shader "Cantera/Solido" {
  Properties { _Color ("Color", Color) = (1,1,1,1) _Brillo ("Brillo", Range(0,1)) = 0 }
  SubShader {
    Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Lambert fullforwardshadows
    fixed4 _Color;
    half _Brillo;
    struct Input { float3 worldPos; };
    void surf(Input IN, inout SurfaceOutput o) {
      o.Albedo = _Color.rgb;
      o.Emission = _Color.rgb * _Brillo;
    }
    ENDCG
  }
  Fallback "Diffuse"
}
