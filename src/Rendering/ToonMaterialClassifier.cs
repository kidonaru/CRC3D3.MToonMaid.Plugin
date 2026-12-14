using System;

namespace CRC3D3.MToonMaid.Plugin
{
    public readonly struct GameMaterialInfo
    {
        public string ShaderName { get; }
        public string MaterialName { get; }
        public string[] Keywords { get; }
        public float SrcBlend { get; }
        public float DstBlend { get; }
        public float ZWrite { get; }
        public int RenderQueue { get; }

        public GameMaterialInfo(string shaderName, string materialName, string[] keywords,
            float srcBlend, float zWrite, int renderQueue, float dstBlend = 0f)
        {
            ShaderName = shaderName;
            MaterialName = materialName;
            Keywords = keywords ?? Array.Empty<string>();
            SrcBlend = srcBlend;
            DstBlend = dstBlend;
            ZWrite = zWrite;
            RenderQueue = renderQueue;
        }
    }

    public static class ToonMaterialClassifier
    {
        public static bool IsTarget(GameMaterialInfo m, string slotCategory = null, float celTone = 0f)
        {
            if (m.ShaderName != MToonProps.GameShaderName && !HasOutline(m))
                return false;
            if (m.SrcBlend == 1f && m.ZWrite == 1f)
                return true;
            return PartGroupRules.UsesSheerClothShading(slotCategory) && celTone > 0f && m.RenderQueue > 2500
                && AlphaMode(m) == MToonProps.AlphaModeBlend;
        }

        public static int AlphaMode(GameMaterialInfo m)
        {
            if (IsCutout(m))
                return MToonProps.AlphaModeCutout;
            if (m.ZWrite == 0f && m.SrcBlend == MToonRenderState.BlendSrcAlpha
                && m.DstBlend == MToonRenderState.BlendOneMinusSrcAlpha)
                return MToonProps.AlphaModeBlend;
            return MToonProps.AlphaModeOpaque;
        }

        public static bool HasOutline(GameMaterialInfo m) => m.ShaderName == MToonProps.GameOutlineShaderName;

        public static bool IsCutout(GameMaterialInfo m) => HasKeyword(m, MToonProps.KeywordAlphaTest);

        public static bool UsesOutlineTex(GameMaterialInfo m) => HasOutline(m) && !HasKeyword(m, "_USE_OUTLINE_COLOR_ONLY");

        private static bool HasKeyword(GameMaterialInfo m, string keyword)
        {
            return m.Keywords != null && Array.IndexOf(m.Keywords, keyword) >= 0;
        }
    }
}
