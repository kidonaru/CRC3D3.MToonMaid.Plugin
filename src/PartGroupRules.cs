using System;

namespace CRC3D3.MToonMaid.Plugin
{
    public static class PartGroupRules
    {
        public const string HeadSlot = "head";

        public static PartGroup GetGroup(string slotCategory)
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
