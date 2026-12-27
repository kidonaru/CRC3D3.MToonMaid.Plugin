using System;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>光沢の筆跡を調べる間隔を、髪の上の長さから UV の V 方向の幅へ直す</summary>
    public static class HairMarkSpacing
    {
        public const float Meters = 0.002f;
        public const float DefaultV = 0.003f;
        private const int SampleTriangles = 2000;

        /// <summary>V 方向の縮尺の中央値で直す。UV の面積を持つ三角形が無ければ DefaultV</summary>
        public static float Compute(Vector3[] vertices, Vector2[] uv, int[] triangles)
        {
            var step = Math.Max(1, triangles.Length / 3 / SampleTriangles) * 3;
            var metersPerV = new float[(triangles.Length / 3 * 3 + step - 1) / step];
            var count = 0;
            for (var i = 0; i + 2 < triangles.Length; i += step)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var uvB = uv[b] - uv[a];
                var uvC = uv[c] - uv[a];
                var area = uvB.x * uvC.y - uvC.x * uvB.y;
                if (Math.Abs(area) < 1e-9f)
                    continue;
                var alongV = ((vertices[c] - vertices[a]) * uvB.x - (vertices[b] - vertices[a]) * uvC.x) / area;
                metersPerV[count++] = (float)Math.Sqrt(alongV.x * alongV.x + alongV.y * alongV.y + alongV.z * alongV.z);
            }
            if (count == 0)
                return DefaultV;
            Array.Sort(metersPerV, 0, count);
            var median = metersPerV[count / 2];
            return median > 0f ? Meters / median : DefaultV;
        }
    }
}
