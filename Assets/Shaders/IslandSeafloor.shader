// URP replacement for the fixed function "FX/Seafloor with fog" shader: flat color with fog.
// The property name matches the original, so switching a material to this shader keeps its color.
Shader "Island/Seafloor (URP)"
{
    Properties
    {
        _TintColor ("Tint Color", Color) = (0.3, 0.45, 0.34, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _TintColor;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
        };

        Varyings SeafloorVertex(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SeafloorVertex
            #pragma fragment SeafloorFragment
            #pragma multi_compile_fog

            half4 SeafloorFragment(Varyings input) : SV_Target
            {
                // Fog per pixel: the triangles of the sea floor are too large to interpolate it from the vertices
                float viewDepth = -TransformWorldToView(input.positionWS).z;
                float fogDepth = max(viewDepth - _ProjectionParams.y, 0.0);
                half3 color = MixFog(_TintColor.rgb, ComputeFogFactorZ0ToFar(fogDepth));
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        // Needed so the sea floor is in the depth texture the water reads
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SeafloorVertex
            #pragma fragment DepthFragment

            half DepthFragment(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
