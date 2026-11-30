#ifndef CRC_GAME_LIGHTING_INCLUDED
#define CRC_GAME_LIGHTING_INCLUDED

// ゲームのキャラ照明（屋外と屋内の混ぜ方・時間帯の色・ライトボリューム）を MToon の主光源と環境光へ写す。
// 入力の値はゲーム（DayNightCycle・CharacterLightingMaterialWriter・CharacterBakeryVolumeReceiver・
// LightCustomParameterRendererFeature）が書くので、プラグインは書かない。

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"

float _BlendWeightDay;
float _BlendWeightNight;
float _BlendWeightSunrise;
float _BlendWeightSunset;
float _BlendWeightMidnight;
float _BackgroundLightIntensity;
float4 _IndoorLightDirection;
float _AdditionalLightCustomParametersTestLightIntensity[256];
float _AdditionalLightCustomParametersTestShadowIntensity[256];

TEXTURE3D(_VolumeA0);
TEXTURE3D(_VolumeB0);
SAMPLER(sampler_CrcLinearClamp);

/// 屋外の強さ（0〜1）。1 で URP の主光源・球面調和だけ、0 で屋内の色だけになる
inline half CrcGame_Outdoor()
{
    return saturate(_OutdoorLightingIntensity);
}

/// 屋内の強さ（0〜1）。影を消す量と、明るさの頭打ちの量に使う
inline half CrcGame_Indoor()
{
    return saturate(_IndoorLightingIntensity);
}

/// 時間帯の重みで 4 色を足し合わせる。夜の重みは Night と Midnight の和
inline half3 CrcGame_BlendTimeOfDay(half3 day, half3 night, half3 sunrise, half3 sunset)
{
    return day * _BlendWeightDay + night * (_BlendWeightNight + _BlendWeightMidnight)
        + sunrise * _BlendWeightSunrise + sunset * _BlendWeightSunset;
}

/// 主光源の色。屋内の主光源色（重みの和で割る）と URP の主光源色を屋外の強さで混ぜる
half3 CrcGame_MainLightColor(half3 urpMainLightColor, float3 positionWS)
{
    const half weightSum = _BlendWeightDay + _BlendWeightNight + _BlendWeightMidnight + _BlendWeightSunrise + _BlendWeightSunset;
    const half3 indoor = CrcGame_BlendTimeOfDay(
        _IndoorMainLightDayColor.rgb, _IndoorMainLightNightColor.rgb,
        _IndoorMainLightSunriseColor.rgb, _IndoorMainLightSunsetColor.rgb) / max(weightSum, 0.00001);
    return lerp(indoor, urpMainLightColor, CrcGame_Outdoor());
}

/// 主光源の向き。屋内では _IndoorLightDirection へ寄せる
half3 CrcGame_MainLightDirection(half3 urpMainLightDirection)
{
    const half blend = (1 - CrcGame_Outdoor()) * CrcGame_Indoor() * _IndoorLightDirection.w;
    return normalize(lerp(urpMainLightDirection, _IndoorLightDirection.xyz, blend));
}

/// URP の影の減衰を、_CrcReceiveShadows が 0（顔が影を受けない設定）なら 1 にする
inline half CrcGame_ReceivedShadow(half urpShadowAttenuation)
{
    return _CrcReceiveShadows < 0.5 ? 1 : urpShadowAttenuation;
}

/// 主光源の影の減衰。屋内では URP の影を消す（屋内の影はゲーム独自の影が受け持つ）。
/// _CrcReceiveShadows が 0（顔が影を受けない設定）なら 1
half CrcGame_MainLightShadow(half urpShadowAttenuation)
{
    return CrcGame_ReceivedShadow(lerp(urpShadowAttenuation, 1, CrcGame_Indoor()));
}

inline half3 CrcGame_SampleVolume(TEXTURE3D_PARAM(volume, volumeSampler), float4 row0, float4 row1, float4 row2, float4 invSize, float3 positionWS)
{
    const float4 p = float4(positionWS, 1);
    const float3 uvw = float3(dot(row0, p), dot(row1, p), dot(row2, p)) * invSize.xyz + 0.5;
    return max(SAMPLE_TEXTURE3D_LOD(volume, volumeSampler, uvw, 0).rgb, 0);
}

/// 球面調和の値から環境光を作る（屋外の球面調和、ライトボリューム、屋内の環境色の和）
half3 CrcGame_AmbientFromSH(half3 sh, float3 positionWS)
{
    // ゲームと同じく LinearToSRGB を掛ける案は採らない。SRP Batcher で描く MToon には球面調和がガンマ空間の値で届き、二重に変換すると環境光が約 2.2 倍になる（実機で確かめた）
    half3 ambient = max(sh, 0) * _OutdoorLightingIntensity;

    UNITY_BRANCH
    if (_VolumeGIBlend > 0)
    {
        half3 volume = CrcGame_SampleVolume(TEXTURE3D_ARGS(_VolumeA0, sampler_CrcLinearClamp),
            _VolumeAMatrix0, _VolumeAMatrix1, _VolumeAMatrix2, _VolumeAInvSize, positionWS);
        const half pair = saturate(_VolumePairBlend);
        UNITY_BRANCH
        if (pair > 0)
        {
            const half3 volumeB = CrcGame_SampleVolume(TEXTURE3D_ARGS(_VolumeB0, sampler_CrcLinearClamp),
                _VolumeBMatrix0, _VolumeBMatrix1, _VolumeBMatrix2, _VolumeBInvSize, positionWS);
            volume = lerp(volume, volumeB, pair);
        }
        ambient += volume * (_BackgroundLightIntensity * _VolumeGIBlend);
    }

    const half3 indoor = CrcGame_BlendTimeOfDay(
        _IndoorAmbientLightDayColor.rgb, _IndoorAmbientLightNightColor.rgb,
        _IndoorAmbientLightSunriseColor.rgb, _IndoorAmbientLightSunsetColor.rgb);
    ambient += indoor * (_IndoorLightingIntensity * _BackgroundLightIntensity);
    return ambient;
}

/// 法線の向きの環境光
half3 CrcGame_AmbientColor(half3 normalWS, float3 positionWS)
{
    return CrcGame_AmbientFromSH(MToon_SampleSH(normalWS), positionWS);
}

/// 屋内で、環境光と主光源の和の最大成分が 1 を超えないよう両方に掛ける倍率
half CrcGame_IndoorBalanceScale(half3 mainLightColor, half3 ambient)
{
    const half3 sum = ambient + mainLightColor;
    const half peak = max(max(max(sum.r, sum.g), sum.b), 1);
    return lerp(1, 1 / peak, CrcGame_Indoor());
}

/// ゲームの追加ライトの距離・スポットの減衰を返す。perObjectLightIndex は GetPerObjectLightIndex の戻り値、positionWS はワールド座標
float CrcGame_AdditionalLightAttenuation(int perObjectLightIndex, float3 positionWS)
{
    const float4 lightPosition = _AdditionalLightsPosition[perObjectLightIndex];
    const half4 attenuation = _AdditionalLightsAttenuation[perObjectLightIndex];
    const half4 spotDirection = _AdditionalLightsSpotDir[perObjectLightIndex];
    const float3 lightVector = lightPosition.xyz - positionWS * lightPosition.w;
    const float distanceSqr = max(dot(lightVector, lightVector), HALF_MIN);
    const float3 lightDirection = lightVector * rsqrt(distanceSqr);
    const float t = saturate(distanceSqr * attenuation.x);
    const float distanceAttenuation = min((1 - t) * 2.85, 1) / (1 + 25 * t);
    const half spot = saturate(dot(spotDirection.xyz, lightDirection) * attenuation.z + attenuation.w);
    return distanceAttenuation * spot * spot;
}

/// 追加ライトの色に、ゲームがライトごとに書く強さと影の強さを掛ける。
/// perObjectLightIndex は URP の追加ライトの配列の添字（GetPerObjectLightIndex の戻り値）
half3 CrcGame_AdditionalLightColor(half3 lightColor, half shadowAttenuation, int perObjectLightIndex)
{
    const half shadowed = (1 - shadowAttenuation) * 0.5;
    return lightColor * (_AdditionalLightCustomParametersTestLightIntensity[perObjectLightIndex]
        - shadowed * _AdditionalLightCustomParametersTestShadowIntensity[perObjectLightIndex]);
}

#endif
