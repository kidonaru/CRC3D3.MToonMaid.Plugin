using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class OutlineParamsTests
    {
        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, false, false)]
        [InlineData(false, true, false)]
        [InlineData(false, false, false)]
        public void ゲームの太さは設定がONで控えがあるときだけ使う(bool settingOn, bool hasCaptured, bool expected)
        {
            Assert.Equal(expected, OutlineParams.UseGameWidth(settingOn, hasCaptured));
        }

        [Theory]
        [InlineData(0.004f, 1f, 0.004f)]
        [InlineData(0.004f, 0f, 0f)]
        [InlineData(0.004f, 5f, 0.012f)]
        [InlineData(float.NaN, 1f, 0f)]
        [InlineData(float.PositiveInfinity, 1f, 0f)]
        [InlineData(float.NegativeInfinity, 1f, 0f)]
        [InlineData(-0.004f, 1f, 0f)]
        [InlineData(0.004f, float.NaN, 0f)]
        [InlineData(0.004f, float.PositiveInfinity, 0f)]
        [InlineData(0.004f, float.NegativeInfinity, 0f)]
        [InlineData(0.004f, -1f, 0f)]
        public void ゲームの太さに範囲内の倍率を掛けて不正な入力は0にする(float captured, float scale, float expected)
        {
            Assert.Equal(expected, OutlineParams.GameWidth(captured, scale), 6);
        }

        [Fact]
        public void 同じ控えから繰り返し求めても倍率は累積しない()
        {
            const float captured = 0.004f;

            var first = OutlineParams.GameWidth(captured, 2f);
            var second = OutlineParams.GameWidth(captured, 2f);

            Assert.Equal(0.008f, first);
            Assert.Equal(first, second);
        }

        [Theory]
        [InlineData(true, false, OutlineColorSource.Texture)]
        [InlineData(false, false, OutlineColorSource.Game)]
        [InlineData(true, true, OutlineColorSource.Override)]
        [InlineData(false, true, OutlineColorSource.Override)]
        public void 線の色の出どころ(bool fromTex, bool colorOverride, OutlineColorSource expected)
        {
            Assert.Equal(expected, OutlineParams.Source(fromTex, colorOverride));
        }

        [Theory]
        [InlineData(false, MToonProps.OutlineModeNone)]
        [InlineData(true, MToonProps.OutlineModeWorld)]
        public void 線の基準(bool outline, int expected)
        {
            Assert.Equal(expected, OutlineParams.Mode(outline));
        }
    }
}

