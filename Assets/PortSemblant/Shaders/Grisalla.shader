// Superficie del mundo sin color: sombra por bandas con borde roto, mancha, trazo y grano anclados al mundo.
// Al volver el color, un solo shader resuelve las cinco técnicas según el dato de ZonaDeColor.
Shader "PortSemblant/Grisalla"
{
    Properties
    {
        _Valor ("Valor (0 tinta, 1 papel)", Range(0, 1)) = 0.6
        _Deriva ("Deriva del pigmento", Float) = 0
        [IntRange] _Pigmento ("Pigmento de la paleta", Range(0, 3)) = 3
        _ColorPropio ("Color propio (alfa 1 ignora la paleta)", Color) = (1, 1, 1, 0)
        _Franjas ("Franjas que aparecen con el color (x, y)", Vector) = (0, 0, 0, 0)
        [Toggle] _SoloConColor ("Existe solo donde llegó el color", Float) = 0
        [HideInInspector] _OrigenFijo ("Origen de partida de lo que se mueve (w = 1)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Zonas.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Valor;
            float _Deriva;
            float _Pigmento;
            float4 _ColorPropio;
            float4 _Franjas;
            float _SoloConColor;
            float4 _OrigenFijo;
        CBUFFER_END

        // Lo que se mueve conserva la identidad de su posición de partida (OrigenEstable.cs).
        float AzarDeObjeto() { return Azar1(_OrigenFijo.w > 0.5 ? _OrigenFijo.xyz : OrigenObjeto()); }

        struct Entrada { float4 posOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

        #ifdef _SOLOCONCOLOR_ON
        void Recortar(float3 ws, float3 n) { if (_SoloConColor > 0.5) clip(CoberturaEn(ws, n) - 0.5); }
        #endif
        ENDHLSL

        Pass
        {
            Name "Pintura"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _SOLOCONCOLOR_ON

            struct Paso { float4 posCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float niebla : TEXCOORD2; float3 posOS : TEXCOORD3; float azar : TEXCOORD4; nointerpolation float3 origen : TEXCOORD5; };

            Paso Vert(Entrada e)
            {
                UNITY_SETUP_INSTANCE_ID(e);
                Paso s;
                s.posOS = e.posOS.xyz;
                s.posWS = TransformObjectToWorld(e.posOS.xyz);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.posCS = TransformWorldToHClip(s.posWS);
                s.niebla = ComputeFogFactor(s.posCS.z);
                s.azar = AzarDeObjeto();
                s.origen = OrigenObjeto();
                return s;
            }

            half4 Frag(Paso s) : SV_Target
            {
                float3 n = normalize(s.normalWS);
                float3 w = PesosTriplanares(n);
                float azar = s.azar;
                float3 dx = ddx(s.posWS), dy = ddy(s.posWS);
                float3 dndx = ddx(s.normalWS), dndy = ddy(s.normalWS);
                float distancia = distance(s.posWS, _WorldSpaceCameraPos);

                // Cada objeto se pinta aparte: el trazo no continúa de una casa a la siguiente.
                float3 p = s.posWS + azar * float3(17.3, 5.1, 29.7);
                // El grano viaja con lo que se mueve, en vez de resbalar sobre su cuerpo.
                if (_OrigenFijo.w > 0.5) p += _OrigenFijo.xyz - s.origen;
                p.xz += floor(_Time.y * 3.0) / 3.0 * _Deriva * (1.0 - _PSReducirMovimiento);

                float4 pincel = Octavas(p, w, _PSEscala.x, distancia, dx, dy) - 0.5;
                float4 papel = Octavas(s.posWS, w, _PSEscala.y, distancia, dx, dy) - 0.5;
                float4 amplio = Triplanar(p, w, _PSEscala.x * 0.13, dx, dy) - 0.5;

                // El borde de la sombra proyectada se desplaza sobre la superficie, no hacia dentro de ella.
                float3 quiebre = float3(pincel.r, pincel.a, pincel.g) * 2.0 * _PSTonos.w * max(1.0, distancia * 0.05);
                quiebre -= n * dot(quiebre, n);
                Light sol = GetMainLight(TransformWorldToShadowCoord(s.posWS + quiebre));

                float luz = saturate(dot(n, sol.direction)) * sol.shadowAttenuation;
                luz += (pincel.r * 0.6 + pincel.g * 0.6 + pincel.a * 0.3) * _PSBandas.w;
                float media = smoothstep(_PSBandas.x - _PSBandas.z, _PSBandas.x + _PSBandas.z, luz);
                float plena = smoothstep(_PSBandas.y - _PSBandas.z, _PSBandas.y + _PSBandas.z, luz);

                float tono = lerp(lerp(_PSTonos.x, _PSTonos.y, media), 1.0, plena);
                tono += (n.y * 0.5 + n.x * 0.35) * 0.09 * (1.0 - plena);              // separa las caras en sombra
                float charco = 4.0 * (media * (1.0 - media) + plena * (1.0 - plena));
                tono *= 1.0 - charco * _PSTonos.z;

                float valor = saturate(_Valor + (azar - 0.5) * _PSEscala.w) * tono;
                float cuerpo = 0.35 + valor;                                          // los oscuros admiten menos variación
                valor += (pincel.r * 1.2 + amplio.r * 1.8) * _PSPincel.x * cuerpo;
                valor += pincel.g * _PSPincel.y * cuerpo;
                valor += smoothstep(0.17, 0.36, pincel.g + papel.b * 0.35) * _PSPincel.w * (1.0 - valor);
                valor += papel.b * _PSPincel.z * cuerpo;

                Frente f = BuscarFrente(s.posWS, n, dx, dy);
                float color = Cobertura(f);
                #ifdef _SOLOCONCOLOR_ON
                if (_SoloConColor > 0.5) clip(color - 0.5);
                #endif

                float cercania = ComputeFogIntensity(s.niebla);
                float lejos = _PSNiebla + papel.b * _PSPincel.z + amplio.r * _PSPincel.x;
                float mojado = f.tecnica == 0
                    ? f.humedad * smoothstep(-0.45, 0.0, f.dentro) * 0.07
                    : (f.tecnica == 1 ? f.humedad * smoothstep(-0.55, 0.0, f.dentro) * 0.11 : 0.0);
                half3 final = ValorAColor(lerp(lejos, valor - mojado, cercania));

                if (color > 0.0)
                {
                    int idxPig = (int)_Pigmento;
                    float3 tonoBase = ColorPaleta(f.zona, idxPig);
                    float3 vecino = ColorPaleta(f.zona, (idxPig + 1) % 4);
                    // Franjas a pulso: no están en la grisalla, las trae el color.
                    float2 fr = s.posOS.xy * _Franjas.xy;
                    float raya = _Franjas.x + _Franjas.y > 0.0 ? step(0.5, frac(fr.x + fr.y + pincel.a * 0.22)) : 0.0;

                    float3 pintado;
                    if (f.tecnica == 0)
                    {
                        // Acuarela del mundo 1: cálculo en precisión completa idéntico al original.
                        float3 tonoC = lerp(tonoBase, vecino, smoothstep(0.02, 0.34, amplio.r + pincel.r * 0.5) * (_Pigmento == 2 ? 0.0 : 0.35));
                        tonoC = lerp(tonoC, _ColorPropio.rgb, _ColorPropio.a);
                        float3 pigmento = lerp(tonoC, 0.86, raya * 0.92);
                        pintado = Acuarela(f, pigmento, valor, _Valor, pincel.r, amplio.r, papel.b);
                    }
                    else if (f.tecnica == 1)
                    {
                        float3 tonoC = lerp(tonoBase, vecino, smoothstep(0.0, 0.36, amplio.r + pincel.r * 0.55) * (_Pigmento == 2 ? 0.06 : 0.42));
                        tonoC = lerp(tonoC, _ColorPropio.rgb, _ColorPropio.a);
                        float3 pigmento = lerp(tonoC, 0.86, raya * 0.92);
                        pintado = AcuarelaTintaCorrida(f, pigmento, valor, _Valor, charco, pincel, amplio.r, papel.b, n);
                    }
                    else if (f.tecnica == 2 || f.tecnica == 3)
                    {
                        float3 pigBase = lerp(lerp(tonoBase, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigVec = lerp(lerp(vecino, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        pintado = Acrilico(f, s.posWS, n, pigBase, pigVec, valor, _Valor, media, plena,
                                           pincel, amplio, papel.b, f.tecnica == 3, _Pigmento == 2);
                    }
                    else
                    {
                        float3 tercero = ColorPaleta(f.zona, (idxPig + 2) % 4);
                        float3 pigBase = lerp(lerp(tonoBase, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigVec = lerp(lerp(vecino, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigTer = lerp(lerp(tercero, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        float3 pigZ2 = f.zona2 >= 0 ? ColorPaleta(f.zona2, idxPig) : vecino;
                        pigZ2 = lerp(lerp(pigZ2, _ColorPropio.rgb, _ColorPropio.a), 0.86, raya * 0.92);
                        pintado = Oleo(f, s.posWS, n, dx, dy, dndx, dndy, azar, sol.direction, sol.shadowAttenuation,
                                       pigBase, pigVec, pigTer, pigZ2, valor, _Valor, media, plena, _Pigmento == 2);
                    }
                    final = lerp(final, lerp(SRGBToLinear(_PSPapel.rgb) * _PSNiebla, (half3)pintado, cercania), color);
                }
                return half4(final, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Entrada e) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(e);
                float3 ws = TransformObjectToWorld(e.posOS.xyz);
                float3 n = TransformObjectToWorldNormal(e.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, _LightDirection)));
            }
            half4 Frag() : SV_Target { return 0; }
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
            #pragma multi_compile_instancing
            #pragma shader_feature_local _SOLOCONCOLOR_ON
            struct Paso
            {
                float4 posCS : SV_POSITION;
                #ifdef _SOLOCONCOLOR_ON
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                #endif
            };
            Paso Vert(Entrada e)
            {
                UNITY_SETUP_INSTANCE_ID(e);
                Paso s;
                float3 posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(posWS);
                #ifdef _SOLOCONCOLOR_ON
                s.posWS = posWS;
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                #endif
                return s;
            }
            half Frag(Paso s) : SV_Target
            {
                #ifdef _SOLOCONCOLOR_ON
                Recortar(s.posWS, s.normalWS);
                #endif
                return s.posCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            // El canal alfa lleva un identificador por objeto para la pasada de tinta. Cero significa «sin tinta».
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _SOLOCONCOLOR_ON
            struct Paso
            {
                float4 posCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float idObj : TEXCOORD1;
                #ifdef _SOLOCONCOLOR_ON
                float3 posWS : TEXCOORD2;
                #endif
            };
            Paso Vert(Entrada e)
            {
                UNITY_SETUP_INSTANCE_ID(e);
                Paso s;
                float3 posWS = TransformObjectToWorld(e.posOS.xyz);
                s.posCS = TransformWorldToHClip(posWS);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.idObj = 0.2 + 0.8 * AzarDeObjeto();
                #ifdef _SOLOCONCOLOR_ON
                s.posWS = posWS;
                #endif
                return s;
            }
            float4 Frag(Paso s) : SV_Target
            {
                #ifdef _SOLOCONCOLOR_ON
                Recortar(s.posWS, s.normalWS);
                #endif
                return float4(normalize(s.normalWS), s.idObj);
            }
            ENDHLSL
        }
    }
}
