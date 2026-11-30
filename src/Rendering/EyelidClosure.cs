using System;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>顔のブレンド値からまぶたの閉じ具合を求める。</summary>
    public static class EyelidClosure
    {
        /// <summary>
        /// rows は顔タイプごとの eyeclose 系のブレンド番号。番号 0 は未登録で、現在の顔タイプ以外の行は 0 の値を持つこと。
        /// 正の値を合計して 0〜1 で返す。rows が null なら 0。負の値と NaN は数えない。
        /// </summary>
        public static float Sum(int[][] rows, Func<int, float> blendValue)
        {
            if (rows == null)
            {
                return 0f;
            }
            // 現在の顔タイプの行だけを選ぶ案は採らない。選択値が非公開で、CRC の TMorphSkin では別のフィールドになる。
            var sum = 0f;
            foreach (var row in rows)
            {
                if (row == null)
                {
                    continue;
                }
                foreach (var index in row)
                {
                    if (index == 0)
                    {
                        continue;
                    }
                    var v = blendValue(index);
                    // 全値を無条件に足す案は採らない。NaN でハイライトが消え、負の値で閉じ具合が減る。
                    if (v > 0f)
                    {
                        sum += v;
                    }
                }
            }
            return Math.Min(sum, 1f);
        }
    }
}
