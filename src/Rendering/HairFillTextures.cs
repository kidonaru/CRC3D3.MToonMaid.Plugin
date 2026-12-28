using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    internal sealed class HairFillTextures
    {
        private sealed class Fill
        {
            public RenderTexture texture;
            public int colorVersion;
            public bool used;
        }

        private const int MaxSize = 512;
        private static readonly int TexelId = Shader.PropertyToID("_Texel");
        private static readonly int SourceId = Shader.PropertyToID("_Source");

        private static Material _material;
        private static Harmony _harmony;
        private static int _colorVersion;

        private readonly Dictionary<Texture, Fill> _fills = new Dictionary<Texture, Fill>();
        private readonly List<Texture> _removeBuffer = new List<Texture>();

        public static bool DetectsColorChanges => _harmony != null;

        public static void Install(Shader shader)
        {
            if (shader == null || _material != null)
                return;
            _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID + ".hairfill");
            try
            {
                harmony.Patch(AccessTools.Method(typeof(InfinityColorTexMgr2), nameof(InfinityColorTexMgr2.UpdateTexture)),
                    postfix: new HarmonyMethod(typeof(HairFillTextures), nameof(OnColorUpdated)));
                harmony.Patch(AccessTools.Method(typeof(TexLay.LayMgr), nameof(TexLay.LayMgr.Update)),
                    postfix: new HarmonyMethod(typeof(HairFillTextures), nameof(OnLayersComposed)));
                _harmony = harmony;
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Plugin.Log.LogWarning($"髪色の変更を検知できないため、髪の塗りの色を走査のたびに作り直します: {e}");
            }
        }

        public static void Uninstall()
        {
            _harmony?.UnpatchSelf();
            _harmony = null;
            if (_material != null)
                UnityEngine.Object.Destroy(_material);
            _material = null;
        }

        private static void OnColorUpdated(InfinityColorTexMgr2.TextureSet texSet)
        {
            _colorVersion++;
            HairPaintTextures.MarkStale(texSet.modifiedTex);
        }

        private static void OnLayersComposed(TexLay.LayMgr __instance) => HairPaintTextures.MarkStale(__instance.rtBase);

        public Texture Get(Texture source)
        {
            if (_material == null)
                return source;
            if (!_fills.TryGetValue(source, out var fill))
                _fills.Add(source, fill = new Fill());
            fill.used = true;
            if (fill.texture == null || !fill.texture.IsCreated() || fill.colorVersion != _colorVersion || !DetectsColorChanges)
                Bake(source, fill);
            return fill.texture;
        }

        public void ReleaseUnused()
        {
            _removeBuffer.Clear();
            foreach (var pair in _fills)
            {
                if (!pair.Value.used)
                    _removeBuffer.Add(pair.Key);
                pair.Value.used = false;
            }
            foreach (var source in _removeBuffer)
            {
                Release(_fills[source]);
                _fills.Remove(source);
            }
        }

        public void ReleaseAll()
        {
            foreach (var fill in _fills.Values)
                Release(fill);
            _fills.Clear();
        }

        private static void Bake(Texture source, Fill fill)
        {
            var width = Mathf.Min(source.width, MaxSize);
            var height = Mathf.Min(source.height, MaxSize);
            if (fill.texture == null)
            {
                fill.texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "MToonMaid_HairFill",
                    wrapMode = source.wrapMode,
                    hideFlags = HideFlags.DontSave,
                };
            }
            var active = RenderTexture.active;
            var interior = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGBHalf, 0)
            {
                sRGB = false,
                useMipMap = true,
                autoGenerateMips = true,
            });
            interior.filterMode = FilterMode.Bilinear;
            _material.SetVector(TexelId, new Vector4(1f / width, 1f / height));
            _material.SetTexture(SourceId, source);
            Graphics.Blit(source, interior, _material, 0);
            Graphics.Blit(interior, fill.texture, _material, 1);
            RenderTexture.ReleaseTemporary(interior);
            RenderTexture.active = active;
            fill.colorVersion = _colorVersion;
        }

        private static void Release(Fill fill)
        {
            if (fill.texture == null)
                return;
            fill.texture.Release();
            UnityEngine.Object.Destroy(fill.texture);
        }
    }
}
