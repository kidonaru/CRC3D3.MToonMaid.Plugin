#ifndef CRC_GAME_SHADOW_INCLUDED
#define CRC_GAME_SHADOW_INCLUDED

// ゲームの屋内の独自の影（DirectionalLightCustomShadowRendererFeature が描く影）を、仕上がった色に掛ける。
// 入力はゲームがグローバルに書く。プラグインは書かない

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"

TEXTURE2D_SHADOW(_CustomMultiShadowTex);
float4x4 _CustomShadowTransforms[5];
float4 _CustomCascadeShadowSplitSpheres0;
float4 _CustomCascadeShadowSplitSpheres1;
float4 _CustomCascadeShadowSplitSpheres2;
float4 _CustomCascadeShadowSplitSpheres3;
float4 _CustomCascadeShadowSplitSphereRadii;
float4 _CustomLightShadowOffset0;
float4 _CustomLightShadowOffset1;
float4 _CustomLightShadowParams;
float4 _CustomLightShadowmapSize;
float _CustomShadowCascadeCount;
float _CustomShadowActive;

/// 屋内の独自の影の濃さ（1 = 影なし）
float CrcGame_CustomShadowAttenuation(float3 positionWS)
{
    // _CUSTOM_LIGHT_SHADOWS_CASCADE を multi_compile で受ける案は採らない。Forward の変種が倍になる
    uint cascade = 0;
    if (_CustomShadowCascadeCount > 1)
    {
        const float3 d0 = positionWS - _CustomCascadeShadowSplitSpheres0.xyz;
        const float3 d1 = positionWS - _CustomCascadeShadowSplitSpheres1.xyz;
        const float3 d2 = positionWS - _CustomCascadeShadowSplitSpheres2.xyz;
        const float3 d3 = positionWS - _CustomCascadeShadowSplitSpheres3.xyz;
        const float4 distSq = float4(dot(d0, d0), dot(d1, d1), dot(d2, d2), dot(d3, d3));
        float4 w = float4(distSq < _CustomCascadeShadowSplitSphereRadii);
        w.yzw = saturate(w.yzw - w.xyz);
        const float index = 4.0 - dot(w, float4(4, 3, 2, 1));
        if (!(index < _CustomShadowCascadeCount))
        {
            return 1;
        }
        cascade = (uint)index;
    }
    const float4 shadowCoord = float4(mul(_CustomShadowTransforms[cascade], float4(positionWS, 1)).xyz, 0);

    float s;
    #if defined(_SHADOWS_SOFT)
    if (_CustomLightShadowParams.y > 0)
    {
        ShadowSamplingData samplingData;
        samplingData.shadowOffset0 = _CustomLightShadowOffset0;
        samplingData.shadowOffset1 = _CustomLightShadowOffset1;
        samplingData.shadowmapSize = _CustomLightShadowmapSize;
        samplingData.softShadowQuality = _CustomLightShadowParams.y;
        s = SampleShadowmapFiltered(TEXTURE2D_SHADOW_ARGS(_CustomMultiShadowTex, sampler_LinearClampCompare), shadowCoord, samplingData);
    }
    else
    #endif
    {
        s = SAMPLE_TEXTURE2D_SHADOW(_CustomMultiShadowTex, sampler_LinearClampCompare, shadowCoord.xyz);
    }

    s = lerp(1, s, _CustomLightShadowParams.x);
    if (shadowCoord.z <= 0 || shadowCoord.z >= 1)
    {
        s = 1;
    }
    const float3 toCamera = positionWS - _WorldSpaceCameraPos;
    const float fade = saturate(dot(toCamera, toCamera) * _CustomLightShadowParams.z + _CustomLightShadowParams.w);
    return lerp(s, 1, fade);
}

/// 屋内ほど強く、独自の影を _ShadowColor で色に掛ける。_CrcReceiveShadows が 0 なら掛けない。
/// shadeStrength は陰影の濃さ（1 でゲームと同じ。0 で影を掛けず、1 を超えると影側をさらに暗くする）
half3 CrcGame_ApplyCustomShadow(half3 color, float3 positionWS, half shadeStrength)
{
    const float k = saturate(_IndoorLightingIntensity) * _CustomShadowActive * step(0.5, _CrcReceiveShadows);
    UNITY_BRANCH
    if (k <= 0)
    {
        return color;
    }
    const float a = lerp(1, CrcGame_CustomShadowAttenuation(positionWS), k);
    return color * max(0, lerp(1, lerp(_ShadowColor.rgb, 1, a), shadeStrength));
}

#endif
