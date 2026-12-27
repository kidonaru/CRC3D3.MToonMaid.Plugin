using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>
    /// 部位グループ 1 つ分、または共通の調整値。フィールド初期値が XML に欠けた項目の既定値になる。
    /// 参照型 (色) は null のまま読み、MaidSettings.FillMissing で補う
    /// </summary>
    public class GroupSettings
    {
        public ColorData shadeColor;
        public float shadeStrength = 1f;
        public bool useGameShadowRate = true;
        public float shadingShift;
        public float shadingToony = 0.95f;
        public float giEqualization = 0.9f;
        public float additionalLightShade = 1f;
        public float hairFlatness;
        public float celTone;
        public float celRedness = 1f;
        [DefaultValue(1f)] public float celColorTone = 1f;
        [DefaultValue(1f)] public float celIndoor = 1f;
        [DefaultValue(1f)] public float celShadowShift = 1f;
        [DefaultValue(1f)] public float celShadowFade = 1f;
        [DefaultValue(1f)] public float celOutlineBoost = 1f;
        [DefaultValue(1f)] public float celSkinFlat = 1f;
        [DefaultValue(1f)] public float celSkinDetail = 1f;
        [DefaultValue(1f)] public float celSkinSoft = 1f;
        [DefaultValue(1f)] public float celSkinEdge = 1f;
        [DefaultValue(1f)] public float celHandEdge = 1f;
        [DefaultValue(1f)] public float celNail = 1f;
        [DefaultValue(1f)] public float celBlush = 1f;
        [DefaultValue(1f)] public float celShoulderBlush = 1f;
        [DefaultValue(1f)] public float celScapulaBlush = 1f;
        [DefaultValue(1f)] public float celUpperArmBlush = 1f;
        [DefaultValue(1f)] public float celElbowBlush = 1f;
        [DefaultValue(1f)] public float celForearmBlush = 1f;
        [DefaultValue(1f)] public float celThighBlush = 1f;
        [DefaultValue(1f)] public float celKneeBlush = 1f;
        [DefaultValue(1f)] public float celNoseFlat = 1f;
        [DefaultValue(1f)] public float celNoseTip = 1f;
        [DefaultValue(1f)] public float celFaceEdge = 1f;
        [DefaultValue(1f)] public float celFaceShadow = 1f;
        [DefaultValue(1f)] public float celHairTint = 1f;
        [DefaultValue(1f)] public float celHairStroke = 1f;
        [DefaultValue(1f)] public float celHairDetail = 1f;
        [DefaultValue(1f)] public float celHairShine = 1f;
        [DefaultValue(1f)] public float celHairBrush = 1f;
        [DefaultValue(1f)] public float celHairScatter = 1f;
        [DefaultValue(1f)] public float celHairKey = 1f;
        [DefaultValue(1f)] public float celHairBounce = 1f;
        [DefaultValue(1f)] public float celHairEdge = 1f;
        [DefaultValue(1f)] public float celHairRecess = 1f;
        [DefaultValue(1f)] public float celHairOverlap = 1f;
        [DefaultValue(1f)] public float celHairRoot = 1f;
        [DefaultValue(1f)] public float celHairLine = 1f;
        [DefaultValue(1f)] public float celHairFade = 1f;
        [DefaultValue(1f)] public float celClothFilter = 1f;
        [DefaultValue(1f)] public float celClothDark = 1f;
        [DefaultValue(1f)] public float celClothPale = 1f;
        [DefaultValue(1f)] public float celFrill = 1f;
        [DefaultValue(1f)] public float celClothFold = 1f;
        [DefaultValue(1f)] public float celClothSeam = 1f;
        [DefaultValue(1f)] public float celClothEdge = 1f;
        [DefaultValue(1f)] public float celSheerProtect = 1f;
        [DefaultValue(1f)] public float celSockDark = 1f;
        [DefaultValue(1f)] public float celSockLeg = 1f;
        [DefaultValue(1f)] public float celSockOpaque = 1f;
        public float hairShadow = 1.5f;
        public HairShadowMode hairShadowMode = HairShadowMode.Fixed;
        public float hairShadowOffsetX = 0.004f;
        public float hairShadowOffsetY;
        public int hairShadowResolution = 2048;
        public float hairShadowSoftness = 1f;
        public bool receiveShadows;
        public bool castShadows = true;
        public bool faceHalfShadow = true;
        public float faceHalfAngle = 80f;
        public float faceFullAngle = 110f;
        public float faceHalfFadeWidth = 50f;
        public float faceHalfSoftness = 0.005f;
        public float faceFrontAngle = 60f;
        public float faceFrontShadowStrength = 1f;

        public const float MaxHairShadow = 2f;
        public const float MaxHairShadowOffset = 0.02f;
        public const float MaxHairShadowSoftness = 3f;
        public const float MaxShadeStrength = 2f;
        public const float MaxFaceHalfAngle = 180f;
        public const float MaxFaceHalfFadeWidth = 90f;
        public const float MaxFaceHalfSoftness = 0.02f;
        public const float MaxFaceFrontAngle = 180f;
        public const float MaxFaceFrontShadowStrength = 1f;

        public bool rimColorOverride;
        public ColorData rimColor;
        public float rimFresnelPowerScale = 1f;
        public float rimLiftOffset;
        public float rimLightingMix = 1f;

        public bool outlineEnabled = true;
        public bool outlineUseGameWidth = true;
        public float outlineGameWidthScale = 1f;
        public float outlineWidth = 0.0008f;
        public float outlineNearDistance = 0.7f;
        public float outlineLightingMix = 0.5f;
        public float outlineAccent;
        public bool outlineColorOverride;
        public ColorData outlineColor;

        public List<string> overrides = new List<string>();

        public static GroupSettings CreateDefault()
        {
            var s = new GroupSettings();
            s.FillMissing();
            return s;
        }

        /// <summary>null の参照型を既定で埋める</summary>
        public void FillMissing()
        {
            if (shadeColor == null)
            {
                shadeColor = new ColorData(1f, 1f, 1f, 1f);
            }
            if (rimColor == null)
            {
                rimColor = new ColorData(0f, 0f, 0f, 1f);
            }
            if (outlineColor == null)
            {
                outlineColor = new ColorData(0f, 0f, 0f, 1f);
            }
            if (overrides == null)
            {
                overrides = new List<string>();
            }
        }

        public bool IsOverridden(string key)
        {
            return overrides.Contains(key);
        }

        /// <summary>key の項目を from から写す。色は参照を共有しないよう成分を写す (ウィンドウが成分を書き換えるため)</summary>
        public void CopyField(string key, GroupSettings from)
        {
            switch (key)
            {
                case GroupSettingKeys.ShadeColor: CopyColor(from.shadeColor, shadeColor); break;
                case GroupSettingKeys.ShadeStrength: shadeStrength = from.shadeStrength; break;
                case GroupSettingKeys.GameShadowRate: useGameShadowRate = from.useGameShadowRate; break;
                case GroupSettingKeys.ShadingShift: shadingShift = from.shadingShift; break;
                case GroupSettingKeys.ShadingToony: shadingToony = from.shadingToony; break;
                case GroupSettingKeys.GiEqualization: giEqualization = from.giEqualization; break;
                case GroupSettingKeys.AdditionalLightShade: additionalLightShade = from.additionalLightShade; break;
                case GroupSettingKeys.HairFlatness: hairFlatness = from.hairFlatness; break;
                case GroupSettingKeys.CelTone: celTone = from.celTone; break;
                case GroupSettingKeys.CelRedness: celRedness = from.celRedness; break;
                case GroupSettingKeys.CelColorTone: celColorTone = from.celColorTone; break;
                case GroupSettingKeys.CelIndoor: celIndoor = from.celIndoor; break;
                case GroupSettingKeys.CelShadowShift: celShadowShift = from.celShadowShift; break;
                case GroupSettingKeys.CelShadowFade: celShadowFade = from.celShadowFade; break;
                case GroupSettingKeys.CelOutlineBoost: celOutlineBoost = from.celOutlineBoost; break;
                case GroupSettingKeys.CelSkinFlat: celSkinFlat = from.celSkinFlat; break;
                case GroupSettingKeys.CelSkinDetail: celSkinDetail = from.celSkinDetail; break;
                case GroupSettingKeys.CelSkinSoft: celSkinSoft = from.celSkinSoft; break;
                case GroupSettingKeys.CelSkinEdge: celSkinEdge = from.celSkinEdge; break;
                case GroupSettingKeys.CelHandEdge: celHandEdge = from.celHandEdge; break;
                case GroupSettingKeys.CelNail: celNail = from.celNail; break;
                case GroupSettingKeys.CelBlush: celBlush = from.celBlush; break;
                case GroupSettingKeys.CelShoulderBlush: celShoulderBlush = from.celShoulderBlush; break;
                case GroupSettingKeys.CelScapulaBlush: celScapulaBlush = from.celScapulaBlush; break;
                case GroupSettingKeys.CelUpperArmBlush: celUpperArmBlush = from.celUpperArmBlush; break;
                case GroupSettingKeys.CelElbowBlush: celElbowBlush = from.celElbowBlush; break;
                case GroupSettingKeys.CelForearmBlush: celForearmBlush = from.celForearmBlush; break;
                case GroupSettingKeys.CelThighBlush: celThighBlush = from.celThighBlush; break;
                case GroupSettingKeys.CelKneeBlush: celKneeBlush = from.celKneeBlush; break;
                case GroupSettingKeys.CelNoseFlat: celNoseFlat = from.celNoseFlat; break;
                case GroupSettingKeys.CelNoseTip: celNoseTip = from.celNoseTip; break;
                case GroupSettingKeys.CelFaceEdge: celFaceEdge = from.celFaceEdge; break;
                case GroupSettingKeys.CelFaceShadow: celFaceShadow = from.celFaceShadow; break;
                case GroupSettingKeys.CelHairTint: celHairTint = from.celHairTint; break;
                case GroupSettingKeys.CelHairStroke: celHairStroke = from.celHairStroke; break;
                case GroupSettingKeys.CelHairDetail: celHairDetail = from.celHairDetail; break;
                case GroupSettingKeys.CelHairShine: celHairShine = from.celHairShine; break;
                case GroupSettingKeys.CelHairBrush: celHairBrush = from.celHairBrush; break;
                case GroupSettingKeys.CelHairScatter: celHairScatter = from.celHairScatter; break;
                case GroupSettingKeys.CelHairKey: celHairKey = from.celHairKey; break;
                case GroupSettingKeys.CelHairBounce: celHairBounce = from.celHairBounce; break;
                case GroupSettingKeys.CelHairEdge: celHairEdge = from.celHairEdge; break;
                case GroupSettingKeys.CelHairRecess: celHairRecess = from.celHairRecess; break;
                case GroupSettingKeys.CelHairOverlap: celHairOverlap = from.celHairOverlap; break;
                case GroupSettingKeys.CelHairRoot: celHairRoot = from.celHairRoot; break;
                case GroupSettingKeys.CelHairLine: celHairLine = from.celHairLine; break;
                case GroupSettingKeys.CelHairFade: celHairFade = from.celHairFade; break;
                case GroupSettingKeys.CelClothFilter: celClothFilter = from.celClothFilter; break;
                case GroupSettingKeys.CelClothDark: celClothDark = from.celClothDark; break;
                case GroupSettingKeys.CelClothPale: celClothPale = from.celClothPale; break;
                case GroupSettingKeys.CelFrill: celFrill = from.celFrill; break;
                case GroupSettingKeys.CelClothFold: celClothFold = from.celClothFold; break;
                case GroupSettingKeys.CelClothSeam: celClothSeam = from.celClothSeam; break;
                case GroupSettingKeys.CelClothEdge: celClothEdge = from.celClothEdge; break;
                case GroupSettingKeys.CelSheerProtect: celSheerProtect = from.celSheerProtect; break;
                case GroupSettingKeys.CelSockDark: celSockDark = from.celSockDark; break;
                case GroupSettingKeys.CelSockLeg: celSockLeg = from.celSockLeg; break;
                case GroupSettingKeys.CelSockOpaque: celSockOpaque = from.celSockOpaque; break;
                case GroupSettingKeys.HairShadow: hairShadow = from.hairShadow; break;
                case GroupSettingKeys.HairShadowMode: hairShadowMode = from.hairShadowMode; break;
                case GroupSettingKeys.HairShadowOffsetX: hairShadowOffsetX = from.hairShadowOffsetX; break;
                case GroupSettingKeys.HairShadowOffsetY: hairShadowOffsetY = from.hairShadowOffsetY; break;
                case GroupSettingKeys.HairShadowResolution: hairShadowResolution = from.hairShadowResolution; break;
                case GroupSettingKeys.HairShadowSoftness: hairShadowSoftness = from.hairShadowSoftness; break;
                case GroupSettingKeys.RimColor:
                    rimColorOverride = from.rimColorOverride;
                    CopyColor(from.rimColor, rimColor);
                    break;
                case GroupSettingKeys.RimFresnelPowerScale: rimFresnelPowerScale = from.rimFresnelPowerScale; break;
                case GroupSettingKeys.RimLiftOffset: rimLiftOffset = from.rimLiftOffset; break;
                case GroupSettingKeys.RimLightingMix: rimLightingMix = from.rimLightingMix; break;
                case GroupSettingKeys.OutlineEnabled: outlineEnabled = from.outlineEnabled; break;
                case GroupSettingKeys.OutlineUseGameWidth: outlineUseGameWidth = from.outlineUseGameWidth; break;
                case GroupSettingKeys.OutlineGameWidthScale: outlineGameWidthScale = from.outlineGameWidthScale; break;
                case GroupSettingKeys.OutlineWidth: outlineWidth = from.outlineWidth; break;
                case GroupSettingKeys.OutlineNearDistance: outlineNearDistance = from.outlineNearDistance; break;
                case GroupSettingKeys.OutlineLightingMix: outlineLightingMix = from.outlineLightingMix; break;
                case GroupSettingKeys.OutlineAccent: outlineAccent = from.outlineAccent; break;
                case GroupSettingKeys.OutlineColor:
                    outlineColorOverride = from.outlineColorOverride;
                    CopyColor(from.outlineColor, outlineColor);
                    break;
                case GroupSettingKeys.ReceiveShadows: receiveShadows = from.receiveShadows; break;
                case GroupSettingKeys.CastShadows: castShadows = from.castShadows; break;
                case GroupSettingKeys.FaceHalfShadow: faceHalfShadow = from.faceHalfShadow; break;
                case GroupSettingKeys.FaceHalfAngle: faceHalfAngle = from.faceHalfAngle; break;
                case GroupSettingKeys.FaceFullAngle: faceFullAngle = from.faceFullAngle; break;
                case GroupSettingKeys.FaceHalfFadeWidth: faceHalfFadeWidth = from.faceHalfFadeWidth; break;
                case GroupSettingKeys.FaceHalfSoftness: faceHalfSoftness = from.faceHalfSoftness; break;
                case GroupSettingKeys.FaceFrontAngle: faceFrontAngle = from.faceFrontAngle; break;
                case GroupSettingKeys.FaceFrontShadowStrength: faceFrontShadowStrength = from.faceFrontShadowStrength; break;
                default: throw new ArgumentOutOfRangeException(nameof(key), key, null);
            }
        }

        private static void CopyColor(ColorData from, ColorData to)
        {
            to.r = from.r;
            to.g = from.g;
            to.b = from.b;
            to.a = from.a;
        }
    }
}
