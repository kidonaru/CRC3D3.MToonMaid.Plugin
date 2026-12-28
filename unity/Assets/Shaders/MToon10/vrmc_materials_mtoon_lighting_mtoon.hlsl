#ifndef VRMC_MATERIALS_MTOON_LIGHTING_MTOON_INCLUDED
#define VRMC_MATERIALS_MTOON_LIGHTING_MTOON_INCLUDED

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_define.hlsl"
#include "./vrmc_materials_mtoon_utility.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./vrmc_materials_mtoon_lighting_unity.hlsl"
#include "./crc_game_shading.hlsl"

struct MToonInput
{
    float2 uv;
    float2 pixel;
    float3 positionWS;
    half3 normalWS;
    half3 viewDirWS;
    half3 litColor;
    
    half3 baseColor;
    half alpha;
    
    bool isSclera;
    half3 scleraColor;

    // ライトごとに読むのは採らない。追加ライトのループの中で勾配つきのサンプルになり、d3d11 で展開できずコンパイルが失敗する。ループの前に 1 回だけ読んで渡す
    half shadingShift;
    half clothFoldShadow;
    half3 shadowTexColor;
    half4 hiTexColor;
};

inline half CrcCel_WaveAroundHead(float3 positionWS)
{
    const float3 p = positionWS - _FaceHalfCenter.xyz;
    const float angle = atan2(dot(p, cross(_FaceHalfUp.xyz, _FaceHalfForward.xyz)), dot(p, _FaceHalfForward.xyz) + 1e-5);
    return 0.5 + 0.12 * sin(3 * angle + 0.3) + 0.24 * sin(7 * angle - 2.0) + 0.14 * sin(13 * angle + 0.5);
}

inline float CrcCel_PixelMeters(float3 positionWS)
{
    return -2 * TransformWorldToView(positionWS).z / (abs(UNITY_MATRIX_P._m11) * _ScaledScreenParams.y);
}

inline half4 CrcCel_HairStreaks(float2 uv, float2 uvDx, float2 uvDy, float pixelMeters)
{
    const float across = uv.x / _CelHairMarkSpacing;
    const float shift = 2 * sin(across * 0.5);
    half gloss = 0;
    [unroll]
    for (int j = -3; j <= 3; ++j)
        gloss += MTOON_SAMPLE_TEXTURE2D_GRAD(_HiTex, uv + float2(0, (j * 8 / 3.0 + shift) * _CelHairMarkSpacing), uvDx, uvDy).a;
    UNITY_BRANCH
    if (gloss < 0.05h)
        return 0;
    half4 sum = 0;
    float total = 0;
    const float closeUpPixelMeters = 0.0007;
    const int steps = pixelMeters < closeUpPixelMeters ? 16 : 8;
    [loop]
    for (int i = -steps; i <= steps; ++i)
    {
        const float at = i * 8.0 / steps;
        const float weight = 1 - 0.01 * at * at;
        const half4 mark = MTOON_SAMPLE_TEXTURE2D_GRAD(_HiTex, uv + float2(0, (at + shift) * _CelHairMarkSpacing), uvDx, uvDy);
        sum += half4(mark.rgb * mark.a, mark.a) * weight;
        total += weight;
    }
    const half threshold = 0.22 * (1 + 0.15 * sin(across * 0.76 + 0.7) * sin(across * 0.29));
    const half streak = lerp(smoothstep(threshold, threshold + 0.12h, sum.a / total), saturate(1.2h * sum.a / total),
        smoothstep(0.0009, 0.0014, pixelMeters));
    return half4(sum.rgb / max(sum.a, 0.001h), streak);
}

inline half4 CrcCel_HairHighlight(const MToonInput input, float2 uvDx, float2 uvDy)
{
    const float strength = _CelTone * _HairFlatness;
    const float scatter = _FaceHalfCenter.w > 0 ? _CelHairScatter * strength : 0;
    const float wave = CrcCel_WaveAroundHead(input.positionWS);
    const float2 uv = input.uv + float2(0, scatter * 0.015 * (wave - 0.5));
    const float pixelMeters = CrcCel_PixelMeters(input.positionWS);
    const float streaks = smoothstep(0, 0.7h, strength) * _CelHairBrush;
    half4 highlight = MTOON_SAMPLE_TEXTURE2D_GRAD(_HiTex, uv, uvDx, uvDy);
    UNITY_BRANCH
    if (streaks > 0)
        highlight = lerp(highlight, CrcCel_HairStreaks(uv, uvDx, uvDy, pixelMeters), streaks);
    highlight.a *= lerp(1, smoothstep(0.50, 0.75, wave), scatter);
    return highlight;
}

inline void MToon_PrefetchTextures(inout MToonInput input)
{
    // 暗黙の勾配のサンプルは採らない。値がループの中でしか使われないと、コンパイラがサンプルをループの中へ移してしまう
    const float2 uvDx = ddx(input.uv);
    const float2 uvDy = ddy(input.uv);
    if (MToon_IsParameterMapOn())
    {
        input.shadingShift = MTOON_SAMPLE_TEXTURE2D_GRAD(_ShadingShiftTex, input.uv, uvDx, uvDy).r * _ShadingShiftTexScale + _ShadingShiftFactor;
    }
    else
    {
        input.shadingShift = _ShadingShiftFactor;
    }
    input.shadowTexColor = input.isSclera ? input.scleraColor : MTOON_SAMPLE_TEXTURE2D_GRAD(_ShadowTex, input.uv, uvDx, uvDy).rgb;
    UNITY_BRANCH
    if (_CelTone * _HairFlatness > 0)
    {
        input.hiTexColor = CrcCel_HairHighlight(input, uvDx, uvDy);
    }
    else
    {
        input.hiTexColor = MTOON_SAMPLE_TEXTURE2D_GRAD(_HiTex, input.uv, uvDx, uvDy);
    }
}



inline bool MToon_GetScleraColor(const float2 uv, out half3 color)
{
    color = 0;
    if (_ScleraRect.z <= 0 || _ScleraRect.w <= 0)
    {
        return false;
    }
    const float2 n = (uv - _ScleraRect.xy) / _ScleraRect.zw;
    if (n.x < 0 || n.x > 1 || n.y < 0 || n.y > 1)
    {
        return false;
    }
    
    const half3 base = _ScleraColor.a > 0
        ? _ScleraColor.rgb
        : MTOON_SAMPLE_TEXTURE2D_LOD(_MainTex, _ScleraRect.xy + _ScleraRect.zw * float2(0.5, 0.1), 0).rgb;
    const float x = 2 * n.x - 1;
    const half edge = 1 - _ScleraShadowHeight - _ScleraShadowBend * x * x - _ScleraShadowRoll * x - _LidClose * _ScleraLidFollow;
    const half mask = smoothstep(edge, edge + max(_ScleraShadowSoftness * _ScleraShadowHeight, 1e-4), n.y) * _ScleraShadow;
    color = lerp(base, base * _ScleraShadowColor.rgb, mask);
    return true;
}

inline half GetMToonLighting_Reflectance_ShadingShift(const MToonInput input)
{
    return input.shadingShift;
}


inline float2 GetMToonLighting_ToonUvFromU(const float u)
{
    return float2(u, _ShadowRateToonV < 0 ? u : _ShadowRateToonV);
}

inline float2 GetMToonLighting_ToonUv(const half dotNL)
{
    return GetMToonLighting_ToonUvFromU(saturate((dotNL + _ShadowRateShift) * 0.5 + 0.5));
}


inline float2 MToon_ClampToTexels(const float2 uv, const float4 texelSize)
{
    // テクスチャの端まで読む案は採らない。Repeat のランプでは反対側の端の画素が混ざる
    const float2 halfTexel = texelSize.xy * 0.5;
    return clamp(uv, halfTexel, 1 - halfTexel);
}


inline half GetMToonLighting_ShadowRate(const half dotNL)
{
    const float2 uv = MToon_ClampToTexels(GetMToonLighting_ToonUv(dotNL), _ShadowRateToon_TexelSize);
    return _ShadowRateToon.SampleLevel(sampler_ShadowRateToon, uv, 0).r;
}

inline half GetMToonLighting_DotNL(const UnityLighting lighting, const MToonInput input)
{
    return dot(input.normalWS, lighting.directLightDirection);
}




#define MTOON_HAIR_SHADOW_BIAS 0.004



inline half SampleHairShadowPcf(const float2 uv, const float d)
{
    const float2 texel = _HairShadowTex_TexelSize.xy;
    const float2 st = uv * _HairShadowTex_TexelSize.zw - 0.5;
    const float2 f = frac(st);
    const float2 base = (floor(st) + 0.5) * texel;
    const half s00 = step(_HairShadowTex.SampleLevel(sampler_HairShadowTex, base, 0).r, d);
    const half s10 = step(_HairShadowTex.SampleLevel(sampler_HairShadowTex, base + float2(texel.x, 0), 0).r, d);
    const half s01 = step(_HairShadowTex.SampleLevel(sampler_HairShadowTex, base + float2(0, texel.y), 0).r, d);
    const half s11 = step(_HairShadowTex.SampleLevel(sampler_HairShadowTex, base + texel, 0).r, d);
    return lerp(lerp(s00, s10, f.x), lerp(s01, s11, f.x), f.y);
}

inline half GetMToonLighting_HairShadowCoverage(const MToonInput input)
{
    if (_HairShadowStrength <= 0 || MToon_IsOutlinePass())
    {
        return 0;
    }
    // 頭の半幅を基準に、前髪の投影を額と目元の奥行きに絞る。
    const float depth = dot(input.positionWS - _FaceHalfCenter.xyz, _FaceHalfForward.xyz);
    const half front = smoothstep(0.60, 0.76, depth / max(_FaceHalfCenter.w, 0.001));
    const float4 positionWS = float4(input.positionWS, 1);
    const float3 p = float3(dot(_HairShadowMatrixRow0, positionWS), dot(_HairShadowMatrixRow1, positionWS), dot(_HairShadowMatrixRow2, positionWS));
    
    if (front <= 0 || any(p.xy < 0) || any(p.xy > 1) || p.z > 1)
    {
        return 0;
    }
    const float2 texel = _HairShadowTex_TexelSize.xy;
    
    
    const float d = p.z - (MTOON_HAIR_SHADOW_BIAS + _HairShadowSoftness * texel.x);
    if (_HairShadowSoftness <= 0)
    {
        return front * SampleHairShadowPcf(p.xy, d);
    }
    
    const int n = min((int)ceil(_HairShadowSoftness) + 1, 4);
    const float2 spacing = texel * (_HairShadowSoftness / (n - 1));
    const float2 start = p.xy - texel * (_HairShadowSoftness * 0.5);
    half s = 0;
    [loop]
    for (int y = 0; y < n; y++)
    {
        [loop]
        for (int x = 0; x < n; x++)
        {
            s += SampleHairShadowPcf(start + float2(x, y) * spacing, d);
        }
    }
    return front * s / (n * n);
}



inline half3 GetMToonLighting_ToonRampLit()
{
    const float2 uv = MToon_ClampToTexels(GetMToonLighting_ToonUvFromU(1), _ToonRamp_TexelSize);
    return _ToonRamp.SampleLevel(sampler_ShadowRateToon, uv, 0).rgb;
}


#define MTOON_FACE_HALF_ELEVATION_FADE_START 1.0471976
#define MTOON_FACE_HALF_ELEVATION_FADE_END 1.5707963

#define MTOON_FACE_FRONT_FADE_WIDTH 0.3490659


inline half MToon_SmoothStepOrStep(const float edge0, const float edge1, const float x)
{
    return edge1 > edge0 ? smoothstep(edge0, edge1, x) : step(edge0, x);
}

inline bool MToon_IsFaceHalfShadowOn()
{
    return _FaceHalfShadow > 0.5 && dot(_FaceHalfForward.xyz, _FaceHalfForward.xyz) >= 1e-6;
}



inline half GetMToonLighting_FaceFrontWeight(const MToonInput input)
{
    const float angle = acos(clamp(dot(input.normalWS, normalize(_FaceHalfForward.xyz)), -1, 1));
    return 1 - smoothstep(_FaceFrontAngle, _FaceFrontAngle + MTOON_FACE_FRONT_FADE_WIDTH, angle);
}




inline half GetMToonLighting_FaceHalfLit(const UnityLighting lighting, const MToonInput input)
{
    const float3 l = lighting.directLightDirection;
    
    if (max(dot(l, l), 0) < 0.5)
    {
        return 1;
    }
    const float3 forward = normalize(_FaceHalfForward.xyz);
    const float3 up = normalize(_FaceHalfUp.xyz);
    const float3 right = cross(up, forward);
    const float lf = dot(l, forward);
    const float lr = dot(l, right);
    const float horizontal = sqrt(lf * lf + lr * lr);
    
    const float theta = horizontal > 1e-5 ? atan2(abs(lr), lf) : 0;
    const float elevation = atan2(abs(dot(l, up)), max(horizontal, 1e-5));
    const half k = 1 - smoothstep(MTOON_FACE_HALF_ELEVATION_FADE_START, MTOON_FACE_HALF_ELEVATION_FADE_END, elevation);
    const float halfFade = _FaceHalfFadeWidth * 0.5;
    const float fullFade = _FaceFullFadeWidth * 0.5;
    const half oppositeSideShadow = MToon_SmoothStepOrStep(_FaceHalfAngle - halfFade, _FaceHalfAngle + halfFade, theta) * k;
    const half lightSideShadow = MToon_SmoothStepOrStep(_FaceFullAngle - fullFade, _FaceFullAngle + fullFade, theta) * k;
    const float towardLight = dot(input.positionWS - _FaceHalfCenter.xyz, right) * sign(lr);
    const half t = MToon_SmoothStepOrStep(-_FaceHalfSoftness, _FaceHalfSoftness, towardLight);
    return 1 - lerp(oppositeSideShadow, lightSideShadow, t) * _FaceFrontShadowStrength;
}





inline half3 GetMToonLighting_ToonRamp(const UnityLighting lighting, const MToonInput input, const half dotNL, const half shadeStrength, const half faceFrontWeight)
{
    const float2 uv = MToon_ClampToTexels(GetMToonLighting_ToonUv(dotNL), _ToonRamp_TexelSize);

    const half3 ramp = lerp(_ToonRamp.SampleLevel(sampler_ShadowRateToon, uv, 0).rgb, GetMToonLighting_ToonRampLit(), faceFrontWeight);
    const half castShadow = MToon_IsOutlinePass() ? 1 : lighting.directLightAttenuation.x;
    const half nlRate = GetMToonLighting_ShadowRate(dotNL);

    const half nlUnshadowed = lerp(1, castShadow, nlRate) * lerp(1, nlRate, _FlatShadowRamp);
    const half unshadowed = lerp(nlUnshadowed, castShadow, faceFrontWeight);
    return max(0, lerp(GetMToonLighting_ToonRampLit(), lerp(_ToonRampDarkColor.rgb, ramp, unshadowed), shadeStrength));
}


inline half GetMToonLighting_Shade(const UnityLighting lighting, const MToonInput input, const half dotNL, const half faceFrontWeight)
{
    const half shadeShift = GetMToonLighting_Reflectance_ShadingShift(input);
    const half shadeToony = _ShadingToonyFactor;

    if (MToon_IsPbrCorrectOn())
    {
        const half shadeInput = dotNL;
        return mtoon_linearstep(-1.0 + shadeToony, +1.0 - shadeToony, shadeInput + shadeShift);
    }

    if (MToon_IsForwardBasePass())
    {
        const half shadeInput = lerp(-1, 1, mtoon_linearstep(-1, 1, dotNL));
        const half softness = lerp(1.0 - shadeToony, 0.7h * fwidth(shadeInput), _CelCloth);

        const half nlShade = _UseShadowRateToon > 0.5
            ? GetMToonLighting_ShadowRate(dotNL)
            : mtoon_linearstep(-softness, softness, shadeInput + shadeShift);
        const half toonShade = lerp(nlShade, 1, faceFrontWeight);
        return toonShade * lighting.directLightAttenuation.x;
    }
    else
    {
        const half shadeInput = dotNL;
        return mtoon_linearstep(-1.0 + shadeToony, +1.0 - shadeToony, shadeInput + shadeShift);
    }
}



inline half GetMToonLighting_Shadow(const UnityLighting lighting, const half dotNL, const half shade)
{
    if (MToon_IsPbrCorrectOn())
    {
        return lighting.directLightAttenuation.x * step(0, dotNL);
    }

    if (MToon_IsForwardBasePass())
    {
        return 1;
    }
    else
    {
        return lighting.directLightAttenuation.x * lerp(_AdditionalLightShade, 1, shade);
    }
}





inline half3 GetMToonLighting_Highlight(const UnityLighting unityLight, const MToonInput input)
{
    if (MToon_IsOutlinePass())
    {
        return 0;
    }
    // rate が 0 以下で早く返す分岐は採らない。追加ライトのループの中で分岐つきの return になり、d3d11 がループを展開しようとして失敗する
    const half rate = max(_HiRate * _HiRateScale, 0);

    const float3 halfSum = (float3)unityLight.directLightDirection + (float3)input.viewDirWS;
    // halfSum をそのまま normalize する案は採らない。逆光で和がほぼ 0 になると NaN が生じる
    const float3 halfDir = halfSum * rsqrt(max(dot(halfSum, halfSum), 1e-4));
    const half dotNH = saturate(dot(input.normalWS, halfDir));
    half4 hiTex = input.hiTexColor;
    hiTex.a *= 1 - smoothstep(0, 0.7h, _CelTone * _HairFlatness);
    // 移植元どおり _HiPow を指数にそのまま使う案は採らない。ゲームのマテリアルは _HiPow=0 で、指数 0 だとハイライトが髪全体に一様に乗る
    return hiTex.rgb * hiTex.a * rate * pow(dotNH, exp2(_HiPow * 10 + 1));
}



inline half3 GetMToonLighting_DirectLighting(const UnityLighting unityLight, const MToonInput input, const half shade, const half shadow, const half3 rampColor, const half shadeDepth)
{
    const half3 highlight = GetMToonLighting_Highlight(unityLight, input);
    const half3 litColor = input.litColor + highlight * _ToonRampLitColor.rgb;
    const half3 shadowTex = input.shadowTexColor;
    const half3 shadeBase = max(0, lerp(input.litColor, shadowTex * _ShadeColor.rgb, shadeDepth));
    // ハイライトまで外挿する案は採らない。暗い影色では影の中の天使の輪が暗い帯に反転する
    const half3 shadeColor = shadeBase + highlight * _ShadeColor.rgb;
    const half3 albedo = lerp(shadeColor, litColor, shade);

    return albedo * rampColor * unityLight.directLightColor * shadow;
}

inline half3 GetMToonLighting_GlobalIllumination(const UnityLighting unityLight, const MToonInput input)
{
    if (MToon_IsForwardBasePass())
    {
        return input.baseColor * lerp(unityLight.indirectLight, unityLight.indirectLightEqualized, _GiEqualization);
    }
    else
    {
        return 0;
    }
}

inline half3 GetMToonLighting_Emissive(const MToonInput input)
{
    if (MToon_IsForwardBasePass())
    {
        if (MToon_IsEmissiveMapOn())
        {
            return MTOON_SAMPLE_TEXTURE2D(_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
        }
        return _EmissionColor.rgb;
    }
    return 0;
}

inline half3 GetMToonLighting_Rim_Matcap(const MToonInput input)
{
    if (MToon_IsRimMapOn())
    {
        const half3 worldUpWS = half3(0, 1, 0);
        
        const half3 matcapRightAxisWS = normalize(cross(input.viewDirWS, worldUpWS));
        const half3 matcapUpAxisWS = normalize(cross(matcapRightAxisWS, input.viewDirWS));
        const half2 matcapUv = float2(dot(matcapRightAxisWS, input.normalWS), dot(matcapUpAxisWS, input.normalWS)) * 0.5 + 0.5;
        
        return _MatcapColor.rgb * MTOON_SAMPLE_TEXTURE2D(_MatcapTex, matcapUv).rgb;
    }
    return 0;
}



TEXTURE2D(_CrcHairSilhouette);
TEXTURE2D_FLOAT(_CrcHairDepth);

inline float2 CrcCel_PartAt(float2 pixel, float2 size)
{
    const int2 coord = (int2)clamp(pixel, 0, size - 1);
    const float part = round(LOAD_TEXTURE2D(_CrcHairSilhouette, coord).r * 255.0);
    float depth = LOAD_TEXTURE2D(_CrcHairDepth, coord).r;
    #if UNITY_REVERSED_Z
        depth = -depth;
    #endif
    return float2(part, depth);
}

inline half CrcCel_InFrontOfPart(float2 here, float2 other, half earWeight)
{
    if (other.x == 0 || other.x == CrcCel_ClothId || here.x == other.x || here.y >= other.y)
        return 0;
    return other.x == 1 ? earWeight : 1.0h;
}

inline half CrcCel_HairCoverage(float2 at, float2 along, float2 size, float2 part, half earWeight, bool outer, half clothWeight)
{
    half coverage = 0;
    [unroll]
    for (int i = -2; i <= 2; ++i)
    {
        const float2 center = at + 2 * i * along - 0.5;
        const float2 corner = floor(center);
        const float2 f = center - corner;
        [unroll]
        for (int j = 0; j < 4; ++j)
        {
            const float2 tap = float2(j & 1, j >> 1);
            const float2 other = CrcCel_PartAt(corner + tap, size);
            const half outside = other.x == CrcCel_ClothId && part.y < other.y ? clothWeight : (other.x == 0);
            const half hit = outer ? outside : CrcCel_InFrontOfPart(part, other, earWeight);
            const float2 weight = lerp(1 - f, f, tap);
            coverage += hit * weight.x * weight.y * (3 - abs(i)) / 9.0;
        }
    }
    return coverage;
}

inline half CrcCel_ClearanceToHair(float2 at, float2 along, float2 beyond, float2 size, float tail)
{
    if (tail > 0 && CrcCel_PartAt(at, size).x == CrcCel_ClothId)
    {
        half clear = 0;
        [unroll]
        for (int i = 1; i <= 4; ++i)
        {
            const float next = CrcCel_PartAt(at + beyond * (0.25 * i), size).x;
            clear += 0.25h * (next == 0 || next == CrcCel_ClothId);
        }
        return clear;
    }
    half open = 0;
    [unroll]
    for (int j = -2; j <= 2; ++j)
    {
        const float farPart = CrcCel_PartAt(at + beyond + 2 * j * along, size).x;
        open += (farPart == 0 || (tail > 0 && farPart == CrcCel_ClothId)) * (3 - abs(j)) / 9.0;
    }
    return open;
}

inline half CrcCel_HairBehindHead(const MToonInput input)
{
    if (_FaceHalfCenter.w <= 0)
        return 0;
    const float3 up = _FaceHalfUp.xyz;
    const float3 p = (input.positionWS - _FaceHalfCenter.xyz) / _FaceHalfCenter.w;
    const float3 toEye = input.viewDirWS - up * dot(input.viewDirWS, up);
    const float height = dot(p, up);
    const float behind = -dot(p, toEye);
    const float lateral = length(p - up * height + toEye * behind);
    return smoothstep(0.36, 0.44, behind) * (1 - smoothstep(1.32, 1.48, lateral)) * (1 - smoothstep(-0.3, 0.3, height));
}

inline half CrcCel_HairInFront(const MToonInput input, float2 toward, float maxReach, float surfaceSlope, float taper)
{
    const float radius = _FaceHalfCenter.w;
    uint w, h;
    _CrcHairSilhouette.GetDimensions(w, h);
    if (w < 2 || h < 2)
        return 0;
    const float2 size = float2(w, h);
    const float depth = -TransformWorldToView(input.positionWS).z;
    const float px = radius * abs(UNITY_MATRIX_P._m11) * size.y * 0.5 / max(depth, 0.01);
    const float2 dir = toward * float2(1, -_ProjectionParams.x);
    const float2 pixel = input.pixel * (size / _ScaledScreenParams.xy) - 0.5;
    // 歩幅を歩数に合わせて伸び縮みさせると、maxReach が場所で変わる影のふちがギザギザになる。
    const float longest = min(maxReach * px / 1.5, 48 / (1 + 1 / taper));
    const int steps = ceil(longest * (1 + 1 / taper));
    const float softness = 2.5;
    half found = 0;
    float before = 0;
    float covered = 0;
    int stride = steps > 24 ? 2 : 1;
    int i = 1;
    [loop]
    while (i <= steps && before < longest + stride - 1 && (found < 1 || taper * covered < before + softness))
    {
        const float reach = maxReach * i / longest;
        const float2 at = pixel + dir * reach * px;
        const float2 corner = floor(at);
        const float2 f = at - corner;
        const float2 uv = (corner + 1) / size;
        const float4 eyeDepth = 1 / (_ZBufferParams.z * _CrcHairDepth.GatherRed(sampler_PointClamp, uv) + _ZBufferParams.w);
        const float4 gap = (depth - eyeDepth) / radius;
        const float4 nearer = saturate((gap - surfaceSlope * reach - 0.008) * 400) * (gap < 3);
        half hit = 0;
        UNITY_BRANCH
        if (any(nearer))
        {
            const float4 part = _CrcHairSilhouette.GatherRed(sampler_PointClamp, uv) * 255;
            const float4 hair = (part > 2.5) * (part < CrcCel_ClothId - 0.5);
            const float4 weight = float4(1 - f.x, f.x, f.x, 1 - f.x) * float4(f.y, f.y, 1 - f.y, 1 - f.y);
            hit = dot(hair * nearer, weight);
        }
        if (hit > 0 && stride > 1)
        {
            const int skipped = min(stride, i) - 1;
            i -= skipped;
            before -= skipped;
            stride = 1;
            continue;
        }
        found = max(found, hit);
        before += (1 - found) * stride;
        covered += hit;
        i += stride;
    }
    return saturate((min(taper * covered, longest) - before) / softness);
}

inline float2 CrcCel_ScreenDirection(float3 directionWS, float2 tilt)
{
    const float3 direction = mul((float3x3)GetWorldToViewMatrix(), directionWS);
    return direction.xy - tilt * direction.z;
}

inline half CrcCel_HairOverlap(const MToonInput input, float3 lightWS)
{
    if (_FaceHalfCenter.w <= 0)
        return 0;
    const float3 normal = mul((float3x3)GetWorldToViewMatrix(), input.normalWS);
    const float3 position = TransformWorldToView(input.positionWS);
    const float2 tilt = position.xy / position.z;
    const float2 surfaceRise = -normal.xy / max(normal.z + dot(normal.xy, tilt), 0.2);
    float2 light = CrcCel_ScreenDirection(lightWS + 0.35 * _FaceHalfUp.xyz, tilt);
    light *= rsqrt(max(dot(light, light), 0.01));
    const float3 offset = (input.positionWS - _FaceHalfCenter.xyz) / _FaceHalfCenter.w;
    const float3 right = cross(_FaceHalfUp.xyz, _FaceHalfForward.xyz);
    const float lateral = dot(offset, right);
    const float height = dot(offset, _FaceHalfUp.xyz);
    const float2 outward = sign(lateral) * CrcCel_ScreenDirection(right, tilt);
    const float sideOverBangs = smoothstep(0.1, 0.5, dot(offset, _FaceHalfForward.xyz)) * saturate(-4 * dot(outward, light))
        * smoothstep(0.45, 0.6, abs(lateral)) * (1 - smoothstep(0.8, 0.95, abs(lateral)));
    // 横髪の下にある前髪も、頭の丸みで光の側へ離れるほど手前に出る。なだらかにせり上がるだけなら、影を落とす髪とみなさない。
    // 毛束のふちの段差で見分ける案は、段差が小さい所で影がちらつくので採らない。
    const float bulge = 0.8 * sideOverBangs * smoothstep(-0.3, -0.1, height);
    half shade = CrcCel_HairInFront(input, light, 0.12, max(0, dot(surfaceRise, light)) + 0.1 + bulge, 4);
    // 影は、光の向きと逆でも、上の横髪から下の前髪へ落とす。
    const float width = 0.08 * sideOverBangs * (1 - smoothstep(0.35, 1.05, height)) * smoothstep(-0.2, 0.35, height);
    UNITY_BRANCH
    if (width > 0)
        shade = max(shade, CrcCel_HairInFront(input, outward, width, dot(surfaceRise, outward) + 0.05, 8));
    return 0.7h * shade;
}

inline half3 CrcCel_HairEdge(const MToonInput input, float3 lightWS)
{
    const float radius = _FaceHalfCenter.w;
    uint w, h;
    _CrcHairSilhouette.GetDimensions(w, h);
    if (radius <= 0 || w < 2 || h < 2)
        return 0;
    const float2 size = float2(w, h);
    const float3 offset = (input.positionWS - _FaceHalfCenter.xyz) / radius;
    const float2 radial = mul((float3x3)GetWorldToViewMatrix(), offset).xy;
    const float2 outward = radial * rsqrt(max(dot(radial, radial), 0.01));
    const float2 light = mul((float3x3)GetWorldToViewMatrix(), lightWS).xy;
    const float key = smoothstep(-0.45, 0.55, dot(outward, light));
    const float height = dot(offset, _FaceHalfUp.xyz);
    const float y = (height - 0.41) / 0.78;
    const float taper = saturate(1.0 - y * y);
    const float depth = -TransformWorldToView(input.positionWS).z;
    const float px = radius * abs(UNITY_MATRIX_P._m11) * size.y * 0.5 / max(depth, 0.01);
    // 下側は左右の外周に沿わせ、毛先へ向けて細くする。
    const float lower = smoothstep(-1.58, -0.44, height) * smoothstep(0.17, 0.68, abs(outward.x));
    const float reach = max(taper, 0.82 * lower * saturate(1 - height));
    const float lateral = dot(offset, cross(_FaceHalfUp.xyz, _FaceHalfForward.xyz));
    const float swell = 1 + 0.35 * sin(3.7 * height + 1.7 * lateral);
    const float baseWidth = px * 0.040 * lerp(0.70, 1.0, key) * swell;
    const float width = min(24.0, baseWidth * reach);
    // 長い髪は頭からの放射方向が下を向くため、毛先では左右に外周を探す。
    const float tail = 1 - smoothstep(-1.45, -0.55, height);
    const float sideReach = smoothstep(0.14, 0.83, abs(radial.x));
    const float outerWidth = max(width, min(16.0, baseWidth * 0.78 * tail * sideReach));
    const float2 pixel = input.pixel * (size / _ScaledScreenParams.xy);
    const float2 part = CrcCel_PartAt(pixel, size);
    if (outerWidth < 0.25 || part.x < 3)
        return 0;

    const float2 toPixel = float2(1, -_ProjectionParams.x);
    const float2 dir = lerp(outward * float2(1, smoothstep(-1.2, 0.0, height)),
                            float2(sign(radial.x), -0.22), tail) * toPixel;
    const float2 along = float2(-dir.y, dir.x);
    const float2 sampleAt = pixel + dir * outerWidth;
    const float2 beyond = dir * min(px * 0.06, 36.0);
    const half edge = CrcCel_HairCoverage(sampleAt, along, size, part, 0, true, tail) * CrcCel_ClearanceToHair(sampleAt, along, beyond, size, tail);

    // パーツの内側では縦に流れる境界を選び、毛先へ向けて細くする。
    const float t = (height - 0.33) / 0.61;
    const float upperWidth = min(24.0, baseWidth * taper) * 0.75 * saturate(1.0 - t * t) * smoothstep(0.15, 0.65, abs(outward.x));
    const float sideLock = _CelSideHair * smoothstep(0.42, 0.78, abs(lateral));
    const float lowerWidth = width * 0.78 * sideLock * smoothstep(0.18, 0.55, abs(radial.x)) * (1 - smoothstep(-0.24, 0.20, height));
    const float innerWidth = max(upperWidth, lowerWidth);
    const float2 side = float2(sign(outward.x), 0.18) * toPixel;
    const float2 innerAt = pixel + side * innerWidth;
    const float across = CrcCel_PartAt(innerAt + side * min(px * 0.035, 21.0), size).x;
    // 耳がのぞく区間でも横髪の外縁の光をつなぐ。
    const float2 earOffset = float2(dot(offset, _FaceHalfForward.xyz), height + 0.30);
    const half earWeight = sideLock * (1 - smoothstep(0.32, 0.48, length(earOffset)));
    const half inner = 0.78h * CrcCel_HairCoverage(innerAt, float2(-side.y, side.x), size, part, earWeight, false, 0)
                     * (across != part.x) * saturate(innerWidth);
    const half3 color = lerp(half3(0.75h, 0.96h, 1.15h), 1.0h, key);
    return max(edge * saturate(outerWidth), inner) * color * saturate(_HiRate * _HiRateScale * lerp(1.95, 2.9, key));
}

inline half3 GetMToonLighting_Rim(const UnityLighting unityLight, const MToonInput input, const half shade, const half shadow, const half3 rampColor)
{
    const half rim = pow(saturate(1.0 - dot(input.normalWS, input.viewDirWS) + _RimLift), max(_RimFresnelPower, EPSILON_FP16));
    half3 intensity = rim;
    UNITY_BRANCH
    if (_CelTone * _HairFlatness > 0)
    {
        const half light = dot(input.normalWS, unityLight.directLightDirection);
        const half3 glint = input.hiTexColor.rgb * input.hiTexColor.a * saturate(2.85h * _HiRate * _HiRateScale);
        const half3 key = glint * lerp(0.35h, 1.0h, smoothstep(0.24h, 0.60h, light));
        const half facing = smoothstep(0.22h, 0.64h, -light);
        const half3 bounce = facing * half3(0.75h, 0.96h, 1.15h) * 0.55h * glint;
        const half3 edge = CrcCel_HairEdge(input, unityLight.directLightDirection);
        // 影側の 0～1 は光沢のマスクに適用済み。1 を超えた分だけ反射光を強める。
        intensity = lerp(rim, max(key * _CelHairKey + bounce * max(1, _CelHairBounce), edge * _CelHairEdge), smoothstep(0, 0.74h, _CelTone * _HairFlatness));
    }
    const half3 parametricRimFactor = intensity * _RimColor.rgb;
    const half3 matcapFactor = GetMToonLighting_Rim_Matcap(input);
    const half3 directLightingFactor = unityLight.directLightColor * shadow;

    half3 rimLightingFactor;
    if (MToon_IsForwardBasePass())
    {
        const half3 indirectLightingFactor = unityLight.indirectLight;
        const half3 toonyDirect = directLightingFactor * shade * _ToonRampLitColor.rgb * rampColor;

        rimLightingFactor = lerp(half3(1, 1, 1), toonyDirect + indirectLightingFactor, _RimLightingMix);
    }
    else
    {
        rimLightingFactor = lerp(half3(0, 0, 0), directLightingFactor, _RimLightingMix);
    }

    const half gameRimMask = CrcGame_RimMask(input.uv);
    if (MToon_IsRimMapOn())
    {
        return (matcapFactor + parametricRimFactor) * rimLightingFactor * MTOON_SAMPLE_TEXTURE2D(_RimTex, input.uv).rgb * gameRimMask;
    }
    return (matcapFactor + parametricRimFactor) * rimLightingFactor * gameRimMask;
}

half4 GetMToonLighting(const UnityLighting unityLight, const MToonInput input)
{
    const half dotNL = GetMToonLighting_DotNL(unityLight, input);
    // 前髪の影・半面の影をここで陰影の割合に入れる案は採らない。顔の _ShadeColor が白なので影に入っても色が変わらない
    const half faceFrontWeight = MToon_IsForwardBasePass() && MToon_IsFaceHalfShadowOn() ? GetMToonLighting_FaceFrontWeight(input) : 0;
    const half litShade = GetMToonLighting_Shade(unityLight, input, dotNL, faceFrontWeight);
    const half shadeStrength = MToon_IsForwardBasePass() ? _ShadeStrength : 1;

    // 1 を超える濃さを陰影の割合に直接掛ける案は採らない。影色が濃くならず境界が光側へ広がる
    const half shade = lerp(1, min(litShade, 1 - input.clothFoldShadow), min(shadeStrength, 1));
    const half shadeDepth = max(shadeStrength, 1);
    const half shadow = GetMToonLighting_Shadow(unityLight, dotNL, shade);

    const half3 rampColor = MToon_IsForwardBasePass() && _UseToonRamp > 0.5 ? GetMToonLighting_ToonRamp(unityLight, input, dotNL, shadeStrength, faceFrontWeight) : half3(1, 1, 1);

    const half3 direct = GetMToonLighting_DirectLighting(unityLight, input, shade, shadow, rampColor, shadeDepth);
    const half3 indirect = GetMToonLighting_GlobalIllumination(unityLight, input);
    const half3 lighting = direct + indirect;
    const half3 emissive = GetMToonLighting_Emissive(input);
    const half3 rim = GetMToonLighting_Rim(unityLight, input, shade, shadow, rampColor);

    const half3 baseCol = lighting + emissive + rim;

    if (MToon_IsOutlinePass())
    {
        
        
        const half3 lineCol = lerp(_OutlineColor.rgb, MTOON_SAMPLE_TEXTURE2D(_OutlineTex, input.uv).rgb, _UseOutlineTex);
        const half3 outlineCol = lineCol * lerp(half3(1, 1, 1), baseCol, _OutlineLightingMix);
        return half4(outlineCol, input.alpha);
    }
    return half4(baseCol, input.alpha);
}

#ifdef MTOON_URP

inline half GetMToonURPAdditionalLighting_Shadow(const UnityLighting lighting, const half dotNL, const half shade)
{
    if (MToon_IsPbrCorrectOn())
    {
        return lighting.directLightAttenuation.x * step(0, dotNL);
    }

    return lighting.directLightAttenuation.x * lerp(_AdditionalLightShade, 1, shade);
}

inline half GetMToonURPAdditionalLighting_Shade(const UnityLighting lighting, const MToonInput input, const half dotNL)
{
    const half shadeShift = GetMToonLighting_Reflectance_ShadingShift(input);
    const half shadeToony = _ShadingToonyFactor;

    if (MToon_IsPbrCorrectOn())
    {
        const half shadeInput = dotNL;
        return mtoon_linearstep(-1.0 + shadeToony, +1.0 - shadeToony, shadeInput + shadeShift);
    }

    const half shadeInput = dotNL;
    return mtoon_linearstep(-1.0 + shadeToony, +1.0 - shadeToony, shadeInput + shadeShift);
}

half4 GetMToonURPAdditionalLighting(const UnityLighting unityLight, const MToonInput input)
{
    const half dotNL = GetMToonLighting_DotNL(unityLight, input);
    const half shade = GetMToonURPAdditionalLighting_Shade(unityLight, input, dotNL);
    const half shadow = GetMToonURPAdditionalLighting_Shadow(unityLight, dotNL, shade);

    // GetMToonLighting_DirectLighting を呼ぶのは採らない。追加ライトのループの中で呼ぶと d3d11 がループを展開しようとして失敗する（ランプ 1・濃さ 1 のときと同じ式を書き下す）
    const half3 highlight = GetMToonLighting_Highlight(unityLight, input);
    const half3 litColor = input.litColor + highlight * _ToonRampLitColor.rgb;
    const half3 shadeColor = max(0, input.shadowTexColor * _ShadeColor.rgb) + highlight * _ShadeColor.rgb;
    const half3 direct = lerp(shadeColor, litColor, shade) * unityLight.directLightColor * shadow;

    return half4(direct, input.alpha);
}

#endif


#endif

