using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class CrcMainLightTests
    {
        private static readonly float[] Up = { 0f, 1f, 0f };
        private static readonly float[] Right = { 1f, 0f, 0f };

        [Fact]
        public void 屋外はURPの向きを使う() => AssertDir(Up, CrcMainLight.ToLight(Up, Right, 1f, 1f, 0f));

        [Fact]
        public void 完全な屋内は屋内の向きを使う() => AssertDir(Right, CrcMainLight.ToLight(Up, Right, 1f, 0f, 1f));

        [Fact]
        public void 屋内の重みが0ならURPの向きを使う() => AssertDir(Up, CrcMainLight.ToLight(Up, Right, 0f, 0f, 1f));

        [Fact]
        public void 半分ずつ混ぜた向きは正規化される() => AssertDir(new[] { 0.7071f, 0.7071f, 0f }, CrcMainLight.ToLight(Up, Right, 1f, 0.5f, 1f));

        [Fact]
        public void 逆向きを半分ずつ混ぜたら描けない() => Assert.Null(CrcMainLight.ToLight(Up, new[] { 0f, -1f, 0f }, 1f, 0.5f, 1f));

        [Fact]
        public void 非有限値の入力では描けない() => Assert.Null(CrcMainLight.ToLight(new[] { float.NaN, 1f, 0f }, Right, 1f, 1f, 0f));

        [Fact]
        public void 主光源がなくても完全な屋内なら屋内の向きを使う() => AssertDir(Right, CrcMainLight.ToLight(null, Right, 1f, 0f, 1f));

        [Fact]
        public void 主光源がなく屋内の重みが1未満なら描けない() => Assert.Null(CrcMainLight.ToLight(null, Right, 1f, 0.5f, 1f));

        [Theory]
        [InlineData(true, 0.2f, true, 0.8f, 0f, 0.2f)]
        [InlineData(true, 0.2f, true, 0.8f, 1f, 0.8f)]
        [InlineData(true, 0.2f, true, 0.8f, 0.5f, 0.5f)]
        [InlineData(false, 0.2f, true, 0.8f, 0f, 0f)]
        public void 影の濃さは屋内の割合で混ぜる(bool sun, float sunStrength, bool custom, float customStrength, float indoor, float expected)
        {
            Assert.Equal(expected, CrcMainLight.ShadowStrength(sun, sunStrength, custom, customStrength, indoor), 4);
        }

        [Theory]
        [InlineData(float.NaN, 0.8f, 0f, 0f)]
        [InlineData(0.2f, float.NaN, 1f, 0f)]
        [InlineData(0.2f, 0.8f, float.NaN, 0.2f)]
        [InlineData(2f, -1f, 0.5f, 0.5f)]
        public void 影の濃さはNaNを0として範囲内に丸める(float sun, float custom, float indoor, float expected)
        {
            Assert.Equal(expected, CrcMainLight.ShadowStrength(true, sun, true, custom, indoor), 4);
        }

        [Theory]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        [InlineData(float.NegativeInfinity)]
        public void 非有限な重みでは描けない(float weight) => Assert.Null(CrcMainLight.ToLight(Up, Right, weight, 0f, 1f));

        [Fact]
        public void 短すぎる向きでは描けない() => Assert.Null(CrcMainLight.ToLight(new[] { 0f, 0.00001f, 0f }, Right, 0f, 1f, 0f));

        [Fact]
        public void 長さが下限ちょうどなら正規化する() => AssertDir(Up, CrcMainLight.ToLight(new[] { 0f, 1e-4f, 0f }, Right, 0f, 1f, 0f));

        private static void AssertDir(float[] expected, float[] actual)
        {
            Assert.NotNull(actual);
            Assert.Equal(3, actual.Length);
            for (var i = 0; i < 3; i++)
                Assert.Equal(expected[i], actual[i], 4);
        }
    }
}
