// URP replacement for "Nature/Tree Soft Occlusion Leaves".
// Property names match the original shader, so switching a material to this shader keeps its values.
Shader "Island/Tree Leaves (URP)"
{
    Properties
    {
        _Color ("Main Color", Color) = (1, 1, 1, 1)
        _MainTex ("Main Texture", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0.25, 0.9)) = 0.5
        _MipAlphaBoost ("Distance Density", Range(0, 1)) = 0.25
        _BaseLight ("Base Light", Range(0, 1)) = 0.35
        _AO ("Amb. Occlusion", Range(0, 10)) = 2.4
        _Occlusion ("Dir Occlusion", Range(0, 20)) = 7.5
        _Brightness ("Brightness", Range(0, 4)) = 1

        [Toggle(_USE_MESH_NORMALS)] _UseMeshNormals ("Use Mesh Normals (no Soft Occlusion data)", Float) = 0
        [ToggleOff(_RECEIVE_SHADOWS_OFF)] _ReceiveShadows ("Receive Shadows", Float) = 1

        [Header(Wind. Use the same values on bark and leaves of a tree)]
        [Toggle(_WIND_ON)] _Wind ("Enable Wind", Float) = 0
        _WindDirection ("Wind Direction (XZ)", Vector) = (1, 0, 0.5, 0)
        _WindStrength ("Wind Strength", Range(0, 2)) = 0.15
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1
        _WindFlutter ("Leaf Flutter", Range(0, 2)) = 0.5

        [HideInInspector] _TreeInstanceColor ("TreeInstanceColor", Vector) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        HLSLINCLUDE
        #define TREE_LEAVES 1
        #include "IslandTreeCommon.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeForwardVertex
            #pragma fragment TreeForwardFragment

            #pragma shader_feature_local_vertex _WIND_ON
            #pragma shader_feature_local_vertex _USE_MESH_NORMALS
            #pragma shader_feature_local_fragment _RECEIVE_SHADOWS_OFF

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeShadowVertex
            #pragma fragment TreeShadowFragment

            #pragma shader_feature_local_vertex _WIND_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeDepthVertex
            #pragma fragment TreeDepthFragment

            #pragma shader_feature_local_vertex _WIND_ON
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeDepthVertex
            #pragma fragment TreeDepthNormalsFragment

            #pragma shader_feature_local_vertex _WIND_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }

    FallBack Off
}
