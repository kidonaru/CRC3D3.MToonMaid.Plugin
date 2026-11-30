using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    internal static class CharacterSlots
    {
        /// <summary>サブスロットを含む読み込み済みのスキンを集める。buffer の既存の内容は破棄する。</summary>
        public static void CollectSkins(TBody body, List<TBodySkin> buffer)
        {
            buffer.Clear();
            var slots = body.goSlot;
            for (var i = 0; i < slots.Count; i++)
            {
                for (var j = 0; j < slots.CountChildren(i); j++)
                {
                    var skin = slots[i, j];
                    if (skin != null && skin.obj != null)
                    {
                        buffer.Add(skin);
                    }
                }
            }
        }
    }
}
