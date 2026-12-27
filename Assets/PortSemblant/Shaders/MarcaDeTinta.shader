// Marca discreta de tinta: una gota pequeña que tiembla a 4 Hz sobre elementos enlazables;
// solo el elemento señalado crece con un breve trazo de pincel. Sin dianas ni círculos concéntricos.
Shader "PortSemblant/MarcaDeTinta"
{
    Properties
    {
        _Estado ("Estado (0 gota, 1 señalado, 2 punto libre)", Float) = 0
        _Opacidad ("Opacidad", Range(0, 1)) = 0.92
        _Pulso ("Pulso", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+6" "RenderType" = "Transparent" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Tinta.hlsl"
            #include "Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Estado;
                float _Opacidad;
                float _Pulso;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 p : TEXCOORD0; };

            Paso Vert(Entrada e)
            {
                Paso s;
                float escala = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float3 centro = TransformObjectToWorld(float3(0, 0, 0));
                float3 vista = TransformWorldToView(centro) + float3((e.uv - 0.5) * escala, 0);
                s.posCS = TransformWViewToHClip(vista);
                s.p = (e.uv - 0.5) * 2.0;
                return s;
            }

            // Gota orgánica ligeramente alargada hacia abajo, como tinta recién posada en el papel.
            float DistanciaGota(float2 p)
            {
                float2 q = p;
                q.y -= 0.08;
                float estrechar = lerp(1.18, 0.86, saturate((q.y + 0.6) * 0.8));
                q.x *= estrechar;
                return length(q);
            }

            half4 Frag(Paso s) : SV_Target
            {
                float paso = floor(_Time.y * 4.0) * 1.19 * (1.0 - _PSReducirMovimiento);
                float temblor = (Ruido(float3(s.p * 4.8, paso)) - 0.5) * 0.16;
                float d = DistanciaGota(s.p) + temblor;

                half3 tinta = ValorAColor(0.02);
                half3 papel = ValorAColor(0.95);

                // Estado 2: punto de tinta libre (punta de pluma viva).
                if (_Estado > 1.5)
                {
                    float gota = 1.0 - smoothstep(0.32, 0.46, d);
                    float bordePapel = (1.0 - smoothstep(0.46, 0.64, d)) * 0.72;
                    float alfa = saturate(max(gota, bordePapel));
                    half3 col = lerp(papel, tinta, saturate(gota / max(alfa, 0.001)));
                    return half4(col, alfa * _Opacidad);
                }

                // Estado 1: elemento señalado (gota más llena y un breve trazo de pincel al costado).
                if (_Estado > 0.5)
                {
                    float gota = 1.0 - smoothstep(0.38, 0.54, d);
                    float bordePapel = (1.0 - smoothstep(0.54, 0.74, d)) * 0.68;

                    // Breve pincelada curva a un lado para indicar selección sin repetir el círculo de la cabeza.
                    float2 q = s.p - float2(0.42, 0.18);
                    float trazo = 1.0 - smoothstep(0.09, 0.17, abs(q.y - q.x * q.x * 0.6) + max(0.0, abs(q.x) - 0.32) * 1.4 + temblor * 0.5);

                    float marca = saturate(max(gota, trazo * 0.9));
                    float alfa = saturate(max(marca, bordePapel));
                    half3 col = lerp(papel, tinta, saturate(marca / max(alfa, 0.001)));
                    return half4(col, alfa * _Opacidad);
                }

                // Estado 0: gota discreta de tinta en reposo (sin anillos ni diana).
                float gotaBase = 1.0 - smoothstep(0.24, 0.38, d);
                float haloPapel = (1.0 - smoothstep(0.36, 0.52, d)) * 0.52;
                float alfaBase = saturate(max(gotaBase, haloPapel));
                half3 colBase = lerp(papel, tinta, saturate(gotaBase / max(alfaBase, 0.001)));
                return half4(colBase, alfaBase * _Opacidad);
            }
            ENDHLSL
        }
    }
}
