// Superficie pintada a pincel del Mundo 4 (nombres legibles, murales de pared/suelo y marcas de uso).
// Canal R = trazo principal de letra/dibujo, G = acento ornamental, B = máscara de recorte, A = textura de soporte.
// Se lee en grisalla antes de rehacer el signo y entra en acrílico denso al volver el color.
Shader "PortSemblant/Mundo4/PintadoTextura"
{
    Properties
    {
        _MainTex ("Trazo pintado (R trazo, G acento, B mascara, A soporte)", 2D) = "white" {}
        _ValorFondo ("Valor fondo grisalla", Range(0, 1)) = 0.84
        _ValorTrazo ("Valor trazo grisalla", Range(0, 1)) = 0.10
        [IntRange] _PigmentoFondo ("Pigmento fondo", Range(0, 3)) = 3
        [IntRange] _PigmentoTrazo ("Pigmento trazo", Range(0, 3)) = 0
        [IntRange] _PigmentoAcento ("Pigmento acento", Range(0, 3)) = 1
        [Toggle] _SoloConColor ("Existe solo donde llego el color", Float) = 0
        [Toggle] _RecorteAlfa ("Recortar por mascara B", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "../../../Shaders/Zonas.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _ValorFondo;
            float _ValorTrazo;
            float _PigmentoFondo;
            float _PigmentoTrazo;
            float _PigmentoAcento;
            float _SoloConColor;
            float _RecorteAlfa;
        CBUFFER_END

        struct Entrada
        {
            float4 posOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        void RecortarBase(float3 ws, float3 n, float mascaraB)
        {
            #ifdef _RECORTEALFA_ON
            if (_RecorteAlfa > 0.5) clip(mascaraB - 0.25);
            #endif
            #ifdef _SOLOCONCOLOR_ON
            if (_SoloConColor > 0.5) clip(CoberturaEn(ws, n) - 0.5);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "PinturaTextoMundo4"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _SOLOCONCOLOR_ON
            #pragma shader_feature_local_fragment _RECORTEALFA_ON

            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float niebla : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float azar : TEXCOORD4;
            };

            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.niebla = ComputeFogFactor(s.posCS.z);
                s.uv = e.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                s.azar = Azar1(OrigenObjeto());
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv);
                #ifdef _RECORTEALFA_ON
                if (_RecorteAlfa > 0.5) clip(tex.b - 0.25);
                #endif

                float3 n = normalize(s.normalWS);
                float3 w = PesosTriplanares(n);
                float3 dx = ddx(s.posWS), dy = ddy(s.posWS);
                float distancia = distance(s.posWS, _WorldSpaceCameraPos);

                Frente f = BuscarFrente(s.posWS, n, dx, dy);
                float color = Cobertura(f);
                #ifdef _SOLOCONCOLOR_ON
                if (_SoloConColor > 0.5) clip(color - 0.5);
                #endif

                float3 p = s.posWS + s.azar * float3(17.3, 5.1, 29.7);
                float4 pincel = Octavas(p, w, _PSEscala.x, distancia, dx, dy) - 0.5;
                float4 papel = Octavas(s.posWS, w, _PSEscala.y, distancia, dx, dy) - 0.5;
                float4 amplio = Triplanar(p, w, _PSEscala.x * 0.13, dx, dy) - 0.5;

                Light sol = GetMainLight(TransformWorldToShadowCoord(s.posWS));
                float luz = saturate(dot(n, sol.direction)) * sol.shadowAttenuation;
                luz += (pincel.r * 0.6 + pincel.g * 0.6) * _PSBandas.w;
                float media = smoothstep(_PSBandas.x - _PSBandas.z, _PSBandas.x + _PSBandas.z, luz);
                float plena = smoothstep(_PSBandas.y - _PSBandas.z, _PSBandas.y + _PSBandas.z, luz);
                float tono = lerp(lerp(_PSTonos.x, _PSTonos.y, media), 1.0, plena);
                // Mantiene legibles las letras pintadas incluso en contraluz fuerte del atardecer.
                float tonoLegible = lerp(0.58, 1.0, tono);

                float trazoR = saturate(tex.r);
                float acentoG = saturate(tex.g);
                float soporteA = lerp(0.88, 1.04, tex.a);
                float valorBase = lerp(_ValorFondo * soporteA, _ValorTrazo, saturate(trazoR + acentoG * 0.55));
                float valor = saturate(valorBase * tonoLegible + papel.b * _PSPincel.z * 0.45 + pincel.g * _PSPincel.y * 0.35);

                float cercania = ComputeFogIntensity(s.niebla);
                float lejos = _PSNiebla + papel.b * _PSPincel.z;
                half3 final = ValorAColor(lerp(lejos, valor, cercania));

                if (color > 0.0)
                {
                    int idxFondo = (int)_PigmentoFondo;
                    int idxTrazo = (int)_PigmentoTrazo;
                    int idxAcento = (int)_PigmentoAcento;
                    float3 pigFondo = ColorPaleta(f.zona, idxFondo);
                    float3 pigTrazo = ColorPaleta(f.zona, idxTrazo);
                    float3 pigAcento = ColorPaleta(f.zona, idxAcento);

                    float3 colFondo = Acrilico(f, s.posWS, n, pigFondo, pigAcento, valor, max(0.75, _ValorFondo),
                                               max(0.55, media), max(0.45, plena), pincel, amplio, papel.b, true, false);
                    float3 colAcento = Acrilico(f, s.posWS, n, pigAcento, pigTrazo, valor, 0.85,
                                                max(0.65, media), max(0.60, plena), pincel, amplio, papel.b, true, true);
                    float3 colTrazo = Acrilico(f, s.posWS, n, pigTrazo, pigAcento, valor, 0.88,
                                               max(0.65, media), max(0.62, plena), pincel, amplio, papel.b, true, true);

                    // En placas pintadas, el trazo principal gana contraste oscuro/saturado; en murales puros (_SoloConColor) luce todo el croma.
                    float3 pintado = lerp(colFondo, colAcento, acentoG);
                    float contrasteTrazo = _RecorteAlfa > 0.5 ? 1.0 : 0.14; // placas: el nombre se lee en tinta sobre el pigmento
                    pintado = lerp(pintado, colTrazo * contrasteTrazo, trazoR);
                    final = lerp(final, lerp(SRGBToLinear(_PSPapel.rgb) * _PSNiebla, (half3)pintado, cercania), color);
                }

                return half4(final, 1.0);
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
            #pragma shader_feature_local_fragment _SOLOCONCOLOR_ON
            #pragma shader_feature_local_fragment _RECORTEALFA_ON
            struct Paso { float4 posCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };
            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.uv = e.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return s;
            }
            half Frag(Paso s) : SV_Target
            {
                #if defined(_RECORTEALFA_ON) || defined(_SOLOCONCOLOR_ON)
                float b = 1.0;
                #ifdef _RECORTEALFA_ON
                b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv).b;
                #endif
                RecortarBase(s.posWS, s.normalWS, b);
                #endif
                return s.posCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _SOLOCONCOLOR_ON
            #pragma shader_feature_local_fragment _RECORTEALFA_ON
            struct Paso { float4 posCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 posWS : TEXCOORD1; float2 uv : TEXCOORD2; float idObj : TEXCOORD3; };
            Paso Vert(Entrada e)
            {
                Paso s;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.uv = e.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                s.idObj = _RecorteAlfa > 0.5 ? 0.0 : (0.2 + 0.8 * Azar1(OrigenObjeto()));
                return s;
            }
            float4 Frag(Paso s) : SV_Target
            {
                #if defined(_RECORTEALFA_ON) || defined(_SOLOCONCOLOR_ON)
                float b = 1.0;
                #ifdef _RECORTEALFA_ON
                b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv).b;
                #endif
                RecortarBase(s.posWS, s.normalWS, b);
                #endif
                return float4(normalize(s.normalWS), s.idObj);
            }
            ENDHLSL
        }
    }
}
