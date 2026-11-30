using System;
using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>キャラ 1 人の MToon 化済みの白目に範囲と影の設定を書く。シェーダーの差し替えと復元は行わない。</summary>
    public sealed class MaidScleraShadow
    {
        private sealed class Target
        {
            public Material material;
            public IrisRect rect;
        }

        private readonly Maid _maid;
        private readonly Shader _mtoonShader;
        private readonly Action<string> _warn;
        private readonly List<Renderer> _rendererBuffer = new List<Renderer>();
        private readonly List<Material> _materialBuffer = new List<Material>();
        private readonly List<string> _materialNames = new List<string>();
        private readonly List<int[]> _eyeTriangles = new List<int[]>();
        private readonly Dictionary<long, IrisRect?> _rects = new Dictionary<long, IrisRect?>();
        private readonly List<Target> _targets = new List<Target>();
        private readonly List<Target> _foundTargets = new List<Target>();
        private bool _warned;

        /// <summary>直前の走査で範囲の取れた白目が 1 つでもあれば true。影が OFF のときは false。</summary>
        public bool IsFound => _targets.Count > 0;

        public MaidScleraShadow(Maid maid, Shader mtoonShader, Action<string> warn)
        {
            _maid = maid;
            _mtoonShader = mtoonShader;
            _warn = warn;
        }

        public void Scan(EyeSettings settings)
        {
            if (!settings.scleraShadowEnabled)
            {
                Clear();
                ClearRemainingRects();
                return;
            }
            _foundTargets.Clear();
            Find();
            foreach (var target in _targets)
            {
                if (target.material != null && !_foundTargets.Exists(found => found.material == target.material))
                    target.material.SetVector(MToonProps.ScleraRect, Vector4.zero);
            }
            _targets.Clear();
            _targets.AddRange(_foundTargets);
            _foundTargets.Clear();
            Apply(settings);
        }

        /// <summary>頭のスロットの MToon 化済みの白目のうち、範囲が残っているものを 0 に戻す。</summary>
        private void ClearRemainingRects()
        {
            // 前回の対象だけを消す案は採らない。走査の前に差された複製は対象に無く、範囲が残り続ける。
            var body = _maid != null ? _maid.body0 : null;
            var skin = body != null ? body.GetSlot(PartGroupRules.HeadSlot) : null;
            if (skin == null || skin.obj == null)
                return;
            skin.obj.GetComponentsInChildren(true, _rendererBuffer);
            foreach (var renderer in _rendererBuffer)
            {
                if (renderer == null)
                    continue;
                renderer.GetSharedMaterials(_materialBuffer);
                foreach (var material in _materialBuffer)
                {
                    if (material != null && material.shader == _mtoonShader
                        && EyeMaterialRules.IsScleraMaterialName(material.name)
                        && material.GetVector(MToonProps.ScleraRect) != Vector4.zero)
                        material.SetVector(MToonProps.ScleraRect, Vector4.zero);
                }
            }
        }

        private void Find()
        {
            var body = _maid != null ? _maid.body0 : null;
            var skin = body != null ? body.GetSlot(PartGroupRules.HeadSlot) : null;
            if (skin == null || skin.obj == null)
                return;
            skin.obj.GetComponentsInChildren(true, _rendererBuffer);
            foreach (var renderer in _rendererBuffer)
            {
                var smr = renderer as SkinnedMeshRenderer;
                if (smr == null || smr.sharedMesh == null)
                    continue;
                renderer.GetSharedMaterials(_materialBuffer);
                _materialNames.Clear();
                foreach (var material in _materialBuffer)
                    _materialNames.Add(material != null && material.shader == _mtoonShader ? material.name : null);
                var mesh = smr.sharedMesh;
                var selected = ScleraTargets.Select(_materialNames, index => TryGetRect(mesh, index, out _));
                foreach (var index in selected)
                {
                    TryGetRect(mesh, index, out var rect);
                    _foundTargets.Add(new Target { material = _materialBuffer[index], rect = rect });
                }
            }
        }

        private bool TryGetRect(Mesh mesh, int index, out IrisRect rect)
        {
            var key = ((long)mesh.GetInstanceID() << 32) | (uint)index;
            if (!_rects.TryGetValue(key, out var cached))
            {
                try
                {
                    cached = ComputeRect(mesh, index, out var computed) ? computed : (IrisRect?)null;
                }
                catch (Exception exception)
                {
                    // 記録せずに投げ直す案は採らない。同じメッシュの失敗を走査のたびに繰り返し、もう片方の白目も調べられない。
                    cached = null;
                    if (!_warned)
                    {
                        _warned = true;
                        _warn("白目の範囲を求められないため白目の影を描きません: " + exception.Message);
                    }
                }
                _rects[key] = cached;
            }
            rect = cached.GetValueOrDefault();
            return cached.HasValue;
        }

        private bool ComputeRect(Mesh mesh, int index, out IrisRect rect)
        {
            rect = default(IrisRect);
            if (index >= mesh.subMeshCount || EyeMaterialRules.RightEyeIndex >= mesh.subMeshCount
                || index <= EyeMaterialRules.RightEyeIndex)
                return false;
            var vertices = BindPoseVertices(mesh);
            var uv = mesh.uv;
            if (uv.Length != vertices.Length)
                return false;
            var positions = new float[vertices.Length * 3];
            var uvs = new float[uv.Length * 2];
            for (var i = 0; i < vertices.Length; i++)
            {
                positions[i * 3] = vertices[i].x;
                positions[i * 3 + 1] = vertices[i].y;
                positions[i * 3 + 2] = vertices[i].z;
                uvs[i * 2] = uv[i].x;
                uvs[i * 2 + 1] = uv[i].y;
            }
            _eyeTriangles.Clear();
            _eyeTriangles.Add(mesh.GetTriangles(EyeMaterialRules.LeftEyeIndex));
            _eyeTriangles.Add(mesh.GetTriangles(EyeMaterialRules.RightEyeIndex));
            return ScleraBounds.TryCompute(positions, uvs, _eyeTriangles, mesh.GetTriangles(index), out rect);
        }

        private Vector3[] BindPoseVertices(Mesh mesh)
        {
            // mesh.vertices だけを使う案は採らない。表情の適用後の頂点では走査時の表情に応じて範囲が変わる。
            var face = _maid.body0.Face;
            var original = face != null && face.morph != null ? face.morph.m_vOriVert : null;
            return original != null && original.Length == mesh.vertexCount ? original : mesh.vertices;
        }

        /// <summary>全白目に設定を適用する。影が OFF なら範囲を 0 に戻す。</summary>
        public void Apply(EyeSettings settings)
        {
            foreach (var target in _targets)
            {
                var material = target.material;
                if (material == null)
                    continue;
                if (!settings.scleraShadowEnabled)
                {
                    material.SetVector(MToonProps.ScleraRect, Vector4.zero);
                    continue;
                }
                var rect = target.rect;
                material.SetVector(MToonProps.ScleraRect, new Vector4(rect.x, rect.y, rect.width, rect.height));
                material.SetColor(MToonProps.ScleraColor, settings.scleraColorOverride
                    ? new Color(settings.scleraColor.r, settings.scleraColor.g, settings.scleraColor.b, 1f)
                    : new Color(1f, 1f, 1f, 0f));
                material.SetFloat(MToonProps.ScleraShadow, settings.scleraShadow);
                material.SetColor(MToonProps.ScleraShadowColor,
                    new Color(settings.scleraShadowColor.r, settings.scleraShadowColor.g, settings.scleraShadowColor.b, 1f));
                material.SetFloat(MToonProps.ScleraShadowHeight, settings.scleraShadowHeight);
                material.SetFloat(MToonProps.ScleraShadowSoftness, settings.scleraShadowSoftness);
                material.SetFloat(MToonProps.ScleraShadowBend, settings.scleraShadowBend);
                material.SetFloat(MToonProps.ScleraShadowRoll, settings.scleraShadowRoll);
                material.SetFloat(MToonProps.ScleraLidFollow, settings.scleraLidFollow);
            }
        }

        /// <summary>描画直前に全白目のまぶたの閉じ具合（0〜1）を書く。</summary>
        public void UpdateLid(float closure)
        {
            foreach (var target in _targets)
            {
                if (target.material != null)
                    target.material.SetFloat(MToonProps.EyeLidClose, closure);
            }
        }

        /// <summary>全白目の範囲を 0 に戻し、対象を外す。</summary>
        public void Clear()
        {
            foreach (var target in _targets)
            {
                if (target.material != null)
                    target.material.SetVector(MToonProps.ScleraRect, Vector4.zero);
            }
            _targets.Clear();
            _foundTargets.Clear();
        }

        /// <summary>マテリアルへ書かず、対象と範囲のキャッシュを捨てる。復元が必要なら先に Clear を呼ぶ。</summary>
        public void Forget()
        {
            _targets.Clear();
            _foundTargets.Clear();
            _rects.Clear();
            _rendererBuffer.Clear();
            _materialBuffer.Clear();
            _materialNames.Clear();
            _eyeTriangles.Clear();
        }
    }
}
