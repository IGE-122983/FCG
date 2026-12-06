// Brilho aditivo na borda de um planeta (efeito Fresnel) para simular a atmosfera.
// Carregado via Shader.Find("SistemaPlanetario/Atmosfera"): deve constar em
// Always Included Shaders (ou numa pasta Resources) para ser incluído no build final.
Shader "SistemaPlanetario/Atmosfera"
{
    Properties
    {
        _Cor ("Cor", Color) = (0.35, 0.63, 1, 1)
        _Potencia ("Potencia (largura da borda)", Float) = 2.6
        _Intensidade ("Intensidade", Float) = 1.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend One One      // aditivo
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Cor;
            float _Potencia;
            float _Intensidade;

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float3 normal : TEXCOORD0;   // normal em coordenadas do mundo
                float3 vista  : TEXCOORD1;   // direção do ponto para a câmara
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.vista = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float f = 1.0 - saturate(dot(normalize(i.normal), normalize(i.vista)));
                f = pow(f, _Potencia);
                return fixed4(_Cor.rgb * f * _Intensidade, 1);
            }
            ENDCG
        }
    }
}
