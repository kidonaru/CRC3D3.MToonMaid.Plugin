using System;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>半面切り替えの影の設定値を、シェーダーへ書く値（角度・幅はラジアン、ぼかしは m）にする。</summary>
    public static class FaceHalfShadowParams
    {
        private const float DegreesToRadians = (float)(Math.PI / 180.0);
        private static readonly GroupSettings Defaults = new GroupSettings();

        /// <summary>顔のグループで半面切り替えの影を有効にするかを返す。</summary>
        public static bool Enabled(bool faceHalfShadow, PartGroup group)
        {
            return faceHalfShadow && PartGroupRules.UsesFaceHalfShadow(group);
        }

        public static float HalfAngle(float degrees)
        {
            return HalfDegrees(degrees) * DegreesToRadians;
        }

        /// <summary>全面になる角度。半面になる角度より小さいときは半面になる角度にそろえる。</summary>
        public static float FullAngle(float halfDegrees, float fullDegrees)
        {
            return FullDegrees(halfDegrees, fullDegrees) * DegreesToRadians;
        }

        /// <summary>半面へ切り替えるフェード幅。0°〜180° の内側に収める。</summary>
        public static float HalfFadeWidth(float halfDegrees, float widthDegrees)
        {
            return FadeWidthWithin(HalfDegrees(halfDegrees), widthDegrees) * DegreesToRadians;
        }

        /// <summary>全面へ切り替えるフェード幅。0°〜180° の内側に収める。</summary>
        public static float FullFadeWidth(float halfDegrees, float fullDegrees, float widthDegrees)
        {
            // 半面と同じ幅を使い回す案は採らない。片方の角度が端に寄ると、もう片方の切り替えまで硬くなる。
            return FadeWidthWithin(FullDegrees(halfDegrees, fullDegrees), widthDegrees) * DegreesToRadians;
        }

        public static float FrontAngle(float degrees)
        {
            return ClampFinite(degrees, GroupSettings.MaxFaceFrontAngle, Defaults.faceFrontAngle) * DegreesToRadians;
        }

        public static float FrontShadowStrength(float strength)
        {
            return ClampFinite(strength, GroupSettings.MaxFaceFrontShadowStrength, Defaults.faceFrontShadowStrength);
        }

        /// <summary>主光源の影の強さに連動した、シェーダー用の正面の影の濃さを返す。</summary>
        public static float LinkedFrontShadowStrength(float strength, float lightShadowStrength)
        {
            var light = float.IsNaN(lightShadowStrength) ? 0f : Math.Min(Math.Max(lightShadowStrength, 0f), 1f);
            return FrontShadowStrength(strength) * light;
        }

        public static float Softness(float meters)
        {
            return ClampFinite(meters, GroupSettings.MaxFaceHalfSoftness, Defaults.faceHalfSoftness);
        }

        private static float HalfDegrees(float degrees)
        {
            return ClampFinite(degrees, GroupSettings.MaxFaceHalfAngle, Defaults.faceHalfAngle);
        }

        private static float FullDegrees(float halfDegrees, float fullDegrees)
        {
            // 全面が半面より先に始まる案は採らない。光側の半面だけが影になり、光と反対側が明るくなる。
            return Math.Max(HalfDegrees(halfDegrees), ClampFinite(fullDegrees, GroupSettings.MaxFaceHalfAngle, Defaults.faceFullAngle));
        }

        private static float FadeWidthWithin(float centerDegrees, float widthDegrees)
        {
            var width = ClampFinite(widthDegrees, GroupSettings.MaxFaceHalfFadeWidth, Defaults.faceHalfFadeWidth);
            return Math.Min(width, 2f * Math.Min(centerDegrees, GroupSettings.MaxFaceHalfAngle - centerDegrees));
        }

        private static float ClampFinite(float value, float max, float fallback)
        {
            // Math.Min / Max だけで丸める案は採らない。NaN がシェーダーへ届き、smoothstep の結果で顔が真っ黒になる。
            if (float.IsNaN(value) || float.IsInfinity(value))
                return fallback;
            return Math.Max(0f, Math.Min(max, value));
        }
    }
}
