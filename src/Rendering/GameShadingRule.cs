namespace CRC3D3.MToonMaid.Plugin
{
    public static class GameShadingRule
    {
        /// <summary>_UseShadowRateToon に書く値。「ゲームの陰影」ON で 1（シェーダーがゲームの式で陰影を付ける）、OFF で 0</summary>
        public static float UseShadowRateToonValue(bool gameShadowRate)
        {
            return gameShadowRate ? 1f : 0f;
        }
    }
}
