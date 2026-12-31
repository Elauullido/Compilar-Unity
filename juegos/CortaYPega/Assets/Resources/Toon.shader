Shader "CyP/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Brillo ("Luz propia", Range(0,2)) = 0
        _Borde ("Grosor del borde", Range(0,0.1)) = 0.025
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        // contorno de caricatura
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Borde;
            struct V { float4 p : SV_POSITION; UNITY_FOG_COORDS(0) };
            V v(appdata_full a)
            {
                V o;
                float3 w = mul(unity_ObjectToWorld, a.vertex).xyz;
                float3 n = UnityObjectToWorldNormal(a.normal);
                float d = distance(w, _WorldSpaceCameraPos);
                w += n * _Borde * clamp(d / 9.0, 0.5, 2.2);
                o.p = mul(UNITY_MATRIX_VP, float4(w, 1));
                UNITY_TRANSFER_FOG(o, o.p);
                return o;
            }
            fixed4 f(V i) : SV_Target
            {
                fixed4 c = fixed4(0.15, 0.07, 0.19, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
        Cull Back
        CGPROGRAM
        #pragma surface surf Toon fullforwardshadows addshadow
        #pragma target 3.0
        fixed4 _Color;
        float _Brillo;
        struct Input { float4 color : COLOR; float3 viewDir; float3 worldPos; };
        half4 LightingToon(SurfaceOutput s, half3 lightDir, half atten)
        {
            half d = dot(s.Normal, lightDir) * atten;
            half r = smoothstep(0.0, 0.06, d) * 0.38 + smoothstep(0.45, 0.55, d) * 0.24 + 0.08;
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * r;
            c.a = 1;
            return c;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = _Color * IN.color;
            // grano suave para que las superficies no se vean planas
            float g = frac(sin(dot(floor(IN.worldPos.xz * 2.2), float2(12.9898, 78.233))) * 43758.5453);
            o.Albedo = c.rgb * (0.97 + g * 0.05);
            float borde = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 4);
            o.Emission = c.rgb * _Brillo + borde * 0.12;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
