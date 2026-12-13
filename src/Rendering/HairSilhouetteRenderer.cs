using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3.MToonMaid.Plugin
{
    internal sealed class HairSilhouetteRenderer : IDisposable
    {
        private const int HeadAccessoryId = 2;
        private static readonly int MaskId = Shader.PropertyToID("_CrcHairSilhouette");
        private static readonly int DepthId = Shader.PropertyToID("_CrcHairDepth");
        private static readonly int PartId = Shader.PropertyToID("_CrcHairPart");
        private readonly CommandBuffer _commands = new CommandBuffer { name = "MToonMaid_HairSilhouette" };
        private readonly Plane[] _planes = new Plane[6];
        private readonly List<Material> _materials = new List<Material>();
        private RenderTexture _mask;

        public void Draw(Camera camera, Dictionary<Maid, MaidMToonController>.ValueCollection controllers)
        {
            var part = HeadAccessoryId;
            GeometryUtility.CalculateFrustumPlanes(camera, _planes);
            foreach (var controller in controllers)
            {
                if (!controller.NeedsHairSilhouette)
                    continue;
                foreach (var (renderer, headAccessory) in controller.SilhouetteRenderers)
                {
                    if (renderer == null || !renderer.enabled || renderer.forceRenderingOff
                        || !renderer.gameObject.activeInHierarchy || (camera.cullingMask & (1 << renderer.gameObject.layer)) == 0
                        || !GeometryUtility.TestPlanesAABB(_planes, renderer.bounds))
                        continue;
                    if (part == HeadAccessoryId)
                        Begin(camera);
                    ++part;
                    _commands.SetGlobalFloat(PartId, headAccessory ? HeadAccessoryId : Mathf.Min(part, 254));
                    renderer.GetSharedMaterials(_materials);
                    for (var i = 0; i < _materials.Count; ++i)
                    {
                        var material = _materials[i];
                        if (material == null)
                            continue;
                        var pass = material.FindPass("CrcHairSilhouette");
                        if (pass >= 0)
                            _commands.DrawRenderer(renderer, material, i, pass);
                    }
                }
            }
            if (part > HeadAccessoryId)
            {
                Graphics.ExecuteCommandBuffer(_commands);
                Shader.SetGlobalTexture(MaskId, _mask);
                Shader.SetGlobalTexture(DepthId, _mask, RenderTextureSubElement.Depth);
            }
            else if (_mask != null)
            {
                ReleaseMask();
            }
        }

        private void Begin(Camera camera)
        {
            var w = camera.scaledPixelWidth;
            var h = camera.scaledPixelHeight;
            if (_mask != null && (_mask.width != w || _mask.height != h))
                ReleaseMask();
            if (_mask == null)
            {
                // 肌に密着した布の前後関係を保つ。
                _mask = new RenderTexture(w, h, 24, RenderTextureFormat.R8, RenderTextureReadWrite.Linear)
                {
                    name = "MToonMaid_HairSilhouette",
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.DontSave,
                };
            }
            if (!_mask.IsCreated())
                _mask.Create();
            // 通常の深度パスから外れる半透明の前髪も含め、全員分の外形を一枚に描く。
            _commands.Clear();
            _commands.SetRenderTarget(_mask);
            _commands.ClearRenderTarget(true, true, Color.clear);
            _commands.SetViewProjectionMatrices(camera.worldToCameraMatrix, camera.projectionMatrix);
        }

        private void ReleaseMask()
        {
            Shader.SetGlobalTexture(MaskId, null);
            Shader.SetGlobalTexture(DepthId, null);
            _commands.Clear();
            _materials.Clear();
            if (_mask == null)
                return;
            _mask.Release();
            UnityEngine.Object.Destroy(_mask);
            _mask = null;
        }

        public void Dispose()
        {
            ReleaseMask();
            _commands.Release();
        }
    }
}
