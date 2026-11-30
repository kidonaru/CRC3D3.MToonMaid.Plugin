using System;

namespace CRC3D3.MToonMaid.Plugin
{
    public readonly struct GameMaterialInfo
    {
        public string ShaderName { get; }
        public string MaterialName { get; }
        public string[] Keywords { get; }
        public float SrcBlend { get; }
        public float ZWrite { get; }
        public int RenderQueue { get; }

        public GameMaterialInfo(string shaderName, string materialName, string[] keywords,
            float srcBlend, float zWrite, int renderQueue)
        {
            ShaderName = shaderName;
            MaterialName = materialName;
            Keywords = keywords ?? Array.Empty<string>();
            SrcBlend = srcBlend;
            ZWrite = zWrite;
            RenderQueue = renderQueue;
        }
    }

    public static class ToonMaterialClassifier
    {
        public static bool IsTarget(GameMaterialInfo m)
        {
            return (m.ShaderName == MToonProps.GameShaderName || HasOutline(m))
                && m.SrcBlend == 1f && m.ZWrite == 1f;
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
