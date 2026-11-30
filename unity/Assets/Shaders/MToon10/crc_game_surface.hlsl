#ifndef CRC_GAME_SURFACE_INCLUDED
#define CRC_GAME_SURFACE_INCLUDED

// ゲームの表面の表現（UV の回転・スクロール、乳輪・乳首の重ね描き）。値はゲームがマテリアルに書く

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"

TEXTURE2D(_NyurinTex);
SAMPLER(sampler_NyurinTex);
TEXTURE2D(_ChikubiTex);
SAMPLER(sampler_ChikubiTex);

/// ゲームと同じく uv0 を中心 0.5 で _UVRotAngle（ラジアン）回し、_MainTex_ST を掛け、スクロールを足した UV。
/// ゲームが回さない影・深度のパスでは _MainTex_ST だけを掛ける
float2 CrcGame_TransformUv(float2 uv0)
{
    #if defined(CRC_SHADOW) || defined(CRC_DEPTH) || defined(CRC_NORMALS)
    return uv0 * _MainTex_ST.xy + _MainTex_ST.zw;
    #else
    float2 uv = uv0;
    #if !defined(MTOON_PASS_OUTLINE)
    float s, c;
    sincos(_UVRotAngle, s, c);
    const float2 p = uv0 - 0.5;
    uv = float2(c * p.x - s * p.y, s * p.x + c * p.y) + 0.5;
    #endif
    return uv * _MainTex_ST.xy + _MainTex_ST.zw + frac(_Time.y * _UVScrollSpeed.xy) * _UVScrollEnable;
    #endif
}

/// 乳輪（uv1 に _NyurinTex_ST を掛けた UV）と乳首（uv2）を、それぞれのアルファで色に重ねる。USE_NYURIN が無ければそのまま返す
half3 CrcGame_ApplyNyurin(half3 color, float4 nyurinUv)
{
    UNITY_BRANCH
    if (USE_NYURIN)
    {
        const half4 nyurin = SAMPLE_TEXTURE2D(_NyurinTex, sampler_NyurinTex, nyurinUv.xy);
        color = lerp(color, nyurin.rgb, nyurin.a * _NyurinAlpha);
        const half4 chikubi = SAMPLE_TEXTURE2D(_ChikubiTex, sampler_ChikubiTex, nyurinUv.zw);
        color = lerp(color, chikubi.rgb, chikubi.a * _ChikubiAlpha);
    }
    return color;
}

#endif
