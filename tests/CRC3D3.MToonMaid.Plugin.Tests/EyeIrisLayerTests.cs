using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class EyeIrisLayerTests
    {
        [Fact]
        public void 編集対象は虹彩のレイヤー()
        {
            Assert.Equal("虹彩", EyeIrisLayer.IrisLayerName);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(int.MaxValue)]
        public void 色が一つ以上あれば先頭を選ぶ(int length)
        {
            Assert.True(EyeIrisLayer.TryGetFirstIndex(length, out var index));
            Assert.Equal(0, index);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(int.MinValue)]
        public void 色がなければ選ばない(int length)
        {
            Assert.False(EyeIrisLayer.TryGetFirstIndex(length, out _));
        }
    }
}
