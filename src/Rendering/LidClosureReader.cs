using System;
using UnityEngine;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>顔の表情と瞬きからまぶたを閉じた割合を読む。キャラごとに 1 個持つ。</summary>
    public sealed class LidClosureReader
    {
        private TMorphSkin _morph;
        private Func<int, float> _blendValue;

        /// <summary>0〜1 の閉じ具合を返す。顔のモーフが無ければゼロ。</summary>
        public float Read(TBody body)
        {
            var morph = body != null && body.Face != null ? body.Face.morph : null;
            if (morph == null)
                return 0f;
            if (morph != _morph)
            {
                _morph = morph;
                _blendValue = morph.GetBlendValues;
            }
            var expression = EyelidClosure.Sum(morph.BlendDataIdx_EyeClose, _blendValue);
            return Mathf.Clamp01(Mathf.Max(expression, morph.EyeMabataki));
        }
    }
}
