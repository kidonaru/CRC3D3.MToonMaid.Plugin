#include "vrmc_materials_mtoon_input.hlsl"
#include "vrmc_materials_mtoon_geometry_uv.hlsl"
#include "vrmc_materials_mtoon_geometry_alpha.hlsl"
#include "crc_game_vertex.hlsl"
#include "crc_game_fade.hlsl"

float3 _LightDirection;
float3 _LightPosition;

struct DepthAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float3 positionWS : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

DepthVaryings MToonDepthVertex(DepthAttributes input)
{
    DepthVaryings output = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz) + CrcGame_HarayureOffsetWS(input.uv);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.positionWS = positionWS;
    #if defined(CRC_SHADOW)
        #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
            float3 lightDirection = normalize(_LightPosition - positionWS);
        #else
            float3 lightDirection = _LightDirection;
        #endif
        output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, output.normalWS, lightDirection));
        #if UNITY_REVERSED_Z
            output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
        #else
            output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE);
        #endif
        if (CrcGame_SkipUrpShadowCast())
        {
            output.positionCS = float4(2, 2, 0, 1);
        }
    #else
        output.positionCS = TransformWorldToHClip(positionWS);
    #endif
    output.uv = input.uv;
    return output;
}

#if defined(CRC_HAIR_OWNER)
float _HairOwnerMaskFaceCoreOnly;

struct HairOwnerOutput
{
    float owner : SV_Target0;
    float depth : SV_Target1;
};

/// 髪と顔の持ち主のマスク（HairOwnerMaskRenderFeature が描く）。持ち主の ID とリニアの深度を書く
HairOwnerOutput MToonHairOwnerFragment(DepthVaryings input)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    const float occluder = _HairOwnerMaskFaceCoreOnly > 0.5
        ? _FaceOverdrawOccluder
        : max(_UseFaceOverdraw, _FaceOverdrawOccluder);
    clip(occluder - 0.5);
    clip(_FaceOverdrawID - _OwnerNoneEps);
    if (_FaceOverdrawOccluder <= 0.5)
    {
        const float2 uv = GetMToonGeometry_Uv(input.uv);
        clip(MTOON_SAMPLE_TEXTURE2D(_MainTex, uv).a * _Color.a - _OwnerCoverageCutoff);
    }
    HairOwnerOutput output;
    output.owner = _FaceOverdrawID;
    output.depth = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
    return output;
}
#endif

half4 MToonDepthFragment(DepthVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    #if defined(CRC_SHADOW)
        clip(CrcGame_SkipUrpShadowCast() ? -1 : 1);
    #endif
    float2 uv = GetMToonGeometry_Uv(input.uv);
    GetMToonGeometry_Alpha(MTOON_SAMPLE_TEXTURE2D(_MainTex, uv) * _Color);
    #if defined(CRC_DEPTH) || defined(CRC_NORMALS)
        CrcGame_ClipOcclusionCut(input.positionWS, input.normalWS, input.positionCS.xy);
    #endif
    #if defined(CRC_NORMALS)
        float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
        #if defined(_GBUFFER_NORMALS_OCT)
            float2 octNormal = PackNormalOctQuadEncode(normalWS);
            return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
        #else
            return half4(normalWS, 0);
        #endif
    #else
        return 0;
    #endif
}
