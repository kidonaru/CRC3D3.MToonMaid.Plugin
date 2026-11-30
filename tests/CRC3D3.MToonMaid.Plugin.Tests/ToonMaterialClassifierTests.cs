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
