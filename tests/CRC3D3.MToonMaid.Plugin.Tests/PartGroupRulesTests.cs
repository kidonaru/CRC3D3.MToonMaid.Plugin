using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class PartGroupRulesTests
    {
        [Theory]
        [InlineData("body", PartGroup.Skin)]
        [InlineData("head", PartGroup.Face)]
        [InlineData("hairF", PartGroup.Hair)]
        [InlineData("hairR", PartGroup.Hair)]
        [InlineData("hairS", PartGroup.Hair)]
        [InlineData("hairT", PartGroup.Hair)]
        [InlineData("hairAho", PartGroup.Hair)]
        [InlineData("onepiece", PartGroup.Costume)]
        [InlineData("chikubi", PartGroup.Costume)]
        [InlineData("accHat", PartGroup.Costume)]
        [InlineData(null, PartGroup.Costume)]
        public void GetGroup(string category, PartGroup expected)
        {
            Assert.Equal(expected, PartGroupRules.GetGroup(category));
        }

        [Theory]
        [InlineData(PartGroup.Face, true)]
        [InlineData(PartGroup.Skin, false)]
        [InlineData(PartGroup.Hair, false)]
        [InlineData(PartGroup.Costume, false)]
        public void 前髪の影を受けるのは顔だけ(PartGroup group, bool expected)
        {
            Assert.Equal(expected, PartGroupRules.UsesHairShadow(group));
        }

        [Theory]
        [InlineData(PartGroup.Face, true)]
        [InlineData(PartGroup.Skin, false)]
        [InlineData(PartGroup.Hair, false)]
        [InlineData(PartGroup.Costume, false)]
        public void 影を受ける落とすが効くのは顔だけ(PartGroup group, bool expected)
        {
            Assert.Equal(expected, PartGroupRules.UsesRendererShadow(group));
        }

    }
}
