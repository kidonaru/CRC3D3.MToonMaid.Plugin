using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class CullModeRuleTests
    {
        [Theory]
        [InlineData(0f, false, CullSide.Off)]
        [InlineData(1f, false, CullSide.Front)]
        [InlineData(2f, false, CullSide.Back)]
        [InlineData(2f, true, CullSide.Back)]
        [InlineData(float.NaN, true, CullSide.Off)]
        [InlineData(float.NaN, false, CullSide.Back)]
        [InlineData(7f, false, CullSide.Back)]
        [InlineData(-1f, true, CullSide.Off)]
        [InlineData(0.5f, false, CullSide.Back)]
        [InlineData(float.PositiveInfinity, true, CullSide.Off)]
        public void Resolve_GameCullOrFallback(float value, bool cutout, CullSide expected) => Assert.Equal(expected, CullModeRule.Resolve(value, cutout));

        [Theory]
        [InlineData(CullSide.Off, 0)]
        [InlineData(CullSide.Front, 1)]
        [InlineData(CullSide.Back, 2)]
        public void RenderState_PreservesAllCullSides(CullSide side, int expected) => Assert.Equal(expected, MToonRenderState.Resolve(MToonProps.AlphaModeOpaque, side, MToonProps.OutlineModeNone, false).cullMode);
    }
}
