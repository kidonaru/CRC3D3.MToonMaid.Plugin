#ifndef CRC_GAME_FADE_INCLUDED
#define CRC_GAME_FADE_INCLUDED

// ゲームの「カメラとの間の切り抜き」（CameraOcclusionCut）と、屋内のキャラが URP の影を落とさない決まり。
// 入力はゲームがグローバルに書く。プラグインは書かない

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"

float _OcclusionCutEnable;
float4 _OcclusionCutStartWS;
float4 _OcclusionCutEndWS;
float4 _OcclusionCutRadius;
float4 _OcclusionCutFade;
float _OcclusionCutFootY;
float _CustomShadowCasterPass;

// CharacterOcclusionCutExcluder が立てるレイヤー（注目しているキャラ）
#define CRC_OCCLUSION_CUT_EXCLUDED_LAYER 8u
// 屋内のボリュームに入っているキャラのレイヤー
#define CRC_INSIDE_VOLUME_LAYER 2u

static const float CRC_BAYER4X4[16] =
{
    0.0,    0.5,    0.125,  0.625,
    0.75,   0.25,   0.875,  0.375,
    0.1875, 0.6875, 0.0625, 0.5625,
    0.9375, 0.4375, 0.8125, 0.3125
};

inline uint CrcGame_RenderingLayer()
{
    return asuint(unity_RenderingLayer.x);
}

/// カメラから注目しているキャラへ伸びる錐の中の画素を、4×4 のディザで捨てる。normalWS は頂点の法線
void CrcGame_ClipOcclusionCut(float3 positionWS, float3 normalWS, float2 svPositionXY)
{
    UNITY_BRANCH
    if (_OcclusionCutEnable < 0.5 || (CrcGame_RenderingLayer() & CRC_OCCLUSION_CUT_EXCLUDED_LAYER) != 0)
    {
        return;
    }
    const float3 start = _OcclusionCutStartWS.xyz;
    const float3 end = _OcclusionCutEndWS.xyz;
    const float3 axis = end - start;
    const float len = length(axis);
    if (len < 0.001)
    {
        return;
    }
    const float3 dir = axis / len;
    const float t = dot(positionWS - start, dir);
    if (t < 0)
    {
        return;
    }
    const float fadeWidth = max(_OcclusionCutFade.x, 0.001);
    const float fadeNormal = max(_OcclusionCutFade.z, 0.001);
    const float endFade = saturate((len - _OcclusionCutFade.y - t) / fadeWidth);

    const float3 upRaw = float3(0, 1, 0) - dir * dir.y;
    const float upLen = length(upRaw);
    const float3 up = upLen > 0.0001 ? upRaw / upLen : float3(0, 0, 1);
    const float3 right = cross(dir, up);

    const float tn = max(t / len, 0.0001);
    const float radiusV = max(upLen * _OcclusionCutRadius.z, _OcclusionCutRadius.y);
    const float rH = max(tn * _OcclusionCutRadius.y, 0.00001);
    const float rV = max(tn * radiusV, 0.00001);
    const float3 offset = positionWS - (start + dir * t);
    const float2 q = float2(dot(offset, right) / rH, dot(offset, up) / rV);
    const float edge = fadeWidth / max(min(radiusV, _OcclusionCutRadius.y), 0.001);
    const float radial = saturate((1 + edge - length(q)) / edge);
    const float foot = saturate((positionWS.y - _OcclusionCutFootY) / fadeWidth);

    float3 n = normalize(normalWS);
    if (dot(n, start - positionWS) < 0)
    {
        n = -n;
    }
    const float facing = saturate(-dot(end - positionWS, n) / fadeNormal);

    const float cut = radial * endFade * foot * facing;
    const int2 p = (int2)svPositionXY;
    clip(cut > 0 ? CRC_BAYER4X4[(p.y % 4) * 4 + (p.x % 4)] - cut : 1);
}

/// 屋内のキャラは URP の影を落とさず、ゲームの屋内の独自の影を描くときだけ落とす
inline bool CrcGame_SkipUrpShadowCast()
{
    const bool insideVolume = (CrcGame_RenderingLayer() & CRC_INSIDE_VOLUME_LAYER) != 0;
    return (insideVolume || saturate(_IndoorLightingIntensity) > 0.5) && _CustomShadowCasterPass < 0.5;
}

#endif
