// URP replacement for the Built-in "Nature/Tree Soft Occlusion" shaders.
// Shared by IslandTreeBark.shader and IslandTreeLeaves.shader.
// Define TREE_LEAVES before including this file to get alpha clipping, wrap lighting and leaf flutter.
//
// Lighting model (per vertex, like the original):
//   occlusion = max(0, dot(tangent.xyz, lightDirOS) * _Occlusion + tangent.w * _AO)
//   light     = ambient + lightColor * (occlusion * shadow + _BaseLight)
// The Soft Occlusion data lives in the mesh tangents (baked by Unity for models inside an
// "Ambient-Occlusion" folder). If a mesh does not have that data, enable "Use Mesh Normals".

#ifndef ISLAND_TREE_COMMON_INCLUDED
#define ISLAND_TREE_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    float4 _MainTex_TexelSize;
    half4 _Color;
    half _Cutoff;
    half _MipAlphaBoost;
    half _BaseLight;
    half _AO;
    half _Occlusion;
    half _Brightness;
    half4 _TreeInstanceColor;
    float4 _WindDirection;
    float _WindStrength;
    float _WindSpeed;
    float _WindFlutter;
CBUFFER_END

// AI-REVIEW-BEGIN: global wind set by WindZoneShaderLink
float4 _IslandWindDirection;   // xyz = WindZone forward, w = 1 when a WindZone drives the wind.
float4 _IslandWindParams;      // x = main, y = turbulence, z = pulse magnitude, w = pulse frequency.
// AI-REVIEW-END

// Set by URP for the shadow caster pass.
float3 _LightDirection;
float3 _LightPosition;

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct ForwardVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    half3 indirect : TEXCOORD1;   // Ambient + base light + additional lights (not shadowed).
    half3 direct : TEXCOORD2;     // Main light occlusion term (shadowed in the fragment).
    float3 positionWS : TEXCOORD3;
    half fogFactor : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// ---------------------------------------------------------------------------------------------
// Wind: simple procedural sway, identical for bark and leaves so they stay attached.
// Leaves add a small flutter on top. Disabled unless the _WIND_ON keyword is enabled.
// ---------------------------------------------------------------------------------------------
float3 ApplyTreeWind(float3 positionWS)
{
#if defined(_WIND_ON)
    float3 pivotWS = GetObjectToWorldMatrix()._m03_m13_m23;
    float height = max(0.0, positionWS.y - pivotWS.y);
    float phase = dot(pivotWS.xz, float2(0.173, 0.271));
    float time = _Time.y * _WindSpeed;

    float sway = sin(time + phase) * 0.7 + sin(time * 2.31 + phase * 1.7) * 0.3;
    // AI-REVIEW-BEGIN: the WindZone overrides the direction and scales the material strength and flutter
    float3 direction = _WindDirection.xyz;
    float strength = _WindStrength;
    float flutterScale = 1.0;
    if (_IslandWindDirection.w > 0.5)
    {
        float pulse = 1.0 + _IslandWindParams.z * sin(_Time.y * _IslandWindParams.w * TWO_PI);
        float windMain = max(0.0, _IslandWindParams.x * pulse);
        direction = _IslandWindDirection.xyz;
        strength *= windMain;
        flutterScale = _IslandWindParams.y * saturate(windMain);
    }
    float3 windDir = SafeNormalize(float3(direction.x, 0.0, direction.z));
    positionWS += windDir * (sway * strength * height * height * 0.01);
    // AI-REVIEW-END

    #if defined(TREE_LEAVES)
        float flutter = sin(time * 4.7 + dot(positionWS, float3(1.3, 0.9, 1.7)));
        positionWS += float3(1.0, 0.5, 1.0) * (flutter * _WindFlutter * flutterScale * height * 0.01); // AI-REVIEW
    #endif
#endif
    return positionWS;
}

half SoftOcclusionTerm(float3 lightDirOS, float4 tangentOS, float3 normalOS)
{
#if defined(_USE_MESH_NORMALS)
    half nDotL = dot(normalize(normalOS), lightDirOS);
    #if defined(TREE_LEAVES)
        nDotL = nDotL * 0.5h + 0.5h; // Wrap lighting for thin, two-sided foliage.
    #endif
    return saturate(nDotL);
#else
    half occlusion = dot(tangentOS.xyz, lightDirOS) * _Occlusion + tangentOS.w * _AO;
    return max(0.0h, occlusion);
#endif
}

// Samples the albedo and, for leaves, clips it. Averaged alpha drops in the lower mips, which makes
// distant foliage vanish, so alpha is scaled up with the mip level to keep the coverage.
half4 SampleTreeAlbedo(float2 uv)
{
    half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
#if defined(TREE_LEAVES)
    float2 texelUV = uv * _MainTex_TexelSize.zw;
    float2 dx = ddx(texelUV);
    float2 dy = ddy(texelUV);
    float mipLevel = max(0.0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))));
    clip(albedo.a * (1.0 + mipLevel * _MipAlphaBoost) - _Cutoff);
#endif
    return albedo;
}

// ---------------------------------------------------------------------------------------------
// Forward pass
// ---------------------------------------------------------------------------------------------
ForwardVaryings TreeForwardVertex(Attributes input)
{
    ForwardVaryings output = (ForwardVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = ApplyTreeWind(TransformObjectToWorld(input.positionOS.xyz));
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

    half3 tint = _Color.rgb * _TreeInstanceColor.rgb * _Brightness;

    Light mainLight = GetMainLight();
    float3 mainLightDirOS = TransformWorldToObjectDir(mainLight.direction);
    half3 direct = mainLight.color * SoftOcclusionTerm(mainLightDirOS, input.tangentOS, input.normalOS);
    half3 indirect = SampleSH(normalWS) + mainLight.color * _BaseLight;

#if defined(_ADDITIONAL_LIGHTS_VERTEX) || defined(_ADDITIONAL_LIGHTS)
    uint lightCount = GetAdditionalLightsCount();
    for (uint lightIndex = 0u; lightIndex < lightCount; ++lightIndex)
    {
        Light light = GetAdditionalLight(lightIndex, positionWS);
        float3 lightDirOS = TransformWorldToObjectDir(light.direction);
        half3 lightColor = light.color * light.distanceAttenuation;
        indirect += lightColor * (SoftOcclusionTerm(lightDirOS, input.tangentOS, input.normalOS) + _BaseLight);
    }
#endif

    output.positionCS = TransformWorldToHClip(positionWS);
    output.positionWS = positionWS;
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    output.direct = direct * tint;
    output.indirect = indirect * tint;
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
    return output;
}

half4 TreeForwardFragment(ForwardVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    half4 albedo = SampleTreeAlbedo(input.uv);

    half shadow = 1.0h;
#if !defined(_RECEIVE_SHADOWS_OFF)
    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    shadow = MainLightShadow(shadowCoord, input.positionWS, half4(1.0h, 1.0h, 1.0h, 1.0h), _MainLightOcclusionProbes);
#endif

    half3 color = albedo.rgb * (input.indirect + input.direct * shadow);
    color = MixFog(color, input.fogFactor);
    return half4(color, 1.0h);
}

// ---------------------------------------------------------------------------------------------
// Shadow caster pass
// ---------------------------------------------------------------------------------------------
DepthVaryings TreeShadowVertex(Attributes input)
{
    DepthVaryings output = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 positionWS = ApplyTreeWind(TransformObjectToWorld(input.positionOS.xyz));
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif

    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
#if UNITY_REVERSED_Z
    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
#else
    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
#endif

    output.positionCS = positionCS;
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    return output;
}

half4 TreeShadowFragment(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    SampleTreeAlbedo(input.uv);
    return 0;
}

// ---------------------------------------------------------------------------------------------
// Depth only / depth normals passes
// ---------------------------------------------------------------------------------------------
DepthVaryings TreeDepthVertex(Attributes input)
{
    DepthVaryings output = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = ApplyTreeWind(TransformObjectToWorld(input.positionOS.xyz));
    output.positionCS = TransformWorldToHClip(positionWS);
    output.uv = TRANSFORM_TEX(input.uv, _MainTex);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

half4 TreeDepthFragment(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    SampleTreeAlbedo(input.uv);
    return input.positionCS.z;
}

half4 TreeDepthNormalsFragment(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    SampleTreeAlbedo(input.uv);

    float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
#if defined(_GBUFFER_NORMALS_OCT)
    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
    return half4(PackFloat2To888(remappedOctNormalWS), 0.0h);
#else
    return half4(normalWS, 0.0h);
#endif
}

#endif // ISLAND_TREE_COMMON_INCLUDED
