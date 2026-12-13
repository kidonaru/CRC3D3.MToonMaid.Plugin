using System;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>瞳のハイライトをシェーダーへ渡す固定長の配列にする。</summary>
    public static class EyeHighlightArrays
    {
        public readonly struct Packed
        {
            public readonly Vector4[] shapes;
            public readonly Vector4[] parameters;
            public readonly Vector4[] colors;
            public readonly Vector4[] glows;
            public readonly Vector4[] hsv;

            public Packed(Vector4[] shapes, Vector4[] parameters, Vector4[] colors, Vector4[] glows, Vector4[] hsv)
            {
                this.shapes = shapes;
                this.parameters = parameters;
                this.colors = colors;
                this.glows = glows;
                this.hsv = hsv;
            }
        }

        public static int ClampCount(int count) => Math.Max(0, Math.Min(count, EyeSettings.MaxHighlightCount));

        public static Vector4 PackHsv(EyeHsvOffset offset)
            => new Vector4(offset.hue / 360f, offset.saturation / 100f, offset.value / 100f, offset.saturationScale);

        /// <summary>FillMissing 済みの設定から、長さ 8 の配列を返す。未使用の要素はゼロ。</summary>
        public static Packed Pack(EyeSettings settings)
        {
            var shapes = new Vector4[EyeSettings.MaxHighlightCount];
            var parameters = new Vector4[EyeSettings.MaxHighlightCount];
            var colors = new Vector4[EyeSettings.MaxHighlightCount];
            var glows = new Vector4[EyeSettings.MaxHighlightCount];
            var hsv = new Vector4[EyeSettings.MaxHighlightCount];
            var count = ClampCount(settings.highlights.Count);
            for (var i = 0; i < count; i++)
            {
                var h = settings.highlights[i];
                shapes[i] = new Vector4(h.x, h.y, h.width, h.height);
                parameters[i] = new Vector4(h.strength, h.roll * Mathf.Deg2Rad, h.glowWidth, h.glowHeight);
                colors[i] = new Vector4(h.color.r, h.color.g, h.color.b, h.squareness);
                glows[i] = new Vector4(h.glowColor.r, h.glowColor.g, h.glowColor.b, h.glowColor.a * h.glowStrength);
                // w は彩度倍率。0 は無彩色、負値は固定色を表す。
                hsv[i] = h.useIrisColor ? PackHsv(h.irisOffset) : new Vector4(0f, 0f, 0f, -1f);
            }
            return new Packed(shapes, parameters, colors, glows, hsv);
        }
    }
}
