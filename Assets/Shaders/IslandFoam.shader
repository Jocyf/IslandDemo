// URP replacement for the fixed function "Foam" shader.
// Property names match the original, so WaveAnimation and the material values keep working.
Shader "Island/Foam (URP)"
{
    Properties
    {
        _Color ("Main Color", Color) = (1, 1, 1, 1)
        _MainTex ("Base (RGBA)", 2D) = "white" {}
        _Cutout ("Mask (A)", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-110" // drawn after the water (Transparent-120)
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex FoamVertex
            #pragma fragment FoamFragment
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Cutout);
            SAMPLER(sampler_Cutout);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Cutout_ST;
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 mainUV : TEXCOORD0;
                float2 maskUV : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings FoamVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.mainUV = TRANSFORM_TEX(input.uv, _MainTex);
                output.maskUV = TRANSFORM_TEX(input.uv, _Cutout);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 FoamFragment(Varyings input) : SV_Target
            {
                half4 foam = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.mainUV);
                half mask = SAMPLE_TEXTURE2D(_Cutout, sampler_Cutout, input.maskUV).a;

                // Same "double" combine as the original fixed function shader
                half3 color = saturate(foam.rgb * _Color.rgb * 2.0);
                half alpha = saturate(foam.a * _Color.a * 2.0) * mask;

                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
