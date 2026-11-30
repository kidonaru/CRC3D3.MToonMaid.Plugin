#ifndef CRC_GAME_SHADING_INCLUDED
#define CRC_GAME_SHADING_INCLUDED

// 「ゲームの陰影」ON（_UseShadowRateToon が 1）の経路。ゲームのキャラ用シェーダーの陰影（影マップ・_ShadowColor・
// トゥーンランプ）・リム・輪郭線の色の式を写す。照明の入力は crc_game_lighting.hlsl の値をそのまま使う

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./crc_game_lighting.hlsl"

TEXTURE2D(_RimMaskMap);

inline bool CrcGame_UseGameShading()
{
    return _UseShadowRateToon > 0.5;
}

/// 陰影の係数（1 が光側）へ設定の陰影の濃さを当てる。1 未満で光側へ寄せ、1 を超えると影側をさらに暗くする
inline half3 CrcGame_ShadeByStrength(half3 factor, half strength)
{
    return max(0, lerp(1, factor, strength));
}

/// 主光源の影色の係数。shadow は屋内で 1 へ寄せた後の影の値（CrcGame_MainLightShadow）
inline half3 CrcGame_ShadowTint(half shadow)
{
    return lerp(_ShadowColor.rgb, 1, 0.5 + 0.5 * shadow);
}

/// トゥーンランプの係数。_USE_TOON_RAMP_TEX が無ければ 1
half CrcGame_ToonRamp(float3 normalWS, float3 lightDirWS)
{
    UNITY_BRANCH
    if (!_USE_TOON_RAMP_TEX)
    {
        return 1;
    }
    const float u = dot(lightDirWS, normalWS) * 0.495 + 0.5;
    return lerp(1, MTOON_SAMPLE_TEXTURE2D_LOD(_ShadowRateToon, float2(u, 0.5), 0).r, _ShadowToonBlend);
}

/// リムのマスク（_MainTex と同じ UV・同じサンプラー）
inline half CrcGame_RimMask(float2 uv)
{
    return SAMPLE_TEXTURE2D(_RimMaskMap, sampler_MainTex, uv).r;
}

/// ゲームのリム。鋭さと持ち上げは、プラグインがゲームの _RimPower・_RimShift に設定を当てて書いた _RimFresnelPower・_RimLift を読む
inline half3 CrcGame_RimColor(float3 normalWS, float3 viewDirWS, float2 uv)
{
    // ゲームの _RimPower・_RimShift を直接読む案は採らない。設定の「鋭さの倍率」「持ち上げの加算」が効かなくなる
    const half rim = min(pow(abs(1 - saturate(dot(viewDirWS, normalWS)) + _RimLift), _RimFresnelPower), 1);
    return rim * _RimColor.rgb * CrcGame_RimMask(uv);
}

/// 主光源の項と環境光の項の和（追加ライトは呼ぶ側で足す）。albedo はリムを足した後の色、highlight はゲームの式のハイライト。
/// faceFrontWeight は顔の前面の重み（半面の影が無ければ 0）。前面ではランプを外し、陰影は CrcGame_ApplyHairFaceShadow に任せる。
/// shadeStrength は陰影の濃さ（1 でゲームと同じ）
half3 CrcGame_ShadedColor(half3 albedo, half3 highlight, float3 normalWS, half3 mainColor, float3 mainDirWS, half mainShadow, half3 ambient,
    half faceFrontWeight, half shadeStrength)
{
    // 顔の前面にもランプを残す案は採らない。法線の陰影と半面の影が重なって二重に暗くなる
    const half3 ramp = CrcGame_ShadeByStrength(lerp(CrcGame_ToonRamp(normalWS, mainDirWS), 1, faceFrontWeight), shadeStrength);
    const half3 tint = CrcGame_ShadeByStrength(CrcGame_ShadowTint(mainShadow), shadeStrength);
    const half3 mainTerm = (albedo * ramp + highlight * mainColor) * tint * mainColor;
    return mainTerm + ambient * albedo;
}

/// 前髪の影と半面の影を、屋内の独自の影と同じく仕上がった色へ _ShadowColor で掛ける。
/// hairCoverage は前髪に遮られた割合、faceFrontWeight・faceHalfLit は半面の影（無ければ 0・0・1）。
/// 前髪の影の強さ 1 で影色そのもの、1 を超える分（最大 2）で影色をもう一度掛けるところまで濃くし、最後に陰影の濃さを当てる
half3 CrcGame_ApplyHairFaceShadow(half3 color, half hairCoverage, half faceFrontWeight, half faceHalfLit)
{
    // 主光源の項だけを下げる案は採らない。屋内は顔の主光源の項が 0、昼の屋外は顔が白飛びしていて、画面に出ない
    const half lit = (1 - hairCoverage * saturate(_HairShadowStrength)) * lerp(1, faceHalfLit, faceFrontWeight);
    const half deepen = hairCoverage * saturate(_HairShadowStrength - 1);
    return color * CrcGame_ShadeByStrength(lerp(_ShadowColor.rgb, 1, lit) * lerp(1, _ShadowColor.rgb, deepen), _ShadeStrength);
}

/// 輪郭線の線の色。_UseOutlineTex が 0（設定で上書きした色）なら _OutlineColor、1 ならゲームの _OutlineTex
inline half3 CrcGame_OutlineLineColor(float2 uv)
{
    return _UseOutlineTex > 0.5 ? MTOON_SAMPLE_TEXTURE2D(_OutlineTex, uv).rgb : _OutlineColor.rgb;
}

/// ゲームの輪郭線の色（主光源と環境光の分）。追加ライトは含まない
half3 CrcGame_OutlineColor(half3 lineColor, float3 normalWS, half3 mainColor, float3 mainDirWS, half mainShadow, half3 ambient)
{
    // _USE_TOON_RAMP_TEX で分ける案は採らない。ゲームの輪郭線はキーワードに関係なく常にランプを (u, u) の rgb で読む
    const float u = dot(normalWS, mainDirWS) * 0.495 + 0.5;
    const half3 ramp = lerp(1, MTOON_SAMPLE_TEXTURE2D_LOD(_ShadowRateToon, float2(u, u), 0).rgb, _ShadowToonBlend);
    return lineColor * ambient + lineColor * mainColor * CrcGame_ShadeByStrength(ramp * saturate(2 * mainShadow), _ShadeStrength);
}

#endif
