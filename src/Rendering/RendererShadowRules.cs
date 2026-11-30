using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>Renderer の影設定を書くか・戻す値の決め方。</summary>
    public static class RendererShadowRules
    {
        public static bool ShouldWrite<T>(T desired, T current)
        {
            return !EqualityComparer<T>.Default.Equals(desired, current);
        }

        /// <summary>設定の ON/OFF が元の状態と同じなら元のモードを返し、違えば on / off を返す。</summary>
        public static T ResolveCastMode<T>(bool cast, T original, bool originalCasts, T on, T off)
        {
            // 常に on / off を書く案は採らない。モデルが指定した TwoSided / ShadowsOnly を既定のままでも潰す
            if (cast == originalCasts)
                return original;
            return cast ? on : off;
        }

        /// <summary>今の値が前回書いた値のままなら元の値、他者が書き換えていればその値を返す。</summary>
        public static T ResolveRestore<T>(T current, T lastWritten, T original)
        {
            return EqualityComparer<T>.Default.Equals(current, lastWritten) ? original : current;
        }
    }
}
