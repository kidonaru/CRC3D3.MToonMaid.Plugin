namespace CRC3D3.MToonMaid.Plugin
{
    public static class EyeIrisLayer
    {
        public const string IrisLayerName = "虹彩";

        public static bool TryGetFirstIndex(int gradaLength, out int index)
        {
            index = 0;
            return gradaLength > 0;
        }
    }
}
