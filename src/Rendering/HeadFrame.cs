using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>頭の向きと中心（ワールド）。Bip01 Head の顔の正面は up、頭の上は -right、キャラの右は -forward。</summary>
    public static class HeadFrame
    {
        public static Vector3 FaceForward(Transform head) => head.up;
        public static Vector3 HeadTop(Transform head) => -head.right;
        public static Vector3 MaidRight(Transform head) => -head.forward;

        /// <summary>顔の Renderer を返す。無ければ null。</summary>
        public static SkinnedMeshRenderer FindHeadRenderer(TBody body)
        {
            var skin = body != null ? body.GetSlot(PartGroupRules.HeadSlot) : null;
            return skin != null && skin.obj != null ? skin.obj.GetComponentInChildren<SkinnedMeshRenderer>() : null;
        }

        /// <summary>
        /// 顔のメッシュのバウンズ（Renderer の Transform の空間）。メッシュが無ければ null。
        /// CRC は SkinnedMeshRenderer の localBounds を ±2 m の固定値にしているので、メッシュのバウンズを使う
        /// </summary>
        public static Bounds? MeshBounds(SkinnedMeshRenderer renderer)
        {
            return renderer.sharedMesh != null ? renderer.sharedMesh.bounds : (Bounds?)null;
        }

        /// <summary>MeshBounds が属する空間を返す。顔の Renderer の Transform は頭と一緒に回る</summary>
        public static Transform BoundsSpace(SkinnedMeshRenderer renderer)
        {
            return renderer.transform;
        }

        /// <summary>顔のメッシュの中心（ワールド）。bounds は MeshBounds の戻り値</summary>
        public static Vector3 Center(SkinnedMeshRenderer renderer, Bounds bounds)
        {
            // ワールドの AABB は採らない。頭の回転で大きさが変わり、中心も揺れる。CRC では ±2 m の固定値でもある
            return BoundsSpace(renderer).TransformPoint(bounds.center);
        }
    }
}
