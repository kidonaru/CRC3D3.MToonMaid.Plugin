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

half CrcCel_Blush(float2 offset, float2 radius)
{
    const float2 p = offset / radius;
    const half fade = saturate(1 - dot(p, p));
    return fade * fade;
}

half3 CrcCel_Highlight(half3 pigment)
{
    return 1 - 0.14h * (max(pigment.r, max(pigment.g, pigment.b)) - pigment);
}

half CrcCel_SkinEdge(const MToonInput input, half3 lightDir, float gap)
{
    const float2 normal = mul((float3x3)GetWorldToViewMatrix(), input.normalWS).xy;
    const float2 light = mul((float3x3)GetWorldToViewMatrix(), lightDir).xy;
    const bool face = _CelFaceDetails > 0;
    // あごの下まで光をつなぎ、反対の頬には細い反射光を残す。
    const half key = face
        ? lerp(0.44h, 1.0h, smoothstep(-0.35, 0.30, normal.x * light.x))
        : smoothstep(-0.22, 0.32, dot(normal, light));
    const half facing = abs(dot(input.normalWS, input.viewDirWS));
    uint w, h;
    _CrcHairSilhouette.GetDimensions(w, h);
    const float2 size = float2(w, h);
    const float2 pixel = input.pixel * (size / _ScaledScreenParams.xy);
    if (w < 2 || h < 2 || CrcCel_PartAt(pixel, size).x == 0)
        return face ? 0 : key * (1 - smoothstep(0.215h, 0.30h, facing));

    const float depth = -TransformWorldToView(input.positionWS).z;
    const float px = abs(UNITY_MATRIX_P._m11) * size.y * 0.5 / max(depth, 0.01);
    const float width = min(9.0, px * 0.0046) * lerp(0.38, 1.0, key) * (face ? 0.72 : 0.9);
    const float2 dir = normal * float2(1, -_ProjectionParams.x);
    const float2 at = pixel + dir * width;
    const float2 along = 2 * float2(-dir.y, dir.x);
    half edge = 0;
    [unroll]
    for (int i = -1; i <= 1; ++i)
    {
        const float2 nearPart = CrcCel_PartAt(at + i * along - dir * 0.45, size);
        const float2 farPart = CrcCel_PartAt(at + i * along + dir * 0.45, size);
        edge += (0.25h - 0.125h * abs(i)) * ((LinearEyeDepth(abs(nearPart.y), _ZBufferParams) > depth + gap)
                                           + (LinearEyeDepth(abs(farPart.y), _ZBufferParams) > depth + gap));
    }
    return edge * saturate(width) * lerp(0.16h, 1.0h, key) * (1 - smoothstep(0.37h, 0.7h, facing));
}

half3 CrcCel_Skin(half3 source, const MToonInput input, half3 lightDir)
{
    const float2 uv = input.uv;
    // crc_skin の明るい面を3か所読み、色むらの影響が小さい中央値を使う。
    const half3 a = MTOON_SAMPLE_TEXTURE2D_LOD(_MainTex, float2(0.91, 0.05), 0).rgb;
    const half3 b = MTOON_SAMPLE_TEXTURE2D_LOD(_MainTex, float2(0.30, 0.50), 0).rgb;
    const half3 c = MTOON_SAMPLE_TEXTURE2D_LOD(_MainTex, float2(0.69, 0.08), 0).rgb;
    const half3 pigment = max(min(a, b), min(max(a, b), c)) * _Color.rgb;
    const half3 diff = (pigment - source) / max(pigment, 0.20h);
    const half shade = dot(diff, half3(0.24h, 0.46h, 0.30h));
    const half border = max(0.022h, 0.55h * fwidth(shade));
    const half fold = smoothstep(0.066h - border, 0.066h + border, shade);
    const half3 delta = abs(diff);
    const half mask = 1 - smoothstep(0.16h, 0.32h, max(delta.r, max(delta.g, delta.b)));
    const half brightness = dot(pigment - source, half3(0.299h, 0.587h, 0.114h));
    const half weight = lerp(0.78h, 0.29h, fold * _CelSkinDetail) * (1 - 0.5h * _CelSkinDetail * smoothstep(0, 0.025h, -brightness));
    const half3 skin = source + lerp(brightness.xxx, pigment - source, 0.25h) * mask * weight * _CelSkinFlat;

    // crc_skin の描き込みに合わせ、肩の光は前面・背面・上腕のUVをまたいでつなぐ。
    const float2 p = float2(abs(uv.x - 0.5), uv.y);
    const half front = CrcCel_Blush(p - float2(0.090, 0.958), float2(0.030, 0.040));
    const half back = CrcCel_Blush(p - float2(0.101, 0.497), float2(0.031, 0.034));
    const half cap = CrcCel_Blush(p - float2(0.401, 0.824), float2(0.048, 0.044)) * step(p.y, 0.795);
    const half shoulder = max(max(front, back), cap);
    const half highlight = smoothstep(0.07h, 0.09h, -brightness);
    const half scapula = CrcCel_Blush(p - float2(0.063, 0.413), float2(0.029, 0.042)) * (1 - highlight);
    const half upperArm = CrcCel_Blush(p - float2(0.415, 0.732), float2(0.034, 0.067));
    const half elbow = CrcCel_Blush(p - float2(0.455, 0.647), float2(0.044, 0.045));
    const half forearm = CrcCel_Blush(p - float2(0.401, 0.551), float2(0.028, 0.049));
    const half thigh = CrcCel_Blush(p - float2(0.256, 0.408), float2(0.036, 0.054)) * (1 - highlight);
    const half knee = CrcCel_Blush(p - float2(0.251, 0.218), float2(0.039, 0.036));
    const half warmth = max(shoulder * _CelShoulderBlush, max(elbow * _CelElbowBlush, knee * _CelKneeBlush))
        + 0.82h * scapula * _CelScapulaBlush + 0.64h * thigh * _CelThighBlush
        + 0.84h * upperArm * _CelUpperArmBlush + 0.66h * forearm * _CelForearmBlush;
    const half3 tint = skin + mask * warmth * _CelBlush * half3(0.042h, -0.077h, -0.043h);

    const half hand = (p.x > 0.142 && p.y > 0.46 && p.y < 0.75)
        ? 1 - step(0.32, p.x) * smoothstep(0.463, 0.50, p.y) : 0;
    // 指同士の小さな奥行き差も輪郭として拾う。
    const half edge = CrcCel_SkinEdge(input, lightDir, lerp(0.04, 0.012, hand));

    // crc_skin の爪は小指から親指までほぼ等間隔に並ぶ。
    const float nail = clamp(round((p.x - 0.34) / 0.035), 0, 4);
    const float lengthUV = nail == 0 ? 0.005 : (nail == 2 || nail == 4 ? 0.008 : 0.0065);
    const float y = (p.y - 0.819) / lengthUV;
    const float x = (p.x - (0.344 + nail * 0.035) + 0.0015 * y + 0.0011 * y * y) / 0.003;
    const float stroke = length(float2(x, y));
    const float aa = clamp(0.5 * fwidth(stroke), 0.12, 1.0);
    const half glint = 1 - smoothstep(1 - aa, 1 + aa, stroke);
    return lerp(tint, CrcCel_Highlight(pigment), saturate(mask * max(edge * lerp(_CelSkinEdge, _CelHandEdge, hand), glint * _CelNail)));
}

half CrcCel_ClothEdge(const MToonInput input)
{
    uint w, h;
    _CrcHairSilhouette.GetDimensions(w, h);
    if (w < 2 || h < 2)
        return 0;

    const float2 size = float2(w, h);
    const float2 pixel = input.pixel * (size / _ScaledScreenParams.xy);
    const float depth = -TransformWorldToView(input.positionWS).z;
    const float width = _OutlineWidth * abs(UNITY_MATRIX_P._m11) * size.y * 0.5
                      * min(1.0, _OutlineNearDistance / max(depth, 0.01));
    // 肌に沿う裾は部位の違い、布同士の重なりは奥行きの差で拾う。
    const float gap = max(0.004, depth * depth * 0.001);
    const int2 offsets[8] = { int2(-1, -1), int2(0, -1), int2(1, -1), int2(-1, 0),
                              int2(1, 0), int2(-1, 1), int2(0, 1), int2(1, 1) };
    float2 edge = 0;
    half coverage = 0;
    [unroll]
    for (int i = 0; i < 8; ++i)
    {
        const float2 dir = offsets[i];
        const float2 part = CrcCel_PartAt(pixel + dir, size);
        const float delta = LinearEyeDepth(abs(part.y), _ZBufferParams) - depth;
        const half outside = part.x == CrcCel_ClothId ? smoothstep(gap, gap * 3.0, delta)
                                                      : smoothstep(-gap, 0.0, delta);
        edge += dir * outside;
        coverage += outside;
    }
    if (coverage == 0)
        return 0;

    // 線の内側に布が続かないレースや鎖は淡くする。
    const float2 inner = pixel - 1.3 * edge;
    const float2 side = float2(-edge.y, edge.x);
    const half support = (CrcCel_PartAt(inner, size).x == CrcCel_ClothId)
                       + (CrcCel_PartAt(inner - side, size).x == CrcCel_ClothId)
                       + (CrcCel_PartAt(inner + side, size).x == CrcCel_ClothId);
    const float pressure = dot(edge, float2(0.61, 0.79 * _ProjectionParams.x)) / 3.0;
    const half stroke = saturate(length(edge) / 3.0) * saturate(width * (0.94 + 0.36 * pressure));
    const half detail = (0.13h + 0.87h * smoothstep(0.5h, 3.0h, support)) * (1 - 0.72h * smoothstep(3.0h, 5.0h, coverage));
    return stroke * detail * saturate(1.85h * _CelCloth * _OutlineAccent) * (0.81h + 0.18h * pressure);
}

// 両側が同系色で明るいときだけ、間の暗い部分をしわとみなす。
half CrcCel_Valley(float2 uv, float2 offset, half3 center)
{
    const half4 a = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv - offset);
    const half4 b = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv + offset);
    const half3 luma = half3(0.299h, 0.587h, 0.114h);
    const half3 delta = a.rgb - b.rgb;
    const half3 tint = delta - dot(delta, luma);
    const half same = 1 - smoothstep(0.06h, 0.19h, length(tint));
    const half depth = min(dot(a.rgb - center, luma), dot(b.rgb - center, luma));
    return same * min(a.a, b.a) * smoothstep(0.014h, 0.078h, depth);
}

#if defined(_ALPHABLEND_ON)
// 膝から足首までの比率と、脚の長さで正規化した距離の二乗。
float2 CrcCel_Leg(float3 position, float3 knee, float3 foot)
{
    const float3 axis = foot - knee;
    const float lengthSq = dot(axis, axis);
    const float3 offset = position - knee;
    const float along = dot(offset, axis) / max(lengthSq, 1e-6);
    const float3 radial = offset - saturate(along) * axis;
    return float2(along, lengthSq > 1e-6 ? dot(radial, radial) / lengthSq : 1);
}
#endif

half CrcCel_PaleAt(float2 uv)
{
    const half4 sampleColor = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv);
    return min(sampleColor.r, min(sampleColor.g, sampleColor.b)) * sampleColor.a;
}

half3 CrcCel_Cloth(half3 source, float2 uv, out half foldShadow, inout half shadingShift)
{
    const half3 luma = half3(0.299h, 0.587h, 0.114h);
    // 縮小用のミップマップがない布でも、細い縞や縫い目を画素の周囲から拾う。
    const float2 dx = ddx(uv);
    const float2 dy = ddy(uv);
    const float2 a = 0.58 * dx + 0.18 * dy;
    const float2 b = 0.58 * dy - 0.18 * dx;
    const half4 s0 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv - a);
    const half4 s1 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv + a);
    const half4 s2 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv - b);
    const half4 s3 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv + b);
    const half4 samples = (s0 + s1 + s2 + s3) * 0.25h;
    const half3 filtered = lerp(source, samples.rgb, 0.56h * samples.a * _CelClothFilter);
    const half y = dot(filtered, luma);
    const half chroma = max(filtered.r, max(filtered.g, filtered.b)) - min(filtered.r, min(filtered.g, filtered.b));
    const half width = clamp(0.6h * fwidth(y), 0.01h, 0.08h);

    // 濃色の布は明暗の二色に寄せ、黒い線と彩度の高い装飾は残す。
    const half dark = smoothstep(0.045h, 0.16h, y) * (1 - smoothstep(0.37h, 0.46h, y));
    const half tone = lerp(0.19h, 0.37h, smoothstep(0.28h - width, 0.28h + width, y));
    const half3 base = filtered + (tone - y) * dark * _CelClothDark * (1 - smoothstep(0.22h, 0.45h, chroma));

    #if defined(_ALPHABLEND_ON)
    const float span = _CelSock > 0 ? 0.115 : 0.007;
    #else
    const float span = 0.007;
    #endif
    const half valley = max(CrcCel_Valley(uv, float2(span, 0), filtered),
                            CrcCel_Valley(uv, float2(0, span), filtered));

    // 地色に近い淡い影は色相を問わず、周囲との明度差を優先する。
    const half value = max(filtered.r, max(filtered.g, filtered.b));
    const half white = smoothstep(0.44h, 0.55h, y) * max(valley, smoothstep(0.69h, 0.84h, value + chroma))
        * (1 - smoothstep(0.16h, 0.28h, chroma));
    half3 flat = saturate(base + white * (0.956h - y) * _CelClothPale);
    half clothMask = white;
    if (_CelHeadFrill > 0)
    {
        // フリルの根元は幅広い影が片側に続くため、ひだの明るい面を縦横から探す。
        const float reach = 5 * span;
        const half pale = max(max(CrcCel_PaleAt(uv - float2(reach, 0)), CrcCel_PaleAt(uv + float2(reach, 0))),
                              max(CrcCel_PaleAt(uv - float2(0, reach)), CrcCel_PaleAt(uv + float2(0, reach))));
        const half frill = smoothstep(0.20h, 0.30h, y) * (1 - smoothstep(0.60h, 0.72h, y))
            * (1 - smoothstep(0.17h, 0.28h, chroma)) * _CelFrill;
        const half root = 1 - smoothstep(0.34h, 0.60h, y);
        const half3 fabric = (filtered - y) * (1 - 0.40h * root) + (0.95h - 0.23h * root);
        flat = lerp(flat, saturate(fabric), frill * max(valley, smoothstep(0.45h, 0.68h, pale)));
        clothMask = max(white, frill * valley);
    }
    foldShadow = clothMask * (1 - smoothstep(0.81h - width, 0.81h + width, y)) * _CelCloth;

    // 隣が透けているレースには濃い縁を足さない。
    const half peak = max(max(dot(s0.rgb, luma), dot(s1.rgb, luma)),
                          max(dot(s2.rgb, luma), dot(s3.rgb, luma)));
    const half gap = peak - y;
    const half seam = smoothstep(0.023h, 0.125h, gap);

    #if defined(_ALPHABLEND_ON)
    // 肌が透けるほど元の細い柄を残し、明度のばらつきを影に変えない。
    const half coverage = lerp(1, smoothstep(0.50h, 0.70h, samples.a * _Color.a), _CelSheerProtect);
    if (_CelSock > 0)
    {
        // 透ける濃色の生地は、描き込まれた明暗を二色に分けると縦縞になる。
        const half sheer = _CelSockDark * dark * (1 - smoothstep(0.80h, 0.98h, samples.a));
        flat = lerp(flat, filtered + (0.32h - y), sheer);
        shadingShift -= 0.40h * sheer * _CelCloth * coverage;
        // 靴下は脚に沿う縦帯を影にせず、膝の局所的な折れだけを残す。
        const half sock = smoothstep(0.56h, 0.68h, y) * (1 - smoothstep(0.12h, 0.22h, chroma));
        flat = lerp(flat, filtered + (0.96h - y), valley * sock * _CelClothPale);
    }
    flat = lerp(source, flat, coverage);
    foldShadow *= valley * coverage;
    const half stroke = seam * coverage;
    #else
    if (_CelHeadFrill <= 0)
    {
        const half paleFold = 1 - smoothstep(0.85h - width, 0.90h + width, y);
        foldShadow = max(foldShadow, white * _CelCloth * paleFold);
        shadingShift += white * _CelCloth * _CelClothPale * 0.215h;
    }
    const half stroke = max(seam, 0.16h * white * valley);
    #endif
    foldShadow *= _CelClothFold;
    const half ink = stroke * _OutlineAccent * samples.a * _CelClothSeam;
    return lerp(flat * _Color.rgb, _OutlineColor.rgb, saturate(ink * 0.95h));
}

float CrcCel_HairLuma(float2 uv)
{
    return dot(_MainTex.SampleLevel(sampler_MainTex, uv, 0).rgb, float3(0.299, 0.587, 0.114));
}

half CrcCel_HairPen(float2 uv, float pixelWidth, float pixelMeters, float flatLuma)
{
    const float nearU = max(0.6 * pixelWidth, _MainTex_TexelSize.x);
    const float nearV = max(0.6 * pixelWidth, 0.0006);
    const float farU = max(2.5 * nearU, 0.001);
    const float farV = max(1.5 * pixelWidth, 0.005);
    const float left = 0.5 * (CrcCel_HairLuma(uv + float2(-nearU, -nearV)) + CrcCel_HairLuma(uv + float2(-nearU, nearV)));
    const float right = 0.5 * (CrcCel_HairLuma(uv + float2(nearU, -nearV)) + CrcCel_HairLuma(uv + float2(nearU, nearV)));
    const float2 farLeft = float2(CrcCel_HairLuma(uv + float2(-farU, -farV)), CrcCel_HairLuma(uv + float2(-farU, farV)));
    const float2 farRight = float2(CrcCel_HairLuma(uv + float2(farU, -farV)), CrcCel_HairLuma(uv + float2(farU, farV)));
    const float2 bright = max(farLeft, farRight);
    const float2 dark = min(farLeft, farRight);
    // 毛の向きに続かない段差は、光沢の縁や圧縮の粗なので除く。
    const float2 rise = (farRight - farLeft) / max(bright, 0.001);
    const float contrast = rise.x * rise.y > 0 ? min(abs(rise.x), abs(rise.y)) : 0;
    // 元絵は毛束の外が黒く、光沢も描き込まれているので、そこには線を引かない。
    const float ink = smoothstep(0.10, 0.35, contrast) * smoothstep(0.005, 0.010, min(dark.x, dark.y))
                    * (1 - smoothstep(0.10, 0.18, max(bright.x, bright.y) - flatLuma));
    const float rampNear = abs(right - left);
    const float sharpness = rampNear / max(0.5 * abs(farRight.x + farRight.y - farLeft.x - farLeft.y), 1e-6);
    const float slope = 0.5 * rampNear * pixelWidth / nearU;
    const float offset = 0.5 * abs(left + right - 0.5 * (farLeft.x + farLeft.y + farRight.x + farRight.y));
    return 0.7 * ink * smoothstep(0.35, 0.65, sharpness) * saturate(1.1 - offset / max(slope, 1e-6))
         * (1 - smoothstep(0.0006, 0.0016, pixelMeters));
}

half3 CrcCel_Hair(half3 flat, half3 source, float2 uv, float pixelMeters, half gloss)
{
    // 毛束の両縁を画素幅で積分し、細い線にも中間の濃さを残す。
    const float pixelWidth = length(float2(ddx(uv.x), ddy(uv.x)));
    const half3 luma = half3(0.299h, 0.587h, 0.114h);
    const half contrast = dot(source - flat, luma);
    const half light = smoothstep(-0.10h, 0.23h, contrast);
    const float softWidth = pixelWidth * min(1, 0.0005 / pixelMeters);
    const float thickness = min(0.0011 + (1.85 - 0.65 * light) * softWidth, 0.006) * _CelHairLineScale;
    const float radius = max(thickness, 0.7 * pixelWidth);
    const float2 inner = float2(radius - min(0.45 * pixelWidth, 0.002), 0);
    const float2 outer = float2(2 * radius - inner.x, 0);
    const half4 l0 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv - inner);
    const half4 l1 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv - outer);
    const half4 r0 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv + inner);
    const half4 r1 = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv + outer);
    // 元絵の光沢の縁は毛束の境目ではないため、地色より明るい分を除いて左右を比べる。
    const half ceiling = dot(flat, luma) + 0.02h;
    const half a = min(ceiling, dot(l0.rgb * l0.a + l1.rgb * l1.a, luma) * 0.5h);
    const half b = min(ceiling, dot(r0.rgb * r0.a + r1.rgb * r1.a, luma) * 0.5h);
    const half ratio = min(a, b) / max(max(a, b), 0.001h);
    const half boundary = 1 - smoothstep(0.03h, 0.83h, ratio);
    const half stroke = 1.13h * boundary * _CelHairStroke * (thickness / radius) * (1 - smoothstep(0.0026, 0.006, pixelWidth));
    // 暗い髪の輪郭はほぼ黒なので、元絵から明暗を除いた色差を戻す。
    const half floorColor = min(_CelHairBase.r, min(_CelHairBase.g, _CelHairBase.b));
    const half dark = smoothstep(0.0h, 0.15h, floorColor) * (1 - smoothstep(0.25h, 0.45h, dot(_CelHairBase.rgb, luma)));
    const half3 tint = source - min(source.r, min(source.g, source.b));
    const half3 baseTint = lerp(lerp(flat, floorColor + tint, dark), _CelHairBase.rgb, _CelHairBase.a);
    const half3 pigment = lerp(flat, baseTint, _CelHairTint);
    // 基本色で明るくなった面まで光沢として拾わない。
    const half lift = max(0, dot(pigment - flat, luma));
    const half shine = smoothstep(0.26h, 0.31h, contrast - 0.75h * lift);
    // 基本色が無彩色に近いときだけ、元絵から毛先の色変化を拾う。
    const half baseChroma = max(_CelHairBase.r, max(_CelHairBase.g, _CelHairBase.b)) - floorColor;
    const half solid = smoothstep(0.04h, 0.07h, baseChroma);
    const half3 dye = lerp(tint, _CelHairBase.rgb - floorColor, solid);
    const half chroma = max(dye.r, max(dye.g, dye.b));
    const half3 hue = dye / max(chroma, 0.04h);
    const half3 fill = floorColor + hue * (0.12h + 0.20h * chroma);
    const half3 paint = lerp(pigment, fill, smoothstep(0, 0.75h, dark) * (1 - _CelHairBase.a) * _CelHairTint);
    const half3 hair = lerp(paint, CrcCel_Highlight(paint), 0.22h * shine * _CelHairShine * gloss);
    const half pen = saturate(CrcCel_HairPen(uv, pixelWidth, pixelMeters, dot(flat, luma)) * _CelHairDetail);
    const half ink = _CelBackHair > 0 ? pen * (1 - _CelHairFade) : max(saturate(stroke), 0.6h * pen);
    return lerp(hair, _OutlineColor.rgb, ink);
}

half3 CrcCel_HairRoot(half3 hair, float3 positionWS)
{
    if (_FaceHalfCenter.w <= 0)
        return hair;
    const float height = dot(positionWS - _FaceHalfCenter.xyz, _FaceHalfUp.xyz) / _FaceHalfCenter.w;
    const half root = _CelHairRoot * saturate((height + 0.1) / 1.5);
    const half tip = _CelHairRoot * saturate((-0.1 - height) / 1.1);
    const half peak = max(hair.r, max(hair.g, hair.b));
    const half vivid = saturate(1.4h * (1 - min(hair.r, min(hair.g, hair.b)) / max(peak, 0.001h)));
    return max(0, lerp(peak, hair, 1 - 0.26h * vivid * root + 0.08h * tip)) * (1 + 0.2h * root);
}

half3 CrcCel_HairShadeTint(half3 hair)
{
    const half peak = max(hair.r, max(hair.g, hair.b));
    const half3 ownHue = 0.70h * pow(max(hair, 0) / max(peak, 0.001h), 0.35h);
    const half3 shadeColor = lerp(1, _ShadeColor.rgb, 1.5h);
    return lerp(shadeColor, ownHue, 0.6h);
}

half3 CrcCel_FaceDetails(half3 skin, float2 uv, half3 viewDir)
{
    // face001 の顔 UV 上で、鼻筋を横の肌でならし、鼻先だけを残す。
    const float2 nose = uv - float2(0.501, 0.348);
    const half3 cheek = MTOON_SAMPLE_TEXTURE2D(_MainTex, float2(0.535, uv.y)).rgb * _Color.rgb;
    skin = lerp(skin, cheek, _CelNoseFlat * (1 - smoothstep(0.027, 0.047, length(nose))));
    const float2 tip = nose * float2(1, 0.26);
    const float pixel = max(fwidth(uv.x), 1e-5);
    const float radius = min(0.0007 + 0.5 * pixel, 0.002);
    const half mark = (1 - smoothstep(radius - 0.5 * pixel, radius + 0.5 * pixel, length(tip))) * saturate(2 * radius / pixel);
    const half front = MToon_IsFaceHalfShadowOn() ? smoothstep(0.71h, 0.86h, dot(_FaceHalfForward.xyz, viewDir)) : 1;
    return lerp(skin, _OutlineColor.rgb, mark * front * _CelNoseTip);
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

    
    const half4 texel = MTOON_SAMPLE_TEXTURE2D(_MainTex, uv);
    half4 litColor = texel * _Color;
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

    
    half alpha = GetMToonGeometry_Alpha(litColor);
    #if defined(_ALPHATEST_ON) && !defined(MTOON_PASS_OUTLINE)
    // カットアウトの布の縁でマルチサンプルの被覆率を返す。
    const half coverage = saturate(0.5h + (litColor.a - _Cutoff) / max(fwidth(litColor.a), 0.001h));
    alpha = lerp(alpha, coverage, _CelCloth);
    #endif
    CrcGame_ClipOcclusionCut(input.positionWS, input.normalWS, input.pos.xy);

    
    const float3 normalWS = GetMToonGeometry_Normal(input, fragmentInput.facing, uv);

    
    const UnityLighting unityLighting = GetUnityLighting(input, normalWS);

    
    MToonInput mtoonInput;
    mtoonInput.uv = uv;
    mtoonInput.pixel = input.pos.xy;
    mtoonInput.positionWS = input.positionWS;
    mtoonInput.normalWS = normalWS;
    mtoonInput.viewDirWS = normalize(input.viewDirWS);
    
    mtoonInput.litColor = litColor.rgb * _ToonRampLitColor.rgb;
    mtoonInput.baseColor = litColor.rgb;
    mtoonInput.alpha = alpha;
    mtoonInput.isSclera = isSclera;
    mtoonInput.clothFoldShadow = 0;
    mtoonInput.scleraColor = scleraColor;
    MToon_PrefetchTextures(mtoonInput);
    // 明るい側の色にだけ重ねるのは採らない。陰の側は _ShadowTex を読み直すので、陰に入るほど乳輪・乳首が消える
    mtoonInput.shadowTexColor.rgb = CrcGame_ApplyNyurin(mtoonInput.shadowTexColor.rgb, input.nyurinUv);
    #if !defined(MTOON_PASS_OUTLINE)
    UNITY_BRANCH
    if (_CelSkin > 0 || _CelCloth > 0)
    {
        half3 flat;
        UNITY_BRANCH
        if (_CelSkin > 0)
            flat = CrcCel_Skin(litColor.rgb, mtoonInput, unityLighting.directLightDirection);
        else
        {
            flat = CrcCel_Cloth(texel.rgb, uv, mtoonInput.clothFoldShadow, mtoonInput.shadingShift);
            #if defined(_ALPHABLEND_ON)
            if (_CelSock > 0)
            {
                const float4x4 legs = transpose(_SockLegs);
                const float2 left = CrcCel_Leg(input.positionWS, legs[0].xyz, legs[1].xyz);
                const float2 right = CrcCel_Leg(input.positionWS, legs[2].xyz, legs[3].xyz);
                const float2 leg = left.y < right.y ? left : right;
                const half nearLeg = _CelSockLeg * (1 - smoothstep(0.04, 0.09, leg.y));
                const half shin = smoothstep(0.02, 0.36, leg.x) * (1 - smoothstep(0.36, 0.76, leg.x));
                const half ankle = smoothstep(0.55, 0.94, leg.x) * (1 - smoothstep(0.94, 1.12, leg.x));
                const half lightness = dot(flat, half3(0.299h, 0.587h, 0.114h));
                mtoonInput.shadingShift += _CelCloth * nearLeg * smoothstep(0.46h, 0.56h, lightness) * (0.29h * shin + 0.43h * ankle);
                const half kneeLight = dot(normalWS, unityLighting.directLightDirection) + mtoonInput.shadingShift;
                const half taper = 0.72h - 0.78h * smoothstep(-0.13, 0.02, leg.x);
                mtoonInput.clothFoldShadow *= 1 - nearLeg * smoothstep(taper - 0.06h, taper + 0.06h, kneeLight);
            }
            #endif
        }
        mtoonInput.baseColor = lerp(litColor.rgb, flat, max(_CelSkin, _CelCloth));
        mtoonInput.litColor = mtoonInput.baseColor * _ToonRampLitColor.rgb;
        mtoonInput.shadowTexColor = saturate(mtoonInput.shadowTexColor + (mtoonInput.baseColor - litColor.rgb));
    }
    UNITY_BRANCH
    if (_CelFaceDetails > 0)
    {
        const half3 face = CrcCel_FaceDetails(litColor.rgb, uv, mtoonInput.viewDirWS);
        const half cheek = smoothstep(0.025, 0.09, abs(uv.x - 0.5)) * (1 - smoothstep(0.36, 0.44, uv.y));
        const half edge = CrcCel_SkinEdge(mtoonInput, unityLighting.directLightDirection, 0.04);
        const half3 skin = lerp(face, CrcCel_Highlight(face), saturate(cheek * edge * _CelFaceEdge));
        mtoonInput.baseColor = lerp(litColor.rgb, skin, _CelFaceDetails);
        mtoonInput.litColor = mtoonInput.baseColor * _ToonRampLitColor.rgb;
        mtoonInput.shadowTexColor = lerp(mtoonInput.shadowTexColor, skin, _CelFaceDetails * _CelFaceShadow);
    }
    UNITY_BRANCH
    if (_HairFlatness > 0)
    {
        // 髪の輪郭テクスチャには毛束の陰影が入っていない。透過は元の髪から取る。
        const half3 ink = SAMPLE_TEXTURE2D(_CelHairFillTex, sampler_MainTex, uv).rgb;
        half3 flat = lerp(ink, 1, 0.15h) * _Color.rgb;
        UNITY_BRANCH
        if (_CelTone > 0)
        {
            const half light = dot(normalWS, unityLighting.directLightDirection);
            const half lit = smoothstep(0, 0.24h, light) * saturate(unityLighting.directLightAttenuation.x);
            const half gloss = lerp(saturate(_CelHairBounce), 1, lit);
            const half streak = lerp(1, mtoonInput.hiTexColor.a, _CelHairBrush);
            mtoonInput.hiTexColor.a *= gloss;
            flat = lerp(flat, CrcCel_Hair(flat, litColor.rgb, uv, CrcCel_PixelMeters(input.positionWS), gloss * streak), _CelTone);
            flat = lerp(flat, CrcCel_HairRoot(flat, input.positionWS), _CelTone);
            half shade = CrcCel_HairBehindHead(mtoonInput) * _CelHairRecess;
            UNITY_BRANCH
            if (_CelHairOverlap > 0)
                shade = max(shade, CrcCel_HairOverlap(mtoonInput, unityLighting.directLightDirection) * _CelHairOverlap);
            flat *= max(0, lerp(1, CrcCel_HairShadeTint(flat), shade * _CelTone));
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
    const half3 baseTone = saturate(col.rgb);
    const half3 neutral = baseTone * 0.85h + 0.077h;
    const half3 warm = baseTone * half3(0.84h, 0.81h, 0.80h) + half3(0.077h, 0.08h, 0.12h);
    col.rgb = lerp(col.rgb, lerp(neutral, warm, _CelRedness), _CelTone * _CelColorTone);
    UNITY_BRANCH
    if (_CelCloth > 0 && _OutlineAccent > 0 && _OutlineWidthMode == 0)
        col.rgb = lerp(col.rgb, _OutlineColor.rgb * CrcCel_Highlight(mtoonInput.baseColor), saturate(CrcCel_ClothEdge(mtoonInput) * _CelClothEdge));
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
