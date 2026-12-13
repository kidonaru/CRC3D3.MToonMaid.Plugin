using System;
using UnityEngine;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class EyeHighlightArraysTests
    {
        [Fact]
        public void Pack_TwoHighlights_PadsTo8()
        {
            var settings = EyeSettingsWithHighlights(2);
            var highlight = settings.highlights[0];
            highlight.x = 0.2f;
            highlight.y = -0.3f;
            highlight.width = 0.4f;
            highlight.height = 0.5f;
            highlight.strength = 0.6f;
            highlight.roll = 90f;
            highlight.glowWidth = 0.07f;
            highlight.glowHeight = 0.08f;
            highlight.color = new ColorData(0.1f, 0.2f, 0.3f, 0.4f);
            highlight.glowColor = new ColorData(0.5f, 0.6f, 0.7f, 0.8f);
            highlight.glowStrength = 0.5f;

            var packed = EyeHighlightArrays.Pack(settings);

            Assert.Equal(8, packed.shapes.Length);
            Assert.Equal(8, packed.parameters.Length);
            Assert.Equal(8, packed.colors.Length);
            Assert.Equal(8, packed.glows.Length);
            AssertVector(packed.shapes[0], 0.2f, -0.3f, 0.4f, 0.5f);
            AssertVector(packed.parameters[0], 0.6f, (float)(Math.PI / 2), 0.07f, 0.08f);
            AssertVector(packed.colors[0], 0.1f, 0.2f, 0.3f, 0f);
            AssertVector(packed.glows[0], 0.5f, 0.6f, 0.7f, 0.4f);
            AssertVector(packed.shapes[1], 0f, 0f, 0.1f, 0.1f);
            for (var i = 2; i < 8; i++)
            {
                AssertVector(packed.shapes[i], 0f, 0f, 0f, 0f);
                AssertVector(packed.parameters[i], 0f, 0f, 0f, 0f);
                AssertVector(packed.colors[i], 0f, 0f, 0f, 0f);
                AssertVector(packed.glows[i], 0f, 0f, 0f, 0f);
            }
        }

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, 0)]
        [InlineData(3, 3)]
        [InlineData(8, 8)]
        [InlineData(99, 8)]
        public void ClampCount_Cases(int count, int expected)
            => Assert.Equal(expected, EyeHighlightArrays.ClampCount(count));

        [Fact]
        public void 虹彩基準の光と固定色の光を混ぜても色補正は独立する()
        {
            var settings = EyeSettingsWithHighlights(2);
            var h = settings.highlights[1];
            h.useIrisColor = true;
            h.irisOffset = new EyeHsvOffset { hue = -90f, saturation = -25f, value = 30f };
            var packed = EyeHighlightArrays.Pack(settings);
            Assert.True(packed.hsv[0].w < 0f);
            AssertVector(packed.hsv[1], -0.25f, -0.25f, 0.30f, 1f);
            AssertVector(packed.hsv[7], 0f, 0f, 0f, 0f);

            h.irisOffset.saturationScale = 0f;
            AssertVector(EyeHighlightArrays.Pack(settings).hsv[1], -0.25f, -0.25f, 0.30f, 0f);
            h.useIrisColor = false;
            Assert.True(EyeHighlightArrays.Pack(settings).hsv[1].w < 0f);
            Assert.Equal(-90f, h.irisOffset.hue);
        }

        [Fact]
        public void 透明感を変えてもハイライトごとの角の強さは変わらない()
        {
            var settings = EyeSettingsWithHighlights(3);
            settings.irisLuster = 0.76f;
            settings.highlights[0].squareness = 0f;
            settings.highlights[1].squareness = 1f;

            var colors = EyeHighlightArrays.Pack(settings).colors;
            Assert.Equal(0f, colors[0].w);
            Assert.Equal(1f, colors[1].w);
            Assert.Equal(0f, colors[2].w);

            settings.irisLuster = 0.4f;
            settings.FillMissing();
            colors = EyeHighlightArrays.Pack(settings).colors;
            Assert.Equal(0f, colors[0].w);
            Assert.Equal(1f, colors[1].w);
            Assert.Equal(0f, colors[2].w);
        }

        [Fact]
        public void Pack_MoreThan8Highlights_KeepsFirst8()
        {
            var packed = EyeHighlightArrays.Pack(EyeSettingsWithHighlights(9));
            Assert.Equal(8, packed.shapes.Length);
            AssertVector(packed.shapes[7], 0f, 0f, 0.1f, 0.1f);
        }

        private static EyeSettings EyeSettingsWithHighlights(int count)
        {
            var settings = EyeSettings.CreateDefault();
            for (var i = 0; i < count; i++)
                settings.highlights.Add(EyeSettings.CreateNewHighlight());
            return settings;
        }

        private static void AssertVector(Vector4 actual, float x, float y, float z, float w)
        {
            Assert.Equal(x, actual.x, 6);
            Assert.Equal(y, actual.y, 6);
            Assert.Equal(z, actual.z, 6);
            Assert.Equal(w, actual.w, 6);
        }
    }
}
