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
    half3 shadowTexColor;
    half4 hiTexColor;
};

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
    input.hiTexColor = MTOON_SAMPLE_TEXTURE2D_GRAD(_HiTex, input.uv, uvDx, uvDy);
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
    const float4 positionWS = float4(input.positionWS, 1);
    const float3 p = float3(dot(_HairShadowMatrixRow0, positionWS), dot(_HairShadowMatrixRow1, positionWS), dot(_HairShadowMatrixRow2, positionWS));
    
    if (any(p.xy < 0) || any(p.xy > 1) || p.z > 1)
    {
        return 0;
    }
    const float2 texel = _HairShadowTex_TexelSize.xy;
    
    
    const float d = p.z - (MTOON_HAIR_SHADOW_BIAS + _HairShadowSoftness * texel.x);
    if (_HairShadowSoftness <= 0)
    {
        return SampleHairShadowPcf(p.xy, d);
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
    return s / (n * n);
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
        
        const half nlShade = _UseShadowRateToon > 0.5
            ? GetMToonLighting_ShadowRate(dotNL)
            : mtoon_linearstep(-1.0 + shadeToony, +1.0 - shadeToony, shadeInput + shadeShift);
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
    const half4 hiTex = input.hiTexColor;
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



inline half3 GetMToonLighting_Rim(const UnityLighting unityLight, const MToonInput input, const half shade, const half shadow, const half3 rampColor)
{
    const half3 parametricRimFactor = pow(saturate(1.0 - dot(input.normalWS, input.viewDirWS) + _RimLift), max(_RimFresnelPower, EPSILON_FP16)) * _RimColor.rgb;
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
    const half shade = lerp(1, litShade, min(shadeStrength, 1));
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

