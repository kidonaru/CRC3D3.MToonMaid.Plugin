#ifndef VRMC_MATERIALS_MTOON_FORWARD_FRAGMENT_INCLUDED
#define VRMC_MATERIALS_MTOON_FORWARD_FRAGMENT_INCLUDED

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "./vrmc_materials_mtoon_define.hlsl"
#include "./vrmc_materials_mtoon_utility.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./vrmc_materials_mtoon_attribute.hlsl"
#include "./vrmc_materials_mtoon_geometry_uv.hlsl"
#include "./vrmc_materials_mtoon_geometry_alpha.hlsl"
#include "./vrmc_materials_mtoon_geometry_normal.hlsl"
#include "./vrmc_materials_mtoon_lighting_unity.hlsl"
#include "./vrmc_materials_mtoon_lighting_mtoon.hlsl"
#include "./crc_face_overdraw.hlsl"
#include "./crc_game_fade.hlsl"
#include "./crc_game_shadow.hlsl"
#include "./crc_game_shading.hlsl"

#if defined(MTOON_URP) && defined(_ADDITIONAL_LIGHTS)
/// 追加ライト 1 つが足す色。輪郭線のパスではゲームの輪郭線の式、そうでなければ「ゲームの陰影」で式を選ぶ
half3 MToonFragment_AdditionalLight(const Varyings input, const float3 normalWS, const MToonInput mtoonInput,
    const bool gameShading, const half3 gameAlbedo, const half3 outlineLineColor, const uint lightIndex)
{
    #if defined(MTOON_PASS_OUTLINE)
    return GetCrcOutlineAdditionalLighting(input, outlineLineColor, lightIndex);
    #else
    const UnityLighting additionalUnityLighting = GetAdditionalUnityLighting(input, normalWS, lightIndex);
    return gameShading
        ? gameAlbedo * additionalUnityLighting.directLightColor * additionalUnityLighting.directLightAttenuation
        : GetMToonURPAdditionalLighting(additionalUnityLighting, mtoonInput).rgb;
    #endif
}
#endif

half3 CrcCel_Hair(half3 flat, half3 source, float2 uv)
{
    // 毛束は U 方向に並ぶ。片側だけ明るい境界でも暗い側に線を残す。
    const float pixelWidth = length(float2(ddx(uv.x), ddy(uv.x)));
    const float2 offset = float2(min(1.65 * pixelWidth, 0.005), 0);
    const half3 left = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv - offset).rgb;
    const half3 right = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv + offset).rgb;
    const half3 luma = half3(0.299h, 0.587h, 0.114h);
    const half value = dot(source, luma);
    const half contrast = dot((left + right) * (0.5h * _Color.rgb) - source, luma);
    const half aa = max(lerp(0.018h, 0.034h, _OutlineAccent), 0.65h * fwidth(contrast));
    const half threshold = lerp(0.049h, 0.071h, _OutlineAccent);
    const half strandMask = smoothstep(threshold - aa, threshold + aa, contrast) * (1 - smoothstep(0.0016, 0.005, pixelWidth));
    const half shine = smoothstep(0.205h, 0.235h, value - dot(flat, luma));
    const half3 hair = lerp(flat, half3(1, 0.91h, 0.88h), 0.38h * shine);
    return lerp(hair, _OutlineColor.rgb, lerp(0.88h, 1.0h, _OutlineAccent) * strandMask);
}

half4 MToonFragment(const FragmentInput fragmentInput) : SV_Target
{
    if (MToon_IsOutlinePass() && MToon_IsOutlineModeDisabled())
    {
        clip(-1);
    }

    const Varyings input = fragmentInput.varyings;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    CrcFace_ClipEyeOccludedByOther(input.positionWS, input.pos);


    const float2 uv = GetMToonGeometry_Uv(input.uv);

    
    half4 litColor = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv) * _Color;
    half3 scleraColor = 0;
    bool isSclera = false;
    
    #if !defined(MTOON_PASS_OUTLINE)
    isSclera = MToon_GetScleraColor(uv, scleraColor);
    if (isSclera)
    {
        litColor.rgb = scleraColor * _Color.rgb;
    }
    #endif
    litColor.rgb = CrcGame_ApplyNyurin(litColor.rgb, input.nyurinUv);

    
    const half alpha = GetMToonGeometry_Alpha(litColor);
    CrcGame_ClipOcclusionCut(input.positionWS, input.normalWS, input.pos.xy);

    
    const float3 normalWS = GetMToonGeometry_Normal(input, fragmentInput.facing, uv);

    
    const UnityLighting unityLighting = GetUnityLighting(input, normalWS);

    
    MToonInput mtoonInput;
    mtoonInput.uv = uv;
    mtoonInput.positionWS = input.positionWS;
    mtoonInput.normalWS = normalWS;
    mtoonInput.viewDirWS = normalize(input.viewDirWS);
    
    mtoonInput.litColor = litColor.rgb * _ToonRampLitColor.rgb;
    mtoonInput.baseColor = litColor.rgb;
    mtoonInput.alpha = alpha;
    mtoonInput.isSclera = isSclera;
    mtoonInput.scleraColor = scleraColor;
    MToon_PrefetchTextures(mtoonInput);
    // 明るい側の色にだけ重ねるのは採らない。陰の側は _ShadowTex を読み直すので、陰に入るほど乳輪・乳首が消える
    mtoonInput.shadowTexColor.rgb = CrcGame_ApplyNyurin(mtoonInput.shadowTexColor.rgb, input.nyurinUv);
    #if !defined(MTOON_PASS_OUTLINE)
    UNITY_BRANCH
    if (_HairFlatness > 0)
    {
        // 髪の輪郭テクスチャには毛束の陰影が入っていない。透過は元の髪から取る。
        const half3 ink = MTOON_SAMPLE_TEXTURE2D(_OutlineTex, uv).rgb;
        half3 flat = lerp(ink, 1, 0.15h) * _Color.rgb;
        UNITY_BRANCH
        if (_CelTone > 0)
        {
            flat = lerp(flat, CrcCel_Hair(flat, litColor.rgb, uv), _CelTone);
        }
        mtoonInput.baseColor = lerp(litColor.rgb, flat, _HairFlatness);
        mtoonInput.litColor = mtoonInput.baseColor * _ToonRampLitColor.rgb;
        mtoonInput.shadowTexColor = lerp(mtoonInput.shadowTexColor, flat, _HairFlatness);
    }
    #endif
    const bool gameShading = CrcGame_UseGameShading();
    #if defined(MTOON_PASS_OUTLINE)
    const half3 gameRim = 0;
    const half3 gameAlbedo = 0;
    const half3 outlineLineColor = gameShading ? CrcGame_OutlineLineColor(uv) : half3(0, 0, 0);
    #else
    const half3 gameRim = gameShading ? CrcGame_RimColor(normalWS, mtoonInput.viewDirWS, uv) : half3(0, 0, 0);
    // リムを全部照明の前に足す案は採らない。設定の「ライト色の影響」が効かなくなる。既定の 1 ではゲームと同じく全部が照明の前に入る
    const half3 gameAlbedo = gameShading ? mtoonInput.baseColor + gameRim * _RimLightingMix : half3(0, 0, 0);
    const half3 outlineLineColor = 0;
    half faceFrontWeight = 0;
    half faceHalfLit = 1;
    UNITY_BRANCH
    if (MToon_IsForwardBasePass() && MToon_IsFaceHalfShadowOn())
    {
        faceFrontWeight = GetMToonLighting_FaceFrontWeight(mtoonInput);
        faceHalfLit = GetMToonLighting_FaceHalfLit(unityLighting, mtoonInput);
    }
    const half hairCoverage = MToon_IsForwardBasePass() ? GetMToonLighting_HairShadowCoverage(mtoonInput) : 0;
    #endif
    half4 col;
    UNITY_BRANCH
    if (gameShading)
    {
        #if defined(MTOON_PASS_OUTLINE)
        col = half4(CrcGame_OutlineColor(outlineLineColor, normalWS,
            unityLighting.directLightColor, unityLighting.directLightDirection, unityLighting.directLightAttenuation.x,
            unityLighting.indirectLight), alpha);
        #else
        col = half4(CrcGame_ShadedColor(gameAlbedo, GetMToonLighting_Highlight(unityLighting, mtoonInput), normalWS,
            unityLighting.directLightColor, unityLighting.directLightDirection, unityLighting.directLightAttenuation.x,
            unityLighting.indirectLight, faceFrontWeight, _ShadeStrength), alpha);
        #endif
    }
    else
    {
        col = GetMToonLighting(unityLighting, mtoonInput);
    }

    #if defined(MTOON_URP) && defined(_ADDITIONAL_LIGHTS)
    // MToon の輪郭線（ゲームの陰影 OFF）に追加ライトを足す案は採らない。移植元の MToon の輪郭線は追加ライトを受けない
    #if defined(MTOON_PASS_OUTLINE)
    UNITY_BRANCH
    if (gameShading)
    #endif
    {
        uint pixelLightCount = GetAdditionalLightsCount();

        // defined() で見るのは採らない。URP 14 は Forward+ でなくても USE_FORWARD_PLUS を 0 で定義するので、常にクラスタの分岐に入る
        #if USE_FORWARD_PLUS
        InputData inputData = (InputData)0;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.pos);
        inputData.positionWS = input.positionWS;
        LIGHT_LOOP_BEGIN(pixelLightCount)
            col.rgb += MToonFragment_AdditionalLight(input, normalWS, mtoonInput, gameShading, gameAlbedo, outlineLineColor, lightIndex);
        LIGHT_LOOP_END
        #else
        [loop] for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
        {
            col.rgb += MToonFragment_AdditionalLight(input, normalWS, mtoonInput, gameShading, gameAlbedo, outlineLineColor, lightIndex);
        }
        #endif
    }
    #endif

    #if !defined(MTOON_PASS_OUTLINE)
    col.rgb += gameRim * (1 - _RimLightingMix);
    col.rgb = CrcFace_Composite(col.rgb, litColor.a, input.positionWS, input.pos, input.viewDirWS);
    col.rgb = CrcGame_ApplyCustomShadow(col.rgb, input.positionWS, _ShadeStrength);
    col.rgb = CrcGame_ApplyHairFaceShadow(col.rgb, hairCoverage, faceFrontWeight, faceHalfLit);
    const half3 cel = saturate(col.rgb) * half3(0.84h, 0.81h, 0.80h) + half3(0.077h, 0.08h, 0.12h);
    col.rgb = lerp(col.rgb, cel, _CelTone);
    #else
    col.rgb = lerp(col.rgb, half3(0.28h, 0.30h, 0.34h), _OutlineAccent * input.outlineLight * input.outlineLight);
    #endif


    #ifdef MTOON_URP
    float fogCoord = input.fogFactorAndVertexLight.x;
    col.rgb = MixFog(col.rgb, fogCoord);
    #else
    UNITY_APPLY_FOG(fragmentInput.varyings.fogCoord, col);
    #endif

    return col;
}

#endif
