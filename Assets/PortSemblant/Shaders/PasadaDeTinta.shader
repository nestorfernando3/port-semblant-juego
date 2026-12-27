// Línea de tinta a partir de profundidad, normales e identificador de objeto.
// Tiembla porque alguien la trazó: el desvío está anclado al mundo y se redibuja unas pocas veces por segundo.
// En zonas de acuarela con tinta corrida (mundo 2), la línea sangra en halos y escurridos hacia el agua.
Shader "Hidden/PortSemblant/PasadaDeTinta"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Tinta"
            ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Zonas.hlsl"
            #include "Tinta.hlsl"

            TEXTURE2D_X(_CameraNormalsTexture);
            float4 _PSLinea;    // x grosor (px a 1080), y desvío (px a 1080), z rotura, w opacidad
            float4 _PSLinea2;   // x redibujos por segundo, y desfase fijo (px), z alcance (m)

            struct Paso { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Paso Vert(uint id : SV_VertexID)
            {
                Paso s;
                s.posCS = GetFullScreenTriangleVertexPosition(id);
                s.uv = GetFullScreenTriangleTexCoord(id);
                return s;
            }

            float Prof(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r; }
            float4 Normal(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraNormalsTexture, sampler_PointClamp, uv, 0); }
            float3 Mundo(float2 uv, float z) { return ComputeWorldSpacePosition(uv, z, UNITY_MATRIX_I_VP); }

            #if UNITY_REVERSED_Z
            #define MAS_CERCA max
            #define ES_CIELO(z) ((z) <= 0.0)
            #else
            #define MAS_CERCA min
            #define ES_CIELO(z) ((z) >= 1.0)
            #endif

            static const float2 Anillo[8] =
            {
                float2(1, 0), float2(0.7071, 0.7071), float2(0, 1), float2(-0.7071, 0.7071),
                float2(-1, 0), float2(-0.7071, -0.7071), float2(0, -1), float2(0.7071, -0.7071)
            };

            float EsBordePintado(float2 uvi, float4 nc, float3 pc, float dc, float cieloC)
            {
                float zi = Prof(uvi);
                float4 ni = Normal(uvi);
                if (ni.a <= 0.05 && !ES_CIELO(zi)) return 0.0;
                float cieloI = ES_CIELO(zi) ? 1.0 : 0.0;
                float3 pi = Mundo(uvi, zi);
                float di = distance(pi, _WorldSpaceCameraPos);
                float plano = max(abs(dot(nc.xyz, pi - pc)), abs(dot(ni.xyz, pi - pc)));
                float e = step(0.06 + 0.012 * min(dc, di), plano);
                e = max(e, step(dot(nc.xyz, ni.xyz), 0.72));
                e = max(e, step(0.004, abs(nc.a - ni.a)) * step(min(dc, di), 90.0));
                return cieloC + cieloI > 0.5 ? abs(cieloC - cieloI) : e;
            }

            float BordePar(float za, float4 na, float3 pa, float zb, float4 nb, float3 pb, float dc)
            {
                bool ca = ES_CIELO(za), cb = ES_CIELO(zb);
                if ((!ca && na.a <= 0.05) || (!cb && nb.a <= 0.05)) return 0.0;
                if (ca || cb) return ca != cb ? 1.0 : 0.0;
                float plano = max(abs(dot(na.xyz, pb - pa)), abs(dot(nb.xyz, pb - pa)));
                float e = step(0.08 + 0.012 * dc, plano);
                e = max(e, step(dot(na.xyz, nb.xyz), 0.72));
                return max(e, step(0.004, abs(na.a - nb.a)) * step(dc, 90.0));
            }

            half4 Frag(Paso s) : SV_Target
            {
                float2 px = (_ScreenParams.zw - 1.0) * (_ScreenParams.y / 1080.0);

                // La superficie más cercana manda, para que el ruido no salte a cada lado de una silueta.
                float z = Prof(s.uv);
                for (int k = 0; k < 8; k += 2) z = MAS_CERCA(z, Prof(s.uv + Anillo[k] * px * 4.0));
                if (ES_CIELO(z)) return 0;
                float3 ancla = Mundo(s.uv, z);
                float dist = distance(ancla, _WorldSpaceCameraPos);

                float nivel = exp2(-floor(max(0.0, log2(dist / 5.0))));
                float turno = floor(_Time.y * _PSLinea2.x);
                float3 q = ancla * 2.6 * nivel;
                float2 lento = float2(Ruido(q * 0.45 + 3.1), Ruido(q * 0.45 + 47.3)) - 0.5;
                float2 rapido = float2(Ruido(q * 2.3 + turno * 7.7), Ruido(q * 2.3 + 91.0 + turno * 5.3)) - 0.5;
                float2 desvio = (lento * 2.0 + rapido * 0.7) * _PSLinea.y + float2(0.8, -0.6) * _PSLinea2.y;
                float2 uv = s.uv + desvio * px;

                float carga = Ruido(q * 0.9 + 19.0);                                  // presión de la mano
                float lejania = saturate(1.0 - dist / _PSLinea2.z);
                float radio = _PSLinea.x * lerp(0.45, 1.5, carga) * lerp(0.45, 1.0, lejania);

                float zc = Prof(uv);
                float4 nc = Normal(uv);
                float3 pc = Mundo(uv, zc);
                float cieloC = ES_CIELO(zc) ? 1.0 : 0.0;
                float dc = distance(pc, _WorldSpaceCameraPos);

                float borde = 0.0, impreso = 0.0;
                for (int i = 0; i < 8; i++)
                {
                    float2 uvi = uv + Anillo[i] * px * radio;
                    float zi = Prof(uvi);
                    float4 ni = Normal(uvi);
                    float cieloI = ES_CIELO(zi) ? 1.0 : 0.0;
                    float3 pi = Mundo(uvi, zi);
                    float di = distance(pi, _WorldSpaceCameraPos);
                    // La distancia al plano evita líneas falsas en suelos vistos al ras.
                    float plano = max(abs(dot(nc.xyz, pi - pc)), abs(dot(ni.xyz, pi - pc)));
                    float e = step(0.06 + 0.012 * min(dc, di), plano);
                    e = max(e, step(dot(nc.xyz, ni.xyz), 0.72));
                    e = max(e, step(0.004, abs(nc.a - ni.a)) * step(min(dc, di), 90.0));
                    e = cieloC + cieloI > 0.5 ? abs(cieloC - cieloI) : e;
                    // Un objeto impreso no lleva tinta en su lado del borde.
                    bool cercaI = di < dc;
                    float idCerca = cieloC > 0.5 ? ni.a : cieloI > 0.5 ? nc.a : (cercaI ? ni.a : nc.a);
                    impreso = max(impreso, step(idCerca, 0.05) * e);
                    borde += e;
                }
                if (impreso > 0.0) return 0;

                float linea = smoothstep(0.06, 0.42, borde / 8.0);
                float seco = Ruido(q * 7.0 + 5.0) * 0.6 + Ruido(q * 1.4 + 71.0) * 0.4; // donde la pluma se queda sin tinta
                linea *= smoothstep(_PSLinea.z - 0.12, _PSLinea.z + 0.06, seco);
                linea *= _PSLinea.w * lerp(0.35, 1.0, lejania);

                // Sin zonas de tinta corrida, la pasada termina igual que la original, sin coste extra.
                if (_PSTieneTintaCorrida < 0.5) return half4(SRGBToLinear(_PSTinta.rgb * 0.7), linea);

                if (cieloC > 0.5 || nc.a <= 0.05) return half4(SRGBToLinear(_PSTinta.rgb * 0.7), linea);

                float2 tc = CoberturaTintaCorrida(pc, nc.xyz);
                if (tc.x <= 0.01) return half4(SRGBToLinear(_PSTinta.rgb * 0.7), linea);

                // Si ya hay línea plena aquí, no hace falta muestrear halos ni escurridos vecinos.
                float sangrado = 0.0, escurrido = 0.0;
                if (linea < 0.82)
                {
                    // Halo capilar plumoso (4 lecturas en lugar de 8, rotadas orgánicamente por el ruido del agua).
                    float granoAgua = Ruido(q * 1.9 + 13.0) * 0.58 + Ruido(q * 5.2 + 3.0) * 0.42;
                    float jitter = (granoAgua - 0.5) * 2.2;
                    float haloCerca = max(
                        EsBordePintado(uv + Anillo[1] * px * (radio * 2.8 + jitter), nc, pc, dc, cieloC),
                        EsBordePintado(uv + Anillo[5] * px * (radio * 2.8 - jitter), nc, pc, dc, cieloC));
                    float haloLejos = max(
                        EsBordePintado(uv + Anillo[3] * px * (radio * 5.6 + jitter * 1.8), nc, pc, dc, cieloC),
                        EsBordePintado(uv + Anillo[7] * px * (radio * 5.6 - jitter * 1.8), nc, pc, dc, cieloC));
                    sangrado = saturate(haloCerca * 0.72 + haloLejos * 0.46) * smoothstep(0.16, 0.74, granoAgua);

                    // Escurridos verticales: 3 puntos sobre el píxel actual (reutiliza zc, nc, pc).
                    float veta = smoothstep(0.42, 0.72, Ruido(float3((pc.x + pc.z) * 4.2, pc.y * 0.24, 17.3))) * (1.0 - abs(nc.y));
                    if (veta > 0.04)
                    {
                        float2 uvArriba = ComputeNormalizedDeviceCoordinates(pc + float3(0, 0.25, 0), UNITY_MATRIX_VP);
                        float2 dirArriba = normalize(uvArriba - uv + float2(1e-6, 0.0));
                        float2 perp = float2(-dirArriba.y, dirArriba.x);
                        float vaiven = (Ruido(q * 1.6 + 29.0) - 0.5) * 2.4;

                        float2 u1 = uv + (dirArriba * 5.5 + perp * vaiven) * px;
                        float2 u2 = uv + (dirArriba * 13.5 + perp * vaiven * 1.5) * px;
                        float2 u3 = uv + (dirArriba * 24.5 + perp * vaiven * 2.0) * px;

                        float z1 = Prof(u1), z2 = Prof(u2), z3 = Prof(u3);
                        float4 n1 = Normal(u1), n2 = Normal(u2), n3 = Normal(u3);
                        float3 p1 = Mundo(u1, z1), p2 = Mundo(u2, z2), p3 = Mundo(u3, z3);

                        float e1 = BordePar(zc, nc, pc, z1, n1, p1, dc);
                        float e2 = BordePar(z1, n1, p1, z2, n2, p2, dc);
                        float e3 = BordePar(z2, n2, p2, z3, n3, p3, dc);
                        escurrido = saturate(e1 * 0.68 + e2 * 0.48 + e3 * 0.30) * veta;
                    }
                }

                float lineaMojada = linea * lerp(1.0, 0.92, tc.x);
                float corrida = saturate(sangrado * 0.58 + escurrido * 0.72) * tc.x * lerp(0.86, 1.12, tc.y) * lerp(0.30, 1.0, lejania);
                float alfaFinal = max(lineaMojada, corrida);
                half3 colorCore = SRGBToLinear(_PSTinta.rgb * 0.7);
                half3 colorCorrido = SRGBToLinear(_PSTinta.rgb * float3(0.78, 0.86, 1.18) + float3(0.015, 0.02, 0.05));
                half3 colorFinal = lerp(colorCorrido, colorCore, saturate(lineaMojada / max(alfaFinal, 1e-4)));
                return half4(colorFinal, alfaFinal);
            }
            ENDHLSL
        }
    }
}
