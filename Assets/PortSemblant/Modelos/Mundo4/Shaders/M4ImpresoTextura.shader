// Superficie impresa del Mundo 4 (Le Catalogue) integrada en el mundo 3D con prueba de profundidad:
// plana, sin luz, sin grano, sin niebla y sin contorno de tinta (DepthNormals.a = 0).
Shader "PortSemblant/Mundo4/ImpresoTextura"
{
    Properties
    {
        _MainTex ("Placa o cartel impreso", 2D) = "white" {}
        _Cede ("Cede ante el agua", Float) = 0
        _EstiloImpreso ("Tratamiento de lámina impresa", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "../../../Shaders/Zonas.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Cede;
            float _EstiloImpreso;
        CBUFFER_END

        struct Entrada
        {
            float4 posOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Paso
        {
            float4 posCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 posWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
        };

        Paso Vert(Entrada e)
        {
            Paso s;
            s.posWS = TransformObjectToWorld(e.posOS.xyz);
            s.posCS = TransformWorldToHClip(s.posWS);
            s.normalWS = TransformObjectToWorldNormal(e.normalOS);
            s.uv = e.uv * _MainTex_ST.xy + _MainTex_ST.zw;
            return s;
        }

        void Disolver(Paso s)
        {
            if (_Cede > 0.5) clip(0.5 - CoberturaEn(s.posWS, s.normalWS));
        }
        ENDHLSL

        Pass
        {
            Name "ImpresoTexturaMundo4"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Paso s) : SV_Target
            {
                Disolver(s);
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv);
                if (_EstiloImpreso > 0.5)
                {
                    // Aspecto de lámina impresa de Le Catalogue: tinta plana, contraste limpio y sin pincelada ni grano de papel.
                    half3 rgb = saturate(c.rgb);
                    half luma = dot(rgb, half3(0.299h, 0.587h, 0.114h));
                    half3 saturado = lerp(half3(luma, luma, luma), rgb, 1.18h);
                    half3 plano = floor(saturate(saturado) * 7.0h + 0.5h) / 7.0h;
                    half3 impreso = lerp(saturado, plano, 0.28h);
                    impreso = saturate((impreso - 0.5h) * 1.12h + 0.52h);
                    // Sutil tinte frío de papel estucado industrial (contrasta con el papel cálido pintado).
                    impreso *= half3(0.99h, 0.99h, 1.02h);
                    return half4(saturate(impreso), 1.0h);
                }
                return half4(c.rgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Paso s) : SV_Target { Disolver(s); return s.posCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s) : SV_Target
            {
                Disolver(s);
                return float4(normalize(s.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
