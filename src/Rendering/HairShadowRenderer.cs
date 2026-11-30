using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>キャラ 1 人分の前髪の深度マップを描き、顔の MToon マテリアルへ渡す。</summary>
    public sealed class HairShadowRenderer : IDisposable
    {
        private const int DepthBits = 16;
        private const float RadiusScale = 1.2f;
        public const string HairFrontSlot = "hairF";

        private static readonly int CasterTexId = Shader.PropertyToID(MToonProps.CasterTex);
        private static readonly int CasterTexStId = Shader.PropertyToID(MToonProps.CasterTexSt);
        private static readonly int CasterCutoffId = Shader.PropertyToID(MToonProps.CasterCutoff);
        private static readonly int CasterAlphaId = Shader.PropertyToID(MToonProps.CasterAlpha);
        private static readonly int ColorId = Shader.PropertyToID(MToonProps.Color);
        private static readonly int CasterMatrixId = Shader.PropertyToID(MToonProps.CasterMatrix);
        private static readonly int HairShadowTexId = Shader.PropertyToID(MToonProps.HairShadowTex);
        private static readonly int HairShadowMatrixRow0Id = Shader.PropertyToID(MToonProps.HairShadowMatrixRow0);
        private static readonly int HairShadowMatrixRow1Id = Shader.PropertyToID(MToonProps.HairShadowMatrixRow1);
        private static readonly int HairShadowMatrixRow2Id = Shader.PropertyToID(MToonProps.HairShadowMatrixRow2);
        private static readonly int HairShadowStrengthId = Shader.PropertyToID(MToonProps.HairShadowStrength);
        private static readonly int HairShadowSoftnessId = Shader.PropertyToID(MToonProps.HairShadowSoftness);
        private static readonly int MainTexId = Shader.PropertyToID(MToonProps.MainTex);
        private static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        private static readonly int AlphaModeId = Shader.PropertyToID(MToonProps.AlphaMode);

        private readonly Material _casterMaterial;
        private readonly CommandBuffer _commands = new CommandBuffer { name = "MToonMaid_HairShadow" };
        private readonly List<Renderer> _rendererBuffer = new List<Renderer>();
        private readonly List<Material> _materialBuffer = new List<Material>();
        private readonly List<TBodySkin> _skinBuffer = new List<TBodySkin>();
        private RenderTexture _texture;

        public HairShadowRenderer(Shader casterShader)
        {
            _casterMaterial = new Material(casterShader) { name = "MToonMaid_HairShadowCaster", hideFlags = HideFlags.DontSave };
        }

        /// <summary>描けたら true。頭・前髪・受け手・光の向き・影の濃さが有効でなければ false。</summary>
        public bool Render(Maid maid, GroupSettings face, List<Material> faceMaterials, HairShadowLight light)
        {
            var body = maid.body0;
            var head = body != null ? body.trsHead : null;
            var headRenderer = HeadFrame.FindHeadRenderer(body);
            if (head == null || headRenderer == null || faceMaterials.Count == 0)
                return false;
            var strength = HairShadowProjection.LinkedStrength(face.hairShadow, light.castsShadows, light.shadowStrength);
            if (strength <= 0f || !CollectHairRenderers(body))
                return false;
            var toLight = face.hairShadowMode == HairShadowMode.Light ? light.toLight : ToArray(HeadFrame.FaceForward(head));
            if (toLight == null)
                return false;

            // ワールドの AABB は採らない。頭の回転で影マップの解像度が脈動する。
            var bounds = HeadFrame.MeshBounds(headRenderer);
            if (bounds == null)
                return false;
            var radius = bounds.Value.extents.magnitude * MaxAbs(HeadFrame.BoundsSpace(headRenderer).lossyScale) * RadiusScale;
            if (!(radius > 0f) || float.IsInfinity(radius))
                return false;
            // 頭ボーンの原点は採らない。首寄りにあるため、投影の余白が片側で削れる。
            var center = HeadFrame.Center(headRenderer, bounds.Value);
            var projection = HairShadowProjection.Create(ToArray(center), toLight, ToArray(HeadFrame.HeadTop(head)), ToArray(HeadFrame.FaceForward(head)), radius);
            var worldToShadow = ToMatrix(projection);
            var sampleMatrix = ToMatrix(HairShadowProjection.Offset(projection, ToArray(WorldOffset(face, head))));
            DrawCasters(worldToShadow, ToMatrix(HairShadowProjection.ToClip(projection)), HairShadowProjection.ClampResolution(face.hairShadowResolution));
            var softness = ClampFinite(face.hairShadowSoftness, 0f, GroupSettings.MaxHairShadowSoftness);
            foreach (var material in faceMaterials)
            {
                material.SetTexture(HairShadowTexId, _texture);
                SetSampleMatrix(material, sampleMatrix);
                material.SetFloat(HairShadowStrengthId, strength);
                material.SetFloat(HairShadowSoftnessId, softness);
            }
            return true;
        }

        /// <summary>顔のマテリアルから前髪の影の参照と値を外す。</summary>
        public static void Clear(List<Material> faceMaterials)
        {
            foreach (var material in faceMaterials)
                Clear(material);
        }

        /// <summary>1 つのマテリアルから前髪の影の参照と値を外す。null なら何もしない。</summary>
        public static void Clear(Material material)
        {
            if (material == null)
                return;
            material.SetFloat(HairShadowStrengthId, 0f);
            material.SetTexture(HairShadowTexId, null);
            SetSampleMatrix(material, Matrix4x4.identity);
            material.SetFloat(HairShadowSoftnessId, 0f);
        }

        /// <summary>顔のマテリアルへ、ワールド → (u, v, 深度) の行列を 3 つの行のベクトルで書く</summary>
        public static void SetSampleMatrix(Material material, Matrix4x4 matrix)
        {
            // SetMatrix は採らない。行列は Properties に書けず、SRP Batcher のマテリアルの定数に載る保証が無い
            material.SetVector(HairShadowMatrixRow0Id, matrix.GetRow(0));
            material.SetVector(HairShadowMatrixRow1Id, matrix.GetRow(1));
            material.SetVector(HairShadowMatrixRow2Id, matrix.GetRow(2));
        }

        public void Dispose()
        {
            _commands.Release();
            ReleaseTexture();
            UnityEngine.Object.Destroy(_casterMaterial);
        }

        /// <summary>頭の傾きに追従する影のずらし量（ワールドの m）。</summary>
        private static Vector3 WorldOffset(GroupSettings face, Transform head)
        {
            const float max = GroupSettings.MaxHairShadowOffset;
            return HeadFrame.MaidRight(head) * ClampFinite(face.hairShadowOffsetX, -max, max)
                + HeadFrame.HeadTop(head) * ClampFinite(face.hairShadowOffsetY, -max, max);
        }

        private static float ClampFinite(float value, float min, float max)
        {
            // Mathf.Clamp だけは採らない。設定ファイルの NaN が行列やぼかしへ流れる。
            return float.IsNaN(value) ? 0f : Mathf.Clamp(value, min, max);
        }

        /// <summary>表示中の前髪の Renderer があるか。描画資源を確保せずに調べる。</summary>
        public static bool HasVisibleHairFront(TBody body, List<TBodySkin> skins, List<Renderer> renderers)
        {
            if (body == null)
                return false;
            CharacterSlots.CollectSkins(body, skins);
            foreach (var skin in skins)
            {
                if (skin.Category != HairFrontSlot)
                    continue;
                skin.obj.GetComponentsInChildren(true, renderers);
                foreach (var renderer in renderers)
                {
                    if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                        return true;
                }
            }
            return false;
        }

        private bool CollectHairRenderers(TBody body)
        {
            _rendererBuffer.Clear();
            CharacterSlots.CollectSkins(body, _skinBuffer);
            foreach (var skin in _skinBuffer)
            {
                if (skin.Category != HairFrontSlot)
                    continue;
                foreach (var renderer in skin.obj.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                        _rendererBuffer.Add(renderer);
                }
            }
            return _rendererBuffer.Count > 0;
        }

        private void DrawCasters(Matrix4x4 worldToShadow, Matrix4x4 clip, int resolution)
        {
            EnsureTexture(resolution);
            _commands.Clear();
            _commands.SetRenderTarget(_texture);
            _commands.ClearRenderTarget(true, true, Color.white);
            // GL.GetGPUProjectionMatrix は採らない。CommandBuffer で二重に補正され、影マップが上下反転する。
            _commands.SetViewProjectionMatrices(Matrix4x4.identity, clip);
            _commands.SetGlobalMatrix(CasterMatrixId, worldToShadow);
            foreach (var renderer in _rendererBuffer)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                renderer.GetSharedMaterials(_materialBuffer);
                for (var i = 0; i < _materialBuffer.Count; i++)
                {
                    var material = _materialBuffer[i];
                    if (material == null)
                        continue;
                    var texture = material.HasProperty(MainTexId) ? material.GetTexture(MainTexId) : null;
                    var scale = texture != null ? material.GetTextureScale(MainTexId) : Vector2.one;
                    var offset = texture != null ? material.GetTextureOffset(MainTexId) : Vector2.zero;
                    _commands.SetGlobalTexture(CasterTexId, texture != null ? texture : Texture2D.whiteTexture);
                    _commands.SetGlobalVector(CasterTexStId, new Vector4(scale.x, scale.y, offset.x, offset.y));
                    _commands.SetGlobalFloat(CasterCutoffId, IsCutout(material) && material.HasProperty(CutoffId) ? material.GetFloat(CutoffId) : -1f);
                    _commands.SetGlobalFloat(CasterAlphaId, material.HasProperty(ColorId) ? material.GetColor(ColorId).a : 1f);
                    _commands.DrawRenderer(renderer, _casterMaterial, i, 0);
                }
            }
            Graphics.ExecuteCommandBuffer(_commands);
        }

        private void EnsureTexture(int resolution)
        {
            if (_texture != null && _texture.width != resolution)
                ReleaseTexture();
            if (_texture != null && _texture.IsCreated())
                return;
            if (_texture == null)
            {
                _texture = new RenderTexture(resolution, resolution, DepthBits, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear)
                {
                    name = "MToonMaid_HairShadow",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false,
                    hideFlags = HideFlags.DontSave,
                };
            }
            _texture.Create();
        }

        private void ReleaseTexture()
        {
            if (_texture == null)
                return;
            _texture.Release();
            UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }

        private static bool IsCutout(Material material)
        {
            if (material.HasProperty(AlphaModeId) && material.shader.name == MToonProps.ShaderName)
                return material.GetInt(AlphaModeId) == MToonProps.AlphaModeCutout;
            return material.IsKeywordEnabled(MToonProps.KeywordAlphaTest);
        }

        private static float MaxAbs(Vector3 value) => Mathf.Max(Mathf.Abs(value.x), Mathf.Max(Mathf.Abs(value.y), Mathf.Abs(value.z)));
        private static float[] ToArray(Vector3 value) => new[] { value.x, value.y, value.z };

        private static Matrix4x4 ToMatrix(float[] matrix)
        {
            var result = new Matrix4x4();
            for (var row = 0; row < 4; row++)
                result.SetRow(row, new Vector4(matrix[row * 4], matrix[row * 4 + 1], matrix[row * 4 + 2], matrix[row * 4 + 3]));
            return result;
        }
    }
}
