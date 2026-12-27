using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    public sealed class MaterialConverter
    {
        public Shader MToonShader { get; }

        public MaterialConverter(Shader mtoonShader)
        {
            MToonShader = mtoonShader;
        }

        public static bool IsTarget(Material m, string slotCategory = null, float celTone = 0f)
        {
            return m != null && m.shader != null
                && ToonMaterialClassifier.IsTarget(CreateMaterialInfo(m, m.shaderKeywords), slotCategory, celTone);
        }

        public MaterialBackup Convert(Material m, PartGroup group, GroupSettings settings, string slotCategory = null)
        {
            var original = new MaterialProperties(m, m.shader);
            var backup = CaptureBackup(m, group, m.shaderKeywords);
            backup.slotCategory = slotCategory;
            backup.properties = new PropertyRestoreSet();
            backup.properties.Capture(original, original.OriginalNames);
            try
            {
                SwitchShader(m, backup, settings);
            }
            catch
            {
                RestoreUnchecked(m, backup);
                throw;
            }
            return backup;
        }

        public void Reconvert(Material m, MaterialBackup backup, GroupSettings settings)
        {
            var original = new MaterialProperties(m, m.shader);
            var next = CaptureBackup(m, backup.group,
                MToonRenderState.StripOwnKeywords(m.shaderKeywords, backup.keywords));
            next.slotCategory = backup.slotCategory;
            next.properties = backup.properties.Clone();
            next.properties.Recapture(original, original.OriginalNames);
            // 共有色をそのまま読み直す案は採らない。シェーダーだけ戻された場合に MToon の色を元の色として控えてしまう。
            next.rimColor = backup.rimColor;
            next.outlineColor = backup.outlineColor;
            try
            {
                SwitchShader(m, next, settings);
            }
            catch
            {
                RestoreUnchecked(m, next);
                throw;
            }
            backup.CopyFrom(next);
        }

        public void ApplyGroup(Material m, MaterialBackup backup, GroupSettings settings)
        {
            var flatHair = backup.group == PartGroup.Hair && backup.outlineFromTex && m.GetTexture(MToonProps.OutlineTex) != null;
            m.SetFloat(MToonProps.HairFlatness, flatHair ? Mathf.Clamp01(settings.hairFlatness) : 0f);
            var celTone = Mathf.Clamp01(settings.celTone);
            var cloth = PartGroupRules.UsesClothShading(backup.slotCategory) ? celTone : 0f;
            var skin = PartGroupRules.UsesSkinShading(backup.group, m.name) ? celTone : 0f;
            m.SetFloat(MToonProps.CelCloth, cloth);
            m.SetFloat(MToonProps.CelHeadFrill, backup.slotCategory == "accHead" ? cloth : 0f);
            m.SetFloat(MToonProps.CelSkin, skin);
            m.SetFloat(MToonProps.CelColorTone, Mathf.Clamp01(settings.celColorTone));
            m.SetFloat(MToonProps.CelIndoor, Mathf.Clamp01(settings.celIndoor));
            if (skin > 0f)
            {
                m.SetFloat(MToonProps.CelSkinFlat, Mathf.Clamp01(settings.celSkinFlat));
                m.SetFloat(MToonProps.CelSkinDetail, Mathf.Clamp01(settings.celSkinDetail));
                m.SetFloat(MToonProps.CelSkinEdge, Mathf.Clamp(settings.celSkinEdge, 0f, 2f));
                m.SetFloat(MToonProps.CelHandEdge, Mathf.Clamp(settings.celHandEdge, 0f, 2f));
                m.SetFloat(MToonProps.CelNail, Mathf.Clamp(settings.celNail, 0f, 2f));
                m.SetFloat(MToonProps.CelBlush, Mathf.Clamp(settings.celBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelShoulderBlush, Mathf.Clamp(settings.celShoulderBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelScapulaBlush, Mathf.Clamp(settings.celScapulaBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelUpperArmBlush, Mathf.Clamp(settings.celUpperArmBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelElbowBlush, Mathf.Clamp(settings.celElbowBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelForearmBlush, Mathf.Clamp(settings.celForearmBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelThighBlush, Mathf.Clamp(settings.celThighBlush, 0f, 2f));
                m.SetFloat(MToonProps.CelKneeBlush, Mathf.Clamp(settings.celKneeBlush, 0f, 2f));
            }
            if (cloth > 0f)
            {
                m.SetFloat(MToonProps.CelClothFilter, Mathf.Clamp01(settings.celClothFilter));
                m.SetFloat(MToonProps.CelClothDark, Mathf.Clamp01(settings.celClothDark));
                m.SetFloat(MToonProps.CelClothPale, Mathf.Clamp01(settings.celClothPale));
                m.SetFloat(MToonProps.CelFrill, Mathf.Clamp01(settings.celFrill));
                m.SetFloat(MToonProps.CelClothFold, Mathf.Clamp01(settings.celClothFold));
                m.SetFloat(MToonProps.CelClothSeam, Mathf.Clamp(settings.celClothSeam, 0f, 2f));
                m.SetFloat(MToonProps.CelClothEdge, Mathf.Clamp(settings.celClothEdge, 0f, 2f));
                m.SetFloat(MToonProps.CelSheerProtect, Mathf.Clamp01(settings.celSheerProtect));
                m.SetFloat(MToonProps.CelSock, backup.slotCategory == "stkg" ? 1f : 0f);
                m.SetFloat(MToonProps.CelSockDark, Mathf.Clamp01(settings.celSockDark));
                m.SetFloat(MToonProps.CelSockLeg, Mathf.Clamp01(settings.celSockLeg));
            }
            if (backup.group == PartGroup.Face)
            {
                m.SetFloat(MToonProps.CelNoseFlat, Mathf.Clamp01(settings.celNoseFlat));
                m.SetFloat(MToonProps.CelNoseTip, Mathf.Clamp01(settings.celNoseTip));
                m.SetFloat(MToonProps.CelFaceEdge, Mathf.Clamp(settings.celFaceEdge, 0f, 2f));
                m.SetFloat(MToonProps.CelFaceShadow, Mathf.Clamp01(settings.celFaceShadow));
            }
            if (backup.group == PartGroup.Hair)
            {
                m.SetFloat(MToonProps.CelHairTint, Mathf.Clamp01(settings.celHairTint));
                m.SetFloat(MToonProps.CelHairStroke, Mathf.Clamp(settings.celHairStroke, 0f, 2f));
                m.SetFloat(MToonProps.CelHairDetail, Mathf.Clamp(settings.celHairDetail, 0f, 2f));
                m.SetFloat(MToonProps.CelHairShine, Mathf.Clamp(settings.celHairShine, 0f, 2f));
                m.SetFloat(MToonProps.CelHairBrush, Mathf.Clamp01(settings.celHairBrush));
                m.SetFloat(MToonProps.CelHairScatter, Mathf.Clamp01(settings.celHairScatter));
                m.SetFloat(MToonProps.CelHairKey, Mathf.Clamp(settings.celHairKey, 0f, 2f));
                m.SetFloat(MToonProps.CelHairBounce, Mathf.Clamp(settings.celHairBounce, 0f, 2f));
                m.SetFloat(MToonProps.CelHairEdge, Mathf.Clamp(settings.celHairEdge, 0f, 2f));
                m.SetFloat(MToonProps.CelHairRecess, Mathf.Clamp(settings.celHairRecess, 0f, 2f));
                m.SetFloat(MToonProps.CelHairOverlap, Mathf.Clamp(settings.celHairOverlap, 0f, 2f));
                m.SetFloat(MToonProps.CelHairRoot, Mathf.Clamp(settings.celHairRoot, 0f, 2f));
                m.SetFloat(MToonProps.CelHairLineScale, Mathf.Lerp(1f, PartGroupRules.HairLineScale(backup.slotCategory), settings.celHairLine));
                m.SetFloat(MToonProps.CelBackHair, backup.slotCategory == "hairR" ? 1f : 0f);
                m.SetFloat(MToonProps.CelHairFade, Mathf.Clamp01(settings.celHairFade));
                var sideHair = backup.slotCategory == "hairF" || backup.slotCategory == "hairS" || backup.slotCategory == "hairS_2";
                m.SetFloat(MToonProps.CelSideHair, sideHair ? 1f : 0f);
                m.SetFloat(MToonProps.HiRateScale, flatHair && settings.hairFlatness > 0f && celTone > 0f ? 1.33f : 1f);
            }
            m.SetFloat(MToonProps.CelTone, celTone);
            var redness = Mathf.Clamp01(settings.celRedness);
            m.SetFloat(MToonProps.CelRedness, redness);
            m.SetFloat(MToonProps.CelFaceDetails, backup.group == PartGroup.Face && m.name == "crc2_face001_skin" ? celTone : 0f);
            m.SetFloat(MToonProps.FaceHalfShadow, FaceHalfShadowParams.Enabled(settings.faceHalfShadow, backup.group) ? 1f : 0f);
            m.SetFloat(MToonProps.FaceHalfAngle, FaceHalfShadowParams.HalfAngle(settings.faceHalfAngle));
            m.SetFloat(MToonProps.FaceFullAngle, FaceHalfShadowParams.FullAngle(settings.faceHalfAngle, settings.faceFullAngle));
            m.SetFloat(MToonProps.FaceHalfFadeWidth, FaceHalfShadowParams.HalfFadeWidth(settings.faceHalfAngle, settings.faceHalfFadeWidth));
            m.SetFloat(MToonProps.FaceFullFadeWidth, FaceHalfShadowParams.FullFadeWidth(settings.faceHalfAngle, settings.faceFullAngle, settings.faceHalfFadeWidth));
            m.SetFloat(MToonProps.FaceHalfSoftness, FaceHalfShadowParams.Softness(settings.faceHalfSoftness));
            m.SetFloat(MToonProps.FaceFrontAngle, FaceHalfShadowParams.FrontAngle(settings.faceFrontAngle));
            m.SetFloat(MToonProps.FaceFrontShadowStrength, FaceHalfShadowParams.FrontShadowStrength(settings.faceFrontShadowStrength));
            var material = new MaterialProperties(m, backup.shader);
            var properties = backup.properties;
            // 布や肌に描かれた陰影と照明の影が重なるのを抑える。
            var opaqueSock = backup.slotCategory == "stkg" && backup.alphaMode == MToonProps.AlphaModeOpaque;
            var clothShift = opaqueSock ? Mathf.Lerp(0.15f, 0.60f, settings.celSockOpaque) : 0.15f;
            var shift = (clothShift * cloth + 0.293f * skin) * Mathf.Clamp(settings.celShadowShift, 0f, 2f);
            properties.Write(material, MToonProps.ShadingShiftFactor, settings.shadingShift + shift);
            properties.Write(material, MToonProps.ShadingToonyFactor, settings.shadingToony * (1f - 0.065f * skin * Mathf.Clamp(settings.celSkinSoft, 0f, 2f)));
            var shadeStrength = ShadowRateParams.ClampShadeStrength(settings.shadeStrength);
            var fade = (0.22f * cloth + 0.213f * skin) * Mathf.Clamp(settings.celShadowFade, 0f, 2f);
            properties.Write(material, MToonProps.ShadeStrength, shadeStrength * (1f - fade));
            var shadeColor = ToColor(settings.shadeColor);
            var neutral = celTone * (1f - redness);
            var costume = backup.group == PartGroup.Costume;
            shadeColor.g += Mathf.Max(0f, shadeColor.r - shadeColor.g) * neutral * (costume ? 1f : 0.55f);
            if (costume)
                shadeColor.b += Mathf.Max(0f, shadeColor.r - shadeColor.b) * neutral;
            properties.Write(material, MToonProps.ShadeColor, shadeColor);
            properties.Write(material, MToonProps.ToonRampLitColor, Color.white);
            properties.Write(material, MToonProps.UseShadowRateToon, GameShadingRule.UseShadowRateToonValue(settings.useGameShadowRate));
            properties.Write(material, MToonProps.UseToonRamp, 0f);
            properties.Write(material, MToonProps.GiEqualization, settings.giEqualization);
            properties.Write(material, MToonProps.AdditionalLightShade, Mathf.Clamp01(settings.additionalLightShade));
            properties.Write(material, MToonProps.RimColor, settings.rimColorOverride ? ToColor(settings.rimColor) : backup.rimColor);
            properties.Write(material, MToonProps.RimFresnelPower, RimParams.FresnelPower(backup.rimPower, settings.rimFresnelPowerScale));
            properties.Write(material, MToonProps.RimLift, RimParams.Lift(backup.rimShift, settings.rimLiftOffset));
            properties.Write(material, MToonProps.RimLightingMix, settings.rimLightingMix);

            var outlineMode = OutlineParams.Mode(backup.hadOutline && settings.outlineEnabled);
            var outlineSource = OutlineParams.Source(backup.outlineFromTex, settings.outlineColorOverride);
            // 今のマテリアルの太さを読む案は採らない。MToon が書いた値を元の太さとして扱ってしまう。
            var hasCapturedGameWidth = properties.TryGetCaptured(MToonProps.OutlineWidth, out var capturedGameWidth)
                && capturedGameWidth is float;
            var useGameWidth = OutlineParams.UseGameWidth(settings.outlineUseGameWidth, hasCapturedGameWidth);
            properties.Write(material, MToonProps.CrcOutlineGameWidth, useGameWidth ? 1f : 0f);
            if (useGameWidth)
            {
                properties.Write(material, MToonProps.CrcOutlineWidth,
                    OutlineParams.GameWidth((float)capturedGameWidth, settings.outlineGameWidthScale));
            }
            properties.Write(material, MToonProps.OutlineWidthMode, outlineMode);
            var boost = (0.9f * cloth + 0.111f * skin) * Mathf.Clamp(settings.celOutlineBoost, 0f, 2f);
            properties.Write(material, MToonProps.OutlineWidth, settings.outlineWidth * (1f + boost));
            properties.Write(material, MToonProps.OutlineNearDistance, settings.outlineNearDistance);
            m.SetFloat(MToonProps.OutlineAccent, useGameWidth || !settings.outlineEnabled ? 0f : Mathf.Clamp01(settings.outlineAccent));
            properties.Write(material, MToonProps.OutlineLightingMix, settings.outlineLightingMix);
            properties.Write(material, MToonProps.UseOutlineTex, outlineSource == OutlineColorSource.Texture ? 1f : 0f);
            properties.Write(material, MToonProps.OutlineColor,
                outlineSource == OutlineColorSource.Override ? ToColor(settings.outlineColor) : backup.outlineColor);
            ApplyRenderState(m, material, backup, outlineMode);
        }

        /// <summary>MToon またはゲームのシェーダーなら書き換えた値を戻して true を返す。ほかのシェーダーでは何もせず false を返す。</summary>
        public bool Restore(Material m, MaterialBackup backup)
        {
            if (m.shader == MToonShader)
            {
                RestoreUnchecked(m, backup);
                return true;
            }
            // ゲームのシェーダーへ戻されたものを何もせず返すのは採らない。次の走査より先に OFF になると、プラグインが書いた値が残ったまま控えを失う
            if (IsGameShader(m.shader))
            {
                m.shaderKeywords = MToonRenderState.StripOwnKeywords(m.shaderKeywords, backup.keywords);
                m.SetOverrideTag(MToonProps.RenderTypeTag, backup.renderTypeOverride);
                backup.properties.RestoreUnchanged(new MaterialProperties(m, m.shader));
                return true;
            }
            return false;
        }

        private static bool IsGameShader(Shader shader)
        {
            return shader != null
                && (shader.name == MToonProps.GameShaderName || shader.name == MToonProps.GameOutlineShaderName);
        }

        private static MaterialBackup CaptureBackup(Material m, PartGroup group, string[] keywords)
        {
            var info = CreateMaterialInfo(m, keywords);
            var alphaMode = ToonMaterialClassifier.AlphaMode(info);
            return new MaterialBackup
            {
                shader = m.shader,
                renderQueue = m.renderQueue,
                keywords = keywords,
                group = group,
                hadOutline = ToonMaterialClassifier.HasOutline(info),
                outlineFromTex = ToonMaterialClassifier.UsesOutlineTex(info),
                alphaMode = alphaMode,
                cullSide = CullModeRule.Resolve(ReadFloat(m, "_Cull", float.NaN), alphaMode == MToonProps.AlphaModeCutout),
                rimColor = m.HasProperty(MToonProps.RimColor) ? m.GetColor(MToonProps.RimColor) : Color.black,
                rimPower = ReadFloat(m, MToonProps.GameRimPower, RimParams.DefaultPower),
                rimShift = ReadFloat(m, MToonProps.GameRimShift, RimParams.DefaultShift),
                outlineColor = m.HasProperty(MToonProps.OutlineColor) ? m.GetColor(MToonProps.OutlineColor) : Color.black,
                renderTypeOverride = "",
            };
        }

        private void SwitchShader(Material m, MaterialBackup backup, GroupSettings settings)
        {
            m.shader = MToonShader;
            // 前回の描画値を残す案は採らない。ゲームがシェーダーを戻した後の再変換で、古い影マップを読む。
            HairShadowRenderer.Clear(m);
            var material = new MaterialProperties(m, backup.shader);
            backup.properties.Write(material, MToonProps.AlphaMode, backup.alphaMode);
            backup.properties.Write(material, MToonProps.DoubleSided, backup.cullSide == CullSide.Off ? 1 : 0);
            // 影側のテクスチャを空のままにするのは採らない。MToon の既定は白なので、影側が白一色に光る
            // 今の値で空かを見るのは採らない。再変換ではプラグインが入れた _MainTex が残っていて、書かずに済ませると OFF で空へ戻らない
            if (!backup.properties.TryGetCaptured(MToonProps.ShadowTex, out var originalShadowTex) || originalShadowTex == null)
            {
                backup.properties.Write(material, MToonProps.ShadowTex, m.GetTexture(MToonProps.MainTex));
            }
            ApplyGroup(m, backup, settings);
            m.renderQueue = backup.renderQueue;
        }

        private static GameMaterialInfo CreateMaterialInfo(Material m, string[] keywords)
        {
            return new GameMaterialInfo(m.shader.name, m.name, keywords,
                ReadFloat(m, MToonProps.GameSrcBlend, -1f), ReadFloat(m, MToonProps.GameZWrite, -1f), m.renderQueue,
                ReadFloat(m, MToonProps.GameDstBlend, -1f));
        }

        private static void ApplyRenderState(Material m, MaterialProperties material, MaterialBackup backup, int outlineMode)
        {
            var hasParameterMap = m.GetTexture(MToonProps.ShadingShiftTex) != null
                || m.GetTexture(MToonProps.OutlineWidthTex) != null
                || m.GetTexture(MToonProps.UvAnimMaskTex) != null;
            var state = MToonRenderState.Resolve(backup.alphaMode, backup.cullSide, outlineMode, hasParameterMap);
            backup.properties.Write(material, MToonProps.SrcBlend, state.srcBlend);
            backup.properties.Write(material, MToonProps.DstBlend, state.dstBlend);
            backup.properties.Write(material, MToonProps.ZWrite, state.zWrite);
            backup.properties.Write(material, MToonProps.AlphaToMask, state.alphaToMask);
            backup.properties.Write(material, MToonProps.CullMode, state.cullMode);
            foreach (var keyword in state.enabledKeywords)
            {
                m.EnableKeyword(keyword);
            }
            foreach (var keyword in state.disabledKeywords)
            {
                m.DisableKeyword(keyword);
            }
            m.SetOverrideTag(MToonProps.RenderTypeTag, state.renderType);
        }

        private static void RestoreUnchecked(Material m, MaterialBackup backup)
        {
            var keywords = MToonRenderState.StripOwnKeywords(m.shaderKeywords, backup.keywords);
            m.shader = backup.shader;
            m.shaderKeywords = keywords;
            m.SetOverrideTag(MToonProps.RenderTypeTag, backup.renderTypeOverride);
            backup.properties.Restore(new MaterialProperties(m, backup.shader));
            m.renderQueue = backup.renderQueue;
        }

        private static float ReadFloat(Material m, string name, float fallback)
        {
            return m.HasProperty(name) ? m.GetFloat(name) : fallback;
        }

        private static Color ToColor(ColorData color)
        {
            return new Color(color.r, color.g, color.b, color.a);
        }
    }
}
