namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>
    /// CRC3D3/MToon10 のプロパティ名とキーワード。
    /// 本家 MToon10 の _ShadeTex はゲームに合わせて _ShadowTex へ改名している
    /// </summary>
    public static class MToonProps
    {
        public const string ShaderName = "CRC3D3/MToon10";
        public const string GameShaderName = "MyURP/MyURPShader";
        public const string GameOutlineShaderName = "MyURP/MyURPOutlineShader";

        public const string MainTex = "_MainTex";
        public const string Color = "_Color";
        public const string ShadowTex = "_ShadowTex";
        public const string RimColor = "_RimColor";
        public const string OutlineColor = "_OutlineColor";
        public const string OutlineWidth = "_OutlineWidth";
        public const string CrcOutlineGameWidth = "_CrcOutlineGameWidth";
        public const string CrcOutlineWidth = "_CrcOutlineWidth";
        public const string OutlineWidthTex = "_OutlineWidthTex";

        public const string ToonRamp = "_ToonRamp";
        public const string ShadowRateToon = "_ShadowRateToon";

        public const string GameRimPower = "_RimPower";
        public const string GameRimShift = "_RimShift";
        public const string GameSrcBlend = "_SrcBlend";
        public const string GameDstBlend = "_DstBlend";
        public const string GameZWrite = "_ZWrite";

        public const string AlphaMode = "_AlphaMode";
        public const string DoubleSided = "_DoubleSided";
        public const string ShadeColor = "_ShadeColor";
        public const string ShadingShiftFactor = "_ShadingShiftFactor";
        public const string ShadingToonyFactor = "_ShadingToonyFactor";
        public const string GiEqualization = "_GiEqualization";
        public const string RimFresnelPower = "_RimFresnelPower";
        public const string RimLift = "_RimLift";
        public const string RimLightingMix = "_RimLightingMix";
        public const string OutlineWidthMode = "_OutlineWidthMode";
        public const string OutlineLightingMix = "_OutlineLightingMix";
        public const string OutlineAccent = "_OutlineAccent";
        public const string UseOutlineTex = "_UseOutlineTex";
        public const string OutlineTex = "_OutlineTex";
        public const string HairFlatness = "_HairFlatness";
        public const string CelHairLineScale = "_CelHairLineScale";
        public const string CelHairFillTex = "_CelHairFillTex";
        public const string CelHairPaintTex = "_CelHairPaintTex";
        public const string CelBackHair = "_CelBackHair";
        public const string CelHairFade = "_CelHairFade";
        public const string CelSideHair = "_CelSideHair";
        public const string HiRateScale = "_HiRateScale";
        public const string CelTone = "_CelTone";
        public const string CelRedness = "_CelRedness";
        public const string CelColorTone = "_CelColorTone";
        public const string CelIndoor = "_CelIndoor";
        public const string CelSkinFlat = "_CelSkinFlat";
        public const string CelSkinDetail = "_CelSkinDetail";
        public const string CelSkinEdge = "_CelSkinEdge";
        public const string CelHandEdge = "_CelHandEdge";
        public const string CelNail = "_CelNail";
        public const string CelBlush = "_CelBlush";
        public const string CelShoulderBlush = "_CelShoulderBlush";
        public const string CelScapulaBlush = "_CelScapulaBlush";
        public const string CelUpperArmBlush = "_CelUpperArmBlush";
        public const string CelElbowBlush = "_CelElbowBlush";
        public const string CelForearmBlush = "_CelForearmBlush";
        public const string CelThighBlush = "_CelThighBlush";
        public const string CelKneeBlush = "_CelKneeBlush";
        public const string CelNoseFlat = "_CelNoseFlat";
        public const string CelNoseTip = "_CelNoseTip";
        public const string CelFaceEdge = "_CelFaceEdge";
        public const string CelFaceShadow = "_CelFaceShadow";
        public const string CelHairTint = "_CelHairTint";
        public const string CelHairStroke = "_CelHairStroke";
        public const string CelHairDetail = "_CelHairDetail";
        public const string CelHairShine = "_CelHairShine";
        public const string CelHairBrush = "_CelHairBrush";
        public const string CelHairMarkSpacing = "_CelHairMarkSpacing";
        public const string CelHairScatter = "_CelHairScatter";
        public const string CelHairKey = "_CelHairKey";
        public const string CelHairBounce = "_CelHairBounce";
        public const string CelHairEdge = "_CelHairEdge";
        public const string CelHairRecess = "_CelHairRecess";
        public const string CelHairOverlap = "_CelHairOverlap";
        public const string CelHairRoot = "_CelHairRoot";
        public const string CelClothFilter = "_CelClothFilter";
        public const string CelClothDark = "_CelClothDark";
        public const string CelClothPale = "_CelClothPale";
        public const string CelFrill = "_CelFrill";
        public const string CelClothFold = "_CelClothFold";
        public const string CelClothSeam = "_CelClothSeam";
        public const string CelClothEdge = "_CelClothEdge";
        public const string CelSheerProtect = "_CelSheerProtect";
        public const string CelSock = "_CelSock";
        public const string CelSockDark = "_CelSockDark";
        public const string CelSockLeg = "_CelSockLeg";
        public const string CelFaceDetails = "_CelFaceDetails";
        public const string CelCloth = "_CelCloth";
        public const string CelHeadFrill = "_CelHeadFrill";
        public const string CelSkin = "_CelSkin";
        public const string ShadingShiftTex = "_ShadingShiftTex";
        public const string UvAnimMaskTex = "_UvAnimMaskTex";

        public const string ToonRampLitColor = "_ToonRampLitColor";
        public const string ToonRampDarkColor = "_ToonRampDarkColor";
        public const string AdditionalLightShade = "_AdditionalLightShade";
        public const string UseShadowRateToon = "_UseShadowRateToon";
        public const string ShadowRateToonV = "_ShadowRateToonV";
        public const string ShadowRateShift = "_ShadowRateShift";
        public const string ShadeStrength = "_ShadeStrength";
        public const string UseToonRamp = "_UseToonRamp";
        public const string OutlineNearDistance = "_OutlineNearDistance";

        public const string HairShadowTex = "_HairShadowTex";
        public const string HairShadowStrength = "_HairShadowStrength";
        /// <summary>ワールド → (u, v, 深度) の行列の 1〜3 行目。行列は Properties に書けないので、Vector のプロパティ 3 つに分ける</summary>
        public const string HairShadowMatrixRow0 = "_HairShadowMatrixRow0";
        public const string HairShadowMatrixRow1 = "_HairShadowMatrixRow1";
        public const string HairShadowMatrixRow2 = "_HairShadowMatrixRow2";
        public const string HairShadowSoftness = "_HairShadowSoftness";
        public const string CrcReceiveShadows = "_CrcReceiveShadows";

        public const string FaceHalfShadow = "_FaceHalfShadow";
        public const string FaceHalfAngle = "_FaceHalfAngle";
        public const string FaceFullAngle = "_FaceFullAngle";
        public const string FaceHalfFadeWidth = "_FaceHalfFadeWidth";
        public const string FaceFullFadeWidth = "_FaceFullFadeWidth";
        public const string FaceHalfSoftness = "_FaceHalfSoftness";
        public const string FaceFrontAngle = "_FaceFrontAngle";
        public const string FaceFrontShadowStrength = "_FaceFrontShadowStrength";
        public const string FaceHalfCenter = "_FaceHalfCenter";
        public const string FaceHalfForward = "_FaceHalfForward";
        public const string FaceHalfUp = "_FaceHalfUp";

        public const string HairShadowCasterShaderName = "Hidden/CRC3D3/MToonHairShadowCaster";
        public const string HairFillShaderName = "Hidden/CRC3D3/MToonHairFill";
        public const string CasterTex = "_MToonHairShadowCasterTex";
        public const string CasterTexSt = "_MToonHairShadowCasterTex_ST";
        public const string CasterCutoff = "_MToonHairShadowCasterCutoff";
        public const string CasterAlpha = "_MToonHairShadowCasterAlpha";
        public const string CasterMatrix = "_MToonHairShadowCasterMatrix";

        public const string EyeShaderName = "COM3D2/MToonMaidEye";
        public const string HiddenShaderName = "Hidden/COM3D2/MToonMaidHidden";
        public const string EyeHiShaderName = "COM3D2/MToonMaidEyeHi";
        public const string EyeIrisRect = "_IrisRect";
        public const string EyeUpperShadow = "_UpperShadow";
        public const string EyeUpperShadowColor = "_UpperShadowColor";
        public const string EyeUpperShadowHeight = "_UpperShadowHeight";
        public const string EyeUpperShadowSoftness = "_UpperShadowSoftness";
        public const string EyeLowerGlow = "_LowerGlow";
        public const string EyeLowerGlowColor = "_LowerGlowColor";
        public const string EyeLowerGlowHeight = "_LowerGlowHeight";
        public const string EyeLowerGlowSoftness = "_LowerGlowSoftness";
        public const string EyeHighlightCount = "_HighlightCount";
        public const string EyeHighlightShape = "_HighlightShape";
        public const string EyeHighlightParams = "_HighlightParams";
        public const string EyeHighlightColor = "_HighlightColor";
        public const string EyeHighlightGlow = "_HighlightGlow";
        public const string EyeHighlightHsv = "_HighlightHsv";
        public const string EyeLidFollow = "_LidFollow";
        public const string EyeLidCenter = "_LidCenter";
        public const string EyeLidClose = "_LidClose";
        public const string EyeParallax = "_Parallax";
        public const string EyeGaze = "_EyeGaze";
        public const string EyeHighlightLightInfluence = "_HighlightLightInfluence";
        public const string EyeIrisLightInfluence = "_IrisLightInfluence";
        public const string EyeIrisLuster = "_IrisLuster";
        public const string EyeUseIrisHsv = "_UseIrisHsv";
        public const string EyeIrisTint = "_IrisTint";
        public const string EyeIrisShadowHsv = "_IrisShadowHsv";
        public const string EyeIrisReflectionHsv = "_IrisReflectionHsv";
        public const string LashInk = "_LashInk";
        public const string EyeHeadRight = "_HeadRight";
        public const string EyeHeadUp = "_HeadUp";

        public const string ScleraRect = "_ScleraRect";
        public const string ScleraColor = "_ScleraColor";
        public const string ScleraShadow = "_ScleraShadow";
        public const string ScleraShadowColor = "_ScleraShadowColor";
        public const string ScleraShadowHeight = "_ScleraShadowHeight";
        public const string ScleraShadowSoftness = "_ScleraShadowSoftness";
        public const string ScleraShadowBend = "_ScleraShadowBend";
        public const string ScleraShadowRoll = "_ScleraShadowRoll";
        public const string ScleraLidFollow = "_ScleraLidFollow";

        public const string SrcBlend = "_M_SrcBlend";
        public const string DstBlend = "_M_DstBlend";
        public const string ZWrite = "_M_ZWrite";
        public const string AlphaToMask = "_M_AlphaToMask";
        public const string CullMode = "_M_CullMode";

        public const string RenderTypeTag = "RenderType";

        public const string KeywordAlphaTest = "_ALPHATEST_ON";
        public const string KeywordAlphaBlend = "_ALPHABLEND_ON";
        public const string KeywordOutlineWorld = "_MTOON_OUTLINE_WORLD";
        public const string KeywordOutlineScreen = "_MTOON_OUTLINE_SCREEN";
        public const string KeywordParameterMap = "_MTOON_PARAMETERMAP";

        public const int AlphaModeOpaque = 0;
        public const int AlphaModeCutout = 1;
        public const int AlphaModeBlend = 2;
        public const int OutlineModeNone = 0;
        public const int OutlineModeWorld = 1;
        public const int OutlineModeScreen = 2;
    }
}


