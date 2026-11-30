namespace CRC3D3.MToonMaid.Plugin
{
    public static class ShadowRateParams
    {
        /// <summary>_ToonRampLitColor に入れる色。ランプを読むときは白 (シェーダーがランプの色を掛ける)</summary>
        public static ColorData RampLitColor(bool useRamp, ToonRampColors ramp)
        {
            return useRamp ? ToonRampColors.White.Lit : ramp.Lit;
        }

        /// <summary>設定の影色に掛けて _ShadeColor にする色。ランプを読むときは白</summary>
        public static ColorData RampShadeMultiplier(bool useRamp, ToonRampColors ramp)
        {
            return useRamp ? ToonRampColors.White.Dark : ramp.Dark;
        }

        /// <summary>_ShadeStrength に書く値。手編集の範囲外を 0〜GroupSettings.MaxShadeStrength へ丸める</summary>
        public static float ClampShadeStrength(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return 1f;
            }
            return System.Math.Max(0f, System.Math.Min(GroupSettings.MaxShadeStrength, value));
        }
    }
}

