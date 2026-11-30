using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class CharacterNamesTests
    {
        [Theory]
        [InlineData("関谷", "渚沙", "g", "関谷 渚沙")]
        [InlineData("", "渚沙", "g", "渚沙")]
        [InlineData("関谷", null, "g", "関谷")]
        [InlineData("受付", "受付", "g", "受付")]
        [InlineData("", "", "b3fef062-123d", "b3fef062-123d")]
        [InlineData(null, null, null, "(名前なし)")]
        public void 一覧に出す名前(string last, string first, string guid, string expected)
        {
            Assert.Equal(expected, CharacterNames.Display(last, first, guid));
        }
    }
}
