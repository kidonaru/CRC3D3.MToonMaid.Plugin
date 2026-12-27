namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>
    /// 共通から継承する単位のキー。GroupSettings.overrides に入り、設定ファイルにも書くため値を変えない。
    /// リム色と線の色は「上書きするか」と色を 1 つの単位にする (片方だけ継承すると意味が崩れる)
    /// </summary>
    public static class GroupSettingKeys
    {
        public const string ShadeColor = "shadeColor";
        public const string ShadeStrength = "shadeStrength";
        public const string GameShadowRate = "gameShadowRate";
        public const string ShadingShift = "shadingShift";
        public const string ShadingToony = "shadingToony";
        public const string GiEqualization = "giEqualization";
        public const string AdditionalLightShade = "additionalLightShade";
        public const string HairFlatness = "hairFlatness";
        public const string CelTone = "celTone";
        public const string CelRedness = "celRedness";
        public const string CelColorTone = "celColorTone";
        public const string CelIndoor = "celIndoor";
        public const string CelShadowShift = "celShadowShift";
        public const string CelShadowFade = "celShadowFade";
        public const string CelOutlineBoost = "celOutlineBoost";
        public const string CelSkinFlat = "celSkinFlat";
        public const string CelSkinDetail = "celSkinDetail";
        public const string CelSkinSoft = "celSkinSoft";
        public const string CelSkinEdge = "celSkinEdge";
        public const string CelHandEdge = "celHandEdge";
        public const string CelNail = "celNail";
        public const string CelBlush = "celBlush";
        public const string CelShoulderBlush = "celShoulderBlush";
        public const string CelScapulaBlush = "celScapulaBlush";
        public const string CelUpperArmBlush = "celUpperArmBlush";
        public const string CelElbowBlush = "celElbowBlush";
        public const string CelForearmBlush = "celForearmBlush";
        public const string CelThighBlush = "celThighBlush";
        public const string CelKneeBlush = "celKneeBlush";
        public const string CelNoseFlat = "celNoseFlat";
        public const string CelNoseTip = "celNoseTip";
        public const string CelFaceEdge = "celFaceEdge";
        public const string CelFaceShadow = "celFaceShadow";
        public const string CelHairTint = "celHairTint";
        public const string CelHairStroke = "celHairStroke";
        public const string CelHairDetail = "celHairDetail";
        public const string CelHairShine = "celHairShine";
        public const string CelHairBrush = "celHairBrush";
        public const string CelHairScatter = "celHairScatter";
        public const string CelHairKey = "celHairKey";
        public const string CelHairBounce = "celHairBounce";
        public const string CelHairEdge = "celHairEdge";
        public const string CelHairRecess = "celHairRecess";
        public const string CelHairOverlap = "celHairOverlap";
        public const string CelHairRoot = "celHairRoot";
        public const string CelHairLine = "celHairLine";
        public const string CelHairFade = "celHairFade";
        public const string CelClothFilter = "celClothFilter";
        public const string CelClothDark = "celClothDark";
        public const string CelClothPale = "celClothPale";
        public const string CelFrill = "celFrill";
        public const string CelClothFold = "celClothFold";
        public const string CelClothSeam = "celClothSeam";
        public const string CelClothEdge = "celClothEdge";
        public const string CelSheerProtect = "celSheerProtect";
        public const string CelSockDark = "celSockDark";
        public const string CelSockLeg = "celSockLeg";
        public const string CelSockOpaque = "celSockOpaque";
        public const string HairShadow = "hairShadow";
        public const string HairShadowMode = "hairShadowMode";
        public const string HairShadowOffsetX = "hairShadowOffsetX";
        public const string HairShadowOffsetY = "hairShadowOffsetY";
        public const string HairShadowResolution = "hairShadowResolution";
        public const string HairShadowSoftness = "hairShadowSoftness";
        public const string RimColor = "rimColor";
        public const string RimFresnelPowerScale = "rimFresnelPowerScale";
        public const string RimLiftOffset = "rimLiftOffset";
        public const string RimLightingMix = "rimLightingMix";
        public const string OutlineEnabled = "outlineEnabled";
        public const string OutlineUseGameWidth = "outlineUseGameWidth";
        public const string OutlineGameWidthScale = "outlineGameWidthScale";
        public const string OutlineWidth = "outlineWidth";
        public const string OutlineNearDistance = "outlineNearDistance";
        public const string OutlineLightingMix = "outlineLightingMix";
        public const string OutlineAccent = "outlineAccent";
        public const string OutlineColor = "outlineColor";
        public const string ReceiveShadows = "receiveShadows";
        public const string CastShadows = "castShadows";
        public const string FaceHalfShadow = "faceHalfShadow";
        public const string FaceHalfAngle = "faceHalfAngle";
        public const string FaceFullAngle = "faceFullAngle";
        public const string FaceHalfFadeWidth = "faceHalfFadeWidth";
        public const string FaceHalfSoftness = "faceHalfSoftness";
        public const string FaceFrontAngle = "faceFrontAngle";
        public const string FaceFrontShadowStrength = "faceFrontShadowStrength";

        public static readonly string[] All =
        {
            ShadeColor, ShadeStrength, GameShadowRate, ShadingShift, ShadingToony, GiEqualization, AdditionalLightShade,
            CelTone, CelRedness, HairFlatness, HairShadow, HairShadowMode, HairShadowOffsetX, HairShadowOffsetY, HairShadowResolution, HairShadowSoftness,
            CelColorTone, CelIndoor, CelShadowShift, CelShadowFade, CelOutlineBoost,
            CelSkinFlat, CelSkinDetail, CelSkinSoft, CelSkinEdge, CelHandEdge,
            CelNail, CelBlush, CelShoulderBlush, CelScapulaBlush, CelUpperArmBlush,
            CelElbowBlush, CelForearmBlush, CelThighBlush, CelKneeBlush, CelNoseFlat, CelNoseTip,
            CelFaceEdge, CelFaceShadow, CelHairTint, CelHairStroke, CelHairDetail,
            CelHairShine, CelHairBrush, CelHairScatter, CelHairKey, CelHairBounce, CelHairEdge,
            CelHairRecess, CelHairOverlap, CelHairRoot, CelHairLine, CelHairFade, CelClothFilter, CelClothDark, CelClothPale,
            CelFrill, CelClothFold, CelClothSeam, CelClothEdge, CelSheerProtect,
            CelSockDark, CelSockLeg, CelSockOpaque,
            RimColor, RimFresnelPowerScale, RimLiftOffset, RimLightingMix,
            OutlineEnabled, OutlineUseGameWidth, OutlineGameWidthScale, OutlineWidth, OutlineNearDistance, OutlineAccent, OutlineLightingMix, OutlineColor,
            ReceiveShadows, CastShadows,
            FaceHalfShadow, FaceHalfAngle, FaceFullAngle, FaceHalfFadeWidth, FaceHalfSoftness, FaceFrontAngle, FaceFrontShadowStrength,
        };

        /// <summary>
        /// 一部のグループにしか効かない項目。共通の値を持たず、個別にしていないグループは既定の値を使う
        /// </summary>
        public static bool IsGroupOnly(string key)
        {
            return !AppliesTo(key, null);
        }

        /// <summary>key の項目を group のタブに出すか。部位専用でない項目はどのグループにも出す</summary>
        public static bool AppliesTo(string key, PartGroup group)
        {
            return AppliesTo(key, (PartGroup?)group);
        }

        private static bool AppliesTo(string key, PartGroup? group)
        {
            switch (key)
            {
                case CelShadowShift:
                case CelShadowFade:
                case CelOutlineBoost:
                    return group == PartGroup.Skin || group == PartGroup.Costume;
                case CelSkinFlat:
                case CelSkinDetail:
                case CelSkinSoft:
                case CelSkinEdge:
                case CelHandEdge:
                case CelNail:
                case CelBlush:
                case CelShoulderBlush:
                case CelScapulaBlush:
                case CelUpperArmBlush:
                case CelElbowBlush:
                case CelForearmBlush:
                case CelThighBlush:
                case CelKneeBlush:
                    return group == PartGroup.Skin;
                case CelNoseFlat:
                case CelNoseTip:
                case CelFaceEdge:
                case CelFaceShadow:
                    return group == PartGroup.Face;
                case CelHairTint:
                case CelHairStroke:
                case CelHairDetail:
                case CelHairShine:
                case CelHairBrush:
                case CelHairScatter:
                case CelHairKey:
                case CelHairBounce:
                case CelHairEdge:
                case CelHairRecess:
                case CelHairOverlap:
                case CelHairRoot:
                case CelHairLine:
                case CelHairFade:
                    return group == PartGroup.Hair;
                case CelClothFilter:
                case CelClothDark:
                case CelClothPale:
                case CelFrill:
                case CelClothFold:
                case CelClothSeam:
                case CelClothEdge:
                case CelSheerProtect:
                case CelSockDark:
                case CelSockLeg:
                case CelSockOpaque:
                    return group == PartGroup.Costume;
                case ReceiveShadows:
                case CastShadows:
                    return group.HasValue && PartGroupRules.UsesRendererShadow(group.Value);
                case HairFlatness:
                    return group == PartGroup.Hair;
                case HairShadow:
                case HairShadowMode:
                case HairShadowOffsetX:
                case HairShadowOffsetY:
                case HairShadowResolution:
                case HairShadowSoftness:
                    return group.HasValue && PartGroupRules.UsesHairShadow(group.Value);
                case FaceHalfShadow:
                case FaceHalfAngle:
                case FaceFullAngle:
                case FaceHalfFadeWidth:
                case FaceHalfSoftness:
                case FaceFrontAngle:
                case FaceFrontShadowStrength:
                    return group.HasValue && PartGroupRules.UsesFaceHalfShadow(group.Value);
                default:
                    return true;
            }
        }
    }
}
