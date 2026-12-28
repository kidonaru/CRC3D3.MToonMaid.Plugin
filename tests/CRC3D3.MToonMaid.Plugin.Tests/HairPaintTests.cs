using System;
using CRC3D3.MToonMaid.Plugin;
using UnityEngine;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class HairPaintTests
    {
        private const int S = HairPaint.SourceSize;
        private static readonly Color32 Background = new Color32(10, 60, 10, 255);
        private static readonly Color32[][] NoTints = new Color32[0][];

        private static Color32[] Strand(Func<float, Color> color)
        {
            var pixels = new Color32[S * S];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = i % S < S / 2 ? (Color32)color((i / S + 0.5f) / S) : Background;
            return pixels;
        }

        private static bool[] LeftHalf()
        {
            return HairPaint.Coverage(
                new[] { new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(0, 1), new Vector2(0.5f, 1) },
                new[] { 0, 1, 2, 2, 1, 3 });
        }

        private static Color At(Color32[] paint, float u, float v)
        {
            return paint[(int)(v * HairPaint.Size) * HairPaint.Size + (int)(u * HairPaint.Size)];
        }

        private static void AssertColor(Color expected, Color actual, float tolerance)
        {
            Assert.True(Math.Abs(expected.r - actual.r) <= tolerance && Math.Abs(expected.g - actual.g) <= tolerance
                && Math.Abs(expected.b - actual.b) <= tolerance, $"期待 {expected} 実際 {actual}");
        }

        [Fact]
        public void 影と光沢と画像の余白は髪の色に混ざらない()
        {
            var hair = new Color(0.7f, 0.76f, 0.82f);
            var pixels = Strand(v => v < 0.2f ? hair * 0.3f : v > 0.97f ? Color.white : hair);

            AssertColor(hair, HairPaint.MidtoneAverage(pixels, LeftHalf()), 0.01f);
        }

        [Fact]
        public void 影の色味で髪の色が変わって見えるのを設定の色で戻す()
        {
            var setting = new Color(0.35f, 0.29f, 0.27f);
            var reddish = new Color(0.45f, 0.31f, 0.33f);
            var main = HairPaint.FlatColor(reddish, setting);

            Assert.True(main.r - main.g < reddish.r - reddish.g);
            Assert.True(main.b - main.g < reddish.b - reddish.g);
        }

        [Theory]
        [InlineData(0.70f, 0.76f, 0.82f)]
        [InlineData(0.82f, 0.60f, 0.35f)]
        [InlineData(0.18f, 0.18f, 0.18f)]
        public void 一色の髪は影や光沢があっても平らに塗る(float r, float g, float b)
        {
            var hair = new Color(r, g, b);
            var paint = HairPaint.BuildFlat(Strand(v => hair * (0.3f + v)), LeftHalf(), hair, NoTints);

            foreach (var v in new[] { 0.05f, 0.5f, 0.95f })
                AssertColor(hair, At(paint, 0.25f, v), 0.01f);
        }

        [Fact]
        public void 一色の髪でも毛先の別の色は残す()
        {
            var hair = new Color(0.24f, 0.33f, 0.15f);
            var tip = new Color(0.118f, 0.349f, 0.376f);
            var paint = HairPaint.BuildFlat(Strand(v => v > 0.8f ? tip : hair), LeftHalf(), hair, NoTints);

            AssertColor(hair, At(paint, 0.25f, 0.5f), 0.01f);
            AssertColor(tip, At(paint, 0.25f, 0.95f), 0.01f);
        }

        [Fact]
        public void 毛先に重ねる色は地の色と色相が近くても濃さに応じてなだらかに付く()
        {
            var hair = new Color(0.23f, 0.21f, 0.33f);
            var violet = new Color(0.40f, 0.30f, 0.80f);
            var tint = Strand(v => new Color(violet.r, violet.g, violet.b, Mathf.Clamp01((v - 0.5f) * 2f)));
            var paint = HairPaint.BuildFlat(Strand(_ => hair), LeftHalf(), hair, new[] { tint });

            AssertColor(hair, At(paint, 0.25f, 0.3f), 0.01f);
            AssertColor(Color.Lerp(hair, violet, 0.5f), At(paint, 0.25f, 0.75f), 0.03f);
            AssertColor(violet, At(paint, 0.25f, 0.98f), 0.04f);
        }

        [Fact]
        public void 毛先に重ねる色で説明できる色相は明るさも含めて重ねた色のまま塗る()
        {
            var hair = new Color(0.23f, 0.21f, 0.33f);
            var magenta = new Color(0.75f, 0.30f, 0.70f);
            var strand = Strand(v => v > 0.6f ? magenta : hair);
            var tint = Strand(v => v > 0.6f ? magenta : Color.clear);

            AssertColor(magenta, At(HairPaint.BuildFlat(strand, LeftHalf(), hair, new[] { tint }), 0.25f, 0.9f), 0.01f);
        }

        [Fact]
        public void 毛先に重ねる色は髪の画像の余白からは取らない()
        {
            var hair = new Color(0.23f, 0.21f, 0.33f);
            var tint = Strand(_ => Color.clear);
            for (var i = 0; i < tint.Length; i++)
            {
                if (i % S >= S / 2)
                    tint[i] = new Color32(255, 0, 0, 255);
            }

            AssertColor(hair, At(HairPaint.BuildFlat(Strand(_ => hair), LeftHalf(), hair, new[] { tint }), 0.45f, 0.5f), 0.01f);
        }

        [Fact]
        public void 場所で色が変わる髪は根元と毛先の色を残す()
        {
            var root = new Color(0.1f, 0.1f, 0.1f);
            var tip = new Color(0.85f, 0.7f, 0.4f);
            var strand = Strand(v => v > 0.5f ? tip : root);
            var paint = HairPaint.BuildGradient(strand, LeftHalf(), strand);

            AssertColor(root, At(paint, 0.25f, 0.1f), 0.03f);
            AssertColor(tip, At(paint, 0.25f, 0.9f), 0.03f);
        }

        [Fact]
        public void 色味だけが変わる髪は描き込まれた影を弱めて色味の変化を残す()
        {
            var root = new Color(0.80f, 0.40f, 0.55f);
            var tip = new Color(0.60f, 0.46f, 0.80f);
            var paint = HairPaint.BuildGradient(Strand(v => v > 0.5f ? tip : root * (0.4f + v)), LeftHalf(), Strand(v => v > 0.5f ? tip : root));

            var shaded = At(paint, 0.25f, 0.1f);
            Assert.True(shaded.r > root.r * 0.6f, $"影が残っている {shaded}");
            Assert.True(shaded.r > shaded.b);
            Assert.True(At(paint, 0.25f, 0.9f).b > At(paint, 0.25f, 0.9f).r);
        }

        [Fact]
        public void 光沢で白っぽく描かれた髪は設定の鮮やかさに近づける()
        {
            var setting = new Color(0.85f, 0.23f, 0.60f);
            var whitish = Color.Lerp(setting, Color.white, 0.4f);
            var paint = At(HairPaint.BuildGradient(Strand(_ => whitish), LeftHalf(), Strand(_ => setting)), 0.25f, 0.5f);

            Assert.InRange(paint.g, setting.g, whitish.g - 0.1f);
        }

        [Fact]
        public void 設定を読めない髪は画像の色で塗る()
        {
            var hair = new Color(0.8f, 0.4f, 0.55f);

            AssertColor(hair, At(HairPaint.BuildGradient(Strand(_ => hair), LeftHalf(), null), 0.25f, 0.5f), 0.01f);
        }

        [Fact]
        public void 毛束の途中だけにある色の変化も残す()
        {
            var hair = new Color(0.85f, 0.40f, 0.55f);
            var band = new Color(0.65f, 0.50f, 0.85f);
            var strand = Strand(v => v > 0.6f && v < 0.75f ? band : hair);
            var paint = HairPaint.BuildGradient(strand, LeftHalf(), strand);

            AssertColor(band, At(paint, 0.25f, 0.67f), 0.05f);
            AssertColor(hair, At(paint, 0.25f, 0.4f), 0.05f);
        }

        [Fact]
        public void 場所で色が変わる髪に毛束の縁の暗い線を混ぜない()
        {
            var hair = new Color(0.8f, 0.4f, 0.55f);
            var pixels = Strand(_ => hair);
            for (var i = 0; i < pixels.Length; i++)
            {
                if (i % 8 == 0)
                    pixels[i] = new Color32(20, 0, 25, 255);
            }

            AssertColor(hair, At(HairPaint.BuildGradient(pixels, LeftHalf(), Strand(_ => hair)), 0.25f, 0.5f), 0.01f);
        }

        [Fact]
        public void UVの面積が無ければ画像全体を髪とみなす()
        {
            Assert.All(HairPaint.Coverage(new Vector2[3], new[] { 0, 1, 2 }), Assert.True);
            Assert.All(HairPaint.Coverage(new Vector2[0], new int[0]), Assert.True);
        }
    }
}
