#ifndef CRC_EYE_FRAGMENT_INCLUDED
#define CRC_EYE_FRAGMENT_INCLUDED

// CRC_EYE_HI を定義すると、ゲームのハイライトの板（eye_hi）を残すシェーダーになる

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "./vrmc_materials_mtoon_define.hlsl"
#include "./vrmc_materials_mtoon_utility.hlsl"
#include "./vrmc_materials_mtoon_input.hlsl"
#include "./vrmc_materials_mtoon_attribute.hlsl"
#include "./vrmc_materials_mtoon_geometry_uv.hlsl"
#include "./vrmc_materials_mtoon_geometry_normal.hlsl"
#include "./vrmc_materials_mtoon_lighting_unity.hlsl"
#include "./crc_face_overdraw.hlsl"
#include "./crc_game_fade.hlsl"
#include "./crc_game_shadow.hlsl"
#include "./crc_game_shading.hlsl"

// UnityPerMaterial に入れる案は採らない。配列は Properties に書けず、MToon 本体の CBUFFER の並びも変わる。
// 長さはプラグインの EyeSettings.MaxHighlightCount と揃える
#define MAX_HIGHLIGHTS 8
float4 _IrisRect;
half _UpperShadow;
half4 _UpperShadowColor;
half _UpperShadowHeight;
half _UpperShadowSoftness;
half _LowerGlow;
half4 _LowerGlowColor;
half _LowerGlowHeight;
half _LowerGlowSoftness;
half _LidFollow;
half _LidCenter;
float _HighlightCount;
half _HighlightLightInfluence;
half _IrisLightInfluence;
half _IrisLuster;
half _UseIrisHsv;
half4 _IrisTint;
half4 _IrisShadowHsv;
half4 _IrisReflectionHsv;
half _LashInk;
/// Shape = (x, y, 幅, 高さ) / Params = (強さ, ロール [rad], にじみの幅, にじみの高さ) / Color = (芯の色 rgb, 角の強さ) / Glow = (にじみの色 rgb, 不透明度 × にじみの強さ)
float4 _HighlightShape[MAX_HIGHLIGHTS];
float4 _HighlightParams[MAX_HIGHLIGHTS];
float4 _HighlightColor[MAX_HIGHLIGHTS];
float4 _HighlightGlow[MAX_HIGHLIGHTS];
float4 _HighlightHsv[MAX_HIGHLIGHTS];
half _Parallax;
float4 _EyeGaze;
float4 _HeadRight;
float4 _HeadUp;
/// ゲームのリムの鋭さと持ち上げ（瞳はプラグインの設定を当てないので、ゲームの値をそのまま読む）
half _RimPower;
half _RimShift;

/// 瞳の座標 q を、顔の右・上を軸にした座標へ写す。headPos は顔の右・上へ射影したカメラからの位置
float2 CrcEye_ToHeadAligned(float2 q, float2 headPos)
{
    const float2 qx = ddx(q);
    const float2 qy = ddy(q);
    const float2 px = ddx(headPos);
    const float2 py = ddy(headPos);
    const float detP = px.x * py.y - py.x * px.y;
    if (abs(detP) < 1e-14)
    {
        return q;
    }
    const float2 right = (qx * py.y - qy * px.y) / detP;
    const float2 up = (qy * px.x - qx * py.x) / detP;
    const float handed = (right.x * up.y - right.y * up.x) < 0 ? -1 : 1;
    const float2 r = right * rsqrt(max(dot(right, right), 1e-12));
    const float2 u = float2(-r.y, r.x) * handed;
    return float2(dot(q, r), dot(q, u));
}

/// ハイライト 1 個の色。pixel は約 1 画素ぶんの瞳の座標で、芯の縁はその幅だけなめらかにする
half3 CrcEye_Highlight(float2 p, float4 shape, float4 params, half4 coreColor, half4 glowColor, float pixel)
{
    if (min(shape.z, shape.w) <= 0)
    {
        return 0;
    }
    const float2 radii = shape.zw * 0.5;
    float2 d = p - shape.xy;
    float s;
    float c;
    sincos(params.y, s, c);
    d = float2(c * d.x + s * d.y, -s * d.x + c * d.y);
    // 楕円の縁までの正確な距離を求める案は採らない。重い。
    const float2 e = d / radii;
    const float r = lerp(length(e), sqrt(length(e * e)), coreColor.w);
    const float dist = (r - 1) / max(length(e / radii) / max(r, 1e-5), 1e-5);
    const half core = saturate(0.5 - dist / pixel);
    // 幅・高さが両方 0 のときも芯の縁の内側を 1 にする案は採らない。にじみ無しの縁に色の輪が出る
    half glow = 0;
    if (max(params.z, params.w) > 0)
    {
        // 縁までの距離をにじみの幅で割る案は採らない。幅と高さが違うとき斜めの向きの幅が決まらない
        const float ro = length(d / (radii + max(params.zw, pixel)));
        const float t = (r - 1) * ro / max(r - ro, 1e-5);
        glow = r <= 1 ? 1 : pow(1 - saturate(t), 2);
    }
    return saturate(lerp(glowColor.rgb * (glowColor.a * glow), coreColor.rgb, core) * params.x);
}

half3 CrcEye_ShiftHsv(half3 hsv, half4 offset)
{
    // 無彩色に近い虹彩では、わずかな色差を彩度補正で強調しない。
    offset.y *= smoothstep(0, 0.1h, hsv.y);
    half2 sv = saturate(hsv.yz + offset.yz);
    sv.x *= offset.w;
    return HsvToRgb(half3(frac(hsv.x + offset.x), sv));
}

half3 CrcEye_Tint(half3 color, half3 hue, half3 shifted, half strength)
{
    const half low = min(color.r, min(color.g, color.b));
    const half high = max(color.r, max(color.g, color.b));
    return lerp(color, _UseIrisHsv > 0 ? shifted : low + (high - low) * hue, strength);
}

/// 上まぶたの影と下側の明るさを掛けた瞳の色を返し、ハイライトの色（スクリーン合成した 0〜1）を highlight に返す
half3 CrcEye_ApplyGloss(half3 albedo, float2 uv, float3 positionWS, out half3 highlight)
{
    const float2 n = (uv - _IrisRect.xy) / max(_IrisRect.zw, 1e-4);
    const float2 q = (n - 0.5) * float2(1, _IrisRect.w / max(_IrisRect.z, 1e-4));
    // ワールド座標のまま射影する案は採らない。原点から離れた所で ddx / ddy が float の刻みに埋もれ、ハイライトの向きがちらつく
    const float3 rel = positionWS - _WorldSpaceCameraPos;
    const float2 headPos = float2(dot(rel, _HeadRight.xyz), dot(rel, _HeadUp.xyz));
    const float2 s = CrcEye_ToHeadAligned(q, headPos);
    const float pixel = max(length(fwidth(q)), 1e-5);

    half3 base = 0;
    if (_IrisLuster > 0 || _IrisTint.x > 0 || _IrisTint.y > 0 || (_UseIrisHsv > 0 && _HighlightCount > 0))
    {
        // 瞳孔と縁を避け、左右の虹彩から地色を取る。
        const half3 left = MTOON_SAMPLE_TEXTURE2D(_MainTex, _IrisRect.xy + _IrisRect.zw * float2(0.24, 0.33)).rgb;
        const half3 right = MTOON_SAMPLE_TEXTURE2D(_MainTex, _IrisRect.xy + _IrisRect.zw * float2(0.76, 0.33)).rgb;
        base = (left + right) * 0.5h * _Color.rgb;
    }
    half3 hsv = 0, hue = 0, shadow = 0, reflection = 0;
    half shadowTint = _IrisTint.x;
    half reflectionTint = _IrisTint.y;
    if (_UseIrisHsv > 0)
    {
        hsv = RgbToHsv(saturate(base));
        shadow = CrcEye_ShiftHsv(hsv, _IrisShadowHsv);
        reflection = CrcEye_ShiftHsv(hsv, _IrisReflectionHsv);
    }
    else
    {
        const half low = min(base.r, min(base.g, base.b));
        const half chroma = max(base.r, max(base.g, base.b)) - low;
        hue = (base - low) / max(chroma, 0.001h);
        const half weight = smoothstep(0.02h, 0.12h, chroma);
        shadowTint *= weight;
        reflectionTint *= weight;
    }

    const half3 irisColor = albedo;
    const half upperEdge = 1 - _UpperShadowHeight;
    const half upperMask = smoothstep(upperEdge, upperEdge + max(_UpperShadowSoftness * _UpperShadowHeight, 1e-4), n.y) * _UpperShadow;
    albedo = lerp(albedo, albedo * CrcEye_Tint(_UpperShadowColor.rgb, hue, shadow, shadowTint), upperMask);

    const half lowerMask = 1 - smoothstep(_LowerGlowHeight - max(_LowerGlowSoftness * _LowerGlowHeight, 1e-4), _LowerGlowHeight, n.y);
    albedo = 1 - (1 - albedo) * (1 - CrcEye_Tint(_LowerGlowColor.rgb, hue, reflection, reflectionTint) * (lowerMask * _LowerGlow));

    if (_IrisLuster > 0)
    {
        const float2 iris = s * float2(1, _IrisRect.z / max(_IrisRect.w, 1e-4));
        const half radius = length(iris);
        const half inner = 1 - smoothstep(0.447h, 0.475h + pixel, radius);
        const half sky = smoothstep(-0.14h, 0.16h, iris.y - 0.20h * iris.x);
        const half3 depth = lerp(half3(0.13h, 0.21h, 0.32h), half3(0.30h, 0.45h, 0.61h), sky);
        const half lit = smoothstep(0.15h, 0.42h, max(albedo.r, max(albedo.g, albedo.b)));
        half3 glass = lerp(albedo, base, lit * (1 - sky));
        const half3 shade = CrcEye_Tint(depth, hue, shadow * lerp(0.5h, 1, sky), shadowTint);
        glass = lerp(glass, shade, 0.18h + 0.59h * sky);
        if (_UseIrisHsv > 0)
        {
            // 下側の地色を残し、テクスチャに描かれた白い反射や黒い瞳孔は強めない。
            half3 local = RgbToHsv(saturate(irisColor));
            const half chroma = local.y * local.z;
            local.y = max(local.y, hsv.y);
            glass = lerp(glass, HsvToRgb(local), chroma * (1 - sky));
        }
        const half glint = 1 - smoothstep(1 - pixel * 5, 1 + pixel * 5,
            abs(iris.x + 0.21h) * 6.0h + abs(iris.y + 0.23h - iris.x * 0.28h) * 10.0h);
        glass += (1 - glass) * CrcEye_Tint(half3(0.32h, 0.46h, 0.54h), hue, reflection * 0.54h, reflectionTint) * glint;
        glass = lerp(CrcEye_Tint(half3(0.055h, 0.079h, 0.13h), hue, shadow * 0.21h, shadowTint), glass, inner);
        albedo = lerp(albedo, glass, _IrisLuster);
    }

    const float2 gaze = float2(dot(_EyeGaze.xyz, _HeadRight.xyz), dot(_EyeGaze.xyz, _HeadUp.xyz));
    // 一律に下へずらす案は採らない。笑顔のように下から閉じる目では下のハイライトがまぶたに隠れる
    const float lidScale = 1 - _LidFollow * _LidClose;
    // 視差の Y を縮めない案は採らない。目を上下へ向けているときハイライトが寄せる先 (_LidCenter) からずれる
    const float2 p = s + gaze * _Parallax * float2(1, lidScale);

    // ハイライト同士を足し合わせる案は採らない。重なった所やにじみの色が白へ飽和する
    half3 remain = 1;
    [unroll]
    for (int i = 0; i < MAX_HIGHLIGHTS; i++)
    {
        if (i < _HighlightCount && _HighlightParams[i].x > 0)
        {
            float4 shape = _HighlightShape[i];
            shape.y = lerp(_LidCenter, shape.y, lidScale);
            half4 core = _HighlightColor[i];
            if (_UseIrisHsv > 0 && _HighlightHsv[i].w >= 0)
                core.rgb = CrcEye_ShiftHsv(hsv, _HighlightHsv[i]);
            remain *= 1 - CrcEye_Highlight(p, shape, _HighlightParams[i], core, _HighlightGlow[i], pixel);
        }
    }
    highlight = _UseIrisHsv > 0 ? 1 - remain : CrcEye_Tint(1 - remain, hue, 0, reflectionTint);
    return albedo;
}

/// ゲームの式で、白いアルベドが受ける明るさ（主光源・環境光・追加ライト・屋内の独自の影）
half3 CrcEye_GameLight(const Varyings input, float3 normalWS)
{
    const UnityLighting lighting = GetUnityLighting(input, normalWS);
    half3 light = CrcGame_ShadedColor(half3(1, 1, 1), half3(0, 0, 0), normalWS,
        lighting.directLightColor, lighting.directLightDirection, lighting.directLightAttenuation.x, lighting.indirectLight, 0, 1);
    #if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();
    #if USE_FORWARD_PLUS
    InputData inputData = (InputData)0;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.pos);
    inputData.positionWS = input.positionWS;
    LIGHT_LOOP_BEGIN(pixelLightCount)
        const UnityLighting additional = GetAdditionalUnityLighting(input, normalWS, lightIndex);
        light += additional.directLightColor * additional.directLightAttenuation;
    LIGHT_LOOP_END
    #else
    [loop] for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
    {
        const UnityLighting additional = GetAdditionalUnityLighting(input, normalWS, lightIndex);
        light += additional.directLightColor * additional.directLightAttenuation;
    }
    #endif
    #endif
    // 瞳にも設定の陰影の濃さを当てる案は採らない。移植元の瞳は陰影の濃さを受けず、瞳の明るさが顔の設定で変わってしまう
    return CrcGame_ApplyCustomShadow(light, input.positionWS, 1);
}

half4 MToonEyeFragment(const FragmentInput fragmentInput) : SV_Target
{
    const Varyings input = fragmentInput.varyings;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    CrcFace_ClipEyeOccludedByOther(input.positionWS, input.pos);

    const float2 uv = GetMToonGeometry_Uv(input.uv);
    const half4 tex = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv) * _Color;
    CrcGame_ClipOcclusionCut(input.positionWS, input.normalWS, input.pos.xy);
    const float3 normalWS = GetMToonGeometry_Normal(input, fragmentInput.facing, uv);
    const float3 viewDirWS = normalize(input.viewDirWS);
    // ゲームのリムを明るさに入れない案は採らない。ゲームの瞳はリムを足したアルベドで照らす
    const half rim = min(pow(abs(1 - saturate(dot(viewDirWS, normalWS)) + _RimShift), max(_RimPower, 1e-4)), 1);
    const half3 light = CrcEye_GameLight(input, normalWS);

    half4 col;
    #if defined(CRC_EYE_HI)
    const half3 hiAlbedo = tex.rgb + rim * _RimColor.rgb * CrcGame_RimMask(uv);
    col = half4(saturate(hiAlbedo * lerp(1, light, _HighlightLightInfluence)), tex.a);
    if (_LashInk > 0)
    {
        const half value = dot(tex.rgb, half3(0.299h, 0.587h, 0.114h));
        const half3 ink = half3(0.033h, 0.048h, 0.077h) + value * half3(0.34h, 0.42h, 0.53h);
        col.rgb = ink * lerp(1, light, 0.35h);
    }
    #else
    half3 highlight;
    const half3 albedo = CrcEye_ApplyGloss(tex.rgb, uv, input.positionWS, highlight) + rim * _RimColor.rgb * CrcGame_RimMask(uv);
    // ハイライトを瞳のアルファで切り抜く案は採らない。白目へはみ出せない。
    const half3 lit = saturate(highlight * lerp(1, light, _HighlightLightInfluence));
    const half coverage = max(lit.r, max(lit.g, lit.b));
    const half alpha = saturate(tex.a + coverage * (1 - tex.a));
    const half3 color = (albedo * lerp(1, light, _IrisLightInfluence) * tex.a * (1 - lit) + lit) / max(alpha, 1e-4);
    col = half4(color, alpha);
    #endif

    col.rgb = MixFog(col.rgb, input.fogFactorAndVertexLight.x);
    return col;
}

#endif
