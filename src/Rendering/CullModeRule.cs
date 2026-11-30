namespace CRC3D3.MToonMaid.Plugin
{
    public enum CullSide { Off = 0, Front = 1, Back = 2 }

    public static class CullModeRule
    {
        public static CullSide Resolve(float gameCull, bool isCutout)
        {
            if (gameCull == 0f) return CullSide.Off;
            if (gameCull == 1f) return CullSide.Front;
            if (gameCull == 2f) return CullSide.Back;
            return isCutout ? CullSide.Off : CullSide.Back;
        }
    }
}
