// URP water for WebGL: scrolling normals, sky reflection, sun glint and depth based transparency.
// The same shader shades both sides: it switches to the underwater look when the camera is below the surface.
// Requires "Depth Texture" enabled in the URP asset.
Shader "Island/Water (URP)"
{
    Properties
    {
        [Header(Waves)]
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _WaveScale ("Wave Scale", Range(0.02, 0.5)) = 0.1
        _WaveSpeed ("Wave Speed (two XY pairs)", Vector) = (9, 4.5, -8, -3.5)
        _NormalStrength ("Normal Strength", Range(0, 2)) = 0.5

        [Header(Color and depth)]
        _ShallowColor ("Shallow Color", Color) = (0.2, 0.55, 0.55, 0.35)
        _DeepColor ("Deep Color", Color) = (0.05, 0.18, 0.3, 0.92)
        _DepthRange ("Depth Range (meters)", Range(0.5, 30)) = 6
        _ShoreFade ("Shore Fade (meters)", Range(0.01, 3)) = 0.4

        [Header(Reflection and sun)]
        _ReflectionTint ("Reflection Tint", Color) = (1, 1, 1, 1)
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 1
        _FresnelPower ("Fresnel Power", Range(1, 10)) = 5
        _SunStrength ("Sun Glint Strength", Range(0, 5)) = 1
        _SunSharpness ("Sun Glint Sharpness", Range(16, 1024)) = 256

        [Header(Seen from below)]
        _UnderwaterColor ("Underwater Color", Color) = (0.12, 0.3, 0.35, 0.8)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-120"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _WaveSpeed;
                float _WaveScale;
                float _NormalStrength;
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthRange;
                float _ShoreFade;
                half4 _ReflectionTint;
                half _ReflectionStrength;
                half _FresnelPower;
                half _SunStrength;
                half _SunSharpness;
                half4 _UnderwaterColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float4 waveUV : TEXCOORD2;
            };

            Varyings WaterVertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.screenPos = ComputeScreenPos(position.positionCS);

                // World space UVs, so the wave size does not depend on the scale of the water plane
                float4 scale = _WaveScale * float4(1.0, 1.0, 0.4, 0.45);
                float4 offset = frac(_WaveSpeed * scale * (_Time.y / 20.0));
                output.waveUV = position.positionWS.xzxz * scale + offset;
                return output;
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                // Two normal layers moving in different directions
                half3 bumpA = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.waveUV.xy));
                half3 bumpB = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.waveUV.wz));
                half2 slope = (bumpA.xy + bumpB.xy) * _NormalStrength;

                float3 toCamera = _WorldSpaceCameraPos - input.positionWS;
                float cameraDistance = length(toCamera);
                half3 viewDir = toCamera / cameraDistance;

                // The normal always faces the camera side of the surface
                half side = toCamera.y >= 0.0 ? 1.0 : -1.0;
                half3 normalWS = normalize(half3(slope.x, side, slope.y));

                half facing = saturate(dot(normalWS, viewDir));
                half fresnel = 0.02 + 0.98 * pow(1.0 - facing, _FresnelPower);
                Light sun = GetMainLight();

                half3 color;
                half alpha;
                if (side > 0.0)
                {
                    // Water thickness below this pixel, measured vertically
                    float2 screenUV = input.screenPos.xy / input.screenPos.w;
                    float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                    float surfaceDepth = input.screenPos.w;
                    float thickness = max(sceneDepth - surfaceDepth, 0.0) * (cameraDistance / surfaceDepth);
                    float verticalDepth = thickness * abs(viewDir.y);

                    half4 body = lerp(_ShallowColor, _DeepColor, saturate(verticalDepth / _DepthRange));

                    // Reflection of the sky (environment reflection of the scene)
                    half3 reflected = reflect(-viewDir, normalWS);
                    reflected.y = abs(reflected.y);
                    half4 encoded = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, reflected, 0);
                    half3 sky = DecodeHDREnvironment(encoded, unity_SpecCube0_HDR) * _ReflectionTint.rgb;

                    half reflection = fresnel * _ReflectionStrength;
                    color = lerp(body.rgb, sky, reflection);

                    half3 halfDir = normalize(sun.direction + viewDir);
                    half glint = pow(saturate(dot(normalWS, halfDir)), _SunSharpness) * _SunStrength;
                    color += sun.color * glint;

                    alpha = saturate(lerp(body.a, 1.0, reflection) + glint);
                    alpha *= saturate(verticalDepth / _ShoreFade);
                }
                else
                {
                    // From below: the color alpha sets the tint when looking up, opaque at grazing angles
                    color = _UnderwaterColor.rgb;
                    alpha = saturate(lerp(_UnderwaterColor.a, 1.0, fresnel));
                }

                // Fog per pixel: the triangles of the water plane are too large to interpolate it from the vertices
                float fogDepth = max(input.screenPos.w - _ProjectionParams.y, 0.0);
                color = MixFog(color, ComputeFogFactorZ0ToFar(fogDepth));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
