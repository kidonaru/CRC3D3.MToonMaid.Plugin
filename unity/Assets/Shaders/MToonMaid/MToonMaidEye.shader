Shader "COM3D2/MToonMaidEye"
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
        // 瞳の光沢。既定は EyeSettings と揃える (プラグインが毎回値を入れる)
        _IrisRect ("Iris Rect", Vector) = (0, 0, 1, 1)
        _UpperShadow ("Upper Shadow", Range(0, 1)) = 0.75
        _UpperShadowColor ("Upper Shadow Color", Color) = (0.251, 0.188, 0.416, 1)
        _UpperShadowHeight ("Upper Shadow Height", Range(0, 1)) = 0.5
        _UpperShadowSoftness ("Upper Shadow Softness", Range(0, 1)) = 0.6
        _LowerGlow ("Lower Glow", Range(0, 1)) = 0.55
        _LowerGlowColor ("Lower Glow Color", Color) = (0.780, 0.839, 1, 1)
        _LowerGlowHeight ("Lower Glow Height", Range(0, 1)) = 0.5
        _LowerGlowSoftness ("Lower Glow Softness", Range(0, 1)) = 0.7
        _LidFollow ("Lid Follow", Range(0, 1)) = 0.5
        _LidCenter ("Lid Center", Range(-0.5, 0.5)) = 0
        _HighlightCount ("Highlight Count", Float) = 0
        _HighlightLightInfluence ("Highlight Light Influence", Range(0, 1)) = 1
        _IrisLightInfluence ("Iris Light Influence", Range(0, 1)) = 1
        _IrisLuster ("Iris Luster", Range(0, 1)) = 0
        _UseIrisHsv ("Use Iris HSV", Float) = 0
        _IrisTint ("Iris Tint", Vector) = (0, 0, 0, 0)
        _IrisShadowHsv ("Iris Shadow HSV", Vector) = (0, 0, 0, 1)
        _IrisReflectionHsv ("Iris Reflection HSV", Vector) = (0, 0, 0, 1)
        _Parallax ("Parallax", Range(-1, 1)) = 0.3
        _EyeGaze ("Eye Gaze (world)", Vector) = (0, 0, 0, 0)
        _HeadRight ("Head Right (world)", Vector) = (0, 0, 0, 0)
        _HeadUp ("Head Up (world)", Vector) = (0, 0, 0, 0)
        _RimPower ("Game Rim Power", Float) = 1
        _RimShift ("Game Rim Shift", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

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
            #define MTOON_URP
            #pragma vertex MToonVertex
            #pragma fragment MToonEyeFragment
            #include "../MToon10/vrmc_materials_mtoon_forward_vertex.hlsl"
            #include "../MToon10/crc_eye_fragment.hlsl"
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
            #pragma multi_compile _ _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            
            #define MTOON_URP
            #define CRC_SHADOW
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonDepthFragment
            #include "../MToon10/crc_mtoon_depth.hlsl"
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
            #pragma multi_compile _ _ALPHATEST_ON
            
            
            #define MTOON_URP
            #define CRC_DEPTH
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonDepthFragment
            #include "../MToon10/crc_mtoon_depth.hlsl"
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
            #include "../MToon10/crc_mtoon_depth.hlsl"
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
            #pragma multi_compile _ _ALPHATEST_ON
            
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #define MTOON_URP
            #define CRC_NORMALS
            #pragma vertex MToonDepthVertex
            #pragma fragment MToonDepthFragment
            #include "../MToon10/crc_mtoon_depth.hlsl"
            ENDHLSL
        }
    }
}
