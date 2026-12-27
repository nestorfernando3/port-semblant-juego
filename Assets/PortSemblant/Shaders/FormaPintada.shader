// Forma pintada propuesta sobre el propio letrero: dibujo a línea de tinta sobre papel con borde que responde al foco.
Shader "PortSemblant/FormaPintada"
{
    Properties
    {
        _MainTex ("Dibujo (R tinta, G aguada, B borde)", 2D) = "black" {}
        _Foco ("Enfocada", Range(0, 1)) = 0
        _Elegida ("Elegida", Range(0, 1)) = 0
        _Debil ("Aviso débil", Range(0, 1)) = 0
        _Pulso ("Pulso", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+4" "RenderType" = "Transparent" }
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Foco;
                float _Elegida;
                float _Debil;
                float _Pulso;
            CBUFFER_END

            struct Entrada { float4 posOS : POSITION; float2 uv : TEXCOORD0; };
            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posCS = TransformObjectToHClip(e.posOS.xyz);
                s.uv = e.uv;
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float paso = floor(_Time.y * 4.0) * 1.17 * (1.0 - _PSReducirMovimiento);
                float2 temblor = float2(
                    Ruido(float3(s.uv * 10.0, paso)) - 0.5,
                    Ruido(float3(s.uv * 10.0 + 7.1, paso)) - 0.5) * 0.008 * (1.0 - _Debil);

                float2 uv = saturate(s.uv + temblor);
                float4 dibujo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float grano = (Ruido(float3(s.uv * 54.0, 2.0)) - 0.5) * 0.06;

                // Borde dibujado a mano que se engrosa al señalar o elegir la tarjeta.
                float distBorde = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));
                float grosorMarco = lerp(0.032, 0.072, max(_Foco * 0.55, _Elegida));
                float marco = 1.0 - smoothstep(grosorMarco * 0.55, grosorMarco, distBorde);
                float recorte = smoothstep(0.004, 0.022, distBorde);

                half3 papel = ValorAColor(0.95 + grano);
                half3 aguada = ValorAColor(0.72 + grano);
                half3 tinta = ValorAColor(0.03);

                half3 color = lerp(papel, aguada, dibujo.g * 0.65);
                float trazo = saturate(max(dibujo.r, marco * (0.65 + 0.35 * max(_Foco, _Elegida))));
                color = lerp(color, tinta, trazo);

                // Si la propuesta se elige con firmeza débil, un filo impreso carmín y mostaza invade el borde.
                if (_Debil > 0.5)
                {
                    half3 impA = half3(0.392, 0.024, 0.060);
                    half3 impB = half3(0.730, 0.434, 0.084);
                    half3 imp = lerp(impA, impB, _Pulso * 0.5);
                    color = lerp(color, imp, marco * 0.92);
                }

                return half4(color, recorte * 0.97);
            }
            ENDHLSL
        }
    }
}
