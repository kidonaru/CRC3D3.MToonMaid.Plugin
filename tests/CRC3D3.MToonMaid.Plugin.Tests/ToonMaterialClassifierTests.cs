using System;
using Xunit;
using Classifier = CRC3D3.MToonMaid.Plugin.ToonMaterialClassifier;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class ToonMaterialClassifierTests
    {
        private static GameMaterialInfo Info(string shaderName, string[] keywords = null,
            float srcBlend = 1, float zWrite = 1, int queue = 2000, string materialName = "")
            => new GameMaterialInfo(shaderName, materialName, keywords ?? Array.Empty<string>(), srcBlend, zWrite, queue);

        [Theory]
        [InlineData("bra", 0.74f, 5, 10, 0, 3000, true)]
        [InlineData("panz", 0.74f, 5, 10, 0, 3000, true)]
        [InlineData("panz", 0f, 5, 10, 0, 3000, false)]
        [InlineData("bra", 0.74f, 5, 1, 0, 3000, false)]
        [InlineData("mizugi_top", 0.74f, 5, 10, 0, 3000, true)]
        [InlineData("mizugi_buttom", 0.74f, 5, 10, 0, 3000, true)]
        [InlineData("mizugi_top", 0f, 5, 10, 0, 3000, false)]
        [InlineData("mizugi_buttom", 0.74f, 5, 1, 0, 3000, false)]
        [InlineData("stkg", 0.74f, 5, 10, 0, 3062, true)]
        [InlineData("stkg", 0f, 5, 10, 0, 3062, false)]
        [InlineData("wear", 0.74f, 5, 10, 0, 3173, false)]
        [InlineData("accHead", 0.74f, 5, 10, 0, 3062, false)]
        [InlineData("stkg", 0.74f, 5, 1, 0, 3062, false)]
        [InlineData("stkg", 0.74f, 1, 10, 0, 3062, false)]
        [InlineData("stkg", 0.74f, 5, 10, 1, 3062, false)]
        [InlineData("stkg", 0.74f, 5, 10, 0, 2000, false)]
        public void 半透明の変換はセル画調の下着と水着と靴下の通常合成に限定する(
            string slot, float celTone, int src, int dst, int zWrite, int queue, bool expected)
        {
            var info = new GameMaterialInfo("MyURP/MyURPShader", "stkg_1", null, src, zWrite, queue, dst);
            Assert.Equal(expected, Classifier.IsTarget(info, slot, celTone));
        }

        [Fact]
        public void 靴下でもアルファテストと半透明を併用する素材は変換しない()
        {
            var info = new GameMaterialInfo("MyURP/MyURPShader", "stkg_1", new[] { "_ALPHATEST_ON" }, 5, 0, 3062, 10);
            Assert.False(Classifier.IsTarget(info, "stkg", 0.74f));
        }

        [Fact] public void IsTarget_OpaqueGameShader() => Assert.True(Classifier.IsTarget(Info("MyURP/MyURPShader")));
        [Fact] public void IsTarget_OutlineShader() => Assert.True(Classifier.IsTarget(Info("MyURP/MyURPOutlineShader")));
        [Fact] public void IsTarget_OpaqueAtQueue2999() => Assert.True(Classifier.IsTarget(Info("MyURP/MyURPShader", queue: 2999)));
        [Fact] public void IsTarget_RejectsTransparentBlend() => Assert.False(Classifier.IsTarget(Info("MyURP/MyURPShader", srcBlend: 5, zWrite: 0, queue: 3000)));
        [Fact] public void IsTarget_RejectsOtherShader() => Assert.False(Classifier.IsTarget(Info("MyURP/MyURPPlayerSilhouette")));
        [Fact] public void IsTarget_RejectsMToonItself() => Assert.False(Classifier.IsTarget(Info("CRC3D3/MToon10")));
        [Fact] public void IsTarget_RejectsNullShaderName() => Assert.False(Classifier.IsTarget(Info(null)));
        [Fact] public void IsTarget_RejectsBlendWithDepthWrite() => Assert.False(Classifier.IsTarget(Info("MyURP/MyURPShader", srcBlend: 5)));
        [Fact] public void IsTarget_RejectsDisabledDepthWrite() => Assert.False(Classifier.IsTarget(Info("MyURP/MyURPShader", zWrite: 0)));
        [Fact] public void IsCutout_AlphaTestKeyword() => Assert.True(Classifier.IsCutout(Info("MyURP/MyURPShader", keywords: new[] { "_ALPHATEST_ON" })));
        [Fact] public void IsCutout_FalseWithoutKeyword() => Assert.False(Classifier.IsCutout(Info("MyURP/MyURPShader")));
        [Fact] public void HasOutline_OnlyOutlineShader()
        {
            Assert.True(Classifier.HasOutline(Info("MyURP/MyURPOutlineShader")));
            Assert.False(Classifier.HasOutline(Info("MyURP/MyURPShader")));
        }
        [Fact] public void UsesOutlineTex_FalseWithColorOnlyKeyword() => Assert.False(Classifier.UsesOutlineTex(Info("MyURP/MyURPOutlineShader", keywords: new[] { "_USE_OUTLINE_COLOR_ONLY" })));
        [Fact] public void UsesOutlineTex_TrueWithoutColorOnlyKeyword() => Assert.True(Classifier.UsesOutlineTex(Info("MyURP/MyURPOutlineShader")));
        [Fact] public void UsesOutlineTex_FalseWithoutOutline() => Assert.False(Classifier.UsesOutlineTex(Info("MyURP/MyURPShader")));
    }
}
