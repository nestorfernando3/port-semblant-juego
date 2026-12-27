// Aguada translúcida de la figura: papel visible en el centro, tinta en el borde,
// velo reactivo al giro, arranque y parada, manchas acumuladas por mundo y bajo en jirones irregulares.
Shader "PortSemblant/FiguraAguada"
{
    Properties
    {
        _Definicion ("Definición", Range(0, 1)) = 0
        _Movimiento ("Movimiento", Range(0, 1)) = 0
        _Altura ("Altura", Float) = 1.56
        _Arrastre ("Arrastre (xyz desplazamiento, w impulso)", Vector) = (0, 0, 0, 0)
        _GiroVelo ("Giro del velo", Float) = 0
        _PosturaVelo ("Inclinación de postura", Vector) = (0, 0, 0, 0)
        _DesvanecerBase ("Desvanecer base (1 velo, 0 brazo)", Range(0, 1)) = 1
        _PigmentoMancha ("Pigmento del signo clave", Color) = (0, 0, 0, 0)
        _CantidadMancha ("Intensidad de la mancha", Range(0, 1)) = 0
        _PigmentoMancha2 ("Pigmento mundo 2", Color) = (0, 0, 0, 0)
        _PigmentoMancha3 ("Pigmento mundo 3", Color) = (0, 0, 0, 0)
        _PigmentoMancha4 ("Pigmento mundo 4", Color) = (0, 0, 0, 0)
        _PigmentoMancha5 ("Pigmento mundo 5", Color) = (0, 0, 0, 0)
        _CantidadManchas ("Cantidad de manchas", Range(0, 5)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Tinta.hlsl"
        #include "Pintura.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Definicion, _Movimiento, _Altura, _GiroVelo, _DesvanecerBase, _CantidadMancha, _CantidadManchas;
            float4 _Arrastre, _PosturaVelo;
            half4 _PigmentoMancha, _PigmentoMancha2, _PigmentoMancha3, _PigmentoMancha4, _PigmentoMancha5;
        CBUFFER_END

        struct Entrada { float4 posOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Paso
        {
            float4 posCS : SV_POSITION;
            float3 posOS : TEXCOORD0;
            float3 posWS : TEXCOORD1;
            float3 normalWS : TEXCOORD2;
            float niebla : TEXCOORD3;
            float2 uv : TEXCOORD4;
        };

        float3 Ondular(float3 posOS, out float3 normalModOS, float3 normalOS)
        {
            normalModOS = normalOS;
            float t = _Time.y;
            float calma = lerp(1.0, 0.12, _PSReducirMovimiento);
            float3 p = posOS;

            if (_DesvanecerBase > 0.5)
            {
                float alto = saturate(posOS.y / max(_Altura, 0.01));
                float bajo = 1.0 - alto;
                float bajo2 = bajo * bajo;

                // Remolino reactivo al giro: el bajo gira rezagado y se abre ligeramente por inercia.
                float angGiro = clamp(_GiroVelo, -2.4, 2.4) * bajo2 * 0.55 * calma;
                float sG = sin(angGiro), cG = cos(angGiro);
                float2 xz = p.xz;
                p.x = xz.x * cG - xz.y * sG;
                p.z = xz.x * sG + xz.y * cG;
                float apertura = (abs(_GiroVelo) * 0.055 + abs(_Arrastre.w) * 0.045) * bajo2 * calma;
                p.xz *= 1.0 + apertura;

                // Arco suave de postura (quieta, caminar, señalar, soltar) y respiración etérea.
                p.x += _PosturaVelo.x * alto * alto * 0.12 * calma;
                p.z += _PosturaVelo.z * alto * alto * 0.14 * calma;
                p.xz *= 1.0 + sin(t * 1.4 + alto * 2.2) * 0.025 * (0.35 + bajo * 0.65) * calma;

                // Inercia del giro aplicada también a las normales para conservar bordes de tinta suaves.
                float2 nxz = normalOS.xz;
                normalModOS.x = nxz.x * cG - nxz.y * sG;
                normalModOS.z = nxz.x * sG + nxz.y * cG;

                float3 ws = TransformObjectToWorld(p);
                // Ondulación acuosa irregular y arrastre de arranque/parada.
                ws.x += (sin(t * 1.05 + posOS.y * 3.4 + posOS.z * 2.5) * 0.042 + cos(t * 1.7 + posOS.x * 5.0) * 0.016) * bajo * calma;
                ws.z += (cos(t * 0.85 + posOS.y * 2.7 + posOS.x * 2.4) * 0.038 + sin(t * 1.5 - posOS.z * 4.2) * 0.015) * bajo * calma;
                ws -= _Arrastre.xyz * bajo2 * calma;
                return ws;
            }

            // Brazo y mano articulados: temblor casi imperceptible de aguada sin despegar la articulación.
            float3 wsBrazo = TransformObjectToWorld(p);
            float pulso = sin(t * 1.6 + posOS.y * 5.0 + posOS.x * 4.0) * 0.004 * calma;
            wsBrazo += TransformObjectToWorldNormal(normalOS) * pulso;
            return wsBrazo;
        }

        float Presencia(float3 p, float mancha, float2 uv)
        {
            if (_DesvanecerBase < 0.5)
            {
                // El nacimiento del brazo (uv.y cerca de 0) se disuelve en bruma dentro del velo sin corte ni tapa.
                float hombroSuave = smoothstep(0.08, 0.36, uv.y + (mancha - 0.5) * 0.14);
                return lerp(0.84, 1.0, _Definicion * 0.6) * (0.85 + 0.15 * mancha) * hombroSuave;
            }

            float alto = saturate(p.y / max(_Altura, 0.01));
            float angulo = atan2(p.x, p.z);
            // Jirones irregulares y asimétricos en la base: se disuelve en aguada, nunca en dientes simétricos.
            float jiron = (Ruido(float3(angulo * 2.1 + 1.7, 0.6, 4.3)) - 0.5) * 0.24
                        + (Ruido(float3(angulo * 5.3 - 2.4, 1.2, 8.1)) - 0.5) * 0.11;
            float umbral = lerp(0.52, 0.16, _Definicion);
            float base = smoothstep(0.03, umbral, alto + (mancha - 0.5) * 0.48 + jiron);
            // Conserva presencia en hombros y suaviza solo el remate superior del cuello.
            float cuelloSuave = 1.0 - smoothstep(0.91, 1.02, alto + (mancha - 0.5) * 0.05);
            return base * cuelloSuave;
        }

        Paso Vert(Entrada e)
        {
            Paso s;
            s.posOS = e.posOS.xyz;
            float3 nMod;
            s.posWS = Ondular(e.posOS.xyz, nMod, e.normalOS);
            s.normalWS = TransformObjectToWorldNormal(nMod);
            s.posCS = TransformWorldToHClip(s.posWS);
            s.niebla = ComputeFogFactor(s.posCS.z);
            s.uv = e.uv;
            return s;
        }

        half4 Aguada(Paso s, float fuerza)
        {
            float t = _Time.y * (1.0 - _PSReducirMovimiento);
            float mancha = Mancha(s.posOS * float3(5.2, 2.8, 5.2) + float3(0, -t * 0.11, 0));
            float grano = Ruido(s.posOS * 92.0);

            float3 n = normalize(s.normalWS);
            float3 v = normalize(GetWorldSpaceViewDir(s.posWS));
            float ndv = abs(dot(n, v));
            float alto = saturate(s.posOS.y / max(_Altura, 0.01));
            float hombros = smoothstep(0.45, 0.84, alto) * _DesvanecerBase;
            float enMovimiento = saturate(max(_Movimiento, length(_Arrastre.xyz) * 2.4 + abs(_PosturaVelo.z) * 0.35));

            float borde = pow(1.0 - ndv, 1.65);
            float tinta = smoothstep(0.24 - hombros * 0.04, 0.72, borde + (mancha - 0.5) * 0.65);

            // Escurridos verticales de agua sobre papel inclinado.
            float angulo = atan2(s.posOS.x, s.posOS.z);
            float veta = smoothstep(0.55, 0.80, Ruido(float3(angulo * 5.2, s.posOS.y * 0.95, 3.7))) * 0.46;

            // Contorno de pluma reforzado en hombros y en movimiento para leerse de un vistazo sobre fondos claros.
            float plumaUmbral = lerp(0.50, 0.42, 1.0 - _DesvanecerBase) - hombros * 0.09 - enMovimiento * 0.05;
            float pluma = smoothstep(plumaUmbral, plumaUmbral + 0.14, 1.0 - ndv + (mancha - 0.5) * 0.28) * 0.96;
            float carga = saturate(max(tinta, pluma) + veta * _DesvanecerBase);
            float presencia = Presencia(s.posOS, mancha, s.uv);

            // Mínimo de papel etéreo pero legible sobre fondos claros (sobre todo en hombros y movimiento); más papel de noche.
            float noche = saturate((0.76 - _PSNiebla) / 0.30);
            float refuerzoHombros = hombros * 0.22 + enMovimiento * 0.10;
            float alfaCentroDia = lerp(0.34 + 0.22 * mancha + refuerzoHombros, 0.46 + 0.24 * mancha + enMovimiento * 0.08, 1.0 - _DesvanecerBase);
            float cuerpoPapel = lerp(alfaCentroDia, 0.68 + 0.22 * mancha, noche);
            float alfa = lerp(cuerpoPapel, 0.95, carga);
            alfa = lerp(alfa, 0.96, _Definicion * 0.42) * presencia;
            alfa *= lerp(0.80, 1.08, grano) * fuerza;

            float fibra = Triplanar(s.posOS, PesosTriplanares(n), 0.9, ddx(s.posOS), ddy(s.posOS)).b - 0.5;
            float aguadaDia = (0.08 + 0.09 * hombros + 0.04 * enMovimiento) * (1.0 - noche);
            float sombraCarga = carga * lerp(1.0, 0.72, noche) + (1.0 - presencia) * lerp(0.45, 0.20, noche) + mancha * lerp(0.15, 0.08, noche) + aguadaDia;
            float luzPapel = (smoothstep(0.18, 0.62, 1.0 - borde) * 0.14 + smoothstep(0.32, 0.64, borde) * (1.0 - pluma) * 0.22) * noche;
            half3 color = ValorAColor(saturate(1.0 - saturate(sombraCarga) + luzPapel + fibra * _PSPincel.z));

            if (_CantidadMancha > 0.001)
            {
                float hNorm = saturate(s.posOS.y / max(_Altura, 0.01));
                float zonaMancha = smoothstep(0.08, 0.24, hNorm) * (1.0 - smoothstep(0.80, 0.96, hNorm));
                float acuarela = saturate(mancha * 1.15 + veta * 0.75);
                float veloMancha = smoothstep(0.18, 0.62, acuarela) * zonaMancha * _CantidadMancha;
                half3 pigmentoFinal = _PigmentoMancha.rgb;
                if (_CantidadManchas > 1.5)
                {
                    // Distribuye hasta cinco manchas de aguada legibles a lo largo y alrededor del velo.
                    float angNorm = frac(angulo / 6.2831853 + 1.0);
                    float banda = saturate(hNorm * 0.58 + angNorm * 0.42 + (mancha - 0.5) * 0.16);
                    float idx = banda * max(1.0, _CantidadManchas - 1.0);
                    half3 p12 = lerp(_PigmentoMancha.rgb, _PigmentoMancha2.rgb, smoothstep(0.15, 0.85, saturate(idx)));
                    half3 p23 = lerp(p12, _PigmentoMancha3.rgb, smoothstep(0.15, 0.85, saturate(idx - 1.0)));
                    half3 p34 = lerp(p23, _PigmentoMancha4.rgb, smoothstep(0.15, 0.85, saturate(idx - 2.0)));
                    pigmentoFinal = lerp(p34, _PigmentoMancha5.rgb, smoothstep(0.15, 0.85, saturate(idx - 3.0)));
                    veloMancha = max(veloMancha, smoothstep(0.14, 0.52, acuarela) * zonaMancha * 0.86);
                }
                half3 tintaTenida = pigmentoFinal * lerp(0.88, 1.0, noche);
                color = lerp(color, tintaTenida, saturate(veloMancha * 0.88));
            }
            return half4(MixFog(color, s.niebla), saturate(alfa));
        }
        ENDHLSL

        Pass
        {
            Name "Interior"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(Paso s) : SV_Target { return Aguada(s, 0.42); }
            ENDHLSL
        }
        Pass
        {
            Name "Exterior"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(Paso s) : SV_Target { return Aguada(s, 1.0); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertSombra
            #pragma fragment FragSombra
            Paso VertSombra(Entrada e)
            {
                Paso s = Vert(e);
                #if UNITY_REVERSED_Z
                s.posCS.z = min(s.posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                s.posCS.z = max(s.posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return s;
            }
            half4 FragSombra(Paso s) : SV_Target
            {
                float t = _Time.y * (1.0 - _PSReducirMovimiento);
                float mancha = Mancha(s.posOS * float3(5.2, 2.8, 5.2) + float3(0, -t * 0.11, 0));
                clip(Presencia(s.posOS, mancha, s.uv) * 0.82 - Ruido(s.posOS * 17.0));
                return 0;
            }
            ENDHLSL
        }
    }
}
