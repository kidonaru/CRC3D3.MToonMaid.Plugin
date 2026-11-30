using System;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>虹彩の先頭色を読み書きする。左右の選択はプラグインのキャラ設定に保持する。</summary>
    public static class MaidEyeColor
    {
        public static EyeColorSide GetSide(MaidSettings settings)
        {
            return settings.eyeColorSide;
        }

        /// <summary>左右へ切り替えると左の値を右へ写す。右の色は失われる。</summary>
        public static void SetSide(Maid maid, MaidSettings settings, EyeColorSide side)
        {
            settings.eyeColorSide = side;
            if (side == EyeColorSide.Both)
            {
                Set(maid, EyeColorSide.Right, Read(maid, EyeColorSide.Left));
                maid.body0.UpdateInfinityColorAndAlphaMaskTrans();
            }
        }

        /// <summary>左右の値が異なるのに左右が選ばれていれば、設定を右にして返す。</summary>
        public static EyeColorSide ResolveAndStoreSide(Maid maid, MaidSettings settings)
        {
            var side = EyeColorSides.ResolveSide(GetSide(settings), Read(maid, EyeColorSide.Left), Read(maid, EyeColorSide.Right));
            settings.eyeColorSide = side;
            return side;
        }

        public static EyeColorSnapshot ReadSnapshot(Maid maid, MaidSettings settings)
        {
            return new EyeColorSnapshot
            {
                left = Read(maid, EyeColorSide.Left),
                right = Read(maid, EyeColorSide.Right),
                side = GetSide(settings),
            };
        }

        /// <summary>左右の値と選択を控えのまま戻す。値を丸めず、左を右へ写さない。</summary>
        public static void Restore(Maid maid, MaidSettings settings, EyeColorSnapshot snapshot)
        {
            settings.eyeColorSide = snapshot.side;
            Set(maid, EyeColorSide.Left, snapshot.left);
            Set(maid, EyeColorSide.Right, snapshot.right);
            maid.body0.UpdateInfinityColorAndAlphaMaskTrans();
        }

        /// <summary>左右では左の値を返す。虹彩が利用できない場合は例外を投げる。</summary>
        public static EyeColorValues Read(Maid maid, EyeColorSide side)
        {
            var c = GetIris(maid, side).gradaColDef.multi_col.m_grada[0];
            return new EyeColorValues
            {
                mainHue = c.m_nMainHue,
                mainChroma = c.m_nMainChroma,
                mainBrightness = c.m_nMainBrightness,
                mainContrast = c.m_nMainContrast,
                shadowRate = c.m_nShadowRate,
                shadowHue = c.m_nShadowHue,
                shadowChroma = c.m_nShadowChroma,
                shadowBrightness = c.m_nShadowBrightness,
                shadowContrast = c.m_nShadowContrast,
            };
        }

        /// <summary>範囲へ丸めて書く。左右では両目へ書いた後に描画へ反映する。</summary>
        public static void Write(Maid maid, EyeColorSide side, EyeColorValues values)
        {
            var v = values.Clamped();
            if (side != EyeColorSide.Right)
            {
                Set(maid, EyeColorSide.Left, v);
            }
            if (side != EyeColorSide.Left)
            {
                Set(maid, EyeColorSide.Right, v);
            }
            maid.body0.UpdateInfinityColorAndAlphaMaskTrans();
        }

        private static void Set(Maid maid, EyeColorSide side, EyeColorValues v)
        {
            var data = GetIris(maid, side);
            var grada = data.gradaColDef.multi_col.m_grada;
            // 新しい PartsColor は採らない。m_bUse など編集対象外の値が失われる。
            var c = grada[0];
            c.m_nMainHue = v.mainHue;
            c.m_nMainChroma = v.mainChroma;
            c.m_nMainBrightness = v.mainBrightness;
            c.m_nMainContrast = v.mainContrast;
            c.m_nShadowRate = v.shadowRate;
            c.m_nShadowHue = v.shadowHue;
            c.m_nShadowChroma = v.shadowChroma;
            c.m_nShadowBrightness = v.shadowBrightness;
            c.m_nShadowContrast = v.shadowContrast;
            grada[0] = c;
            data.dut = true;
        }

        private static InfinityColorTexMgr2.InfColData GetIris(Maid maid, EyeColorSide side)
        {
            if (!CharacterEyeColor.TryGetIris(maid, side == EyeColorSide.Right ? MPN.eye_r : MPN.eye, out var data))
            {
                throw new InvalidOperationException("瞳の虹彩の先頭色を取得できません。");
            }
            return data;
        }
    }
}
