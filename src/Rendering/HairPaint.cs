using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    public static class HairPaint
    {
        public const int SourceSize = 128;

        public const int Size = SourceSize / 2;

        /// <summary>三角形が UV 上で覆う画素。どこも覆わなければ全体</summary>
        public static bool[] Coverage(Vector2[] uv, int[] triangles)
        {
            // 画像の余白は使えない。髪と違う色で塗られていて、透明でもない。
            var coverage = new bool[SourceSize * SourceSize];
            var any = false;
            for (var i = 0; i + 2 < triangles.Length; i += 3)
            {
                var a = uv[triangles[i]] * SourceSize;
                var b = uv[triangles[i + 1]] * SourceSize;
                var c = uv[triangles[i + 2]] * SourceSize;
                var area = Cross(a, b, c);
                if (Math.Abs(area) < 1e-9f)
                    continue;
                var left = Math.Max(0, (int)Math.Floor(Math.Min(a.x, Math.Min(b.x, c.x))));
                var right = Math.Min(SourceSize - 1, (int)Math.Floor(Math.Max(a.x, Math.Max(b.x, c.x))));
                var bottom = Math.Max(0, (int)Math.Floor(Math.Min(a.y, Math.Min(b.y, c.y))));
                var top = Math.Min(SourceSize - 1, (int)Math.Floor(Math.Max(a.y, Math.Max(b.y, c.y))));
                for (var y = bottom; y <= top; y++)
                {
                    for (var x = left; x <= right; x++)
                    {
                        var center = new Vector2(x + 0.5f, y + 0.5f);
                        if (Cross(a, b, center) / area < 0f || Cross(b, c, center) / area < 0f || Cross(c, a, center) / area < 0f)
                            continue;
                        coverage[y * SourceSize + x] = true;
                        any = true;
                    }
                }
            }
            if (!any)
            {
                for (var i = 0; i < coverage.Length; i++)
                    coverage[i] = true;
            }
            return coverage;
        }

        public static Color MidtoneAverage(Color32[] pixels, bool[] coverage)
        {
            var histogram = Histogram(pixels, coverage);
            var low = Percentile(histogram, 0.25f);
            var high = Percentile(histogram, 0.95f);
            float r = 0f, g = 0f, b = 0f;
            var count = 0;
            for (var i = 0; i < pixels.Length; i++)
            {
                if (!coverage[i])
                    continue;
                var luma = Luma(pixels[i]);
                if (luma < low || luma > high)
                    continue;
                r += pixels[i].r;
                g += pixels[i].g;
                b += pixels[i].b;
                count++;
            }
            var scale = 1f / (255f * Math.Max(1, count));
            return new Color(r * scale, g * scale, b * scale);
        }

        public static Color FlatColor(Color average, Color baseColor)
        {
            // 画像の影には髪と違う色味が塗られていて、平均だけでは茶色の髪が赤みを帯びる。
            return Color.Lerp(average, Color.Lerp(baseColor, Color.white, 0.15f), 0.3f);
        }

        public static void AddTint(Color32[] colors, Color32[] tint)
        {
            for (var i = 0; i < colors.Length; i++)
                colors[i] = Color32.Lerp(colors[i], tint[i], tint[i].a / 255f);
        }

        public static Color32[] BuildFlat(Color32[] pixels, bool[] coverage, Color main, IEnumerable<Color32[]> tints)
        {
            var tinted = new Color32[pixels.Length];
            for (var i = 0; i < tinted.Length; i++)
                tinted[i] = main;
            foreach (var tint in tints)
                AddTint(tinted, tint);
            var tintedSums = Gather(tinted, coverage, 0);
            Blur(tintedSums, 0.8f, 0.6f);
            var sums = Gather(pixels, coverage, 0);
            Blur(sums, 0.8f, 0.6f);
            var averageLuma = Luma(MidtoneAverage(pixels, coverage));
            var paint = new Color32[Size * Size];
            for (var i = 0; i < paint.Length; i++)
            {
                var sum = sums[i];
                var color = Mean(tintedSums[i], main);
                var local = new Color(sum.x, sum.y, sum.z) * (1f / Math.Max(sum.w, 1e-3f));
                var localLuma = Luma(local);
                var leveled = local * (Luma(color) / Math.Max(localLuma, 1e-3f));
                // 重ねた色の層で説明できない色相は、毛束ごとに色を変えた所なので残す。
                var streak = SmoothStep(0.35f, 0.65f, (ChromaDirection(leveled) - ChromaDirection(color)).magnitude)
                    * SmoothStep(0.10f, 0.30f, localLuma / Math.Max(averageLuma, 1e-3f))
                    * Mathf.Clamp01(sum.w * 4f);
                paint[i] = Color.Lerp(color, leveled, streak);
            }
            return paint;
        }

        /// <summary>場所で色が変わる髪の塗り。settings は pixels と同じ大きさの、下絵の陰影を含まない設定の色。読めない髪は null</summary>
        public static Color32[] BuildGradient(Color32[] pixels, bool[] coverage, Color32[] settings)
        {
            var sums = Gather(pixels, coverage, Percentile(Histogram(pixels, coverage), 0.25f) / 2);
            Blur(sums, 3f, 0.8f);
            var average = MidtoneAverage(pixels, coverage);
            var paint = new Color32[Size * Size];
            if (settings == null)
            {
                for (var i = 0; i < paint.Length; i++)
                    paint[i] = Mean(sums[i], average);
                return paint;
            }

            var settingSums = Gather(settings, coverage, 0);
            var total = Vector4.zero;
            foreach (var sum in settingSums)
                total += sum;
            var settingAverage = Mean(total, average);
            Blur(settingSums, 0.8f, 0.6f);
            var lumaScale = Luma(average) / Math.Max(Luma(settingAverage), 1e-3f);
            for (var i = 0; i < paint.Length; i++)
            {
                var local = Mean(sums[i], average);
                var setting = Mean(settingSums[i], settingAverage);
                var leveled = local * (float)Math.Pow(Luma(setting) * lumaScale / Math.Max(Luma(local), 1e-3f), 0.6f);
                // 画像だけでは光沢が混ざって白っぽく、設定だけでは読んでいない層（毛束ごとの色など）が抜ける。
                paint[i] = Color.Lerp(leveled, setting, 0.5f);
            }
            return paint;
        }

        private static Color Mean(Vector4 sum, Color fallback)
        {
            return sum.w > 0.01f ? new Color(sum.x, sum.y, sum.z) * (1f / sum.w) : fallback;
        }

        private static Vector4[] Gather(Color32[] pixels, bool[] coverage, int minLuma)
        {
            var sums = new Vector4[Size * Size];
            for (var i = 0; i < pixels.Length; i++)
            {
                if (!coverage[i] || Luma(pixels[i]) < minLuma)
                    continue;
                Color color = pixels[i];
                sums[i / SourceSize / 2 * Size + i % SourceSize / 2] += new Vector4(color.r, color.g, color.b, 1f);
            }
            return sums;
        }

        private static void Blur(Vector4[] values, float sigmaU, float sigmaV)
        {
            BlurAxis(values, sigmaU, 1, Size);
            BlurAxis(values, sigmaV, Size, 1);
        }

        private static void BlurAxis(Vector4[] values, float sigma, int step, int lineStep)
        {
            var radius = (int)(sigma * 3f) + 1;
            var kernel = new float[radius + 1];
            var total = 0f;
            for (var i = 0; i <= radius; i++)
            {
                kernel[i] = (float)Math.Exp(-0.5f * i * i / (sigma * sigma));
                total += i == 0 ? kernel[i] : 2f * kernel[i];
            }
            var line = new Vector4[Size];
            for (var l = 0; l < Size; l++)
            {
                for (var i = 0; i < Size; i++)
                    line[i] = values[l * lineStep + i * step];
                for (var i = 0; i < Size; i++)
                {
                    var sum = Vector4.zero;
                    for (var j = Math.Max(0, i - radius); j <= Math.Min(Size - 1, i + radius); j++)
                        sum += line[j] * kernel[Math.Abs(j - i)];
                    values[l * lineStep + i * step] = sum / total;
                }
            }
        }

        private static Vector3 ChromaDirection(Color color)
        {
            var gray = (color.r + color.g + color.b) / 3f;
            var offset = new Vector3(color.r - gray, color.g - gray, color.b - gray);
            return offset / Math.Max(offset.magnitude, 0.05f);
        }

        private static int[] Histogram(Color32[] pixels, bool[] coverage)
        {
            var histogram = new int[256];
            for (var i = 0; i < pixels.Length; i++)
            {
                if (coverage[i])
                    histogram[Luma(pixels[i])]++;
            }
            return histogram;
        }

        private static int Percentile(int[] histogram, float rate)
        {
            var total = 0;
            foreach (var count in histogram)
                total += count;
            var rest = total * rate;
            var luma = 0;
            while (luma < 255 && (rest -= histogram[luma]) > 0f)
                luma++;
            return luma;
        }

        private static int Luma(Color32 color) => (color.r * 299 + color.g * 587 + color.b * 114) / 1000;

        private static float Luma(Color color) => color.r * 0.299f + color.g * 0.587f + color.b * 0.114f;

        private static float SmoothStep(float from, float to, float value)
        {
            var t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
    }
}
