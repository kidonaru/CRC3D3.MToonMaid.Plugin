using System;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>差し替える前の瞳とハイライトのシェーダー・描画キュー。</summary>
    public sealed class EyeMaterialBackup
    {
        public Shader shader;
        public int renderQueue;
    }

    /// <summary>瞳とハイライトの差し替え・復元・設定の適用と、虹彩の範囲の読み戻しを行う。</summary>
    public sealed class EyeConverter : IDisposable
    {
        private Texture2D _readback;
        private byte[] _alpha;

        public Shader EyeShader { get; }
        public Shader HiddenShader { get; }
        public Shader EyeHiShader { get; }

        public EyeConverter(Shader eye, Shader hidden, Shader eyeHi)
        {
            EyeShader = eye;
            HiddenShader = hidden;
            EyeHiShader = eyeHi;
        }

        public EyeMaterialBackup ToEye(Material m) => Replace(m, EyeShader);

        /// <summary>差し替える前のシェーダーと描画キューを返す。</summary>
        public static EyeMaterialBackup Replace(Material m, Shader shader)
        {
            var backup = new EyeMaterialBackup { shader = m.shader, renderQueue = m.renderQueue };
            SetShader(m, shader, backup.renderQueue);
            return backup;
        }

        public static void SetShader(Material m, Shader shader, int renderQueue)
        {
            m.shader = shader;
            m.renderQueue = renderQueue;
        }

        public void Restore(Material m, EyeMaterialBackup backup) => SetShader(m, backup.shader, backup.renderQueue);

        public static void Apply(Material m, EyeSettings s)
        {
            m.SetFloat(MToonProps.EyeUpperShadow, s.upperShadow);
            m.SetColor(MToonProps.EyeUpperShadowColor, ToColor(s.upperShadowColor));
            m.SetFloat(MToonProps.EyeUpperShadowHeight, s.upperShadowHeight);
            m.SetFloat(MToonProps.EyeUpperShadowSoftness, s.upperShadowSoftness);
            m.SetFloat(MToonProps.EyeLowerGlow, s.lowerGlow);
            m.SetColor(MToonProps.EyeLowerGlowColor, ToColor(s.lowerGlowColor));
            m.SetFloat(MToonProps.EyeLowerGlowHeight, s.lowerGlowHeight);
            m.SetFloat(MToonProps.EyeLowerGlowSoftness, s.lowerGlowSoftness);

            // 個数に合わせて短い配列を渡す案は採らない。SetVectorArray は最初の配列長より長くできない。
            var packed = EyeHighlightArrays.Pack(s);
            m.SetFloat(MToonProps.EyeHighlightCount, EyeHighlightArrays.ClampCount(s.highlights.Count));
            m.SetVectorArray(MToonProps.EyeHighlightShape, packed.shapes);
            m.SetVectorArray(MToonProps.EyeHighlightParams, packed.parameters);
            m.SetVectorArray(MToonProps.EyeHighlightColor, packed.colors);
            m.SetVectorArray(MToonProps.EyeHighlightGlow, packed.glows);
            m.SetVectorArray(MToonProps.EyeHighlightHsv, packed.hsv);
            m.SetFloat(MToonProps.EyeParallax, s.parallax);
            m.SetFloat(MToonProps.EyeLidFollow, s.lidFollow);
            m.SetFloat(MToonProps.EyeLidCenter, s.lidCenter);
            m.SetFloat(MToonProps.EyeHighlightLightInfluence, s.highlightLightInfluence);
            m.SetFloat(MToonProps.EyeIrisLightInfluence, s.irisLightInfluence);
            m.SetFloat(MToonProps.EyeIrisLuster, s.irisLuster);
            m.SetFloat(MToonProps.EyeUseIrisHsv, s.useIrisHsv ? 1f : 0f);
            m.SetVector(MToonProps.EyeIrisTint, new Vector4(s.irisShadowTint, s.irisReflectionTint, 0f, 0f));
            m.SetVector(MToonProps.EyeIrisShadowHsv, EyeHighlightArrays.PackHsv(s.shadowOffset));
            m.SetVector(MToonProps.EyeIrisReflectionHsv, EyeHighlightArrays.PackHsv(s.reflectionOffset));
        }

        public static void ApplyEyeHi(Material m, EyeSettings s)
            => m.SetFloat(MToonProps.EyeHighlightLightInfluence, s.highlightLightInfluence);

        public static void SetIrisRect(Material m, IrisRect r)
            => m.SetVector(MToonProps.EyeIrisRect, new Vector4(r.x, r.y, r.width, r.height));

        /// <summary>closure はまぶたを閉じた割合（0〜1）。</summary>
        public static void SetLidClosure(Material m, float closure) => m.SetFloat(MToonProps.EyeLidClose, closure);

        public static void SetGaze(Material m, Vector3 gaze) => m.SetVector(MToonProps.EyeGaze, gaze);

        /// <summary>right / up は顔を正面から見た右・上のワールド方向。ゼロなら視差を付けない。</summary>
        public static void SetHeadAxes(Material m, Vector3 right, Vector3 up)
        {
            m.SetVector(MToonProps.EyeHeadRight, right);
            m.SetVector(MToonProps.EyeHeadUp, up);
        }

        /// <summary>GPU から同期で虹彩の範囲を読む。見つからなければ false を返し、rect は UV 全体。</summary>
        public bool TryReadIrisRect(Texture texture, out IrisRect rect)
        {
            if (texture == null)
            {
                rect = IrisRect.Full;
                return false;
            }
            const int size = IrisBounds.SampleSize;
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(texture, rt);
                RenderTexture.active = rt;
                if (_readback == null)
                {
                    _readback = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                    _alpha = new byte[size * size];
                }
                _readback.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                var pixels = _readback.GetPixels32();
                for (var i = 0; i < pixels.Length; i++)
                    _alpha[i] = pixels[i].a;
                return IrisBounds.TryCompute(_alpha, size, size, IrisBounds.Threshold, out rect);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        public void Dispose()
        {
            if (_readback != null)
            {
                UnityEngine.Object.Destroy(_readback);
                _readback = null;
            }
        }

        private static Color ToColor(ColorData c) => new Color(c.r, c.g, c.b, c.a);
    }
}
