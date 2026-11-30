#ifndef CRC_FACE_OVERDRAW_INCLUDED
#define CRC_FACE_OVERDRAW_INCLUDED

// ゲームの「前髪越しの目と眉」（FaceOverdrawController・OverdrawFaceLayer・HairOwnerMaskRenderFeature）を MToon で受ける。
// 入力はすべてゲームが書く。プラグインは書かない。

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./crc_game_lighting.hlsl"

float _FaceOverdrawSystemActive;
float _HairOwnerMaskEnabled;
float _HeadDominanceEnabled;
int _HeadDomCount;
float4x4 _HeadDomWorldToLocal[8];
float4 _HeadDomOwnerEnc[8];

TEXTURE2D(_FaceOverdrawTex);
TEXTURE2D(_FaceOverdrawTexIDMap);
TEXTURE2D(_FaceOverdrawDepthTex);
TEXTURE2D(_FaceOverdrawMaskTex);
TEXTURE2D(_HairOwnerTexture);
TEXTURE2D(_HairDepthTexture);
TEXTURE2D(_FaceCoreOwnerTexture);
TEXTURE2D(_FaceCoreDepthTexture);

static const int2 CRC_FACE_RING8[8] =
{
    int2(1, 0), int2(-1, 0), int2(0, 1), int2(0, -1),
    int2(1, 1), int2(1, -1), int2(-1, 1), int2(-1, -1)
};

inline uint CrcFace_OwnId()
{
    return (uint)round(saturate(_FaceOverdrawID) * 255.0);
}

inline bool CrcFace_IsOtherOwner(float owner)
{
    return owner > _OwnerNoneEps && abs(owner - _FaceOverdrawID) > _OwnerSameEps;
}

/// 画面の画素位置を、解像度の違うマスクのテクセル位置に直す。size が 0 ならテクスチャが無い
inline int2 CrcFace_ScreenToTexel(TEXTURE2D(tex), float2 pixel, out float2 scale, out uint2 size)
{
    uint w, h;
    tex.GetDimensions(w, h);
    size = uint2(w, h);
    scale = (float2)size / max(_ScaledScreenParams.xy, 1.0);
    return clamp((int2)(scale * pixel), 0, (int2)size - 1);
}

/// 点サンプル・クランプと同じテクセルを読む（サンプラーを使わない）
inline float4 CrcFace_LoadUv(TEXTURE2D(tex), float2 uv)
{
    uint w, h;
    tex.GetDimensions(w, h);
    const int2 size = int2(w, h);
    return LOAD_TEXTURE2D(tex, clamp((int2)floor(uv * size), 0, size - 1));
}

inline float CrcFace_LoadR(TEXTURE2D(tex), int2 p, uint2 size)
{
    return LOAD_TEXTURE2D(tex, clamp(p, 0, (int2)size - 1)).r;
}

/// ほかのキャラの頭（楕円体）が refDepth より手前で視線に入っていれば 0、無ければ 1
float CrcFace_HeadDominance(float3 positionWS, float refDepth, float surfDepth)
{
    const uint ownId = CrcFace_OwnId();
    if (_HeadDominanceEnabled < 0.5 || ownId == 0)
    {
        return 1;
    }
    const float3 toCam = unity_OrthoParams.w == 0 ? (_WorldSpaceCameraPos - positionWS) : UNITY_MATRIX_V[2].xyz;
    const float3 rayO = positionWS + toCam;
    const float3 rayD = -toCam;
    float tMin = 1e30;
    [loop] for (int i = 0; i < min(_HeadDomCount, 8); i++)
    {
        const uint enc = (uint)round(saturate(_HeadDomOwnerEnc[i].x) * 255.0);
        if (enc == 0 || enc == ownId)
        {
            continue;
        }
        const float4x4 m = _HeadDomWorldToLocal[i];
        const float3 d = mul((float3x3)m, rayD);
        const float a = dot(d, d);
        if (a <= 0)
        {
            continue;
        }
        const float3 o = mul(m, float4(rayO, 1)).xyz;
        const float b = dot(o, d);
        const float disc = b * b - a * (dot(o, o) - 1);
        if (disc < 0)
        {
            continue;
        }
        const float t = (-b - sqrt(max(disc, 0))) / a;
        if (t <= 0)
        {
            continue;
        }
        tMin = min(tMin, t);
    }
    if (!(tMin <= 1e29))
    {
        return 1;
    }
    return smoothstep(refDepth - 0.03, refDepth, tMin * surfDepth);
}

inline bool CrcFace_CoreHit(int2 p, uint2 size, float depth, float bias)
{
    return CrcFace_IsOtherOwner(CrcFace_LoadR(_FaceCoreOwnerTexture, p, size))
        && CrcFace_LoadR(_FaceCoreDepthTexture, p, size) + bias < depth;
}

/// ほかのキャラの髪か顔が depth（目・顔のアイ深度）より手前にあるか
bool CrcFace_EyeOccludedByOther(float depth, float2 pixel)
{
    const bool ownIdValid = _FaceOverdrawID > _OwnerNoneEps;
    const float bias = max(depth * _HairEyeDepthBiasRel, _HairEyeDepthBiasAbs);

    float2 hairScale;
    uint2 hairSize;
    const int2 hp = CrcFace_ScreenToTexel(_HairOwnerTexture, pixel, hairScale, hairSize);
    if (all(hairSize != 0) && ownIdValid)
    {
        const float owner = CrcFace_LoadR(_HairOwnerTexture, hp, hairSize);
        const float hairDepth = CrcFace_LoadR(_HairDepthTexture, hp, hairSize);
        if (CrcFace_IsOtherOwner(owner) && hairDepth + bias < depth)
        {
            return true;
        }
    }

    float2 coreScale;
    uint2 coreSize;
    const int2 fp = CrcFace_ScreenToTexel(_FaceCoreOwnerTexture, pixel, coreScale, coreSize);
    if (!(coreSize.x > 0 && coreSize.y > 0) || !ownIdValid)
    {
        return false;
    }
    if (CrcFace_CoreHit(fp, coreSize, depth, bias))
    {
        return true;
    }
    const float ringBias = bias + 0.03;
    const int2 step8 = max((int2)round(coreScale * 8.0), 1);
    const int2 step18 = max((int2)round(coreScale * 18.0), 1);
    [loop] for (int i = 0; i < 8; i++)
    {
        if (CrcFace_CoreHit(fp + CRC_FACE_RING8[i] * step8, coreSize, depth, ringBias)
            || CrcFace_CoreHit(fp + CRC_FACE_RING8[i] * step18, coreSize, depth, ringBias))
        {
            return true;
        }
    }
    return false;
}

/// 目・眉などの顔の部品が、ほかのキャラの髪や顔に隠れる画素を捨てる（フラグメントの先頭で呼ぶ）
void CrcFace_ClipEyeOccludedByOther(float3 positionWS, float4 positionCS)
{
    UNITY_BRANCH
    if (_FaceEyeOcclusionTest > 0.5 && _HairOwnerMaskEnabled > 0.5)
    {
        const float fragDepth = LinearEyeDepth(positionCS.z, _ZBufferParams);
        const bool otherHeadInFront = CrcFace_HeadDominance(positionWS, fragDepth, fragDepth) < 0.5;

        bool ownerIsOther = false;
        float2 hairScale;
        uint2 hairSize;
        const int2 hp = CrcFace_ScreenToTexel(_HairOwnerTexture, positionCS.xy, hairScale, hairSize);
        if (all(hairSize != 0)
            && CrcFace_IsOtherOwner(CrcFace_LoadR(_HairOwnerTexture, hp, hairSize)))
        {
            ownerIsOther = true;
        }
        else
        {
            float2 coreScale;
            uint2 coreSize;
            const int2 fp = CrcFace_ScreenToTexel(_FaceCoreOwnerTexture, positionCS.xy, coreScale, coreSize);
            if (coreSize.x > 0 && coreSize.y > 0)
            {
                ownerIsOther = CrcFace_IsOtherOwner(CrcFace_LoadR(_FaceCoreOwnerTexture, fp, coreSize));
                const int2 step8 = max((int2)round(coreScale * 8.0), 1);
                [loop] for (int i = 0; i < 8 && !ownerIsOther; i++)
                {
                    ownerIsOther = CrcFace_IsOtherOwner(CrcFace_LoadR(_FaceCoreOwnerTexture, fp + CRC_FACE_RING8[i] * step8, coreSize));
                }
            }
        }
        clip(otherHeadInFront && ownerIsOther ? -1 : 1);
        clip(CrcFace_EyeOccludedByOther(fragDepth, positionCS.xy) ? -1 : 1);
    }
}

inline float CrcFace_Luma(float3 c)
{
    return dot(c, float3(0.299, 0.587, 0.114));
}

inline float4 CrcFace_SampleMask(float2 uv)
{
    return saturate(SAMPLE_TEXTURE2D(_FaceOverdrawMaskTex, sampler_CrcLinearClamp, uv));
}

/// 髪のライティング済みの色に、キャプチャした自分の顔（目・眉など）を重ねる
half3 CrcFace_Composite(half3 color, float hairAlpha, float3 positionWS, float4 positionCS, float3 viewDirWS)
{
    UNITY_BRANCH
    if (!(_UseFaceOverdraw > 0.5 && _FaceOverdrawCompositeEnabled > 0.5 && _FaceOverdrawSystemActive > 0.5))
    {
        return color;
    }
    const float3 V = normalize(viewDirWS);
    const uint ownId = CrcFace_OwnId();

    bool headFound = false;
    float sideDot = 0;
    if (ownId != 0)
    {
        [loop] for (int i = 0; i < min(_HeadDomCount, 8); i++)
        {
            const uint enc = (uint)round(saturate(_HeadDomOwnerEnc[i].x) * 255.0);
            if (enc != ownId)
            {
                continue;
            }
            const float3 axisX = _HeadDomWorldToLocal[i][0].xyz;
            if (dot(axisX, axisX) > 0)
            {
                sideDot = abs(dot(V, normalize(axisX)));
                headFound = true;
            }
            break;
        }
    }
    const float side = headFound ? sideDot : abs(V.x);

    float W = 1 - smoothstep(0.34, 0.70, abs(V.y));
    if (W <= 0.001)
    {
        return color;
    }
    const float2 px = 1.0 / _ScaledScreenParams.xy;
    float2 suv;
    suv.x = positionCS.x * px.x;
    suv.y = 1 - (positionCS.y * px.y * _ScaleBiasRt.x + _ScaleBiasRt.y);

    float4 id = CrcFace_LoadUv(_FaceOverdrawTexIDMap, suv);
    float2 foundUV = suv;
    bool viaNeighbor = false;
    if (id.g <= 0.001)
    {
        [loop] for (int i = 0; i < 8; i++)
        {
            const float2 nuv = suv + CRC_FACE_RING8[i] * px;
            const float4 n = CrcFace_LoadUv(_FaceOverdrawTexIDMap, nuv);
            if (n.g > 0.001)
            {
                id = n;
                foundUV = nuv;
                viaNeighbor = true;
                break;
            }
        }
    }

    const float2 fd = CrcFace_LoadUv(_FaceOverdrawDepthTex, foundUV).ra;
    if (fd.y <= 0.002)
    {
        return color;
    }
    const float hairEye = -TransformWorldToView(positionWS).z;
    const float faceDepth = fd.x;
    const uint partByte = (uint)floor(id.g * 255 + 0.5);
    const uint part = partByte % 16;
    const uint sideCode = partByte / 16;
    const bool isPart4 = part == 4;
    const float diff = faceDepth - hairEye;
    if (!(diff > (isPart4 ? -0.012 : 0.001) && diff < 0.16))
    {
        return color;
    }
    W *= 1 - smoothstep(0.08, 0.16, diff);
    if (isPart4)
    {
        W *= smoothstep(-0.012, -0.006, diff);
    }
    const float idB = saturate(id.b);
    if (W <= 0.001 || !(abs(id.r - _FaceOverdrawID) <= 0.0015 && idB > 0.001))
    {
        return color;
    }
    if (_HairOwnerMaskEnabled > 0.5 && CrcFace_EyeOccludedByOther(faceDepth, positionCS.xy))
    {
        return color;
    }

    const float3 objPos = TransformWorldToObject(positionWS);
    const float r = length((objPos - _FaceOverdrawBoundsCenter.xyz) / max(abs(_FaceOverdrawBoundsExtent.xyz), 1e-4));
    const float boundsFade = smoothstep(1.05, 1.75, r);
    const float angleFade = max(smoothstep(0.60, 0.88, abs(V.y)), smoothstep(0.60, 0.88, side));
    const float dom = CrcFace_HeadDominance(positionWS, faceDepth, hairEye);

    if (isPart4)
    {
        float k = min(1 - angleFade * boundsFade, 1 - smoothstep(1.7, 2.4, r));
        k = saturate(dom * (W * k));
        k *= 1 - smoothstep(0.74, 0.93, side);
        const float a4 = viaNeighbor ? 0 : saturate(id.a * 1.1);
        const float soft = 1 - pow(1 - a4, 2.5);
        k = saturate(k * 1.3) * idB * 0.88;
        k *= smoothstep(0.02, 0.07, a4);
        k = min(k * soft, 1);
        if (k > 0.001)
        {
            const float4 s = 2 * SAMPLE_TEXTURE2D_LOD(_FaceOverdrawTex, sampler_CrcLinearClamp, suv, 0)
                + SAMPLE_TEXTURE2D_LOD(_FaceOverdrawTex, sampler_CrcLinearClamp, suv + float2(px.x, 0), 0)
                + SAMPLE_TEXTURE2D_LOD(_FaceOverdrawTex, sampler_CrcLinearClamp, suv - float2(px.x, 0), 0)
                + SAMPLE_TEXTURE2D_LOD(_FaceOverdrawTex, sampler_CrcLinearClamp, suv + float2(0, px.y), 0)
                + SAMPLE_TEXTURE2D_LOD(_FaceOverdrawTex, sampler_CrcLinearClamp, suv - float2(0, px.y), 0);
            float3 face = s.a > 0.004 ? saturate(s.rgb / s.a) : color * 0.45;
            face = lerp(face, min(face, color * 0.65), 0.45);
            color = lerp(color, face, k);
        }
        return color;
    }

    const float is2 = part == 2;
    const float is3 = part == 3;
    const float is5 = part == 5;
    const float is8 = part == 8;
    const float is9 = part == 9;
    const float anyPart = min(min(is9 + is3 + is2, 1) + min(is5 + is8, 1), 1);
    const float is93 = min(is9 + is3, 1);
    const float is58 = min(is5 + is8, 1);
    if (anyPart <= 0.5)
    {
        return color;
    }
    const float4 face = SAMPLE_TEXTURE2D(_FaceOverdrawTex, sampler_CrcLinearClamp, suv);
    const float2 fw = abs(ddx(suv)) + abs(ddy(suv));
    const float4 mc = CrcFace_SampleMask(suv);
    const float4 sum4 = CrcFace_SampleMask(suv + float2(fw.x, 0)) + CrcFace_SampleMask(suv - float2(fw.x, 0))
        + CrcFace_SampleMask(suv + float2(0, fw.y)) + CrcFace_SampleMask(suv - float2(0, fw.y));
    const float4 m = mc + 0.7 * ((4 * mc + sum4) / 8 - mc);

    const float lumaFace = CrcFace_Luma(saturate(face.rgb));
    const float t9 = is9 * max(smoothstep(0.006, 0.08, m.r), smoothstep(0.12, 0.46, lumaFace));
    const float3 c = saturate(face.rgb / max(face.a, 0.001));
    const float cmax = max(max(c.r, c.g), c.b);
    const float cmin = min(min(c.r, c.g), c.b);
    const float white = (1 - smoothstep(0.32, 0.58, cmax - cmin)) * smoothstep(0.22, 0.48, cmin) * smoothstep(0.42, 0.66, CrcFace_Luma(c));
    const float tA = max(t9, is3 * white);
    const float E = min(max(is93 * min(tA, 1), is93 * max(m.r, m.g)), 1);
    float R = max(is2 * tA, is2 * m.b);
    R = max(R, E);
    R = max(R, smoothstep(0.004, 0.08, face.a) * anyPart);
    R = min(max(is58 * m.a, R), 1);
    const float gR = smoothstep(0.004, 0.045, R);
    if (R * gR <= 0.002)
    {
        return color;
    }
    const bool skipFace = is9 > 0.5
        ? max(smoothstep(0.10, 0.46, lumaFace), smoothstep(0.04, 0.18, face.a)) <= 0.001
        : face.a <= 0.004;
    if (skipFace)
    {
        return color;
    }

    const float hairA = smoothstep(0.18, 0.76, hairAlpha);
    const float bf = 1 - max(smoothstep(1.35, 1.85, r), angleFade) * boundsFade;
    const float eyeL = clamp(_FaceOverdrawEyeRevealLeft, 0, 12);
    const float eyeR = clamp(_FaceOverdrawEyeRevealRight, 0, 12);
    const float reveal = sideCode == 1 ? eyeL : (sideCode == 2 ? eyeR : 0);
    const float revealSoft = smoothstep(0, 12, reveal) * anyPart;
    const float revealStrong = smoothstep(0.18, 1.0, reveal / 12) * anyPart;
    const float notEyeB = (1 - E) * saturate(m.b);
    const float sideA = 1 - smoothstep(0.74, 0.96, side);
    const float sideB = 1 - smoothstep(0.94, 0.999, side);
    const float sideC = 1 - smoothstep(0.74, 0.93, side);
    const float hairAF = 0.55 + 0.45 * smoothstep(0.02, 0.36, hairA);
    const float lumF = 0.78 + 0.22 * smoothstep(0.13, 0.42, CrcFace_Luma(color));
    const float topF = 1 - smoothstep(0.72, 0.95, abs(V.y));

    float base = (0.88 + 0.08 * anyPart) * sideB * topF;
    base = lerp(base, min(base, 0.65), notEyeB);
    const float K = lerp(base, 1, idB);

    float A = hairAF * (gR * sideA) * lumF * W;
    A = saturate(bf * A) * dom;
    A *= smoothstep(0.004, 0.07, R * gR);
    A *= smoothstep(0.025, 0.22, R);
    A *= revealSoft;
    if (min(A, min(K, idB)) <= 0.001 && revealStrong <= 0.001)
    {
        return color;
    }
    float amount = lerp(min(K, A), saturate(dom * W * bf), revealStrong);
    amount *= sideC;
    amount *= 1 + 1.5 * smoothstep(0.20, 0.50, face.a) * notEyeB;
    const float k = min(K, amount) * idB;
    return color * (1 - saturate(face.a * k)) + min(face.rgb, face.a) * k;
}

#endif
