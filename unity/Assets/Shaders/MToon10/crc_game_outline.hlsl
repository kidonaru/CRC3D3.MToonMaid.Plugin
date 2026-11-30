#ifndef CRC_GAME_OUTLINE_INCLUDED
#define CRC_GAME_OUTLINE_INCLUDED

// ゲームの輪郭線の太さ（輪郭線のシェーダーの Outline パスの押し出し）。_CrcOutlineGameWidth が 1 のときに使う。
// 太さの係数 _CrcOutlineWidth はプラグインが書き、_OutlineWidthSampler・_UseOutlineNormalUV はゲームのマテリアルの値を引き継ぐ

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"

TEXTURE2D(_OutlineWidthSampler);
SAMPLER(sampler_OutlineWidthSampler);

inline bool CrcGame_UseGameOutlineWidth()
{
    return _CrcOutlineGameWidth > 0.5;
}

/// 押し出しに使う物体空間の法線。_UseOutlineNormalUV が 1 なら uv8 の接線空間のなめらかな法線を、元の法線の長さで物体空間へ直す
float3 CrcGame_OutlineNormalOS(float3 normalOS, float4 tangentOS, float3 smoothNormalTS)
{
    const float normalLength = length(normalOS);
    const float3 n = normalOS / max(normalLength, 1e-6);
    float3 t = tangentOS.xyz - n * dot(n, tangentOS.xyz);
    const float tangentLength = length(t);
    t /= max(tangentLength, 1e-6);
    const float3 b = cross(n, t) * (tangentOS.w >= 0 ? 1 : -1);
    const float3 smoothNormalOS = (t * smoothNormalTS.x + b * smoothNormalTS.y + n * smoothNormalTS.z) * normalLength;
    return (_UseOutlineNormalUV > 0.5 && normalLength > 1e-6 && tangentLength > 1e-5) ? smoothNormalOS : normalOS;
}

/// 押し出した後のクリップ空間の位置。positionWS は腹の揺れを足した位置、uv0 は ST を掛ける前の UV
float4 CrcGame_OutlinePositionCS(float3 positionWS, float3 normalOS, float4 tangentOS, float3 smoothNormalTS, float2 uv0)
{
    const float3 outlineNormalOS = CrcGame_OutlineNormalOS(normalOS, tangentOS, smoothNormalTS);
    // 法線を正規化する案は採らない。ゲームは正規化せずに押し出すので、視線に平行な面やスケールで太さが変わる見た目まで写す
    const float3 normalWS = mul(outlineNormalOS, (float3x3)unity_WorldToObject);
    const float3 normalVS = mul((float3x3)GetWorldToViewMatrix(), normalWS);
    float2 offset = mul((float3x3)GetViewToHClipMatrix(), normalVS).xy;
    offset *= _CrcOutlineWidth * SAMPLE_TEXTURE2D_LOD(_OutlineWidthSampler, sampler_OutlineWidthSampler, uv0, 0).r;

    float4 positionCS = TransformWorldToHClip(positionWS);
    // ゲームの式（反転 Z の clip.z から作る）をそのまま写す案は採らない。Z の向きがプラットフォームで変わる。下は同じ値を視点からの深度で書いたもの
    const float nearPlane = _ProjectionParams.y;
    const float farPlane = _ProjectionParams.z;
    const float distanceFactor = clamp((positionCS.w - nearPlane) * farPlane / (farPlane - nearPlane), 0, 0.7);
    positionCS.xy += offset * distanceFactor;
    return positionCS;
}

#endif
