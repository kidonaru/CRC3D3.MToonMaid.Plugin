using CRC3D3.MToonMaid.Plugin;
using UnityEngine;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class HairMarkSpacingTests
    {
        private static float Quad(float height, float uvHeight)
        {
            return HairMarkSpacing.Compute(
                new[] { new Vector3(0, 0, 0), new Vector3(0.1f, 0, 0), new Vector3(0, height, 0), new Vector3(0.1f, height, 0) },
                new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0, uvHeight), new Vector2(0.2f, uvHeight) },
                new[] { 0, 1, 2, 2, 1, 3 });
        }

        [Theory]
        [InlineData(0.2f, 0.2f, 0.002f)]
        [InlineData(0.4f, 0.2f, 0.001f)]
        [InlineData(0.2f, 0.4f, 0.004f)]
        public void 髪の上の2ミリに当たるV方向の幅を返す(float height, float uvHeight, float expected)
        {
            Assert.Equal(expected, Quad(height, uvHeight), 5);
        }

        [Fact]
        public void 縮尺の違う三角形が少し混ざっても値が変わらない()
        {
            var vertices = new[]
            {
                new Vector3(0, 0, 0), new Vector3(0.1f, 0, 0), new Vector3(0, 0.1f, 0),
                new Vector3(0, 0, 0), new Vector3(0.1f, 0, 0), new Vector3(0, 0.01f, 0),
            };
            var uv = new[]
            {
                new Vector2(0, 0), new Vector2(0.1f, 0), new Vector2(0, 0.1f),
                new Vector2(0, 0), new Vector2(0.1f, 0), new Vector2(0, 0.1f),
            };
            Assert.Equal(0.002f, HairMarkSpacing.Compute(vertices, uv, new[] { 0, 1, 2, 0, 1, 2, 3, 4, 5 }), 5);
        }

        [Fact]
        public void UVの面積が無ければ既定値を返す()
        {
            Assert.Equal(HairMarkSpacing.DefaultV, Quad(0.2f, 0f));
            Assert.Equal(HairMarkSpacing.DefaultV, HairMarkSpacing.Compute(new Vector3[0], new Vector2[0], new int[0]));
        }
    }
}
