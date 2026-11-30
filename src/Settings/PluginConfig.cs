namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>メイドによらない全体設定 (Config\MToonMaid.xml)。windowWidth / windowHeight の 0 は未設定</summary>
    public class PluginConfig
    {
        public int scanInterval = 10;
        public string toggleWindow = "Alt+M";
        public int windowX = -1;
        public int windowY = -1;
        public int windowWidth;
        public int windowHeight;
        /// <summary>UI 倍率 (1 = 100%)</summary>
        public float uiScale = 1f;
    }
}
