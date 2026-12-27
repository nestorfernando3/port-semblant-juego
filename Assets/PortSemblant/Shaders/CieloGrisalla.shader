// Cielo en franjas de aguada con nubes de papel reservado, a partir de «City Lights».
Shader "PortSemblant/CieloGrisalla"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Pintura.hlsl"
            struct Paso { float4 posCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Paso Vert(float4 p : POSITION) { Paso s; s.posCS = TransformObjectToHClip(p.xyz); s.dir = p.xyz; return s; }

            float4 Muestra(float2 uv, float lod) { return SAMPLE_TEXTURE2D_LOD(_PSPigmento, sampler_PSPigmento, uv, lod) - 0.5; }

            half4 Frag(Paso s) : SV_Target
            {
                float3 d = normalize(s.dir);
                float giro = atan2(d.x, d.z) / TWO_PI;
                float alto = d.y;
                float4 forma = Muestra(float2(giro * 2.0, alto * 0.9), 2);
                float4 pincel = Muestra(float2(giro * 6.0, alto * 3.0), 0);
                float4 papel = Muestra(float2(giro * 22.0, alto * 7.0), 0);

                float h = saturate(alto) + forma.r * 0.10 + pincel.g * 0.03;
                float noche = saturate(_PSNocheCielo);
                // De noche el cielo cae hacia el cenit y las nubes se quedan en gris velado en lugar de papel blanco.
                float horizonte = lerp(_PSNiebla, _PSNiebla * 0.44, noche);
                float cenit = lerp(0.50, 0.08, noche);
                float valor = lerp(horizonte, cenit, smoothstep(0.02, 0.62, h));
                float franja = sin(h * 34.0 + forma.a * 5.0);
                valor -= smoothstep(-0.1, 0.35, franja) * lerp(0.10, 0.045, noche) * smoothstep(0.03, 0.14, h);

                float nube = forma.r + pincel.r * 0.35 + 0.20 * (1.0 - smoothstep(0.12, 0.45, abs(alto - 0.26)));
                float valorNube = lerp(0.97, 0.28, noche);
                float pesoNube = lerp(1.0, 0.55, noche);
                valor = lerp(valor, valorNube, smoothstep(0.17, 0.27, nube) * smoothstep(0.02, 0.10, alto) * pesoNube);

                valor += pincel.r * _PSPincel.x + pincel.g * _PSPincel.y * 0.7 + papel.b * _PSPincel.z;
                return half4(ValorAColor(valor), 1);
            }
            ENDHLSL
        }
    }
}
