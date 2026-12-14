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
        [InlineData("wear", PartGroup.Costume)]
        [InlineData("stkg", PartGroup.Costume)]
        [InlineData("bra", PartGroup.Costume)]
        [InlineData("panz", PartGroup.Costume)]
        [InlineData("chikubi", PartGroup.Costume)]
        [InlineData("accHat", PartGroup.Costume)]
        [InlineData(null, PartGroup.Costume)]
        public void GetGroup(string category, PartGroup? expected)
        {
            Assert.Equal(expected, PartGroupRules.GetGroup(category));
        }

        [Theory]
        [InlineData("hairF", 0.64f)]
        [InlineData("hairS", 0.40f)]
        [InlineData("hairS_2", 0.40f)]
        [InlineData("hairT", 0.40f)]
        [InlineData("hairT_2", 0.40f)]
        [InlineData("hairR", 0.40f)]
        [InlineData("hairAho", 1f)]
        [InlineData("head", 1f)]
        [InlineData(null, 1f)]
        public void 髪の部位ごとに輪郭線の太さを調整する(string category, float expected)
        {
            Assert.Equal(expected, PartGroupRules.HairLineScale(category));
        }

        [Theory]
        [InlineData("wear", true)]
        [InlineData("skirt", true)]
        [InlineData("onepiece", true)]
        [InlineData("shirt", true)]
        [InlineData("jacket", true)]
        [InlineData("vest", true)]
        [InlineData("glove", true)]
        [InlineData("bra", true)]
        [InlineData("panz", true)]
        [InlineData("mizugi_top", true)]
        [InlineData("mizugi_buttom", true)]
        [InlineData("accHead", true)]
        [InlineData("accHat", false)]
        [InlineData("shoes", false)]
        [InlineData("stkg", true)]
        [InlineData("body", false)]
        [InlineData("hairF", false)]
        [InlineData(null, false)]
        public void 布の陰影は服のスロットだけに使う(string category, bool expected)
        {
            Assert.Equal(expected, PartGroupRules.UsesClothShading(category));
        }

        [Theory]
        [InlineData(PartGroup.Skin, "crc_skin", true)]
        [InlineData(PartGroup.Skin, "crc_body001_moza", false)]
        [InlineData(PartGroup.Skin, null, false)]
        [InlineData(PartGroup.Face, "crc2_face001_skin", false)]
        [InlineData(PartGroup.Costume, "crc_skin", false)]
        public void 肌の塗りを整える対象は体の肌だけ(PartGroup group, string materialName, bool expected)
        {
            Assert.Equal(expected, PartGroupRules.UsesSkinShading(group, materialName));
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
