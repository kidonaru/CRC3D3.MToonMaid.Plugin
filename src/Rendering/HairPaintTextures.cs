using System.Collections.Generic;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    internal sealed class HairPaintTextures
    {
        private sealed class Paint
        {
            public Texture2D texture;
            public TBodySkin owner;
            public readonly bool[] coverage = new bool[HairPaint.SourceSize * HairPaint.SourceSize];
            public readonly HashSet<bool[]> merged = new HashSet<bool[]>();
            public Color average;
            public Color main;
            public bool stale = true;
            public bool used;
        }

        private static readonly string[] TipLayers = { "照り返し", "裏照り返し", "肌照り返し" };
        // 場所で色が変わる髪では、影の層も根元や毛先の色付けに使われている。1 色の髪では陰影だけなので、重ねると面が平らにならない。
        private static readonly string[] GradientLayers = { "1影", "2影", "照り返し", "裏照り返し", "肌照り返し" };
        private static readonly Dictionary<Texture, Paint> Live = new Dictionary<Texture, Paint>();

        private readonly Dictionary<Texture, Paint> _paints = new Dictionary<Texture, Paint>();
        private readonly Dictionary<Color, Color> _mains = new Dictionary<Color, Color>();
        private readonly List<Texture> _removeBuffer = new List<Texture>();

        public static void MarkStale(Texture source)
        {
            if (source != null && Live.TryGetValue(source, out var paint))
                paint.stale = true;
        }

        public Texture Get(Texture source, bool[] coverage, TBodySkin skin)
        {
            if (!_paints.TryGetValue(source, out var paint))
            {
                paint = new Paint
                {
                    texture = new Texture2D(HairPaint.Size, HairPaint.Size, TextureFormat.RGBA32, false, true)
                    {
                        name = "MToonMaid_HairPaint",
                        wrapMode = TextureWrapMode.Clamp,
                        hideFlags = HideFlags.DontSave,
                    },
                    owner = skin,
                };
                _paints.Add(source, paint);
                Live[source] = paint;
            }
            paint.used = true;
            // 左右の結び髪は、1 枚の画像の別々の場所を使う。設定の色を塗る情報は、先に読み込まれた側だけが持つ。
            if (paint.merged.Add(coverage))
            {
                for (var i = 0; i < coverage.Length; i++)
                    paint.coverage[i] |= coverage[i];
                paint.stale = true;
            }

            var stale = paint.stale || !HairFillTextures.DetectsColorChanges;
            var pixels = stale ? Read(source) : null;
            if (stale)
                paint.average = HairPaint.MidtoneAverage(pixels, paint.coverage);
            var main = paint.average;
            var setting = SingleColor(skin);
            if (setting.HasValue && !_mains.TryGetValue(setting.Value, out main))
            {
                main = HairPaint.FlatColor(paint.average, setting.Value);
                _mains.Add(setting.Value, main);
            }
            if (!stale && main == paint.main)
                return paint.texture;

            pixels = pixels ?? Read(source);
            paint.texture.SetPixels32(setting.HasValue
                ? HairPaint.BuildFlat(pixels, paint.coverage, main, ReadLayers(paint.owner, TipLayers))
                : HairPaint.BuildGradient(pixels, paint.coverage, RenderSettings(paint.owner)));
            paint.texture.Apply(false);
            paint.main = main;
            paint.stale = false;
            return paint.texture;
        }

        public void EndScan()
        {
            _mains.Clear();
            _removeBuffer.Clear();
            foreach (var pair in _paints)
            {
                if (!pair.Value.used)
                    _removeBuffer.Add(pair.Key);
                pair.Value.used = false;
            }
            foreach (var source in _removeBuffer)
            {
                Release(source, _paints[source]);
                _paints.Remove(source);
            }
        }

        public void ReleaseAll()
        {
            foreach (var pair in _paints)
                Release(pair.Key, pair.Value);
            _paints.Clear();
            _mains.Clear();
        }

        private static void Release(Texture source, Paint paint)
        {
            Live.Remove(source);
            Object.Destroy(paint.texture);
        }

        private static Color? SingleColor(TBodySkin skin)
        {
            var data = BaseColorData(skin);
            if (data == null || (!data.gradaIsMugen && data.gradaColDef.gradaNum > 1))
                return null;
            var color = data.gradaColDef.multi_col.m_grada[0];
            var rgb = EyeColorHsl.ToColor(color.m_nMainHue, color.m_nMainChroma, color.m_nMainBrightness);
            return new Color(rgb.r, rgb.g, rgb.b);
        }

        private static Color32[] RenderSettings(TBodySkin skin)
        {
            var data = BaseColorData(skin);
            var set = FindTextureSet(skin, data);
            if (set == null)
                return null;
            // 陰影の描かれた下絵を灰色の無地に替え、ゲームに設定の色だけを塗らせる。灰色 128 の所に設定の色がそのまま出る。
            var gray = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            gray.SetPixels32(new[] { new Color32(128, 128, 128, 255) });
            gray.Apply(false);
            var colored = RenderTexture.GetTemporary(HairPaint.SourceSize, HairPaint.SourceSize, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            skin.MaterialMgr.m_infColTexMgr2.UpdateTexture(new InfinityColorTexMgr2.TextureSet
            {
                infColData = data,
                baseTex = gray,
                maskTex = set.maskTex,
                LoadMaskTextureFunc = set.LoadMaskTextureFunc,
                gradaColDatasIn = set.gradaColDatasIn,
                modifiedTex = colored,
            });
            var settings = Read(colored);
            RenderTexture.ReleaseTemporary(colored);
            Object.Destroy(gray);
            foreach (var tint in ReadLayers(skin, GradientLayers))
                HairPaint.AddTint(settings, tint);
            return settings;
        }

        private static List<Color32[]> ReadLayers(TBodySkin skin, string[] names)
        {
            // 重ねた後の画像からは読まない。地の色と色相の近い毛先は、影や光沢と見分けられない。
            var tints = new List<Color32[]>();
            var layers = skin.m_mp?.savedTexDatas;
            if (layers == null)
                return tints;
            foreach (var name in names)
            {
                if (!layers.TryGetValue(name, out var layer))
                    continue;
                var render = FindTextureSet(skin, layer?.savedInfColData)?.infnitColorTextureUpdate;
                if (render == null)
                    continue;
                var active = RenderTexture.active;
                var colored = render(true);
                RenderTexture.active = active;
                var tint = Read(colored);
                RenderTexture.ReleaseTemporary(colored);
                for (var i = 0; i < tint.Length; i++)
                    tint[i].a = (byte)(tint[i].a * Mathf.Clamp01(layer.savedMulAlpha));
                tints.Add(tint);
            }
            return tints;
        }

        private static InfinityColorTexMgr2.TextureSet FindTextureSet(TBodySkin skin, InfinityColorTexMgr2.InfColData data)
        {
            var sets = skin.MaterialMgr?.m_infColTexMgr2?.m_texSets;
            if (data == null || sets == null)
                return null;
            foreach (var set in sets.Values)
            {
                if (set.infColData == data)
                    return set;
            }
            return null;
        }

        private static InfinityColorTexMgr2.InfColData BaseColorData(TBodySkin skin)
        {
            var textures = skin.m_mp?.savedTexDatas;
            if (textures == null || !textures.TryGetValue("基本", out var texture))
                return null;
            var data = texture?.savedInfColData;
            return data != null && data.infColType == InfinityColorTexMgr2.InfColData.COLOR_TYPE.GRADA_COLOR
                && data.gradaColDef?.multi_col.m_grada?.Length > 0 ? data : null;
        }

        private static Color32[] Read(Texture source)
        {
            const int size = HairPaint.SourceSize;
            var active = RenderTexture.active;
            var small = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(source, small);
            RenderTexture.active = small;
            var reader = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            reader.ReadPixels(new Rect(0f, 0f, size, size), 0, 0, false);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(small);
            var pixels = reader.GetPixels32();
            Object.Destroy(reader);
            return pixels;
        }
    }
}
