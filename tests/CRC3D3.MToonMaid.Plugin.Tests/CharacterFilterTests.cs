using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class CharacterFilterTests
    {
        [Theory]
        [InlineData(false, true, true, true, true)]
        [InlineData(true, true, true, true, false)]
        [InlineData(false, false, true, true, false)]
        [InlineData(false, true, false, true, false)]
        [InlineData(false, true, true, false, false)]
        public void 対象は名前のある表示中の女性だけ(bool isMan, bool isNamed, bool hasBody, bool isVisible, bool expected)
        {
            Assert.Equal(expected, CharacterFilter.IsTarget(isMan, isNamed, hasBody, isVisible));
        }
    }
}
