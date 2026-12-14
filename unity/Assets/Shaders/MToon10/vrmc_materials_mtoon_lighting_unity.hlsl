#ifndef VRMC_MATERIALS_MTOON_LIGHTING_UNITY_INCLUDED
#define VRMC_MATERIALS_MTOON_LIGHTING_UNITY_INCLUDED

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_define.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./vrmc_materials_mtoon_attribute.hlsl"
#include "./crc_game_lighting.hlsl"

struct UnityLighting
{
    half3 indirectLight;
    half3 indirectLightEqualized;
    half3 directLightColor;
    half3 directLightDirection;
    half3 directLightAttenuation;
};

UnityLighting GetUnityLighting(const Varyings input, const half3 normalWS)
{
    MTOON_LIGHT_DESCRIPTION(input, atten, lightDir, lightColor);

    // URP の主光源・球面調和をそのまま使う案は採らない。屋内の色・時間帯・ライトボリュームが効かず、ゲームのキャラと明るさと色味がずれる
    const half3 mainColor = MToon_LightLayerMatches(mainLight) ? CrcGame_MainLightColor(mainLight.color, input.positionWS) : half3(0, 0, 0);
    const half3 mainDirection = CrcGame_MainLightDirection(lightDir);
    const half shadow = CrcGame_MainLightShadow(mainLight.shadowAttenuation);

    if (MToon_IsForwardBasePass())
    {
        const half3 ambient = CrcGame_AmbientColor(normalWS, input.positionWS);
        const half3 ambientEqualized = CrcGame_AmbientFromSH(
            (MToon_SampleSH(half3(0, 1, 0)) + MToon_SampleSH(half3(0, -1, 0))) * 0.5, input.positionWS);
        const half balance = CrcGame_IndoorBalanceScale(mainColor, ambient);

        UnityLighting output;
        // 屋内は主光源が黒でも、環境光の一部にセル画の陰影を付ける。
        const half cel = CrcGame_Indoor() * (1 - CrcGame_Outdoor()) * _CelTone * _CelIndoor;
        const half3 key = lerp(ambient, ambientEqualized, _GiEqualization) * cel;
        output.indirectLight = ambient * (1 - cel) * balance;
        output.indirectLightEqualized = ambientEqualized * (1 - cel) * balance;
        output.directLightColor = (mainColor + key) * balance;
        output.directLightDirection = mainDirection;
        output.directLightAttenuation = shadow * mainLight.distanceAttenuation;
        return output;
    }
    UnityLighting output;
    output.indirectLight = 0;
    output.indirectLightEqualized = 0;
    output.directLightColor = mainColor;
    output.directLightDirection = mainDirection;
    output.directLightAttenuation = shadow * mainLight.distanceAttenuation;
    return output;
}

#ifdef MTOON_URP
UnityLighting GetAdditionalUnityLighting(const Varyings input, const half3 normalWS, int lightIndex)
{

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord = input.shadowCoord;
    #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    #else
    float4 shadowCoord = float4(0, 0, 0, 0);
    #endif

    half4 shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);
    Light light = GetAdditionalLight(lightIndex, input.positionWS, shadowMask);

    #if USE_FORWARD_PLUS
    const int perObjectLightIndex = lightIndex;
    #else
    const int perObjectLightIndex = GetPerObjectLightIndex(lightIndex);
    #endif

    UnityLighting output;
    output.indirectLight = 0;
    output.indirectLightEqualized = 0;
    // 影を減衰に掛ける案は採らない。ゲームは影の分をライトごとの影の強さで引くので、影の濃さがずれる
    output.directLightColor = MToon_LightLayerMatches(light)
        ? CrcGame_AdditionalLightColor(light.color, CrcGame_ReceivedShadow(light.shadowAttenuation), perObjectLightIndex)
        : half3(0, 0, 0);
    output.directLightDirection = light.direction;
    // URP の light.distanceAttenuation（1/d²）を使う案は採らない。ゲームは独自の減衰で、ライトの近くでは URP の方がずっと明るい
    output.directLightAttenuation = CrcGame_AdditionalLightAttenuation(perObjectLightIndex, input.positionWS);
    return output;
}

/// ゲームの輪郭線に追加ライトが足す色。lineColor は線の色。ゲームの輪郭線はライトごとの強さ（CrcGame_AdditionalLightColor）を使わない
half3 GetCrcOutlineAdditionalLighting(const Varyings input, const half3 lineColor, const uint lightIndex)
{
    half4 shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);
    Light light = GetAdditionalLight(lightIndex, input.positionWS, shadowMask);

    #if USE_FORWARD_PLUS
    const int perObjectLightIndex = lightIndex;
    #else
    const int perObjectLightIndex = GetPerObjectLightIndex(lightIndex);
    #endif

    if (!MToon_LightLayerMatches(light))
    {
        return 0;
    }
    return lineColor * light.color
        * (2 * CrcGame_ReceivedShadow(light.shadowAttenuation) * CrcGame_AdditionalLightAttenuation(perObjectLightIndex, input.positionWS));
}
#endif

#endif

