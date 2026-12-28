// UniVRM (https://github.com/vrm-c/UniVRM) の VRM10/MToon10 を改変 (MIT License)。COM3D2.5 版 MToonMaid の改変を CRC 3D 3 (URP) へ移した
// - _ShadeTex をゲームの Toony シェーダーと同じ _ShadowTex へ改名
// - Toony の _ToonRamp の光側の色を掛ける _ToonRampLitColor を追加
// - Toony の髪のハイライト (天使の輪: _HiTex / _HiRate / _HiPow、倍率 _HiRateScale) を追加
// - 追加ライトの減衰を、光側は減衰だけ・影側は _AdditionalLightShade 倍の平らな明るさに変更
// - プラグインが前髪だけを投影した深度 (_HairShadowTex / _HairShadowMatrixRow0〜2 / _HairShadowStrength) で、仕上がった色にゲームの _ShadowColor で前髪の影を掛ける (屋内の独自の影と同じ掛け方)。_HairShadowStrength が 1 より上の分は、前髪の影の中だけ _ShadowColor をもう一度掛けて濃くする
// - _UseOutlineTex が 1 のとき、輪郭の色を _OutlineColor ではなくゲームの線用テクスチャ (_OutlineTex) から取る
// - _UseShadowRateToon が 1 のとき、ForwardBase の陰影をゲームの _ShadowRateToon (Toony と同じ N·L の座標) で決める
// - _UseToonRamp が 1 のとき、ゲームの _ToonRamp を _ShadowRateToon と同じ座標で読み、主光源の分とリムに掛ける。環境光にはランプの光側の色を掛けない
// - _FlatShadowRamp が 1 のとき、主光源の影側ではランプを最も暗い色 (_ToonRampDarkColor) 一色にする (影の中に N·L のグラデーションを出さない)
// - _FaceHalfShadow が 1 で頭の向き (_FaceHalfForward) が入っている間、顔の正面では N·L の陰影を外し、主光源の水平の角度で「影なし → 光と反対側の半面 → 全面」と切り替える影を、仕上がった色に _ShadowColor で掛ける。法線が顔の正面から _FaceFrontAngle より外れた面 (顎の下・耳など) は N·L の影へつなぐ。正面の範囲の半面・全面の影の濃さは _FaceFrontShadowStrength で決める
// - _ShadeStrength で ForwardBase の陰影 (落ち影・ランプの暗さを含む) を光側へ寄せる。1 より上は影側の色を光側から遠ざけて濃くする。_UseShadowRateToon が 1 の間も、ゲームの式の陰影の係数 (ランプ・落ち影・屋内の独自の影・前髪と半面の影・輪郭線) を同じく 1 へ寄せる・1 から遠ざける
// - ワールド基準の輪郭の幅に min(ビュー深度, _OutlineNearDistance) を掛け、近くでは画面上の太さを頭打ちにする (ゲームの Toony の線と同じ)
// - ワールド基準の輪郭の幅に、正規化しない法線を逆転置行列で写した長さを掛ける (ゲームの Toony の線と同じく、スキンメッシュはボーンのスケールで太く、MeshRenderer は拡大で細くなる)
// - _ScleraRect の内側 (口のアトラスの白目) は、テクスチャの代わりに白目の色へ _ScleraShadow* の影を重ねた色で描く (光側・影側とも)

Shader "CRC3D3/MToon10"
{
    Properties
    {
        
        _AlphaMode ("alphaMode", Int) = 0
        _TransparentWithZWrite ("mtoon.transparentWithZWrite", Int) = 0
        _Cutoff ("alphaCutoff", Range(0, 1)) = 0.5 
        _RenderQueueOffset ("mtoon.renderQueueOffsetNumber", Int) = 0
        _DoubleSided ("doubleSided", Int) = 0

        
        _Color ("pbrMetallicRoughness.baseColorFactor", Color) = (1, 1, 1, 1) 
        _MainTex ("pbrMetallicRoughness.baseColorTexture", 2D) = "white" {} 
        _ShadeColor ("mtoon.shadeColorFactor", Color) = (1, 1, 1, 1)
        _ShadowTex ("mtoon.shadeMultiplyTexture", 2D) = "white" {}
        
        _ToonRamp ("Toon Ramp", 2D) = "white" {}
        
        _UseToonRamp ("Use Toon Ramp", Float) = 0
        
        _ToonRampLitColor ("ToonRamp Lit Color", Color) = (1, 1, 1, 1)
        
        _ToonRampDarkColor ("ToonRamp Dark Color", Color) = (1, 1, 1, 1)
        
        _FlatShadowRamp ("Flat Shadow Ramp", Float) = 0
        
        _HiTex ("Highlight Texture", 2D) = "black" {}
        _HiRate ("Highlight Rate", Float) = 0
        _HiPow ("Highlight Power", Float) = 0.001
        _HiRateScale ("Highlight Rate Scale", Float) = 1
        [Normal] _BumpMap ("normalTexture", 2D) = "bump" {} 
        _BumpScale ("normalTexture.scale", Float) = 1.0 
        _ShadingShiftFactor ("mtoon.shadingShiftFactor", Range(-1, 1)) = -0.05
        _ShadingShiftTex ("mtoon.shadingShiftTexture", 2D) = "black" {} 
        _ShadingShiftTexScale ("mtoon.shadingShiftTexture.scale", Float) = 1
        _ShadingToonyFactor ("mtoon.shadingToonyFactor", Range(0, 1)) = 0.95
        
        _ShadowRateToon ("Shadow Rate Toon", 2D) = "white" {}
        
        _UseShadowRateToon ("Use Shadow Rate Toon", Float) = 0
        _ShadowRateToonV ("Shadow Rate Toon V", Float) = -1
        _ShadowRateShift ("Shadow Rate Shift", Range(-1, 1)) = 0
        
        _ShadeStrength ("Shade Strength", Range(0, 2)) = 1
        _HairFlatness ("Hair Flatness", Range(0, 1)) = 0
        [HideInInspector] _CelHairLineScale ("Cel Hair Line Scale", Float) = 1
        [HideInInspector] _CelBackHair ("Cel Back Hair", Float) = 0
        [HideInInspector] _CelHairFade ("Cel Hair Fade", Float) = 0
        [HideInInspector] _CelSideHair ("Cel Side Hair", Float) = 0
        _CelTone ("Cel Tone", Range(0, 1)) = 0
        _CelRedness ("Cel Redness", Range(0, 1)) = 1
        [HideInInspector] _CelColorTone ("Cel ColorTone", Float) = 1
        [HideInInspector] _CelIndoor ("Cel Indoor", Float) = 1
        [HideInInspector] _CelSkinFlat ("Cel SkinFlat", Float) = 1
        [HideInInspector] _CelSkinDetail ("Cel SkinDetail", Float) = 1
        [HideInInspector] _CelSkinEdge ("Cel SkinEdge", Float) = 1
        [HideInInspector] _CelHandEdge ("Cel HandEdge", Float) = 1
        [HideInInspector] _CelNail ("Cel Nail", Float) = 1
        [HideInInspector] _CelBlush ("Cel Blush", Float) = 1
        [HideInInspector] _CelShoulderBlush ("Cel ShoulderBlush", Float) = 1
        [HideInInspector] _CelScapulaBlush ("Cel ScapulaBlush", Float) = 1
        [HideInInspector] _CelUpperArmBlush ("Cel UpperArmBlush", Float) = 1
        [HideInInspector] _CelElbowBlush ("Cel ElbowBlush", Float) = 1
        [HideInInspector] _CelForearmBlush ("Cel ForearmBlush", Float) = 1
        [HideInInspector] _CelThighBlush ("Cel ThighBlush", Float) = 1
        [HideInInspector] _CelKneeBlush ("Cel KneeBlush", Float) = 1
        [HideInInspector] _CelNoseFlat ("Cel NoseFlat", Float) = 1
        [HideInInspector] _CelNoseTip ("Cel NoseTip", Float) = 1
        [HideInInspector] _CelFaceEdge ("Cel FaceEdge", Float) = 1
        [HideInInspector] _CelFaceShadow ("Cel FaceShadow", Float) = 1
        [HideInInspector] _CelHairTint ("Cel HairTint", Float) = 1
        [HideInInspector] _CelHairStroke ("Cel HairStroke", Float) = 1
        [HideInInspector] _CelHairDetail ("Cel HairDetail", Float) = 1
        [HideInInspector] _CelHairShine ("Cel HairShine", Float) = 1
        [HideInInspector] _CelHairBrush ("Cel HairBrush", Float) = 1
        [HideInInspector] _CelHairKey ("Cel HairKey", Float) = 1
        [HideInInspector] _CelHairBounce ("Cel HairBounce", Float) = 1
        [HideInInspector] _CelHairEdge ("Cel HairEdge", Float) = 1
        [HideInInspector] _CelHairScatter ("Cel HairScatter", Float) = 1
        [HideInInspector] _CelHairRecess ("Cel HairRecess", Float) = 1
        [HideInInspector] _CelHairOverlap ("Cel HairOverlap", Float) = 1
        [HideInInspector] _CelHairRoot ("Cel HairRoot", Float) = 1
        [HideInInspector] _CelHairMarkSpacing ("Cel HairMarkSpacing", Float) = 0.003
        [HideInInspector] _CelClothFilter ("Cel ClothFilter", Float) = 1
        [HideInInspector] _CelClothDark ("Cel ClothDark", Float) = 1
        [HideInInspector] _CelClothPale ("Cel ClothPale", Float) = 1
        [HideInInspector] _CelFrill ("Cel Frill", Float) = 1
        [HideInInspector] _CelClothFold ("Cel ClothFold", Float) = 1
        [HideInInspector] _CelClothSeam ("Cel ClothSeam", Float) = 1
        [HideInInspector] _CelClothEdge ("Cel ClothEdge", Float) = 1
        [HideInInspector] _CelSheerProtect ("Cel SheerProtect", Float) = 1
        [HideInInspector] _CelSock ("Cel Sock", Float) = 0
        [HideInInspector] _CelSockDark ("Cel SockDark", Float) = 1
        [HideInInspector] _CelSockLeg ("Cel SockLeg", Float) = 1
        [HideInInspector] _CelFaceDetails ("Cel Face Details", Float) = 0
        [HideInInspector] _CelCloth ("Cel Cloth", Float) = 0
        [HideInInspector] _CelHeadFrill ("Cel Head Frill", Float) = 0
        [HideInInspector] _CelSkin ("Cel Skin", Float) = 0
        _OutlineAccent ("Outline Accent", Range(0, 1)) = 0
        
        _ScleraRect ("Sclera Rect", Vector) = (0, 0, 0, 0)
        _ScleraColor ("Sclera Color", Color) = (1, 1, 1, 0)
        _ScleraShadow ("Sclera Shadow", Range(0, 1)) = 0
        _ScleraShadowColor ("Sclera Shadow Color", Color) = (0.878, 0.827, 0.788, 1)
        _ScleraShadowHeight ("Sclera Shadow Height", Range(0, 1)) = 0.5
        _ScleraShadowSoftness ("Sclera Shadow Softness", Range(0, 1)) = 0.15
        _ScleraShadowBend ("Sclera Shadow Bend", Range(0, 1)) = 0.2
        _ScleraShadowRoll ("Sclera Shadow Roll", Range(-1, 1)) = 0
        _ScleraLidFollow ("Sclera Lid Follow", Range(0, 1)) = 0.2
        _LidClose ("Lid Close", Range(0, 1)) = 0

        
        _GiEqualization ("mtoon.giEqualizationFactor", Range(0, 1)) = 0.9
        
        _AdditionalLightShade ("Additional Light Shade", Range(0, 1)) = 1
        
        _HairShadowTex ("Hair Shadow Depth", 2D) = "white" {}
        _HairShadowMatrixRow0 ("Hair Shadow Matrix Row 0", Vector) = (0, 0, 0, 0)
        _HairShadowMatrixRow1 ("Hair Shadow Matrix Row 1", Vector) = (0, 0, 0, 0)
        _HairShadowMatrixRow2 ("Hair Shadow Matrix Row 2", Vector) = (0, 0, 0, 0)
        _HairShadowStrength ("Hair Shadow Strength", Range(0, 2)) = 0
        _HairShadowSoftness ("Hair Shadow Softness (texels)", Range(0, 3)) = 1
        _CrcReceiveShadows ("Receive Shadows (URP + Indoor)", Float) = 1
        
        _FaceHalfShadow ("Face Half Shadow", Float) = 0
        _FaceHalfAngle ("Face Half Angle (rad)", Float) = 1.3962634
        _FaceFullAngle ("Face Full Angle (rad)", Float) = 1.9198622
        _FaceHalfFadeWidth ("Face Half Fade Width (rad)", Float) = 0.8726646
        _FaceFullFadeWidth ("Face Full Fade Width (rad)", Float) = 0.8726646
        _FaceHalfSoftness ("Face Half Softness (m)", Float) = 0.005
        _FaceFrontAngle ("Face Front Angle (rad)", Float) = 1.0471976
        _FaceFrontShadowStrength ("Face Front Shadow Strength", Float) = 1
        
        _FaceHalfCenter ("Face Half Center", Vector) = (0, 0, 0, 0)
        _FaceHalfForward ("Face Half Forward", Vector) = (0, 0, 0, 0)
        _FaceHalfUp ("Face Half Up", Vector) = (0, 0, 0, 0)

        
        [HDR] _EmissionColor ("emissiveFactor", Color) = (0, 0, 0, 1) 
        _EmissionMap ("emissiveTexture", 2D) = "white" {} 

        
        _MatcapColor ("mtoon.matcapFactor", Color) = (0, 0, 0, 1) 
        _MatcapTex ("mtoon.matcapTexture", 2D) = "black" {}
        _RimColor ("mtoon.parametricRimColorFactor", Color) = (0, 0, 0, 1)
        _RimFresnelPower ("mtoon.parametricRimFresnelPowerFactor", Range(0, 100)) = 5.0
        _RimLift ("mtoon.parametricRimLiftFactor", Range(0, 1)) = 0
        _RimTex ("mtoon.rimMultiplyTexture", 2D) = "white" {}
        _RimLightingMix ("mtoon.rimLightingMixFactor", Range(0, 1)) = 1

        
        _OutlineWidthMode ("mtoon.outlineWidthMode", Int) = 0
        [PowerSlider(2.2)] _OutlineWidth ("mtoon.outlineWidthFactor", Range(0, 0.05)) = 0
        _OutlineWidthTex ("mtoon.outlineWidthMultiplyTexture", 2D) = "white" {} 
        _OutlineColor ("mtoon.outlineColorFactor", Color) = (0, 0, 0, 1)
        
        _OutlineTex ("Outline Texture", 2D) = "white" {}
        [HideInInspector] _CelHairFillTex ("Cel HairFillTex", 2D) = "white" {}
        [HideInInspector] _CelHairPaintTex ("Cel HairPaintTex", 2D) = "white" {}
        _UseOutlineTex ("Use Outline Texture", Float) = 0
        _OutlineLightingMix ("mtoon.outlineLightingMixFactor", Range(0, 1)) = 1
        
        _OutlineNearDistance ("Outline Near Distance", Float) = 0.7

        
        _UvAnimMaskTex ("mtoon.uvAnimationMaskTexture", 2D) = "white" {} 
        _UvAnimScrollXSpeed ("mtoon.uvAnimationScrollXSpeedFactor", Float) = 0
        _UvAnimScrollYSpeed ("mtoon.uvAnimationScrollYSpeedFactor", Float) = 0
        _UvAnimRotationSpeed ("mtoon.uvAnimationRotationSpeedFactor", Float) = 0

        
        _M_CullMode ("_CullMode", Float) = 2.0
        _M_SrcBlend ("_SrcBlend", Float) = 1.0
        _M_DstBlend ("_DstBlend", Float) = 0.0
        _M_ZWrite ("_ZWrite", Float) = 1.0
        _M_AlphaToMask ("_AlphaToMask", Float) = 0.0

        
        _M_DebugMode ("_DebugMode", Float) = 0.0

        
        _M_EditMode ("_EditMode", Float) = 0.0
            // 照明に使わないプロパティの宣言を省く案は採らない。CharacterMaterialSet.Bind が HasProperty で対象を選ぶため、変換したマテリアルが外される
            _IndoorMainLightDayColor ("室内照明 Main Day", Color) = (1,1,1,1)
        _IndoorMainLightNightColor ("室内照明 Main Night", Color) = (1,1,1,1)
        _IndoorMainLightSunriseColor ("室内照明 Main Sunrise", Color) = (1,1,1,1)
        _IndoorMainLightSunsetColor ("室内照明 Main Sunset", Color) = (1,1,1,1)
        _IndoorAmbientLightDayColor ("室内照明 Ambient Day", Color) = (1,1,1,1)
        _IndoorAmbientLightNightColor ("室内照明 Ambient Night", Color) = (1,1,1,1)
        _IndoorAmbientLightSunriseColor ("室内照明 Ambient Sunrise", Color) = (1,1,1,1)
        _IndoorAmbientLightSunsetColor ("室内照明 Ambient Sunset", Color) = (1,1,1,1)
        _IndoorLightingIntensity ("IndoorLightingIntensity", Float) = 0
        _OutdoorLightingIntensity ("OutdoorLightingIntensity", Float) = 0
        _VolumeGIBlend ("VolumeGIBlend", Float) = 0
        _VolumePairBlend ("VolumePairBlend", Float) = 0
        _VolumeA0 ("照明ボリューム A", 3D) = "" {}
        _VolumeAMatrix0 ("A Matrix0", Vector) = (0,0,0,0)
        _VolumeAMatrix1 ("A Matrix1", Vector) = (0,0,0,0)
        _VolumeAMatrix2 ("A Matrix2", Vector) = (0,0,0,0)
        _VolumeAInvSize ("A InvSize", Vector) = (0,0,0,0)
        _VolumeB0 ("照明ボリューム B", 3D) = "" {}
        _VolumeBMatrix0 ("B Matrix0", Vector) = (0,0,0,0)
        _VolumeBMatrix1 ("B Matrix1", Vector) = (0,0,0,0)
        _VolumeBMatrix2 ("B Matrix2", Vector) = (0,0,0,0)
        _VolumeBInvSize ("B InvSize", Vector) = (0,0,0,0)
        // 顔の重ね描きのプロパティを省く案は採らない。FaceOverdrawController が HasProperty("_UseFaceOverdraw") で髪を選ぶため、MToon にした髪が重ね描きから外れる
        _UseFaceOverdraw ("Use Face Overdraw", Float) = 0
        _FaceOverdrawCompositeEnabled ("Face Overdraw Composite Enabled", Float) = 1
        _FaceOverdrawID ("Face Overdraw ID", Float) = 0
        _FaceOverdrawHairAlpha ("Face Overdraw Hair Alpha", Float) = 0.42
        _FaceOverdrawEyeRevealRight ("Face Overdraw Eye R Scale", Range(0, 12)) = 0
        _FaceOverdrawEyeRevealLeft ("Face Overdraw Eye L Scale", Range(0, 12)) = 0
        _FaceOverdrawBrowRevealRight ("Face Overdraw Brow R Scale", Range(0, 12)) = 0
        _FaceOverdrawBrowRevealLeft ("Face Overdraw Brow L Scale", Range(0, 12)) = 0
        _FaceOverdrawBoundsCenter ("Face Overdraw Bounds Center", Vector) = (0,0,0,0)
        _FaceOverdrawBoundsExtent ("Face Overdraw Bounds Extent", Vector) = (1,1,1,0)
        _FaceEyeOcclusionTest ("Face Eye Occlusion Test", Float) = 0
        _OwnerCoverageCutoff ("Owner Coverage Cutoff", Float) = 0.2
        _OwnerNoneEps ("Owner None Eps", Float) = 0.002
        _OwnerSameEps ("Owner Same Eps", Float) = 0.0015
        _HairEyeDepthBiasAbs ("Hair Eye Depth Bias Abs", Float) = 0.005
        _HairEyeDepthBiasRel ("Hair Eye Depth Bias Rel", Float) = 0.002
        _FaceOverdrawOccluder ("Face Overdraw Occluder", Float) = 0
        _UVRotAngle ("UV Rot Angle", Float) = 0
        _UVScrollSpeed ("UV Scroll Speed", Vector) = (0,0,0,0)
        _UVScrollEnable ("UV Scroll Enable", Float) = 0
        _NyurinTex ("Nyurin Tex", 2D) = "white" {}
        _NyurinAlpha ("Nyurin Alpha", Float) = 1
        _ChikubiTex ("Chikubi Tex", 2D) = "white" {}
        _ChikubiAlpha ("Chikubi Alpha", Float) = 1
        _HarayureTex ("Harayure Tex", 2D) = "black" {}
        _VtxOffset ("Vtx Offset", Vector) = (0,0,0,0)
        _VtxWave ("Vtx Wave", Vector) = (0,0,0,0)
        _VtxOffsetUV ("Vtx Offset UV", Vector) = (0,0,0,0)
        _HaraCenterUV ("Hara Center UV", Vector) = (0,0,0,0)
        _ShadowColor ("Shadow Color", Color) = (1,1,1,1)
        _ShadowToonBlend ("Shadow Toon Blend", Range(0, 1)) = 0.35
        _RimMaskMap ("Rim Mask Map", 2D) = "white" {}
        _CrcOutlineGameWidth ("Crc Outline Game Width", Float) = 0
        _CrcOutlineWidth ("Crc Outline Width", Float) = 0
        _OutlineWidthSampler ("Outline Width Sampler", 2D) = "white" {}
        _UseOutlineNormalUV ("Use Outline Normal UV", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            Cull [_M_CullMode]
            Blend [_M_SrcBlend] [_M_DstBlend]
            ZWrite [_M_ZWrite]
            AlphaToMask [_M_AlphaToMask]
            
            HLSLPROGRAM
            #pragma target 4.5
            // multi_compile で受ける案は採らない。ゲームが実行中に付け外しするキーワードごとに変種が倍になる
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma dynamic_branch_local _USE_TOON_RAMP_TEX
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ FOG_LINEAR
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _ALPHATEST_ON _ALPHABLEND_ON
            #pragma multi_compile _ _NORMALMAP
            #pragma multi_compile _ _MTOON_EMISSIVEMAP
            #pragma multi_compile _ _MTOON_RIMMAP
            #pragma multi_compile _ _MTOON_PARAMETERMAP
            
            #define MTOON_URP
            #pragma vertex MToonVertex
            #pragma fragment MToonFragment
            #include "vrmc_materials_mtoon_forward_vertex.hlsl"
            #include "vrmc_materials_mtoon_forward_fragment.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="Outline" }
            Cull Front
            Blend [_M_SrcBlend] [_M_DstBlend]
            ZWrite [_M_ZWrite]
            AlphaToMask [_M_AlphaToMask]
            Offset 1, 1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma dynamic_branch_local _USE_TOON_RAMP_TEX
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ FOG_LINEAR
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _ALPHATEST_ON _ALPHABLEND_ON
            #pragma multi_compile _ _NORMALMAP
            #pragma multi_compile _ _MTOON_EMISSIVEMAP
            #pragma multi_compile _ _MTOON_RIMMAP
            #pragma multi_compile _ _MTOON_PARAMETERMAP
            #pragma multi_compile _ _MTOON_OUTLINE_WORLD _MTOON_OUTLINE_SCREEN
            #define MTOON_PASS_OUTLINE
            #define MTOON_URP
            #pragma vertex MToonVertex
            #pragma fragment MToonFragment
            #include "vrmc_materials_mtoon_forward_vertex.hlsl"
            #include "vrmc_materials_mtoon_forward_fragment.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            Cull [_M_CullMode]
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _ALPHATEST_ON _ALPHABLEND_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            
            #define MTOON_URP
            #define CRC_SHADOW
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonDepthFragment
            #include "crc_mtoon_depth.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull [_M_CullMode]
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _ALPHATEST_ON _ALPHABLEND_ON
            
            
            #define MTOON_URP
            #define CRC_DEPTH
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonDepthFragment
            #include "crc_mtoon_depth.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "HairOwnerMask"
            Tags { "LightMode"="HairOwnerMask" }
            Cull [_M_CullMode]
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma multi_compile_instancing
            #define MTOON_URP
            #define CRC_HAIR_OWNER
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonHairOwnerFragment
            #include "crc_mtoon_depth.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            Cull [_M_CullMode]
            ZWrite On
            ZTest LEqual
            
            HLSLPROGRAM
            #pragma target 3.5
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _ALPHATEST_ON _ALPHABLEND_ON
            
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MTOON_URP
            #define CRC_NORMALS
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonDepthFragment
            #include "crc_mtoon_depth.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "CrcHairSilhouette"
            Tags { "LightMode"="CrcHairSilhouette" }
            Cull [_M_CullMode]
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma dynamic_branch_local _USE_HARAYURE
            #pragma dynamic_branch_local USE_NYURIN
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _ALPHATEST_ON _ALPHABLEND_ON
            #define MTOON_URP
            #define CRC_DEPTH
            #pragma vertex MToonDepthVertex
            #pragma fragment CrcHairSilhouetteFragment
            #include "crc_mtoon_depth.hlsl"

            float _CrcHairPart;

            half CrcHairSilhouetteFragment(DepthVaryings input) : SV_Target
            {
                MToonDepthFragment(input);
                // 0 は背景、1 はその他、2 は頭飾り、3〜254 は髪、255 は服。
                if (_CelCloth > 0 && _CrcHairPart != 2)
                    return CrcCel_ClothId / 255.0;
                return (_CrcHairPart == 2 || _HairFlatness > 0 ? _CrcHairPart : 1.0) / 255.0;
            }
            ENDHLSL
        }
    }
}
