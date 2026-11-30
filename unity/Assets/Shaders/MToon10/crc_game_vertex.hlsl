#ifndef CRC_GAME_VERTEX_INCLUDED
#define CRC_GAME_VERTEX_INCLUDED

// ゲームの頂点の表現（腹の揺れ）。値は Harayure（TBody.LateUpdate）がマテリアルに書く。
// 全パスで同じ変位を掛ける。パスごとにずれると輪郭線や影が浮く

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"

TEXTURE2D(_HarayureTex);
SAMPLER(sampler_HarayureTex);

/// 腹の揺れで頂点を動かす量（ワールド空間）。_USE_HARAYURE が無ければ 0。uv0 は ST を掛ける前の UV
float3 CrcGame_HarayureOffsetWS(float2 uv0)
{
    UNITY_BRANCH
    if (!_USE_HARAYURE)
    {
        return 0;
    }
    const float2 fromCenter = uv0 - _HaraCenterUV.xy;
    const float3 offsetUv = _VtxOffsetUV.xyz;
    const float waveWeight = max(dot(
        fromCenter * rsqrt(max(dot(fromCenter, fromCenter), 1e-12)),
        (offsetUv * rsqrt(max(dot(offsetUv, offsetUv), 1e-12))).xy), 0);
    const float4 hara = SAMPLE_TEXTURE2D_LOD(_HarayureTex, sampler_HarayureTex, uv0, 0);
    return _VtxOffset.xyz * hara.r + _VtxWave.xyz * hara.b * waveWeight;
}

#endif
