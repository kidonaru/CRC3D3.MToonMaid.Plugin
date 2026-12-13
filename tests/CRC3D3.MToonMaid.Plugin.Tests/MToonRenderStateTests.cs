using System;
using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class MToonRenderStateTests
    {
        [Fact]
        public void StripOwnKeywords_KeepsSharedKeywordOnlyIfOriginalHadIt()
        {
            var current = new[] { MToonProps.KeywordAlphaTest };
            Assert.Equal(current, MToonRenderState.StripOwnKeywords(current, current));
            Assert.Empty(MToonRenderState.StripOwnKeywords(current, Array.Empty<string>()));
            Assert.Equal(current, MToonRenderState.StripOwnKeywords(Array.Empty<string>(), current));
            Assert.Equal(new[] { MToonProps.KeywordAlphaTest }, MToonRenderState.KeywordsSharedWithGame);
        }

        [Fact]
        public void StripOwnKeywords_KeepsGameOnlyKeywords()
        {
            var current = new[] { "_USE_DITHER_FADE", MToonProps.KeywordOutlineWorld };
            Assert.Equal(new[] { "_USE_DITHER_FADE" }, MToonRenderState.StripOwnKeywords(current, Array.Empty<string>()));
        }

        [Fact]
        public void StripOwnKeywords_KeepsOwnKeywordPresentInOriginal()
        {
            var previous = new[] { MToonProps.KeywordOutlineWorld };
            Assert.Equal(previous, MToonRenderState.StripOwnKeywords(previous, previous));
            Assert.Empty(MToonRenderState.StripOwnKeywords(Array.Empty<string>(), previous));
        }

        [Fact]
        public void StripOwnKeywords_ExplicitSharedSetControlsRestoration()
        {
            var shared = new[] { "_GAME_SHARED" };
            Assert.Equal(shared, MToonRenderState.StripOwnKeywords(Array.Empty<string>(), shared, shared));
            Assert.Empty(MToonRenderState.StripOwnKeywords(shared, Array.Empty<string>(), shared));
        }

        [Fact]
        public void 不透明()
        {
            var s = MToonRenderState.Resolve(MToonProps.AlphaModeOpaque, CullSide.Back, MToonProps.OutlineModeNone, false);

            Assert.Equal(1, s.srcBlend);
            Assert.Equal(0, s.dstBlend);
            Assert.Equal(1, s.zWrite);
            Assert.Equal(0, s.alphaToMask);
            Assert.Equal(2, s.cullMode);
            Assert.Equal("Opaque", s.renderType);
            Assert.Contains(MToonProps.KeywordAlphaTest, s.disabledKeywords);
            Assert.Contains(MToonProps.KeywordOutlineWorld, s.disabledKeywords);
            Assert.Contains(MToonProps.KeywordOutlineScreen, s.disabledKeywords);
        }

        [Fact]
        public void 画面基準のアウトラインのキーワード()
        {
            var s = MToonRenderState.Resolve(MToonProps.AlphaModeOpaque, CullSide.Back, MToonProps.OutlineModeScreen, false);

            Assert.Contains(MToonProps.KeywordOutlineScreen, s.enabledKeywords);
            Assert.Contains(MToonProps.KeywordOutlineWorld, s.disabledKeywords);
        }

        [Fact]
        public void Cutoutは両面でアルファテスト()
        {
            var s = MToonRenderState.Resolve(MToonProps.AlphaModeCutout, CullSide.Off, MToonProps.OutlineModeNone, false);

            Assert.Equal(1, s.alphaToMask);
            Assert.Equal(0, s.cullMode);
            Assert.Equal("TransparentCutout", s.renderType);
            Assert.Contains(MToonProps.KeywordAlphaTest, s.enabledKeywords);
        }

        [Fact]
        public void アウトラインとパラメーターマップのキーワード()
        {
            var s = MToonRenderState.Resolve(MToonProps.AlphaModeOpaque, CullSide.Back, MToonProps.OutlineModeWorld, true);

            Assert.Contains(MToonProps.KeywordOutlineWorld, s.enabledKeywords);
            Assert.Contains(MToonProps.KeywordOutlineScreen, s.disabledKeywords);
            Assert.Contains(MToonProps.KeywordParameterMap, s.enabledKeywords);
        }

        [Fact]
        public void 巻き戻し後のキーワードからMToonが付けたものだけを除く()
        {
            var current = new[] { "_ALPHAPREMULTIPLY_ON", MToonProps.KeywordOutlineWorld, MToonProps.KeywordAlphaTest };
            var previous = new[] { "_ALPHAPREMULTIPLY_ON", MToonProps.KeywordAlphaTest };

            var result = MToonRenderState.StripOwnKeywords(current, previous);

            Assert.Equal(new[] { "_ALPHAPREMULTIPLY_ON", MToonProps.KeywordAlphaTest }, result);
        }

        [Fact]
        public void 靴下の生地は透明度を残して深度を書き込まない()
        {
            var info = new GameMaterialInfo("MyURP/MyURPShader", "stkg_1", null, 5, 0, 3062, 10);
            var state = MToonRenderState.Resolve(ToonMaterialClassifier.AlphaMode(info),
                CullSide.Back, MToonProps.OutlineModeNone, false);
            Assert.Equal("Transparent", state.renderType);
            Assert.Equal(5, state.srcBlend);
            Assert.Equal(10, state.dstBlend);
            Assert.Equal(0, state.zWrite);
            Assert.Equal(0, state.alphaToMask);
            Assert.Contains(MToonProps.KeywordAlphaBlend, state.enabledKeywords);
            Assert.DoesNotContain(MToonProps.KeywordAlphaTest, state.enabledKeywords);
        }

        [Fact]
        public void 未対応のアルファモードは例外()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                MToonRenderState.Resolve(3, CullSide.Back, MToonProps.OutlineModeNone, false));
        }
    }
}

