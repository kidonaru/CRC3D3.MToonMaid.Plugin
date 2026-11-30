using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    internal static class CharacterList
    {
        /// <summary>対象キャラを集める。buffer の既存の内容は破棄する。</summary>
        public static void Collect(List<Maid> buffer)
        {
            buffer.Clear();
            var manager = GameMain.CharacterManager;
            if (manager == null)
            {
                return;
            }

            foreach (var maid in manager.allCharaList)
            {
                if (maid == null || maid.status == null)
                {
                    continue;
                }

                if (CharacterFilter.IsTarget(
                    maid.boMAN,
                    maid.status is CRC.Status.MaidStatus,
                    maid.body0 != null && maid.body0.Face != null && maid.body0.Face.obj != null,
                    maid.Visible))
                {
                    buffer.Add(maid);
                }
            }
        }

        public static string DisplayName(Maid maid)
        {
            var status = maid.status;
            return CharacterNames.Display(status.lastName, status.firstName, status.guid);
        }
    }
}
