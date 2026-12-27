using System;
using System.Collections.Generic;
using System.IO;
using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class BundledPresetTests
    {
        private static string AssetsDir => Path.Combine(AppContext.BaseDirectory, "MToonMaid");

        [Fact]
        public void 移植元のプリセットを読める()
        {
            var warnings = new List<string>();
            var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", warnings.Add);
            store.Refresh();
            Assert.Contains("デフォルト", store.Names);
            Assert.NotNull(store.Load("デフォルト"));
            Assert.Empty(warnings);
        }

        [Fact]
        public void アニメのプリセットで髪だけをベタ塗りにして既存プリセットで元に戻せる()
        {
            var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", Assert.Fail);
            store.Refresh();
            var settings = new MaidSettings();
            settings.ApplyPreset(store.Load("2Dアニメ"));
            var hair = settings.Resolve(PartGroup.Hair);
            Assert.Equal(1f, hair.hairFlatness);
            Assert.Equal(0.96f, hair.celTone);
            Assert.Equal(1f, hair.celHairShine);
            Assert.Equal(1f, hair.celHairBrush);
            Assert.Equal(0f, hair.celHairFade);
            Assert.Equal(0.5f, hair.celHairKey, 5);
            Assert.Equal(1f, hair.celHairBounce, 5);
            Assert.Equal(1f, settings.Resolve(PartGroup.Skin).celBlush);
            Assert.Equal(1f, settings.Resolve(PartGroup.Skin).celThighBlush);
            Assert.Equal(1f, settings.Resolve(PartGroup.Face).celNoseFlat);
            Assert.Equal(1f, settings.Resolve(PartGroup.Costume).celClothFold);
            Assert.Equal(1f, settings.common.celColorTone);
            Assert.Equal(0.96f, hair.outlineAccent);
            Assert.Equal(0.57f, hair.shadeStrength);
            Assert.Equal(0.39f, hair.shadingShift);
            Assert.True(settings.Resolve(PartGroup.Face).celTone > 0f);
            Assert.False(settings.Resolve(PartGroup.Face).outlineUseGameWidth);
            Assert.False(settings.Resolve(PartGroup.Hair).useGameShadowRate);
            Assert.Equal(0f, settings.Resolve(PartGroup.Face).hairFlatness);
            Assert.Equal(0f, settings.Resolve(PartGroup.Skin).hairFlatness);
            Assert.Equal(0f, settings.Resolve(PartGroup.Costume).hairFlatness);

            settings.ApplyPreset(store.Load("デフォルト"));
            Assert.Equal(0f, settings.Resolve(PartGroup.Hair).hairFlatness);
            Assert.Equal(0f, settings.Resolve(PartGroup.Face).celTone);
        }

        [Fact]
        public void セル画の赤みは旧設定で従来色を保ちアニメでは共通値と部位別の値を使える()
        {
            var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", Assert.Fail);
            store.Refresh();
            var settings = new MaidSettings();
            settings.ApplyPreset(store.Load("デフォルト"));
            Assert.Equal(1f, settings.Resolve(PartGroup.Face).celRedness);

            settings.ApplyPreset(store.Load("2Dアニメ"));
            foreach (PartGroup group in Enum.GetValues(typeof(PartGroup)))
                Assert.Equal(0.195f, settings.Resolve(group).celRedness);

            settings.common.celRedness = 0.25f;
            settings.SetOverride(PartGroup.Hair, GroupSettingKeys.CelRedness, true);
            settings.hair.celRedness = 1f;
            Assert.Equal(0.25f, settings.Resolve(PartGroup.Skin).celRedness);
            Assert.Equal(1f, settings.Resolve(PartGroup.Hair).celRedness);
        }

        [Fact]
        public void アニメは肌と顔の色調補正を切り肌だけゲームの陰影を使う()
        {
            var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", Assert.Fail);
            store.Refresh();
            var settings = new MaidSettings();
            settings.ApplyPreset(store.Load("2Dアニメ"));

            foreach (PartGroup group in Enum.GetValues(typeof(PartGroup)))
            {
                var resolved = settings.Resolve(group);
                Assert.Equal(group == PartGroup.Skin || group == PartGroup.Face ? 0f : 1f, resolved.celColorTone);
                Assert.Equal(group == PartGroup.Skin, resolved.useGameShadowRate);
            }
            Assert.Equal(0f, settings.Resolve(PartGroup.Skin).celShadowFade);
        }

        [Fact]
        public void アニメの輪郭は顔より前髪が細く旧プリセットで線の強弱が解除される()
        {
            var store = new PresetStore<MaidPreset>(Path.Combine(AssetsDir, "Presets"), "プリセット", Assert.Fail);
            store.Refresh();
            var settings = new MaidSettings();
            settings.ApplyPreset(store.Load("2Dアニメ"));
            var hair = settings.Resolve(PartGroup.Hair);
            var face = settings.Resolve(PartGroup.Face);
            Assert.False(hair.outlineUseGameWidth);
            Assert.True(hair.outlineWidth < face.outlineWidth);
            Assert.True(hair.outlineAccent > 0f);
            Assert.True(face.outlineAccent > 0f);

            settings.ApplyPreset(store.Load("デフォルト"));
            Assert.Equal(0f, settings.Resolve(PartGroup.Hair).outlineAccent);
            Assert.Equal(0f, settings.Resolve(PartGroup.Face).outlineAccent);
        }

        [Fact]
        public void アニメの瞳は虹彩色を上書きせず反射と白目の影を重ねる()
        {
            var store = new PresetStore<EyePreset>(Path.Combine(AssetsDir, "EyePresets"), "瞳のプリセット", Assert.Fail);
            store.Refresh();
            var eye = store.Load("2Dアニメ").eye;
            Assert.True(eye.irisShadowTint > 0f);
            Assert.True(eye.irisReflectionTint > 0f);
            Assert.False(eye.colorEnabled);
            Assert.True(eye.irisLuster > 0f);
            Assert.True(eye.lashInk);
            var original = store.Load("デフォルト").eye;
            Assert.Equal(0f, original.irisLuster);
            Assert.False(original.lashInk);
            Assert.True(eye.scleraShadowEnabled);
            Assert.True(eye.upperShadow > 0f);
            Assert.True(eye.lowerGlow > 0f);
            Assert.Equal(8, eye.highlights.Count);
            Assert.Contains(eye.highlights, h => h.squareness == 0f && h.width == h.height);
            Assert.Contains(eye.highlights, h => h.squareness > 0.5f && h.strength == 1f);
            Assert.Contains(eye.highlights, h => h.y > 0f && h.strength > 0f);
            Assert.Contains(eye.highlights, h => h.y < 0f && h.strength > 0f);
        }

        [Fact]
        public void 標準の2Dアニメは全ての光を虹彩に連動し補色だけ彩度を抑える()
        {
            var store = new PresetStore<EyePreset>(Path.Combine(AssetsDir, "EyePresets"), "瞳のプリセット", Assert.Fail);
            store.Refresh();
            var eye = store.Load("2Dアニメ").eye;
            Assert.True(eye.useIrisHsv);
            Assert.Equal(1f, eye.irisShadowTint);
            Assert.Equal(1f, eye.irisReflectionTint);
            Assert.Equal(-171f, eye.shadowOffset.hue);
            Assert.Equal(-180f, eye.reflectionOffset.hue);
            Assert.Equal(0.65f, eye.shadowOffset.saturationScale);
            Assert.Equal(0.65f, eye.reflectionOffset.saturationScale);
            Assert.All(eye.highlights, h => Assert.True(h.useIrisColor));
            Assert.Equal(new[] { 0.65f, 1f, 1f, 0.65f, 1f, 1f, 1f, 0.65f },
                eye.highlights.ConvertAll(h => h.irisOffset.saturationScale));
        }

        [Fact]
        public void 移植元の瞳のプリセットを読める()
        {
            var warnings = new List<string>();
            var store = new PresetStore<EyePreset>(Path.Combine(AssetsDir, "EyePresets"), "瞳のプリセット", warnings.Add);
            store.Refresh();
            foreach (var name in new[] { "デフォルト", "サンプル" })
            {
                Assert.Contains(name, store.Names);
                Assert.NotNull(store.Load(name));
            }
            Assert.Empty(warnings);
        }
    }
}
