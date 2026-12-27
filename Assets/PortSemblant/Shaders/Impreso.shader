// Color impreso: plano, perfecto, sin luz, sombra, grano, niebla ni tinta. Lo único que no parece pintado.
// Con una lámina en _MainTex es una litografía de catálogo; sin ella, tinta plana.
// Resiste el agua: solo se deshace el letrero cuyo signo fue rehecho (_Cede), y deja ver el nuevo.
Shader "PortSemblant/Impreso"
{
    Properties
    {
        _Color ("Color", Color) = (0.66, 0.17, 0.27, 1)
        [NoScaleOffset] _MainTex ("Lámina", 2D) = "white" {}
        _Cede ("Cede ante el agua", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Zonas.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Cede;
        CBUFFER_END
        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        struct Paso { float4 posCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 posWS : TEXCOORD1; float2 uv : TEXCOORD2; };
        Paso Vert(float4 posOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
        {
            Paso s;
            s.posWS = TransformObjectToWorld(posOS.xyz);
            s.posCS = TransformWorldToHClip(s.posWS);
            s.normalWS = TransformObjectToWorldNormal(normalOS);
            s.uv = uv;
            return s;
        }
        void Disolver(Paso s) { if (_Cede > 0.5) clip(0.5 - CoberturaEn(s.posWS, s.normalWS)); }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Paso s) : SV_Target { Disolver(s); return half4(_Color.rgb * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.uv).rgb, 1); }
            ENDHLSL
        }
        Pass
        {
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
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(Paso s) : SV_Target { Disolver(s); return float4(normalize(s.normalWS), 0); }
            ENDHLSL
        }
    }
}
