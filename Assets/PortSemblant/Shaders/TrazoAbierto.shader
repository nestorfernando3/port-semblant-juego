// Círculo de pincel seco que nunca se cierra. Mira siempre a la cámara: sin rostro ni espalda.
Shader "PortSemblant/TrazoAbierto"
{
    Properties
    {
        _Apertura ("Apertura", Range(0.06, 0.6)) = 0.22
        _Giro ("Giro", Float) = 0.95
        _Movimiento ("Movimiento", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" "RenderType" = "Transparent" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Tinta.hlsl"
            #include "Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Apertura, _Giro, _Movimiento;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 p : TEXCOORD0; float niebla : TEXCOORD1; };

            Paso Vert(Entrada e)
            {
                Paso s;
                float escala = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float3 centro = TransformObjectToWorld(float3(0, 0, 0));
                // Billboard puro en espacio de vista: conserva la lectura circular abierta desde cualquier ángulo rasante.
                float3 vista = TransformWorldToView(centro) + float3((e.uv - 0.5) * escala, 0);
                s.posCS = TransformWViewToHClip(vista);
                s.p = (e.uv - 0.5) * 2.0;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float calma = 1.0 - _PSReducirMovimiento;
                float t = _Time.y * 0.24 * calma;
                // Leve pulso manual del trazo a 4 fps para armonizar con PasadaDeTinta (calmado al reducir movimiento).
                float turno = floor(_Time.y * 4.0) * 0.37 * calma;
                float2 p = s.p * float2(1.10, 1.0);
                float radio = length(p);
                float aperturaSegura = max(_Apertura, 0.08);                        // nunca se cierra del todo
                float angulo = frac((atan2(p.y, p.x) + _Giro) / TWO_PI + 1.0);      // 0 a 1 a lo largo del trazo
                float largo = 1.0 - aperturaSegura;
                float avance = angulo / largo;                                      // mayor que 1: hueco abierto

                float pulso = (Mancha(float3(p * 2.3, t + turno * 0.05)) - 0.5) * 0.13;
                float grosor = lerp(0.19, 0.075, saturate(avance)) + _Movimiento * 0.015; // cargado al inicio, seco y legible al final
                float linea = 1.0 - smoothstep(grosor * 0.50, grosor, abs(radio - 0.67 + pulso));
                float cerdas = Ruido(float3(radio * 48.0, angulo * 8.0, 1.0 + turno * 0.15));
                float secoBruto = smoothstep(saturate(avance) * 0.74 - 0.26, saturate(avance) * 0.74 + 0.12, cerdas);
                float seco = lerp(lerp(0.48, 0.62, _Movimiento), 1.0, secoBruto);
                float extremos = smoothstep(0.0, 0.025, avance) * (1.0 - smoothstep(0.93, 1.00, avance));
                float tinta = linea * seco * extremos;

                // Papel visible en la cabeza también sobre fondos claros (reforzado en movimiento); de noche destaca en claro.
                float noche = saturate((0.76 - _PSNiebla) / 0.30);
                float ruidoVelo = Mancha(float3(p * 3.0, t + 5.0));
                float discoDia = 1.0 - smoothstep(0.48, 0.74, radio + pulso * 1.2);
                float veloDia = discoDia * (lerp(0.48, 0.62, _Movimiento) + 0.16 * ruidoVelo);
                float veloNoche = (1.0 - smoothstep(0.58, 0.88, radio + pulso * 1.5)) * (0.72 + 0.18 * ruidoVelo);
                float velo = lerp(veloDia, max(veloDia, veloNoche), noche);
                float haloDia = smoothstep(0.46, 0.67, radio) * (1.0 - smoothstep(0.67, 0.80, radio)) * (1.0 - noche) * (0.18 + 0.08 * _Movimiento);
                float alfa = saturate(tinta * 0.96 + max(velo, haloDia) * (1.0 - tinta));
                float sombraPapel = (0.06 + haloDia * 1.25) * (1.0 - noche);
                half3 color = ValorAColor(saturate(1.0 - sombraPapel - saturate(tinta / max(alfa, 0.001))));
                return half4(MixFog(color, s.niebla), alfa);
            }
            ENDHLSL
        }
    }
}
