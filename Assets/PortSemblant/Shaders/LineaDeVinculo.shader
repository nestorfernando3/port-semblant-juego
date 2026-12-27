// Línea de vínculo: tinta temblorosa con filo de papel para leerse sobre postes oscuros cuando está activa,
// franja impresa rígida en aviso débil, y rastro tenue al quedar pintada en la ciudad.
Shader "PortSemblant/LineaDeVinculo"
{
    Properties
    {
        _Impreso ("Impreso (0 tinta, 1 simulacro)", Range(0, 1)) = 0
        _Opacidad ("Opacidad", Range(0, 1)) = 0.96
        _Pulso ("Pulso de aviso", Range(0, 1)) = 0
        _FiloPapel ("Filo de contraste en papel", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _PruebaZ ("Prueba Z", Float) = 4
        _ColorImpresoA ("Color impreso A", Color) = (0.66, 0.17, 0.27, 1)
        _ColorImpresoB ("Color impreso B", Color) = (0.87, 0.69, 0.32, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest [_PruebaZ] Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Tinta.hlsl"
            #include "Pintura.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Impreso;
                float _Opacidad;
                float _Pulso;
                float _FiloPapel;
                half4 _ColorImpresoA;
                half4 _ColorImpresoB;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; float niebla : TEXCOORD1; };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posCS = TransformObjectToHClip(e.posOS.xyz);
                s.uv = e.uv;
                s.niebla = ComputeFogFactor(s.posCS.z);
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float orilla = abs(s.uv.y - 0.5) * 2.0;

                // Tinta a mano: núcleo oscuro tembloroso a 4 Hz y filo sutil de papel para leerse sobre hierro oscuro.
                float pasoTiempo = floor(_Time.y * 4.0) * 1.37 * (1.0 - _PSReducirMovimiento);
                float temblor = (Ruido(float3(s.uv.x * 24.0, s.uv.y * 2.5, pasoTiempo)) - 0.5) * 0.38;
                float rotura = Ruido(float3(s.uv.x * 46.0, 1.3, 4.1));
                float nucleo = (1.0 - smoothstep(0.46, 0.68, orilla + temblor)) * smoothstep(0.06, 0.24, rotura);
                float filo = (1.0 - smoothstep(0.68, 0.96, orilla + temblor * 0.5)) * 0.62 * _FiloPapel;
                float alfaTinta = saturate(max(nucleo, filo));
                half3 papel = MixFog(ValorAColor(0.95), s.niebla);
                half3 tinta = MixFog(ValorAColor(0.02), s.niebla);
                half3 colorTinta = lerp(papel, tinta, saturate(nucleo / max(alfaTinta, 0.001)));

                // Simulacro: trazo rígido, sin grano ni temblor, en franjas magenta y amarillo al compás de la melodía.
                float alfaImpreso = step(orilla, 0.88);
                float banda = step(0.5, frac(s.uv.x * 9.0 - _Time.y * 2.1));
                half3 colorImpreso = lerp(_ColorImpresoA.rgb, _ColorImpresoB.rgb, banda * (0.50 + 0.50 * _Pulso));

                half3 color = lerp(colorTinta, colorImpreso, _Impreso);
                float alfa = lerp(alfaTinta, alfaImpreso, _Impreso) * _Opacidad;
                return half4(color, saturate(alfa));
            }
            ENDHLSL
        }
    }
}
