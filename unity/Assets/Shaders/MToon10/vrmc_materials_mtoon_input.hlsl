#ifndef VRMC_MATERIALS_MTOON_INPUT_INCLUDED
#define VRMC_MATERIALS_MTOON_INPUT_INCLUDED

#include "./vrmc_materials_mtoon_render_pipeline.hlsl"


MTOON_DECLARE_TEX2D(_MainTex);
MTOON_DECLARE_TEX2D(_ShadowTex);
MTOON_DECLARE_TEX2D(_HiTex);
MTOON_DECLARE_TEX2D(_BumpMap);
MTOON_DECLARE_TEX2D(_ShadingShiftTex);
MTOON_DECLARE_TEX2D(_ShadowRateToon);

TEXTURE2D(_ToonRamp);
MTOON_DECLARE_TEX2D(_EmissionMap);
MTOON_DECLARE_TEX2D(_MatcapTex);
MTOON_DECLARE_TEX2D(_RimTex);
MTOON_DECLARE_TEX2D(_OutlineWidthTex);
MTOON_DECLARE_TEX2D(_OutlineTex);
TEXTURE2D(_CelHairFillTex);
TEXTURE2D(_CelHairPaintTex);

MTOON_DECLARE_TEX2D_FLOAT(_UvAnimMaskTex);

MTOON_DECLARE_TEX2D_FLOAT(_HairShadowTex);

CBUFFER_START(UnityPerMaterial)

float4 _MainTex_ST;
float4 _MainTex_TexelSize;
float4 _HairShadowTex_TexelSize;
float4 _ShadowRateToon_TexelSize;
float4 _ToonRamp_TexelSize;
float4 _HairShadowMatrixRow0;
float4 _HairShadowMatrixRow1;
float4 _HairShadowMatrixRow2;
float4 _ScleraRect;
float4 _FaceHalfCenter;
float4 _FaceHalfForward;
float4 _FaceHalfUp;

half4 _Color;
half4 _ShadeColor;
half4 _EmissionColor;
half4 _MatcapColor;
half4 _RimColor;
half4 _OutlineColor;
half4 _ToonRampLitColor;
half4 _ToonRampDarkColor;
half4 _ScleraColor;
half4 _ScleraShadowColor;

half _Cutoff;
half _BumpScale;
half _ShadingShiftFactor;
half _ShadingShiftTexScale;
half _ShadingToonyFactor;
half _UseShadowRateToon;
half _ShadowRateToonV;
half _ShadowRateShift;
half _ShadeStrength;
half _HairFlatness;
half _CelHairLineScale;
half _CelBackHair;
half _CelHairFade;
half _CelSideHair;
half _CelTone;
half _CelRedness;
half _CelColorTone;
half _CelIndoor;
half _CelSkinFlat;
half _CelSkinDetail;
half _CelSkinEdge;
half _CelHandEdge;
half _CelNail;
half _CelBlush;
half _CelShoulderBlush;
half _CelScapulaBlush;
half _CelUpperArmBlush;
half _CelElbowBlush;
half _CelForearmBlush;
half _CelThighBlush;
half _CelKneeBlush;
half _CelNoseFlat;
half _CelNoseTip;
half _CelFaceEdge;
half _CelFaceShadow;
half _CelHairTint;
half _CelHairStroke;
half _CelHairDetail;
half _CelHairShine;
half _CelHairBrush;
half _CelHairKey;
half _CelHairBounce;
half _CelHairEdge;
half _CelHairScatter;
half _CelHairRecess;
half _CelHairOverlap;
half _CelHairRoot;
float _CelHairMarkSpacing;
half _CelClothFilter;
half _CelClothDark;
half _CelClothPale;
half _CelFrill;
half _CelClothFold;
half _CelClothSeam;
half _CelClothEdge;
half _CelSheerProtect;
half _CelSock;
half _CelSockDark;
half _CelSockLeg;
half _CelFaceDetails;
half _CelCloth;
half _CelHeadFrill;
float4x4 _SockLegs;
half _CelSkin;
half _UseToonRamp;
half _FlatShadowRamp;
half _FaceHalfShadow;
float _FaceHalfAngle;
float _FaceFullAngle;
float _FaceHalfFadeWidth;
float _FaceFullFadeWidth;
float _FaceHalfSoftness;
float _FaceFrontAngle;
float _FaceFrontShadowStrength;
half _GiEqualization;
half _AdditionalLightShade;
half _HairShadowStrength;
half _HairShadowSoftness;
half _CrcReceiveShadows;
half _ScleraShadow;
half _ScleraShadowHeight;
half _ScleraShadowSoftness;
half _ScleraShadowBend;
half _ScleraShadowRoll;
half _ScleraLidFollow;
half _LidClose;
half _RimFresnelPower;
half _RimLift;
half _RimLightingMix;
half _OutlineWidth;
half _OutlineWidthMode;
half _OutlineLightingMix;
half _OutlineAccent;
half _OutlineNearDistance;
half _UseOutlineTex;
half _HiRate;
half _HiPow;
half _HiRateScale;
float _UvAnimScrollXSpeed;
float _UvAnimScrollYSpeed;
float _UvAnimRotationSpeed;

half4 _IndoorMainLightDayColor;
half4 _IndoorMainLightNightColor;
half4 _IndoorMainLightSunriseColor;
half4 _IndoorMainLightSunsetColor;
half4 _IndoorAmbientLightDayColor;
half4 _IndoorAmbientLightNightColor;
half4 _IndoorAmbientLightSunriseColor;
half4 _IndoorAmbientLightSunsetColor;
float _IndoorLightingIntensity;
float _OutdoorLightingIntensity;
float _VolumeGIBlend;
float _VolumePairBlend;
float4 _VolumeAMatrix0;
float4 _VolumeAMatrix1;
float4 _VolumeAMatrix2;
float4 _VolumeAInvSize;
float4 _VolumeBMatrix0;
float4 _VolumeBMatrix1;
float4 _VolumeBMatrix2;
float4 _VolumeBInvSize;

float4 _FaceOverdrawBoundsCenter;
float4 _FaceOverdrawBoundsExtent;
float _UseFaceOverdraw;
float _FaceOverdrawCompositeEnabled;
float _FaceOverdrawID;
float _FaceOverdrawHairAlpha;
float _FaceOverdrawEyeRevealRight;
float _FaceOverdrawEyeRevealLeft;
float _FaceOverdrawBrowRevealRight;
float _FaceOverdrawBrowRevealLeft;
float _FaceEyeOcclusionTest;
float _OwnerCoverageCutoff;
float _OwnerNoneEps;
float _OwnerSameEps;
float _HairEyeDepthBiasAbs;
float _HairEyeDepthBiasRel;
float _FaceOverdrawOccluder;

float4 _UVScrollSpeed;
float _UVScrollEnable;
float _UVRotAngle;
float4 _NyurinTex_ST;
half _NyurinAlpha;
half _ChikubiAlpha;
float4 _VtxOffset;
float4 _VtxWave;
float4 _VtxOffsetUV;
float4 _HaraCenterUV;
half4 _ShadowColor;
half _ShadowToonBlend;
half _CrcOutlineGameWidth;
float _CrcOutlineWidth;
half _UseOutlineNormalUV;
CBUFFER_END

static const float CrcCel_ClothId = 255.0;

inline float CrcCel_BackHairFade(float3 positionWS)
{
    const float3 p = (positionWS - _FaceHalfCenter.xyz) / max(_FaceHalfCenter.w, 0.001);
    const float side = dot(p, cross(_FaceHalfUp.xyz, _FaceHalfForward.xyz));
    const float height = dot(p, _FaceHalfUp.xyz) + 0.26 * sin(11.0 * side) + 0.14;
    return _CelBackHair * _CelHairFade * (1 - smoothstep(0.14, 0.73, abs(height)));
}








#endif

