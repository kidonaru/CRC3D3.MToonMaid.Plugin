using System;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>ゲームの主光源の向きと影の濃さを求める。</summary>
    public static class CrcMainLight
    {
        /// <summary>光へ向かう単位ベクトルを返す。非有限な入力や長さ 1e-4 未満の向きは null。主光源が無いときは完全な屋内だけ有効。</summary>
        public static float[] ToLight(float[] urpToLight, float[] indoorDirection, float indoorDirectionWeight, float outdoor, float indoor)
        {
            if (!IsDirection(indoorDirection) || (urpToLight != null && !IsDirection(urpToLight))
                || !IsFinite(indoorDirectionWeight) || !IsFinite(outdoor) || !IsFinite(indoor))
                return null;
            var blend = (1f - Clamp01(outdoor)) * Clamp01(indoor) * indoorDirectionWeight;
            if (!IsFinite(blend) || (urpToLight == null && blend != 1f))
                return null;
            var mixed = new double[3];
            double lengthSquared = 0;
            for (var i = 0; i < 3; i++)
            {
                mixed[i] = urpToLight == null ? indoorDirection[i]
                    : urpToLight[i] + ((double)indoorDirection[i] - urpToLight[i]) * blend;
                lengthSquared += mixed[i] * mixed[i];
            }
            var length = Math.Sqrt(lengthSquared);
            if (double.IsNaN(length) || double.IsInfinity(length) || length < 1e-4f)
                return null;
            return new[] { (float)(mixed[0] / length), (float)(mixed[1] / length), (float)(mixed[2] / length) };
        }

        /// <summary>屋外と屋内の落ち影の濃さを混ぜる。NaN は 0 として扱う。</summary>
        public static float ShadowStrength(bool sunCastsShadows, float sunShadowStrength, bool customShadowActive, float customShadowStrength, float indoor)
        {
            var outdoorStrength = sunCastsShadows ? Clamp01(sunShadowStrength) : 0f;
            var indoorStrength = customShadowActive ? Clamp01(customShadowStrength) : 0f;
            return outdoorStrength + (indoorStrength - outdoorStrength) * Clamp01(indoor);
        }

        private static bool IsDirection(float[] value)
        {
            return value != null && value.Length == 3 && IsFinite(value[0]) && IsFinite(value[1]) && IsFinite(value[2]);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static float Clamp01(float value) => float.IsNaN(value) ? 0f : Math.Min(Math.Max(value, 0f), 1f);
    }
}
