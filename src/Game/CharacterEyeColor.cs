namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>左右の虹彩の先頭色が読み書きできるかを調べる。</summary>
    internal static class CharacterEyeColor
    {
        public static bool IsAvailable(Maid maid)
        {
            return TryGetIris(maid, MPN.eye, out _) && TryGetIris(maid, MPN.eye_r, out _);
        }

        internal static bool TryGetIris(Maid maid, MPN part, out InfinityColorTexMgr2.InfColData data)
        {
            data = null;
            if (maid == null || maid.body0 == null)
            {
                return false;
            }
            var textures = maid.GetProp(part)?.savedTexDatas;
            if (textures == null || !textures.TryGetValue(EyeIrisLayer.IrisLayerName, out var texture) || texture == null)
            {
                return false;
            }
            var color = texture.savedInfColData;
            if (color == null || color.infColType != InfinityColorTexMgr2.InfColData.COLOR_TYPE.GRADA_COLOR
                || color.gradaColDef == null)
            {
                return false;
            }
            var grada = color.gradaColDef.multi_col.m_grada;
            if (grada == null || !EyeIrisLayer.TryGetFirstIndex(grada.Length, out _))
            {
                return false;
            }
            data = color;
            return true;
        }
    }
}
