using System;

namespace CRC3D3.MToonMaid.Plugin
{
    public static class PartGroupRules
    {
        public const string HeadSlot = "head";

        public static PartGroup? GetGroup(string slotCategory)
        {
            if (slotCategory == "body")
            {
                return PartGroup.Skin;
            }
            if (slotCategory == "head")
            {
                return PartGroup.Face;
            }
            if (slotCategory != null && slotCategory.StartsWith("hair", StringComparison.OrdinalIgnoreCase))
            {
                return PartGroup.Hair;
            }
            return PartGroup.Costume;
        }

        public static float HairLineScale(string slotCategory)
        {
            if (slotCategory == "hairF")
            {
                return 0.64f;
            }
            if (slotCategory == "hairR" || slotCategory == "hairS" || slotCategory == "hairS_2"
                || slotCategory == "hairT" || slotCategory == "hairT_2")
            {
                return 0.40f;
            }
            return 1f;
        }

        public static bool UsesClothShading(string slotCategory)
        {
            return slotCategory == "wear" || slotCategory == "skirt" || slotCategory == "onepiece"
                || slotCategory == "shirt" || slotCategory == "jacket" || slotCategory == "vest" || slotCategory == "glove"
                || slotCategory == "accHead" || UsesSheerClothShading(slotCategory);
        }

        public static bool UsesSheerClothShading(string slotCategory)
        {
            return slotCategory == "stkg" || slotCategory == "bra" || slotCategory == "panz"
                || slotCategory == "mizugi_top" || slotCategory == "mizugi_buttom";
        }

        public static bool UsesSkinShading(PartGroup group, string materialName)
        {
            return group == PartGroup.Skin && materialName == "crc_skin";
        }

        /// <summary>前髪の影を受けるグループ。前髪が落とす先は顔だけ</summary>
        public static bool UsesHairShadow(PartGroup group)
        {
            return group == PartGroup.Face;
        }

        /// <summary>head スロットの Renderer の影を受ける・落とすを書くグループ</summary>
        public static bool UsesRendererShadow(PartGroup group)
        {
            return group == PartGroup.Face;
        }

        /// <summary>半面切り替えの影を出すグループ。頭の中心と正面で影を決めるため顔だけ</summary>
        public static bool UsesFaceHalfShadow(PartGroup group)
        {
            return group == PartGroup.Face;
        }
    }
}
