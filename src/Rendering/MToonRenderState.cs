using System;
using System.Collections.Generic;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>
    /// UniVRM MToonValidator (MIT) の移植。AlphaMode 等からブレンド・カリング・キーワードを決める。
    /// renderQueue は元の値へ戻す方針のためここでは決めない
    /// </summary>
    public struct MToonRenderState
    {
        private const int BlendOne = 1;
        private const int BlendZero = 0;
        internal const int BlendSrcAlpha = 5;
        internal const int BlendOneMinusSrcAlpha = 10;

        public int srcBlend;
        public int dstBlend;
        public int zWrite;
        public int alphaToMask;
        public int cullMode;
        public string renderType;
        public List<string> enabledKeywords;
        public List<string> disabledKeywords;

        public static MToonRenderState Resolve(int alphaMode, CullSide cullSide, int outlineMode, bool hasParameterMap)
        {
            var s = new MToonRenderState
            {
                srcBlend = BlendOne,
                dstBlend = BlendZero,
                zWrite = 1,
                cullMode = (int)cullSide,
                enabledKeywords = new List<string>(),
                disabledKeywords = new List<string>(),
            };

            switch (alphaMode)
            {
                case MToonProps.AlphaModeOpaque:
                    s.alphaToMask = 0;
                    s.renderType = "Opaque";
                    break;
                case MToonProps.AlphaModeCutout:
                    s.alphaToMask = 1;
                    s.renderType = "TransparentCutout";
                    break;
                case MToonProps.AlphaModeBlend:
                    s.srcBlend = BlendSrcAlpha;
                    s.dstBlend = BlendOneMinusSrcAlpha;
                    s.zWrite = 0;
                    s.renderType = "Transparent";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(alphaMode), alphaMode, "未対応のアルファモードです");
            }

            s.Toggle(MToonProps.KeywordAlphaTest, alphaMode == MToonProps.AlphaModeCutout);
            s.Toggle(MToonProps.KeywordAlphaBlend, alphaMode == MToonProps.AlphaModeBlend);
            s.Toggle(MToonProps.KeywordOutlineWorld, outlineMode == MToonProps.OutlineModeWorld);
            s.Toggle(MToonProps.KeywordOutlineScreen, outlineMode == MToonProps.OutlineModeScreen);
            s.Toggle(MToonProps.KeywordParameterMap, hasParameterMap);
            return s;
        }

        private static readonly string[] OwnKeywords =
        {
            MToonProps.KeywordAlphaTest,
            MToonProps.KeywordAlphaBlend,
            MToonProps.KeywordOutlineWorld,
            MToonProps.KeywordOutlineScreen,
            MToonProps.KeywordParameterMap,
        };

        public static bool IsOwnKeyword(string keyword) => Array.IndexOf(OwnKeywords, keyword) >= 0;

        /// <summary>
        /// シェーダーだけゲームのものへ戻されたマテリアルのキーワードから、MToon が付けたものを除く。
        /// 変換前 (previous) から持っていたものは元の値として残す
        /// </summary>
        public static string[] StripOwnKeywords(string[] current, string[] previous)
        {
            return StripOwnKeywords(current, previous, KeywordsSharedWithGame);
        }

        public static readonly string[] KeywordsSharedWithGame = { MToonProps.KeywordAlphaTest };

        public static string[] StripOwnKeywords(string[] current, string[] previous, string[] sharedWithGame)
        {
            var result = new List<string>(current.Length);
            foreach (var keyword in current)
            {
                if (Array.IndexOf(sharedWithGame, keyword) >= 0)
                {
                    if (Array.IndexOf(previous, keyword) >= 0)
                    {
                        result.Add(keyword);
                    }
                }
                else if (Array.IndexOf(OwnKeywords, keyword) < 0 || Array.IndexOf(previous, keyword) >= 0)
                {
                    result.Add(keyword);
                }
            }
            foreach (var keyword in sharedWithGame)
            {
                if (Array.IndexOf(previous, keyword) >= 0 && !result.Contains(keyword))
                {
                    result.Add(keyword);
                }
            }
            return result.ToArray();
        }

        private void Toggle(string keyword, bool enabled)
        {
            (enabled ? enabledKeywords : disabledKeywords).Add(keyword);
        }
    }
}

