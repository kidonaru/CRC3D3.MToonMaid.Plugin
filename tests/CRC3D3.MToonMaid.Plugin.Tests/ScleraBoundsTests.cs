using System.Collections.Generic;
using CRC3D3.MToonMaid.Plugin;
using Xunit;

namespace CRC3D3.MToonMaid.Plugin.Tests
{
    public class ScleraBoundsTests
    {
        /// <summary>頂点 0〜2 は目、3〜5 は箱の内側の白目、6〜8 は一頂点が箱の外にある白目。</summary>
        private static readonly float[] Positions =
        {
            0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f,
            0.1f, 0.1f, 0f, 0.5f, 0.1f, 0f, 0.1f, 0.5f, 0f,
            0.2f, 0.2f, 0f, 2f, 0.2f, 0f, 0.2f, 0.4f, 0f,
        };

        private static readonly float[] Uvs =
        {
            0f, 0f, 0f, 0f, 0f, 0f,
            0.1f, 0.2f, 0.3f, 0.2f, 0.1f, 0.4f,
            0.8f, 0.8f, 0.9f, 0.9f, 0.8f, 0.9f,
        };

        private static readonly int[] Eye = { 0, 1, 2 };

        [Fact]
        public void 目の箱の内側の三角形のUVの外接矩形を返す()
        {
            IrisRect r;
            Assert.True(ScleraBounds.TryCompute(Positions, Uvs, new List<int[]> { Eye }, new[] { 3, 4, 5 }, out r));

            Assert.Equal(0.1f, r.x, 5);
            Assert.Equal(0.2f, r.y, 5);
            Assert.Equal(0.2f, r.width, 5);
            Assert.Equal(0.2f, r.height, 5);
        }

        [Fact]
        public void 一頂点でも箱の外の三角形は含めない()
        {
            IrisRect r;
            Assert.True(ScleraBounds.TryCompute(Positions, Uvs, new List<int[]> { Eye }, new[] { 3, 4, 5, 6, 7, 8 }, out r));

            Assert.Equal(0.1f, r.x, 5);
            Assert.Equal(0.2f, r.width, 5);
        }

        [Fact]
        public void 箱の境界上の頂点は内側とみなす()
        {
            var positions = (float[])Positions.Clone();
            positions[12] = 1f;
            positions[13] = 0f;

            IrisRect r;
            Assert.True(ScleraBounds.TryCompute(positions, Uvs, new List<int[]> { Eye }, new[] { 3, 4, 5 }, out r));
        }

        [Fact]
        public void 目ごとの箱の間にある三角形は含めない()
        {
            var positions = new float[]
            {
                0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f,
                3f, 0f, 0f, 4f, 0f, 0f, 3f, 1f, 0f,
                1.5f, 0.1f, 0f, 2.5f, 0.1f, 0f, 2f, 0.5f, 0f,
            };
            var uvs = new float[18];

            IrisRect r;
            Assert.False(ScleraBounds.TryCompute(positions, uvs,
                new List<int[]> { new[] { 0, 1, 2 }, new[] { 3, 4, 5 } }, new[] { 6, 7, 8 }, out r));
        }

        [Fact]
        public void 左右の目の箱それぞれの三角形をまとめた外接矩形を返す()
        {
            var positions = new float[]
            {
                0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f,
                3f, 0f, 0f, 4f, 0f, 0f, 3f, 1f, 0f,
                0.1f, 0.1f, 0f, 0.5f, 0.1f, 0f, 0.1f, 0.5f, 0f,
                3.1f, 0.1f, 0f, 3.5f, 0.1f, 0f, 3.1f, 0.5f, 0f,
            };
            var uvs = new float[]
            {
                0f, 0f, 0f, 0f, 0f, 0f,
                0f, 0f, 0f, 0f, 0f, 0f,
                0.1f, 0.1f, 0.3f, 0.1f, 0.1f, 0.3f,
                0.2f, 0.2f, 0.4f, 0.2f, 0.2f, 0.5f,
            };

            IrisRect r;
            Assert.True(ScleraBounds.TryCompute(positions, uvs,
                new List<int[]> { new[] { 0, 1, 2 }, new[] { 3, 4, 5 } }, new[] { 6, 7, 8, 9, 10, 11 }, out r));

            Assert.Equal(0.1f, r.x, 5);
            Assert.Equal(0.1f, r.y, 5);
            Assert.Equal(0.3f, r.width, 5);
            Assert.Equal(0.4f, r.height, 5);
        }

        [Fact]
        public void 該当する三角形が無ければfalseで全部0()
        {
            IrisRect r;
            Assert.False(ScleraBounds.TryCompute(Positions, Uvs, new List<int[]> { Eye }, new[] { 6, 7, 8 }, out r));

            Assert.Equal(0f, r.width);
            Assert.Equal(0f, r.height);
        }

        [Fact]
        public void 目や白目の三角形が空ならfalse()
        {
            IrisRect r;
            Assert.False(ScleraBounds.TryCompute(Positions, Uvs, new List<int[]>(), new[] { 3, 4, 5 }, out r));
            Assert.False(ScleraBounds.TryCompute(Positions, Uvs, new List<int[]> { new int[0] }, new[] { 3, 4, 5 }, out r));
            Assert.False(ScleraBounds.TryCompute(Positions, Uvs, new List<int[]> { Eye }, new int[0], out r));
        }
    }
}
