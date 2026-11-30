using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class GameKeywordSupportTests
    {
        [Theory]
        [InlineData("_USE_HARAYURE")]
        [InlineData("USE_NYURIN")]
        [InlineData("_ALPHATEST_ON")]
        [InlineData("_USE_TOON_RAMP_TEX")]
        public void Classify_ImplementedKeyword(string keyword) => Assert.Equal(GameKeywordStatus.Implemented, GameKeywordSupport.Classify(keyword));

        [Fact] public void Deferred_IsEmpty() => Assert.Empty(GameKeywordSupport.Deferred);
        [Fact] public void Classify_UnknownKeyword() => Assert.Equal(GameKeywordStatus.Unknown, GameKeywordSupport.Classify("_USE_SOMETHING_NEW"));
        [Fact] public void FindUnsupported_SkipsOutlineColorOnlyHandledByPlugin() => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { "_USE_OUTLINE_COLOR_ONLY" }));
        [Fact] public void Classify_IgnoredKeyword() => Assert.Equal(GameKeywordStatus.Ignored, GameKeywordSupport.Classify("USE_UV_ROT"));
        [Fact] public void FindUnsupported_SkipsImplementedAndDeferred() => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { "_USE_TOON_RAMP_TEX", "USE_NYURIN" }));
        [Fact] public void FindUnsupported_SkipsIgnored() => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { "USE_UV_ROT", "_USE_DITHER_FADE" }));
        [Fact] public void FindUnsupported_ReturnsUnknownGameKeyword() => Assert.Equal(new[] { "_USE_SOMETHING_NEW" }, GameKeywordSupport.FindUnsupported(new[] { "USE_NYURIN", "_USE_SOMETHING_NEW" }));
        [Fact] public void FindUnsupported_IgnoresMToonOwnKeywords() => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { MToonProps.KeywordOutlineWorld, MToonProps.KeywordOutlineScreen, MToonProps.KeywordParameterMap, MToonProps.KeywordAlphaBlend, MToonProps.KeywordAlphaTest }));
        [Fact] public void FindUnsupported_NullIsEmpty() => Assert.Empty(GameKeywordSupport.FindUnsupported(null));
        [Theory]
        [InlineData("_MAIN_LIGHT_SHADOWS_CASCADE")]
        [InlineData("_ADDITIONAL_LIGHTS_VERTEX")]
        [InlineData("_ADDITIONAL_LIGHT_SHADOWS")]
        [InlineData("_SHADOWS_SOFT_HIGH")]
        [InlineData("_LIGHT_LAYERS")]
        [InlineData("FOG_EXP2")]
        public void FindUnsupported_IgnoresUrpLighting(string keyword) => Assert.Empty(GameKeywordSupport.FindUnsupported(new[] { keyword }));
    }
}
