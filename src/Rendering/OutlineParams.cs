using System;

namespace CRC3D3.MToonMaid.Plugin
{
    public enum OutlineColorSource
    {
        Override,
        Texture,
        Game,
    }

    public static class OutlineParams
    {
        public const float MaxGameWidthScale = 3f;

        public static bool UseGameWidth(bool settingOn, bool hasCapturedGameWidth)
        {
            return settingOn && hasCapturedGameWidth;
        }

        public static float GameWidth(float capturedGameWidth, float scale)
        {
            return NonNegativeFinite(capturedGameWidth) * Math.Min(NonNegativeFinite(scale), MaxGameWidthScale);
        }

        private static float NonNegativeFinite(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f ? 0f : value;
        }

        public static OutlineColorSource Source(bool fromTex, bool colorOverride)
        {
            if (colorOverride)
            {
                return OutlineColorSource.Override;
            }
            return fromTex ? OutlineColorSource.Texture : OutlineColorSource.Game;
        }

        /// <summary>_OutlineWidthMode に書く値。outline は元のシェーダーに線があり、設定で描くとき true</summary>
        public static int Mode(bool outline)
        {
            return outline ? MToonProps.OutlineModeWorld : MToonProps.OutlineModeNone;
        }
    }
}

